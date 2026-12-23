using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 작업대의 도감 칸과 등록 수, 누르면 펼쳐지는 팩별 도감 책
public sealed class DexView : MonoBehaviour
{
    private const int SlotsPerPage = 9;

    // 선택한 탭이 책 밖으로 나오는 길이와 진행 칸 하나의 너비
    private const float SelectedTabOffset = 8f;
    private const float ProgressCellWidth = 20f;

    [SerializeField] private GameRunner _runner;
    [SerializeField] private Button _openButton;
    [SerializeField] private TMP_Text _totalLabel;

    // 펼친 책
    [SerializeField] private GameObject _panel;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button[] _tabs;
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private TMP_Text _statusLabel;
    [SerializeField] private RectTransform _progressBack;
    [SerializeField] private RectTransform _progressFill;
    [SerializeField] private RectTransform _leftPage;
    [SerializeField] private RectTransform _rightPage;
    [SerializeField] private DexSlotView _slotTemplate;

    // 등록한 카드 확대
    [SerializeField] private Button _previewButton;
    [SerializeField] private CardFace _previewFace;
    [SerializeField] private GradeTagView _previewGradeTag;
    [SerializeField] private TMP_Text _previewLabel;

    private readonly List<DexSlotView> _slots = new List<DexSlotView>();
    private float[] _tabPositions;
    private Game _game;
    private int _totalCount;
    private int _shownCount;
    private int _packIndex;

    private void Awake()
    {
        // 탭의 원래 자리 보관과 탭별 팩 연결
        _slotTemplate.gameObject.SetActive(false);
        _tabPositions = _tabs.Select(tab => ((RectTransform)tab.transform).anchoredPosition.x).ToArray();
        for (int i = 0; i < _tabs.Length; i++)
        {
            var packIndex = i;
            _tabs[i].onClick.AddListener(() => SelectPack(packIndex));
        }

        Close();
    }

    private void OnEnable()
    {
        // 버튼과 화면 갱신 연결
        _openButton.onClick.AddListener(Open);
        _closeButton.onClick.AddListener(Close);
        _previewButton.onClick.AddListener(ClosePreview);
        _runner.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // 연결 해제
        _openButton.onClick.RemoveListener(Open);
        _closeButton.onClick.RemoveListener(Close);
        _previewButton.onClick.RemoveListener(ClosePreview);
        _runner.Changed -= Refresh;
    }

    private void Refresh()
    {
        // 다른 화면으로 넘어가면 책 덮기
        if (_runner.Screen != GameScreen.Playing)
        {
            Close();
            return;
        }

        // 등록 수나 판이 바뀐 경우에만 다시 그리기 (자동 수익도 갱신을 알림)
        var count = _runner.Game.Dex.RegisteredIds.Count;
        if (_game == _runner.Game && _shownCount == count)
        {
            return;
        }

        if (_game != _runner.Game)
        {
            // 모든 팩의 도감 칸 수
            _game = _runner.Game;
            _packIndex = 0;
            _totalCount = _game.Packs.Sum(pack => SlotsOf(pack).Count());
        }

        _shownCount = count;
        _totalLabel.text = $"{count}/{_totalCount}";
        if (_panel.activeSelf)
        {
            RefreshPage();
        }
    }

    private void Open()
    {
        // 플레이 중에만 마지막으로 본 팩 펼치기
        if (_runner.Screen == GameScreen.Playing && _game != null)
        {
            _panel.SetActive(true);
            RefreshPage();
        }
    }

    private void Close()
    {
        ClosePreview();
        _panel.SetActive(false);
    }

    private void SelectPack(int packIndex)
    {
        // 고른 팩의 페이지로 넘기기
        _packIndex = packIndex;
        ClosePreview();
        RefreshPage();
    }

    private void RefreshPage()
    {
        // 고른 탭만 책 밖으로 내밀기
        for (int i = 0; i < _tabs.Length; i++)
        {
            var tab = (RectTransform)_tabs[i].transform;
            tab.anchoredPosition = new Vector2(_tabPositions[i] + (i == _packIndex ? SelectedTabOffset : 0f), tab.anchoredPosition.y);
        }

        // 등급 순서로 앞 9장은 왼쪽, 나머지는 오른쪽
        var pack = _game.Packs[_packIndex];
        var slots = SlotsOf(pack).ToList();
        for (int i = 0; i < slots.Count; i++)
        {
            if (i == _slots.Count)
            {
                _slots.Add(Instantiate(_slotTemplate, i < SlotsPerPage ? _leftPage : _rightPage));
            }

            var card = slots[i].Card;
            var grade = slots[i].Grade;
            _slots[i].gameObject.SetActive(true);
            _slots[i].Show(card, grade, grade.Grade == pack.Slots.HitGrade, () => Preview(card.Value, grade));
        }

        // 칸이 적은 팩의 남는 칸 숨기기
        for (int i = slots.Count; i < _slots.Count; i++)
        {
            _slots[i].gameObject.SetActive(false);
        }

        // 등록 수와 남은 장수, 완성 보너스 표시
        var registered = slots.Count(slot => slot.Card.HasValue);
        _titleLabel.text = $"{_runner.Spec.Packs[_packIndex].Name}  {registered}/{slots.Count}";
        _statusLabel.text = registered < slots.Count
            ? $"{slots.Count - registered}장 남음"
            : $"완성! 판매 +{_runner.Spec.Settings.CompletionBonusPerPack * 100m:0.##}%";
        _progressBack.gameObject.SetActive(registered < slots.Count);
        _progressFill.gameObject.SetActive(registered < slots.Count);
        _progressBack.sizeDelta = new Vector2(slots.Count * ProgressCellWidth, _progressBack.sizeDelta.y);
        _progressFill.sizeDelta = new Vector2(registered * ProgressCellWidth, _progressFill.sizeDelta.y);
    }

    private IEnumerable<(CardCandidate? Card, GradeRow Grade)> SlotsOf(GamePack pack)
    {
        // 낮은 등급부터 등급마다 등록한 카드를 앞에 놓고 남은 칸은 비우기
        return _runner.Spec.Grades.OrderBy(grade => grade.Grade)
            .SelectMany(grade => pack.Cards.CardsOf(grade.Grade).Where(card => _game.Dex.IsRegistered(card.Id))
                .Select(card => (CardCandidate?)card)
                .Concat(Enumerable.Repeat<CardCandidate?>(null, pack.Cards.DexCountOf(grade.Grade)))
                .Take(pack.Cards.DexCountOf(grade.Grade))
                .Select(card => (card, grade)));
    }

    private void Preview(CardCandidate card, GradeRow grade)
    {
        // 큰 그림과 등급, 이름, 가격
        SoundPlayer.Play(Sound.Click);
        _previewButton.gameObject.SetActive(true);
        _previewFace.Show(card, grade, true, true);
        _previewGradeTag.Show(grade, true);
        _previewLabel.text = CardText.NameAndPrice(card.Id, _game.CardValue(card.Id));
    }

    private void ClosePreview()
    {
        _previewButton.gameObject.SetActive(false);
    }
}
