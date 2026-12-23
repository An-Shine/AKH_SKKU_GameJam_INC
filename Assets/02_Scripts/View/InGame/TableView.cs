using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 예약한 팩을 열고 카드를 한 장씩 분류하는 작업대, 표시할 것은 항상 Game 상태에서 결정
public sealed class TableView : MonoBehaviour
{
    private const float ReadSeconds = 0.6f;
    private const float MoveSeconds = 0.25f;

    // 개봉한 카드가 뒤쪽부터 솟아오르는 시점과 간격, 맨 윗장부터 가운데로 내려오는 시점과 간격
    private const float RiseDelay = 0.26f;
    private const float RiseInterval = 0.07f;
    private const float RiseSeconds = 0.24f;
    private const float LandDelay = 0.86f;
    private const float LandInterval = 0.09f;
    private const float LandSeconds = 0.22f;

    // 일반 카드에서 공개 소리를 내기 시작하는 등급과 더 좋은 소리로 바꾸는 등급
    private const int CommonRevealGrade = 4;
    private const int RareRevealGrade = 5;

    // 솟아오른 카드가 겹치는 자리, x와 y는 위치이고 z는 기울기
    private static readonly Vector3[] RisePoses =
    {
        new Vector3(20f, 250f, -20f), new Vector3(-50f, 225f, 12f), new Vector3(45f, 215f, -12f),
        new Vector3(-20f, 190f, 7f), new Vector3(5f, 165f, -4f)
    };

    [SerializeField] private GameRunner _runner;
    [SerializeField] private Button _packButton;
    [SerializeField] private TMP_Text _packLabel;
    [SerializeField] private TMP_Text _flowHint;
    [SerializeField] private CardView _cardTemplate;
    [SerializeField] private RectTransform _cardStack;
    [SerializeField] private RectTransform _dragLayer;
    [SerializeField] private PackOpeningView _packOpening;
    [SerializeField] private CardGlowView _cardGlow;
    [SerializeField] private HitRevealView _hitReveal;

    // 왼쪽 도감과 오른쪽 판매 패널
    [SerializeField] private RectTransform _keepZone;
    [SerializeField] private RectTransform _sellZone;
    [SerializeField] private SaleBasketView _saleBasket;

    // 카드를 놓을 도감과 판매 패널의 테두리와 이름표
    [SerializeField] private GameObject[] _hitGuides;

    // 남은 카드, 마지막이 맨 윗장
    private readonly List<CardView> _cards = new List<CardView>();
    private Game _game;
    private CardView _movingCard;
    private bool _isPackEnlarged;
    private Tween _dealTween;
    private bool _isDealing;

    // 첫 팩 안내 중에는 원래 안내를 숨기고, 놓을 곳이 정해진 단계면 그곳에만 놓기
    private bool _isGuided;
    private RectTransform _guidedZone;
    private bool _isHintVisible = true;

    public RectTransform DragLayer => _dragLayer;

    // 맨 윗장, 없으면 null
    public CardView TopCard => _cards.LastOrDefault();

    // 작업대에 놓인 카드의 자리, 끌고 있는 카드 제외
    public IEnumerable<RectTransform> StackedCards => _cards.Where(card => card.transform.parent == _cardStack).Select(card => (RectTransform)card.transform);

    // 등록할 수 없는 카드가 저절로 바구니로 가는 중
    public bool IsAutoMoving => _movingCard != null;

    // 플레이어 입력을 받지 않는 연출 중
    public bool IsAnimating => IsAutoMoving || _isDealing || _hitReveal.IsPlaying || (_packOpening && _packOpening.IsPlaying);

    // zone: 카드를 놓을 수 있는 유일한 곳, 없으면 null
    public void SetGuide(bool isGuided, RectTransform zone)
    {
        if (_isGuided == isGuided && _guidedZone == zone)
        {
            return;
        }

        _isGuided = isGuided;
        _guidedZone = zone;
        SetHintVisible(_isHintVisible);
        if (_game != null && !IsAnimating)
        {
            RefreshHint();
        }
    }

