using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 팩 목록의 가격과 해금 상태 및 구매, Fever 게이지, 접기 버튼과 중단 가능한 좌우 슬라이드
public sealed class PackPanelView : MonoBehaviour
{
    private const float UnlockSeconds = 0.4f;
    private const float FeverFillSeconds = 0.25f;
    private const float FeverPulseSeconds = 0.5f;
    private const float FeverGlowMinAlpha = 0.35f;

    // 게이지 안쪽의 도트 칸 수
    private const float FeverFillSteps = 40f;

    [SerializeField] private GameRunner _runner;
    [SerializeField] private RectTransform _panel;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private Button _toggleButton;
    [SerializeField] private TMP_Text _toggleLabel;
    [SerializeField] private RectTransform _collection;
    [SerializeField] private float _collectionCollapsedX = 200f;

    // 팩 순서대로 한 줄씩
    [SerializeField] private TMP_Text[] _nameLabels;
    [SerializeField] private TMP_Text[] _gradeLabels;
    [SerializeField] private TMP_Text[] _priceLabels;
    [SerializeField] private Button[] _buyButtons;
    [SerializeField] private TMP_Text[] _buyLabels;
    [SerializeField] private Image[] _packImages;

    // 해금 전 줄을 어둡게 덮는 이미지
    [SerializeField] private Image[] _lockCovers;

    // 구매 버튼 아래 Fever 게이지와 채움, 숫자, 가득 찼을 때의 빛
    [SerializeField] private GameObject[] _feverGauges;
    [SerializeField] private Image[] _feverFills;
    [SerializeField] private TMP_Text[] _feverLabels;
    [SerializeField] private Image[] _feverGlows;

    // 누를 수 없는 이유마다 다른 버튼 그림
    [SerializeField] private Sprite _shortMoneySprite;
    [SerializeField] private Sprite _lockedSprite;
    [SerializeField] private Color _dexColor = new Color(0.18f, 0.48f, 0.29f);
    [SerializeField] private Color _unlockColor = new Color(0.54f, 0.11f, 0.14f);
    [SerializeField] private Color _lockedPackColor = new Color(0.55f, 0.42f, 0.38f);

    private UnityAction[] _buyActions;
    private Tween _slide;
    private Tween _collectionSlide;
    private Game _game;
    private bool[] _wasUnlocked;
    private float _openX;
    private float _collectionOpenX;
    private bool _isCollapsed;

    private void Awake()
    {
        // 열린 위치 저장과 팩마다 구매 입력 준비
        _openX = _panel.anchoredPosition.x;
        if (_collection)
        {
            _collectionOpenX = _collection.anchoredPosition.x;
        }
        _toggleLabel.text = "<";
        _wasUnlocked = new bool[_buyButtons.Length];
        _buyActions = new UnityAction[_buyButtons.Length];
        for (int i = 0; i < _buyButtons.Length; i++)
        {
            int packIndex = i;
            _buyActions[i] = () => _runner.TryBuy(packIndex);
        }
    }

    private void OnEnable()
    {
        // 버튼과 화면 갱신 연결
        _toggleButton.onClick.AddListener(Toggle);
        for (int i = 0; i < _buyButtons.Length; i++)
        {
            _buyButtons[i].onClick.AddListener(_buyActions[i]);
        }

        _runner.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // 연결과 잔여 트윈 정리
        _toggleButton.onClick.RemoveListener(Toggle);
        for (int i = 0; i < _buyButtons.Length; i++)
        {
            _buyButtons[i].onClick.RemoveListener(_buyActions[i]);
        }

        _runner.Changed -= Refresh;
        _slide?.Kill();
        _collectionSlide?.Kill();
        for (int i = 0; i < _feverGlows.Length; i++)
        {
            _feverFills[i].DOKill();
            ShowFeverGlow(i, false);
        }
    }

