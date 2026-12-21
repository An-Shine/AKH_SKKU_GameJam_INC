using System;
using System.Collections.Generic;

// 팩 한 장의 등급별 확률 계산
public static class PackGradeChances
{
    public static IReadOnlyDictionary<int, decimal> Calculate(PackSlots slots, decimal hitChance)
    {
        // 슬롯 구성 없음 거부
        if (slots == null)
        {
            throw new ArgumentNullException(nameof(slots));
        }

        // 0~1 밖의 현재 히트 확률 거부
        if (hitChance < 0m || hitChance > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(hitChance), hitChance, "히트 확률은 0~1");
        }

        // 고정 슬롯은 등급마다 한 장의 비중 누적
        var chances = new Dictionary<int, decimal>();
        foreach (var grade in slots.FixedGrades)
        {
            AddChance(chances, grade, 1m / 5m);
        }

        // 히트 슬롯은 평소와 히트 등급에 확률 비중 누적
        AddChance(chances, slots.NormalGrade, (1m - hitChance) / 5m);
        AddChance(chances, slots.HitGrade, hitChance / 5m);
        return chances;
    }

    // 같은 등급의 슬롯 비중 합산
    private static void AddChance(Dictionary<int, decimal> chances, int grade, decimal chance)
    {
        chances.TryGetValue(grade, out var previous);
        chances[grade] = previous + chance;
    }
}
