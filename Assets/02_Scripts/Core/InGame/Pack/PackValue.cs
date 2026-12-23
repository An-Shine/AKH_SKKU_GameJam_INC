using System;
using System.Collections.Generic;
using System.Linq;

// 팩 1개를 뜯었을 때 나오는 카드 판매가의 기대값
public static class PackValue
{
    // salePriceById: 카드 ID → 판매가 (CardPricing.Decide 결과)
    public static decimal Expected(PackSlots slots, PackCardList cards, IReadOnlyDictionary<string, decimal> salePriceById)
    {
        // 슬롯 구성·수록 목록·판매가 없음 거부
        if (slots == null)
        {
            throw new ArgumentNullException(nameof(slots));
        }

        if (cards == null)
        {
            throw new ArgumentNullException(nameof(cards));
        }

        if (salePriceById == null)
        {
            throw new ArgumentNullException(nameof(salePriceById));
        }

        // 앞 4장은 등급 표에 넣은 비율대로 등급 평균 섞기
        var frontSum = PackSlots.FrontCardCount * slots.FrontGrades.Average(grade => AverageOf(grade, cards, salePriceById));

        // 히트 슬롯은 평소·히트 등급 평균을 확률로 나눠 더하기
        var normal = AverageOf(slots.NormalGrade, cards, salePriceById);
        var hit = AverageOf(slots.HitGrade, cards, salePriceById);
        return frontSum + (1m - slots.BaseHitChance) * normal + slots.BaseHitChance * hit;
    }

    // 한 등급 수록 카드 판매가 평균
    private static decimal AverageOf(int grade, PackCardList cards, IReadOnlyDictionary<string, decimal> salePriceById)
    {
        // 수록 카드 없는 등급 거부
        var gradeCards = cards.CardsOf(grade);
        if (gradeCards.Count == 0)
        {
            throw new ArgumentException($"{grade}등급 수록 카드가 없음", nameof(cards));
        }

        // 판매가 없는 카드 거부하며 평균 구하기
        return gradeCards.Average(card => salePriceById.TryGetValue(card.Id, out var price)
            ? price
            : throw new ArgumentException($"{card.Id} 판매가가 없음", nameof(salePriceById)));
    }
}
