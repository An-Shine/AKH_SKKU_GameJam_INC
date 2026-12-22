using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

// 로그인한 계정 하나의 서버 세이브와 로컬 사본, 로그인할 때마다 새로 생성
public sealed class SaveStore
{
    private const string SavesUrl = SupabaseConfig.Url + "/rest/v1/saves";

    private readonly AuthClient _auth;
    private readonly string _userId;
    private readonly CancellationToken _cancellationToken;
    private readonly SaveQueue _queue;

    public SaveStore(AuthClient auth, CancellationToken cancellationToken)
    {
        // 로그인 전에는 만들 수 없음
        _auth = auth;
        _userId = auth.Session?.UserId ?? throw new InvalidOperationException("로그인한 계정 없음");
        _cancellationToken = cancellationToken;
        _queue = new SaveQueue(UploadAsync);
    }

    // 로그아웃하기 전에 false가 될 때까지 기다려야 마지막 저장이 서버에 남음
    public bool IsSaving => _queue.IsSending;

    // "저장 실패" 표시 여부
    public bool HasFailed => _queue.HasFailed;

    public async UniTask<SaveLoad> LoadAsync()
    {
        // RLS가 자기 행만 돌려주므로 계정 조건 없이 읽기
        var response = await SendAsync("GET", $"{SavesUrl}?select=data", null, null);
        return SaveLoad.Decide(response, LocalSave.Read(_userId));
    }

    public UniTask SaveAsync(GameSave save)
    {
        // 지금 상태를 로컬에 먼저 쓰고 같은 JSON을 서버로 보내기
        var json = SaveJson.Write(save);
        LocalSave.Write(_userId, json);
        return _queue.SaveAsync(json);
    }

    private async UniTask<bool> UploadAsync(string json)
    {
        // 계정 ID는 서버가 토큰에서 정하고 자기 행이 있으면 덮어쓰기
        var response = await SendAsync("POST", $"{SavesUrl}?on_conflict=user_id", $"{{\"data\":{json}}}",
            "resolution=merge-duplicates,return=minimal");
        return response.IsSuccess;
    }

    private UniTask<WebResponse> SendAsync(string method, string url, string body, string prefer)
    {
        // 토큰이 만료됐으면 한 번 갱신하고 다시 보내기
        return AuthRetry.SendAsync(() => SendOnceAsync(method, url, body, prefer),
            async () => (await _auth.RefreshAsync(_cancellationToken)).IsSuccess);
    }

    private UniTask<WebResponse> SendOnceAsync(string method, string url, string body, string prefer)
    {
        // 그사이 로그아웃했거나 다른 계정이면 남의 세이브를 덮지 않게 보내지 않기
        if (_auth.Session?.UserId != _userId)
        {
            return UniTask.FromResult(new WebResponse(0, null));
        }

        // 공개 키와 지금 토큰으로 요청
        var headers = new Dictionary<string, string>
        {
            { "apikey", SupabaseConfig.PublishableKey },
            { "Authorization", $"Bearer {_auth.Session.AccessToken}" }
        };
        if (prefer != null)
        {
            headers.Add("Prefer", prefer);
        }

        return WebClient.SendAsync(method, url, headers, body, SupabaseConfig.TimeoutSeconds, _cancellationToken);
    }
}
