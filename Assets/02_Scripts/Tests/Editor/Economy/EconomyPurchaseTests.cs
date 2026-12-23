using System;
using System.Collections.Generic;
using NUnit.Framework;

// 즉시 결제와 예약 FIFO 및 입력 경계 검증
public class EconomyPurchaseTests
{
    private static Economy Create(decimal money)
    {
        return new Economy(money, new[] { new PackPrice(0.73m, null), new PackPrice(2m, 9.13m) });
    }

    [Test]
    public void 구매하면_즉시_결제하고_예약한다()
    {
        // 준비: 레어 5개분 자금
        var economy = Create(3.65m);
        // 실행: 레어 구매
        bool bought = economy.TryBuy(0);
        // 확인: 금액과 예약 및 판매액
        Assert.That((bought, economy.Money, economy.Reservations.Count, economy.Reservations[0], economy.TotalSales), Is.EqualTo((true, 2.92m, 1, 0, 0m)));
    }

    [Test]
    public void 잔액이_가격과_같으면_구매된다()
    {
        // 준비: 정확한 가격
        var economy = Create(0.73m);
        // 실행: 구매
        bool bought = economy.TryBuy(0);
        // 확인: 잔액 0
        Assert.That((bought, economy.Money), Is.EqualTo((true, 0m)));
    }

    [Test]
    public void 잔액이_1센트_부족하면_상태가_유지된다()
    {
        // 준비: 부족한 잔액
        var economy = Create(0.72m);
        // 실행: 구매 시도
        bool bought = economy.TryBuy(0);
        // 확인: 결제와 예약 없음
        Assert.That((bought, economy.Money, economy.TotalSales, economy.Reservations.Count), Is.EqualTo((false, 0.72m, 0m, 0)));
    }

    [Test]
    public void 돈이_많아도_미해금_팩은_구매할_수_없다()
    {
        // 준비: 판매액 없이 많은 잔액
        var economy = Create(100m);
        // 실행: 잠긴 에픽 구매
        bool bought = economy.TryBuy(1);
        // 확인: 미결제
        Assert.That((bought, economy.Money, economy.Reservations.Count), Is.EqualTo((false, 100m, 0)));
    }

    [Test]
    public void 예약은_구매_순서이며_출고는_재결제하지_않는다()
    {
        // 준비: 두 팩 모두 해금
        var economy = new Economy(10m, new[] { new PackPrice(1m, null), new PackPrice(2m, 0m) });
        economy.TryBuy(0);
        economy.TryBuy(1);
        economy.TryBuy(0);
        // 실행: FIFO 출고
        bool first = economy.TryTakeReservation(out int a);
        bool second = economy.TryTakeReservation(out int b);
        bool third = economy.TryTakeReservation(out int c);
        // 확인: 순서와 금액
        Assert.That((first, second, third, a, b, c, economy.Money, economy.Reservations.Count), Is.EqualTo((true, true, true, 0, 1, 0, 6m, 0)));
    }

    [Test]
    public void 예약이_4개면_다섯_번째_구매가_된다()
    {
        // 준비: 예약 4개
        var economy = CreateWithReservations(4);
        // 실행: 다섯 번째 구매
        bool bought = economy.TryBuy(0);
        // 확인: 결제와 예약 5개
        Assert.That((bought, economy.Money, economy.Reservations.Count), Is.EqualTo((true, 5m, 5)));
    }

    [Test]
    public void 예약이_5개면_돈이_있어도_구매할_수_없다()
    {
        // 준비: 예약 5개
        var economy = CreateWithReservations(5);
        // 실행: 여섯 번째 구매 시도
        bool bought = economy.TryBuy(0);
        // 확인: 결제와 예약 없음
        Assert.That((bought, economy.Money, economy.Reservations.Count), Is.EqualTo((false, 5m, 5)));
    }

    [Test]
    public void 가득_찬_예약에서_하나를_출고하면_다시_구매된다()
    {
        // 준비: 예약 5개에서 하나 출고
        var economy = CreateWithReservations(5);
        economy.TryTakeReservation(out _);
        // 실행: 구매
        bool bought = economy.TryBuy(0);
        // 확인: 다시 예약 5개
        Assert.That((bought, economy.Money, economy.Reservations.Count), Is.EqualTo((true, 4m, 5)));
    }

