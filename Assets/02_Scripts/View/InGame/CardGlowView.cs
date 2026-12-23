using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 팩의 마지막 카드를 등급 색으로 감싸는 빛, 평소 등급 색으로 시작해 히트면 히트 등급 색으로 승급
public sealed class CardGlowView : MonoBehaviour
{
    private const int FirstGrade = 3;
    private const float FadeSeconds = 0.25f;

    // 승급 여부를 기다리게 하는 두 번의 깜빡임
    private const float HoldSeconds = 0.25f;
    private const float BlinkSeconds = 0.13f;
    private const float BlinkAlpha = 0.25f;

    // 승급할 때 커지는 크기와 돌아오는 시간
    private const float UpgradeScale = 1.25f;
    private const float UpgradeSeconds = 0.4f;

    // 평소와 히트의 숨쉬는 빛 세기와 속도, 히트는 크기도 함께 변화
    private const float NormalMinAlpha = 0.45f;
    private const float NormalPulseSeconds = 1.1f;
    private const float HitMinAlpha = 0.9f;
    private const float HitPulseSeconds = 0.45f;
    private const float HitPulseScale = 1.05f;
    private const float PrismFrameSeconds = 0.1f;

    [SerializeField] private Image _image;

    // 3등급부터 7등급까지의 빛과 8등급 프리즘의 반복 프레임
    [SerializeField] private Sprite[] _gradeSprites;
    [SerializeField] private Sprite[] _prismFrames;

    private CardView _card;
    private Sequence _sequence;
    private Tween _pulse;
    private int _grade;
    private float _pulseScale = 1f;

    // isInstant: 이어하기처럼 이미 본 카드면 승급 연출 없이 결과 색부터 표시
    public void Show(CardView card, int normalGrade, bool isInstant)
    {
        Hide();
        _card = card;
        _image.enabled = true;
        Follow();

        var opened = card.Card;
        SetGrade(isInstant ? opened.Grade : normalGrade);
        SetAlpha(0f);
        _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        _sequence.Append(_image.DOFade(1f, FadeSeconds));
        if (!isInstant)
        {
            // 히트가 아니어도 똑같이 깜빡여 결과를 미리 알 수 없게 하기
            _sequence.AppendInterval(HoldSeconds);
            _sequence.Append(_image.DOFade(BlinkAlpha, BlinkSeconds).SetLoops(4, LoopType.Yoyo));
            if (opened.IsHit)
            {
                _sequence.AppendCallback(() => Upgrade(opened.Grade));
                _sequence.Append(DOTween.To(() => _pulseScale, value => _pulseScale = value, 1f, UpgradeSeconds)
                    .From(UpgradeScale, false).SetEase(Ease.OutCubic));
            }
        }

        _sequence.OnComplete(() => StartPulse(opened.IsHit));
    }

    public void Hide()
    {
        // 진행 중인 연출까지 정리
        _sequence?.Kill();
        _pulse?.Kill();
        _sequence = null;
        _pulse = null;
        _pulseScale = 1f;
        _card = null;
        _image.enabled = false;
    }

    private void Upgrade(int grade)
    {
        // 히트 등급 색으로 바꾸며 알리는 소리
        SetGrade(grade);
        SoundPlayer.Play(Sound.GlowUpgrade);
    }

    private void StartPulse(bool isHit)
    {
        // 평소는 은은하게, 히트는 빠르고 크게 두근거림
        _pulse = DOTween.To(() => 0f, value =>
        {
            SetAlpha(Mathf.Lerp(1f, isHit ? HitMinAlpha : NormalMinAlpha, value));
            _pulseScale = Mathf.Lerp(1f, isHit ? HitPulseScale : 1f, value);
        }, 1f, isHit ? HitPulseSeconds : NormalPulseSeconds).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
    }

    private void LateUpdate()
    {
        // 카드가 분류되어 사라지면 함께 끄기
        if (!_image.enabled)
        {
            return;
        }

        if (_card == null)
        {
            Hide();
            return;
        }

        Follow();
        SetGrade(_grade);
    }

    private void Follow()
    {
        // 카드가 드래그나 이동으로 다른 층에 가도 바로 뒤에서 같은 위치와 크기 유지
        var target = _card.transform;
        if (transform.parent != target.parent)
        {
            transform.SetParent(target.parent, false);
        }

        if (transform.GetSiblingIndex() != target.GetSiblingIndex() - 1)
        {
            transform.SetSiblingIndex(target.GetSiblingIndex());
        }

        transform.position = target.position;
        transform.localScale = target.localScale * _pulseScale;
    }

    private void SetGrade(int grade)
    {
        // 최고 등급은 프리즘 프레임 반복, 나머지는 등급 색 한 장
        _grade = grade;
        var index = grade - FirstGrade;
        _image.sprite = index < _gradeSprites.Length
            ? _gradeSprites[index]
            : _prismFrames[(int)(Time.unscaledTime / PrismFrameSeconds) % _prismFrames.Length];
    }

    private void SetAlpha(float alpha)
    {
        // 색은 그림에 있으므로 투명도만 변경
        _image.color = new Color(1f, 1f, 1f, alpha);
    }

    private void OnDisable()
    {
        // 화면이 꺼지면 연출 종료
        Hide();
    }
}
