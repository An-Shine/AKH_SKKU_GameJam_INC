using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 판매 바구니의 두 열 목록과 합계 및 정산, 카드 확대 표시
public sealed class SaleBasketView : MonoBehaviour
{
    [SerializeField] private GameRunner _runner;
    [SerializeField] private RectTransform _content;
    [SerializeField] private RectTransform _rowTemplate;
    [SerializeField] private RectTransform _itemTemplate;
    [SerializeField] private ScrollRect _scrollRect;
    [SerializeField] private Button _sellTab;
    [SerializeField] private Button _insightTab;
    [SerializeField] private Button _sellButton;
    [SerializeField] private TMP_Text _sellButtonLabel;
    [SerializeField] private TMP_Text _totalLabel;
    [SerializeField] private TMP_Text _amountLabel;

    // 바구니가 비었을 때의 안내
    [SerializeField] private GameObject _emptyHint;

    // 고른 탭과 고르지 않은 탭의 그림과 글자색
    [SerializeField] private TMP_Text _sellTabLabel;
    [SerializeField] private TMP_Text _insightTabLabel;
    [SerializeField] private Sprite _selectedTab;
    [SerializeField] private Sprite _unselectedTab;
    [SerializeField] private Color _selectedTextColor = new Color(0.23f, 0.11f, 0.14f);
    [SerializeField] private Color _unselectedTextColor = new Color(1f, 0.88f, 0.78f);
    [SerializeField] private Button _previewButton;
    [SerializeField] private CardFace _previewFace;
    [SerializeField] private GradeTagView _previewGradeTag;
    [SerializeField] private TMP_Text _previewLabel;
    [SerializeField] private SaleResultView _saleResult;

    private Game _game;
    private RectTransform _lastRow;
    private int _shownCount;
    private bool _isInsight;

    public bool IsPreviewOpen => _previewButton.gameObject.activeSelf;

    private void Awake()
    {
        // 목록 원본 숨기기
        _rowTemplate.gameObject.SetActive(false);
        _itemTemplate.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        // 버튼과 화면 갱신 연결, 판매 탭부터 시작
        _sellTab.onClick.AddListener(SelectSell);
        _insightTab.onClick.AddListener(SelectInsight);
        _sellButton.onClick.AddListener(SellAll);
        _previewButton.onClick.AddListener(ClosePreview);
        _runner.Changed += Refresh;
        SelectSell();
        Refresh();
    }

    private void OnDisable()
    {
        // 연결 해제
        _sellTab.onClick.RemoveListener(SelectSell);
        _insightTab.onClick.RemoveListener(SelectInsight);
        _sellButton.onClick.RemoveListener(SellAll);
        _previewButton.onClick.RemoveListener(ClosePreview);
        _runner.Changed -= Refresh;
        _saleResult.Hide();
    }

    private void Refresh()
    {
        // 플레이 중에만 갱신
        if (_runner.Screen != GameScreen.Playing)
        {
            _saleResult.Hide();
            return;
        }

        if (_game != _runner.Game)
        {
            _saleResult.Hide();
        }
        else if (_game.IsBasketOverLimit)
        {
            // 상한을 넘긴 카드까지 저절로 판매, 정산 알림에서 빈 바구니로 다시 갱신
            SellAll();
            return;
        }

        // 바구니는 뒤에 쌓이거나 통째로 비므로, 줄었거나 판이 바뀌었을 때만 처음부터 다시 그리기
        var basket = _runner.Game.Dex.SellBasket;
        if (_game != _runner.Game || basket.Count < _shownCount)
        {
            ClearItems();
            _game = _runner.Game;
        }

        var hasNew = _shownCount < basket.Count;
        while (_shownCount < basket.Count)
        {
            AddItem(basket[_shownCount]);
        }

        if (hasNew)
        {
            // 행 크기 갱신 후 현재 스크롤 위치의 유효 범위 유지
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
        }

        _totalLabel.text = $"{basket.Count}/{Game.MaxBasketCards}장";
        _amountLabel.text = MoneyText.Format(_game.SellBasketAmount);

        // 합계는 카드값만, 팔 때 더해지는 도감 완성 보너스는 판매 버튼에 표시
        var bonusRate = _game.CompletionBonusRate;
        _sellButtonLabel.text = "판매" + (bonusRate > 0m
            ? $" <color=#{ColorUtility.ToHtmlStringRGB(_amountLabel.color)}>{MoneyText.FormatBonus(bonusRate)}</color>" : "");
        _emptyHint.SetActive(basket.Count == 0);
        _sellButton.interactable = basket.Count > 0;
    }

