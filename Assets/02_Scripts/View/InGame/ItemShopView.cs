using System.Globalization;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 작업대의 자판기 버튼과 누르면 열리는 아이템 구매 화면
public sealed class ItemShopView : MonoBehaviour
{
    private const float ShowSeconds = 0.2f;
    private const float HideSeconds = 0.12f;
    private const float RevealSeconds = 0.4f;
    private const float HiddenScale = 0.96f;

    [SerializeField] private GameRunner _runner;
    [SerializeField] private Button _openButton;
    [SerializeField] private CanvasGroup _openGroup;
    [SerializeField] private CanvasGroup _panel;
    [SerializeField] private RectTransform _machine;
    [SerializeField] private Button _closeButton;
    [SerializeField] private TMP_Text _moneyLabel;

    // ShopItem 순서
    [SerializeField] private ItemSlotView[] _slots;

    private Game _game;

    private void Awake()
    {
        // 칸마다 파는 아이템 연결과 닫힌 상태로 시작
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = _slots[i];
            var item = (ShopItem)i;
            slot.BuyButton.onClick.AddListener(() => Buy(item, slot));
        }

        _panel.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        // 버튼과 화면 갱신 연결
        _openButton.onClick.AddListener(Open);
        _closeButton.onClick.AddListener(Close);
        _runner.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // 연결과 잔여 트윈 정리
        _openButton.onClick.RemoveListener(Open);
        _closeButton.onClick.RemoveListener(Close);
        _runner.Changed -= Refresh;
        _panel.DOKill();
        _machine.DOKill();
        _openGroup.DOKill();
        _panel.gameObject.SetActive(false);
    }

    private void Open()
    {
        // 플레이 중에만 작업대의 자판기 쪽에서 커지며 열기
        if (_runner.Screen != GameScreen.Playing)
        {
            return;
        }

        _panel.DOKill();
        _machine.DOKill();
        _panel.gameObject.SetActive(true);
        _panel.blocksRaycasts = true;
        _panel.alpha = 0f;
        _machine.localScale = Vector3.one * HiddenScale;
        _panel.DOFade(1f, ShowSeconds).SetUpdate(true);
        _machine.DOScale(1f, ShowSeconds).SetEase(Ease.OutCubic).SetUpdate(true);
        Refresh();
    }

    private void Close()
    {
        // 사라지는 동안에는 입력을 받지 않기
        _panel.DOKill();
        _panel.blocksRaycasts = false;
        _panel.DOFade(0f, HideSeconds).SetUpdate(true).OnComplete(() => _panel.gameObject.SetActive(false));
    }

    private void Buy(ShopItem item, ItemSlotView slot)
    {
        if (_runner.TryBuyItem(item))
        {
            slot.PlayBought();
        }
    }

    private void Refresh()
    {
        RefreshOpenButton();

        // 닫혀 있으면 생략하고, 다른 화면으로 넘어가면 바로 닫기
        if (!_panel.gameObject.activeSelf)
        {
            return;
        }

        if (_runner.Screen != GameScreen.Playing)
        {
            _panel.DOKill();
            _panel.gameObject.SetActive(false);
            return;
        }

        // 끝까지 산 아이템은 가격 대신 완료 표시
        var game = _runner.Game;
        _moneyLabel.text = MoneyText.Format(game.Money);
        for (int i = 0; i < _slots.Length; i++)
        {
            var item = (ShopItem)i;
            var level = game.ItemLevel(item);
            var price = ItemShop.NextPrice(item, level);
            var hasNext = price.HasValue && item != ShopItem.FeverBooster;
            _slots[i].Show(level, ValueText(item, 0), hasNext ? ValueText(item, 1) : null,
                price.HasValue ? "$" + price.Value.ToString("0", CultureInfo.InvariantCulture) : "완료", price <= game.Money);
        }
    }

    private void RefreshOpenButton()
    {
        // 자판기 안내가 나오기 전에는 버튼을 숨기고, 플레이 중에 열리면 서서히 등장
        var game = _runner.Game;
        var isOpen = game != null && !game.IsTutorialPending(Tutorial.ItemShop);
        var isNewGame = _game != game;
        _game = game;
        if (!isNewGame && _openGroup.blocksRaycasts == isOpen)
        {
            return;
        }

        _openGroup.blocksRaycasts = isOpen;
        _openGroup.DOKill();
        _openGroup.alpha = isOpen && isNewGame ? 1f : 0f;
        if (isOpen && !isNewGame)
        {
            _openGroup.DOFade(1f, RevealSeconds).SetUpdate(true);
        }
    }

    // added: 지금 단계에서 더 산 단계 수
    private string ValueText(ShopItem item, int added)
    {
        var game = _runner.Game;
        var level = game.ItemLevel(item) + added;
        switch (item)
        {
            case ShopItem.PiggyBank:
                // 도감 등록 수로 오른 금액까지 포함
                return "$" + (game.IncomePerInterval(_runner.Spec.PassiveIncome) + added * ItemShop.IncomePerLevel).ToString("0.##", CultureInfo.InvariantCulture);
            case ShopItem.RegularCustomer:
                return MoneyText.FormatBonus(level * ItemShop.SaleBonusPerLevel);
            case ShopItem.LuckyCharm:
                // 앞 4장에서 그 팩의 가장 높은 등급이 나올 확률, 비율은 모든 팩이 같음
                var grades = ItemShop.FrontGrades(game.Packs[0].Slots.FrontGrades, level);
                return ((decimal)grades.Count(grade => grade == grades.Max()) / grades.Count * 100m).ToString("0.#", CultureInfo.InvariantCulture) + "%";
            default:
                return "전체 피버 게이지 -1";
        }
    }
}
