using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 팩 하나를 열어 카드 5장을 내는 PackOpener 테스트
public class PackOpenerTests
{
    // 정한 숫자를 차례로 돌려주고 받은 maxExclusive를 적어 두는 가짜 난수 (끝나면 처음부터 다시)
    private sealed class SequenceRandom : IRandomSource
    {
        private readonly int[] _values;
        private int _index;

        public SequenceRandom(params int[] values)
        {
            _values = values;
        }

        public List<int> MaxExclusives { get; } = new List<int>();

        public int Next(int maxExclusive)
        {
            // 받은 범위 적어 두고 다음 숫자를 범위 안으로 맞춰 돌려주기
            MaxExclusives.Add(maxExclusive);
            var value = _values[_index % _values.Length] % maxExclusive;
            _index++;
            return value;
        }
    }

    // 레어 팩 슬롯 구성 (앞 네 장 등급 표 1, 1, 1, 2 / 평소 3 / 히트 5 / 기본 0.03)
    private static PackSlots CreateRareSlots()
    {
        return new PackSlots(new[] { 1, 1, 1, 2 }, 3, 5, 0.03m);
    }

    // 레어 팩 수록 목록 (1등급 8, 2등급 5, 3등급 3, 5등급 2, 후보 수 = 수록 수), missingGrades 등급은 카드풀에서 빼기
    private static PackCardList CreateRareCards(params int[] missingGrades)
    {
        var countByGrade = new Dictionary<int, int> { { 1, 8 }, { 2, 5 }, { 3, 3 }, { 5, 2 } };
        var pool = countByGrade.Keys
            .Where(grade => !missingGrades.Contains(grade))
            .ToDictionary(grade => grade, grade => (IReadOnlyList<CardCandidate>)Enumerable.Range(0, countByGrade[grade]).Select(i => new CardCandidate($"g{grade}-c{i}", true)).ToList());
        return PackCardList.Draw(new PackSpec(countByGrade), pool, new SequenceRandom(0));
    }

    // 앞 네 장의 등급과 카드 index 모두 0, 히트 판정 roll, 마지막 index 0을 차례로 주는 난수
    private static SequenceRandom CreateRandom(int roll)
    {
        return new SequenceRandom(0, 0, 0, 0, 0, 0, 0, 0, roll, 0);
    }

    [Test]
    public void 레어_팩_hitChance_3퍼센트_roll_9999이면_5장이다()
    {
        // 준비: 레어 팩, 수록 목록, roll 9999
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(9999);

        // 실행: 팩 열기
        var opened = PackOpener.Open(slots, cards, 0.03m, random);

        // 확인: 5장
        Assert.That(opened.Count, Is.EqualTo(5));
    }

    [Test]
    public void 앞_네_장의_등급은_등급_표에서_난수로_고른다()
    {
        // 준비: 1등급 6칸, 2등급 3칸, 3등급 1칸인 등급 표에서 5, 6, 8, 9번 칸
        var slots = new PackSlots(new[] { 1, 1, 1, 1, 1, 1, 2, 2, 2, 3 }, 3, 5, 0.03m);
        var random = new SequenceRandom(5, 0, 6, 0, 8, 0, 9, 0, 9999, 0);

        // 실행: 팩 열기
        var opened = PackOpener.Open(slots, CreateRareCards(), 0.03m, random);

        // 확인: 칸 경계의 등급과 평소 3등급
        Assert.That((string.Join(",", opened.Select(card => card.Grade)), random.MaxExclusives[0]), Is.EqualTo(("1,2,2,3,3", 10)));
    }

    [Test]
    public void 레어_팩_hitChance_3퍼센트_roll_9999이면_5번째_IsHit가_false이다()
    {
        // 준비: 레어 팩, 수록 목록, roll 9999
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(9999);

        // 실행: 팩 열기
        var opened = PackOpener.Open(slots, cards, 0.03m, random);

        // 확인: 5번째 히트 아님
        Assert.That(opened[4].IsHit, Is.EqualTo(false));
    }

    [Test]
    public void 레어_팩_hitChance_3퍼센트_roll_9999이면_앞_4장_IsHit가_모두_false이다()
    {
        // 준비: 레어 팩, 수록 목록, roll 9999
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(9999);

        // 실행: 팩 열기
        var opened = PackOpener.Open(slots, cards, 0.03m, random);

        // 확인: 앞 4장 IsHit가 모두 false
        Assert.That(opened.Take(4).Select(card => card.IsHit).ToArray(), Is.EqualTo(new[] { false, false, false, false }));
    }

    [Test]
    public void 레어_팩_hitChance_3퍼센트_roll_0이면_5번째_Grade가_5이고_Card가_5등급_수록_카드다()
    {
        // 준비: 레어 팩, 수록 목록, roll 0
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(0);

        // 실행: 팩 열기
        var opened = PackOpener.Open(slots, cards, 0.03m, random);

        // 확인: 5번째가 5등급이고 5등급 수록 목록 안의 카드
        Assert.That((opened[4].Grade, cards.CardsOf(5).Contains(opened[4].Card)), Is.EqualTo((5, true)));
    }

