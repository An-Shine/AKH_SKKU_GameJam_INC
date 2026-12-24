using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 도감 한 칸, 등록한 카드는 그림으로 빈 칸은 등급 색과 약자로 표시
public sealed class DexSlotView : MonoBehaviour
{
    [SerializeField] private Image _frame;
    [SerializeField] private Button _button;
    [SerializeField] private CardFace _face;
    [SerializeField] private Image _gradePlate;
    [SerializeField] private TMP_Text _gradeLabel;
    [SerializeField] private Sprite _normalFrame;
    [SerializeField] private Sprite _hitFrame;

    // 도감 편집 중에만 보이는 오른쪽 위 X
    [SerializeField] private Button _removeButton;

    // card: 등록한 카드, 빈 칸이면 null / onRemove: 도감 편집 중이 아니면 null
    public void Show(CardCandidate? card, GradeRow grade, bool isHit, Action onClick, Action onRemove)
    {
        var isRegistered = card.HasValue;

        // 히트 등급은 등록 전부터 금색 테두리
        _frame.sprite = isHit ? _hitFrame : _normalFrame;
        _gradePlate.gameObject.SetActive(!isRegistered);
        _gradePlate.color = CardFace.ColorOf(grade.DisplayColor);
        _gradeLabel.text = grade.Label;

        // 등록한 카드만 그림을 받고 누르면 확대
        _button.interactable = isRegistered;
        _button.onClick.RemoveAllListeners();
        _face.gameObject.SetActive(isRegistered);
        if (isRegistered)
        {
            _face.Show(card.Value, grade, true, false);
            _button.onClick.AddListener(() => onClick());
        }

        // 편집 중인 등록 카드에만 X 표시
        var canRemove = isRegistered && onRemove != null;
        _removeButton.gameObject.SetActive(canRemove);
        _removeButton.onClick.RemoveAllListeners();
        if (canRemove)
        {
            _removeButton.onClick.AddListener(() => onRemove());
        }
    }
}
