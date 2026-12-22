using System;
using System.Collections.Generic;

// 기획 표 packs 한 줄의 슬롯 구성 (고정 등급, 히트 슬롯 평소·히트 등급, 기본 히트 확률, Fever 천장)
public sealed class PackSlots
{
    // fixedGrades: 고정 슬롯 등급, 슬롯 순서대로 / baseHitChance: 0~1 (3%는 0.03m)
    // feverLimit: 히트가 이만큼 연속으로 안 나오면 다음 팩은 히트 확정, 0이면 천장 없음
    public PackSlots(IReadOnlyList<int> fixedGrades, int normalGrade, int hitGrade, decimal baseHitChance, int feverLimit = 0)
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

        // 음수 천장 거부
        if (feverLimit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(feverLimit), feverLimit, "Fever 천장은 0 이상");
        }

        // 값 저장
        FixedGrades = fixedGrades;
        NormalGrade = normalGrade;
        HitGrade = hitGrade;
        BaseHitChance = baseHitChance;
        FeverLimit = feverLimit;
    }

    public IReadOnlyList<int> FixedGrades { get; }

    public int NormalGrade { get; }

    public int HitGrade { get; }

    public decimal BaseHitChance { get; }

    public int FeverLimit { get; }
}