    private void Refresh()
    {
        // 플레이 중에만 갱신
        if (_runner.Screen != GameScreen.Playing)
        {
            return;
        }

        // 해금 전에는 필요한 누적 판매액, 해금 뒤에는 도감에 모은 비율 표시
        var game = _runner.Game;
        var isNewGame = _game != game;
        _game = game;

        // 새로 시작하면 맨 위부터, 첫 팩 안내 중에는 가리킨 줄이 밀려나지 않게 고정
        if (isNewGame)
        {
            _scroll.content.anchoredPosition = Vector2.zero;
        }

        _scroll.enabled = !game.IsTutorialPending(Tutorial.FirstPack);
        for (int i = 0; i < _buyButtons.Length; i++)
        {
            var price = game.Packs[i].Price;
            var isUnlocked = game.IsUnlocked(i);
            _nameLabels[i].text = _runner.Spec.Packs[i].Name;
            _priceLabels[i].text = MoneyText.Format(price.Price);
            _gradeLabels[i].text = isUnlocked
                ? "도감 " + DexPercent(game, i) + "%"
                : "해금 " + MoneyText.Format(price.UnlockCost.GetValueOrDefault());
            _gradeLabels[i].color = isUnlocked ? _dexColor : _unlockColor;
            _buyButtons[i].interactable = isUnlocked && game.Money >= price.Price && game.Reservations.Count < Economy.MaxReservations;
            _buyLabels[i].text = isUnlocked ? "구매" : "잠김";
            var sprites = _buyButtons[i].spriteState;
            sprites.disabledSprite = isUnlocked ? _shortMoneySprite : _lockedSprite;
            _buyButtons[i].spriteState = sprites;
            ShowFever(i, isUnlocked, isNewGame ? 0f : FeverFillSeconds);
            if (isNewGame || _wasUnlocked[i] != isUnlocked)
            {
                ShowLock(i, !isUnlocked, isNewGame ? 0f : UnlockSeconds);
            }

            _wasUnlocked[i] = isUnlocked;
        }
    }

    private int DexPercent(Game game, int packIndex)
    {
        // 다 모았을 때만 100%가 되게 내림
        var cards = game.Packs[packIndex].Cards;
        return _runner.Spec.Grades.Sum(row => game.Dex.RegisteredCount(cards, row.Grade)) * 100
            / _runner.Spec.Grades.Sum(row => cards.DexCountOf(row.Grade));
    }

    private void ShowFever(int packIndex, bool isUnlocked, float seconds)
    {
        // 해금한 팩만 게이지를 도트 칸 단위로 채우고, 가득 차면 숫자 대신 확정 표시
        var count = _game.FeverCount(packIndex);
        var limit = _game.FeverLimit(packIndex);
        var isFull = _game.IsFeverFull(packIndex);
        var isShown = isUnlocked && limit > 0;
        _feverGauges[packIndex].SetActive(isShown);
        ShowFeverGlow(packIndex, isShown && isFull);
        if (!isShown)
        {
            return;
        }

        _feverLabels[packIndex].text = isFull ? "확정!" : count + "/" + limit;
        _feverFills[packIndex].DOKill();
        _feverFills[packIndex].DOFillAmount(Mathf.Round(FeverFillSteps * count / limit) / FeverFillSteps, seconds).SetUpdate(true);
    }

    private void ShowFeverGlow(int packIndex, bool isOn)
    {
        // 켜고 끌 때만 깜빡임을 새로 시작하거나 정리
        var glow = _feverGlows[packIndex];
        if (glow.enabled == isOn)
        {
            return;
        }

        glow.DOKill();
        glow.enabled = isOn;
        if (isOn)
        {
            glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, 1f);
            glow.DOFade(FeverGlowMinAlpha, FeverPulseSeconds).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
        }
    }

    private void ShowLock(int packIndex, bool isLocked, float seconds)
    {
        // 해금되면 덮개가 걷히며 팩이 밝아지기
        _lockCovers[packIndex].DOKill();
        _packImages[packIndex].DOKill();
        _lockCovers[packIndex].DOFade(isLocked ? 1f : 0f, seconds).SetUpdate(true);
        _packImages[packIndex].DOColor(isLocked ? _lockedPackColor : Color.white, seconds).SetUpdate(true);
    }

    private void Toggle()
    {
        // 진행 중 슬라이드를 현재 위치에서 반대 방향으로 전환
        _isCollapsed = !_isCollapsed;
        _toggleLabel.text = _isCollapsed ? ">" : "<";
        _slide?.Kill();
        float target = _isCollapsed ? -_panel.rect.width : _openX;
        _slide = _panel.DOAnchorPosX(target, 0.24f).SetEase(Ease.OutCubic).SetUpdate(true);
        if (_collection)
        {
            // 상점 접힘 상태에 맞춰 도감 버튼도 함께 이동
            _collectionSlide?.Kill();
            float collectionTarget = _isCollapsed ? _collectionCollapsedX : _collectionOpenX;
            _collectionSlide = _collection.DOAnchorPosX(collectionTarget, 0.24f).SetEase(Ease.OutCubic).SetUpdate(true);
        }
    }
}