    private void Awake()
    {
        // 카드 원본 숨기기
        _cardTemplate.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        // 팩 클릭과 화면 갱신 연결
        _packButton.onClick.AddListener(ClickPack);
        _runner.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // 연결 해제
        _packButton.onClick.RemoveListener(ClickPack);
        _runner.Changed -= Refresh;
        Clear();
    }

    public void TurnUpCard(CardView card)
    {
        // 맨 윗장만 뒤집기
        if (_movingCard != null || _isDealing || _hitReveal.IsPlaying || (_packOpening && _packOpening.IsPlaying)
            || card != _cards.LastOrDefault())
        {
            return;
        }

        // 히트는 빛을 모았다가 터지는 순간에 뒤집고, 가격을 미리 알리는 안내는 연출이 끝난 뒤 표시
        if (card.Card.IsHit)
        {
            SetHintVisible(false);
            _hitReveal.Play(card, _game.CardValue(card.Card.Card.Id), () => ShowFront(card), () =>
            {
                SetHintVisible(true);
                FinishTurnUp(card);
            });
            return;
        }

        ShowFront(card);
        FinishTurnUp(card);
    }

    // 글자와 배경 칸을 함께 표시하거나 숨기기
    private void SetHintVisible(bool isVisible)
    {
        _isHintVisible = isVisible;
        _flowHint.transform.parent.gameObject.SetActive(isVisible && !_isGuided);
    }

    private void ShowFront(CardView card)
    {
        card.TurnUp();
        if (card.Card.Card.IsUnknown)
        {
            _cardGlow.Hide();
            SoundPlayer.Play(Sound.CardFlip);
            return;
        }

        PlayReveal(card.Card);
    }

    private void FinishTurnUp(CardView card)
    {
        if (NeedsChoice(card.Card))
        {
            // 플레이어가 도감이나 판매 패널로 옮길 때까지 대기
            RefreshHint();
            return;
        }

        // 등록할 수 없는 낮은 등급 카드는 잠시 보여 준 뒤 바구니로 이동
        _flowHint.text = _game.Dex.IsRegistered(card.Card.Card.Id)
            ? "이미 모은 카드는 판매 바구니로"
            : "이 등급은 다 모아서 판매 바구니로";
        _movingCard = card;
        card.SetInputEnabled(false);
        DOTween.Sequence()
            .AppendInterval(ReadSeconds)
            .AppendCallback(() => StartMove(card))
            .Append(card.transform.DOMove(_sellZone.TransformPoint(_sellZone.rect.center), MoveSeconds).SetEase(Ease.InQuad))
            .Join(card.transform.DOScale(0.4f, MoveSeconds))
            .OnComplete(FinishMove)
            .SetLink(card.gameObject);
    }

    private bool NeedsChoice(OpenedCard card)
    {
        // 등록할 수 있거나 가격을 보고 팔 만큼 높은 등급이면 직접 옮기기
        return card.Card.IsUnknown || _game.CanRegisterNextCard || card.Grade >= _runner.Spec.Settings.PriceDisplayMinGrade;
    }

    // 확대한 팩을 뜯는 순간부터 마지막 카드가 자리로 옮겨질 때까지
    public bool IsOpening => _isPackEnlarged || _cards.Count > 0 || _movingCard != null || (_packOpening && _packOpening.IsPlaying);

    public bool CanDrag(CardView card)
    {
        // 뒤집은 맨 윗장만 허용
        return !_isDealing && !_hitReveal.IsPlaying && !(_packOpening && _packOpening.IsPlaying)
            && card == _cards.LastOrDefault() && card.IsFaceUp && _movingCard == null
            && _runner.Screen == GameScreen.Playing && _game.IsBusy && !_saleBasket.IsPreviewOpen;
    }

