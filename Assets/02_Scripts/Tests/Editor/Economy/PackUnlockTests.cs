using System;
using NUnit.Framework;

// 팩 해금 금액 경계와 계산 결과 연결 검증
public class PackUnlockTests
{
    [Test]
    public void 첫_팩은_판매액_0에도_해금이다()
    {
        // 준비: 해금 금액 없는 첫 팩
        var pack = new PackPrice(0.73m, null);
        // 실행 및 확인: 시작 시 해금
        Assert.That(PackUnlock.IsUnlocked(pack, 0m), Is.True);
    }

    [Test]
    public void 해금액_1센트_미만이면_잠김이다()
    {
        // 준비: 에픽 해금 금액
        var pack = new PackPrice(2m, 9.13m);
        // 실행 및 확인: 경계 바로 아래
        Assert.That(PackUnlock.IsUnlocked(pack, 9.12m), Is.False);
    }

    [Test]
    public void 해금액과_같으면_해금이다()
    {
        // 준비: 에픽 해금 금액
        var pack = new PackPrice(2m, 9.13m);
        // 실행 및 확인: 포함 경계
        Assert.That(PackUnlock.IsUnlocked(pack, 9.13m), Is.True);
    }

    [Test]
    public void 해금액을_넘으면_해금이다()
    {
        // 준비: 에픽 해금 금액
        var pack = new PackPrice(2m, 9.13m);
        // 실행 및 확인: 경계 위
        Assert.That(PackUnlock.IsUnlocked(pack, 10m), Is.True);
    }

    [Test]
    public void 반올림한_해금_금액으로_판정한다()
    {
        // 준비: 기존 계산 결과
        var pack = new PackPrice(2m, PackPricing.UnlockCost(0.73m, 12.5m));
        // 실행 및 확인: 계산 금액 연결
        Assert.That(PackUnlock.IsUnlocked(pack, 9.13m), Is.True);
    }

    [Test]
    public void 음수_판매액은_예외이다()
    {
        // 준비: 첫 팩
        var pack = new PackPrice(0.73m, null);
        // 실행 및 확인: 잘못된 판매액 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => PackUnlock.IsUnlocked(pack, -0.01m));
    }

    [Test]
    public void 음수_해금액은_예외이다()
    {
        // 준비: 잘못된 해금 금액
        var pack = new PackPrice(2m, -1m);
        // 실행 및 확인: 잘못된 설정 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => PackUnlock.IsUnlocked(pack, 0m));
    }
}
