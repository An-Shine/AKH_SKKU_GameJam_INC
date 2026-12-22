using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

// 화면을 바꾸는 동안 위에서 내려와 가리는 가게 차양
public sealed class ScreenCurtain : MonoBehaviour
{
    private const float MoveSeconds = 0.25f;

    [SerializeField] private RectTransform _curtain;

    private void Awake()
    {
        // 처음에는 숨기기
        _curtain.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        _curtain.DOKill();
    }

    public async UniTask CloseAsync()
    {
        // 화면 위에서 내려오고, 가리는 동안에는 차양이 클릭을 막기
        _curtain.DOKill();
        _curtain.gameObject.SetActive(true);
        _curtain.anchoredPosition = new Vector2(0f, _curtain.rect.height);
        _curtain.DOAnchorPosY(0f, MoveSeconds).SetEase(Ease.OutCubic).SetUpdate(true);
        await UniTask.Delay(System.TimeSpan.FromSeconds(MoveSeconds), DelayType.UnscaledDeltaTime, cancellationToken: destroyCancellationToken);
    }

    public void Open()
    {
        // 다시 위로 올린 뒤 숨기기
        _curtain.DOKill();
        _curtain.anchoredPosition = Vector2.zero;
        _curtain.DOAnchorPosY(_curtain.rect.height, MoveSeconds).SetEase(Ease.InOutCubic).SetUpdate(true)
            .OnComplete(() => _curtain.gameObject.SetActive(false));
    }
}
