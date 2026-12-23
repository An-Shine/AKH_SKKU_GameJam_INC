using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 카드 왼쪽 위에 걸친 등급표, 등급 색 바탕에 영어 약자 표시
public sealed class GradeTagView : MonoBehaviour
{
    [SerializeField] private Image _image;
    [SerializeField] private TMP_Text _label;

    // 1등급부터의 그림
    [SerializeField] private Sprite[] _sprites;
    [SerializeField] private Color _darkTextColor = new Color(0.23f, 0.11f, 0.14f);

    // isVisible: 등급을 보이지 않을 카드면 false
    public void Show(GradeRow grade, bool isVisible)
    {
        // 밝은 회색·금색·프리즘에서는 어두운 글자 사용
        gameObject.SetActive(isVisible);
        _image.sprite = _sprites[grade.Grade - 1];
        _label.text = grade.Label;
        _label.color = grade.Grade <= 2 || grade.Grade >= 7 ? _darkTextColor : Color.white;
    }
}
