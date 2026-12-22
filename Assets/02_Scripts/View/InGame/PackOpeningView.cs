using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 고정 프레임 영역으로 팩의 절취와 포장지 퇴장 연출
public sealed class PackOpeningView : MonoBehaviour
{
    private const float FrameSeconds = 0.08f;
    private const float ExitSeconds = 0.24f;
    private const float BodyWidth = 85f;
    private const float BodyHeight = 155f;

    [SerializeField] private Image _art;
    [SerializeField] private Button _button;
    [SerializeField] private PackFrames[] _packs;

    private Sequence _opening;
    private int _packIndex = -1;

    [Serializable]
    private sealed class PackFrames
    {
        [SerializeField] private Sprite[] _frames;

        public Sprite[] Frames => _frames;
    }

    public bool IsPlaying => _opening != null;

    public bool HasFrames(int packIndex)
    {
        // 선택한 팩의 여덟 프레임과 표시 참조 검사
        return _art && _button && _packs != null && packIndex >= 0 && packIndex < _packs.Length
            && _packs[packIndex] != null && _packs[packIndex].Frames != null
            && _packs[packIndex].Frames.Length == 8
            && Array.TrueForAll(_packs[packIndex].Frames, sprite => sprite != null);
    }

    public void Show(int packIndex, bool isEnlarged)
    {
        // 알림 갱신 중에는 재생 프레임과 위치 유지
        if (IsPlaying || !HasFrames(packIndex))
        {
            return;
        }

        // 모든 프레임의 몸통 중심을 같은 버튼 중심에 고정
        _packIndex = packIndex;
        _art.sprite = _packs[packIndex].Frames[0];
        _art.color = Color.white;
        _art.rectTransform.anchoredPosition = Vector2.zero;
        float scale = isEnlarged ? 3f : 2f;
        _button.GetComponent<RectTransform>().sizeDelta = new Vector2(BodyWidth, BodyHeight) * scale;
        _art.rectTransform.sizeDelta = _art.sprite.rect.size * scale;
        _button.interactable = true;
    }

    public bool Play(Action opened, Action completed)
    {
        // 중복 개봉과 프레임 누락의 실행 차단
        if (IsPlaying || !HasFrames(_packIndex))
        {
            return false;
        }

        // 절취 조각을 포함한 전체 프레임의 순차 재생
        _button.interactable = false;
        var frames = _packs[_packIndex].Frames;
        _opening = DOTween.Sequence().SetUpdate(true);
        for (int i = 1; i < frames.Length; i++)
        {
            int frame = i;
            _opening.AppendInterval(FrameSeconds);
            _opening.AppendCallback(() => _art.sprite = frames[frame]);
        }

        // 열린 포장지 뒤로 카드 준비 후 포장지 아래로 퇴장
        _opening.AppendInterval(0.1f);
        _opening.AppendCallback(() => opened?.Invoke());
        _opening.Append(_art.rectTransform.DOAnchorPosY(-180f, ExitSeconds).SetEase(Ease.InQuad));
        _opening.Join(_art.DOFade(0f, ExitSeconds));
        _opening.OnComplete(() =>
        {
            // 완료 콜백 이전 잠금 해제와 다음 재생 준비
            _opening = null;
            completed?.Invoke();
        });
        return true;
    }

    public void Cancel()
    {
        // 화면 전환 중 예약 소비 없이 연출과 표시 복구
        _opening?.Kill();
        _opening = null;
        _packIndex = -1;
        if (_art)
        {
            _art.color = Color.white;
            _art.rectTransform.anchoredPosition = Vector2.zero;
        }
        if (_button)
        {
            _button.interactable = true;
        }
    }

    private void OnDisable()
    {
        // 로그아웃과 씬 종료 시 남은 콜백 중단
        Cancel();
    }
}