    public bool TryDrop(CardView card, Vector2 screenPosition)
    {
        // 왼쪽 도감이면 등록, 오른쪽 판매 패널이면 판매, 그 밖이거나 등록할 수 없으면 거부
        var register = RectTransformUtility.RectangleContainsScreenPoint(_keepZone, screenPosition, null);
        if (!CanDrag(card) || (register && !_game.CanRegisterNextCard) || (!register && !RectTransformUtility.RectangleContainsScreenPoint(_sellZone, screenPosition, null)))
        {
            return false;
        }

        // 안내 중에는 가리킨 곳에만 놓기
        if (_guidedZone != null && _guidedZone != (register ? _keepZone : _sellZone))
        {
            return false;
        }

        RemoveTop();
        SoundPlayer.Play(card.Card.IsHit ? (register ? Sound.HitKeep : Sound.Coin) : register ? Sound.DexRegister : Sound.BasketDrop);
        _runner.TryProcessNextCard(register);
        Refresh();
        return true;
    }

    private void PlayReveal(OpenedCard card)
    {
        // 뒤집는 소리에 등급별 공개 소리 겹치기, 낮은 등급은 뒤집는 소리만
        SoundPlayer.Play(Sound.CardFlip);
        if (card.IsHit)
        {
            var topGrade = _runner.Spec.Grades.Max(row => row.Grade);
            SoundPlayer.Play(card.Grade == topGrade ? Sound.RevealTop : Sound.RevealHit);
        }
        else if (card.Grade >= CommonRevealGrade)
        {
            SoundPlayer.Play(card.Grade >= RareRevealGrade ? Sound.RevealRare : Sound.RevealCommon);
        }
    }

    private void StartMove(CardView card)
    {
        // 다른 화면 요소 위로 올리고 바구니로 날아가는 소리
        card.transform.SetParent(_dragLayer, true);
        SoundPlayer.Play(Sound.BasketDrop);
    }

    private void FinishMove()
    {
        // 도착한 카드를 치운 뒤 분류를 확정하고 다음 카드 준비
        _movingCard = null;
        RemoveTop();
        if (!_runner.TryProcessNextCard(false))
        {
            // 로그아웃 등으로 분류하지 못했으면 다음 갱신 때 Game 상태대로 다시 놓기
            Clear();
        }

        Refresh();
    }

    private void ClickPack()
    {
        // 예약이 없거나 재생 중이거나 이미 클리어했을 때 입력 차단
        if (_runner.Screen != GameScreen.Playing || _game == null || _game.IsBusy || !_game.CanPlay
            || _game.Reservations.Count == 0 || _isDealing || (_packOpening && _packOpening.IsPlaying))
        {
            return;
        }

        // 첫 클릭은 확대, 두 번째 클릭은 개봉
        if (!_isPackEnlarged)
        {
            _isPackEnlarged = true;
            SoundPlayer.Play(Sound.PackChoose);
            Refresh();
            return;
        }

        // 포장지가 열린 뒤에만 실제 예약 팩의 개봉 확정
        if (_packOpening && _packOpening.Play(OpenAnimatedPack, FinishOpening))
        {
            _flowHint.text = "팩 개봉 중";
            SoundPlayer.Play(Sound.PackTear);
        }
    }

    private void OpenAnimatedPack()
    {
        // 화면 전환으로 판이 바뀐 경우 예약과 카드 생성 중단
        if (_runner.Screen != GameScreen.Playing || _runner.Game != _game)
        {
            return;
        }

        if (_runner.TryStartNextPack())
        {
            DealCards();
            _isDealing = true;
            SoundPlayer.Play(Sound.PackOpen);
            PlayDeal();
        }
    }

    private void FinishOpening()
    {
        // 포장지만 치우고, 카드가 놓이지 않았으면 다음 팩 표시
        _packButton.gameObject.SetActive(false);
        _isPackEnlarged = false;
        Refresh();
    }

