using System;
using System.Collections.Generic;
using System.Linq;

// 팩 구매와 순차 개봉 및 카드 분류를 경제 규칙으로 연결
public sealed class Game
{
    // 판매 바구니에 쌓아 둘 수 있는 장수
    public const int MaxBasketCards = 15;

    private const int MaxGrade = 8;
    private const int CardsPerPack = 5;

    private readonly GamePack[] _packs;
    private readonly PackCardList[] _packCards;
    private readonly Dictionary<string, decimal> _cardValues;
    private readonly Economy _economy;
    private readonly IRandomSource _random;
    private readonly decimal _registrationBonusRate;
    private readonly decimal _completionBonusPerPack;
    private readonly int _tutorialHitPackIndex;
    private readonly decimal _salesEndingAmount;
    private readonly int _autoProcessPackIndex;
    private readonly int[] _feverCounts;
    private readonly int[] _itemLevels = new int[ItemShop.ItemCount];
    private readonly HashSet<string> _drawnIds = new HashSet<string>(StringComparer.Ordinal);
    private readonly List<Tutorial> _pendingTutorials = new List<Tutorial>();
    private readonly BestCardTracker _bestCardTracker = new BestCardTracker();

    public Game(IReadOnlyList<GamePack> packs, IReadOnlyDictionary<string, decimal> cardValues,
        decimal startingMoney, decimal registrationBonusRate, decimal completionBonusPerPack,
        int tutorialHitPackIndex, IRandomSource random,
        decimal salesEndingAmount, int autoProcessPackIndex)
        : this(packs, cardValues, startingMoney, registrationBonusRate, completionBonusPerPack,
            tutorialHitPackIndex, random)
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
        int tutorialHitPackIndex, IRandomSource random)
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
        _cardValues[CardCandidate.UnknownId] = 0m;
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
            SalesEndingAmount = _salesEndingAmount,
            TutorialHitPackIndex = _tutorialHitPackIndex,
            AutoProcessPackIndex = _autoProcessPackIndex,
            Money = Money,
            TotalSales = TotalSales,
            IncomeRemainderSeconds = IncomeRemainderSeconds,
            Reservations = Reservations.ToList(),
            RegisteredIds = Dex.RegisteredIds.ToList(),
            SellBasket = Dex.SellBasket.Select(ToOpenedCardSave).ToList(),
            FeverCounts = _feverCounts.ToList(),
            ItemLevels = _itemLevels.ToList(),
            DrawnIds = _drawnIds.ToList(),
            TutorialHitUsed = TutorialHitUsed,
            PurchasedPackCount = PurchasedPackCount,
            PendingTutorials = _pendingTutorials.ToList(),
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
            SalesEndingAchieved = Progress.SalesEndingAchieved
        };
    }

    private static PackSave ToPackSave(GamePack pack)
    {
        // 슬롯과 가격 및 수록한 등급의 카드 복사
        return new PackSave
        {
            Price = pack.Price.Price,
            UnlockCost = pack.Price.UnlockCost,
            FrontGrades = pack.Slots.FrontGrades.ToList(),
            NormalGrade = pack.Slots.NormalGrade,
            HitGrade = pack.Slots.HitGrade,
            BaseHitChance = pack.Slots.BaseHitChance,
            CardsByGrade = Enumerable.Range(1, MaxGrade)
                .Select(grade => (Grade: grade, Cards: pack.Cards.CardsOf(grade)))
                .Where(entry => entry.Cards.Count > 0)
                .ToDictionary(
                    entry => entry.Grade,
                    entry => entry.Cards.Select(ToCardSave).ToList()),
            DexCountByGrade = pack.Cards.DexCountByGrade?.ToDictionary(pair => pair.Key, pair => pair.Value)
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
            save.RegistrationBonusRate, save.CompletionBonusPerPack, save.TutorialHitPackIndex,
            random, save.SalesEndingAmount, save.AutoProcessPackIndex);

        // 처리 중인 팩과 뽑힌 카드 및 처리한 장수 되돌리기
        game.ActivePackIndex = save.ActivePackIndex;
        game.ActiveCards = Array.AsReadOnly(save.ActiveCards.Select(ToOpenedCard).ToArray());
        game.NextCardIndex = save.NextCardIndex;

        // 저장된 진행 상태 되돌리기
        game._economy.Restore(save.TotalSales, save.IncomeRemainderSeconds, save.Reservations);
        game.Dex.Restore(save.RegisteredIds, save.SellBasket.Select(ToOpenedCard).ToArray());
        game.Progress.Restore(save.SalesEndingAchieved);
        game.TutorialHitUsed = save.TutorialHitUsed;
        game.PurchasedPackCount = save.PurchasedPackCount;

        // 안내가 없던 세이브는 이미 진행 중인 판이라 안내 생략
        game._pendingTutorials.AddRange(save.PendingTutorials ?? new List<Tutorial>());

        // 나온 카드 기록이 없던 세이브는 등록한 카드를 나온 것으로 처리
        game._drawnIds.UnionWith(save.DrawnIds ?? save.RegisteredIds);

        // 아이템이 없던 세이브는 0단계부터 시작
        save.ItemLevels?.CopyTo(game._itemLevels);

        // 게이지는 지금 천장까지만 되돌리고, 게이지가 없던 세이브는 0부터 시작
        for (int i = 0; save.FeverCounts != null && i < save.FeverCounts.Count; i++)
        {
            game._feverCounts[i] = Math.Min(save.FeverCounts[i], game.FeverLimit(i));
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
            && pack.FrontGrades != null
            && pack.FrontGrades.Count > 0
            && pack.CardsByGrade != null
            && pack.CardsByGrade.All(pair => pair.Key >= 1 && pair.Key <= MaxGrade && pair.Value != null
                && pair.Value.All(card => card != null && !string.IsNullOrEmpty(card.Id)))
            && (pack.DexCountByGrade == null || pack.DexCountByGrade.All(pair => pair.Value >= 0
                && pair.Value <= (pack.CardsByGrade.TryGetValue(pair.Key, out var listed) ? listed.Count : 0)))
            && pack.FrontGrades.Append(pack.NormalGrade).Append(pack.HitGrade)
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
            && save.SalesEndingAmount > 0m
            && IsPackIndex(save, save.TutorialHitPackIndex)
            && IsPackIndex(save, save.AutoProcessPackIndex);
    }

    private static bool HasValidProgress(GameSave save)
    {
        // 돈과 예약의 범위, 도감과 바구니 및 최고 카드의 수록 여부 검사
        return save.Money >= 0m
            && save.TotalSales >= 0m
            && save.IncomeRemainderSeconds >= 0m
            && save.PurchasedPackCount >= 0
            && save.Reservations != null
            && save.Reservations.All(packIndex => IsPackIndex(save, packIndex))
            && (save.FeverCounts == null
                || (save.FeverCounts.Count == save.Packs.Count && save.FeverCounts.All(count => count >= 0)))
            && (save.ItemLevels == null
                || (save.ItemLevels.Count == ItemShop.ItemCount
                    && save.ItemLevels.Select((level, index) => level >= 0 && level <= ItemShop.MaxLevel((ShopItem)index)).All(isValid => isValid)))
            && (save.PendingTutorials == null || save.PendingTutorials.All(tutorial => Enum.IsDefined(typeof(Tutorial), tutorial)))
            && save.RegisteredIds != null
            && save.RegisteredIds.Distinct().Count() == save.RegisteredIds.Count
            && save.RegisteredIds.All(id => ListedCards(save.Packs).Any(card => card.Id == id))
            && (save.DrawnIds == null || save.DrawnIds.All(id => ListedCards(save.Packs).Any(card => card.Id == id)))
            && save.SellBasket != null
            && save.SellBasket.All(card => card != null && (IsUnknown(card) || IsListed(save.Packs, card.Card, card.Grade)))
            && (save.BestCard == null
                || (save.BestCard.MarketPrice >= 0m && IsListed(save.Packs, save.BestCard.Card, save.BestCard.Grade)));
    }

    private static bool HasValidActiveCards(GameSave save)
    {
        // 뽑힌 카드의 수록 여부를 본 뒤 처리 중과 유휴를 나눠 검사
        return save.ActiveCards != null
            && save.ActiveCards.All(card => card != null && (IsUnknown(card) || IsListed(save.Packs, card.Card, card.Grade)))
            && (save.ActivePackIndex is int packIndex
                ? IsValidProcessing(save, packIndex)
                : save.NextCardIndex == save.ActiveCards.Count);
    }

    private static bool IsValidProcessing(GameSave save, int packIndex)
    {
        // 처리 중인 팩의 5장과 아직 남은 카드가 있는지 검사
        return IsPackIndex(save, packIndex)
            && save.ActiveCards.Count == CardsPerPack
            && save.ActiveCards.All(card => IsUnknown(card) || IsListed(new[] { save.Packs[packIndex] }, card.Card, card.Grade))
            && save.NextCardIndex >= 0
            && save.NextCardIndex < CardsPerPack;
    }

    private static bool IsPackIndex(GameSave save, int packIndex)
    {
        // 저장된 팩 목록 범위 검사
        return packIndex >= 0 && packIndex < save.Packs.Count;
    }

    private static bool IsUnknown(OpenedCardSave card)
    {
        // 수록 목록에 없어도 되는 카드인지 검사
        return card.Card?.Id == CardCandidate.UnknownId && card.Grade >= 1 && card.Grade <= MaxGrade;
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
            pair => (IReadOnlyList<CardCandidate>)pair.Value.Select(ToCandidate).ToArray()), pack.DexCountByGrade);
        var slots = new PackSlots(pack.FrontGrades, pack.NormalGrade, pack.HitGrade, pack.BaseHitChance, feverLimit);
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

    // 지금까지 산 팩 수
    public int PurchasedPackCount { get; private set; }

    public decimal IncomeRemainderSeconds => _economy.IncomeRemainderSeconds;

    // 바구니에 든 카드값 합계, 판매 보너스 제외
    public decimal SellBasketAmount => _economy.AmountOf(Dex, _cardValues, _packCards, 0m);

    // 도감 완성 보너스 비율 (0.2면 +20%)
    public decimal CompletionBonusRate => _packCards.Count(Dex.IsPackComplete) * _completionBonusPerPack;

    // 단골 손님의 판매 보너스 비율
    private decimal ItemBonusRate => ItemLevel(ShopItem.RegularCustomer) * ItemShop.SaleBonusPerLevel;

    // 지금 정산하면 카드값에 더할 전체 보너스 비율, 도감 완성과 단골 손님의 합
    public decimal SaleBonusRate => CompletionBonusRate + ItemBonusRate;

    // 저금통이 지급마다 더하는 자동 수익
    private decimal ItemIncome => ItemLevel(ShopItem.PiggyBank) * ItemShop.IncomePerLevel;

    // 지금 등록 수와 저금통으로 한 번에 받는 자동 수익
    public decimal IncomePerInterval(PassiveIncomeSpec spec)
    {
        return spec.AmountFor(Dex.RegisteredIds.Count) + ItemIncome;
    }

    public int ItemLevel(ShopItem item)
    {
        return _itemLevels[(int)item];
    }

    public bool TryBuyItem(ShopItem item)
    {
        // 클리어한 판이거나 끝까지 샀거나 돈이 모자라면 상태 변경 없이 중단
        var price = ItemShop.NextPrice(item, ItemLevel(item));
        if (!CanPlay || price == null || !_economy.TrySpend(price.Value))
        {
            return false;
        }

        // 단계를 올리고, 천장이 줄었으면 게이지도 새 천장까지만 남기기
        _itemLevels[(int)item]++;
        for (int i = 0; i < _feverCounts.Length; i++)
        {
            _feverCounts[i] = Math.Min(_feverCounts[i], FeverLimit(i));
        }
        return true;
    }

    // 새 게임이면 모든 안내를 보여 줄 것으로 준비
    public void StartTutorials()
    {
        _pendingTutorials.Clear();
        _pendingTutorials.AddRange((Tutorial[])Enum.GetValues(typeof(Tutorial)));
    }

    public bool IsTutorialPending(Tutorial tutorial)
    {
        return _pendingTutorials.Contains(tutorial);
    }

    public void FinishTutorial(Tutorial tutorial)
    {
        _pendingTutorials.RemoveAll(pending => pending == tutorial);
    }

    // 건너뛰면 상황별 안내까지 모두 생략
    public void SkipTutorials()
    {
        _pendingTutorials.Clear();
    }

    // 부적을 반영한 앞 4장의 등급 표
    public IReadOnlyList<int> FrontGrades(int packIndex)
    {
        return ItemShop.FrontGrades(_packs[packIndex].Slots.FrontGrades, ItemLevel(ShopItem.LuckyCharm));
    }

    // 부스터를 반영한 Fever 천장, 0이면 천장 없음
    public int FeverLimit(int packIndex)
    {
        return ItemShop.FeverLimit(_packs[packIndex].Slots.FeverLimit, ItemLevel(ShopItem.FeverBooster));
    }

    public decimal CardValue(string cardId)
    {
        // 이번 판에 수록한 카드의 가격
        return cardId != null && _cardValues.TryGetValue(cardId, out decimal value)
            ? value
            : throw new ArgumentException("수록하지 않은 카드", nameof(cardId));
    }

    public decimal HitChance(int packIndex)
    {
        // 게이지가 가득 차면 확정, 아니면 기본 히트 확률
        return IsFeverFull(packIndex) ? 1m : _packs[packIndex].Slots.BaseHitChance;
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
        return count > 0 && count >= FeverLimit(packIndex);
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
        return _economy.Tick(elapsedSeconds, Dex.RegisteredIds.Count, spec, ItemIncome);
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
        if (!_economy.TryBuy(packIndex))
        {
            return false;
        }

        PurchasedPackCount++;
        return true;
    }

    public bool TryStartNextPack()
    {
        // 현재 팩의 분류가 끝나기 전 다음 개봉 중단
        var reservations = _economy.Reservations;
        if (!CanPlay || IsBusy || reservations.Count == 0)
        {
            return false;
        }

        // 부적을 반영한 등급 표와 게이지, 튜토리얼 확정을 기존 개봉 규칙에 전달
        int packIndex = reservations[0];
        var pack = _packs[packIndex];
        var slots = new PackSlots(FrontGrades(packIndex), pack.Slots.NormalGrade, pack.Slots.HitGrade, pack.Slots.BaseHitChance);
        var opened = PackOpener.Open(slots, pack.Cards, HitChance(packIndex), _random, packIndex, _tutorialHitPackIndex, TutorialHitUsed, out bool consumed, _drawnIds);

        // 개봉 성공 뒤 예약 출고와 현재 처리 상태 확정
        _economy.TryTakeReservation(out _);
        ActiveCards = Array.AsReadOnly(opened.ToArray());
        foreach (var card in ActiveCards.Where(card => !card.Card.IsUnknown))
        {
            _bestCardTracker.Record(card, _cardValues[card.Card.Id]);
        }
        ActivePackIndex = packIndex;
        NextCardIndex = 0;
        TutorialHitUsed |= consumed;
        return true;
    }

    // 다음 카드를 도감에 등록할 수 있는지 여부, 이미 있거나 그 등급 칸이 꽉 찼으면 판매만 가능
    public bool CanRegisterNextCard => IsBusy && !ActiveCards[NextCardIndex].Card.IsUnknown && Dex.CanRegister(_packs[ActivePackIndex.Value].Cards, ActiveCards[NextCardIndex]);

    // register: 도감에 등록하면 true, 판매 바구니에 넣으면 false
    public bool TryProcessNextCard(bool register)
    {
        // 처리할 카드가 없거나 등록할 수 없는 카드면 상태 변경 없이 중단
        if (!IsBusy || (register && !CanRegisterNextCard))
        {
            return false;
        }

        // 등록 보너스는 보유금에만 반영, 금액 범위를 넘으면 등록 전에 실패
        var card = ActiveCards[NextCardIndex];
        if (register)
        {
            _economy.AddRegistrationBonus(_cardValues[card.Card.Id] * _registrationBonusRate);
            Dex.Register(_packs[ActivePackIndex.Value].Cards, card);
        }
        else
        {
            Dex.AddToSellBasket(card);
        }

        // 마지막 카드까지 끝나면 게이지를 세고 다음 예약 시작 허용
        NextCardIndex++;
        if (!card.Card.IsUnknown)
        {
            CountFever(card.IsHit);
        }

        if (NextCardIndex == ActiveCards.Count)
        {
            ActivePackIndex = null;
        }

        EvaluateProgress();
        return true;
    }

    // 도감에서 빼서 판매 바구니로 옮기기, 등록할 때 받은 보너스를 돌려줄 돈이 없으면 실패
    public bool TryUnregister(string cardId)
    {
        // 클리어했거나 등록하지 않은 카드면 상태 변경 없이 중단
        if (!CanPlay || !Dex.IsRegistered(cardId))
        {
            return false;
        }

        // 수록한 팩에서 등급과 히트 여부를 되찾고, 보너스를 돌려준 뒤 이동
        var card = _packs.SelectMany(pack => Enumerable.Range(1, MaxGrade)
            .SelectMany(grade => pack.Cards.CardsOf(grade).Select(listed => new OpenedCard(listed, grade, grade == pack.Slots.HitGrade))))
            .First(listed => listed.Card.Id == cardId);
        if (!_economy.TrySpend(_cardValues[cardId] * _registrationBonusRate))
        {
            return false;
        }

        Dex.Unregister(card);
        return true;
    }

    // 판매 바구니 상한을 넘어 저절로 팔아야 하는지 여부
    public bool IsBasketOverLimit => CanPlay && Dex.SellBasket.Count > MaxBasketCards;

    public decimal Settle()
    {
        // 클리어로 종료한 판의 바구니 정산 중단
        if (!CanPlay)
        {
            return 0m;
        }

        // 도감 완성과 단골 손님 보너스를 더한 전체 바구니 정산
        decimal amount = _economy.Settle(Dex, _cardValues, _packCards, _completionBonusPerPack, ItemBonusRate);
        EvaluateProgress();
        return amount;
    }

    private void EvaluateProgress()
    {
        // 판매 목표 달성과 현재 팩의 처리 완료 여부 전달
        Progress?.Evaluate(TotalSales, !IsBusy);
    }

    private void CountFever(bool isHit)
    {
        // 마지막 카드까지 확인한 팩만 히트면 0, 아니면 천장까지 1 증가
        if (NextCardIndex == ActiveCards.Count)
        {
            int packIndex = ActivePackIndex.Value;
            _feverCounts[packIndex] = isHit ? 0 : Math.Min(_feverCounts[packIndex] + 1, FeverLimit(packIndex));
        }
    }
}
