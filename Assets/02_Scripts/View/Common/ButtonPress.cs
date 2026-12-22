using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 버튼을 누르는 동안 글자도 눌린 그림에 맞춰 내리기
[RequireComponent(typeof(Button))]
public sealed class ButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private const float PressedOffset = 4f;

    [SerializeField] private RectTransform _content;

    private bool _isPressed;

    private void OnDisable()
    {
        SetPressed(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        SetPressed(GetComponent<Button>().IsInteractable());
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        SetPressed(false);
    }

    private void SetPressed(bool isPressed)
    {
        // 바뀔 때만 한 번 이동
        if (_isPressed != isPressed)
        {
            _isPressed = isPressed;
            _content.anchoredPosition += new Vector2(0f, isPressed ? -PressedOffset : PressedOffset);
        }
    }
}