    private void PlayDeal()
    {
        // 포장지가 빠지는 동안 카드가 차례로 솟아올라 겹친 뒤 한 장씩 가운데로 정렬
        var sequence = DOTween.Sequence().SetUpdate(true);
        for (int i = 0; i < _cards.Count; i++)
        {
            var rect = _cards[i].GetComponent<RectTransform>();
            var pose = RisePoses[i % RisePoses.Length];
            var target = CardPosition(i);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.zero;
            rect.localRotation = Quaternion.Euler(0f, 0f, -pose.z);

            // 뒤쪽 카드부터 작게 나타나 커지며 위로 솟기
            var rise = RiseDelay + i * RiseInterval;
            sequence.Insert(rise, rect.DOAnchorPos(new Vector2(pose.x, pose.y), RiseSeconds).SetEase(Ease.OutCubic));
            sequence.Insert(rise, rect.DOScale(1f, RiseSeconds).SetEase(Ease.OutCubic));
            sequence.Insert(rise, rect.DOLocalRotate(new Vector3(0f, 0f, pose.z), RiseSeconds).SetEase(Ease.OutCubic));

            // 맨 윗장부터 반듯하게 내려앉기
            var land = LandDelay + (_cards.Count - 1 - i) * LandInterval;
            sequence.Insert(land, rect.DOAnchorPos(target, LandSeconds).SetEase(Ease.OutBack, 1.1f));
            sequence.Insert(land, rect.DOLocalRotate(Vector3.zero, LandSeconds).SetEase(Ease.OutCubic));
        }

        sequence.InsertCallback(LandDelay, () => SoundPlayer.Play(Sound.CardDeal));
        _dealTween = sequence.OnComplete(() =>
        {
            // 카드 정리 완료 뒤에만 맨 윗장 입력 허용
            _dealTween = null;
            _isDealing = false;
            ShowGlow(false);
            Refresh();
        });
    }

    private void Refresh()
    {
        // 새 게임이나 로그아웃으로 판이 바뀌면 작업대 비우기
        if (_game != _runner.Game)
        {
            Clear();
            _game = _runner.Game;
        }

        // 다른 화면으로 이동하면 개봉 예약을 더 진행하지 않고 표시 정리
        if (_runner.Screen != GameScreen.Playing)
        {
            Clear();
            return;
        }

        // 자동 수익과 추가 구매 알림이 개봉 연출을 덮어쓰지 않게 중단
        if ((_packOpening && _packOpening.IsPlaying) || _isDealing)
        {
            return;
        }

        if (_movingCard != null || _hitReveal.IsPlaying)
        {
            return;
        }

        // 처리 중인 팩이 있는데 놓인 카드가 없으면 남은 카드 놓기
        if (_game.IsBusy && _cards.Count == 0)
        {
            DealCards();
            ShowGlow(true);
        }

        // 카드가 없을 때만 다음 예약 팩 표시
        var hasPack = !_game.IsBusy && _game.Reservations.Count > 0;
        _packButton.gameObject.SetActive(hasPack);
        if (hasPack)
        {
            _packOpening.Show(_game.Reservations[0], _isPackEnlarged);
            _packLabel.text = _runner.Spec.Packs[_game.Reservations[0]].Name;
        }

        if (_cards.Count > 0)
        {
            _cards[_cards.Count - 1].SetInputEnabled(true);
        }

        RefreshHint();
    }

    private void DealCards()
    {
        // 다음에 분류할 카드가 맨 위에 오게 놓기
        for (int i = _game.ActiveCards.Count - 1; i >= _game.NextCardIndex; i--)
        {
            var opened = _game.ActiveCards[i];
            var card = Instantiate(_cardTemplate, _cardStack);
            card.gameObject.SetActive(true);
            card.Initialize(this, opened, GradeOf(opened.Grade), !opened.Card.IsUnknown && opened.Grade >= _runner.Spec.Settings.PriceDisplayMinGrade
                ? CardText.NameAndPrice(opened.Card.Id, _game.CardValue(opened.Card.Id))
                : "");
            _cards.Add(card);
        }

        LayoutCards();
    }

