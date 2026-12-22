using System;
using Cysharp.Threading.Tasks;

// 만료된 토큰으로 거부된 요청을 한 번만 갱신하고 다시 보내기
public static class AuthRetry
{
    public static async UniTask<WebResponse> SendAsync(Func<UniTask<WebResponse>> send, Func<UniTask<bool>> refresh)
    {
        // 401이고 갱신에 성공했을 때만 한 번 더
        var response = await send();
        return response.Status == 401 && await refresh() ? await send() : response;
    }
}
