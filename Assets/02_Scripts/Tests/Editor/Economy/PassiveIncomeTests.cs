using System;
using System.Collections.Generic;
using NUnit.Framework;

// 시간 이월과 도감 구간별 자동 수익 및 판매액 분리 검증
public class PassiveIncomeTests
{
    private static Economy Create(decimal money = 0m)
    {
        return new Economy(money, new[] { new PackPrice(1m, null) });
    }

    private static PassiveIncomeSpec Spec()
    {
        return new PassiveIncomeSpec(10m, 1m, new[] { new PassiveIncomeTier(10, 0.5m), new PassiveIncomeTier(30, 0.5m) });
    }

    [Test]
    public void 한_간격이_지나면_보유금만_증가한다()
    {
        // 준비: 빈 지갑
        var economy = Create();
        // 실행: 한 간격 처리
        decimal paid = economy.Tick(10m, 0, Spec());
        // 확인: 자동 수익과 판매액 분리
        Assert.That((paid, economy.Money, economy.TotalSales), Is.EqualTo((1m, 1m, 0m)));
    }

    [Test]
    public void 간격_미만의_소수_시간은_다음_호출로_이월한다()
    {
        // 준비: 빈 누적 시간
        var economy = Create();
        var spec = Spec();
        // 실행: 경계 전후 두 호출
        decimal before = economy.Tick(9.9m, 0, spec);
        decimal remainder = economy.IncomeRemainderSeconds;
        decimal after = economy.Tick(0.1m, 0, spec);
        // 확인: 정확한 간격 경계
        Assert.That((before, remainder, after, economy.IncomeRemainderSeconds, economy.Money), Is.EqualTo((0m, 9.9m, 1m, 0m, 1m)));
    }

    [Test]
    public void 여러_간격은_한번에_지급하고_나머지를_남긴다()
    {
        // 준비: 기본 Spec
        var economy = Create();
        // 실행: 세 간격과 나머지
        decimal paid = economy.Tick(35m, 0, Spec());
        // 확인: 세 번 지급과 이월
        Assert.That((paid, economy.Money, economy.IncomeRemainderSeconds), Is.EqualTo((3m, 3m, 5m)));
    }

    [TestCase(9, 100)]
    [TestCase(10, 150)]
    [TestCase(29, 150)]
    [TestCase(30, 200)]
    public void 등록_종류_수_문턱에서_구간이_누적된다(int registered, int expectedCents)
    {
        // 준비: 기본 구간표
        var spec = Spec();
        // 실행: 등록 수별 한 간격 금액
        decimal amount = spec.AmountFor(registered);
        // 확인: 문턱 포함 경계
        Assert.That(amount, Is.EqualTo(expectedCents / 100m));
    }

    [Test]
    public void 구간_수익도_판매액과_예약을_바꾸지_않는다()
    {
        // 준비: 유료 예약 한 개
        var economy = Create(1m);
        economy.TryBuy(0);
        // 실행: 두 구간에 해당하는 세 간격
        decimal paid = economy.Tick(35m, 30, Spec());
        // 확인: 지갑과 이월만 변경
        Assert.That((paid, economy.Money, economy.IncomeRemainderSeconds, economy.TotalSales, economy.Reservations.Count, economy.Reservations[0]), Is.EqualTo((6m, 6m, 5m, 0m, 1, 0)));
    }

    [Test]
    public void 기본값과_다른_Spec도_그대로_적용한다()
    {
        // 준비: 간격과 구간이 다른 기획 표
        var economy = Create();
        var spec = new PassiveIncomeSpec(3m, 2m, new[] { new PassiveIncomeTier(2, 0.25m) });
        // 실행: 세 간격
        decimal paid = economy.Tick(9m, 2, spec);
        // 확인: 코드에 고정된 수치 없음
        Assert.That(paid, Is.EqualTo(6.75m));
    }

    [Test]
    public void 음수_시간은_상태를_유지하고_거부한다()
    {
        // 준비: 7초 이월
        var economy = Create();
        var spec = Spec();
        economy.Tick(7m, 0, spec);
        // 실행: 음수 경과 시간
        var error = Assert.Catch(() => economy.Tick(-1m, 0, spec));
        // 확인: 금액과 시간 유지
        Assert.That((error.GetType(), economy.Money, economy.TotalSales, economy.IncomeRemainderSeconds), Is.EqualTo((typeof(ArgumentOutOfRangeException), 0m, 0m, 7m)));
    }

    [Test]
    public void 구간은_정렬되지_않아도_누적된다()
    {
        // 준비: 역순 구간
        var spec = new PassiveIncomeSpec(10m, 1m, new[] { new PassiveIncomeTier(30, 0.5m), new PassiveIncomeTier(10, 0.5m) });
        // 실행 및 확인: 모두 누적
        Assert.That(spec.AmountFor(30), Is.EqualTo(2m));
    }

    [Test]
    public void 원본_구간_목록은_Spec을_바꾸지_못한다()
    {
        // 준비: 외부 가변 구간
        var tiers = new List<PassiveIncomeTier> { new PassiveIncomeTier(10, 0.5m) };
        var spec = new PassiveIncomeSpec(10m, 1m, tiers);
        // 실행: 원본 변경
        tiers.Clear();
        // 확인: 스냅샷 유지
        Assert.That(spec.AmountFor(10), Is.EqualTo(1.5m));
    }

