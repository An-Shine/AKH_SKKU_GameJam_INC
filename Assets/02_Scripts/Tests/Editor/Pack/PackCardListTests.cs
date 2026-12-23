using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 팩 하나의 수록 목록을 뽑는 PackCardList와 PackSpec 테스트
public class PackCardListTests
{
    private static readonly int[] RareGrades = { 1, 2, 3, 5 };

    // 정한 숫자를 차례로 돌려주는 가짜 난수 (끝나면 처음부터 다시)
    private sealed class SequenceRandom : IRandomSource
    {
        private readonly int[] _values;
        private int _index;

        public SequenceRandom(params int[] values)
        {
            _values = values;
        }

        public int Next(int maxExclusive)
        {
            // 다음 숫자를 범위 안으로 맞춰 돌려주기
            var value = _values[_index % _values.Length] % maxExclusive;
            _index++;
            return value;
        }
    }

    // 기획서 3.3 레어 팩 구성 (1등급 8, 2등급 5, 3등급 3, 5등급 2)
    private static PackSpec CreateRareSpec()
    {
        return new PackSpec(new Dictionary<int, int> { { 1, 8 }, { 2, 5 }, { 3, 3 }, { 5, 2 } });
    }

    // 등급마다 ID가 g{등급}-c0, g{등급}-c1…이고 모두 이미지가 있는 후보 count장
    private static List<CardCandidate> CreateCandidates(int grade, int count)
    {
        return Enumerable.Range(0, count).Select(i => new CardCandidate($"g{grade}-c{i}", true)).ToList();
    }

    // 1·2·3·5등급 후보가 10장씩인 카드풀
    private static Dictionary<int, IReadOnlyList<CardCandidate>> CreateRarePool()
    {
        return RareGrades.ToDictionary(grade => grade, grade => (IReadOnlyList<CardCandidate>)CreateCandidates(grade, 10));
    }

    [Test]
    public void 레어_팩_구성과_후보_10장씩인_카드풀이면_등급별_장_수가_8_5_3_2다()
    {
        // 준비: 레어 팩 구성, 1·2·3·5등급 후보 10장씩, 늘 0을 주는 난수
        var spec = CreateRareSpec();
        var pool = CreateRarePool();
        var random = new SequenceRandom(0);

        // 실행: 수록 목록 뽑기
        var list = PackCardList.Draw(spec, pool, random);

        // 확인: 1·2·3·5등급 장 수가 차례로 8, 5, 3, 2
        Assert.That(RareGrades.Select(grade => list.CardsOf(grade).Count).ToArray(), Is.EqualTo(new[] { 8, 5, 3, 2 }));
    }

    [Test]
    public void 레어_팩_수록_목록은_등급마다_ID가_서로_다르다()
    {
        // 준비: 레어 팩 구성, 1·2·3·5등급 후보 10장씩, 늘 0을 주는 난수
        var spec = CreateRareSpec();
        var pool = CreateRarePool();
        var random = new SequenceRandom(0);

        // 실행: 수록 목록 뽑기
        var list = PackCardList.Draw(spec, pool, random);

        // 확인: 등급마다 서로 다른 ID 수가 장 수와 같음 (8, 5, 3, 2)
        Assert.That(RareGrades.Select(grade => list.CardsOf(grade).Select(c => c.Id).Distinct().Count()).ToArray(), Is.EqualTo(new[] { 8, 5, 3, 2 }));
    }

    [Test]
    public void 레어_팩_수록_목록의_카드는_모두_카드풀_그_등급_후보다()
    {
        // 준비: 레어 팩 구성, 1·2·3·5등급 후보 10장씩, 늘 0을 주는 난수
        var spec = CreateRareSpec();
        var pool = CreateRarePool();
        var random = new SequenceRandom(0);

        // 실행: 수록 목록 뽑기
        var list = PackCardList.Draw(spec, pool, random);

        // 확인: 등급마다 카드풀 그 등급 후보 ID가 아닌 카드가 0장
        var strangers = RareGrades.Sum(grade => list.CardsOf(grade).Count(card => pool[grade].All(candidate => candidate.Id != card.Id)));
        Assert.That(strangers, Is.EqualTo(0));
    }

    [Test]
    public void 같은_숫자를_주는_난수로_같은_구성과_카드풀을_뽑으면_결과가_같다()
    {
        // 준비: 레어 팩 구성, 1·2·3·5등급 후보 10장씩, 같은 숫자 목록을 주는 난수 두 개
        var spec = CreateRareSpec();
        var pool = CreateRarePool();
        var randomA = new SequenceRandom(3, 7, 1, 4, 9, 2, 8);
        var randomB = new SequenceRandom(3, 7, 1, 4, 9, 2, 8);

        // 실행: 두 번 뽑기
        var listA = PackCardList.Draw(spec, pool, randomA);
        var listB = PackCardList.Draw(spec, pool, randomB);

        // 확인: 1·2·3·5등급마다 ID 목록이 같음
        var idsA = RareGrades.SelectMany(grade => listA.CardsOf(grade).Select(c => c.Id)).ToArray();
        var idsB = RareGrades.SelectMany(grade => listB.CardsOf(grade).Select(c => c.Id)).ToArray();
        Assert.That(idsA, Is.EqualTo(idsB));
    }

