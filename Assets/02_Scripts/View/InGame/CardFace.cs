using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 카드 한 장의 뒷면과 앞면, 이미지를 받기 전에는 등급 색과 약자로 표시
public sealed class CardFace : MonoBehaviour
{
    private static readonly Color BackColor = new Color(0.24f, 0.32f, 0.48f);

    [SerializeField] private Image _background;
    [SerializeField] private RawImage _art;
    [SerializeField] private TMP_Text _label;

    private CardCandidate _card;
    private GradeRow _grade;
    private Texture2D _texture;
    private bool _isFaceUp;

    public void Show(CardCandidate card, GradeRow grade, bool isLarge, bool isFaceUp)
    {
        // 뒷면일 때부터 이미지를 받아 뒤집는 순간의 기다림 줄이기
        _card = card;
        _grade = grade;
        _texture = null;
        _isFaceUp = isFaceUp;
        Refresh();
        if (card.HasImage)
        {
            LoadAsync(card.Id, isLarge ? CardUrl.HighImage(card.Id) : CardUrl.LowImage(card.Id)).Forget();
        }
    }

    public void TurnUp()
    {
        // 앞면으로 전환
        _isFaceUp = true;
        Refresh();
    }

    private async UniTaskVoid LoadAsync(string cardId, string url)
    {
        // 받는 동안 다른 카드로 바뀌었으면 버리기
        var texture = await CardImages.LoadAsync(url, destroyCancellationToken);
        if (cardId == _card.Id)
        {
            _texture = texture;
            Refresh();
        }
    }

    private void Refresh()
    {
        // 이미지가 있으면 이미지, 없으면 등급 색과 약자
        var hasArt = _isFaceUp && _texture != null;
        _art.texture = _texture;
        _art.enabled = hasArt;
        _background.color = _isFaceUp ? ColorOf(_grade.DisplayColor) : BackColor;
        _label.text = _isFaceUp && !hasArt ? _grade.Label : "";
    }

    private static Color ColorOf(string displayColor)
    {
        // 기획 표의 색 이름을 화면 색으로 변환
        switch (displayColor)
        {
            case "초록": return new Color(0.45f, 0.72f, 0.42f);
            case "파랑": return new Color(0.36f, 0.6f, 0.88f);
            case "보라": return new Color(0.66f, 0.46f, 0.82f);
            case "금색":
            case "금색/무지개": return new Color(0.95f, 0.76f, 0.3f);
            default: return new Color(0.72f, 0.72f, 0.7f);
        }
    }
}