    [Test]
    public void 같은_등록_수로_시간을_나눠도_결과가_같다()
    {
        // 준비: 두 경제 상태
        var split = Create();
        var combined = Create();
        var spec = Spec();
        // 실행: 분할과 단일 호출
        split.Tick(17m, 0, spec);
        split.Tick(10m, 0, spec);
        combined.Tick(27m, 0, spec);
        // 확인: 지급 합계와 잔여 시간
        Assert.That((split.Money, split.IncomeRemainderSeconds), Is.EqualTo((combined.Money, combined.IncomeRemainderSeconds)));
    }

    [Test]
    public void 시간_0이면_변경하지_않는다()
    {
        // 준비: 일부 이월
        var economy = Create(1m);
        var spec = Spec();
        economy.Tick(7m, 0, spec);
        // 실행: 시간 0
        decimal paid = economy.Tick(0m, 0, spec);
        // 확인: 변화 없음
        Assert.That((paid, economy.Money, economy.IncomeRemainderSeconds), Is.EqualTo((0m, 1m, 7m)));
    }

    [Test]
    public void 큰_시간도_완료_간격만큼_지급한다()
    {
        // 준비: 기본 Spec
        var economy = Create();
        // 실행: 십만 간격
        decimal paid = economy.Tick(1000000m, 0, Spec());
        // 확인: 반복 누락 없음
        Assert.That((paid, economy.Money, economy.IncomeRemainderSeconds), Is.EqualTo((100000m, 100000m, 0m)));
    }

    [Test]
    public void 음수_등록_수는_예외이다()
    {
        // 준비: 유효한 Spec
        var spec = Spec();
        // 실행 및 확인: 입력 범위
        Assert.Throws<ArgumentOutOfRangeException>(() => spec.AmountFor(-1));
    }

    [Test]
    public void 간격_0은_예외이다()
    {
        // 준비 및 실행: 잘못된 간격
        // 확인: 0으로 나누기 방지
        Assert.Throws<ArgumentOutOfRangeException>(() => new PassiveIncomeSpec(0m, 1m, Array.Empty<PassiveIncomeTier>()));
    }

    [Test]
    public void 음수_기본액은_예외이다()
    {
        // 준비 및 실행: 잘못된 기본액
        // 확인: 금액 범위
        Assert.Throws<ArgumentOutOfRangeException>(() => new PassiveIncomeSpec(10m, -1m, Array.Empty<PassiveIncomeTier>()));
    }

    [Test]
    public void 센트_미만_기본액은_예외이다()
    {
        // 준비 및 실행: 반 센트
        // 확인: 지급 단위
        Assert.Throws<ArgumentException>(() => new PassiveIncomeSpec(10m, 0.005m, Array.Empty<PassiveIncomeTier>()));
    }

    [Test]
    public void 중복_문턱은_예외이다()
    {
        // 준비: 같은 문턱 두 개
        var tiers = new[] { new PassiveIncomeTier(10, 0.5m), new PassiveIncomeTier(10, 1m) };
        // 실행 및 확인: 구간 중복 거부
        Assert.Throws<ArgumentException>(() => new PassiveIncomeSpec(10m, 1m, tiers));
    }

    [Test]
    public void null_구간은_예외이다()
    {
        // 준비 및 실행: 구간 목록 없음
        // 확인: null 거부
        Assert.Throws<ArgumentNullException>(() => new PassiveIncomeSpec(10m, 1m, null));
    }

    [Test]
    public void 음수_문턱은_예외이다()
    {
        // 준비 및 실행: 등록 수 음수
        // 확인: 범위 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => new PassiveIncomeTier(-1, 0.5m));
    }

    [Test]
    public void 음수_추가액은_예외이다()
    {
        // 준비 및 실행: 추가액 음수
        // 확인: 범위 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => new PassiveIncomeTier(10, -1m));
    }

    [Test]
    public void 센트_미만_추가액은_예외이다()
    {
        // 준비 및 실행: 반 센트
        // 확인: 지급 단위
        Assert.Throws<ArgumentException>(() => new PassiveIncomeTier(10, 0.005m));
    }

    [Test]
    public void null_Spec은_예외이다()
    {
        // 준비: 유효한 경제 상태
        var economy = Create();
        // 실행 및 확인: Spec 없음 거부
        Assert.Throws<ArgumentNullException>(() => economy.Tick(10m, 0, null));
    }

    [Test]
    public void 범위_초과는_지갑과_시간을_보존한다()
    {
        // 준비: 잔액 최대값과 7초 이월
        var economy = Create(decimal.MaxValue);
        var spec = Spec();
        economy.Tick(7m, 0, spec);
        // 실행: 지급 시 범위 초과
        var error = Assert.Catch(() => economy.Tick(3m, 0, spec));
        // 확인: 원자적 상태 유지
        Assert.That((error.GetType(), economy.Money, economy.TotalSales, economy.IncomeRemainderSeconds), Is.EqualTo((typeof(OverflowException), decimal.MaxValue, 0m, 7m)));
    }
}
