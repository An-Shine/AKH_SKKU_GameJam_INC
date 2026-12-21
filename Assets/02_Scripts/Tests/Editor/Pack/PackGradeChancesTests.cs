using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 등급별 확률의 정확한 값과 합계 테스트
public class PackGradeChancesTests
{
    private static PackSlots RareSlots()
    {
        return new PackSlots(new[] { 1, 1, 1, 2 }, 3, 5, 0.03m);
    }

    [Test]
    public void 레어_3퍼센트이면_60_20_19점4_0점6퍼센트다()
    {
        // 준비: 팩 슬롯 또는 잘못된 입력
        var slots = RareSlots();

        // 실행: 등급별 확률 계산
        var chances = PackGradeChances.Calculate(slots, 0.03m);

        // 확인: 확률 또는 입력 예외
        Assert.That(chances, Is.EquivalentTo(new Dictionary<int, decimal> { { 1, 0.6m }, { 2, 0.2m }, { 3, 0.194m }, { 5, 0.006m } }));
    }

    [Test]
    public void 보관_반영_5퍼센트이면_평소19_히트1퍼센트다()
    {
        // 준비: 팩 슬롯 또는 잘못된 입력
        var slots = RareSlots();
        var hitChance = PackHitChance.Current(0.03m, 2, 0.01m, 0m);

        // 실행: 등급별 확률 계산
        var chances = PackGradeChances.Calculate(slots, hitChance);

        // 확인: 확률 또는 입력 예외
        Assert.That((chances[3], chances[5]), Is.EqualTo((0.19m, 0.01m)));
    }

    [Test]
    public void 미스틱_5퍼센트이면_40_40_19_1퍼센트다()
    {
        // 준비: 팩 슬롯 또는 잘못된 입력
        var slots = new PackSlots(new[] { 5, 5, 6, 6 }, 7, 8, 0.05m);

        // 실행: 등급별 확률 계산
        var chances = PackGradeChances.Calculate(slots, 0.05m);

        // 확인: 확률 또는 입력 예외
        Assert.That(chances, Is.EquivalentTo(new Dictionary<int, decimal> { { 5, 0.4m }, { 6, 0.4m }, { 7, 0.19m }, { 8, 0.01m } }));
    }

    [Test]
    public void 모든_팩과_경계_확률에서_합은1이고_사용_등급만_있다()
    {
        // 준비: 팩 슬롯 또는 잘못된 입력
        var packs = new[] {
            RareSlots(),
            new PackSlots(new[] { 2, 2, 3, 3 }, 4, 6, 0.03m),
            new PackSlots(new[] { 3, 3, 4, 4 }, 5, 7, 0.025m),
            new PackSlots(new[] { 4, 4, 5, 5 }, 6, 8, 0.02m),
            new PackSlots(new[] { 5, 5, 6, 6 }, 7, 8, 0.05m) };
        var valid = new List<bool>();

        // 실행: 등급별 확률 계산
        foreach (var slots in packs)
        {
            foreach (var chance in new[] { 0m, 0.03m, 1m })
            {
                var table = PackGradeChances.Calculate(slots, chance);
                var grades = slots.FixedGrades.Concat(new[] { slots.NormalGrade, slots.HitGrade }).Distinct();
                valid.Add(table.Values.Sum() == 1m && table.Keys.OrderBy(g => g).SequenceEqual(grades.OrderBy(g => g)));
            }
        }

        // 확인: 확률 또는 입력 예외
        Assert.That(valid, Is.All.True);
    }

    [Test]
    public void 확률0이면_평소20_히트0퍼센트다()
    {
        // 준비: 팩 슬롯 또는 잘못된 입력
        var slots = RareSlots();

        // 실행: 등급별 확률 계산
        var chances = PackGradeChances.Calculate(slots, 0m);

        // 확인: 확률 또는 입력 예외
        Assert.That((chances[3], chances[5]), Is.EqualTo((0.2m, 0m)));
    }

    [Test]
    public void 확률1이면_평소0_히트20퍼센트다()
    {
        // 준비: 팩 슬롯 또는 잘못된 입력
        var slots = RareSlots();

        // 실행: 등급별 확률 계산
        var chances = PackGradeChances.Calculate(slots, 1m);

        // 확인: 확률 또는 입력 예외
        Assert.That((chances[3], chances[5]), Is.EqualTo((0m, 0.2m)));
    }

    [Test]
    public void 고정_평소_히트가_동일_등급이면_합쳐서1이다()
    {
        // 준비: 팩 슬롯 또는 잘못된 입력
        var slots = new PackSlots(new[] { 1, 1, 1, 1 }, 1, 1, 0.03m);

        // 실행: 등급별 확률 계산
        var chances = PackGradeChances.Calculate(slots, 0.03m);

        // 확인: 확률 또는 입력 예외
        Assert.That(chances, Is.EquivalentTo(new Dictionary<int, decimal> { { 1, 1m } }));
    }

    [Test]
    public void 작은_decimal_확률도_반올림하지_않는다()
    {
        // 준비: 팩 슬롯 또는 잘못된 입력
        var slots = RareSlots();

        // 실행: 등급별 확률 계산
        var chances = PackGradeChances.Calculate(slots, 0.00005m);

        // 확인: 확률 또는 입력 예외
        Assert.That((chances[3], chances[5]), Is.EqualTo((0.19999m, 0.00001m)));
    }

    [Test]
    public void slots가_null이면_거부한다()
    {
        // 준비: 팩 슬롯 또는 잘못된 입력


        // 실행: 등급별 확률 계산


        // 확인: 확률 또는 입력 예외
        Assert.Throws<ArgumentNullException>(() => PackGradeChances.Calculate(null, 0.03m));
    }

    [Test]
    public void 확률이_음수이면_거부한다()
    {
        // 준비: 팩 슬롯 또는 잘못된 입력
        var slots = RareSlots();

        // 실행: 등급별 확률 계산


        // 확인: 확률 또는 입력 예외
        Assert.Throws<ArgumentOutOfRangeException>(() => PackGradeChances.Calculate(slots, -0.01m));
    }

    [Test]
    public void 확률이_1초과이면_거부한다()
    {
        // 준비: 팩 슬롯 또는 잘못된 입력
        var slots = RareSlots();

        // 실행: 등급별 확률 계산


        // 확인: 확률 또는 입력 예외
        Assert.Throws<ArgumentOutOfRangeException>(() => PackGradeChances.Calculate(slots, 1.01m));
    }
}
