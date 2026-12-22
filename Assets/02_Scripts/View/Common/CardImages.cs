using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// 카드 이미지를 받아 한 번 받은 것은 다시 받지 않기
public static class CardImages
{
    private const int TimeoutSeconds = 10;

    private static readonly Dictionary<string, Texture2D> Loaded = new Dictionary<string, Texture2D>();

    // 받지 못하면 null
    public static async UniTask<Texture2D> LoadAsync(string url, CancellationToken cancellationToken)
    {
        // 이미 받은 이미지 재사용 (에디터에서 Play를 끝내면 텍스처가 지워지므로 null도 확인)
        if (Loaded.TryGetValue(url, out var loaded) && loaded != null)
        {
            return loaded;
        }

        // 실패해도 게임이 멈추지 않게 null 반환
        using var request = UnityWebRequestTexture.GetTexture(url, true);
        request.timeout = TimeoutSeconds;
        try
        {
            await request.SendWebRequest().ToUniTask(cancellationToken: cancellationToken);
        }
        catch (UnityWebRequestException)
        {
            return null;
        }

        var texture = DownloadHandlerTexture.GetContent(request);
        Loaded[url] = texture;
        return texture;
    }
}
