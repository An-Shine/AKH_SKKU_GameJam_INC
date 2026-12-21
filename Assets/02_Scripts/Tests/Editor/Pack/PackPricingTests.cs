using System;
using System.Linq;
using NUnit.Framework;

// 그 판의 팩 가격·해금 금액 계산 PackPricing 테스트
public class PackPricingTests
{
    // 기대값 1.34, 2.54, 6.30, 12.30, 23.80
    private static readonly decimal[] ExpectedValues = { 1.34m, 2.54m, 6.30m, 12.30m, 23.80m };

    // 목표 비율 1.34, 1.27, 1.26, 1.23, 1.19
    private static readonly decimal[] TargetRatios = { 1.34m, 1.27m, 1.26m, 1.23m, 1.19m };

    // 해금 배수 0, 12.5, 22.7, 46.3, 65.2 (첫 값은 쓰지 않음)
    private static readonly decimal[] UnlockMultipliers = { 0m, 12.5m, 22.7m, 46.3m, 65.2m };

    [Test]
    public void 기대값_0_978_목표_비율_1_34면_팩_가격은_0_73이다()
    {
        // 준비: 기대값과 목표 비율
        var expectedValue = 0.978m;
        var targetRatio = 1.34m;

        // 실행: 팩 가격 계산
        var price = PackPricing.Price(expectedValue, targetRatio);

        // 확인: 센트 반올림한 가격
        Assert.That(price, Is.EqualTo(0.73m));
    }

    [Test]
    public void 직전_가격_0_73_해금_배수_12_5면_해금_금액은_9_13이다()
    {
        // 준비: 직전 팩 가격과 해금 배수
        var previousPrice = 0.73m;
        var unlockMultiplier = 12.5m;

        // 실행: 해금 금액 계산
        var unlockCost = PackPricing.UnlockCost(previousPrice, unlockMultiplier);

        // 확인: 센트 반올림한 해금 금액
        Assert.That(unlockCost, Is.EqualTo(9.13m));
    }

    [Test]
    public void 미스틱_가격_40_13_판매_엔딩_배수_83이면_판매_엔딩_금액은_3330_79다()
    {
        // 준비: 미스틱 팩 가격과 판매 엔딩 배수
        var mysticPrice = 40.13m;
        var salesEndingMultiplier = 83m;

        // 실행: 판매 엔딩 금액 계산
        var salesEnding = PackPricing.SalesEnding(mysticPrice, salesEndingMultiplier);

        // 확인: 판매 엔딩 금액
        Assert.That(salesEnding, Is.EqualTo(3330.79m));
    }

    [Test]
    public void 레어_가격_0_73_시작_자금_배수_5면_시작_자금은_3_65다()
    {
        // 준비: 레어 팩 가격과 시작 자금 배수
        var rarePrice = 0.73m;
        var startingMoneyMultiplier = 5m;

        // 실행: 시작 자금 계산
        var startingMoney = PackPricing.StartingMoney(rarePrice, startingMoneyMultiplier);

        // 확인: 시작 자금
        Assert.That(startingMoney, Is.EqualTo(3.65m));
    }

    [Test]
    public void 팩_다섯_개를_계산하면_가격이_차례로_1_2_5_10_20이다()
    {
        // 준비: 다섯 팩의 기대값·목표 비율·해금 배수
        // 실행: 전체 팩 가격 계산
        var prices = PackPricing.PriceAll(ExpectedValues, TargetRatios, UnlockMultipliers);

        // 확인: 팩 순서대로 가격
        Assert.That(prices.Select(p => p.Price), Is.EqualTo(new[] { 1.00m, 2.00m, 5.00m, 10.00m, 20.00m }));
    }

    [Test]
    public void 팩_다섯_개를_계산하면_첫_팩_해금_금액은_없다()
    {
        // 준비: 다섯 팩의 기대값·목표 비율·해금 배수
        // 실행: 전체 팩 가격 계산
        var prices = PackPricing.PriceAll(ExpectedValues, TargetRatios, UnlockMultipliers);

        // 확인: 첫 팩 해금 금액 없음
        Assert.That(prices[0].UnlockCost, Is.Null);
    }