    [Test]
    public void 레어_팩_hitChance_3퍼센트_roll_0이면_5번째_IsHit가_true이다()
    {
        // 준비: 레어 팩, 수록 목록, roll 0
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(0);

        // 실행: 팩 열기
        var opened = PackOpener.Open(slots, cards, 0.03m, random);

        // 확인: 5번째 히트
        Assert.That(opened[4].IsHit, Is.EqualTo(true));
    }

    [Test]
    public void 같은_수록_목록과_같은_순서_난수로_두_번_열면_결과가_같다()
    {
        // 준비: 레어 팩, 수록 목록, 같은 숫자 목록을 주는 난수 두 개
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var randomA = new SequenceRandom(0, 3, 3, 1, 1, 7, 2, 2, 150, 1);
        var randomB = new SequenceRandom(0, 3, 3, 1, 1, 7, 2, 2, 150, 1);

        // 실행: 두 번 열기
        var openedA = PackOpener.Open(slots, cards, 0.03m, randomA);
        var openedB = PackOpener.Open(slots, cards, 0.03m, randomB);

        // 확인: Card·Grade·IsHit가 차례로 같음
        var resultA = openedA.Select(card => (card.Card.Id, card.Grade, card.IsHit)).ToArray();
        var resultB = openedB.Select(card => (card.Card.Id, card.Grade, card.IsHit)).ToArray();
        Assert.That(resultA, Is.EqualTo(resultB));
    }

    [Test]
    public void 난수는_등급과_카드_순서로_네_번_히트_판정_다섯째_카드에_쓴다()
    {
        // 준비: 레어 팩, 수록 목록, 등급 표 0~3번과 카드 index 2, 0, 1, 4 / roll 9999 / 평소 index 1
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = new SequenceRandom(0, 2, 1, 0, 2, 1, 3, 4, 9999, 1);
        var expected = new[] { cards.CardsOf(1)[2], cards.CardsOf(1)[0], cards.CardsOf(1)[1], cards.CardsOf(2)[4], cards.CardsOf(3)[1] }.Select(card => card.Id).ToArray();

        // 실행: 팩 열기
        var opened = PackOpener.Open(slots, cards, 0.03m, random);

        // 확인: Card ID가 1등급 [2], [0], [1], 2등급 [4], 3등급 [1]
        Assert.That(opened.Select(card => card.Card.Id).ToArray(), Is.EqualTo(expected));
    }

    [Test]
    public void 레어_팩_히트와_미히트_모두_5장의_Card가_그_Grade의_수록_목록_안에_있다()
    {
        // 준비: 레어 팩, 수록 목록, roll 9999와 roll 0 난수
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var missRandom = new SequenceRandom(0, 7, 1, 3, 2, 5, 3, 4, 9999, 2);
        var hitRandom = new SequenceRandom(0, 1, 1, 6, 2, 2, 3, 3, 0, 1);

        // 실행: 미히트·히트로 한 번씩 열기
        var opened = PackOpener.Open(slots, cards, 0.03m, missRandom).Concat(PackOpener.Open(slots, cards, 0.03m, hitRandom)).ToList();

        // 확인: 그 Grade의 수록 목록에 없는 카드가 0장
        Assert.That(opened.Count(card => !cards.CardsOf(card.Grade).Contains(card.Card)), Is.EqualTo(0));
    }

    [Test]
    public void hitChance_0_roll_0이면_5번째_Grade가_3이고_IsHit가_false이다()
    {
        // 준비: 레어 팩, 수록 목록, roll 0
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(0);

        // 실행: 히트 확률 0으로 팩 열기
        var opened = PackOpener.Open(slots, cards, 0m, random);

        // 확인: 5번째가 3등급, 히트 아님
        Assert.That((opened[4].Grade, opened[4].IsHit), Is.EqualTo((3, false)));
    }

    [Test]
    public void hitChance_0_roll_9999이면_5번째_Grade가_3이고_IsHit가_false이다()
    {
        // 준비: 레어 팩, 수록 목록, roll 9999
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(9999);

        // 실행: 히트 확률 0으로 팩 열기
        var opened = PackOpener.Open(slots, cards, 0m, random);

        // 확인: 5번째가 3등급, 히트 아님
        Assert.That((opened[4].Grade, opened[4].IsHit), Is.EqualTo((3, false)));
    }

    [Test]
    public void hitChance_1_roll_9999이면_5번째_Grade가_5이고_IsHit가_true이다()
    {
        // 준비: 레어 팩, 수록 목록, roll 9999
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(9999);

        // 실행: 히트 확률 1로 팩 열기
        var opened = PackOpener.Open(slots, cards, 1m, random);

        // 확인: 5번째가 5등급, 히트
        Assert.That((opened[4].Grade, opened[4].IsHit), Is.EqualTo((5, true)));
    }