    private void AddItem(OpenedCard card)
    {
        // 두 장마다 행 생성, 마지막 한 장도 첫 번째 칸 너비 유지
        if (_shownCount % 2 == 0)
        {
            _lastRow = Instantiate(_rowTemplate, _content);
            _lastRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            _lastRow.gameObject.SetActive(true);
        }

        var item = Instantiate(_itemTemplate, _lastRow);
        var rowLayout = _lastRow.GetComponent<HorizontalLayoutGroup>();
        var itemLayout = item.GetComponent<LayoutElement>();
        itemLayout.minWidth = itemLayout.preferredWidth = (_content.rect.width - rowLayout.padding.horizontal - rowLayout.spacing) / 2f;
        itemLayout.flexibleWidth = 0f;
        item.gameObject.SetActive(true);

        // 카드 이미지와 한 장 가격
        item.GetComponentInChildren<CardFace>().Show(card.Card, GradeOf(card), true, false);
        item.Find("Price").GetComponent<TMP_Text>().text = MoneyText.Format(_game.CardValue(card.Card.Id));
        item.GetComponent<Button>().onClick.AddListener(() => Preview(card));
        _shownCount++;
    }

    private GradeRow GradeOf(OpenedCard card)
    {
        // 기획 표에서 등급 색과 약자 찾기
        return _runner.Spec.Grades.First(row => row.Grade == card.Grade);
    }

    private void ClearItems()
    {
        // 행 제거와 스크롤 초기화
        ClosePreview();
        for (int i = _content.childCount - 1; i >= 0; i--)
        {
            var row = _content.GetChild(i).gameObject;
            row.SetActive(false);
            Destroy(row);
        }

        _shownCount = 0;
        _scrollRect.StopMovement();
        _scrollRect.verticalNormalizedPosition = 1f;
    }

    private void SelectSell()
    {
        // 판매 탭 선택과 확대 종료
        _isInsight = false;
        ClosePreview();
        RefreshTabs();
    }

    private void SelectInsight()
    {
        // 카드 선택으로 확대 가능한 확인 탭 전환
        _isInsight = true;
        RefreshTabs();
    }

    private void RefreshTabs()
    {
        // 고른 탭만 종이와 이어진 밝은 그림 적용
        _sellTab.image.sprite = _isInsight ? _unselectedTab : _selectedTab;
        _insightTab.image.sprite = _isInsight ? _selectedTab : _unselectedTab;
        _sellTabLabel.color = _isInsight ? _unselectedTextColor : _selectedTextColor;
        _insightTabLabel.color = _isInsight ? _selectedTextColor : _unselectedTextColor;
    }

    private void Preview(OpenedCard card)
    {
        // 확인 탭에서만 확대, 등급과 이름, 가격도 표시
        if (_isInsight)
        {
            SoundPlayer.Play(Sound.Click);
            _previewButton.gameObject.SetActive(true);
            _previewFace.Show(card.Card, GradeOf(card), true, true);
            _previewGradeTag.Show(GradeOf(card), !card.Card.IsUnknown);
            _previewLabel.text = CardText.NameAndPrice(card.Card.Id, _game.CardValue(card.Card.Id));
        }
    }

    private void ClosePreview()
    {
        // 목록과 스크롤 위치를 유지한 확대 화면 종료
        _previewButton.gameObject.SetActive(false);
    }

    private void SellAll()
    {
        // 정산으로 비워지기 전 실제 판매 장수와 카드값, 보너스 보관
        if (_runner.Screen != GameScreen.Playing || _runner.Game == null)
        {
            return;
        }
        int cardCount = _runner.Game.Dex.SellBasket.Count;
        if (cardCount == 0)
        {
            return;
        }

        // 카드값과 보너스, 실제 지급액으로 결과 표시, 엔딩 화면에서는 생략
        decimal baseAmount = _runner.Game.SellBasketAmount;
        decimal bonusRate = _runner.Game.CompletionBonusRate;
        decimal amount = _runner.Settle();
        if (amount > 0m && _runner.Screen == GameScreen.Playing)
        {
            _saleResult.Show(cardCount, baseAmount, bonusRate, amount);
        }
    }
}
