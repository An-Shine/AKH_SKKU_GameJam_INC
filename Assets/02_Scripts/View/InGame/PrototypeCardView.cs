using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 데이터 없는 카드의 공개 입력과 좌우 드래그 처리
public sealed class PrototypeCardView : MonoBehaviour, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private PrototypeTableView _owner;
    private Image _image;
    private RectTransform _rectTransform;
    private RectTransform _dragLayer;
    private Transform _originParent;
    private int _originSiblingIndex;
    private Vector2 _originPosition;
    private Vector3 _originScale;
    private Vector2 _pointerOffset;
    private bool _isFaceUp;
    private bool _isDragging;
    private bool _isPlaced;

    public decimal Price { get; private set; }

    public void Initialize(PrototypeTableView owner, decimal price = 1m)
    {
        // 복제 카드의 입력 대상과 뒷면 준비
        _owner = owner;
        Price = price;
        _image = GetComponent<Image>();
        _rectTransform = GetComponent<RectTransform>();
        _image.color = new Color(0.24f, 0.32f, 0.48f);
        SetInputEnabled(false);
    }

    public void SetInputEnabled(bool inputEnabled)
    {
        // 맨 윗장 이외 카드의 raycast 차단
        _image.raycastTarget = inputEnabled;
    }

    public void ShowFront()
    {
        // 카드 정보 없이 앞면 단색 표시
        _isFaceUp = true;
        _image.color = new Color(0.9f, 0.88f, 0.78f);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // 드래그 종료와 우클릭의 공개 입력 제외
        if (eventData.button != PointerEventData.InputButton.Left || eventData.dragging ||
            _isDragging || _isPlaced || _isFaceUp)
        {
            return;
        }
        _owner.RevealCard(this);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // 공개된 미배치 카드의 드래그 승인
        if (eventData.button != PointerEventData.InputButton.Left || !_isFaceUp || _isPlaced)
        {
            return;
        }
        _dragLayer = _owner.BeginCardDrag(this);
        if (!_dragLayer)
        {
            return;
        }

        // 원위치 저장과 포인터 오프셋 유지
        _originParent = transform.parent;
        _originSiblingIndex = transform.GetSiblingIndex();
        _originPosition = _rectTransform.anchoredPosition;
        _originScale = transform.localScale;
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
        // 한 번의 종료 이벤트만 컨트롤러로 전달
        if (!_isDragging)
        {
            return;
        }
        _isDragging = false;
        _owner.FinishCardDrag(this, eventData.position);
    }

    public void RestorePosition()
    {
        // 부모와 표시 순서 및 배치 복구
        _isDragging = false;
        transform.SetParent(_originParent, false);
        transform.SetSiblingIndex(_originSiblingIndex);
        _rectTransform.anchoredPosition = _originPosition;
        transform.localScale = _originScale;
    }

    public void Place(RectTransform parent, Vector2 position)
    {
        // 수용 카드의 입력 종료와 구역 배치
        _isPlaced = true;
        _isDragging = false;
        SetInputEnabled(false);
        transform.SetParent(parent, false);
        transform.localScale = Vector3.one * 0.7f;
        _rectTransform.anchoredPosition = position;
    }

    private void OnDisable()
    {
        // 드래그 도중 비활성화의 잠금 해제
        if (_isDragging && _owner)
        {
            _owner.CancelCardDrag(this);
        }
    }
}
