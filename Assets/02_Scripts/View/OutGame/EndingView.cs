using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 클리어한 판의 최고 카드와 영수증 화면, 불러올 수 없는 세이브의 새 게임 안내도 함께 담당
public sealed class EndingView : MonoBehaviour
{
    // 축하 연출의 시점
    private const float CardTime = 0.4f;
    private const float FlipTime = 0.8f;
    private const float TitleTime = 1.1f;
    private const float ReceiptTime = 1.5f;
    private const float StampTime = 2.5f;
    private const float ButtonTime = 2.7f;

    [SerializeField] private GameRunner _runner;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _messageText;

    // 클리어 화면과 불러올 수 없는 세이브 안내, 둘 중 하나만 표시
    [SerializeField] private GameObject _clearRoot;
    [SerializeField] private GameObject _brokenRoot;
    [SerializeField] private Button[] _newGameButtons;
    [SerializeField] private Button[] _signOutButtons;
    [SerializeField] private CanvasGroup _clearActions;
    [SerializeField] private Button _skipButton;

    // 무대
    [SerializeField] private Image _light;
    [SerializeField] private RectTransform _title;
    [SerializeField] private RectTransform _card;
    [SerializeField] private RawImage _cardImage;
    [SerializeField] private GameObject _cardBack;
    [SerializeField] private TMP_Text _captionText;
    [SerializeField] private RawImage _backLayer;
    [SerializeField] private RawImage _frontLayer;

    // 영수증
    [SerializeField] private RectTransform _receipt;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _gradeText;
    [SerializeField] private TMP_Text _priceText;
    [SerializeField] private TMP_Text _dexText;
    [SerializeField] private TMP_Text _packText;
    [SerializeField] private TMP_Text _salesText;
    [SerializeField] private CanvasGroup _stamp;
    [SerializeField] private TMP_Text _stampText;

    private ClearResult _result;
    private Sequence _celebration;
    private SaleEffect _effect;
    private float _effectTime;
    private Vector2 _cardPosition;
    private Vector2 _receiptPosition;

    private void Awake()
    {
        // 연출이 끝났을 때의 위치 보관
        _cardPosition = _card.anchoredPosition;
        _receiptPosition = _receipt.anchoredPosition;
        SetEffectVisible(false);
    }

    private void OnEnable()
    {
        // 버튼과 화면 갱신 연결
        foreach (var button in _newGameButtons)
        {
            button.onClick.AddListener(_runner.StartNewGame);
        }

        foreach (var button in _signOutButtons)
        {
            button.onClick.AddListener(_runner.SignOut);
        }

        _skipButton.onClick.AddListener(Skip);
        _runner.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // 연결과 남은 연출 정리
        foreach (var button in _newGameButtons)
        {
            button.onClick.RemoveListener(_runner.StartNewGame);
        }

        foreach (var button in _signOutButtons)
        {
            button.onClick.RemoveListener(_runner.SignOut);
        }

        _skipButton.onClick.RemoveListener(Skip);
        _runner.Changed -= Refresh;
        _celebration?.Kill();
    }

    private void OnDestroy()
    {
        _effect?.Release();
    }

    private void Update()
    {
        // 터진 금종이와 동전이 모두 떨어질 때까지 진행
        if (!_frontLayer.gameObject.activeSelf)
        {
            return;
        }

        _effectTime += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        _effect.AdvanceTo(_effectTime);
        if (_effectTime >= SaleEffect.Duration)
        {
            SetEffectVisible(false);
        }
    }

    private void Refresh()
    {
        // 엔딩과 불러올 수 없는 세이브에서만 표시
        var isEnding = _runner.Screen == GameScreen.Ending;
        var isBroken = _runner.Screen == GameScreen.BrokenSave;
        _panel.SetActive(isEnding || isBroken);
        _clearRoot.SetActive(isEnding);
        _brokenRoot.SetActive(isBroken);
        _messageText.text = _runner.Message ?? (_runner.IsSaveFailed ? "저장 실패" : "");
        foreach (var button in _newGameButtons.Concat(_signOutButtons))
        {
            button.interactable = !_runner.IsBusy;
        }

        // 새 결과일 때만 내용을 채우고, 방금 클리어했으면 축하 연출
        if (!isEnding)
        {
            _celebration?.Kill();
            SetEffectVisible(false);
            _result = null;
            return;
        }

        if (_result != _runner.ClearResult)
        {
            _result = _runner.ClearResult;
            ShowResult();
            if (_runner.IsJustCleared)
            {
                PlayCelebration();
            }
        }
    }

    private void ShowResult()
    {
        // 최고 카드의 이름과 등급 및 시세, 5등급 이상을 못 뽑은 판이면 뒷면으로 두기
        var best = _result.BestCard;
        var row = best == null ? null : _runner.Spec.Grades.FirstOrDefault(grade => grade.Grade == best.Grade);
        _captionText.text = row == null ? "" : "이번 판 최고의 카드";
        _nameText.text = row == null ? "" : CardNames.Find(best.Card.Id) ?? row.Label;
        _gradeText.text = row == null ? "" : $"{row.Label} ★{best.Grade}";
        _priceText.text = row == null ? "" : MoneyText.Format(best.MarketPrice);
        _cardBack.SetActive(row == null);
        _cardImage.enabled = false;
        if (row != null)
        {
            LoadImageAsync(best.Card.Id).Forget();
        }

        // 도감과 팩, 누적 판매
        _dexText.text = $"{_result.RegisteredCount}/{_result.CardCount}";
        _packText.text = $"{_result.CompletedPackCount}개";
        _salesText.text = MoneyText.Format(_result.TotalSales);
        _stampText.text = _result.IsSalesEnding ? "판매 목표 달성" : "도감 완성";

        // 연출이 끝난 자리
        _light.color = new Color(_light.color.r, _light.color.g, _light.color.b, 1f);
        _title.localScale = Vector3.one;
        _card.anchoredPosition = _cardPosition;
        _card.localScale = Vector3.one;
        _receipt.anchoredPosition = _receiptPosition;
        _stamp.transform.localScale = Vector3.one;
        _stamp.alpha = 1f;
        _clearActions.alpha = 1f;
        _clearActions.interactable = true;
        _clearActions.blocksRaycasts = true;
        _skipButton.gameObject.SetActive(false);
    }

