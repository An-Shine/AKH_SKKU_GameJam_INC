using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 팩 구성으로 등급별 카드풀 크기를 내는 CardPoolSize 테스트
public class CardPoolSizeTests
{
    // 기획서 3.3의 기본 팩 구성 5종 (등급 → 수록 종류 수)
    private static List<Dictionary<int, int>> CreateDefaultPacks()
    {
        return new List<Dictionary<int, int>>
        {
            new Dictionary<int, int> { [1] = 8, [2] = 5, [3] = 3, [5] = 2 },
            new Dictionary<int, int> { [2] = 8, [3] = 5, [4] = 3, [6] = 2 },
            new Dictionary<int, int> { [3] = 8, [4] = 5, [5] = 3, [7] = 2 },
            new Dictionary<int, int> { [4] = 8, [5] = 5, [6] = 3, [8] = 2 },
            new Dictionary<int, int> { [5] = 6, [6] = 5, [7] = 3, [8] = 2 },
        };
    }

    // 1~8등급 크기를 차례로 모으기
    private static int[] SizesOfAllGrades(CardPoolSize size)
    {
        return Enumerable.Range(1, 8).Select(size.SizeOf).ToArray();
    }

    [Test]
    public void 기본_팩_구성_5종이면_1에서_8등급이_8_13_16_16_16_10_5_4다()
    {
        // 준비: 기본 팩 구성 5종
        var size = new CardPoolSize(CreateDefaultPacks());

        // 실행: 1~8등급 크기 구하기
        var sizes = SizesOfAllGrades(size);

        // 확인: 기획서 2.6의 N
        Assert.That(sizes, Is.EqualTo(new[] { 8, 13, 16, 16, 16, 10, 5, 4 }));
    }

    [Test]
    public void 레어_팩의_3등급만_4로_바꾸면_3등급만_17이다()
    {
        // 준비: 레어 팩의 3등급 수록 종류만 3에서 4로 바꾼 구성
        var packs = CreateDefaultPacks();
        packs[0][3] = 4;
        var size = new CardPoolSize(packs);

        // 실행: 1~8등급 크기 구하기
        var sizes = SizesOfAllGrades(size);

        // 확인: 3등급만 17, 나머지는 기본과 같음
        Assert.That(sizes, Is.EqualTo(new[] { 8, 13, 17, 16, 16, 10, 5, 4 }));
    }

    [Test]
    public void 레어_팩만_있는_구성이면_4등급은_0이다()
    {
        // 준비: 4등급을 수록하지 않는 레어 팩 하나만 있는 구성
        var packs = new List<Dictionary<int, int>> { CreateDefaultPacks()[0] };
        var size = new CardPoolSize(packs);

        // 실행: 4등급 크기 구하기
        var result = size.SizeOf(4);

        // 확인: 0
        Assert.That(result, Is.EqualTo(0));
    }

    [Test]
    public void 팩이_없는_빈_목록이면_1등급은_0이다()
    {
        // 준비: 팩이 없는 빈 목록
        var size = new CardPoolSize(new List<Dictionary<int, int>>());

        // 실행: 1등급 크기 구하기
        var result = size.SizeOf(1);

        // 확인: 0
        Assert.That(result, Is.EqualTo(0));
    }

    [Test]
    public void packs가_null이면_ArgumentNullException이다()
    {
        // 준비: 없음

        // 실행과 확인: null로 만들기
        Assert.Throws<ArgumentNullException>(() => new CardPoolSize(null));
    }

    [Test]
    public void 팩_목록에_null_팩이_있으면_ArgumentException이다()
    {
        // 준비: null 팩 하나가 든 목록
        var packs = new List<Dictionary<int, int>> { null };

        // 실행과 확인: 만들기
        Assert.Throws<ArgumentException>(() => new CardPoolSize(packs));
    }

    [Test]
    public void 등급_1_수록_종류_수가_음수면_ArgumentOutOfRangeException이다()
    {
        // 준비: 1등급 수록 종류 수가 -1인 팩
        var packs = new List<Dictionary<int, int>>
        {
            new Dictionary<int, int> { [1] = -1 },
        };

        // 실행과 확인: 만들기
        Assert.Throws<ArgumentOutOfRangeException>(() => new CardPoolSize(packs));
    }
}
