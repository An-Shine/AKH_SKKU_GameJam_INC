using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 등록할 수 있는 카드 판정과 판매 바구니 누적 검증
public class DexTests
{
    private static OpenedCard Card(string id = "A", int grade = 1, bool hit = false)
    {
        return new OpenedCard(new CardCandidate(id, true), grade, hit);
    }

    // 1등급 A·B·C 가운데 2칸, 5등급 H·J 가운데 1칸
    private static PackCardList Pack()
    {
        var cards = new Dictionary<int, IReadOnlyList<CardCandidate>>
        {
            [1] = new[] { "A", "B", "C" }.Select(id => new CardCandidate(id, true)).ToArray(),
            [5] = new[] { "H", "J" }.Select(id => new CardCandidate(id, true)).ToArray()
        };
        return PackCardList.Restore(cards, new Dictionary<int, int> { [1] = 2, [5] = 1 });
    }

    [Test]
    public void 등록하면_도감에만_들어간다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: A 등록
        dex.Register(Pack(), Card());
        // 확인: 바구니는 그대로
        Assert.That((dex.IsRegistered("A"), dex.SellBasket.Count), Is.EqualTo((true, 0)));
    }

    [Test]
    public void 바구니에_넣은_카드는_등록되지_않고_넣은_순서로_쌓인다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: 일반 두 장과 히트 한 장
        dex.AddToSellBasket(Card());
        dex.AddToSellBasket(Card("H", 5, true));
        dex.AddToSellBasket(Card());
        // 확인: 순서와 미등록
        Assert.That((string.Join(",", dex.SellBasket.Select(card => card.Card.Id)), dex.RegisteredIds.Count), Is.EqualTo(("A,H,A", 0)));
    }

    [Test]
    public void 이미_등록한_카드는_다시_등록할_수_없다()
    {
        // 준비: 칸이 하나 남은 1등급에 A 등록
        var dex = new Dex();
        dex.Register(Pack(), Card());
        // 실행: 같은 카드 다시 등록
        bool canRegister = dex.CanRegister(Pack(), Card());
        Assert.Throws<InvalidOperationException>(() => dex.Register(Pack(), Card()));
        // 확인: 한 종류 유지
        Assert.That((canRegister, dex.RegisteredIds.Count), Is.EqualTo((false, 1)));
    }

    [Test]
    public void 그_등급_칸을_모두_채우면_새_카드도_등록할_수_없다()
    {
        // 준비: 1등급 두 칸에 A와 B 등록
        var dex = new Dex();
        dex.Register(Pack(), Card());
        bool before = dex.CanRegister(Pack(), Card("C"));
        dex.Register(Pack(), Card("B"));
        // 실행: 남은 C 등록
        bool after = dex.CanRegister(Pack(), Card("C"));
        Assert.Throws<InvalidOperationException>(() => dex.Register(Pack(), Card("C")));
        // 확인: 칸이 찬 뒤에만 거부
        Assert.That((before, after, dex.IsRegistered("C")), Is.EqualTo((true, false, false)));
    }

    [Test]
    public void 한_등급이_가득해도_다른_등급은_등록할_수_있다()
    {
        // 준비: 1등급 두 칸 채움
        var dex = new Dex();
        dex.Register(Pack(), Card());
        dex.Register(Pack(), Card("B"));
        // 실행: 5등급 히트 등록
        dex.Register(Pack(), Card("J", 5, true));
        // 확인: 등급마다 따로 셈
        Assert.That((dex.RegisteredCount(Pack(), 1), dex.RegisteredCount(Pack(), 5), dex.RegisteredCount(Pack(), 8)), Is.EqualTo((2, 1, 0)));
    }

    [Test]
    public void 정산해_비워도_등록은_남는다()
    {
        // 준비: 등록 A와 바구니 A
        var dex = new Dex();
        dex.Register(Pack(), Card());
        dex.AddToSellBasket(Card());
        // 실행: 바구니 비우기
        dex.ClearSellBasket();
        // 확인: 등록 유지
        Assert.That((dex.IsRegistered("A"), dex.SellBasket.Count), Is.EqualTo((true, 0)));
    }

    [Test]
    public void 빈_ID_조회는_false이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: null과 빈 ID 조회
        var result = (dex.IsRegistered(null), dex.IsRegistered(""));
        // 확인: 미등록 결과
        Assert.That(result, Is.EqualTo((false, false)));
    }

    [Test]
    public void ID_없는_카드는_바구니에_넣을_수_없다()
    {
        Assert.Throws<ArgumentException>(() => new Dex().AddToSellBasket(default));
    }

    [Test]
    public void 수록_목록이_null이면_예외이다()
    {
        Assert.Throws<ArgumentNullException>(() => new Dex().Register(null, Card()));
    }

    [Test]
    public void 공개_ID_목록은_내부_등록을_바꾸지_못한다()
    {
        // 준비: A 등록 후 공개 목록 참조
        var dex = new Dex();
        dex.Register(Pack(), Card());

        // 실행: 수정 가능한 사본이면 변경 시도
        if (dex.RegisteredIds is ICollection<string> ids && !ids.IsReadOnly)
        {
            ids.Clear();
        }

        // 확인: 내부 A 유지
        Assert.That(dex.IsRegistered("A"), Is.True);
    }

    [Test]
    public void 공개_바구니는_읽기_전용이다()
    {
        // 준비: 바구니 A
        var dex = new Dex();
        dex.AddToSellBasket(Card());
        // 실행: 공개 목록의 수정 가능성 조회
        bool writable = dex.SellBasket is ICollection<OpenedCard> basket && !basket.IsReadOnly;
        // 확인: 바구니 직접 수정 차단
        Assert.That(writable, Is.False);
    }
}
