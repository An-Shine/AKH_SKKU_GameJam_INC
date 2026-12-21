using System;
using System.Linq;
using NUnit.Framework;

// 히트 자동 등록과 선택 완료 상태 검증
public class DexHitTests
{
    private static OpenedCard Hit(string id = "H")
    {
        return new OpenedCard(new CardCandidate(id, true), 5, true);
    }

    [Test]
    public void 신규_히트는_보너스_없이_등록과_선택_대기이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: 히트 수신
        decimal bonus = dex.Receive(0, Hit(), 10m, 0.5m);
        // 확인: 등록과 대기 및 보너스
        Assert.That((dex.IsRegistered("H"), bonus, dex.PendingHit?.Card.Id, dex.SellBasket.Count), Is.EqualTo((true, 0m, "H", 0)));
    }

    [Test]
    public void 보관하면_해당_팩만_증가하고_대기가_끝난다()
    {
        // 준비: 팩 0 히트
        var dex = new Dex();
        dex.Receive(0, Hit(), 10m, 0.5m);
        // 실행: 보관
        bool resolved = dex.TryResolveHit(true);
        // 확인: 팩별 수와 대기 해제
        Assert.That((resolved, dex.PendingHit.HasValue, dex.PendingHitPackIndex.HasValue, dex.KeptCount(0), dex.KeptCount(1), dex.SellBasket.Count), Is.EqualTo((true, false, false, 1, 0, 0)));
    }

    [Test]
    public void 같은_히트를_두번_보관하면_2장이고_등록은_1종이다()
    {
        // 준비: 한 장 보관
        var dex = new Dex();
        dex.Receive(0, Hit(), 10m, 0.5m);
        dex.TryResolveHit(true);
        // 실행: 같은 히트 보관
        dex.Receive(0, Hit(), 10m, 0.5m);
        dex.TryResolveHit(true);
        // 확인: 장수와 종류 구별
        Assert.That((dex.KeptCount(0), dex.RegisteredIds.Count), Is.EqualTo((2, 1)));
    }

    [Test]
    public void 판매하면_바구니에_넣고_등록은_남는다()
    {
        // 준비: 히트 대기
        var dex = new Dex();
        dex.Receive(0, Hit(), 10m, 0.5m);
        // 실행: 판매 선택
        bool resolved = dex.TryResolveHit(false);
        // 확인: 판매와 도감 유지
        Assert.That((resolved, dex.IsRegistered("H"), dex.SellBasket.Count, dex.SellBasket[0].Card.Id, dex.KeptCount(0), dex.PendingHit.HasValue), Is.EqualTo((true, true, 1, "H", 0, false)));
    }

    [Test]
    public void 보관_후_재선택은_false이고_상태가_같다()
    {
        // 준비: 보관 완료
        var dex = new Dex();
        dex.Receive(0, Hit(), 10m, 0.5m);
        dex.TryResolveHit(true);
        // 실행: 다시 보관과 판매
        var result = (dex.TryResolveHit(true), dex.TryResolveHit(false));
        // 확인: 중복 입력 차단
        Assert.That((result, dex.KeptCount(0), dex.SellBasket.Count), Is.EqualTo(((false, false), 1, 0)));
    }

    [Test]
    public void 판매_후_재선택은_false이고_상태가_같다()
    {
        // 준비: 판매 완료
        var dex = new Dex();
        dex.Receive(0, Hit(), 10m, 0.5m);
        dex.TryResolveHit(false);
        // 실행: 재선택
        var result = (dex.TryResolveHit(false), dex.TryResolveHit(true));
        // 확인: 중복 입력 차단
        Assert.That((result, dex.KeptCount(0), dex.SellBasket.Count), Is.EqualTo(((false, false), 0, 1)));
    }

    [Test]
    public void 대기가_없으면_선택_false이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: 대기 없이 선택
        bool resolved = dex.TryResolveHit(true);
        // 확인: 변화 없음
        Assert.That((resolved, dex.PendingHit.HasValue, dex.KeptCount(0), dex.SellBasket.Count), Is.EqualTo((false, false, 0, 0)));
    }

    [Test]
    public void 중복_히트도_보너스_없이_선택을_기다린다()
    {
        // 준비: 동일 ID 일반 카드 등록
        var dex = new Dex();
        dex.Receive(0, new OpenedCard(new CardCandidate("H", true), 5, false), 10m, 0.5m);
        // 실행: 히트 수신
        decimal bonus = dex.Receive(1, Hit(), 10m, 0.5m);
        // 확인: 자동 판매 없이 대기
        Assert.That((bonus, dex.PendingHit?.Card.Id, dex.RegisteredIds.Count, dex.SellBasket.Count), Is.EqualTo((0m, "H", 1, 0)));
    }

    [Test]
    public void 팩마다_보관_수가_별도로_누적된다()
    {
        // 준비: 팩 0 한 장 보관
        var dex = new Dex();
        dex.Receive(0, Hit(), 10m, 0.5m);
        dex.TryResolveHit(true);
        // 실행: 팩 1 두 장 보관
        dex.Receive(1, Hit(), 10m, 0.5m);
        dex.TryResolveHit(true);
        dex.Receive(1, Hit(), 10m, 0.5m);
        dex.TryResolveHit(true);
        // 확인: 팩별 장수
        Assert.That((dex.KeptCount(0), dex.KeptCount(1), dex.KeptCount(2)), Is.EqualTo((1, 2, 0)));
    }

    [Test]
    public void 대기_히트의_출처_팩이_유지된다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: 팩 4의 히트
        dex.Receive(4, Hit(), 10m, 0.5m);
        // 확인: 대기 출처
        Assert.That(dex.PendingHitPackIndex, Is.EqualTo(4));
    }

    [Test]
    public void 히트_판매는_기존_바구니_뒤에_누적된다()
    {
        // 준비: 일반 중복 A
        var dex = new Dex();
        var normal = new OpenedCard(new CardCandidate("A", true), 1, false);
        dex.Receive(0, normal, 0.1m, 0.5m);
        dex.Receive(0, normal, 0.1m, 0.5m);
        // 실행: 히트 판매
        dex.Receive(0, Hit(), 10m, 0.5m);
        dex.TryResolveHit(false);
        // 확인: 기존 카드 보존
        Assert.That(dex.SellBasket.Select(card => card.Card.Id), Is.EqualTo(new[] { "A", "H" }));
    }

    [Test]
    public void 대기_중_일반_수신은_거부하고_상태를_유지한다()
    {
        // 준비: 히트 대기
        var dex = new Dex();
        dex.Receive(0, Hit(), 10m, 0.5m);
        // 실행: 다른 일반 카드 수신
        var error = Assert.Catch(() => dex.Receive(1, new OpenedCard(new CardCandidate("A", true), 1, false), 0.1m, 0.5m));
        // 확인: 등록과 대기 유지
        Assert.That((error.GetType(), dex.IsRegistered("A"), dex.PendingHit?.Card.Id, dex.PendingHitPackIndex, dex.RegisteredIds.Count, dex.SellBasket.Count), Is.EqualTo((typeof(InvalidOperationException), false, "H", (int?)0, 1, 0)));
    }

    [Test]
    public void 대기_중_다른_히트는_원래_히트를_덮어쓰지_못한다()
    {
        // 준비: 원래 히트 대기
        var dex = new Dex();
        dex.Receive(0, Hit(), 10m, 0.5m);
        // 실행: 다른 히트 수신
        var error = Assert.Catch(() => dex.Receive(1, Hit("H2"), 10m, 0.5m));
        // 확인: 원래 카드 유지
        Assert.That((error.GetType(), dex.IsRegistered("H2"), dex.PendingHit?.Card.Id, dex.PendingHitPackIndex), Is.EqualTo((typeof(InvalidOperationException), false, "H", (int?)0)));
    }

    [Test]
    public void 음수_팩_보관수_조회는_예외이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행 및 확인: 잘못된 인덱스 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => dex.KeptCount(-1));
    }

    [Test]
    public void 보관_1장은_기본_3퍼센트를_4퍼센트로_올린다()
    {
        // 준비: 첫 히트 보관
        var dex = new Dex();
        dex.Receive(0, Hit(), 10m, 0.5m);
        dex.TryResolveHit(true);
        // 실행: 기존 확률 규칙 연결
        decimal chance = PackHitChance.Current(0.03m, dex.KeptCount(0), 0.01m, 0m);
        // 확인: 첫 보관부터 가중치 적용
        Assert.That(chance, Is.EqualTo(0.04m));
    }
}
