using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 작업대 카드 한 장의 뒤집기 입력과 드래그, 이름과 가격 및 등급표 표시
public sealed class CardView : MonoBehaviour, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private CardFace _face;
    [SerializeField] private TMP_Text _infoLabel;

    // 카드 왼쪽 위에 걸친 등급표와 1등급부터의 그림
    [SerializeField] private Image _gradeTag;
    [SerializeField] private TMP_Text _gradeTagLabel;
    [SerializeField] private Sprite[] _gradeTagSprites;
    [SerializeField] private Color _darkTextColor = new Color(0.23f, 0.11f, 0.14f);

    private TableView _owner;
    private RectTransform _rectTransform;
    private RectTransform _dragLayer;
    private Transform _originParent;
    private Vector2 _originPosition;
    private Vector2 _pointerOffset;
    private string _infoText;
    private bool _isDragging;

    public OpenedCard Card { get; private set; }

    public bool IsFaceUp { get; private set; }

    public void Initialize(TableView owner, OpenedCard card, GradeRow grade, string infoText)
    {
        // 뒷면으로 놓고 맨 윗장이 될 때까지 입력 차단
        _owner = owner;
        Card = card;
        _infoText = infoText;
        _infoLabel.text = "";
        _rectTransform = GetComponent<RectTransform>();
        _face.Show(card.Card, grade, false, true);

        // 등급표는 뒤집을 때까지 숨기고, 밝은 회색·금색·프리즘에서는 어두운 글자 사용
        _gradeTag.gameObject.SetActive(false);
        _gradeTag.sprite = _gradeTagSprites[grade.Grade - 1];
        _gradeTagLabel.text = grade.Label;
        _gradeTagLabel.color = grade.Grade <= 2 || grade.Grade >= 7 ? _darkTextColor : Color.white;
        SetInputEnabled(false);
    }

    public void SetInputEnabled(bool inputEnabled)
    {
        // 맨 윗장 이외 카드의 raycast 차단
        GetComponent<Image>().raycastTarget = inputEnabled;
    }

    public void TurnUp()
    {
        // 앞면과 이름 및 가격 표시, 등급표는 이름이 나오는 등급만
        IsFaceUp = true;
        _face.TurnUp();
        _infoLabel.text = _infoText;
        _gradeTag.gameObject.SetActive(!string.IsNullOrEmpty(_infoText));
    }

    // 가격이 오르는 연출 동안 이름은 그대로 두고 가격만 교체
    public void ShowPrice(decimal value)
    {
        if (!string.IsNullOrEmpty(_infoText))
        {
            _infoLabel.text = CardText.NameAndPrice(Card.Card.Id, value);
        }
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
        // 등록과 판매를 고를 수 있는 카드만 드래그 승인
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
        SoundPlayer.Play(Sound.HitPickUp);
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
        if (!_owner.TryDrop(this, eventData.position))
        {
            transform.SetParent(_originParent, false);
            _rectTransform.anchoredPosition = _originPosition;
        }
    }
}
