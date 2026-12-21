using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 완성 보너스 정산과 등록 보너스 및 실패 시 상태 보존 검증
public class EconomySettleTests
{
    private sealed class ZeroRandom : IRandomSource
    {
        public int Next(int exclusiveMax) => 0;
    }

    private static Economy Create(decimal money = 1m, int count = 1)
    {
        return new Economy(money, Enumerable.Range(0, count).Select(index => new PackPrice(1m, index == 0 ? (decimal?)null : 0m)).ToArray());
    }

    private static void Receive(Dex dex, string id, bool hit = false)
    {
        dex.Receive(0, new OpenedCard(new CardCandidate(id, true), 1, hit), 1m, 0.5m);
    }

    private static Dex Basket(params string[] ids)
    {
        var dex = new Dex();
        foreach (string id in ids)
        {
            if (!dex.IsRegistered(id))
            {
                Receive(dex, id);
            }
            Receive(dex, id);
        }
        return dex;
    }

    private static PackCardList Cards(params string[] ids)
    {
        var pool = new Dictionary<int, IReadOnlyList<CardCandidate>> { [1] = ids.Select(id => new CardCandidate(id, true)).ToArray() };
        return PackCardList.Draw(new PackSpec(new Dictionary<int, int> { [1] = ids.Length }), pool, new ZeroRandom());
    }

    [Test]
    public void 미완성_팩의_바구니_전체를_정산한다()
    {
        // 준비: 1달러 보유와 A B 중복
        var economy = Create();
        var dex = Basket("A", "B");
        var values = new Dictionary<string, decimal> { ["A"] = 0.4m, ["B"] = 1m };
        // 실행: C 미등록 팩 정산
        decimal amount = economy.Settle(dex, values, new[] { Cards("A", "B", "C") }, 0.1m);
        // 확인: 전체 지급과 비우기
        Assert.That((amount, economy.Money, economy.TotalSales, dex.SellBasket.Count), Is.EqualTo((1.4m, 2.4m, 1.4m, 0)));
    }

    [Test]
    public void 완성_2팩은_20퍼센트를_더한다()
    {
        // 준비: A 수록 두 팩 완성
        var economy = Create(count: 2);
        var dex = Basket("A");
        // 실행: 10달러 정산
        decimal amount = economy.Settle(dex, new Dictionary<string, decimal> { ["A"] = 10m }, new[] { Cards("A"), Cards("A") }, 0.1m);
        // 확인: 전체 판매 보너스
        Assert.That((amount, economy.Money, economy.TotalSales), Is.EqualTo((12m, 13m, 12m)));
    }

    [Test]
    public void 완성_5팩은_복리_없이_50퍼센트이다()
    {
        // 준비: 5팩 완성
        var economy = Create(count: 5);
        var dex = Basket("A");
        // 실행: 정산
        decimal amount = economy.Settle(dex, new Dictionary<string, decimal> { ["A"] = 10m }, Enumerable.Range(0, 5).Select(_ => Cards("A")).ToArray(), 0.1m);
        // 확인: 가산 누적
        Assert.That(amount, Is.EqualTo(15m));
    }

    [Test]
    public void 카드별이_아닌_최종_합계만_센트_반올림한다()
    {
        // 준비: 3센트와 2센트
        var economy = Create();
        var dex = Basket("A", "B");
        // 실행: 10퍼센트 보너스
        decimal amount = economy.Settle(dex, new Dictionary<string, decimal> { ["A"] = 0.03m, ["B"] = 0.02m }, new[] { Cards("A", "B") }, 0.1m);
        // 확인: 5.5센트 올림
        Assert.That(amount, Is.EqualTo(0.06m));
    }

    [Test]
    public void 짝수_센트_중간값도_올림한다()
    {
        // 준비: ToEven과 결과가 다른 4.5센트
        var economy = Create();
        var dex = Basket("A");
        // 실행: 최종 합계 반올림
        decimal amount = economy.Settle(dex, new Dictionary<string, decimal> { ["A"] = 0.03m }, new[] { Cards("A") }, 0.5m);
        // 확인: AwayFromZero 정책
        Assert.That(amount, Is.EqualTo(0.05m));
    }

    [Test]
    public void 등록_보너스는_판매액에_들어가지_않는다()
    {
        // 준비: 1달러 보유
        var economy = Create();
        // 실행: 신규 등록 보너스 반영
        economy.AddRegistrationBonus(0.2m);
        // 확인: 보유금만 변경
        Assert.That((economy.Money, economy.TotalSales), Is.EqualTo((1.2m, 0m)));
    }

    [Test]
    public void 정산_후_빈_바구니를_다시_팔아도_돈이_같다()
    {
        // 준비: 한 번 정산
        var economy = Create();
        var dex = Basket("A");
        var values = new Dictionary<string, decimal> { ["A"] = 1m };
        var packs = new[] { Cards("A") };
        economy.Settle(dex, values, packs, 0m);
        // 실행: 재정산
        decimal amount = economy.Settle(dex, values, packs, 0m);
        // 확인: 중복 지급 없음
        Assert.That((amount, economy.Money, economy.TotalSales), Is.EqualTo((0m, 2m, 1m)));
    }

