using System.Globalization;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 마우스를 올린 팩의 등급별 확률과 5번째 카드 등급, 히트 확률을 보여 주는 안내판
public sealed class PackTipView : MonoBehaviour
{
    private const int NoPack = -1;
    private const int PrismGrade = 8;
    private const float ShowSeconds = 0.14f;
    private const float HideSeconds = 0.1f;
    private const float HiddenScale = 0.97f;

    // 안내판이 넘지 않는 화면 위아래 여백과 화살촉에서 위 끝까지의 기본 거리
    private const float TopMargin = 196f;
    private const float BottomMargin = 24f;
    private const float PointerOffset = 96f;
    private const float PointerMinOffset = 32f;

    // ??? 줄이 있을 때의 안내판과 판 그림 높이, 줄 간격
    private const float TallHeight = 652f;
    private const float TallBoardHeight = 664f;
    private const float RowSpacing = 48f;

    [SerializeField] private GameRunner _runner;
    [SerializeField] private TableView _table;
    [SerializeField] private RectTransform _panel;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private RectTransform _pointer;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private TMP_Text _chanceLabel;

    // 수록 등급 한 줄씩, 히트 표시는 히트 등급 줄로 이동
    [SerializeField] private RectTransform[] _rows;
    [SerializeField] private Image[] _rowCards;
    [SerializeField] private TMP_Text[] _rowGrades;
    [SerializeField] private TMP_Text[] _rowNames;
    [SerializeField] private TMP_Text[] _rowChances;
    [SerializeField] private RectTransform _hitTag;

    // 등급 목록 아래의 ??? 줄, 없는 팩이면 줄을 숨기고 아래 내용을 올린 짧은 판 사용
    [SerializeField] private GameObject _unknownRow;
    [SerializeField] private RectTransform _lower;
    [SerializeField] private Image _board;
    [SerializeField] private Sprite _shortBoard;
    [SerializeField] private Sprite _tallBoard;

    // 5번째 카드의 확정과 히트 순서
    [SerializeField] private Image[] _slotCards;
    [SerializeField] private TMP_Text[] _slotNames;
    [SerializeField] private TMP_Text[] _slotNameShadows;
    [SerializeField] private TMP_Text[] _slotGrades;
    [SerializeField] private Image _hitHalo;

    // 1등급부터의 카드 그림과 히트 카드 둘레의 빛 색
    [SerializeField] private Sprite[] _smallCards;
    [SerializeField] private Sprite[] _bigCards;
    [SerializeField] private Color[] _haloColors;
    [SerializeField] private Color _darkColor = new Color(0.23f, 0.11f, 0.14f);

    private RectTransform _target;
    private int _packIndex = NoPack;
    private bool _isShown;

    private void OnEnable()
    {
        // 닫힌 상태로 시작
        _runner.Changed += Refresh;
        _group.alpha = 0f;
    }

    private void OnDisable()
    {
        // 연결과 잔여 트윈 정리
        _runner.Changed -= Refresh;
        _group.DOKill();
        _panel.DOKill();
        _packIndex = NoPack;
        _isShown = false;
    }

    private void LateUpdate()
    {
        // 팩을 가리키는 동안 표시하되, 개봉 중에는 카드를 가리지 않게 닫아 두기
        var canShow = _packIndex != NoPack && _runner.Screen == GameScreen.Playing && !_table.IsOpening;
        if (_isShown != canShow)
        {
            Fade(canShow);
        }

        // 목록을 끌거나 접는 동안에도 팩을 따라가기
        if (_isShown)
        {
            Place();
        }
    }

    public void Show(int packIndex, RectTransform target)
    {
        // 이미 열려 있으면 내용만 교체
        _packIndex = packIndex;
        _target = target;
        Refresh();
    }

    public void Hide(int packIndex)
    {
        // 이미 다른 팩을 가리키고 있으면 그대로 두기
        if (_packIndex == packIndex)
        {
            _packIndex = NoPack;
        }
    }

    private void Fade(bool isShown)
    {
        _isShown = isShown;
        _group.DOKill();
        if (!isShown)
        {
            _group.DOFade(0f, HideSeconds).SetUpdate(true);
            return;
        }

        // 사라지던 중에 다시 열리면 움직임 없이 바로 표시
        Refresh();
        var isInstant = _group.alpha > 0f;
        _panel.DOKill();
        _panel.localScale = Vector3.one * (isInstant ? 1f : HiddenScale);
        _panel.DOScale(1f, ShowSeconds).SetEase(Ease.OutCubic).SetUpdate(true);
        _group.DOFade(1f, isInstant ? 0f : ShowSeconds).SetUpdate(true);
    }

