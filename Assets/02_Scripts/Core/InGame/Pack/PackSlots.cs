using System;
using System.Collections.Generic;

// 기획 표 packs 한 줄의 슬롯 구성 (고정 등급, 히트 슬롯 평소·히트 등급, 기본 히트 확률)
public sealed class PackSlots
{
    // fixedGrades: 고정 슬롯 등급, 슬롯 순서대로 / baseHitChance: 0~1 (3%는 0.03m)
    public PackSlots(IReadOnlyList<int> fixedGrades, int normalGrade, int hitGrade, decimal baseHitChance)
    {
        // 고정 슬롯 등급 없음 거부
        if (fixedGrades == null)
        {
            throw new ArgumentNullException(nameof(fixedGrades));
        }

        // 0~1 밖의 확률 거부
        if (baseHitChance < 0m || baseHitChance > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(baseHitChance), baseHitChance, "기본 히트 확률은 0~1");
        }

        // 값 저장
        FixedGrades = fixedGrades;
        NormalGrade = normalGrade;
        HitGrade = hitGrade;
        BaseHitChance = baseHitChance;
    }

    public IReadOnlyList<int> FixedGrades { get; }

    public int NormalGrade { get; }

    public int HitGrade { get; }

    public decimal BaseHitChance { get; }
}
