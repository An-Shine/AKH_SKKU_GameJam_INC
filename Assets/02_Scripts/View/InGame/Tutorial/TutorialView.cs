using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using PixelCrushers.DialogueSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Dialogue System의 대화를 말풍선으로 보여 주는 튜토리얼, 진행은 항상 Game 상태로 판단
public sealed class TutorialView : MonoBehaviour, IDialogueUI
{
    // 첫 팩 안내에서 화면 동작이 다른 단계
    private const int StartStep = 1;
    private const int BuyStep = 2;
    private const int OpenStep = 3;
    private const int FlipStep = 4;
    private const int SellStep = 5;
    private const int RegisterStep = 6;
    private const int FreeStep = 7;
    private const int SettleStep = 8;
    private const int OpenDexStep = 10;

    // 대화 데이터에서 읽는 항목과 단계가 끝났음을 알리는 신호
    private const string DetailField = "Detail";
    private const string TargetField = "Target";
    private const string StepDoneMessage = "Step";

    // 상황별 안내 사이에 두는 시간
    private const float TipIntervalSeconds = 1.5f;
    private const float FadePerSecond = 6f;
    private const float PopSeconds = 0.2f;
    private const float PopScale = 0.96f;

    // 도트 한 칸은 화면 4픽셀
    private const float Dot = 4f;
    private const float TailLength = 9f * Dot;
    private const float TargetGap = 3f * Dot;
    private const float TailMargin = 14f * Dot;
    private const float ScreenMargin = 4f * Dot;

    // 글을 두 줄로 나누는 너비와 글 둘레의 여백, 단계표가 있으면 위쪽 여백 추가
    private const float MaxTextWidth = 780f;
    private const float SidePadding = 32f;
    private const float EdgePadding = 20f;
    private const float StepTagPadding = 12f;
    private const float DetailHeight = 44f;
    private const float ContinueHeight = 40f;

    // 도감 책 위에서 말풍선과 겹치지 않는 건너뛰기 자리
    private static readonly Vector2 DexSkipPosition = new Vector2(624f, -462f);

    // 말풍선이 까딱이는 주기와 손 시범의 주기
    private const float NudgeSeconds = 1.2f;
    private const float TapSeconds = 0.9f;
    private const float DragSeconds = 2f;

    [SerializeField] private GameRunner _runner;
    [SerializeField] private TableView _table;
    [SerializeField] private SaleResultView _saleResult;
    [SerializeField] private DexView _dex;
    [SerializeField] private RectTransform _keepZone;
    [SerializeField] private RectTransform _sellZone;

    // 열려 있으면 안내를 새로 시작하지 않는 화면
    [SerializeField] private GameObject[] _popups;
    [SerializeField] private TutorialTarget[] _targets;

    [SerializeField] private TutorialDim _dim;
    [SerializeField] private CanvasGroup _guide;
    [SerializeField] private RectTransform _frame;
    [SerializeField] private RectTransform _balloon;
    [SerializeField] private RectTransform _tail;
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private TMP_Text _detailLabel;
    [SerializeField] private GameObject _stepTag;
    [SerializeField] private TMP_Text _stepLabel;
    [SerializeField] private GameObject _continueLabel;
    [SerializeField] private RectTransform _trail;
    [SerializeField] private RectTransform _hand;
    [SerializeField] private CanvasGroup _handGroup;
    [SerializeField] private Button _skipButton;

    private readonly List<Rect> _holes = new List<Rect>();
    private Game _game;
    private Tutorial _tutorial;
    private TutorialTarget _target;
    private Vector2 _balloonSize;
    private Vector2 _skipPosition;
    private int _siblingIndex;
    private int _step;
    private bool _isClicked;
    private bool _isStopping;
    private float _dimAlpha;
    private float _waitSeconds;

    // 응답 선택을 쓰지 않아 부르지 않음
    public event EventHandler<SelectedResponseEventArgs> SelectedResponseHandler
    {
        add { }
        remove { }
    }

    private bool IsFirstPack => _target != null && _tutorial == Tutorial.FirstPack;

    private bool NeedsClick => IsFirstPack && (_step == StartStep || (_step > SettleStep && _step != OpenDexStep));

    private bool IsOnDex => IsFirstPack && _step > OpenDexStep;

