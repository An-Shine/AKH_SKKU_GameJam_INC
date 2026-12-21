using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 수록 카드의 전역 등록 여부로 팩 완성 판정 검증
public class DexCompletionTests
{
    private sealed class ZeroRandom : IRandomSource
    {
        public int Next(int exclusiveMax)
        {
            return 0;
        }
    }

    private static PackCardList List(params (string Id, int Grade)[] cards)
    {
        // 등급별 후보를 전부 수록하는 테스트 목록 준비
        var pool = cards.GroupBy(card => card.Grade).ToDictionary(
            group => group.Key,
            group => (IReadOnlyList<CardCandidate>)group.Select(card => new CardCandidate(card.Id, true)).ToArray());
        var counts = pool.ToDictionary(pair => pair.Key, pair => pair.Value.Count);
        return PackCardList.Draw(new PackSpec(counts), pool, new ZeroRandom());
    }

    private static void Receive(Dex dex, string id, int grade = 1, bool hit = false, int packIndex = 0)
    {
        // 지정 카드 한 장의 등록 처리
        dex.Receive(packIndex, new OpenedCard(new CardCandidate(id, true), grade, hit), 1m, 0.5m);
    }

    [Test]
    public void 수록_2종_중_1종만_등록하면_미완성이다()
    {
        // 준비: A만 등록
        var dex = new Dex();
        Receive(dex, "A");
        var cards = List(("A", 1), ("B", 2));
        // 실행: 완성 판정
        bool complete = dex.IsPackComplete(cards);
        // 확인: B 미등록
        Assert.That(complete, Is.False);
    }

    [Test]
    public void 수록_2종을_모두_등록하면_완성이다()
    {
        // 준비: A와 B 등록
        var dex = new Dex();
        Receive(dex, "A");
        Receive(dex, "B", 2);
        var cards = List(("A", 1), ("B", 2));
        // 실행: 완성 판정
        bool complete = dex.IsPackComplete(cards);
        // 확인: 전부 등록
        Assert.That(complete, Is.True);
    }

    [Test]
    public void 다른_팩에서_얻은_카드도_완성에_포함한다()
    {
        // 준비: 팩 1에서 A와 B 등록
        var dex = new Dex();
        Receive(dex, "A", packIndex: 1);
        Receive(dex, "B", 2, packIndex: 1);
        var cards = List(("A", 1), ("B", 2));
        // 실행: 팩 0 수록 목록 판정
        bool complete = dex.IsPackComplete(cards);
        // 확인: 전역 도감 적용
        Assert.That(complete, Is.True);
    }

    [Test]
    public void 히트를_판매해도_팩_완성은_남는다()
    {
        // 준비: 일반 A와 히트 H
        var dex = new Dex();
        Receive(dex, "A");
        Receive(dex, "H", 5, true);
        var cards = List(("A", 1), ("H", 5));
        // 실행: 히트 판매 후 완성 판정
        dex.TryResolveHit(false);
        bool complete = dex.IsPackComplete(cards);
        // 확인: 판매 후에도 등록 유지
        Assert.That((complete, dex.SellBasket[0].Card.Id), Is.EqualTo((true, "H")));
    }

    [Test]
    public void 단일_카드는_등록한_순간_완성으로_바뀐다()
    {
        // 준비: 등록 전 단일 카드 팩
        var dex = new Dex();
        var cards = List(("A", 1));
        bool before = dex.IsPackComplete(cards);
        // 실행: 등록 후 재판정
        Receive(dex, "A");
        bool after = dex.IsPackComplete(cards);
        // 확인: 미완성에서 완성 전환
        Assert.That((before, after), Is.EqualTo((false, true)));
    }

    [Test]
    public void 히트_선택_대기_중에도_완성이다()
    {
        // 준비: 히트만 수록한 팩
        var dex = new Dex();
        var cards = List(("H", 5));
        // 실행: 히트 수신 후 선택 전 완성 판정
        Receive(dex, "H", 5, true);
        bool complete = dex.IsPackComplete(cards);
        // 확인: 즉시 등록에 따른 완성
        Assert.That((complete, dex.PendingHit.HasValue), Is.EqualTo((true, true)));
    }

    [Test]
    public void 반복_완성_조회는_상태를_바꾸지_않는다()
    {
        // 준비: 중복 A 바구니 1장
        var dex = new Dex();
        Receive(dex, "A");
        Receive(dex, "A");
        var cards = List(("A", 1));
        // 실행: 두 번 판정
        var result = (dex.IsPackComplete(cards), dex.IsPackComplete(cards));
        // 확인: 멱등 조회
        Assert.That((result, dex.RegisteredIds.Count, dex.SellBasket.Count), Is.EqualTo(((true, true), 1, 1)));
    }

    [Test]
    public void 겹치는_두_팩의_완성을_따로_판정한다()
    {
        // 준비: A와 B 등록, C 미등록
        var dex = new Dex();
        Receive(dex, "A");
        Receive(dex, "B", 2);
        var first = List(("A", 1), ("B", 2));
        var second = List(("B", 2), ("C", 3));
        // 실행: 두 팩 판정
        var result = (dex.IsPackComplete(first), dex.IsPackComplete(second));
        // 확인: 수록 목록에 따른 결과
        Assert.That(result, Is.EqualTo((true, false)));
    }

    [Test]
    public void null_목록은_예외이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행 및 확인: 목록 없음 거부
        Assert.Throws<ArgumentNullException>(() => dex.IsPackComplete(null));
    }

    [Test]
    public void 카드_없는_목록은_예외이다()
    {
        // 준비: 수록 카드 없음
        var dex = new Dex();
        var cards = List();
        // 실행 및 확인: 빈 팩 거부
        Assert.Throws<ArgumentException>(() => dex.IsPackComplete(cards));
    }

    [Test]
    public void 등급_8도_등록해야_완성이다()
    {
        // 준비: 등급 1만 등록
        var dex = new Dex();
        Receive(dex, "A");
        var cards = List(("A", 1), ("S", 8));
        bool before = dex.IsPackComplete(cards);
        // 실행: 등급 8 등록 후 재판정
        Receive(dex, "S", 8, true);
        dex.TryResolveHit(true);
        bool after = dex.IsPackComplete(cards);
        // 확인: 마지막 등급 포함
        Assert.That((before, after), Is.EqualTo((false, true)));
    }
}
