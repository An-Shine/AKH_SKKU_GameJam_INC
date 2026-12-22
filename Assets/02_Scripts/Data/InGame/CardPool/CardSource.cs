using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;

// TCGdex에서 등급별 카드 후보와 카드 시세 받기
public sealed class CardSource
{
    // 1등급 검색은 12초 넘게 걸릴 때가 있고, 하나라도 실패하면 새 게임을 못 해서 길게 대기
    private const decimal SearchTimeoutSeconds = 20m;

    private readonly int _concurrency;
    private readonly decimal _timeoutSeconds;

    public CardSource(SettingsSpec settings)
    {
        // 동시 요청 수와 시세 요청 하나의 제한 시간
        _concurrency = settings.ApiConcurrency;
        _timeoutSeconds = settings.ApiTimeoutSeconds;
    }

    // 등급 → 후보, 검색이 하나라도 실패하면 null, onProgress는 받은 수와 전체 수
    public async UniTask<IReadOnlyDictionary<int, IReadOnlyList<CardCandidate>>> LoadCandidatesAsync(
        IReadOnlyList<GradeRow> grades, Action<int, int> onProgress, CancellationToken cancellationToken)
    {
        // 등급마다 rarity로 검색
        var bodies = await GetAllAsync(grades.Select(row => CardUrl.Search(row.Rarity)).ToArray(), SearchTimeoutSeconds, onProgress, cancellationToken);

        // 못 받았거나 해석하지 못한 등급이 있으면 전체 실패
        var candidatesByGrade = new Dictionary<int, IReadOnlyList<CardCandidate>>();
        for (var i = 0; i < grades.Count; i++)
        {
            if (!CardParser.TryParseCandidates(bodies[i], out var candidates))
            {
                return null;
            }

            candidatesByGrade.Add(grades[i].Grade, candidates);
        }

        return candidatesByGrade;
    }

    // 카드 ID → 달러 시세, 받지 못한 카드는 빠짐, onProgress는 받은 수와 전체 수
    public async UniTask<IReadOnlyDictionary<string, decimal>> LoadMarketPricesAsync(
        IReadOnlyList<string> cardIds, Action<int, int> onProgress, CancellationToken cancellationToken)
    {
        // 카드마다 상세를 받아 시세가 있는 카드만 모으기
        var bodies = await GetAllAsync(cardIds.Select(CardUrl.Detail).ToArray(), _timeoutSeconds, onProgress, cancellationToken);
        var priceById = new Dictionary<string, decimal>();
        for (var i = 0; i < cardIds.Count; i++)
        {
            if (CardParser.ParseMarketPrice(bodies[i]) is decimal price)
            {
                priceById[cardIds[i]] = price;
            }
        }

        return priceById;
    }

    // 주소 순서대로 본문, 실패한 요청은 null
    private async UniTask<string[]> GetAllAsync(
        IReadOnlyList<string> urls, decimal timeoutSeconds, Action<int, int> onProgress, CancellationToken cancellationToken)
    {
        // 동시 요청 수만큼 작업자를 두고 남은 주소를 차례로 처리 (SemaphoreSlim은 스레드 풀을 써서 WebGL에서 멈출 수 있음)
        var bodies = new string[urls.Count];
        var next = 0;
        var doneCount = 0;
        onProgress(0, urls.Count);
        async UniTask WorkAsync()
        {
            while (next < urls.Count)
            {
                var index = next++;
                var response = await WebClient.SendAsync("GET", urls[index], null, null, timeoutSeconds, cancellationToken);
                bodies[index] = response.IsSuccess ? response.Body : null;
                onProgress(++doneCount, urls.Count);
            }
        }

        await UniTask.WhenAll(Enumerable.Range(0, Math.Min(_concurrency, urls.Count)).Select(_ => WorkAsync()));
        return bodies;
    }
}
