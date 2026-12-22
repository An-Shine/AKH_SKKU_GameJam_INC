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

    [SerializeField] private GameRunner _runner;
    [SerializeField] private Button _packButton;
    [SerializeField] private TMP_Text _packLabel;
    [SerializeField] private TMP_Text _flowHint;
    [SerializeField] private CardView _cardTemplate;
    [SerializeField] private RectTransform _cardStack;
    [SerializeField] private RectTransform _dragLayer;

    // 왼쪽 도감과 오른쪽 판매 패널
    [SerializeField] private RectTransform _keepZone;
    [SerializeField] private RectTransform _sellZone;
    [SerializeField] private SaleBasketView _saleBasket;

    // 남은 카드, 마지막이 맨 윗장
    private readonly List<CardView> _cards = new List<CardView>();
    private Game _game;
    private CardView _movingCard;
    private bool _isPackEnlarged;

    public RectTransform DragLayer => _dragLayer;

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
    }

    public void TurnUpCard(CardView card)
    {
        // 맨 윗장만 뒤집기
        if (_movingCard != null || card != _cards.LastOrDefault())
        {
            return;
        }

        card.TurnUp();
        if (card.Card.IsHit)
        {
            // 히트는 바로 도감에 등록하고 보관과 판매 선택 대기
            _runner.TryProcessNextCard();
            RefreshHint();
            return;
        }

        // 일반 카드는 잠시 보여 준 뒤 신규면 도감, 중복이면 바구니로 이동
        var isNew = !_game.Dex.IsRegistered(card.Card.Card.Id);
        var zone = isNew ? _keepZone : _sellZone;
        _flowHint.text = isNew ? "신규! 도감에 등록" : "중복 카드는 판매 바구니로";
        _movingCard = card;
        card.SetInputEnabled(false);
        DOTween.Sequence()
            .AppendInterval(ReadSeconds)
            .AppendCallback(() => card.transform.SetParent(_dragLayer, true))
            .Append(card.transform.DOMove(zone.TransformPoint(zone.rect.center), MoveSeconds).SetEase(Ease.InQuad))
            .Join(card.transform.DOScale(0.4f, MoveSeconds))
            .OnComplete(FinishMove)
            .SetLink(card.gameObject);
    }

    public bool CanDrag(CardView card)
    {
        // 선택을 기다리는 히트 카드만 허용
        return card == _cards.LastOrDefault() && card.IsFaceUp && _movingCard == null
            && _runner.Screen == GameScreen.Playing && _game.Dex.PendingHit.HasValue && !_saleBasket.IsPreviewOpen;
    }

    public bool TryDropHit(CardView card, Vector2 screenPosition)
    {
        // 왼쪽 도감이면 보관, 오른쪽 판매 패널이면 판매, 그 밖이면 거부
        var keep = RectTransformUtility.RectangleContainsScreenPoint(_keepZone, screenPosition, null);
        if (!CanDrag(card) || (!keep && !RectTransformUtility.RectangleContainsScreenPoint(_sellZone, screenPosition, null)))
        {
            return false;
        }

        RemoveTop();
        _runner.TryResolveHit(keep);
        Refresh();
        return true;
    }

    private void FinishMove()
    {
        // 도착한 카드를 치운 뒤 분류를 확정하고 다음 카드 준비
        _movingCard = null;
        RemoveTop();
        if (!_runner.TryProcessNextCard())
        {
            // 로그아웃 등으로 분류하지 못했으면 다음 갱신 때 Game 상태대로 다시 놓기
            Clear();
        }

        Refresh();
    }

    private void ClickPack()
    {
        // 첫 클릭은 확대, 두 번째 클릭은 개봉
        if (!_isPackEnlarged)
        {
            _isPackEnlarged = true;
            Refresh();
            return;
        }

        _isPackEnlarged = false;
        _runner.TryStartNextPack();
    }

    private void Refresh()
    {
        // 새 게임이나 로그아웃으로 판이 바뀌면 작업대 비우기
        if (_game != _runner.Game)
        {
            Clear();
            _game = _runner.Game;
        }

        if (_runner.Screen != GameScreen.Playing || _movingCard != null)
        {
            return;
        }

        // 처리 중인 팩이 있는데 놓인 카드가 없으면 남은 카드 놓기
        if (_game.IsBusy && _cards.Count == 0)
        {
            DealCards();
        }

        // 카드가 없을 때만 다음 예약 팩 표시
        var hasPack = !_game.IsBusy && _game.Reservations.Count > 0;
        _packButton.gameObject.SetActive(hasPack);
        if (hasPack)
        {
            _packButton.GetComponent<RectTransform>().sizeDelta = _isPackEnlarged ? new Vector2(300f, 420f) : new Vector2(180f, 260f);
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
        // 히트 선택 대기 중이면 이미 뒤집은 히트 카드부터, 아니면 다음 카드부터 맨 위에 놓기
        var isHitPending = _game.Dex.PendingHit.HasValue;
        var first = isHitPending ? _game.NextCardIndex - 1 : _game.NextCardIndex;
        for (int i = _game.ActiveCards.Count - 1; i >= first; i--)
        {
            var opened = _game.ActiveCards[i];
            var card = Instantiate(_cardTemplate, _cardStack);
            card.gameObject.SetActive(true);
            card.GetComponent<RectTransform>().anchoredPosition = new Vector2(_cards.Count * 10f, _cards.Count * 10f);
            card.Initialize(this, opened, GradeOf(opened.Grade), opened.Grade >= _runner.Spec.Settings.PriceDisplayMinGrade
                ? CardText.NameAndPrice(opened.Card.Id, _game.CardValue(opened.Card.Id))
                : "");
            _cards.Add(card);
        }

        if (isHitPending)
        {
            _cards[_cards.Count - 1].TurnUp();
        }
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
    }

    private void Clear()
    {
        // 놓인 카드와 팩 모두 제거, 이동 중인 카드의 트윈은 SetLink로 함께 종료
        while (_cards.Count > 0)
        {
            RemoveTop();
        }

        _movingCard = null;
        _isPackEnlarged = false;
        _packButton.gameObject.SetActive(false);
    }

    private void RefreshHint()
    {
        // 지금 할 수 있는 동작 안내
        if (_runner.Screen != GameScreen.Playing)
        {
            return;
        }

        if (_cards.Count > 0)
        {
            _flowHint.text = _game.Dex.PendingHit.HasValue
                ? "히트! 왼쪽은 보관, 오른쪽은 판매"
                : $"카드를 눌러 뒤집기 ({_cards.Count}장 남음)";
            return;
        }

        var count = _game.Reservations.Count;
        _flowHint.text = count == 0 ? "왼쪽에서 팩 구매" : $"팩을 눌러 {(_isPackEnlarged ? "개봉" : "확대")} (예약 {count}개)";
    }
}
