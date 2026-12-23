using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 자판기의 아이템 한 칸, 단계 칸과 수치 변화 및 가격 버튼
public sealed class ItemSlotView : MonoBehaviour
{
    private const float BuySeconds = 0.24f;
    private const float BuyScale = 0.14f;

    [SerializeField] private RectTransform _icon;

    // 최대 단계 수만큼의 칸
    [SerializeField] private Image[] _levelCells;
    [SerializeField] private Sprite _emptyCell;
    [SerializeField] private Sprite _filledCell;

    // 다음 단계가 있으면 지금 값과 화살표와 다음 값, 없으면 값 하나
    [SerializeField] private GameObject _change;
    [SerializeField] private TMP_Text _currentLabel;
    [SerializeField] private TMP_Text _nextLabel;
    [SerializeField] private TMP_Text _singleLabel;
    [SerializeField] private Button _buyButton;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private Color _enabledColor = new Color(0.23f, 0.11f, 0.14f);
    [SerializeField] private Color _disabledColor = new Color(0.78f, 0.66f, 0.47f);

    public Button BuyButton => _buyButton;

    // next: 다음 단계의 값, 값 하나만 보이려면 null / price: 버튼에 쓸 글자
    public void Show(int level, string current, string next, string price, bool canBuy)
    {
        for (int i = 0; i < _levelCells.Length; i++)
        {
            _levelCells[i].sprite = i < level ? _filledCell : _emptyCell;
        }

        _change.SetActive(next != null);
        _singleLabel.gameObject.SetActive(next == null);
        _currentLabel.text = current;
        _singleLabel.text = current;
        _nextLabel.text = next;
        _priceLabel.text = price;
        _priceLabel.color = canBuy ? _enabledColor : _disabledColor;
        _buyButton.interactable = canBuy;
    }

    public void PlayBought()
    {
        // 산 아이템이 한 번 커졌다 돌아오기
        _icon.DOKill(true);
        _icon.DOPunchScale(Vector3.one * BuyScale, BuySeconds, 1, 0f).SetUpdate(true);
    }

    private void OnDisable()
    {
        _icon.DOKill(true);
    }
}