    [Test]
    public void 등급_5_후보가_1장뿐이면_5등급_수록_목록은_그_1장이다()
    {
        // 준비: 레어 팩 구성, 5등급 후보 g5-c0 1장뿐
        var spec = CreateRareSpec();
        var pool = CreateRarePool();
        pool[5] = CreateCandidates(5, 1);
        var random = new SequenceRandom(0);

        // 실행: 수록 목록 뽑기
        var list = PackCardList.Draw(spec, pool, random);

        // 확인: 5등급은 g5-c0 한 장
        Assert.That(list.CardsOf(5).Select(c => c.Id).ToArray(), Is.EqualTo(new[] { "g5-c0" }));
    }

    [Test]
    public void 레어_팩이_수록하지_않는_4등급이면_빈_목록이다()
    {
        // 준비: 레어 팩 수록 목록
        var list = PackCardList.Draw(CreateRareSpec(), CreateRarePool(), new SequenceRandom(0));

        // 실행: 4등급 수록 카드 읽기
        var cards = list.CardsOf(4);

        // 확인: 0장
        Assert.That(cards.Count, Is.EqualTo(0));
    }

    [Test]
    public void 카드풀에_5등급_키가_없으면_5등급_수록_목록은_빈_목록이다()
    {
        // 준비: 레어 팩 구성, 5등급 키를 뺀 카드풀
        var spec = CreateRareSpec();
        var pool = CreateRarePool();
        pool.Remove(5);
        var random = new SequenceRandom(0);

        // 실행: 수록 목록 뽑기
        var list = PackCardList.Draw(spec, pool, random);

        // 확인: 5등급 0장
        Assert.That(list.CardsOf(5).Count, Is.EqualTo(0));
    }

    [Test]
    public void spec이_null이면_ArgumentNullException이다()
    {
        // 준비: 카드풀과 난수
        var pool = CreateRarePool();
        var random = new SequenceRandom(0);

        // 실행과 확인: spec 없이 뽑으면 ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => PackCardList.Draw(null, pool, random));
    }

    [Test]
    public void cardPoolByGrade가_null이면_ArgumentNullException이다()
    {
        // 준비: 레어 팩 구성과 난수
        var spec = CreateRareSpec();
        var random = new SequenceRandom(0);

        // 실행과 확인: 카드풀 없이 뽑으면 ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => PackCardList.Draw(spec, null, random));
    }

    [Test]
    public void random이_null이면_ArgumentNullException이다()
    {
        // 준비: 레어 팩 구성과 카드풀
        var spec = CreateRareSpec();
        var pool = CreateRarePool();

        // 실행과 확인: 난수 없이 뽑으면 ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => PackCardList.Draw(spec, pool, null));
    }

    [Test]
    public void 카드풀의_1등급_후보_목록이_null이면_ArgumentException이다()
    {
        // 준비: 레어 팩 구성, 1등급 후보 목록이 null인 카드풀
        var spec = CreateRareSpec();
        var pool = CreateRarePool();
        pool[1] = null;
        var random = new SequenceRandom(0);

        // 실행과 확인: 뽑으면 ArgumentException
        Assert.Throws<ArgumentException>(() => PackCardList.Draw(spec, pool, random));
    }

    [Test]
    public void 등급_1_수록_종류_수가_0이면_CardCountByGrade_1이_0이다()
    {
        // 준비: 1등급 0, 2등급 5인 구성 표
        var counts = new Dictionary<int, int> { { 1, 0 }, { 2, 5 } };

        // 실행: 팩 구성 만들기
        var spec = new PackSpec(counts);

        // 확인: 1등급 수록 종류 수 0
        Assert.That(spec.CardCountByGrade[1], Is.EqualTo(0));
    }

    [Test]
    public void cardCountByGrade가_null이면_ArgumentNullException이다()
    {
        // 실행과 확인: 구성 표 없이 만들면 ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => new PackSpec(null));
    }

    [Test]
    public void 등급_1_수록_종류_수가_음수_1이면_ArgumentOutOfRangeException이다()
    {
        // 준비: 1등급 -1인 구성 표
        var counts = new Dictionary<int, int> { { 1, -1 } };

        // 실행과 확인: 만들면 ArgumentOutOfRangeException
        Assert.Throws<ArgumentOutOfRangeException>(() => new PackSpec(counts));
    }

    [Test]
    public void 도감_칸은_정한_등급만_있고_정하지_않으면_수록_카드_전부다()
    {
        // 준비: 1등급 8종 가운데 7칸만 정한 구성과 정하지 않은 구성
        var counts = new Dictionary<int, int> { { 1, 8 }, { 2, 5 } };
        var pool = CreateRarePool();

        // 실행: 두 목록 뽑기
        var some = PackCardList.Draw(new PackSpec(counts, new Dictionary<int, int> { { 1, 7 } }), pool, new SequenceRandom(0));
        var all = PackCardList.Draw(new PackSpec(counts), pool, new SequenceRandom(0));

        // 확인: 1등급과 2등급 칸 수
        Assert.That((some.DexCountOf(1), some.DexCountOf(2), all.DexCountOf(1), all.DexCountOf(2)), Is.EqualTo((7, 0, 8, 5)));
    }

    [TestCase(1, -1)]
    [TestCase(1, 9)]
    [TestCase(3, 1)]
    public void 도감_칸이_음수이거나_수록_수보다_많으면_ArgumentException이다(int grade, int dexCount)
    {
        Assert.Throws<ArgumentException>(() => new PackSpec(new Dictionary<int, int> { { 1, 8 } }, new Dictionary<int, int> { { grade, dexCount } }));
    }
}
