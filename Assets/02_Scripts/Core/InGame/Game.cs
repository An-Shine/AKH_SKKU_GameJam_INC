using System;
using System.Collections.Generic;
using System.Linq;

// 팩 구매와 순차 개봉 및 카드 분류를 경제 규칙으로 연결
public sealed class Game
{
    private const int MaxGrade = 8;
    private const int CardsPerPack = 5;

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
    private readonly int[] _feverCounts;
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
        _feverCounts = new int[_packs.Length];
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
            Version = GameSave.CurrentVersion,
            HasCleared = Progress.HasCleared,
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
            FeverCounts = _feverCounts.ToList(),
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

    // 저장 데이터가 있고 클리어하지 않은 판인지 판정
    public static bool CanResume(GameSave save)
    {
        // 버전과 내용은 복원에서 검사
        return save != null && !save.HasCleared;
    }

    // feverLimits: 지금 기획 표의 팩별 Fever 천장, 없으면 천장 없이 복원
    public static bool TryRestore(GameSave save, IRandomSource random, out Game game, IReadOnlyList<int> feverLimits = null)
    {
        // 난수 누락은 저장 데이터와 관계없는 호출 오류로 거부
        if (random == null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        // 깨진 데이터는 판을 만들기 전에 실패 처리
        game = null;
        if (!IsValidSave(save))
        {
            return false;
        }

        // 저장된 구성과 보유금으로 뽑기 없이 판 조립
        game = new Game(save.Packs.Select((pack, index) => ToGamePack(pack, feverLimits?.ElementAtOrDefault(index) ?? 0)).ToArray(), save.CardValues, save.Money,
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

        // 게이지는 지금 천장까지만 되돌리고, 게이지가 없던 세이브는 0부터 시작
        for (int i = 0; save.FeverCounts != null && i < save.FeverCounts.Count; i++)
        {
            game._feverCounts[i] = Math.Min(save.FeverCounts[i], game._packs[i].Slots.FeverLimit);
        }

        if (save.BestCard != null)
        {
            var card = ToCandidate(save.BestCard.Card);
            game._bestCardTracker.Restore(new BestCard(new OpenedCard(card, save.BestCard.Grade, false), save.BestCard.MarketPrice));
        }
        return true;
    }

    private static bool IsValidSave(GameSave save)
    {
        // 이어할 수 있는 지금 버전인지 본 뒤 팩 구성부터 차례로 검사
        return CanResume(save)
            && save.Version == GameSave.CurrentVersion
            && HasValidPacks(save)
            && HasValidRules(save)
            && HasValidProgress(save)
            && HasValidActiveCards(save);
    }

    private static bool HasValidPacks(GameSave save)
    {
        // 팩 구성과 가격이 있고 첫 팩만 해금 금액이 없으며 수록 카드마다 가격이 있는지 검사
        return save.Packs != null
            && save.CardValues != null
            && save.CardValues.Values.All(value => value >= 0m)
            && save.Packs.Count > 0
            && save.Packs.All(IsValidPack)
            && save.Packs.Select((pack, index) => pack.UnlockCost.HasValue == index > 0).All(valid => valid)
            && ListedCards(save.Packs).All(card => save.CardValues.ContainsKey(card.Id));
    }

    private static IEnumerable<CardSave> ListedCards(IEnumerable<PackSave> packs)
    {
        // 모든 팩의 모든 등급 수록 카드 나열
        return packs.SelectMany(pack => pack.CardsByGrade.Values).SelectMany(cards => cards);
    }

    private static bool IsValidPack(PackSave pack)
    {
        // 수록 목록과 슬롯 및 가격이 팩 생성자의 허용 범위인지 검사
        return pack != null
            && pack.FixedGrades != null
            && pack.CardsByGrade != null
            && pack.CardsByGrade.All(pair => pair.Key >= 1 && pair.Key <= MaxGrade && pair.Value != null
                && pair.Value.All(card => card != null && !string.IsNullOrEmpty(card.Id)))
            && pack.FixedGrades.Count == CardsPerPack - 1
            && pack.FixedGrades.Append(pack.NormalGrade).Append(pack.HitGrade)
                .All(grade => pack.CardsByGrade.TryGetValue(grade, out var cards) && cards.Count > 0)
            && pack.BaseHitChance >= 0m && pack.BaseHitChance <= 1m
            && pack.Price > 0m
            && pack.UnlockCost.GetValueOrDefault() >= 0m;
    }

    private static bool HasValidRules(GameSave save)
    {
        // 규칙 값이 판 생성자의 허용 범위인지 검사
        return save.RegistrationBonusRate >= 0m && save.RegistrationBonusRate <= 1m
            && save.CompletionBonusPerPack >= 0m
            && save.KeptHitWeight >= 0m
            && save.SalesEndingAmount > 0m
            && IsPackIndex(save, save.TutorialHitPackIndex)
            && IsPackIndex(save, save.AutoProcessPackIndex);
    }

    private static bool HasValidProgress(GameSave save)
    {
        // 돈과 예약 및 보관 수의 범위, 도감과 바구니 및 최고 카드의 수록 여부 검사
        return save.Money >= 0m
            && save.TotalSales >= 0m
            && save.IncomeRemainderSeconds >= 0m
            && save.Reservations != null
            && save.Reservations.All(packIndex => IsPackIndex(save, packIndex))
            && save.KeptHitCounts != null
            && save.KeptHitCounts.Count == save.Packs.Count
            && save.KeptHitCounts.All(count => count >= 0)
            && (save.FeverCounts == null
                || (save.FeverCounts.Count == save.Packs.Count && save.FeverCounts.All(count => count >= 0)))
            && save.RegisteredIds != null
            && save.RegisteredIds.Distinct().Count() == save.RegisteredIds.Count
            && save.RegisteredIds.All(id => ListedCards(save.Packs).Any(card => card.Id == id))
            && save.SellBasket != null
            && save.SellBasket.All(card => card != null && IsListed(save.Packs, card.Card, card.Grade))
            && (save.BestCard == null
                || (save.BestCard.MarketPrice >= 0m && IsListed(save.Packs, save.BestCard.Card, save.BestCard.Grade)));
    }

    private static bool HasValidActiveCards(GameSave save)
    {
        // 뽑힌 카드의 수록 여부를 본 뒤 처리 중과 유휴를 나눠 검사
        return save.ActiveCards != null
            && save.ActiveCards.All(card => card != null && IsListed(save.Packs, card.Card, card.Grade))
            && (save.ActivePackIndex is int packIndex
                ? IsValidProcessing(save, packIndex)
                : !save.HitPending && save.NextCardIndex == save.ActiveCards.Count);
    }

    private static bool IsValidProcessing(GameSave save, int packIndex)
    {
        // 처리 중인 팩의 5장과 처리한 장수 범위 검사
        // 히트 대기면 마지막으로 처리한 카드가 히트, 아니면 남은 카드가 있어야 함
        return IsPackIndex(save, packIndex)
            && save.ActiveCards.Count == CardsPerPack
            && save.ActiveCards.All(card => IsListed(new[] { save.Packs[packIndex] }, card.Card, card.Grade))
            && save.NextCardIndex >= 0
            && save.NextCardIndex <= CardsPerPack
            && (save.HitPending
                ? save.NextCardIndex > 0 && save.ActiveCards[save.NextCardIndex - 1].IsHit
                : save.NextCardIndex < CardsPerPack);
    }

    private static bool IsPackIndex(GameSave save, int packIndex)
    {
        // 저장된 팩 목록 범위 검사
        return packIndex >= 0 && packIndex < save.Packs.Count;
    }

    private static bool IsListed(IEnumerable<PackSave> packs, CardSave card, int grade)
    {
        // 받은 팩 중 하나라도 그 등급에 수록한 카드인지 검사
        return card != null && packs.Any(pack =>
            pack.CardsByGrade.TryGetValue(grade, out var cards) && cards.Any(listed => listed.Id == card.Id));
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

    private static GamePack ToGamePack(PackSave pack, int feverLimit)
    {
        // 저장된 카드로 수록 목록을 만들고 슬롯과 가격 연결
        var cards = PackCardList.Restore(pack.CardsByGrade.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<CardCandidate>)pair.Value.Select(ToCandidate).ToArray()));
        var slots = new PackSlots(pack.FixedGrades, pack.NormalGrade, pack.HitGrade, pack.BaseHitChance, feverLimit);
        return new GamePack(slots, cards, new PackPrice(pack.Price, pack.UnlockCost));
    }

    public Dex Dex { get; } = new Dex();
    public decimal Money => _economy.Money;
    public decimal TotalSales => _economy.TotalSales;
    public decimal SalesEndingAmount => _salesEndingAmount;
    public IReadOnlyList<int> Reservations => _economy.Reservations;
    public IReadOnlyList<OpenedCard> ActiveCards { get; private set; } = Array.Empty<OpenedCard>();
    public int? ActivePackIndex { get; private set; }
    public int NextCardIndex { get; private set; }
    public bool IsBusy => ActivePackIndex.HasValue;
    public bool TutorialHitUsed { get; private set; }

    public decimal IncomeRemainderSeconds => _economy.IncomeRemainderSeconds;

    // 지금 정산하면 받을 금액
    public decimal SellBasketAmount => _economy.AmountOf(Dex, _cardValues, _packCards, _completionBonusPerPack);

    public decimal CardValue(string cardId)
    {
        // 이번 판에 수록한 카드의 가격
        return cardId != null && _cardValues.TryGetValue(cardId, out decimal value)
            ? value
            : throw new ArgumentException("수록하지 않은 카드", nameof(cardId));
    }

    public decimal HitChance(int packIndex)
    {
        // 게이지가 가득 차면 확정, 아니면 보관 가중치를 더한 지금 히트 확률
        if (IsFeverFull(packIndex))
        {
            return 1m;
        }
        return PackHitChance.Current(_packs[packIndex].Slots.BaseHitChance, Dex.KeptCount(packIndex), _keptHitWeight, 0m);
    }

    // 히트가 연속으로 안 나온 팩 수, 천장까지만 셈
    public int FeverCount(int packIndex)
    {
        // 팩 목록 범위 검사
        if (packIndex < 0 || packIndex >= _packs.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(packIndex));
        }
        return _feverCounts[packIndex];
    }

    // 다음에 여는 팩의 히트 확정 여부
    public bool IsFeverFull(int packIndex)
    {
        // 천장이 0이면 확정 없음
        int count = FeverCount(packIndex);
        return count > 0 && count >= _packs[packIndex].Slots.FeverLimit;
    }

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

        // 보관 가중치와 게이지 및 튜토리얼 확정을 기존 개봉 규칙에 전달
        int packIndex = reservations[0];
        var pack = _packs[packIndex];
        var opened = PackOpener.Open(pack.Slots, pack.Cards, HitChance(packIndex), _random, packIndex, _tutorialHitPackIndex, TutorialHitUsed, out bool consumed);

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
        CountFever(card.IsHit);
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

    private void CountFever(bool isHit)
    {
        // 마지막 카드까지 확인한 팩만 히트면 0, 아니면 천장까지 1 증가
        if (NextCardIndex == ActiveCards.Count)
        {
            int packIndex = ActivePackIndex.Value;
            _feverCounts[packIndex] = isHit ? 0 : Math.Min(_feverCounts[packIndex] + 1, _packs[packIndex].Slots.FeverLimit);
        }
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
