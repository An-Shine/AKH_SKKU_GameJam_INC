using System;
using UnityEngine;
using UnityEngine.UI;

// 히트 카드를 뒤집을 때 빛을 모았다가 터뜨리는 등장 연출, 카드를 어두운 화면 위로 잠시 옮겨 표시
public sealed class HitRevealView : MonoBehaviour
{
    // 화면이 잠시 멈춰도 연출을 건너뛰지 않게 한 프레임 시간 제한
    private const float MaxFrameSeconds = 0.1f;
    private const float DrawSeconds = 1f / 30f;
    private const float DimAlpha = 0.66f;

    // 터진 뒤 화면이 밝아지기 시작하고 끝나는 시점
    private const float FadeStart = 1.25f;
    private const float FadeEnd = 1.68f;

    // 터진 뒤 가격이 오르기 시작하는 시점과 오르는 시간
    private const float PriceStart = 0.2f;
    private const float PriceSeconds = 0.95f;

    // 터질 때 흔들리는 시간과 크기
    private const float ShakeSeconds = 0.3f;
    private const float ShakePixels = 18f;

    // 화면 전체를 덮어 연출 중 입력도 막는 이미지
    [SerializeField] private Image _dim;

    // 흔들리는 묶음과 카드가 잠시 옮겨 오는 자리
    [SerializeField] private RectTransform _content;
    [SerializeField] private RectTransform _cardSlot;
    [SerializeField] private RawImage _backLayer;
    [SerializeField] private RawImage _frontLayer;

    // 카드를 하얗게 덮는 이미지
    [SerializeField] private Image _cardFlash;

    private HitRevealEffect _effect;
    private CardView _card;
    private Transform _cardParent;
    private Vector2 _cardPosition;
    private decimal _value;
    private Action _onBurst;
    private Action _onEnd;
    private float _time;
    private float _drawnTime;
    private bool _hasBurst;

    public bool IsPlaying { get; private set; }

    private void Awake()
    {
        // 첫 히트 전에는 숨기기, Glow가 함께 꺼지지 않게 오브젝트는 켜 두기
        SetVisible(false);
    }

    // value: 카드 가격 / onBurst: 카드를 뒤집을 순간 / onEnd: 카드를 제자리에 돌려놓은 뒤
    public void Play(CardView card, decimal value, Action onBurst, Action onEnd)
    {
        Cancel();

        // 카드를 어두운 화면 위로 올리고 원래 자리 기억
        var rect = (RectTransform)card.transform;
        _card = card;
        _cardParent = rect.parent;
        _cardPosition = rect.anchoredPosition;
        rect.SetParent(_cardSlot, true);
        if (_effect == null)
        {
            Vector2 center = _backLayer.rectTransform.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
            _effect = new HitRevealEffect(new Vector2(center.x, -center.y) / HitRevealEffect.DotSize);
            _backLayer.texture = _effect.BackTexture;
            _frontLayer.texture = _effect.FrontTexture;
        }

        _value = value;
        _onBurst = onBurst;
        _onEnd = onEnd;
        _time = 0f;
        _hasBurst = false;
        IsPlaying = true;
        _dim.color = HitRevealEffect.DimColor(card.Card.Grade);
        _cardFlash.transform.position = rect.position;
        _effect.Start(card.Card.Grade);
        Draw();
        Pose();
        SetVisible(true);
        SoundPlayer.PlayCharge(Sound.HitCharge);
    }

    // 화면 전환으로 중단할 때 알림 없이 카드를 제자리로
    public void Cancel()
    {
        if (!IsPlaying)
        {
            return;
        }

        IsPlaying = false;
        SoundPlayer.StopCharge();
        SetVisible(false);
        if (_card)
        {
            var rect = (RectTransform)_card.transform;
            rect.SetParent(_cardParent, false);
            rect.anchoredPosition = _cardPosition;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        _card = null;
    }

    private void Update()
    {
        // 게임 시간 배율과 관계없이 연출 시간 진행
        if (!IsPlaying)
        {
            return;
        }

        _time += Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds);
        if (_time >= HitRevealEffect.Duration)
        {
            Cancel();
            _onEnd();
            return;
        }

        // 터지는 순간 한 번만 카드 뒤집기
        if (!_hasBurst && _time >= HitRevealEffect.Charge)
        {
            _hasBurst = true;
            SoundPlayer.StopCharge();
            _onBurst();
        }

        if (_time - _drawnTime >= DrawSeconds)
        {
            Draw();
        }

        Pose();
    }

    private void OnDisable()
    {
        // 화면이 꺼지면 연출 종료, 부모가 꺼지는 중에는 카드를 옮길 수 없어 숨기기만
        IsPlaying = false;
        SoundPlayer.StopCharge();
        _card = null;
        SetVisible(false);
    }

    private void OnDestroy()
    {
        _effect?.Release();
    }

    private void Draw()
    {
        _drawnTime = _time;
        _effect.Draw(_time);
    }

    private void Pose()
    {
        if (_hasBurst)
        {
            PoseBurst(_time - HitRevealEffect.Charge);
        }
        else
        {
            PoseCharge(_time / HitRevealEffect.Charge);
        }

        // 흰 덮개는 카드와 같은 크기와 기울기 유지
        _cardFlash.transform.localScale = _card.transform.localScale;
        _cardFlash.transform.localRotation = _card.transform.localRotation;
    }

    private void PoseCharge(float ratio)
    {
        // 화면이 어두워지고 카드가 움츠러들며 점점 세게 떨리기
        SetAlpha(_dim, DimAlpha * Mathf.SmoothStep(0f, 1f, ratio * 2f));
        SetAlpha(_cardFlash, 0.75f * ratio * ratio * ratio);
        _card.transform.localScale = Vector3.one * (1f - 0.07f * ratio);
        _content.anchoredPosition = new Vector2(9f * ratio * ratio * Mathf.Sin(_time * 95f), 0f);
    }

    private void PoseBurst(float time)
    {
        // 커졌다가 흔들리며 제 크기로 돌아오고 흰빛이 걷히기
        SetAlpha(_dim, DimAlpha * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FadeStart, FadeEnd, time))));
        SetAlpha(_cardFlash, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.04f, 0.3f, time)));
        _card.transform.localScale = Vector3.one * (1f + 0.24f * Mathf.Exp(-time * 7f) * Mathf.Cos(time * 13f));
        _card.transform.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Exp(-time * 6f) * Mathf.Sin(time * 22f));
        var shake = ShakePixels * Mathf.Clamp01(1f - time / ShakeSeconds);
        _content.anchoredPosition = new Vector2(shake * Mathf.Cos(time * 83f), shake * Mathf.Sin(time * 70f));

        // 카드 아래 이름은 그대로 두고 가격만 0에서 올리기
        var ratio = 1f - Mathf.Pow(1f - Mathf.Clamp01((time - PriceStart) / PriceSeconds), 4f);
        _card.ShowPrice(ratio >= 1f ? _value : Math.Round(_value * (decimal)ratio, 2));
    }

    private void SetVisible(bool isVisible)
    {
        // 씬이 닫히는 중이면 이미 지워진 화면 제외
        if (!_dim || !_backLayer || !_frontLayer || !_cardFlash)
        {
            return;
        }

        _dim.enabled = isVisible;
        _backLayer.enabled = isVisible;
        _frontLayer.enabled = isVisible;
        _cardFlash.enabled = isVisible;
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        var color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
