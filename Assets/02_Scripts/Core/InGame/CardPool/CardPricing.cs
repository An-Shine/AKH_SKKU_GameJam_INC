using System;
using System.Collections.Generic;
using System.Linq;

// 카드 한 장의 판매가 정하기 (고정가 → 시세 → 카탈로그 시세 → 같은 등급 중앙값 → 기본 시세)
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

        // 시세, 없으면 카탈로그 시세
        if (marketPrice.HasValue)
        {
            return marketPrice.Value;
        }

        if (catalogPrice.HasValue)
        {
            return catalogPrice.Value;
        }

        // 같은 등급 시세도 없으면 기본 시세
        if (sameGradeMarketPrices.Count == 0)
        {
            return gradePrice.Price;
        }

        // 같은 등급 시세의 중앙값 (짝수 개면 가운데 두 값 평균)
        var sorted = sameGradeMarketPrices.OrderBy(price => price).ToList();
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2m;
    }
}