    [Test]
    public void hitChance_3퍼센트_roll_299이면_히트다()
    {
        // 준비: 레어 팩, 수록 목록, roll 299
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(299);

        // 실행: 팩 열기
        var opened = PackOpener.Open(slots, cards, 0.03m, random);

        // 확인: 5번째가 5등급, 히트
        Assert.That((opened[4].Grade, opened[4].IsHit), Is.EqualTo((5, true)));
    }

    [Test]
    public void hitChance_3퍼센트_roll_300이면_히트_아님이다()
    {
        // 준비: 레어 팩, 수록 목록, roll 300
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(300);

        // 실행: 팩 열기
        var opened = PackOpener.Open(slots, cards, 0.03m, random);

        // 확인: 5번째가 3등급, 히트 아님
        Assert.That((opened[4].Grade, opened[4].IsHit), Is.EqualTo((3, false)));
    }

    [Test]
    public void 히트_판정에서_random_Next에_넘긴_maxExclusive가_10000이다()
    {
        // 준비: 레어 팩, 수록 목록, roll 9999
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(9999);

        // 실행: 팩 열기
        PackOpener.Open(slots, cards, 0.03m, random);

        // 확인: 9번째 난수 호출(히트 판정)의 maxExclusive가 10000
        Assert.That(random.MaxExclusives[8], Is.EqualTo(PackOpener.HitRollResolution));
    }

    [Test]
    public void hitChance_3퍼센트_roll_9999이고_5등급_수록_카드가_없어도_5번째_Grade가_3이다()
    {
        // 준비: 레어 팩, 5등급을 뺀 수록 목록, roll 9999
        var slots = CreateRareSlots();
        var cards = CreateRareCards(5);
        var random = CreateRandom(9999);

        // 실행: 팩 열기
        var opened = PackOpener.Open(slots, cards, 0.03m, random);

        // 확인: 예외 없이 5번째가 3등급
        Assert.That(opened[4].Grade, Is.EqualTo(3));
    }

    [Test]
    public void slots가_null이면_ArgumentNullException이다()
    {
        // 준비: 수록 목록, 난수
        var cards = CreateRareCards();
        var random = CreateRandom(9999);

        // 실행: slots 없이 열기
        // 확인: ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => PackOpener.Open(null, cards, 0.03m, random));
    }

    [Test]
    public void cards가_null이면_ArgumentNullException이다()
    {
        // 준비: 레어 팩, 난수
        var slots = CreateRareSlots();
        var random = CreateRandom(9999);

        // 실행: cards 없이 열기
        // 확인: ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => PackOpener.Open(slots, null, 0.03m, random));
    }

    [Test]
    public void random이_null이면_ArgumentNullException이다()
    {
        // 준비: 레어 팩, 수록 목록
        var slots = CreateRareSlots();
        var cards = CreateRareCards();

        // 실행: random 없이 열기
        // 확인: ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => PackOpener.Open(slots, cards, 0.03m, null));
    }

    [Test]
    public void hitChance가_음수_0점01이면_ArgumentOutOfRangeException이다()
    {
        // 준비: 레어 팩, 수록 목록, 난수
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(9999);

        // 실행: 히트 확률 -0.01m로 열기
        // 확인: ArgumentOutOfRangeException
        Assert.Throws<ArgumentOutOfRangeException>(() => PackOpener.Open(slots, cards, -0.01m, random));
    }

    [Test]
    public void hitChance가_1점01이면_ArgumentOutOfRangeException이다()
    {
        // 준비: 레어 팩, 수록 목록, 난수
        var slots = CreateRareSlots();
        var cards = CreateRareCards();
        var random = CreateRandom(9999);

        // 실행: 히트 확률 1.01m로 열기
        // 확인: ArgumentOutOfRangeException
        Assert.Throws<ArgumentOutOfRangeException>(() => PackOpener.Open(slots, cards, 1.01m, random));
    }

    [Test]
    public void 등급_표에서_고른_등급의_수록_카드가_없으면_ArgumentException이다()
    {
        // 준비: 레어 팩, 2등급을 뺀 수록 목록, 첫 카드가 2등급인 난수
        var slots = CreateRareSlots();
        var cards = CreateRareCards(2);
        var random = new SequenceRandom(3, 0, 0, 0, 0, 0, 0, 0, 9999, 0);

        // 실행: 팩 열기
        // 확인: ArgumentException
        Assert.Throws<ArgumentException>(() => PackOpener.Open(slots, cards, 0.03m, random));
    }

    [Test]
    public void hitChance_3퍼센트_roll_0이고_5등급_수록_카드가_없으면_ArgumentException이다()
    {
        // 준비: 레어 팩, 5등급을 뺀 수록 목록, roll 0
        var slots = CreateRareSlots();
        var cards = CreateRareCards(5);
        var random = CreateRandom(0);

        // 실행: 팩 열기
        // 확인: ArgumentException
        Assert.Throws<ArgumentException>(() => PackOpener.Open(slots, cards, 0.03m, random));
    }
}
