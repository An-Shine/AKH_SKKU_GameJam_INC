using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 팩 1개 판매가 기대값 PackValue와 슬롯 구성 PackSlots 테스트
public class PackValueTests
{
    // 늘 0을 주는 가짜 난수
    private sealed class ZeroRandom : IRandomSource
    {
        public int Next(int maxExclusive)
        {
            return 0;
        }
    }

    // 등급마다 ID가 g{등급}-c0, g{등급}-c1…인 카드의 판매가
    private static Dictionary<string, decimal> CreatePrices(Dictionary<int, decimal[]> pricesByGrade)
    {
        // 등급별 판매가를 카드 ID에 붙이기
        return pricesByGrade
            .SelectMany(pair => pair.Value.Select((price, i) => (Id: $"g{pair.Key}-c{i}", Price: price)))
            .ToDictionary(card => card.Id, card => card.Price);
    }

    // 등급마다 후보 수와 수록 종류 수를 같게 두어 후보 전부가 수록된 목록
    private static PackCardList CreateCards(Dictionary<int, decimal[]> pricesByGrade)
    {
        // 수록 종류 수를 후보 수와 같게 둔 구성
        var spec = new PackSpec(pricesByGrade.ToDictionary(pair => pair.Key, pair => pair.Value.Length));

        // 등급마다 판매가 수만큼 후보 만들기
        var pool = pricesByGrade.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<CardCandidate>)Enumerable.Range(0, pair.Value.Length).Select(i => new CardCandidate($"g{pair.Key}-c{i}", true)).ToList());

        return PackCardList.Draw(spec, pool, new ZeroRandom());
    }

    // 1·2·3등급 $0.10, $0.20, $0.40, 5등급 $2.00, $4.00
    private static Dictionary<int, decimal[]> CreateRarePrices()
    {
        return new Dictionary<int, decimal[]>
        {
            { 1, new[] { 0.10m } },
            { 2, new[] { 0.20m } },
            { 3, new[] { 0.40m } },
            { 5, new[] { 2.00m, 4.00m } },
        };
    }

    // 레어 팩 슬롯 구성 (고정 1, 1, 1, 2 / 평소 3 / 히트 5)
    private static PackSlots CreateRareSlots(decimal baseHitChance)
    {
        return new PackSlots(new[] { 1, 1, 1, 2 }, 3, 5, baseHitChance);
    }

    [Test]
    public void 레어_팩_기대값은_0_978달러다()
    {
        // 준비: 레어 팩 슬롯(기본 히트 확률 0.03), 레어 판매가
        var prices = CreateRarePrices();
        var slots = CreateRareSlots(0.03m);
        var cards = CreateCards(prices);

        // 실행: 기대값 계산
        var expected = PackValue.Expected(slots, cards, CreatePrices(prices));

        // 확인: 0.5 + 0.97 × 0.40 + 0.03 × 3.00
        Assert.That(expected, Is.EqualTo(0.978m));
    }

    [Test]
    public void 기본_히트_확률이_0이면_레어_팩_기대값은_0_90달러다()
    {
        // 준비: 레어 팩 슬롯(기본 히트 확률 0), 레어 판매가
        var prices = CreateRarePrices();
        var slots = CreateRareSlots(0m);
        var cards = CreateCards(prices);

        // 실행: 기대값 계산
        var expected = PackValue.Expected(slots, cards, CreatePrices(prices));

        // 확인: 0.5 + 평소 등급 평균 0.40
        Assert.That(expected, Is.EqualTo(0.90m));
    }

    [Test]
    public void 레전더리_팩_기대값은_17_80달러다()
    {
        // 준비: 레전더리 팩 슬롯(고정 4, 4, 5, 5 / 평소 6 / 히트 8 / 기본 0.02)과 판매가
        var prices = new Dictionary<int, decimal[]>
        {
            { 4, new[] { 1.00m } },
            { 5, new[] { 1.00m, 3.00m } },
            { 6, new[] { 10.00m } },
            { 8, new[] { 50.00m, 150.00m } },
        };
        var slots = new PackSlots(new[] { 4, 4, 5, 5 }, 6, 8, 0.02m);
        var cards = CreateCards(prices);

        // 실행: 기대값 계산
        var expected = PackValue.Expected(slots, cards, CreatePrices(prices));

        // 확인: 6.00 + 0.98 × 10.00 + 0.02 × 100.00
        Assert.That(expected, Is.EqualTo(17.80m));
    }

    [Test]
    public void 기본_히트_확률이_1이면_레어_팩_기대값은_3_50달러다()
    {
        // 준비: 레어 팩 슬롯(기본 히트 확률 1), 레어 판매가
        var prices = CreateRarePrices();
        var slots = CreateRareSlots(1m);
        var cards = CreateCards(prices);

        // 실행: 기대값 계산
        var expected = PackValue.Expected(slots, cards, CreatePrices(prices));

        // 확인: 0.5 + 히트 등급 평균 3.00
        Assert.That(expected, Is.EqualTo(3.50m));
    }

    [Test]
    public void slots가_null이면_ArgumentNullException이다()
    {
        // 준비: 레어 판매가와 수록 목록
        var prices = CreateRarePrices();
        var cards = CreateCards(prices);
        var salePriceById = CreatePrices(prices);

        // 실행과 확인: slots 없이 계산하면 ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => PackValue.Expected(null, cards, salePriceById));
    }

    [Test]
    public void cards가_null이면_ArgumentNullException이다()
    {
        // 준비: 레어 팩 슬롯과 판매가
        var slots = CreateRareSlots(0.03m);
        var salePriceById = CreatePrices(CreateRarePrices());

        // 실행과 확인: 수록 목록 없이 계산하면 ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => PackValue.Expected(slots, null, salePriceById));
    }

    [Test]
    public void salePriceById가_null이면_ArgumentNullException이다()
    {
        // 준비: 레어 팩 슬롯과 수록 목록
        var slots = CreateRareSlots(0.03m);
        var cards = CreateCards(CreateRarePrices());

        // 실행과 확인: 판매가 없이 계산하면 ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => PackValue.Expected(slots, cards, null));
    }

    [Test]
    public void 히트_등급_수록_카드가_없으면_ArgumentException이다()
    {
        // 준비: 레어 팩 슬롯, 카드풀에 5등급 키가 없는 수록 목록
        var prices = CreateRarePrices();
        var slots = CreateRareSlots(0.03m);
        var spec = new PackSpec(prices.ToDictionary(pair => pair.Key, pair => pair.Value.Length));
        var pool = prices
            .Where(pair => pair.Key != 5)
            .ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyList<CardCandidate>)Enumerable.Range(0, pair.Value.Length).Select(i => new CardCandidate($"g{pair.Key}-c{i}", true)).ToList());
        var cards = PackCardList.Draw(spec, pool, new ZeroRandom());
        var salePriceById = CreatePrices(prices);

        // 실행과 확인: 히트 등급 평균을 못 구하면 ArgumentException
        Assert.Throws<ArgumentException>(() => PackValue.Expected(slots, cards, salePriceById));
    }

    [Test]
    public void 판매가_사전에_수록_카드_ID가_없으면_ArgumentException이다()
    {
        // 준비: 레어 팩 슬롯과 수록 목록, 5등급 카드 g5-c1을 뺀 판매가
        var prices = CreateRarePrices();
        var slots = CreateRareSlots(0.03m);
        var cards = CreateCards(prices);
        var salePriceById = CreatePrices(prices);
        salePriceById.Remove("g5-c1");

        // 실행과 확인: 판매가 없는 수록 카드가 있으면 ArgumentException
        Assert.Throws<ArgumentException>(() => PackValue.Expected(slots, cards, salePriceById));
    }

    [Test]
    public void frontGrades가_null이면_ArgumentNullException이다()
    {
        // 준비: 없음

        // 실행과 확인: 고정 슬롯 등급 없이 만들면 ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => new PackSlots(null, 3, 5, 0.03m));
    }

    [Test]
    public void baseHitChance가_음수_0_01이면_ArgumentOutOfRangeException이다()
    {
        // 준비: 고정 슬롯 등급
        var frontGrades = new[] { 1, 1, 1, 2 };

        // 실행과 확인: 확률 -0.01이면 ArgumentOutOfRangeException
        Assert.Throws<ArgumentOutOfRangeException>(() => new PackSlots(frontGrades, 3, 5, -0.01m));
    }

    [Test]
    public void baseHitChance가_1_01이면_ArgumentOutOfRangeException이다()
    {
        // 준비: 고정 슬롯 등급
        var frontGrades = new[] { 1, 1, 1, 2 };

        // 실행과 확인: 확률 1.01이면 ArgumentOutOfRangeException
        Assert.Throws<ArgumentOutOfRangeException>(() => new PackSlots(frontGrades, 3, 5, 1.01m));
    }

    [Test]
    public void 앞_네_장의_기대값은_등급_표_평균의_네_배다()
    {
        // 준비: 1등급 6칸, 2등급 3칸, 3등급 1칸과 히트 없는 5번째
        var slots = new PackSlots(new[] { 1, 1, 1, 1, 1, 1, 2, 2, 2, 3 }, 3, 5, 0m);
        var prices = CreateRarePrices();

        // 실행: 기대값 (0.06 + 0.06 + 0.04) × 4 + 0.40
        var value = PackValue.Expected(slots, CreateCards(prices), CreatePrices(prices));

        // 확인: 1.04
        Assert.That(value, Is.EqualTo(1.04m));
    }

    [Test]
    public void 앞_네_장의_등급_표가_비면_ArgumentException이다()
    {
        Assert.Throws<ArgumentException>(() => new PackSlots(new int[0], 3, 5, 0.03m));
    }
}
