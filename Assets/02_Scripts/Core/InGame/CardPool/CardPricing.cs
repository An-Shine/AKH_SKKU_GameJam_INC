using System;
using System.Collections.Generic;

// 카드 한 장의 판매가 정하기 (고정가 → 시세 → 카탈로그 시세 → 같은 등급 중앙값 → 기본 시세)
public static class CardPricing
{
    public static decimal Decide(GradePrice gradePrice, decimal? marketPrice, decimal? catalogPrice, IReadOnlyList<decimal> sameGradeMarketPrices)
    {
        throw new NotImplementedException();
    }
}