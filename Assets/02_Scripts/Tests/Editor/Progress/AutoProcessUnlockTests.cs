using System;
using NUnit.Framework;

// 유니크 팩 해금액에 따른 자동 처리 사용 가능 여부 검증
public class AutoProcessUnlockTests
{
    [TestCase(4539, false)]
    [TestCase(4540, true)]
    [TestCase(5000, true)]
    public void 유니크_팩_해금_경계로_자동_처리를_판정한다(int salesCents, bool expected)
    {
        // 준비: 해당 판의 유니크 해금액
        var progress = new GameProgress(new PackPrice(5m, 45.40m), 100m);
        // 실행: 누적 판매액 판정
        bool unlocked = progress.IsAutoProcessUnlocked(salesCents / 100m);
        // 확인: 경계 포함
        Assert.That(unlocked, Is.EqualTo(expected));
    }

    [Test]
    public void 다른_판의_해금액도_그대로_사용한다()
    {
        // 준비: 다른 판의 해금 기준
        var progress = new GameProgress(new PackPrice(3m, 20m), 100m);
        // 실행 및 확인: 고정 금액 없는 판정
        Assert.That(progress.IsAutoProcessUnlocked(20m), Is.True);
    }

    [Test]
    public void 처음부터_열린_대상이면_즉시_해금이다()
    {
        // 준비: 시작부터 열린 대상
        var progress = new GameProgress(new PackPrice(1m, null), 100m);
        // 실행 및 확인: 설정에 따른 해금
        Assert.That(progress.IsAutoProcessUnlocked(0m), Is.True);
    }

    [Test]
    public void 음수_판매액은_예외이다()
    {
        // 준비: 유효한 진행 설정
        var progress = new GameProgress(new PackPrice(5m, 45.40m), 100m);
        // 실행 및 확인: 범위 검사
        Assert.Throws<ArgumentOutOfRangeException>(() => progress.IsAutoProcessUnlocked(-1m));
    }

    [Test]
    public void 판매_목표_0은_예외이다()
    {
        // 준비: 잘못된 목표
        // 실행 및 확인: 양수 목표 확인
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameProgress(new PackPrice(5m, 45.40m), 0m));
    }
}
