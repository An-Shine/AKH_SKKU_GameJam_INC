using System;
using System.Collections.Generic;
using System.Linq;

// 팩 구매와 순차 개봉 및 카드 분류를 경제 규칙으로 연결
public sealed class Game
{
    private const int MaxGrade = 8;

    private readonly GamePack[] _packs;
    private readonly PackCardList[] _packCards;
    private readonly Dictionary<string, decimal> _cardValues;
    private readonly Economy _economy;
    private readonly IRandomSource _random;
    private readonly decimal _registrationBonusRate;
    private readonly decimal _completionBonusPerPack;
    private readonly decimal _keptHitWeight;
    private readonly int _tutorialHitPackIndex;
    private readonly decimal _salesEndingAmount;
    private readonly int _autoProcessPackIndex;
    private readonly BestCardTracker _bestCardTracker = new BestCardTracker();

    public Game(IReadOnlyList<GamePack> packs, IReadOnlyDictionary<string, decimal> cardValues,
        decimal startingMoney, decimal registrationBonusRate, decimal completionBonusPerPack,
        decimal keptHitWeight, int tutorialHitPackIndex, IRandomSource random,
        decimal salesEndingAmount, int autoProcessPackIndex)
        : this(packs, cardValues, startingMoney, registrationBonusRate, completionBonusPerPack,
            keptHitWeight, tutorialHitPackIndex, random)
    {
        // 기존 판 조립 뒤 진행 설정을 별도 규칙에 연결
        if (autoProcessPackIndex < 0 || autoProcessPackIndex >= _packs.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(autoProcessPackIndex));
        }
        Progress = new GameProgress(_packs[autoProcessPackIndex].Price, salesEndingAmount);
        _salesEndingAmount = salesEndingAmount;
        _autoProcessPackIndex = autoProcessPackIndex;
    }

    public GameProgress Progress { get; }
    public BestCard? BestCard => _bestCardTracker.Best;
    public bool CanPlay => Progress == null || Progress.CanPlay;
    public bool AutoProcessUnlocked => Progress != null && Progress.IsAutoProcessUnlocked(TotalSales);

    public Game(IReadOnlyList<GamePack> packs, IReadOnlyDictionary<string, decimal> cardValues,
        decimal startingMoney, decimal registrationBonusRate, decimal completionBonusPerPack,
        decimal keptHitWeight, int tutorialHitPackIndex, IRandomSource random)
    {
        // 필수 데이터와 설정 범위 검사
        if (packs == null)
        {
            throw new ArgumentNullException(nameof(packs));
        }
        if (cardValues == null)
        {
            throw new ArgumentNullException(nameof(cardValues));
        }
        _random = random ?? throw new ArgumentNullException(nameof(random));
        if (packs.Count == 0 || packs.Any(pack => pack == null))
        {
            throw new ArgumentException("유효한 팩 목록 필요", nameof(packs));
        }
        if (registrationBonusRate < 0m || registrationBonusRate > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(registrationBonusRate));
        }
        if (completionBonusPerPack < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(completionBonusPerPack));
        }
        if (keptHitWeight < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(keptHitWeight));
        }
        if (tutorialHitPackIndex < 0 || tutorialHitPackIndex >= packs.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(tutorialHitPackIndex));
        }

        // 판 데이터 복사와 모든 수록 카드의 가격 확보 확인
        _packs = packs.ToArray();
        _packCards = _packs.Select(pack => pack.Cards).ToArray();
        _cardValues = new Dictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var pair in cardValues)
        {
            if (pair.Value < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(cardValues));
            }
            _cardValues.Add(pair.Key, pair.Value);
        }
        foreach (var pack in _packs)
        {
            for (int grade = 1; grade <= MaxGrade; grade++)
            {
                foreach (var card in pack.Cards.CardsOf(grade))
                {
                    if (!_cardValues.ContainsKey(card.Id))
                    {
                        throw new ArgumentException("수록 카드 가격 누락", nameof(cardValues));
                    }
                }
            }
        }

        // 규칙 상태와 이번 판 설정 연결
        _economy = new Economy(startingMoney, _packs.Select(pack => pack.Price).ToArray());
        _registrationBonusRate = registrationBonusRate;
        _completionBonusPerPack = completionBonusPerPack;
        _keptHitWeight = keptHitWeight;
        _tutorialHitPackIndex = tutorialHitPackIndex;
    }

    public IReadOnlyList<GamePack> Packs => Array.AsReadOnly(_packs);

    public GameSave ToSave()
    {
        // 진행 설정 없는 판의 저장 거부
        if (Progress == null)
        {
            throw new InvalidOperationException("진행 설정 없는 판은 저장할 수 없음");
        }

        // 판 설정과 팩 구성 및 진행 상태를 복사해 저장 데이터로 변환
        return new GameSave
        {
            Packs = _packs.Select(ToPackSave).ToList(),
            CardValues = new Dictionary<string, decimal>(_cardValues),
            RegistrationBonusRate = _registrationBonusRate,
            CompletionBonusPerPack = _completionBonusPerPack,
            KeptHitWeight = _keptHitWeight,
            SalesEndingAmount = _salesEndingAmount,
            TutorialHitPackIndex = _tutorialHitPackIndex,
            AutoProcessPackIndex = _autoProcessPackIndex,
            Money = Money,
            TotalSales = TotalSales,
            IncomeRemainderSeconds = IncomeRemainderSeconds,
            Reservations = Reservations.ToList(),
            RegisteredIds = Dex.RegisteredIds.ToList(),
            SellBasket = Dex.SellBasket.Select(ToOpenedCardSave).ToList(),
            KeptHitCounts = Enumerable.Range(0, _packs.Length).Select(Dex.KeptCount).ToList(),
            TutorialHitUsed = TutorialHitUsed,
            BestCard = BestCard is BestCard best
                ? new BestCardSave
                {
                    Card = ToCardSave(best.Card),
                    Grade = best.Grade,
                    MarketPrice = best.MarketPrice
                }
                : null,
            ActivePackIndex = ActivePackIndex,
            ActiveCards = ActiveCards.Select(ToOpenedCardSave).ToList(),
            NextCardIndex = NextCardIndex,
            HitPending = Dex.PendingHit.HasValue,
            SalesEndingAchieved = Progress.SalesEndingAchieved,
            DexEndingAchieved = Progress.DexEndingAchieved
        };
    }

    private static PackSave ToPackSave(GamePack pack)
    {
        // 슬롯과 가격 및 수록한 등급의 카드 복사
        return new PackSave
        {
            Price = pack.Price.Price,
            UnlockCost = pack.Price.UnlockCost,
            FixedGrades = pack.Slots.FixedGrades.ToList(),
            NormalGrade = pack.Slots.NormalGrade,
            HitGrade = pack.Slots.HitGrade,
            BaseHitChance = pack.Slots.BaseHitChance,
            CardsByGrade = Enumerable.Range(1, MaxGrade)
                .Select(grade => (Grade: grade, Cards: pack.Cards.CardsOf(grade)))
                .Where(entry => entry.Cards.Count > 0)
                .ToDictionary(
                    entry => entry.Grade,
                    entry => entry.Cards.Select(ToCardSave).ToList())
        };
    }

    private static CardSave ToCardSave(CardCandidate card)
    {
        // 카드 식별 정보를 저장 데이터로 복사
        return new CardSave { Id = card.Id, HasImage = card.HasImage };
    }

    private static OpenedCardSave ToOpenedCardSave(OpenedCard card)
    {
        // 뽑힌 카드의 등급과 히트 여부를 저장 데이터로 복사
        return new OpenedCardSave { Card = ToCardSave(card.Card), Grade = card.Grade, IsHit = card.IsHit };
    }

    public static bool TryRestore(GameSave save, IRandomSource random, out Game game)
    {
        // 저장된 구성과 보유금으로 뽑기 없이 판 조립
        game = new Game(save.Packs.Select(ToGamePack).ToArray(), save.CardValues, save.Money,
            save.RegistrationBonusRate, save.CompletionBonusPerPack, save.KeptHitWeight, save.TutorialHitPackIndex,
            random, save.SalesEndingAmount, save.AutoProcessPackIndex);

        // 처리 중인 팩과 뽑힌 카드 및 처리한 장수 되돌리기
        game.ActivePackIndex = save.ActivePackIndex;
        game.ActiveCards = Array.AsReadOnly(save.ActiveCards.Select(ToOpenedCard).ToArray());
        game.NextCardIndex = save.NextCardIndex;

        // 히트 대기면 마지막으로 처리한 카드를 대기 카드로 선택
        var pendingHit = save.HitPending ? game.ActiveCards[save.NextCardIndex - 1] : (OpenedCard?)null;

        // 저장된 진행 상태 되돌리기
        game._economy.Restore(save.TotalSales, save.IncomeRemainderSeconds, save.Reservations);
        game.Dex.Restore(save.RegisteredIds, save.SellBasket.Select(ToOpenedCard).ToArray(), save.KeptHitCounts,
            pendingHit, save.ActivePackIndex.GetValueOrDefault());
        game.Progress.Restore(save.SalesEndingAchieved, save.DexEndingAchieved);
        game.TutorialHitUsed = save.TutorialHitUsed;
        if (save.BestCard != null)
        {
            var card = ToCandidate(save.BestCard.Card);
            game._bestCardTracker.Restore(new BestCard(new OpenedCard(card, save.BestCard.Grade, false), save.BestCard.MarketPrice));
        }
        return true;
    }

    private static CardCandidate ToCandidate(CardSave card)
    {
        // 저장 데이터의 카드 식별 정보를 후보 카드로 복원
        return new CardCandidate(card.Id, card.HasImage);
    }

    private static OpenedCard ToOpenedCard(OpenedCardSave card)
    {
        // 저장 데이터의 등급과 히트 여부로 뽑힌 카드 복원
        return new OpenedCard(ToCandidate(card.Card), card.Grade, card.IsHit);
    }

    private static GamePack ToGamePack(PackSave pack)
    {
        // 저장된 카드로 수록 목록을 만들고 슬롯과 가격 연결
        var cards = PackCardList.Restore(pack.CardsByGrade.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<CardCandidate>)pair.Value.Select(ToCandidate).ToArray()));
        var slots = new PackSlots(pack.FixedGrades, pack.NormalGrade, pack.HitGrade, pack.BaseHitChance);
        return new GamePack(slots, cards, new PackPrice(pack.Price, pack.UnlockCost));
    }

    public Dex Dex { get; } = new Dex();
    public decimal Money => _economy.Money;
    public decimal TotalSales => _economy.TotalSales;
    public IReadOnlyList<int> Reservations => _economy.Reservations;
    public IReadOnlyList<OpenedCard> ActiveCards { get; private set; } = Array.Empty<OpenedCard>();
    public int? ActivePackIndex { get; private set; }
    public int NextCardIndex { get; private set; }
    public bool IsBusy => ActivePackIndex.HasValue;
    public bool TutorialHitUsed { get; private set; }

    public decimal IncomeRemainderSeconds => _economy.IncomeRemainderSeconds;

    public decimal Tick(decimal elapsedSeconds, PassiveIncomeSpec spec)
    {
        // 정지 중에도 기존 시간과 기획 표 입력 계약 유지
        if (elapsedSeconds < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        }
        if (spec == null)
        {
            throw new ArgumentNullException(nameof(spec));
        }
        if (!CanPlay)
        {
            return 0m;
        }

        // 실제 도감 등록 종류 수로 경과 시간의 자동 수익 처리
        return _economy.Tick(elapsedSeconds, Dex.RegisteredIds.Count, spec);
    }

    public bool IsUnlocked(int packIndex)
    {
        // 누적 판매액 해금 규칙 호출
        return _economy.IsUnlocked(packIndex);
    }

    public bool TryBuy(int packIndex)
    {
        // 클리어로 종료한 판의 결제 중단
        if (!CanPlay)
        {
            return false;
        }

        // 처리 중인 팩과 관계없이 결제된 예약 누적
        return _economy.TryBuy(packIndex);
    }

    public bool TryStartNextPack()
    {
        // 현재 분류와 히트 선택이 끝나기 전 다음 개봉 중단
        var reservations = _economy.Reservations;
        if (!CanPlay || IsBusy || Dex.PendingHit.HasValue || reservations.Count == 0)
        {
            return false;
        }

        // 보관 가중치와 튜토리얼 확정을 기존 개봉 규칙에 전달
        int packIndex = reservations[0];
        var pack = _packs[packIndex];
        decimal hitChance = PackHitChance.Current(pack.Slots.BaseHitChance, Dex.KeptCount(packIndex), _keptHitWeight, 0m);
        var opened = PackOpener.Open(pack.Slots, pack.Cards, hitChance, _random, packIndex, _tutorialHitPackIndex, TutorialHitUsed, out bool consumed);

        // 개봉 성공 뒤 예약 출고와 현재 처리 상태 확정
        _economy.TryTakeReservation(out _);
        ActiveCards = Array.AsReadOnly(opened.ToArray());
        foreach (var card in ActiveCards)
        {
            _bestCardTracker.Record(card, _cardValues[card.Card.Id]);
        }
        ActivePackIndex = packIndex;
        NextCardIndex = 0;
        TutorialHitUsed |= consumed;
        return true;
    }

    public bool TryProcessNextCard()
    {
        // 대기 히트 또는 처리할 카드가 없으면 입력 중단
        if (!IsBusy || Dex.PendingHit.HasValue || NextCardIndex >= ActiveCards.Count)
        {
            return false;
        }

        // 등록 상태 변경 전 신규 일반 카드의 보너스 수용 범위 검사
        var card = ActiveCards[NextCardIndex];
        if (!card.IsHit && !Dex.IsRegistered(card.Card.Id))
        {
            _ = Money + _cardValues[card.Card.Id] * _registrationBonusRate;
        }

        // 한 장 분류 결과의 등록 보너스만 보유금 반영
        decimal bonus = Dex.Receive(ActivePackIndex.Value, card, _cardValues[card.Card.Id], _registrationBonusRate);
        _economy.AddRegistrationBonus(bonus);
        NextCardIndex++;
        FinishPackIfReady();
        EvaluateProgress();
        return true;
    }

    public bool TryResolveHit(bool keep)
    {
        // 현재 팩의 히트 선택을 한 번만 처리
        if (!IsBusy || !Dex.TryResolveHit(keep))
        {
            return false;
        }
        FinishPackIfReady();
        EvaluateProgress();
        return true;
    }

    public decimal Settle()
    {
        // 클리어로 종료한 판의 바구니 정산 중단
        if (!CanPlay)
        {
            return 0m;
        }

        // 현재 도감 완성에 따른 전체 바구니 정산
        decimal amount = _economy.Settle(Dex, _cardValues, _packCards, _completionBonusPerPack);
        EvaluateProgress();
        return amount;
    }

    private void EvaluateProgress()
    {
        // 엔딩 달성 기록과 현재 팩 및 히트 선택의 유휴 여부 전달
        Progress?.Evaluate(TotalSales, _packCards.All(cards => Dex.IsPackComplete(cards)),
            !IsBusy && !Dex.PendingHit.HasValue);
    }

    private void FinishPackIfReady()
    {
        // 마지막 카드와 히트 선택까지 끝나면 다음 예약 시작 허용
        if (NextCardIndex == ActiveCards.Count && !Dex.PendingHit.HasValue)
        {
            ActivePackIndex = null;
        }
    }
}
