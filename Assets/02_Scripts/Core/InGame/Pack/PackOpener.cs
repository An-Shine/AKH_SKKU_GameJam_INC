using System;
using System.Collections.Generic;

// 팩 하나를 열어 카드 5장 내기 (앞 4장 고정 등급, 5번째 히트 슬롯)
public static class PackOpener
{
    // 히트 판정 난수 해상도 (random.Next(HitRollResolution), 0.01%p 단위)
    public const int HitRollResolution = 10000;

    // hitChance: 0~1 (PackHitChance.Current 결과)
    public static IReadOnlyList<OpenedCard> Open(PackSlots slots, PackCardList cards, decimal hitChance, IRandomSource random)
    {
        // 슬롯 구성·수록 목록·난수 없음 거부
        if (slots == null)
        {
            throw new ArgumentNullException(nameof(slots));
        }

        if (cards == null)
        {
            throw new ArgumentNullException(nameof(cards));
        }

        if (random == null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        // 0~1 밖의 확률 거부
        if (hitChance < 0m || hitChance > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(hitChance), hitChance, "히트 확률은 0~1");
        }

        // 고정 슬롯마다 슬롯 순서대로 그 등급 수록 카드 하나
        var opened = new List<OpenedCard>();
        foreach (var grade in slots.FixedGrades)
        {
            opened.Add(new OpenedCard(PickCard(cards, grade, random), grade, false));
        }

        // 히트 판정 (확률이 0이나 1이어도 늘 한 번 굴리기)
        var isHit = random.Next(HitRollResolution) < hitChance * HitRollResolution;

        // 히트면 히트 등급, 아니면 평소 등급에서 카드 하나
        var hitSlotGrade = isHit ? slots.HitGrade : slots.NormalGrade;
        opened.Add(new OpenedCard(PickCard(cards, hitSlotGrade, random), hitSlotGrade, isHit));
        return opened;
    }

    // 그 등급 수록 카드 하나 뽑기
    private static CardCandidate PickCard(PackCardList cards, int grade, IRandomSource random)
    {
        // 수록 카드 없는 등급 거부
        var gradeCards = cards.CardsOf(grade);
        if (gradeCards.Count == 0)
        {
            throw new ArgumentException($"{grade}등급 수록 카드가 없음", nameof(cards));
        }

        // 수록 목록에서 난수 index로 하나
        return gradeCards[random.Next(gradeCards.Count)];
    }
}
