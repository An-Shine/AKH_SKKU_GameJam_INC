using System;
using System.Collections.Generic;

// 그 판의 팩 가격·해금 금액·판매 엔딩 금액·시작 자금 계산 (모두 센트 반올림, 0.5센트 올림)
public static class PackPricing
{
    // 팩 가격 = 기대값 ÷ 목표 비율
    public static decimal Price(decimal expectedValue, decimal targetRatio)
    {
        // 0 이하 목표 비율 거부
        if (targetRatio <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(targetRatio), targetRatio, "목표 비율은 0보다 커야 함");
        }

        // 나눈 값 센트 반올림
        return RoundCents(expectedValue / targetRatio);
    }

    // 해금 금액 = 직전 팩 가격 × 해금 배수
    public static decimal UnlockCost(decimal previousPrice, decimal unlockMultiplier)
    {
        // 곱한 값 센트 반올림
        return RoundCents(previousPrice * unlockMultiplier);
    }

    // 판매 엔딩 금액 = 미스틱 팩 가격 × 판매 엔딩 배수
    public static decimal SalesEnding(decimal mysticPrice, decimal salesEndingMultiplier)
    {
        // 곱한 값 센트 반올림
        return RoundCents(mysticPrice * salesEndingMultiplier);
    }

    // 시작 자금 = 레어 팩 가격 × 시작 자금 배수
    public static decimal StartingMoney(decimal rarePrice, decimal startingMoneyMultiplier)
    {
        // 곱한 값 센트 반올림
        return RoundCents(rarePrice * startingMoneyMultiplier);
    }

    // 팩 순서대로 가격과 해금 금액 (세 목록은 같은 길이, unlockMultipliers[0]은 쓰지 않음)
    public static IReadOnlyList<PackPrice> PriceAll(IReadOnlyList<decimal> expectedValues, IReadOnlyList<decimal> targetRatios, IReadOnlyList<decimal> unlockMultipliers)
    {
        // 없는 목록 거부
        if (expectedValues == null)
        {
            throw new ArgumentNullException(nameof(expectedValues));
        }

        if (targetRatios == null)
        {
            throw new ArgumentNullException(nameof(targetRatios));
        }

        if (unlockMultipliers == null)
        {
            throw new ArgumentNullException(nameof(unlockMultipliers));
        }

        // 길이 다른 목록 거부
        if (targetRatios.Count != expectedValues.Count || unlockMultipliers.Count != expectedValues.Count)
        {
            throw new ArgumentException("세 목록의 길이가 같아야 함");
        }

        // 팩마다 가격, 둘째 팩부터 반올림한 직전 가격으로 해금 금액
        var prices = new List<PackPrice>(expectedValues.Count);
        for (var i = 0; i < expectedValues.Count; i++)
        {
            var price = Price(expectedValues[i], targetRatios[i]);
            decimal? unlockCost = i == 0 ? null : UnlockCost(prices[i - 1].Price, unlockMultipliers[i]);
            prices.Add(new PackPrice(price, unlockCost));
        }

        return prices;
    }

    // 센트 반올림 (0.5센트 올림)
    private static decimal RoundCents(decimal value)
    {
        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
