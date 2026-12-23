using UnityEngine;
using UnityEngine.EventSystems;

// 팩 그림에 마우스가 올라오고 나가는 것을 팩 안내판에 전달
public sealed class PackTipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private PackTipView _tip;
    [SerializeField] private int _packIndex;

    public void OnPointerEnter(PointerEventData eventData)
    {
        // 이 팩을 가리키는 안내판 열기
        _tip.Show(_packIndex, (RectTransform)transform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // 이 팩의 안내판만 닫기
        _tip.Hide(_packIndex);
    }
}
