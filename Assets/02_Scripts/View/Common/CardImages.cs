using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// 카드 이미지를 받아 한 번 받은 것은 다시 받지 않기, 껐다 켜도 남게 파일로도 저장
public static class CardImages
{
    // 큰 이미지 서버는 동시 요청이 연결 하나의 속도(약 60KB/s)를 나눠 써서 오래 걸릴 수 있음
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
        // 작은 이미지를 받지 못한 카드는 큰 이미지로 대신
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

    // 여러 이미지를 동시 요청 수만큼 나눠 미리 받기, 실패한 것은 필요할 때 다시 받음, onProgress는 받은 수와 전체 수
    public static UniTask PreloadAsync(IEnumerable<string> cardIds, bool isLarge, int concurrency, CancellationToken cancellationToken,
        Action<int, int> onProgress = null)
    {
        // 작업자마다 남은 카드를 하나씩 꺼내 받기
        var rest = new Queue<string>(cardIds);
        var totalCount = rest.Count;
        var doneCount = 0;
        onProgress?.Invoke(0, totalCount);
        async UniTask WorkAsync()
        {
            while (rest.Count > 0)
            {
                await LoadAsync(rest.Dequeue(), isLarge, cancellationToken);
                onProgress?.Invoke(++doneCount, totalCount);
            }
        }

        return UniTask.WhenAll(Enumerable.Range(0, Math.Min(concurrency, totalCount)).Select(_ => WorkAsync()));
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
        // 저장한 파일을 먼저 읽고, 없거나 깨졌으면 서버에서 받아 저장
        var file = CacheFile(url);
        var texture = file != null && File.Exists(file) ? await RequestAsync(new Uri(file).AbsoluteUri, null) : null;
        if (texture == null)
        {
            texture = await RequestAsync(url, file);
        }

        // 실패해도 게임이 멈추지 않게 null로 완료
        if (texture != null)
        {
            Loaded[url] = texture;
        }

        Loading.Remove(url);
        loading.TrySetResult(texture);
    }

    // saveFile: 받은 이미지를 저장할 파일, 저장하지 않으면 null
    private static async UniTask<Texture2D> RequestAsync(string url, string saveFile)
    {
        // 받지 못한 이미지는 등급 색과 약자로 표시
        using var request = UnityWebRequestTexture.GetTexture(url, true);
        request.timeout = TimeoutSeconds;
        try
        {
            await request.SendWebRequest();
        }
        catch (UnityWebRequestException)
        {
            return null;
        }

        var texture = DownloadHandlerTexture.GetContent(request);
        if (saveFile != null)
        {
            Save(saveFile, request.downloadHandler.data);
        }

        return texture;
    }

    private static string CacheFile(string url)
    {
        // WebGL은 브라우저가 저장하므로 제외, 주소마다 다른 파일 이름 사용
        return Application.platform == RuntimePlatform.WebGLPlayer
            ? null
            : Path.Combine(Application.temporaryCachePath, "cards", new Uri(url).AbsolutePath.Trim('/').Replace('/', '_'));
    }

    private static void Save(string file, byte[] data)
    {
        // 저장하지 못해도 다음에 다시 받으면 되므로 계속 진행
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, data);
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogWarning("카드 이미지 저장 실패: " + exception.Message);
        }
    }
}