    [Test]
    public void 정산으로_해금액에_닿으면_다음_팩을_살_수_있다()
    {
        // 준비: 다음 팩 잠김
        var economy = new Economy(1m, new[] { new PackPrice(1m, null), new PackPrice(2m, 9.13m) });
        var dex = Basket("A");
        bool before = economy.IsUnlocked(1);
        // 실행: 정산 후 구매
        economy.Settle(dex, new Dictionary<string, decimal> { ["A"] = 9.13m }, new[] { Cards("A"), Cards("A") }, 0m);
        bool bought = economy.TryBuy(1);
        // 확인: 판매액으로 해금
        Assert.That((before, bought, economy.Money, economy.TotalSales), Is.EqualTo((false, true, 8.13m, 9.13m)));
    }

    [Test]
    public void 가격_누락은_정산_상태를_바꾸지_않는다()
    {
        // 준비: 바구니 A와 가격 없음
        var economy = Create();
        var dex = Basket("A");
        // 실행: 실패 수집
        var error = Assert.Catch(() => economy.Settle(dex, new Dictionary<string, decimal>(), new[] { Cards("A") }, 0m));
        // 확인: 상태 보존
        Assert.That((error.GetType(), economy.Money, economy.TotalSales, dex.SellBasket.Count), Is.EqualTo((typeof(ArgumentException), 1m, 0m, 1)));
    }

    [Test]
    public void 음수_가격은_정산_상태를_바꾸지_않는다()
    {
        // 준비: 잘못된 가격
        var economy = Create();
        var dex = Basket("A");
        // 실행: 실패 수집
        var error = Assert.Catch(() => economy.Settle(dex, new Dictionary<string, decimal> { ["A"] = -1m }, new[] { Cards("A") }, 0m));
        // 확인: 상태 보존
        Assert.That((error.GetType(), economy.Money, economy.TotalSales, dex.SellBasket.Count), Is.EqualTo((typeof(ArgumentOutOfRangeException), 1m, 0m, 1)));
    }

    [Test]
    public void null_도감은_예외이다()
    {
        // 준비: 유효한 경제 상태
        var economy = Create();
        // 실행 및 확인: 도감 없음 거부
        Assert.Throws<ArgumentNullException>(() => economy.Settle(null, new Dictionary<string, decimal>(), new[] { Cards("A") }, 0m));
    }

    [Test]
    public void null_카드_가격은_예외이다()
    {
        // 준비: 유효한 경제 상태
        var economy = Create();
        // 실행 및 확인: 가격 사전 없음 거부
        Assert.Throws<ArgumentNullException>(() => economy.Settle(new Dex(), null, new[] { Cards("A") }, 0m));
    }

    [Test]
    public void null_팩_목록은_예외이다()
    {
        // 준비: 유효한 경제 상태
        var economy = Create();
        // 실행 및 확인: 수록 목록 없음 거부
        Assert.Throws<ArgumentNullException>(() => economy.Settle(new Dex(), new Dictionary<string, decimal>(), null, 0m));
    }

    [Test]
    public void 팩_목록과_가격표_수가_다르면_예외이다()
    {
        // 준비: 가격표 1개
        var economy = Create();
        // 실행 및 확인: 팩 수 불일치 거부
        Assert.Throws<ArgumentException>(() => economy.Settle(new Dex(), new Dictionary<string, decimal>(), Array.Empty<PackCardList>(), 0m));
    }

    [Test]
    public void 음수_완성_보너스는_예외이다()
    {
        // 준비: 유효한 경제 상태
        var economy = Create();
        // 실행 및 확인: 음수 비율 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => economy.Settle(new Dex(), new Dictionary<string, decimal>(), new[] { Cards("A") }, -0.1m));
    }

    [Test]
    public void 음수_등록_보너스는_예외이다()
    {
        // 준비: 유효한 경제 상태
        var economy = Create();
        // 실행 및 확인: 음수 금액 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => economy.AddRegistrationBonus(-0.1m));
    }

    [Test]
    public void 정산_범위_초과도_상태를_바꾸지_않는다()
    {
        // 준비: 최대 잔액
        var economy = Create(decimal.MaxValue);
        var dex = Basket("A");
        // 실행: 더하면 넘치는 정산
        var error = Assert.Catch(() => economy.Settle(dex, new Dictionary<string, decimal> { ["A"] = 1m }, new[] { Cards("A") }, 0m));
        // 확인: 돈과 바구니 보존
        Assert.That((error.GetType(), economy.Money, economy.TotalSales, dex.SellBasket.Count), Is.EqualTo((typeof(OverflowException), decimal.MaxValue, 0m, 1)));
    }

    [Test]
    public void 정산은_도감과_히트_선택_대기를_지우지_않는다()
    {
        // 준비: 중복 A와 대기 H
        var economy = Create();
        var dex = Basket("A");
        Receive(dex, "H", true);
        // 실행: 바구니만 정산
        economy.Settle(dex, new Dictionary<string, decimal> { ["A"] = 1m }, new[] { Cards("A", "H") }, 0m);
        // 확인: 바구니 외 상태 유지
        Assert.That((dex.SellBasket.Count, dex.IsRegistered("A"), dex.IsRegistered("H"), dex.PendingHit?.Card.Id), Is.EqualTo((0, true, true, "H")));
    }
}
