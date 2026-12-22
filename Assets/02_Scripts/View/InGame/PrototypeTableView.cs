using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 팩 개봉과 네모 카드 분류 흐름 제어
public sealed class PrototypeTableView : MonoBehaviour
{
    private const int CardsPerPack = 5;

    [SerializeField] private Button[] _buyButtons;
    [SerializeField] private Button _packButton;
    [SerializeField] private TMP_Text _packLabel;
    [SerializeField] private TMP_Text _flowHint;
    [SerializeField] private PrototypeCardView _cardTemplate;
    [SerializeField] private RectTransform _cardStack;
    [SerializeField] private RectTransform _dragLayer;
    [SerializeField] private PrototypeDropZoneView _sellBasketZone;
    [SerializeField] private PrototypeSaleBasketView _saleBasket;

    private readonly List<PrototypeCardView> _cards = new List<PrototypeCardView>();
    private UnityAction[] _buyActions;
    private PrototypeCardView _activeCard;
    private TableState _state;

    private enum TableState
    {
        Empty,
        PackPlaced,
        PackEnlarged,
        StackReady,
        FaceUp,
        Dragging
    }

    private void Awake()
    {
        // 필수 씬 참조 검사와 부분 실행 방지
        if (_buyButtons == null || _buyButtons.Length == 0 ||
            System.Array.Exists(_buyButtons, button => button == null) ||
            !_packButton || !_packLabel || !_flowHint || !_cardTemplate ||
            !_cardStack || !_dragLayer || !_sellBasketZone)
        {
            Debug.LogError("Prototype UI references are missing", this);
            enabled = false;
            return;
        }

        // 구매 입력 연결과 초기 빈 테이블 준비
        _buyActions = new UnityAction[_buyButtons.Length];
        for (int i = 0; i < _buyButtons.Length; i++)
        {
            int index = i;
            _buyActions[i] = () => BuyPack(index);
            _buyButtons[i].onClick.AddListener(_buyActions[i]);
        }
        _packButton.onClick.AddListener(ClickPack);
        _packButton.gameObject.SetActive(false);
        _cardTemplate.gameObject.SetActive(false);
        SetState(TableState.Empty, "Choose a pack on the left");
    }

    private void BuyPack(int index)
    {
        // 빈 테이블에서만 단일 팩 배치
        if (_state != TableState.Empty)
        {
            return;
        }
        SetState(TableState.PackPlaced, "Click the pack to enlarge");
        _packButton.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 260f);
        _packButton.image.color = index == 0 ? new Color(0.3f, 0.55f, 0.8f) :
            index == 1 ? new Color(0.65f, 0.4f, 0.75f) : new Color(0.7f, 0.55f, 0.25f);
        _packLabel.text = "PACK " + (index + 1);
        _packButton.gameObject.SetActive(true);
    }

    private void ClickPack()
    {
        // 첫 클릭의 즉시 확대
        if (_state == TableState.PackPlaced)
        {
            _packButton.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 420f);
            SetState(TableState.PackEnlarged, "Click again to open");
            return;
        }
        if (_state != TableState.PackEnlarged)
        {
            return;
        }

        // 데이터 없는 뒷면 카드 다섯 장 생성과 맨 윗장 지정
        _packButton.gameObject.SetActive(false);
        for (int i = 0; i < CardsPerPack; i++)
        {
            PrototypeCardView card = Instantiate(_cardTemplate, _cardStack);
            // 임시 UI 시험 가격으로 카드별 합계 확인
            card.Initialize(this, (i + 1) * 0.1m);
            card.GetComponent<RectTransform>().anchoredPosition = new Vector2(i * 10f, i * 10f);
            card.gameObject.SetActive(true);
            _cards.Add(card);
        }
        PrepareNextCard();
    }

    public void RevealCard(PrototypeCardView card)
    {
        // 현재 맨 윗장만 공개
        if (_state != TableState.StackReady || card != _activeCard)
        {
            return;
        }
        card.ShowFront();
        SetState(TableState.FaceUp, "Drag the card to the selling panel");
    }

    public RectTransform BeginCardDrag(PrototypeCardView card)
    {
        // 앞면인 현재 카드만 드래그 허용
        if (_state != TableState.FaceUp || card != _activeCard || (_saleBasket && _saleBasket.IsPreviewOpen))
        {
            return null;
        }
        SetState(TableState.Dragging, "Release inside a side panel");
        return _dragLayer;
    }

    public void FinishCardDrag(PrototypeCardView card, Vector2 screenPosition)
    {
        // 중복 종료와 다른 카드 입력 차단
        if (_state != TableState.Dragging || card != _activeCard)
        {
            return;
        }
        PrototypeDropZoneView zone = _sellBasketZone.Contains(screenPosition) ? _sellBasketZone : null;
        if (!zone)
        {
            CancelCardDrag(card);
            return;
        }

        // 구역 수용 완료 후 남은 카드와 구매 상태 갱신
        zone.AcceptCard(card);
        _cards.Remove(card);
        PrepareNextCard();
    }

    public void CancelCardDrag(PrototypeCardView card)
    {
        // 구역 밖 드롭 또는 입력 취소의 원위치 복구
        if (!isActiveAndEnabled || _state != TableState.Dragging || card != _activeCard)
        {
            return;
        }
        card.RestorePosition();
        SetState(TableState.FaceUp, "Drag the card to the selling panel");
    }

    private void PrepareNextCard()
    {
        // 마지막 카드 이후 구매 재개 또는 다음 뒷면 대기
        _activeCard = _cards.Count == 0 ? null : _cards[_cards.Count - 1];
        if (!_activeCard)
        {
            SetState(TableState.Empty, "Table clear! Choose another pack");
            return;
        }
        _activeCard.SetInputEnabled(true);
        SetState(TableState.StackReady, "Click the top card (" + _cards.Count + " left)");
    }

    private void SetState(TableState state, string hint)
    {
        // 상태에 따른 구매 버튼과 안내 동기화
        _state = state;
        _flowHint.text = hint;
        foreach (Button button in _buyButtons)
        {
            button.interactable = state == TableState.Empty;
        }
    }

    private void OnDestroy()
    {
        // 직접 등록한 리스너만 해제
        if (_buyActions == null)
        {
            return;
        }
        for (int i = 0; i < _buyActions.Length; i++)
        {
            if (_buyButtons[i])
            {
                _buyButtons[i].onClick.RemoveListener(_buyActions[i]);
            }
        }
        if (_packButton)
        {
            _packButton.onClick.RemoveListener(ClickPack);
        }
    }
}
