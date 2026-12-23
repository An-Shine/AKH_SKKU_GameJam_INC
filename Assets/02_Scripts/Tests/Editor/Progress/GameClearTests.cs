using System;
using NUnit.Framework;

// 판매 목표 경계와 최초 클리어 및 종료 상태의 알림 억제 검증
public class GameClearTests
{
    private static GameProgress Create()
    {
        return new GameProgress(new PackPrice(5m, 45.4m), 100m);
    }

    [Test]
    public void 목표_직전에는_계속_진행한다()
    {
        // 준비: 아직 클리어하지 않은 판
        var progress = Create();
        // 실행: 목표 바로 아래
        bool notify = progress.Evaluate(99.99m);
        // 확인: 모든 플래그와 진행 상태
        Assert.That((notify, progress.HasCleared, progress.SalesEndingAchieved, progress.Mode, progress.CanPlay), Is.EqualTo((false, false, false, GameMode.Playing, true)));
    }

    [Test]
    public void 판매액이_목표에_닿으면_바로_종료한다()
    {
        // 준비: 판매 목표100
        var progress = Create();
        // 실행: 목표 도달
        bool notify = progress.Evaluate(100m);
        // 확인: 판매 엔딩과 종료
        Assert.That((notify, progress.HasCleared, progress.SalesEndingAchieved, progress.Mode, progress.CanPlay), Is.EqualTo((true, true, true, GameMode.Ended, false)));
    }

    [Test]
    public void 종료_뒤에는_다시_클리어를_알리지_않는다()
    {
        // 준비: 이미 종료
        var progress = Create();
        progress.Evaluate(100m);
        // 실행: 같은 조건 재평가
        bool notify = progress.Evaluate(100m);
        // 확인: 추가 알림 없음
        Assert.That((notify, progress.Mode), Is.EqualTo((false, GameMode.Ended)));
    }

    [Test]
    public void 음수_판매액_평가는_상태를_유지한다()
    {
        // 준비: 미완성 판
        var progress = Create();
        // 실행: 실패 수집
        var error = Assert.Catch(() => progress.Evaluate(-1m));
        // 확인: 예외와 상태 유지
        Assert.That((error.GetType(), progress.HasCleared, progress.Mode), Is.EqualTo((typeof(ArgumentOutOfRangeException), false, GameMode.Playing)));
    }

    [Test]
    public void 기존_판매_엔딩_계산값을_경계로_사용한다()
    {
        // 준비: 기획서 배수와 판 가격
        decimal target = PackPricing.SalesEnding(40.13m, 83m);
        var progress = new GameProgress(new PackPrice(5m, 45.4m), target);
        // 실행: 경계 전후
        bool before = progress.Evaluate(3330.78m);
        bool after = progress.Evaluate(3330.79m);
        // 확인: 목표 재계산 없이 사용
        Assert.That((before, after), Is.EqualTo((false, true)));
    }

    [Test]
    public void 처리_중_판매_달성은_기록만_하고_클리어를_미룬다()
    {
        // 준비: 아직 팩 처리 중
        var progress = Create();
        // 실행: 판매 목표 도달
        bool notify = progress.Evaluate(100m, false);
        // 확인: 기록과 알림 시점 분리
        Assert.That((notify, progress.SalesEndingAchieved, progress.HasCleared, progress.Mode, progress.CanPlay), Is.EqualTo((false, true, false, GameMode.Playing, true)));
    }

    [Test]
    public void 유휴_평가는_처리_중_달성한_사실을_잃지_않는다()
    {
        // 준비: 처리 중 판매 달성 기록
        var progress = Create();
        progress.Evaluate(100m, false);
        // 실행: 현재 입력과 관계없이 저장한 달성으로 유휴 평가
        bool notify = progress.Evaluate(0m, true);
        // 확인: 누적 플래그 기반 클리어
        Assert.That((notify, progress.SalesEndingAchieved, progress.HasCleared, progress.Mode), Is.EqualTo((true, true, true, GameMode.Ended)));
    }
}