    private void Awake()
    {
        // 건너뛰기와 화면 순서의 원래 자리 보관
        _skipPosition = ((RectTransform)_skipButton.transform).anchoredPosition;
        _siblingIndex = transform.GetSiblingIndex();

        // 숨긴 상태로 시작
        _dimAlpha = _dim.color.a;
        _guide.alpha = 0f;
        _guide.blocksRaycasts = false;
        SetDimAlpha(0f);
        _dim.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        _dim.Clicked += ClickDim;
        _skipButton.onClick.AddListener(Skip);
    }

    private void OnDisable()
    {
        _dim.Clicked -= ClickDim;
        _skipButton.onClick.RemoveListener(Skip);
        _balloon.DOKill();
    }

    private void Update()
    {
        // 로그아웃하거나 클리어하거나 판이 바뀌면 진행 중인 안내 중단
        var isPlaying = _runner.Screen == GameScreen.Playing && _runner.Game != null && _runner.Game.CanPlay;
        if (!isPlaying || _game != _runner.Game)
        {
            Stop();
            _game = isPlaying ? _runner.Game : null;
            _waitSeconds = 0f;
        }

        if (_game == null)
        {
            return;
        }

        if (!DialogueManager.isConversationActive)
        {
            StartNext();
        }

        if (IsFirstPack)
        {
            AdvanceStep();
        }
    }

    private void LateUpdate()
    {
        // 작업대의 원래 안내는 첫 팩 안내와 말풍선에 가려지는 자동 바구니 안내 동안 숨기고, 남은 카드는 자유롭게 고르기
        var isGuided = IsFirstPack && _step != FreeStep;
        _table.SetGuide(isGuided || (_target != null && _tutorial == Tutorial.AutoBasket), GuidedZone());

        // 연출 중에는 입력만 막고 숨기기
        var isBlocking = isGuided;
        var isShown = _target != null && !IsStepHidden();
        _dim.gameObject.SetActive(isBlocking || _dim.color.a > 0f);
        _dim.raycastTarget = isBlocking;
        SetDimAlpha(Mathf.MoveTowards(_dim.color.a, isBlocking && isShown ? _dimAlpha : 0f, Time.deltaTime * FadePerSecond));
        _guide.alpha = isShown ? Mathf.MoveTowards(_guide.alpha, 1f, Time.deltaTime * FadePerSecond) : 0f;
        _guide.blocksRaycasts = isShown;
        if (isShown)
        {
            Place();
        }
    }

    // ---- Dialogue System이 부르는 화면

    public void Open()
    {
    }

    public void Close()
    {
        // 첫 팩 안내는 끝까지 봤을 때만 완료로 기록하고 펼친 책 덮기
        if (IsFirstPack && !_isStopping)
        {
            _dex.Close();
            _runner.FinishTutorial(_tutorial);
        }

        _target = null;
        PlaceOnDex();
        _waitSeconds = TipIntervalSeconds;
    }

