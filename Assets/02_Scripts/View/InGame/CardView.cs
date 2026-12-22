using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 작업대 카드 한 장의 뒤집기 입력과 히트 카드 드래그
public sealed class CardView : MonoBehaviour, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private CardFace _face;
    [SerializeField] private TMP_Text _priceLabel;

    private TableView _owner;
    private RectTransform _rectTransform;
    private RectTransform _dragLayer;
    private Transform _originParent;
    private Vector2 _originPosition;
    private Vector2 _pointerOffset;
    private string _priceText;
    private bool _isDragging;

    public OpenedCard Card { get; private set; }

    public bool IsFaceUp { get; private set; }

    public void Initialize(TableView owner, OpenedCard card, GradeRow grade, string priceText)
    {
        // 뒷면으로 놓고 맨 윗장이 될 때까지 입력 차단
        _owner = owner;
        Card = card;
        _priceText = priceText;
        _priceLabel.text = "";
        _rectTransform = GetComponent<RectTransform>();
        _face.Show(card.Card, grade, true, false);
        SetInputEnabled(false);
    }

    public void SetInputEnabled(bool inputEnabled)
    {
        // 맨 윗장 이외 카드의 raycast 차단
        GetComponent<Image>().raycastTarget = inputEnabled;
    }

    public void TurnUp()
    {
        // 앞면과 가격 표시
        IsFaceUp = true;
        _face.TurnUp();
        _priceLabel.text = _priceText;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // 드래그 종료와 우클릭의 뒤집기 입력 제외
        if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging && !IsFaceUp)
        {
            _owner.TurnUpCard(this);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // 보관과 판매를 고를 히트 카드만 드래그 승인
        if (eventData.button != PointerEventData.InputButton.Left || !_owner.CanDrag(this))
        {
            return;
        }

        // 원위치 저장과 포인터 오프셋 유지
        _dragLayer = _owner.DragLayer;
        _originParent = transform.parent;
        _originPosition = _rectTransform.anchoredPosition;
        transform.SetParent(_dragLayer, true);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _dragLayer, eventData.position, null, out Vector2 pointerPosition);
        _pointerOffset = _rectTransform.anchoredPosition - pointerPosition;
        _isDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        // Canvas 로컬 좌표를 통한 카드 이동
        if (!_isDragging)
        {
            return;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _dragLayer, eventData.position, null, out Vector2 pointerPosition);
        _rectTransform.anchoredPosition = pointerPosition + _pointerOffset;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // 한 번의 종료 이벤트만 작업대로 전달
        if (!_isDragging)
        {
            return;
        }

        // 구역 밖이면 맨 윗장이던 원위치로 복구
        _isDragging = false;
        if (!_owner.TryDropHit(this, eventData.position))
        {
            transform.SetParent(_originParent, false);
            _rectTransform.anchoredPosition = _originPosition;
        }
    }
}
