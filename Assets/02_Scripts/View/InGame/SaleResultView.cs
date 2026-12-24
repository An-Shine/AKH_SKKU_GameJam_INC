using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 정산한 카드 장수와 금액을 세고 도감 완성 보너스를 더해 동전과 금종이를 터뜨리고, 동전이 누적 판매로 날아가는 결과 표시
public sealed class SaleResultView : MonoBehaviour
{
    // 화면이 잠시 멈춰도 연출을 건너뛰지 않게 한 프레임 시간 제한
    private const float MaxFrameSeconds = 0.1f;

    // 한 판매에서 동전이 도착하는 소리를 내는 횟수
    private const int CoinSoundCount = 5;

    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private TMP_Text _countLabel;
    [SerializeField] private TMP_Text _amountLabel;
    [SerializeField] private Image _panelImage;
    [SerializeField] private CanvasGroup _panelGroup;
    [SerializeField] private Sprite _normalPanel;
    [SerializeField] private Sprite _goldPanel;
    [SerializeField] private Color _normalColor = new Color(0.24f, 0.32f, 0.28f);
    [SerializeField] private Color _goldColor = new Color(0.77f, 0.4f, 0.04f);

    // 창 뒤와 앞에 겹치는 화면 크기의 도트 그림, 뒤 그림은 연출 중 화면 클릭도 막음
    [SerializeField] private RawImage _backLayer;
    [SerializeField] private RawImage _frontLayer;

    // 확정 순간 창을 하얗게 덮는 이미지
    [SerializeField] private Image _flash;
    [SerializeField] private HudView _hud;

    private SaleEffect _effect;
    private Color _countColor;
    private string _countText;
    private string _bonusText;
    private decimal _baseAmount;
    private decimal _amount;

    // 판매 시작부터 흐른 시간과 보너스 때문에 길어진 시간
    private float _time;
    private float _hold;
    private bool _isPlaying;

    public bool IsPlaying => _isPlaying;

    private void Awake()
    {
        // 첫 판매 전에는 결과와 연출 숨기기
        _countColor = _countLabel.color;
        SetVisible(false);
    }

    private void Update()
    {
        // 일시정지하면 함께 멈추게 게임 시간으로 연출 진행
        if (!_isPlaying)
        {
            return;
        }

        var previous = _time;
        _time += Mathf.Min(Time.deltaTime, MaxFrameSeconds);
        if (_time >= SaleEffect.Duration + _hold)
        {
            Hide();
            return;
        }

        PlaySounds(previous);
        _effect.AdvanceTo(_time);
        RefreshPanel();

        // 이미 받은 돈을 동전이 닿은 만큼만 표시
        var phase = SaleEffect.PhaseTime(_time, _hold);
        _hud.ShowIncome(_amount * (1m - (decimal)SaleEffect.ArrivedRatio(phase)), SaleEffect.ArrivePulse(phase));
    }

    private void OnDisable()
    {
        // 종료 뒤 이전 판매 결과가 다시 뜨지 않게 정리
        Hide();
    }

    private void OnDestroy()
    {
        _effect?.Release();
    }

    // baseAmount: 카드값 합계 / bonusRate: 도감 완성과 아이템의 보너스 비율 / amount: 보너스를 더한 실제 수입
    public void Show(int cardCount, decimal baseAmount, decimal bonusRate, decimal amount)
    {
        // 판매가 없거나 실제 수입이 없는 호출 차단
        if (cardCount <= 0 || amount <= 0m)
        {
            return;
        }

        // 연속 정산은 이전 연출을 끝내고 처음부터 다시 시작
        Hide();
        if (_effect == null)
        {
            _effect = new SaleEffect();
            _backLayer.texture = _effect.BackTexture;
            _frontLayer.texture = _effect.FrontTexture;
        }

        _baseAmount = baseAmount;
        _amount = amount;
        _time = 0f;
        _hold = bonusRate > 0m ? SaleEffect.BonusHold : 0f;
        _countText = $"총 {cardCount}장 판매";
        _bonusText = "판매 보너스 " + MoneyText.FormatBonus(bonusRate);
        _effect.Start(HudTarget(), _hold);
        _isPlaying = true;
        SetVisible(true);
        RefreshPanel();
        _hud.ShowIncome(amount, 0f);
    }

    public void Hide()
    {
        // 화면 전환과 연출 종료 시 결과를 숨기고 보유금 표시 원래대로
        if (!_isPlaying)
        {
            return;
        }

        _isPlaying = false;
        SetVisible(false);
        if (_hud)
        {
            _hud.ShowIncome(0m, 0f);
        }
    }

