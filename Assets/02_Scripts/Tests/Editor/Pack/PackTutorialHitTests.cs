using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 튜토리얼 히트 확정과 외부 사용 플래그 연계 테스트
public class PackTutorialHitTests
{
    // 히트 판정 실패와 카드 첫 인덱스를 반환하는 가짜 난수
    private sealed class MissRandom : IRandomSource
    {
        public int Next(int maxExclusive)
        {
            return maxExclusive == PackOpener.HitRollResolution ? 9999 : 0;
        }
    }

    private static PackSlots EpicSlots()
    {
        return new PackSlots(new[] { 2, 2, 3, 3 }, 4, 6, 0.03m);
    }

    private static PackCardList Cards(int missingGrade = 0)
    {
        // 각 등급 한 장으로 수록 목록 준비
        var counts = Enumerable.Range(1, 6).ToDictionary(g => g, g => 1);
        var pool = counts.Keys.Where(g => g != missingGrade).ToDictionary(g => g,
            g => (IReadOnlyList<CardCandidate>)new[] { new CardCandidate($"g{g}", true) });
        return PackCardList.Draw(new PackSpec(counts), pool, new MissRandom());
    }

    [Test]
    public void 에픽_미사용이면_다섯번째가_6등급_히트다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉
        var opened = PackOpener.Open(slots, cards, 0.03m, new MissRandom(), 2, 2, false, out var consumed);

        // 확인: 결과 또는 입력 예외
        Assert.That((opened[4].Grade, opened[4].IsHit, cards.CardsOf(6).Contains(opened[4].Card)), Is.EqualTo((6, true, true)));
    }

    [Test]
    public void 에픽_미사용이면_확정을_썼다고_알린다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉
        PackOpener.Open(slots, cards, 0.03m, new MissRandom(), 2, 2, false, out var consumed);

        // 확인: 결과 또는 입력 예외
        Assert.That(consumed, Is.EqualTo(true));
    }

    [Test]
    public void 에픽_사용함이면_다섯번째가_4등급이다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉
        var opened = PackOpener.Open(slots, cards, 0.03m, new MissRandom(), 2, 2, true, out var consumed);

        // 확인: 결과 또는 입력 예외
        Assert.That((opened[4].Grade, opened[4].IsHit, consumed), Is.EqualTo((4, false, false)));
    }

    [Test]
    public void 레어_미사용이면_평소_등급이고_확정을_쓰지_않는다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = new PackSlots(new[] { 1, 1, 1, 2 }, 3, 5, 0.03m);
        var cards = Cards();

        // 실행: 튜토리얼 개봉
        var opened = PackOpener.Open(slots, cards, 0.03m, new MissRandom(), 1, 2, false, out var consumed);

        // 확인: 결과 또는 입력 예외
        Assert.That((opened[4].Grade, opened[4].IsHit, consumed), Is.EqualTo((3, false, false)));
    }

    [Test]
    public void 대상_순서가_5이면_5번째_팩에서도_확정이다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉
        var opened = PackOpener.Open(slots, cards, 0.03m, new MissRandom(), 5, 5, false, out var consumed);

        // 확인: 결과 또는 입력 예외
        Assert.That((opened[4].Grade, consumed), Is.EqualTo((6, true)));
    }

    [Test]
    public void 확정을_썼어도_자연_히트는_유지한다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉
        var opened = PackOpener.Open(slots, cards, 1m, new MissRandom(), 2, 2, true, out var consumed);

        // 확인: 결과 또는 입력 예외
        Assert.That((opened[4].IsHit, consumed), Is.EqualTo((true, false)));
    }

    [Test]
    public void 확정이면_확률_0에서도_히트다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉
        var opened = PackOpener.Open(slots, cards, 0m, new MissRandom(), 2, 2, false, out var consumed);

        // 확인: 결과 또는 입력 예외
        Assert.That(opened[4].IsHit, Is.EqualTo(true));
    }

    [Test]
    public void 소비를_다음_호출에_넘기면_재확정하지_않는다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉
        PackOpener.Open(slots, cards, 0.03m, new MissRandom(), 2, 2, false, out var consumed);
        var opened = PackOpener.Open(slots, cards, 0.03m, new MissRandom(), 2, 2, consumed, out var consumedAgain);

        // 확인: 결과 또는 입력 예외
        Assert.That((opened[4].Grade, consumedAgain), Is.EqualTo((4, false)));
    }

    [Test]
    public void 확정해도_앞_네장과_다섯장_구성을_유지한다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉
        var opened = PackOpener.Open(slots, cards, 0.03m, new MissRandom(), 2, 2, false, out var consumed);

        // 확인: 결과 또는 입력 예외
        Assert.That(opened.Select(c => (c.Grade, c.IsHit)), Is.EqualTo(new[] { (2, false), (2, false), (3, false), (3, false), (6, true) }));
    }

    [Test]
    public void slots가_null이면_거부한다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉


        // 확인: 결과 또는 입력 예외
        Assert.Throws<ArgumentNullException>(() => PackOpener.Open(null, cards, 0.03m, new MissRandom(), 2, 2, false, out _));
    }

    [Test]
    public void cards가_null이면_거부한다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉


        // 확인: 결과 또는 입력 예외
        Assert.Throws<ArgumentNullException>(() => PackOpener.Open(slots, null, 0.03m, new MissRandom(), 2, 2, false, out _));
    }

    [Test]
    public void random이_null이면_거부한다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉


        // 확인: 결과 또는 입력 예외
        Assert.Throws<ArgumentNullException>(() => PackOpener.Open(slots, cards, 0.03m, null, 2, 2, false, out _));
    }

    [Test]
    public void 확률이_음수이면_거부한다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉


        // 확인: 결과 또는 입력 예외
        Assert.Throws<ArgumentOutOfRangeException>(() => PackOpener.Open(slots, cards, -0.01m, new MissRandom(), 2, 2, false, out _));
    }

    [Test]
    public void 확률이_1초과이면_거부한다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards();

        // 실행: 튜토리얼 개봉


        // 확인: 결과 또는 입력 예외
        Assert.Throws<ArgumentOutOfRangeException>(() => PackOpener.Open(slots, cards, 1.01m, new MissRandom(), 2, 2, false, out _));
    }

    [Test]
    public void 히트_수록이_없으면_확정_개봉도_거부한다()
    {
        // 준비: 슬롯과 수록 목록
        var slots = EpicSlots();
        var cards = Cards(6);

        // 실행: 튜토리얼 개봉


        // 확인: 결과 또는 입력 예외
        Assert.Throws<ArgumentException>(() => PackOpener.Open(slots, cards, 0.03m, new MissRandom(), 2, 2, false, out _));
    }
}
