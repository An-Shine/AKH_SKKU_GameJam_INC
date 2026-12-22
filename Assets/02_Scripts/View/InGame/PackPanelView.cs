using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 팩 목록의 가격과 해금 상태 및 구매, 접기 버튼과 중단 가능한 좌우 슬라이드
public sealed class PackPanelView : MonoBehaviour
{
    [SerializeField] private GameRunner _runner;
    [SerializeField] private RectTransform _panel;
    [SerializeField] private Button _toggleButton;
    [SerializeField] private TMP_Text _toggleLabel;
    [SerializeField] private RectTransform _collection;
    [SerializeField] private float _collectionCollapsedX = 200f;

    // 팩 순서대로 한 줄씩
    [SerializeField] private TMP_Text[] _nameLabels;
    [SerializeField] private TMP_Text[] _gradeLabels;
    [SerializeField] private TMP_Text[] _priceLabels;
    [SerializeField] private Button[] _buyButtons;

    private UnityAction[] _buyActions;
    private Tween _slide;
    private Tween _collectionSlide;
    private float _openX;
    private float _collectionOpenX;
    private bool _isCollapsed;

    private void Awake()
    {
        // 열린 위치 저장과 팩마다 구매 입력 준비
        _openX = _panel.anchoredPosition.x;
        if (_collection)
        {
            _collectionOpenX = _collection.anchoredPosition.x;
        }
        _toggleLabel.text = "<";
        _buyActions = new UnityAction[_buyButtons.Length];
        for (int i = 0; i < _buyButtons.Length; i++)
        {
            int packIndex = i;
            _buyActions[i] = () => _runner.TryBuy(packIndex);
        }
    }

    private void OnEnable()
    {
        // 버튼과 화면 갱신 연결
        _toggleButton.onClick.AddListener(Toggle);
        for (int i = 0; i < _buyButtons.Length; i++)
        {
            _buyButtons[i].onClick.AddListener(_buyActions[i]);
        }

        _runner.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // 연결과 잔여 트윈 정리
        _toggleButton.onClick.RemoveListener(Toggle);
        for (int i = 0; i < _buyButtons.Length; i++)
        {
            _buyButtons[i].onClick.RemoveListener(_buyActions[i]);
        }

        _runner.Changed -= Refresh;
        _slide?.Kill();
        _collectionSlide?.Kill();
    }

    private void Refresh()
    {
        // 플레이 중에만 갱신
        if (_runner.Screen != GameScreen.Playing)
        {
            return;
        }

        // 해금 전에는 필요한 누적 판매액, 해금 뒤에는 지금 히트 확률 표시
        var game = _runner.Game;
        for (int i = 0; i < _buyButtons.Length; i++)
        {
            var price = game.Packs[i].Price;
            var isUnlocked = game.IsUnlocked(i);
            _nameLabels[i].text = _runner.Spec.Packs[i].Name;
            _priceLabels[i].text = MoneyText.Format(price.Price);
            _gradeLabels[i].text = isUnlocked
                ? "히트 " + (game.HitChance(i) * 100m).ToString("0.0", CultureInfo.InvariantCulture) + "%"
                : "해금 " + MoneyText.Format(price.UnlockCost.GetValueOrDefault());
            _buyButtons[i].interactable = isUnlocked && game.Money >= price.Price;
        }
    }

    private void Toggle()
    {
        // 진행 중 슬라이드를 현재 위치에서 반대 방향으로 전환
        _isCollapsed = !_isCollapsed;
        _toggleLabel.text = _isCollapsed ? ">" : "<";
        _slide?.Kill();
        float target = _isCollapsed ? -_panel.rect.width : _openX;
        _slide = _panel.DOAnchorPosX(target, 0.24f).SetEase(Ease.OutCubic).SetUpdate(true);
        if (_collection)
        {
            // 상점 접힘 상태에 맞춰 도감 버튼도 함께 이동
            _collectionSlide?.Kill();
            float collectionTarget = _isCollapsed ? _collectionCollapsedX : _collectionOpenX;
            _collectionSlide = _collection.DOAnchorPosX(collectionTarget, 0.24f).SetEase(Ease.OutCubic).SetUpdate(true);
        }
    }
}