    [Test]
    public void 팩_다섯_개를_계산하면_2번째부터_해금_금액이_차례로_12_50_45_40_231_50_652_00이다()
    {
        // 준비: 다섯 팩의 기대값·목표 비율·해금 배수
        // 실행: 전체 팩 가격 계산
        var prices = PackPricing.PriceAll(ExpectedValues, TargetRatios, UnlockMultipliers);

        // 확인: 2~5번째 팩 해금 금액
        Assert.That(prices.Skip(1).Select(p => p.UnlockCost), Is.EqualTo(new decimal?[] { 12.50m, 45.40m, 231.50m, 652.00m }));
    }

    [Test]
    public void 직전_가격이_반올림되면_해금_금액은_반올림한_가격_0_73으로_낸_9_13이다()
    {
        // 준비: 반올림 전 직전 가격이 0.72985인 두 팩
        var expectedValues = new[] { 0.978m, 2.54m };
        var targetRatios = new[] { 1.34m, 1.27m };
        var unlockMultipliers = new[] { 0m, 12.5m };

        // 실행: 전체 팩 가격 계산
        var prices = PackPricing.PriceAll(expectedValues, targetRatios, unlockMultipliers);

        // 확인: 2번째 팩 해금 금액
        Assert.That(prices[1].UnlockCost, Is.EqualTo(9.13m));
    }

    [Test]
    public void 기대값_0_01_목표_비율_2면_0_005를_올려_0_01이다()
    {
        // 준비: 0.5센트가 나오는 기대값과 목표 비율
        var expectedValue = 0.01m;
        var targetRatio = 2m;

        // 실행: 팩 가격 계산
        var price = PackPricing.Price(expectedValue, targetRatio);

        // 확인: 0.5센트 올림
        Assert.That(price, Is.EqualTo(0.01m));
    }

    [Test]
    public void 세_목록이_모두_비었으면_빈_목록이다()
    {
        // 준비: 빈 목록 셋
        var empty = Array.Empty<decimal>();

        // 실행: 전체 팩 가격 계산
        var prices = PackPricing.PriceAll(empty, empty, empty);

        // 확인: 빈 목록
        Assert.That(prices, Is.Empty);
    }

    [Test]
    public void 목표_비율이_0이면_ArgumentOutOfRangeException이다()
    {
        // 준비: 목표 비율 0
        var targetRatio = 0m;

        // 실행과 확인: 0으로 나누기 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => PackPricing.Price(1m, targetRatio));
    }

    [Test]
    public void 기대값_목록이_null이면_ArgumentNullException이다()
    {
        // 준비: 기대값 목록 없음
        decimal[] expectedValues = null;

        // 실행과 확인: 없는 목록 거부
        Assert.Throws<ArgumentNullException>(() => PackPricing.PriceAll(expectedValues, TargetRatios, UnlockMultipliers));
    }

    [Test]
    public void 목표_비율_목록이_null이면_ArgumentNullException이다()
    {
        // 준비: 목표 비율 목록 없음
        decimal[] targetRatios = null;

        // 실행과 확인: 없는 목록 거부
        Assert.Throws<ArgumentNullException>(() => PackPricing.PriceAll(ExpectedValues, targetRatios, UnlockMultipliers));
    }

    [Test]
    public void 해금_배수_목록이_null이면_ArgumentNullException이다()
    {
        // 준비: 해금 배수 목록 없음
        decimal[] unlockMultipliers = null;

        // 실행과 확인: 없는 목록 거부
        Assert.Throws<ArgumentNullException>(() => PackPricing.PriceAll(ExpectedValues, TargetRatios, unlockMultipliers));
    }

    [Test]
    public void 목표_비율이_4개뿐이면_ArgumentException이다()
    {
        // 준비: 기대값 5개, 목표 비율 4개, 해금 배수 5개
        var targetRatios = TargetRatios.Take(4).ToArray();

        // 실행과 확인: 길이 다른 목록 거부
        Assert.Throws<ArgumentException>(() => PackPricing.PriceAll(ExpectedValues, targetRatios, UnlockMultipliers));
    }
}