    private void ShowGlow(bool isInstant)
    {
        // 맨 뒤에 놓인 마지막 카드만 팩의 평소 등급 색에서 시작
        _cardGlow.Show(_cards[0], _game.Packs[_game.ActivePackIndex.Value].Slots.NormalGrade, isInstant);
    }

    private GradeRow GradeOf(int grade)
    {
        // 기획 표에서 등급 색과 약자 찾기
        return _runner.Spec.Grades.First(row => row.Grade == grade);
    }

    private void RemoveTop()
    {
        // 분류가 끝난 맨 윗장 제거
        var card = _cards[_cards.Count - 1];
        _cards.RemoveAt(_cards.Count - 1);
        Destroy(card.gameObject);
        LayoutCards();
    }

    private Vector2 CardPosition(int index)
    {
        // 남은 맨 윗장의 중심을 작업대 원점에 고정하고 뒤 카드는 오른쪽 위로 어긋나게 배치
        float offset = (_cards.Count - 1 - index) * 10f;
        return new Vector2(offset, offset);
    }

    private void LayoutCards()
    {
        // 분류 후 다음 카드도 같은 화면 중앙에 배치
        for (int i = 0; i < _cards.Count; i++)
        {
            _cards[i].GetComponent<RectTransform>().anchoredPosition = CardPosition(i);
        }
    }

    private void Clear()
    {
        // 중단된 개봉과 카드더미 정리 연출 종료
        _packOpening?.Cancel();
        _hitReveal.Cancel();
        SetHintVisible(true);
        _dealTween?.Kill();
        _dealTween = null;
        _isDealing = false;

        // 놓인 카드와 팩 모두 제거, 이동 중인 카드의 트윈은 SetLink로 함께 종료
        while (_cards.Count > 0)
        {
            RemoveTop();
        }

        _cardGlow.Hide();
        _movingCard = null;
        _isPackEnlarged = false;
        _packButton.gameObject.SetActive(false);
        SetGuides(false, false);
    }

    private void SetGuides(bool canRegister, bool canSell)
    {
        // 카드를 놓을 수 있는 쪽만 표시
        foreach (var guide in _hitGuides)
        {
            guide.SetActive(guide.transform.IsChildOf(_keepZone) ? canRegister : canSell);
        }
    }

    private string ChoiceHint(OpenedCard card)
    {
        if (card.Card.IsUnknown)
        {
            return $"판매 {MoneyText.Format(0m)}";
        }

        // 등록하면 받는 보너스와 팔 때의 값, 등록할 수 없으면 그 이유
        if (_game.CanRegisterNextCard)
        {
            var value = _game.CardValue(card.Card.Id);
            return $"도감에 등록 +{MoneyText.Format(value * _runner.Spec.Settings.RegistrationBonusRate)} / 판매 {MoneyText.Format(value)}";
        }

        return _game.Dex.IsRegistered(card.Card.Id) ? "이미 모은 카드, 오른쪽에 놓아 판매" : "이 등급은 다 모음, 오른쪽에 놓아 판매";
    }

    private void RefreshHint()
    {
        // 지금 할 수 있는 동작 안내
        var top = _runner.Screen == GameScreen.Playing ? _cards.LastOrDefault() : null;
        var isChoosing = top != null && top.IsFaceUp && _movingCard == null;
        SetGuides(isChoosing && !_isGuided && _game.CanRegisterNextCard, isChoosing && !_isGuided);
        if (_runner.Screen != GameScreen.Playing)
        {
            return;
        }

        if (_cards.Count > 0)
        {
            _flowHint.text = isChoosing
                ? ChoiceHint(top.Card)
                : $"카드를 눌러 뒤집기 ({_cards.Count}장 남음)";
            return;
        }

        var count = _game.Reservations.Count;
        _flowHint.text = count == 0 ? "왼쪽에서 팩 구매" : $"팩을 눌러 {(_isPackEnlarged ? "개봉" : "확대")} (예약 {count}/{Economy.MaxReservations})";
    }
}
