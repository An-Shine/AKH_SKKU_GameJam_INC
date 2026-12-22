using UnityEngine;

// 좌우 패널의 드롭 판정과 카드 겹침 배치
public sealed class PrototypeDropZoneView : MonoBehaviour
{
    [SerializeField] private RectTransform _cardsRoot;
    [SerializeField] private PrototypeSaleBasketView _saleBasket;

    private RectTransform _dropRect;
    private int _placedCount;

    private void Awake()
    {
        // 패널 경계와 수용 장수 초기화
        _dropRect = GetComponent<RectTransform>();
        _placedCount = 0;
    }

    public bool Contains(Vector2 screenPosition)
    {
        // Overlay Canvas의 포인터 기준 패널 포함 판정
        return RectTransformUtility.RectangleContainsScreenPoint(_dropRect, screenPosition, null);
    }

    public void AcceptCard(PrototypeCardView card)
    {
        // 판매 구역의 목록과 합계 처리 연결
        if (_saleBasket)
        {
            _saleBasket.AddCard(card);
            return;
        }
        // 반복되는 겹침 위치에 원본 카드 보존
        // shortcut: 오래된 카드는 가려짐, 카드 목록 조회가 필요할 때 스크롤로 교체
        int offset = _placedCount % 8;
        card.Place(_cardsRoot, new Vector2(offset * 10f - 35f, offset * -10f + 35f));
        _placedCount++;
    }
}
