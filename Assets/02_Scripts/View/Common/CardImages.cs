using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// 카드 이미지를 받아 한 번 받은 것은 다시 받지 않기
public static class CardImages
{
    // 이미지 서버는 동시 요청이 연결 하나의 속도(약 60KB/s)를 나눠 써서 오래 걸릴 수 있음
    private const int TimeoutSeconds = 30;

    private static readonly Dictionary<string, Texture2D> Loaded = new Dictionary<string, Texture2D>();

    // 받는 중인 이미지, 같은 이미지를 동시에 요청하면 함께 기다리기
    private static readonly Dictionary<string, UniTaskCompletionSource<Texture2D>> Loading = new Dictionary<string, UniTaskCompletionSource<Texture2D>>();

    // 이미 받은 이미지 중 원하는 크기를 먼저, 없으면 다른 크기, 둘 다 없으면 null
    public static Texture2D Find(string cardId, bool isLarge)
    {
        // 받은 목록에서만 찾기
        var small = FindLoaded(CardUrl.LowImage(cardId));
        var large = FindLoaded(CardUrl.HighImage(cardId));
        return isLarge ? large ?? small : small ?? large;
    }

    // 받지 못하면 null
    public static async UniTask<Texture2D> LoadAsync(string cardId, bool isLarge, CancellationToken cancellationToken)
    {
        // 작은 이미지가 서버에 없는 카드는 큰 이미지로 대신
        var small = isLarge ? null : await LoadUrlAsync(CardUrl.LowImage(cardId), cancellationToken);
        return small ?? await LoadUrlAsync(CardUrl.HighImage(cardId), cancellationToken);
    }

    private static Texture2D FindLoaded(string url)
    {
        // 지워진 텍스처는 ??가 걸러내지 못하므로 진짜 null로 변환
        return Loaded.TryGetValue(url, out var loaded) && loaded != null ? loaded : null;
    }

    private static UniTask<Texture2D> LoadUrlAsync(string url, CancellationToken cancellationToken)
    {
        // 이미 받은 이미지 재사용 (에디터에서 Play를 끝내면 텍스처가 지워지므로 null도 확인)
        var loaded = FindLoaded(url);
        if (loaded != null)
        {
            return UniTask.FromResult(loaded);
        }

        // 기다리던 화면이 사라져도 다른 화면이 쓰도록 받기는 계속
        if (!Loading.TryGetValue(url, out var loading))
        {
            loading = new UniTaskCompletionSource<Texture2D>();
            Loading[url] = loading;
            DownloadAsync(url, loading).Forget();
        }

        return loading.Task.AttachExternalCancellation(cancellationToken);
    }

    // 여러 이미지를 동시 요청 수만큼 나눠 미리 받기, 실패한 것은 필요할 때 다시 받음
    public static UniTask PreloadAsync(IEnumerable<string> cardIds, bool isLarge, int concurrency, CancellationToken cancellationToken)
    {
        // 작업자마다 남은 카드를 하나씩 꺼내 받기
        var rest = new Queue<string>(cardIds);
        async UniTask WorkAsync()
        {
            while (rest.Count > 0)
            {
                await LoadAsync(rest.Dequeue(), isLarge, cancellationToken);
            }
        }

        return UniTask.WhenAll(Enumerable.Range(0, Math.Min(concurrency, rest.Count)).Select(_ => WorkAsync()));
    }

    // 지난 판의 이미지를 메모리에서 제거
    public static void Clear()
    {
        foreach (var texture in Loaded.Values)
        {
            UnityEngine.Object.Destroy(texture);
        }

        Loaded.Clear();
    }

    private static async UniTaskVoid DownloadAsync(string url, UniTaskCompletionSource<Texture2D> loading)
    {
        // 실패해도 게임이 멈추지 않게 null로 완료
        Texture2D texture = null;
        using var request = UnityWebRequestTexture.GetTexture(url, true);
        request.timeout = TimeoutSeconds;
        try
        {
            await request.SendWebRequest();
            texture = DownloadHandlerTexture.GetContent(request);
            Loaded[url] = texture;
        }
        catch (UnityWebRequestException)
        {
            // 받지 못한 이미지는 등급 색과 약자로 표시
        }

        Loading.Remove(url);
        loading.TrySetResult(texture);
    }
}
