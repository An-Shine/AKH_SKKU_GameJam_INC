using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 판매 카드의 두 열 목록과 합계 및 중앙 확대 표시
public sealed class PrototypeSaleBasketView : MonoBehaviour
{
    private const decimal StartingMoney = 9999m;

    [SerializeField] private RectTransform _content;
    [SerializeField] private RectTransform _rowTemplate;
    [SerializeField] private RectTransform _itemTemplate;
    [SerializeField] private ScrollRect _scrollRect;
    [SerializeField] private Button _sellTab;
    [SerializeField] private Button _insightTab;
    [SerializeField] private Button _sellButton;
    [SerializeField] private TMP_Text _totalLabel;
    [SerializeField] private TMP_Text _sellLabel;
    [SerializeField] private TMP_Text _salesLabel;
    [SerializeField] private TMP_Text _moneyLabel;
    [SerializeField] private Button _previewButton;

    private readonly List<PrototypeCardView> _cards = new List<PrototypeCardView>();
    private decimal _total;
    private decimal _totalSales;
    private bool _isInsight;

    public bool IsPreviewOpen => _previewButton.gameObject.activeSelf;

    private void Awake()
    {
        // 빈 목록과 기본 판매 탭 준비
        _rowTemplate.gameObject.SetActive(false);
        _itemTemplate.gameObject.SetActive(false);
        _previewButton.gameObject.SetActive(false);
        _sellTab.onClick.AddListener(SelectSell);
        _insightTab.onClick.AddListener(SelectInsight);
        _sellButton.onClick.AddListener(SellAll);
        _previewButton.onClick.AddListener(ClosePreview);
        SelectSell();
        RefreshAmounts();
    }

    public void AddCard(PrototypeCardView card)
    {
        // 같은 카드의 중복 판매 목록 등록 방지
        if (_cards.Contains(card))
        {
            return;
        }

        // 두 장마다 행 생성으로 세로 레이아웃 유지
        RectTransform row;
        if (_cards.Count % 2 == 0)
        {
            row = Instantiate(_rowTemplate, _content);
            // 마지막 한 장도 두 열 중 첫 번째 칸 너비 유지
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            row.gameObject.SetActive(true);
        }
        else
        {
            row = (RectTransform)_content.GetChild(_content.childCount - 1);
        }
        RectTransform item = Instantiate(_itemTemplate, row);
        var rowLayout = row.GetComponent<HorizontalLayoutGroup>();
        var itemLayout = item.GetComponent<LayoutElement>();
        float itemWidth = (_content.rect.width - rowLayout.padding.horizontal - rowLayout.spacing) / 2f;
        itemLayout.minWidth = itemLayout.preferredWidth = itemWidth;
        itemLayout.flexibleWidth = 0f;
        item.gameObject.SetActive(true);
        // 카드와 같은 항목 전체 너비를 기준으로 가격 중앙 정렬
        var priceLabel = item.Find("Price").GetComponent<TMP_Text>();
        priceLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
        priceLabel.rectTransform.anchorMax = Vector2.one;
        priceLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
        priceLabel.rectTransform.anchoredPosition = new Vector2(0f, -176f);
        priceLabel.rectTransform.sizeDelta = new Vector2(0f, 32f);
        priceLabel.text = FormatMoney(card.Price);
        card.Place(item, new Vector2(0f, 20f));
        card.transform.localScale = Vector3.one * 0.5f;
        item.GetComponent<Button>().onClick.AddListener(() => Preview(card));
        _cards.Add(card);
        _total += card.Price;
        RefreshAmounts();

        // 행 크기 갱신 후 현재 스크롤 위치의 유효 범위 유지
        LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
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
        // 현재 탭에만 선택 색상 적용
        _sellTab.image.color = _isInsight ? new Color(0.76f, 0.82f, 0.75f) : new Color(0.96f, 0.83f, 0.43f);
        _insightTab.image.color = _isInsight ? new Color(0.96f, 0.83f, 0.43f) : new Color(0.76f, 0.82f, 0.75f);
    }

    private void Preview(PrototypeCardView card)
    {
        // 확인 탭에서만 원본 이동 없이 같은 카드 외형 확대
        if (!_isInsight || !card)
        {
            return;
        }
        Image source = card.GetComponent<Image>();
        _previewButton.image.sprite = source.sprite;
        _previewButton.image.color = source.color;
        _previewButton.gameObject.SetActive(true);
    }

    private void ClosePreview()
    {
        // 목록 부모와 스크롤 위치를 유지한 확대 화면 종료
        _previewButton.gameObject.SetActive(false);
    }

    private void SellAll()
    {
        // 빈 목록의 중복 판매 차단
        if (_cards.Count == 0)
        {
            return;
        }

        // 임시 UI 정산과 목록 초기화
        ClosePreview();
        _totalSales += _total;
        _total = 0m;
        _cards.Clear();
        for (int i = _content.childCount - 1; i >= 0; i--)
        {
            GameObject row = _content.GetChild(i).gameObject;
            row.SetActive(false);
            Destroy(row);
        }
        _scrollRect.StopMovement();
        _scrollRect.verticalNormalizedPosition = 1f;
        RefreshAmounts();
    }

    private void RefreshAmounts()
    {
        // 판매 전 합계와 판매 후 누적액을 별도 텍스트로 동기화
        _totalLabel.text = "Total " + FormatMoney(_total);
        _sellLabel.text = "Sell all " + FormatMoney(_total);
        _salesLabel.text = "Sales " + FormatMoney(_totalSales);
        if (_moneyLabel)
        {
            // 테스트용 시작 보유금과 판매 수입의 합산 표시
            _moneyLabel.text = "Money " + FormatMoney(StartingMoney + _totalSales);
        }
        _sellButton.interactable = _cards.Count > 0;
    }

    private static string FormatMoney(decimal value)
    {
        // 달러 소수점 두 자리의 문화권 고정 표기
        return "$" + value.ToString("0.00", CultureInfo.InvariantCulture);
    }

    private void OnDestroy()
    {
        // 직접 등록한 버튼 입력 해제
        if (_sellTab)
        {
            _sellTab.onClick.RemoveListener(SelectSell);
        }
        if (_insightTab)
        {
            _insightTab.onClick.RemoveListener(SelectInsight);
        }
        if (_sellButton)
        {
            _sellButton.onClick.RemoveListener(SellAll);
        }
        if (_previewButton)
        {
            _previewButton.onClick.RemoveListener(ClosePreview);
        }
    }
}
