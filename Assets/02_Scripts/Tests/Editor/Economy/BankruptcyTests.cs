using System;
using NUnit.Framework;

// 유휴 상태의 무료 레어 팩 지급 조건 검증
public class BankruptcyTests
{
    private static Economy Create(decimal money = 0m)
    {
        return new Economy(money, new[] { new PackPrice(0.73m, null) });
    }

    [Test]
    public void 유휴_상태로_돈과_팔_카드가_없으면_무료_예약한다()
    {
        // 준비: 1센트 부족
        var economy = Create(0.72m);
        // 실행: 파산 방지 검사
        bool granted = economy.TryGrantFreePack(0, false);
        // 확인: 금액 변화 없이 레어 한 개
        Assert.That((granted, economy.Reservations.Count, economy.Reservations[0], economy.Money, economy.TotalSales), Is.EqualTo((true, 1, 0, 0.72m, 0m)));
    }

    [Test]
    public void 무료_팩_예약이_남으면_중복_지급하지_않는다()
    {
        // 준비: 무료 예약 한 개
        var economy = Create();
        economy.TryGrantFreePack(0, false);
        // 실행: 반복 검사
        bool granted = economy.TryGrantFreePack(0, false);
        // 확인: 한 개 유지
        Assert.That((granted, economy.Reservations.Count), Is.EqualTo((false, 1)));
    }

    [Test]
    public void 가격만큼_돈이_있으면_무료_팩이_없다()
    {
        // 준비: 정확한 가격
        var economy = Create(0.73m);
        // 실행 및 확인: 기준 포함 경계
        Assert.That(economy.TryGrantFreePack(0, false), Is.False);
    }

    [Test]
    public void 가격보다_돈이_많으면_무료_팩이_없다()
    {
        // 준비: 충분한 잔액
        var economy = Create(1m);
        // 실행 및 확인: 지급 없음
        Assert.That(economy.TryGrantFreePack(0, false), Is.False);
    }

    [Test]
    public void 바구니가_있으면_지급하지_않는다()
    {
        // 준비: 잔액 0
        var economy = Create();
        // 실행: 팔 카드 한 장
        bool granted = economy.TryGrantFreePack(1, false);
        // 확인: 상태 유지
        Assert.That((granted, economy.Money, economy.TotalSales, economy.Reservations.Count), Is.EqualTo((false, 0m, 0m, 0)));
    }

    [Test]
    public void 유료_예약이_있으면_지급하지_않는다()
    {
        // 준비: 구매 후 잔액 0
        var economy = Create(0.73m);
        economy.TryBuy(0);
        // 실행: 파산 방지 검사
        bool granted = economy.TryGrantFreePack(0, false);
        // 확인: 기존 예약만 유지
        Assert.That((granted, economy.Reservations.Count, economy.Money), Is.EqualTo((false, 1, 0m)));
    }

    [Test]
    public void 현재_팩_처리_중에는_지급하지_않는다()
    {
        // 준비: 잔액 0
        var economy = Create();
        // 실행: 분류 또는 히트 선택 중
        bool granted = economy.TryGrantFreePack(0, true);
        // 확인: 상태 유지
        Assert.That((granted, economy.Reservations.Count, economy.Money), Is.EqualTo((false, 0, 0m)));
    }

    [Test]
    public void 음수_바구니_수는_예외이다()
    {
        // 준비: 유효한 경제 상태
        var economy = Create();
        // 실행 및 확인: 잘못된 상태 입력 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => economy.TryGrantFreePack(-1, false));
    }
}