    private void PlaySounds(float previous)
    {
        // 이번 프레임에 지나친 금액 오름과 확정 시점
        bool Passed(float time) => previous < time && _time >= time;
        if (Passed(SaleEffect.CountStart) || (_hold > 0f && Passed(SaleEffect.Done + SaleEffect.BonusPause)))
        {
            SoundPlayer.Play(Sound.SaleCount);
        }

        // 보너스가 있으면 원금에서는 동전 소리만 내고 확정 소리는 마지막에
        if (_hold > 0f && Passed(SaleEffect.Done))
        {
            SoundPlayer.Play(Sound.Coin);
        }

        if (Passed(SaleEffect.Done + _hold))
        {
            SoundPlayer.Play(Sound.SaleDone);
        }

        // 동전마다 내면 시끄러워 몇 개씩 묶어 한 번만
        if (CoinStep(_time) > CoinStep(previous))
        {
            SoundPlayer.Play(Sound.Coin);
        }
    }

    private int CoinStep(float time)
    {
        return Mathf.FloorToInt(SaleEffect.ArrivedRatio(SaleEffect.PhaseTime(time, _hold)) * CoinSoundCount);
    }

    private void SetVisible(bool isVisible)
    {
        // 씬이 닫히는 중이면 이미 지워진 화면 제외
        if (_panel && _backLayer && _frontLayer)
        {
            _panel.SetActive(isVisible);
            _backLayer.gameObject.SetActive(isVisible);
            _frontLayer.gameObject.SetActive(isVisible);
        }
    }

    private Vector2 HudTarget()
    {
        // 누적 판매 글자 중심을 연출 판의 도트 좌표로 변환 (아래가 +y)
        Vector2 local = _frontLayer.rectTransform.InverseTransformPoint(_hud.SalesPosition);
        return new Vector2(local.x, -local.y) / SaleEffect.DotSize;
    }

    private void RefreshPanel()
    {
        // 확정 전에는 초록 창에서 원금, 도감 완성 보너스 순서로 오르고, 확정되면 금색 창으로 전환
        var phase = SaleEffect.PhaseTime(_time, _hold);
        var sinceBase = _time - SaleEffect.Done;
        var sinceBonus = sinceBase - SaleEffect.BonusPause;
        var sinceDone = sinceBase - _hold;
        var isDone = sinceDone >= 0f;
        var isBonus = _hold > 0f && sinceBonus >= 0f;
        var ratio = Mathf.InverseLerp(SaleEffect.CountStart, SaleEffect.Done, _time);
        var bonusRatio = Mathf.InverseLerp(SaleEffect.BonusPause, SaleEffect.BonusHold, sinceBase);
        var counted = _baseAmount * (decimal)ratio + (_amount - _baseAmount) * (decimal)bonusRatio;
        _titleLabel.text = isDone ? "판매 완료" : "판매 중";
        _amountLabel.text = MoneyText.Format(isDone ? _amount : counted);
        _panelImage.sprite = isDone ? _goldPanel : _normalPanel;
        _amountLabel.color = isDone || isBonus ? _goldColor : _normalColor;
        _flash.enabled = (isDone && sinceDone < 0.07f) || (sinceBase >= 0f && sinceBase < 0.07f);

        // 보너스가 시작되면 장수 자리에 보너스를 튀어나오게 표시
        _countLabel.text = isBonus ? _bonusText : _countText;
        _countLabel.color = isBonus ? _goldColor : _countColor;
        _countLabel.transform.localScale = Vector3.one * (isBonus ? Bounce(0.25f, sinceBonus, 0.22f) : 1f);

        // 나타날 때 커지고, 원금에서 작게 확정 순간 크게 튀어 오르고, 동전이 나갈 때마다 살짝 커지기
        var scale = 1f - Mathf.Pow(1f - Mathf.Clamp01(_time / 0.16f), 3f);
        if (isDone)
        {
            scale = Bounce(0.24f, sinceDone, 0.32f);
        }
        else if (sinceBase >= 0f)
        {
            scale = Bounce(0.12f, sinceBase, 0.24f);
        }

        scale *= 1f + 0.035f * SaleEffect.DepartPulse(phase);
        _panel.transform.localScale = new Vector3(scale, scale, 1f);

        // 동전이 모두 나간 뒤 흐려지기
        _panelGroup.alpha = 1f - Mathf.Clamp01((phase - SaleEffect.PanelOut) / 0.18f);
    }

    private static float Bounce(float size, float time, float seconds)
    {
        // 커진 상태에서 원래 크기로 빠르게 돌아오기
        return 1f + size * Mathf.Pow(1f - Mathf.Clamp01(time / seconds), 2f);
    }
}