    private async UniTaskVoid LoadImageAsync(string cardId)
    {
        // 작은 이미지를 먼저 보이고 큰 이미지로 교체, 받는 동안 결과가 바뀌었으면 버리기
        var result = _result;
        for (int i = 0; i < 2; i++)
        {
            var texture = await CardImages.LoadAsync(cardId, i == 1, destroyCancellationToken);
            if (texture != null && result == _result)
            {
                _cardImage.texture = texture;
                _cardImage.enabled = true;
            }
        }
    }

    private void PlayCelebration()
    {
        // 처음 모습: 불 꺼진 무대와 아직 나오지 않은 카드, 제목, 영수증
        var hasBest = _result.BestCard != null;
        _light.color = new Color(_light.color.r, _light.color.g, _light.color.b, 0f);
        _title.localScale = Vector3.zero;
        _card.anchoredPosition = _cardPosition + new Vector2(0f, 1100f);
        _cardBack.SetActive(true);
        _receipt.anchoredPosition = _receiptPosition + new Vector2(0f, _receipt.rect.height);
        _salesText.text = MoneyText.Format(0m);
        _stamp.alpha = 0f;
        _clearActions.alpha = 0f;
        _clearActions.interactable = false;
        _clearActions.blocksRaycasts = false;
        _skipButton.gameObject.SetActive(true);

        // 조명이 켜지고 카드가 뒷면으로 내려와 뒤집히기
        _celebration?.Kill();
        _celebration = DOTween.Sequence().SetUpdate(true)
            .Insert(0f, _light.DOFade(1f, 0.3f))
            .Insert(CardTime, _card.DOAnchorPos(_cardPosition, FlipTime - CardTime).SetEase(Ease.OutCubic));
        if (hasBest)
        {
            _celebration
                .Insert(FlipTime, _card.DOScaleX(0f, 0.12f).SetEase(Ease.InQuad))
                .InsertCallback(FlipTime + 0.12f, () =>
                {
                    _cardBack.SetActive(false);
                    SoundPlayer.Play(Sound.CardFlip);
                })
                .Insert(FlipTime + 0.12f, _card.DOScaleX(1f, 0.16f).SetEase(Ease.OutQuad));
        }

        // 제목이 튀어나오며 금종이와 동전 터뜨리기
        _celebration
            .InsertCallback(TitleTime, Burst)
            .Insert(TitleTime, _title.DOScale(1f, 0.25f).From(1.5f, false).SetEase(Ease.OutBack));

        // 영수증이 위에서 뽑혀 나오며 금액이 오르고 도장 찍기
        var amount = 0f;
        _celebration
            .Insert(ReceiptTime, _receipt.DOAnchorPos(_receiptPosition, 0.7f).SetEase(Ease.Linear))
            .InsertCallback(ReceiptTime, () => SoundPlayer.Play(Sound.SaleCount))
            .Insert(ReceiptTime + 0.2f, DOTween.To(() => amount, value =>
            {
                amount = value;
                _salesText.text = MoneyText.Format(value >= 1f ? _result.TotalSales : _result.TotalSales * (decimal)value);
            }, 1f, 0.8f).SetEase(Ease.OutCubic))
            .Insert(StampTime, _stamp.DOFade(1f, 0.05f))
            .Insert(StampTime, _stamp.transform.DOScale(1f, 0.14f).From(1.8f, false).SetEase(Ease.InQuad))
            .InsertCallback(StampTime + 0.14f, () => SoundPlayer.Play(Sound.SaleDone));

        // 끝난 뒤에만 버튼 누르기 허용
        _celebration
            .Insert(ButtonTime, _clearActions.DOFade(1f, 0.2f))
            .OnComplete(FinishCelebration);
    }

    private void Burst()
    {
        // 카드 뒤와 앞에 금종이와 동전 뿌리기
        SoundPlayer.Play(Sound.GameClear);
        if (_effect == null)
        {
            _effect = new SaleEffect();
            _backLayer.texture = _effect.BackTexture;
            _frontLayer.texture = _effect.FrontTexture;
        }

        _effect.StartBurst();
        _effectTime = SaleEffect.Done;
        SetEffectVisible(true);
    }

    private void Skip()
    {
        // 화면을 누르면 결과를 바로 모두 표시
        _celebration?.Complete(true);
    }

    private void FinishCelebration()
    {
        _clearActions.interactable = true;
        _clearActions.blocksRaycasts = true;
        _skipButton.gameObject.SetActive(false);
    }

    private void SetEffectVisible(bool isVisible)
    {
        _backLayer.gameObject.SetActive(isVisible);
        _frontLayer.gameObject.SetActive(isVisible);
    }
}
