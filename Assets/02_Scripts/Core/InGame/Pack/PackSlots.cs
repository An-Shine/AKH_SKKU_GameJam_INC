using System;
using System.Collections.Generic;

// 기획 표 packs 한 줄의 슬롯 구성 (앞 4장 등급 표, 히트 슬롯 평소·히트 등급, 기본 히트 확률, Fever 천장)
public sealed class PackSlots
{
    // frontGrades: 앞의 카드마다 하나를 고르는 등급 표, 많이 넣은 등급일수록 자주 나옴 ({1, 1, 2}면 1등급 2/3) / baseHitChance: 0~1 (3%는 0.03m)
    // feverLimit: 히트가 이만큼 연속으로 안 나오면 다음 팩은 히트 확정, 0이면 천장 없음
    public PackSlots(IReadOnlyList<int> frontGrades, int normalGrade, int hitGrade, decimal baseHitChance, int feverLimit = 0)
    {
        // 앞 4장 등급 표 없음과 빈 표 거부
        if (frontGrades == null)
        {
            throw new ArgumentNullException(nameof(frontGrades));
        }

        if (frontGrades.Count == 0)
        {
            throw new ArgumentException("앞 4장의 등급이 필요", nameof(frontGrades));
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
        FrontGrades = frontGrades;
        NormalGrade = normalGrade;
        HitGrade = hitGrade;
        BaseHitChance = baseHitChance;
        FeverLimit = feverLimit;
    }

    // 히트 슬롯 앞에 나오는 카드 수
    public const int FrontCardCount = 4;

    public IReadOnlyList<int> FrontGrades { get; }

    public int NormalGrade { get; }

    public int HitGrade { get; }

    public decimal BaseHitChance { get; }

    public int FeverLimit { get; }
}
