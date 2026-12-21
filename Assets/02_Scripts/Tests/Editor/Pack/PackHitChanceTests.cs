using System;
using NUnit.Framework;

// 팩의 현재 히트 확률 PackHitChance 테스트
public class PackHitChanceTests
{
    [Test]
    public void 기본_3퍼센트에_보관_0이면_3퍼센트이다()
    {
        // 준비: 기본 0.03m, 보관 0, 가중치 0.01m, 추가 보너스 0m
        // 실행:
        var chance = PackHitChance.Current(0.03m, 0, 0.01m, 0m);

        // 확인:
        Assert.That(chance, Is.EqualTo(0.03m));
    }

    [Test]
    public void 기본_3퍼센트에_보관_2이면_5퍼센트이다()
    {
        // 준비: 기본 0.03m, 보관 2, 가중치 0.01m, 추가 보너스 0m
        // 실행:
        var chance = PackHitChance.Current(0.03m, 2, 0.01m, 0m);

        // 확인:
        Assert.That(chance, Is.EqualTo(0.05m));
    }

    [Test]
    public void 보관_2에_추가_보너스_4퍼센트포인트면_9퍼센트이다()
    {
        // 준비: 기본 0.03m, 보관 2, 가중치 0.01m, 추가 보너스 0.04m
        // 실행:
        var chance = PackHitChance.Current(0.03m, 2, 0.01m, 0.04m);

        // 확인:
        Assert.That(chance, Is.EqualTo(0.09m));
    }

    [Test]
    public void 기본_5퍼센트에_보관_100이면_1이다()
    {
        // 준비: 기본 0.05m, 보관 100, 가중치 0.01m, 추가 보너스 0m
        // 실행:
        var chance = PackHitChance.Current(0.05m, 100, 0.01m, 0m);

        // 확인:
        Assert.That(chance, Is.EqualTo(1m));
    }

    [Test]
    public void 합이_딱_1이면_1이다()
    {
        // 준비: 기본 0.05m, 보관 95, 가중치 0.01m, 추가 보너스 0m
        // 실행:
        var chance = PackHitChance.Current(0.05m, 95, 0.01m, 0m);

        // 확인:
        Assert.That(chance, Is.EqualTo(1m));
    }

    [Test]
    public void 합이_1_바로_아래면_그대로_0점99이다()
    {
        // 준비: 기본 0.05m, 보관 94, 가중치 0.01m, 추가 보너스 0m
        // 실행:
        var chance = PackHitChance.Current(0.05m, 94, 0.01m, 0m);

        // 확인:
        Assert.That(chance, Is.EqualTo(0.99m));
    }

    [Test]
    public void 추가_보너스만으로_넘치면_1이다()
    {
        // 준비: 기본 0.03m, 보관 0, 가중치 0.01m, 추가 보너스 2m
        // 실행:
        var chance = PackHitChance.Current(0.03m, 0, 0.01m, 2m);

        // 확인:
        Assert.That(chance, Is.EqualTo(1m));
    }

    [Test]
    public void 기본_확률이_0_미만이면_예외이다()
    {
        // 준비: 기본 -0.01
        // 실행·확인:
        Assert.Throws<ArgumentOutOfRangeException>(() => PackHitChance.Current(-0.01m, 0, 0.01m, 0m));
    }

    [Test]
    public void 기본_확률이_1_초과면_예외이다()
    {
        // 준비: 기본 1.01
        // 실행·확인:
        Assert.Throws<ArgumentOutOfRangeException>(() => PackHitChance.Current(1.01m, 0, 0.01m, 0m));
    }

    [Test]
    public void 보관_수가_음수면_예외이다()
    {
        // 준비: 보관 -1
        // 실행·확인:
        Assert.Throws<ArgumentOutOfRangeException>(() => PackHitChance.Current(0.03m, -1, 0.01m, 0m));
    }

    [Test]
    public void 보관_가중치가_음수면_예외이다()
    {
        // 준비: 가중치 -0.01
        // 실행·확인:
        Assert.Throws<ArgumentOutOfRangeException>(() => PackHitChance.Current(0.03m, 0, -0.01m, 0m));
    }

    [Test]
    public void 추가_보너스가_음수면_예외이다()
    {
        // 준비: 추가 보너스 -0.01
        // 실행·확인:
        Assert.Throws<ArgumentOutOfRangeException>(() => PackHitChance.Current(0.03m, 0, 0.01m, -0.01m));
    }
}
