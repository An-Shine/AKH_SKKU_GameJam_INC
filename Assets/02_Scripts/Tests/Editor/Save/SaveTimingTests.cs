using System;
using NUnit.Framework;

// 바로 저장할 일과 정산 저장 최소 간격 판단 테스트
public class SaveTimingTests
{
    private static SaveTiming CreateJustSaved(decimal minIntervalSeconds = 3m)
    {
        // 새 게임 시작으로 바로 저장한 직후
        var timing = new SaveTiming(minIntervalSeconds);
        timing.Notify(SaveTrigger.NewGameStarted);
        return timing;
    }

    private static SaveTiming CreateSavedBefore(decimal elapsedSeconds, decimal minIntervalSeconds = 3m)
    {
        // 저장 뒤 지난 시간만 더한 상태
        var timing = CreateJustSaved(minIntervalSeconds);
        timing.Tick(elapsedSeconds);
        return timing;
    }

    private static SaveTiming CreateSettleSkippedAtOneSecond()
    {
        // 저장 뒤 1초에 정산을 건너뛴 상태
        var timing = CreateSavedBefore(1m);
        timing.Notify(SaveTrigger.Settled);
        return timing;
    }

    [Test]
    public void 저장_뒤_2_99초에_정산하면_저장하지_않는다()
    {
        // 준비: 간격 3초, 저장 뒤 2.99초
        var timing = CreateSavedBefore(2.99m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.Settled);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(false));
    }

    [Test]
    public void 저장_뒤_3초에_정산하면_저장한다()
    {
        // 준비: 간격 3초, 저장 뒤 3초
        var timing = CreateSavedBefore(3m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.Settled);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(true));
    }

    [Test]
    public void 저장_뒤_1초에_팩을_해금하면_바로_저장한다()
    {
        // 준비: 저장 뒤 1초
        var timing = CreateSavedBefore(1m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.PackUnlocked);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(true));
    }

    [Test]
    public void 저장_뒤_1초에_히트를_보관하거나_판매하면_바로_저장한다()
    {
        // 준비: 저장 뒤 1초
        var timing = CreateSavedBefore(1m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.HitResolved);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(true));
    }

    [Test]
    public void 저장_뒤_1초에_클리어하면_바로_저장한다()
    {
        // 준비: 저장 뒤 1초
        var timing = CreateSavedBefore(1m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.GameCleared);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(true));
    }

    [Test]
    public void 저장_뒤_1초에_시작_화면으로_나가면_바로_저장한다()
    {
        // 준비: 저장 뒤 1초
        var timing = CreateSavedBefore(1m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.ExitedToStart);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(true));
    }

    [Test]
    public void 저장_뒤_1초에_새_게임을_시작하면_바로_저장한다()
    {
        // 준비: 저장 뒤 1초
        var timing = CreateSavedBefore(1m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.NewGameStarted);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(true));
    }

    [Test]
    public void 팩_해금으로_바로_저장하고_2초_뒤_정산하면_저장하지_않는다()
    {
        // 준비: 저장 뒤 5초에 팩 해금으로 저장, 2초 경과
        var timing = CreateSavedBefore(5m);
        timing.Notify(SaveTrigger.PackUnlocked);
        timing.Tick(2m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.Settled);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(false));
    }

    [Test]
    public void 간격이_10초면_저장_뒤_3초_정산은_저장하지_않는다()
    {
        // 준비: 간격 10초, 저장 뒤 3초
        var timing = CreateSavedBefore(3m, 10m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.Settled);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(false));
    }

    [Test]
    public void 간격이_10초면_저장_뒤_10초_정산은_저장한다()
    {
        // 준비: 간격 10초, 저장 뒤 10초
        var timing = CreateSavedBefore(10m, 10m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.Settled);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(true));
    }

    [Test]
    public void 정산으로_저장하고_2_99초_뒤_다시_정산하면_저장하지_않는다()
    {
        // 준비: 저장 뒤 3초에 정산으로 저장, 2.99초 경과
        var timing = CreateSavedBefore(3m);
        timing.Notify(SaveTrigger.Settled);
        timing.Tick(2.99m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.Settled);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(false));
    }

    [Test]
    public void 건너뛴_정산을_저장하고_2_99초_뒤_정산하면_저장하지_않는다()
    {
        // 준비: 1초에 건너뛴 정산을 2초 뒤 저장, 2.99초 경과
        var timing = CreateSettleSkippedAtOneSecond();
        timing.Tick(2m);
        timing.Tick(2.99m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.Settled);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(false));
    }

    [Test]
    public void 만든_직후_저장_없이_정산하면_저장하지_않는다()
    {
        // 준비: 간격 3초로 만든 직후
        var timing = new SaveTiming(3m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.Settled);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(false));
    }

    [Test]
    public void 간격이_0초면_저장_직후_정산도_저장한다()
    {
        // 준비: 간격 0초, 저장 직후
        var timing = CreateJustSaved(0m);

        // 실행:
        var shouldSave = timing.Notify(SaveTrigger.Settled);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(true));
    }

    [Test]
    public void 건너뛴_정산은_간격이_차면_저장한다()
    {
        // 준비: 저장 뒤 1초에 정산을 건너뜀
        var timing = CreateSettleSkippedAtOneSecond();

        // 실행:
        var shouldSave = timing.Tick(2m);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(true));
    }

    [Test]
    public void 건너뛴_정산을_저장한_뒤에는_3초가_지나도_다시_저장하지_않는다()
    {
        // 준비: 1초에 건너뛴 정산을 2초 뒤 저장
        var timing = CreateSettleSkippedAtOneSecond();
        timing.Tick(2m);

        // 실행:
        var shouldSave = timing.Tick(3m);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(false));
    }

    [Test]
    public void 건너뛴_정산이_있어도_2_99초면_저장하지_않는다()
    {
        // 준비: 저장 뒤 1초에 정산을 건너뜀
        var timing = CreateSettleSkippedAtOneSecond();

        // 실행:
        var shouldSave = timing.Tick(1.99m);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(false));
    }

    [Test]
    public void 정산을_두_번_건너뛰어도_한_번만_저장한다()
    {
        // 준비: 1초와 2초에 정산을 건너뛰고 3초에 저장
        var timing = CreateSettleSkippedAtOneSecond();
        timing.Tick(1m);
        timing.Notify(SaveTrigger.Settled);
        timing.Tick(1m);

        // 실행:
        var shouldSave = timing.Tick(3m);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(false));
    }

    [Test]
    public void 바로_저장하면_건너뛴_정산은_3초가_지나도_저장하지_않는다()
    {
        // 준비: 1초에 정산을 건너뛰고 2초에 팩 해금으로 저장
        var timing = CreateSettleSkippedAtOneSecond();
        timing.Tick(1m);
        timing.Notify(SaveTrigger.PackUnlocked);

        // 실행:
        var shouldSave = timing.Tick(3m);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(false));
    }

    [Test]
    public void 바로_저장하고_2초_뒤_건너뛴_정산은_1초가_더_지나면_저장한다()
    {
        // 준비: 5초에 팩 해금으로 저장, 2초 뒤 정산을 건너뜀
        var timing = CreateSavedBefore(5m);
        timing.Notify(SaveTrigger.PackUnlocked);
        timing.Tick(2m);
        timing.Notify(SaveTrigger.Settled);

        // 실행:
        var shouldSave = timing.Tick(1m);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(true));
    }

    [Test]
    public void 아무_일_없이_60초가_지나면_저장하지_않는다()
    {
        // 준비: 저장 직후
        var timing = CreateJustSaved();

        // 실행:
        var shouldSave = timing.Tick(60m);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(false));
    }

    [Test]
    public void 지난_시간이_음수면_예외이다()
    {
        // 준비: 저장 직후
        var timing = CreateJustSaved();

        // 실행·확인:
        Assert.Throws<ArgumentOutOfRangeException>(() => timing.Tick(-1m));
    }

    [Test]
    public void 음수_시간이_실패해도_건너뛴_정산은_간격이_차면_저장한다()
    {
        // 준비: 1초에 정산을 건너뛰고 음수 시간으로 실패
        var timing = CreateSettleSkippedAtOneSecond();
        Assert.Throws<ArgumentOutOfRangeException>(() => timing.Tick(-1m));

        // 실행:
        var shouldSave = timing.Tick(2m);

        // 확인:
        Assert.That(shouldSave, Is.EqualTo(true));
    }

    [Test]
    public void 최소_간격이_음수면_예외이다()
    {
        // 준비: 간격 -1초
        // 실행·확인:
        Assert.Throws<ArgumentOutOfRangeException>(() => new SaveTiming(-1m));
    }
}