    public void ShowSubtitle(Subtitle subtitle)
    {
        // 시작 항목은 글이 없으므로 생략
        var entry = subtitle.dialogueEntry;
        if (string.IsNullOrEmpty(subtitle.formattedText.text))
        {
            return;
        }

        // 말풍선 글과 자리 교체
        var targetName = Field.LookupValue(entry.fields, TargetField);
        _target = _targets.First(target => target.Name == targetName);
        _step = entry.id;
        _isClicked = false;
        _titleLabel.text = SplitLong(_titleLabel, subtitle.formattedText.text);
        _detailLabel.text = SplitLong(_detailLabel, Field.LookupValue(entry.fields, DetailField));
        _stepTag.SetActive(IsFirstPack);
        _stepLabel.text = $"{_step} / {TutorialRules.LastStep}";
        _continueLabel.SetActive(NeedsClick);
        _skipButton.gameObject.SetActive(IsFirstPack);
        PlaceOnDex();
        FitBalloon();

        // 새 말풍선은 살짝 커지며 등장
        _guide.alpha = 0f;
        _balloon.DOKill();
        _balloon.localScale = Vector3.one * PopScale;
        _balloon.DOScale(1f, PopSeconds).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    public void HideSubtitle(Subtitle subtitle)
    {
    }

    public void ShowResponses(Subtitle subtitle, Response[] responses, float timeout)
    {
    }

    public void HideResponses()
    {
    }

    public void ShowQTEIndicator(int index)
    {
    }

    public void HideQTEIndicator(int index)
    {
    }

    public void ShowAlert(string message, float duration)
    {
    }

    public void HideAlert()
    {
    }

    // ---- 진행

    private void StartNext()
    {
        // 첫 팩 안내부터, 그다음 때가 된 상황별 안내를 하나씩
        if (_game.IsTutorialPending(Tutorial.FirstPack))
        {
            StartConversation(Tutorial.FirstPack);
            return;
        }

        // 등급이 다 차서 카드가 저절로 움직이는 순간에는 기다리지 않고 설명, 이미 모은 카드는 원래 안내로 충분
        if (_table.IsAutoMoving && _game.IsTutorialPending(Tutorial.AutoBasket) && !_game.Dex.IsRegistered(_table.TopCard.Card.Card.Id))
        {
            StartConversation(Tutorial.AutoBasket);
            return;
        }

        if (_saleResult.IsPlaying || _table.IsAnimating || _popups.Any(popup => popup.activeInHierarchy))
        {
            _waitSeconds = TipIntervalSeconds;
            return;
        }

        _waitSeconds -= Time.deltaTime;
        if (_waitSeconds > 0f)
        {
            return;
        }

        // 카드를 고르는 동안에는 바구니 안내만 허용
        foreach (Tutorial tutorial in Enum.GetValues(typeof(Tutorial)))
        {
            if (_game.IsTutorialPending(tutorial) && TutorialRules.IsDue(_game, tutorial) && (tutorial == Tutorial.BasketLimit || !_table.IsOpening))
            {
                StartConversation(tutorial);
                return;
            }
        }
    }

    private void StartConversation(Tutorial tutorial)
    {
        // 상황별 안내는 나오는 순간 본 것으로 기록, 자판기 버튼도 이때 등장
        _tutorial = tutorial;
        if (tutorial != Tutorial.FirstPack)
        {
            _runner.FinishTutorial(tutorial);
        }

        // 대화 제목은 안내 이름과 같음
        DialogueManager.StartConversation(tutorial.ToString());
    }

    private void AdvanceStep()
    {
        // 이어서 시작한 판도 이미 한 단계는 차례로 넘기기, 신호를 놓치지 않게 단계가 바뀔 때까지 반복
        if (IsStepDone())
        {
            Sequencer.Message(StepDoneMessage + _step);
        }
    }

    private bool IsStepDone()
    {
        var done = TutorialRules.DoneStep(_game, _table.TopCard != null && _table.TopCard.IsFaceUp);
        if (NeedsClick)
        {
            return _isClicked || done > _step;
        }

        if (_step == OpenDexStep)
        {
            return _dex.Panel.activeSelf;
        }

        // 정산은 판매 연출이 끝난 뒤 완료
        return done >= _step && !(_step == SettleStep && _saleResult.IsPlaying);
    }

    private bool IsStepHidden()
    {
        // 상황별 안내는 판매 결과가 나올 때만 숨기기
        if (_saleResult.IsPlaying)
        {
            return true;
        }

        return IsFirstPack && (IsStepDone() || _table.IsAnimating);
    }

    private RectTransform GuidedZone()
    {
        // 놓을 곳을 정해 주는 단계, 등록할 수 없는 카드면 막지 않기
        if (!IsFirstPack)
        {
            return null;
        }

        return _step == SellStep ? _sellZone : _step == RegisterStep && _game.CanRegisterNextCard ? _keepZone : null;
    }

    private void ClickDim()
    {
        // 화면 클릭으로 넘기는 단계만, 말풍선이 보일 때만
        _isClicked |= NeedsClick && _guide.alpha > 0f;
    }

    private void Skip()
    {
        // 상황별 안내까지 모두 생략
        _runner.SkipTutorials();
        Stop();
    }

    private void Stop()
    {
        if (_target == null)
        {
            return;
        }

        _isStopping = true;
        DialogueManager.StopConversation();
        _isStopping = false;
        _target = null;
    }

    // ---- 자리

    private void PlaceOnDex()
    {
        // 도감을 설명하는 동안만 펼친 책 바로 위로 올리고, 끝나면 원래 순서로 복귀
        transform.SetSiblingIndex(_siblingIndex);
        if (IsOnDex)
        {
            transform.SetSiblingIndex(_dex.Panel.transform.GetSiblingIndex());
        }

        ((RectTransform)_skipButton.transform).anchoredPosition = IsOnDex ? DexSkipPosition : _skipPosition;
    }

    private void Place()
    {
        // 대상이 움직이거나 커져도 따라가게 매 프레임 계산
        var area = _target.Rect ? RectOf(_target.Rect) : CardsArea();
        PlaceHoles(area);
        PlaceFrame(area);
        PlaceBalloon(area);
        PlaceHand(area);
    }

    private void PlaceHoles(Rect area)
    {
        // 카드를 다루는 단계는 카드와 놓을 곳을 함께 밝히기
        _holes.Clear();
        if (_target.Rect)
        {
            _holes.Add(area);
        }

        if (IsFirstPack && _step >= FlipStep && _step <= RegisterStep)
        {
            _holes.AddRange(_table.StackedCards.Select(RectOf));
        }

        _dim.SetHoles(_holes, NeedsClick);
    }

    private void PlaceFrame(Rect area)
    {
        // 대상 바로 바깥에 금색 테두리, 카드 더미와 가리키지 않는 말풍선은 생략
        var hasFrame = _target.IsPointed && _target.Rect;
        _frame.gameObject.SetActive(hasFrame);
        if (hasFrame)
        {
            _frame.anchoredPosition = area.center;
            _frame.sizeDelta = area.size + Vector2.one * (4f * Dot);
        }
    }

    private static string SplitLong(TMP_Text label, string text)
    {
        // 긴 글은 가운데에서 가장 가까운 띄어쓰기에서 두 줄로 나누기
        var spaces = Enumerable.Range(0, text.Length).Where(index => text[index] == ' ').ToList();
        if (spaces.Count == 0 || label.GetPreferredValues(text).x <= MaxTextWidth)
        {
            return text;
        }

        var middle = spaces.OrderBy(index => Mathf.Abs(index * 2 - text.Length)).First();
        return text.Substring(0, middle) + "\n" + text.Substring(middle + 1);
    }

    private void FitBalloon()
    {
        // 글의 너비와 줄 수에 맞춰 말풍선 크기를 정하고 위에서부터 제목과 보충 글 놓기
        var title = _titleLabel.GetPreferredValues(_titleLabel.text);
        var detail = _detailLabel.GetPreferredValues(_detailLabel.text);
        var top = EdgePadding + (IsFirstPack ? StepTagPadding : 0f);
        var detailHeight = _detailLabel.text.Length > 0 ? DetailHeight * _detailLabel.text.Split('\n').Length : 0f;
        var height = top + title.y + detailHeight + (NeedsClick ? ContinueHeight : 0f) + EdgePadding;
        _balloonSize = new Vector2(Mathf.Max(title.x, detail.x) + SidePadding * 2f, height);
        _titleLabel.rectTransform.anchoredPosition = new Vector2(0f, height / 2f - top - title.y / 2f);
        _detailLabel.rectTransform.anchoredPosition = new Vector2(0f, height / 2f - top - title.y - detailHeight / 2f);
    }

    private void PlaceBalloon(Rect area)
    {
        // 대상 옆에 꼬리만큼 띄우고 화면 안으로 제한
        var side = _target.Side;
        var size = _balloonSize;
        var gap = TargetGap + (_target.IsPointed ? TailLength : 0f);
        var position = area.center + _target.Offset + Vector2.Scale(side, (area.size + size) / 2f + Vector2.one * gap);
        var limit = ((RectTransform)_guide.transform).rect.size / 2f - size / 2f - Vector2.one * ScreenMargin;
        position = new Vector2(Mathf.Clamp(position.x, -limit.x, limit.x), Mathf.Clamp(position.y, -limit.y, limit.y));

        // 손 시범이 없을 때만 대상 쪽으로 한 칸씩 까딱이기
        var nudge = HasHand() || Time.time % NudgeSeconds < NudgeSeconds / 2f ? 0f : Dot;
        _balloon.anchoredPosition = position - side * nudge;
        _balloon.sizeDelta = size;

        // 꼬리는 대상의 중심 높이를 가리키되 말풍선 모서리를 벗어나지 않기
        _tail.gameObject.SetActive(_target.IsPointed);
        var reach = size / 2f - Vector2.one * TailMargin;
        var toTarget = area.center - position;
        var edge = -Vector2.Scale(side, size / 2f);
        _tail.anchoredPosition = side.x != 0f
            ? new Vector2(edge.x, Mathf.Clamp(toTarget.y, -reach.y, reach.y))
            : new Vector2(Mathf.Clamp(toTarget.x, -reach.x, reach.x), edge.y);
        _tail.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-side.y, -side.x) * Mathf.Rad2Deg);
    }

    private bool HasHand()
    {
        // 직접 끌기 시작하면 시범 생략
        return IsFirstPack && !NeedsClick && _step != FreeStep && (_step < FlipStep || _step >= SettleStep || _table.StackedCards.Contains(TopCardRect()));
    }

    private void PlaceHand(Rect area)
    {
        var hasHand = HasHand();
        var isDragging = hasHand && (_step == SellStep || _step == RegisterStep) && _table.TopCard.IsFaceUp;
        _hand.gameObject.SetActive(hasHand);
        _trail.gameObject.SetActive(isDragging);
        if (!hasHand)
        {
            return;
        }

        if (!isDragging)
        {
            // 누르는 시범: 줄의 구매 버튼, 팩, 카드, 판매 버튼, 도감 위에서 까딱이기
            var spot = _step == BuyStep ? new Vector2(Mathf.Lerp(area.xMin, area.xMax, 0.8f), area.center.y)
                : _step == OpenStep || _step >= SettleStep ? area.center : RectOf(TopCardRect()).center;
            _handGroup.alpha = 1f;
            _hand.anchoredPosition = spot - new Vector2(0f, Time.time % TapSeconds < TapSeconds / 2f ? 3f * Dot : 0f);
            return;
        }

        // 끄는 시범: 카드에서 놓을 곳까지 옮기고 잠시 멈춘 뒤 사라지기
        var card = RectOf(TopCardRect());
        var isRight = area.center.x > card.center.x;
        var end = new Vector2(area.center.x, card.center.y);
        var time = Time.time % DragSeconds / DragSeconds;
        _hand.anchoredPosition = Vector2.Lerp(card.center, end, DOVirtual.EasedValue(0f, 1f, Mathf.InverseLerp(0.15f, 0.7f, time), Ease.InOutCubic));
        _handGroup.alpha = Mathf.Min(Mathf.InverseLerp(0f, 0.1f, time), Mathf.InverseLerp(1f, 0.88f, time));

        // 카드 가장자리에서 놓을 곳 가장자리까지 점선
        var from = isRight ? card.xMax : area.xMax;
        var to = isRight ? area.xMin : card.xMin;
        _trail.anchoredPosition = new Vector2((from + to) / 2f, card.center.y);
        _trail.sizeDelta = new Vector2(Mathf.Max(0f, to - from - 6f * Dot), _trail.sizeDelta.y);
    }

    private RectTransform TopCardRect()
    {
        return _table.TopCard ? (RectTransform)_table.TopCard.transform : null;
    }

    private Rect CardsArea()
    {
        // 놓인 카드를 모두 감싸는 사각형, 마지막 한 장을 끄는 중이면 끄는 카드
        var rects = _table.StackedCards.Select(RectOf).ToList();
        if (rects.Count == 0)
        {
            return _table.TopCard ? RectOf(TopCardRect()) : default;
        }

        return Rect.MinMaxRect(rects.Min(rect => rect.xMin), rects.Min(rect => rect.yMin), rects.Max(rect => rect.xMax), rects.Max(rect => rect.yMax));
    }

    private Rect RectOf(RectTransform target)
    {
        // 안내 화면 기준 좌표로 변환
        var min = _guide.transform.InverseTransformPoint(target.TransformPoint(target.rect.min));
        var max = _guide.transform.InverseTransformPoint(target.TransformPoint(target.rect.max));
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private void SetDimAlpha(float alpha)
    {
        // 값이 같으면 다시 그리지 않음
        var color = _dim.color;
        color.a = alpha;
        _dim.color = color;
    }
}
