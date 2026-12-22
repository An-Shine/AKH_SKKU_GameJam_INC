using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

// 서버 기획 표 4개를 공개 키로 읽기
public sealed class SpecSource
{
    private static readonly Dictionary<string, string> Headers = new Dictionary<string, string>
    {
        { "apikey", SupabaseConfig.PublishableKey }
    };

    public async UniTask<GameSpec> LoadAsync(CancellationToken cancellationToken)
    {
        // 표 4개를 동시에 받아 못 받은 표는 null로 넘기기
        var (packs, grades, settings, tiers) = await UniTask.WhenAll(
            ReadTableAsync("packs", cancellationToken),
            ReadTableAsync("grades", cancellationToken),
            ReadTableAsync("settings", cancellationToken),
            ReadTableAsync("passive_income_tiers", cancellationToken));
        return SpecParser.Parse(packs, grades, settings, tiers);
    }

    private static async UniTask<string> ReadTableAsync(string table, CancellationToken cancellationToken)
    {
        // 성공 응답의 본문만 사용
        var response = await WebClient.SendAsync("GET", $"{SupabaseConfig.Url}/rest/v1/{table}?select=*", Headers, null,
            SupabaseConfig.TimeoutSeconds, cancellationToken);
        return response.IsSuccess ? response.Body : null;
    }
}