    private static Economy CreateWithReservations(int count)
    {
        // $1 팩을 count개 산 $10 판
        var economy = new Economy(10m, new[] { new PackPrice(1m, null) });
        for (int i = 0; i < count; i++)
        {
            economy.TryBuy(0);
        }
        return economy;
    }

    [Test]
    public void 빈_예약은_false이고_금액이_같다()
    {
        // 준비: 빈 대기열
        var economy = Create(1m);
        // 실행: 출고 시도
        bool taken = economy.TryTakeReservation(out int index);
        // 확인: 실패와 상태 유지
        Assert.That((taken, index, economy.Money, economy.TotalSales, economy.Reservations.Count), Is.EqualTo((false, -1, 1m, 0m, 0)));
    }

    [Test]
    public void 음수_시작금은_예외이다()
    {
        // 준비: 음수 시작금
        // 실행 및 확인: 입력 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(-1m));
    }

    [Test]
    public void null_가격표는_예외이다()
    {
        // 준비: 가격표 없음
        // 실행 및 확인: 입력 거부
        Assert.Throws<ArgumentNullException>(() => new Economy(1m, null));
    }

    [Test]
    public void 빈_가격표는_예외이다()
    {
        // 준비: 팩 없음
        // 실행 및 확인: 입력 거부
        Assert.Throws<ArgumentException>(() => new Economy(1m, Array.Empty<PackPrice>()));
    }

    [Test]
    public void 가격_0은_예외이다()
    {
        // 준비: 가격 0
        // 실행 및 확인: 입력 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => new Economy(1m, new[] { new PackPrice(0m, null) }));
    }

    [Test]
    public void 첫_팩에_해금액이_있으면_예외이다()
    {
        // 준비: 잘못된 첫 팩
        // 실행 및 확인: 입력 거부
        Assert.Throws<ArgumentException>(() => new Economy(1m, new[] { new PackPrice(1m, 1m) }));
    }

    [Test]
    public void 둘째_팩의_해금액이_null이면_예외이다()
    {
        // 준비: 잘못된 둘째 팩
        // 실행 및 확인: 입력 거부
        Assert.Throws<ArgumentException>(() => new Economy(1m, new[] { new PackPrice(1m, null), new PackPrice(2m, null) }));
    }

    [Test]
    public void 음수_구매_인덱스는_예외이다()
    {
        // 준비: 유효한 경제 상태
        var economy = Create(1m);
        // 실행 및 확인: 범위 검사
        Assert.Throws<ArgumentOutOfRangeException>(() => economy.TryBuy(-1));
    }

    [Test]
    public void 범위_밖_조회_인덱스는_예외이다()
    {
        // 준비: 팩 2개
        var economy = Create(1m);
        // 실행 및 확인: 끝 다음 인덱스
        Assert.Throws<ArgumentOutOfRangeException>(() => economy.IsUnlocked(2));
    }

    [Test]
    public void 원본_가격표를_바꿔도_결제_가격이_같다()
    {
        // 준비: 외부 가변 목록
        var prices = new List<PackPrice> { new PackPrice(1m, null) };
        var economy = new Economy(10m, prices);
        // 실행: 외부 가격 변경 후 구매
        prices[0] = new PackPrice(9m, null);
        economy.TryBuy(0);
        // 확인: 처음 가격 유지
        Assert.That(economy.Money, Is.EqualTo(9m));
    }

    [Test]
    public void 공개_예약_사본은_내부_대기열을_바꾸지_못한다()
    {
        // 준비: 한 개 예약
        var economy = Create(10m);
        economy.TryBuy(0);
        // 실행: 외부 수정 시도
        if (economy.Reservations is int[] copy)
        {
            copy[0] = 99;
        }
        else if (economy.Reservations is IList<int> list && !list.IsReadOnly)
        {
            list[0] = 99;
        }
        economy.TryTakeReservation(out int index);
        // 확인: 원래 예약 유지
        Assert.That(index, Is.EqualTo(0));
    }
}
