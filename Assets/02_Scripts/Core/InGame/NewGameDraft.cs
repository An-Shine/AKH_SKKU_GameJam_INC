using System;
using System.Collections.Generic;
using System.Linq;

// 카드풀과 수록 목록까지 정하고 시세를 기다리는 새 판
public sealed class NewGameDraft
{
    private readonly GameSpec _spec;
    private readonly IReadOnlyList<PackCardList> _packCards;
    private readonly IRandomSource _random;

    private NewGameDraft(GameSpec spec, IReadOnlyDictionary<int, IReadOnlyList<CardCandidate>> cardPoolByGrade,
        IReadOnlyList<PackCardList> packCards, IRandomSource random)
    {
        // 뽑은 결과와 판 완성에 쓸 값 저장
        _spec = spec;
        _packCards = packCards;
        _random = random;
        CardPoolByGrade = cardPoolByGrade;

        // 고정가가 아닌 등급의 카드풀 ID 모으기
        CardIdsToPrice = spec.Grades
            .Where(row => !row.Price.IsFixed && cardPoolByGrade.ContainsKey(row.Grade))
            .SelectMany(row => cardPoolByGrade[row.Grade])
            .Select(card => card.Id)
            .ToList();
    }

    // candidatesByGrade: 등급 → 검색으로 받은 후보 / 후보가 모자라면 false
    public static bool TryCreate(GameSpec spec, IReadOnlyDictionary<int, IReadOnlyList<CardCandidate>> candidatesByGrade,
        IRandomSource random, out NewGameDraft draft)
    {
        // 기획 값·후보·난수 없음 거부
        if (spec == null)
        {
            throw new ArgumentNullException(nameof(spec));
        }

        if (candidatesByGrade == null)
        {
            throw new ArgumentNullException(nameof(candidatesByGrade));
        }

        if (random == null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        // 팩에 수록하는 등급마다 필요한 장수만큼 등급 오름차순으로 카드풀 뽑기
        draft = null;
        var poolSize = new CardPoolSize(spec.Packs.Select(pack => pack.Cards.CardCountByGrade).ToArray());
        var cardPoolByGrade = new Dictionary<int, IReadOnlyList<CardCandidate>>();
        foreach (var grade in spec.Grades.Select(row => row.Grade).Where(grade => poolSize.SizeOf(grade) > 0))
        {
            // 필요한 등급이 후보에 없으면 실패
            if (!candidatesByGrade.TryGetValue(grade, out var candidates))
            {
                return false;
            }

            // 필요한 등급의 후보 목록 null 거부
            if (candidates == null)
            {
                throw new ArgumentException($"{grade}등급 후보 목록이 null", nameof(candidatesByGrade));
            }

            // 이미지 있는 후보가 모자라면 실패
            var size = poolSize.SizeOf(grade);
            var picked = CardPicker.Pick(candidates, size, random);
            if (picked.Count < size)
            {
                return false;
            }

            cardPoolByGrade[grade] = picked;
        }

        // 해금 순서대로 팩별 수록 목록 뽑기 (뽑은 카드는 남은 카드에서 빼서 팩끼리 겹침 방지)
        var restByGrade = new Dictionary<int, IReadOnlyList<CardCandidate>>(cardPoolByGrade);
        var packCards = new List<PackCardList>();
        foreach (var pack in spec.Packs)
        {
            var cards = PackCardList.Draw(pack.Cards, restByGrade, random);
            packCards.Add(cards);
            foreach (var grade in cardPoolByGrade.Keys)
            {
                restByGrade[grade] = restByGrade[grade].Except(cards.CardsOf(grade)).ToList();
            }
        }

        draft = new NewGameDraft(spec, cardPoolByGrade, packCards, random);
        return true;
    }

    // 등급 → 카드풀에 뽑힌 카드
    public IReadOnlyDictionary<int, IReadOnlyList<CardCandidate>> CardPoolByGrade { get; }

    // 시세를 조회할 카드 ID (시세 등급의 카드풀 전체)
    public IReadOnlyList<string> CardIdsToPrice { get; }

    // marketPriceById: 카드 ID → 받은 시세(USD), 받지 못한 카드는 넣지 않음
    public Game Complete(IReadOnlyDictionary<string, decimal> marketPriceById)
    {
        // 시세 목록 없음 거부
        if (marketPriceById == null)
        {
            throw new ArgumentNullException(nameof(marketPriceById));
        }

        // 카드 판매가와 팩 가격 정하기
        var cardValues = DecideCardValues(marketPriceById);
        var prices = DecidePackPrices(cardValues);

        // 첫 팩 가격으로 시작 자금, 마지막 팩 가격으로 판매 엔딩 금액을 정해 판 조립
        var settings = _spec.Settings;
        return new Game(
            _spec.Packs.Select((pack, index) => new GamePack(pack.Slots, _packCards[index], prices[index])).ToArray(),
            cardValues,
            PackPricing.StartingMoney(prices[0].Price, settings.StartingMoneyMultiplier),
            settings.RegistrationBonusRate,
            settings.CompletionBonusPerPack,
            settings.KeptHitWeight,
            settings.TutorialHitPackIndex,
            _random,
            PackPricing.SalesEnding(prices[prices.Count - 1].Price, settings.SalesEndingMultiplier),
            settings.AutoProcessPackIndex);
    }

    // 카드풀 전체의 카드 ID → 판매가
    private Dictionary<string, decimal> DecideCardValues(IReadOnlyDictionary<string, decimal> marketPriceById)
    {
        var cardValues = new Dictionary<string, decimal>();
        foreach (var row in _spec.Grades.Where(row => CardPoolByGrade.ContainsKey(row.Grade)))
        {
            // 같은 등급에서 받은 시세 모으기
            var cards = CardPoolByGrade[row.Grade];
            var gradePrices = cards.Where(card => marketPriceById.ContainsKey(card.Id))
                .Select(card => marketPriceById[card.Id]).ToArray();

            // 카드마다 판매가 정하기 (카탈로그 시세 없음)
            foreach (var card in cards)
            {
                var marketPrice = marketPriceById.TryGetValue(card.Id, out var price) ? price : (decimal?)null;
                cardValues.Add(card.Id, CardPricing.Decide(row.Price, marketPrice, null, gradePrices));
            }
        }

        return cardValues;
    }

    // 해금 순서대로 팩 가격과 해금 금액
    private IReadOnlyList<PackPrice> DecidePackPrices(IReadOnlyDictionary<string, decimal> cardValues)
    {
        // 팩별 기대값으로 계산 (첫 팩의 해금 배수는 쓰이지 않아 0)
        var packs = _spec.Packs;
        return PackPricing.PriceAll(
            packs.Select((pack, index) => PackValue.Expected(pack.Slots, _packCards[index], cardValues)).ToArray(),
            packs.Select(pack => pack.TargetRatio).ToArray(),
            packs.Select(pack => pack.UnlockMultiplier ?? 0m).ToArray());
    }
}
