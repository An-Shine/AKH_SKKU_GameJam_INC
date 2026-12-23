using System;
using System.Collections.Generic;
using System.Linq;

// 카드 한 장의 판매가 정하기 (고정가 → 시세 → 카탈로그 시세 → 같은 등급 중앙값 → 기본 시세, 시세는 배율과 최저가 적용)
public static class CardPricing
{
    public static decimal Decide(GradePrice gradePrice, decimal? marketPrice, decimal? catalogPrice, IReadOnlyList<decimal> sameGradeMarketPrices)
    {
        // 같은 등급 시세 목록 null 막기
        if (sameGradeMarketPrices == null)
        {
            throw new ArgumentNullException(nameof(sameGradeMarketPrices));
        }

        // 고정가 등급이면 고정가
        if (gradePrice.IsFixed)
        {
            return gradePrice.Price;
        }

        // 시세, 카탈로그 시세, 같은 등급 시세의 중앙값, 기본 시세 순서로 찾기
        var price = marketPrice ?? catalogPrice
            ?? (sameGradeMarketPrices.Count > 0 ? Median(sameGradeMarketPrices) : gradePrice.Price);

        // 잘못된 음수 시세가 최저가에 가려지지 않게 막기
        if (price < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(marketPrice), price, "시세는 0 이상");
        }

        // 배율을 곱하고 최저가 보장
        return Math.Max(gradePrice.MinPrice, price * gradePrice.Multiplier);
    }

    private static decimal Median(IReadOnlyList<decimal> prices)
    {
        // 시세 오름차순 정렬
        var sorted = prices.OrderBy(price => price).ToList();

        // 가운데 위치 계산
        var middle = sorted.Count / 2;
        // 홀수 개의 가운데 값 또는 짝수 개의 가운데 두 값 평균
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2m;
    }
}