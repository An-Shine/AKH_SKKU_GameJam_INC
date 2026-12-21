using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 한 등급 후보에서 카드를 뽑는 CardPicker와 CardCandidate 테스트
public class CardPickerTests
{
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

    // ID가 c0, c1…이고 모두 이미지가 있는 후보
    private static List<CardCandidate> CreateCandidates(int count)
    {
        return Enumerable.Range(0, count).Select(i => new CardCandidate($"c{i}", true)).ToList();
    }

    [Test]
    public void 이미지_있는_후보_10장에서_3장을_뽑으면_3장이_나온다()
    {
        // 준비: 이미지 있는 후보 10장, 늘 0을 주는 난수
        var candidates = CreateCandidates(10);
        var random = new SequenceRandom(0);

        // 실행: 3장 뽑기
        var picked = CardPicker.Pick(candidates, 3, random);

        // 확인: 3장
        Assert.That(picked.Count, Is.EqualTo(3));
    }

    [Test]
    public void 이미지_있는_후보_10장에서_3장을_뽑으면_3장의_ID가_서로_다르다()
    {
        // 준비: 이미지 있는 후보 10장, 늘 0을 주는 난수
        var candidates = CreateCandidates(10);
        var random = new SequenceRandom(0);

        // 실행: 3장 뽑기
        var picked = CardPicker.Pick(candidates, 3, random);

        // 확인: 서로 다른 ID 3개
        Assert.That(picked.Select(c => c.Id).Distinct().Count(), Is.EqualTo(3));
    }

    [Test]
    public void 같은_숫자_목록의_난수로_두_번_뽑으면_두_결과의_ID_목록이_같다()
    {
        // 준비: 같은 후보, 같은 숫자 목록을 가진 난수 두 개
        var candidates = CreateCandidates(10);
        var firstRandom = new SequenceRandom(7, 2, 5);
        var secondRandom = new SequenceRandom(7, 2, 5);

        // 실행: 같은 조건으로 두 번 뽑기
        var first = CardPicker.Pick(candidates, 3, firstRandom).Select(c => c.Id).ToArray();
        var second = CardPicker.Pick(candidates, 3, secondRandom).Select(c => c.Id).ToArray();

        // 확인: 순서까지 같은 ID 목록
        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void 후보_5장_중_2장이_이미지가_없고_3장을_뽑으면_이미지_있는_3장이_모두_나온다()
    {
        // 준비: c1, c3만 이미지 없는 후보 5장
        var candidates = new List<CardCandidate>
        {
            new CardCandidate("c0", true),
            new CardCandidate("c1", false),
            new CardCandidate("c2", true),
            new CardCandidate("c3", false),
            new CardCandidate("c4", true),
        };
        var random = new SequenceRandom(0);

        // 실행: 3장 뽑기
        var picked = CardPicker.Pick(candidates, 3, random);

        // 확인: 이미지 있는 c0, c2, c4
        Assert.That(picked.Select(c => c.Id), Is.EquivalentTo(new[] { "c0", "c2", "c4" }));
    }

    [Test]
    public void 이미지_있는_후보_2장에서_3장을_뽑으면_그_2장만_나온다()
    {
        // 준비: 이미지 있는 후보 2장
        var candidates = CreateCandidates(2);
        var random = new SequenceRandom(0);

        // 실행: 3장 뽑기
        var picked = CardPicker.Pick(candidates, 3, random);

        // 확인: c0, c1만
        Assert.That(picked.Select(c => c.Id), Is.EquivalentTo(new[] { "c0", "c1" }));
    }

    [Test]
    public void 개수_0을_뽑으면_빈_목록이다()
    {
        // 준비: 이미지 있는 후보 10장
        var candidates = CreateCandidates(10);
        var random = new SequenceRandom(0);

        // 실행: 0장 뽑기
        var picked = CardPicker.Pick(candidates, 0, random);

        // 확인: 빈 목록
        Assert.That(picked, Is.Empty);
    }

    [Test]
    public void 이미지_있는_후보_10장에서_10장을_뽑으면_10장_전부_나온다()
    {
        // 준비: 이미지 있는 후보 10장
        var candidates = CreateCandidates(10);
        var random = new SequenceRandom(3);

        // 실행: 10장 뽑기
        var picked = CardPicker.Pick(candidates, 10, random);

        // 확인: c0~c9 전부
        Assert.That(picked.Select(c => c.Id), Is.EquivalentTo(candidates.Select(c => c.Id)));
    }

    [Test]
    public void candidates가_null이면_ArgumentNullException이다()
    {
        // 준비: 난수
        var random = new SequenceRandom(0);

        // 실행과 확인: null 후보로 뽑기
        Assert.Throws<ArgumentNullException>(() => CardPicker.Pick(null, 3, random));
    }

    [Test]
    public void random이_null이면_ArgumentNullException이다()
    {
        // 준비: 이미지 있는 후보 10장
        var candidates = CreateCandidates(10);

        // 실행과 확인: null 난수로 뽑기
        Assert.Throws<ArgumentNullException>(() => CardPicker.Pick(candidates, 3, null));
    }

    [Test]
    public void 개수가_음수면_ArgumentOutOfRangeException이다()
    {
        // 준비: 이미지 있는 후보 10장
        var candidates = CreateCandidates(10);
        var random = new SequenceRandom(0);

        // 실행과 확인: -1장 뽑기
        Assert.Throws<ArgumentOutOfRangeException>(() => CardPicker.Pick(candidates, -1, random));
    }

    [Test]
    public void CardCandidate의_id가_빈_글자면_ArgumentException이다()
    {
        // 준비: 없음

        // 실행과 확인: 빈 id로 후보 만들기
        Assert.Throws<ArgumentException>(() => new CardCandidate("", true));
    }
}
