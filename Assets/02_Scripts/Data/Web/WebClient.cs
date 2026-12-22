using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.Networking;

// 모든 웹 요청이 지나가는 한 곳, 오류 응답과 통신 실패도 예외 없이 결과로 반환
public static class WebClient
{
    public static async UniTask<WebResponse> SendAsync(string method, string url, IReadOnlyDictionary<string, string> headers,
        string jsonBody, decimal timeoutSeconds, CancellationToken cancellationToken)
    {
        // 요청 주소와 헤더 및 본문 구성
        using var request = new UnityWebRequest(url, method, new DownloadHandlerBuffer(), null);
        request.timeout = (int)Math.Ceiling(timeoutSeconds);
        if (jsonBody != null)
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
            request.SetRequestHeader("Content-Type", "application/json");
        }
        if (headers != null)
        {
            foreach (var header in headers)
            {
                request.SetRequestHeader(header.Key, header.Value);
            }
        }

        // 4xx와 5xx 및 통신 실패를 상태 코드로 변환
        try
        {
            await request.SendWebRequest().ToUniTask(cancellationToken: cancellationToken);
        }
        catch (UnityWebRequestException)
        {
            // 응답 도중 끊긴 요청은 상태 코드가 있어도 서버에 닿지 못한 것으로 처리
            if (request.result != UnityWebRequest.Result.ProtocolError)
            {
                return new WebResponse(0, null);
            }
        }
        return new WebResponse(request.responseCode, request.downloadHandler.text);
    }
}