    private void Place()
    {
        // 팩 높이에 맞추되 화면을 벗어나지 않는 위쪽 끝 구하기
        var parent = ((RectTransform)_panel.parent).rect;
        var targetY = _panel.parent.InverseTransformPoint(_target.TransformPoint(_target.rect.center)).y;
        var height = _panel.rect.height;
        var top = Mathf.Clamp(targetY + PointerOffset, parent.yMin + BottomMargin + height, parent.yMax - TopMargin);
        var offset = Mathf.Clamp(top - targetY, PointerMinOffset, height - PointerMinOffset);

        // 화살촉 자리를 기준점으로 삼아 팩 쪽에서 커지게 하기
        _panel.pivot = new Vector2(0f, 1f - offset / height);
        _panel.localPosition = new Vector3(_panel.localPosition.x, top - offset, 0f);
        _pointer.anchoredPosition = new Vector2(_pointer.anchoredPosition.x, -offset);
    }

    private void Refresh()
    {
        // 열려 있을 때만 갱신
        if (!_isShown || _packIndex == NoPack || _runner.Screen != GameScreen.Playing)
        {
            return;
        }

        var game = _runner.Game;
        var pack = game.Packs[_packIndex];
        _nameLabel.text = _runner.Spec.Packs[_packIndex].Name;
        _priceLabel.text = MoneyText.Format(pack.Price.Price);
        var hitChance = game.HitChance(_packIndex);
        _chanceLabel.text = (hitChance * 100m).ToString("0.0", CultureInfo.InvariantCulture) + "%";

        // 앞 4장에서 한 장마다 나올 등급 확률, 히트 등급은 5번째 카드의 히트 확률 (shortcut: 줄이 4개라 한 팩에 등급이 5개 이상이면 뒤쪽은 숨음, 그런 팩을 만들면 줄 추가)
        var grades = _runner.Spec.Grades.Where(row => pack.Cards.CardsOf(row.Grade).Count > 0).ToList();
        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i].gameObject.SetActive(i < grades.Count);
            if (i >= grades.Count)
            {
                continue;
            }

            var grade = grades[i].Grade;
            var isHit = grade == pack.Slots.HitGrade;
            var frontGrades = game.FrontGrades(_packIndex);
            var chance = isHit ? hitChance : (decimal)frontGrades.Count(front => front == grade) / frontGrades.Count;
            _rowCards[i].sprite = _smallCards[grade - 1];
            _rowGrades[i].text = grade + "등급";
            _rowNames[i].text = grades[i].Label;
            _rowChances[i].text = (chance * 100m).ToString("0.#", CultureInfo.InvariantCulture) + "%";
            _rowChances[i].color = _darkColor;
            if (isHit)
            {
                _hitTag.anchoredPosition = new Vector2(_hitTag.anchoredPosition.x, _rows[i].anchoredPosition.y);
            }
        }

        // ??? 줄이 있는 팩인지에 따라 안내판 높이 맞추기
        var hasUnknown = _packIndex >= PackOpener.FirstUnknownPackOrder;
        var cut = hasUnknown ? 0f : RowSpacing;
        _unknownRow.SetActive(hasUnknown);
        _lower.anchoredPosition = new Vector2(0f, cut);
        _panel.sizeDelta = new Vector2(_panel.sizeDelta.x, TallHeight - cut);
        _board.sprite = hasUnknown ? _tallBoard : _shortBoard;
        _board.rectTransform.sizeDelta = new Vector2(_board.rectTransform.sizeDelta.x, TallBoardHeight - cut);

        // 5번째 카드의 확정 등급과 히트 등급
        ShowSlot(0, pack.Slots.NormalGrade);
        ShowSlot(1, pack.Slots.HitGrade);
        _hitHalo.color = _haloColors[pack.Slots.HitGrade - 1];
    }

    private void ShowSlot(int slot, int grade)
    {
        // 등급 색 카드와 약자, 등급 숫자
        _slotCards[slot].sprite = _bigCards[grade - 1];
        _slotNames[slot].text = _runner.Spec.Grades[grade - 1].Label;
        _slotNameShadows[slot].text = _slotNames[slot].text;

        // 밝은 프리즘 카드에서만 글자와 그림자 색 맞바꾸기
        var isPrism = grade == PrismGrade;
        _slotNames[slot].color = isPrism ? _darkColor : Color.white;
        _slotNameShadows[slot].color = isPrism ? Color.white : _darkColor;
        _slotGrades[slot].text = grade + "등급";
    }
}
