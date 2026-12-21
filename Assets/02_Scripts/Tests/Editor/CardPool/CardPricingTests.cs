using System;
using NUnit.Framework;

// 카드 판매가를 정하는 CardPricing과 GradePrice 테스트
public class CardPricingTests
{
    // 결과와 겹치지 않는 기본 시세 (대체 단계가 기본 시세로 잘못 떨어지면 드러나게)
    private const decimal UnusedBasePrice = 9.99m;

    [Test]
    public void 고정가_0_40_등급에_시세_5_00이면_0_40이다()
    {
        // 준비: 고정가 $0.40 등급, 시세 $5.00
        var gradePrice = GradePrice.Fixed(0.40m);

        // 실행: 판매가 정하기
        var price = CardPricing.Decide(gradePrice, 5.00m, null, Array.Empty<decimal>());

        // 확인: 고정가
        Assert.That(price, Is.EqualTo(0.40m));
    }

    [Test]
    public void 시세_등급에_시세_2_55면_2_55다()
    {
        // 준비: 시세 등급, 시세 $2.55
        var gradePrice = GradePrice.Market(UnusedBasePrice);

        // 실행: 판매가 정하기
        var price = CardPricing.Decide(gradePrice, 2.55m, null, Array.Empty<decimal>());

        // 확인: 시세
        Assert.That(price, Is.EqualTo(2.55m));
    }

    [Test]
    public void 시세가_없고_카탈로그_시세_3_00이면_3_00이다()
    {
        // 준비: 시세 등급, 시세 없음, 카탈로그 시세 $3.00
        var gradePrice = GradePrice.Market(UnusedBasePrice);

        // 실행: 판매가 정하기
        var price = CardPricing.Decide(gradePrice, null, 3.00m, Array.Empty<decimal>());

        // 확인: 카탈로그 시세
        Assert.That(price, Is.EqualTo(3.00m));
    }

    [Test]
    public void 시세와_카탈로그가_없고_같은_등급_시세가_1_2_10이면_중앙값_2다()
    {
        // 준비: 시세 등급, 시세·카탈로그 없음, 같은 등급 시세 3개
        var gradePrice = GradePrice.Market(UnusedBasePrice);
        var sameGrade = new[] { 1.00m, 2.00m, 10.00m };

        // 실행: 판매가 정하기
        var price = CardPricing.Decide(gradePrice, null, null, sameGrade);

        // 확인: 가운데 값
        Assert.That(price, Is.EqualTo(2.00m));
    }

    [Test]
    public void 시세와_카탈로그가_없고_같은_등급_시세가_1_2_4_10이면_가운데_두_값_평균_3이다()
    {
        // 준비: 시세 등급, 시세·카탈로그 없음, 같은 등급 시세 4개
        var gradePrice = GradePrice.Market(UnusedBasePrice);
        var sameGrade = new[] { 1.00m, 2.00m, 4.00m, 10.00m };

        // 실행: 판매가 정하기
        var price = CardPricing.Decide(gradePrice, null, null, sameGrade);

        // 확인: (2 + 4) / 2
        Assert.That(price, Is.EqualTo(3.00m));
    }

    [Test]
    public void 같은_등급_시세가_하나도_없으면_기본_시세_2_55다()
    {
        // 준비: 기본 시세 $2.55인 시세 등급, 시세·카탈로그 없음, 같은 등급 시세 없음
        var gradePrice = GradePrice.Market(2.55m);

        // 실행: 판매가 정하기
        var price = CardPricing.Decide(gradePrice, null, null, Array.Empty<decimal>());

        // 확인: 기본 시세
        Assert.That(price, Is.EqualTo(2.55m));
    }

    [Test]
    public void 시세와_카탈로그_시세가_둘_다_있으면_시세_2_55다()
    {
        // 준비: 시세 등급, 시세 $2.55, 카탈로그 시세 $3.00
        var gradePrice = GradePrice.Market(UnusedBasePrice);

        // 실행: 판매가 정하기
        var price = CardPricing.Decide(gradePrice, 2.55m, 3.00m, Array.Empty<decimal>());

        // 확인: 시세가 먼저
        Assert.That(price, Is.EqualTo(2.55m));
    }

    [Test]
    public void 카탈로그와_같은_등급_시세가_둘_다_있으면_카탈로그_3_00이다()
    {
        // 준비: 시세 등급, 시세 없음, 카탈로그 시세 $3.00, 같은 등급 시세 3개
        var gradePrice = GradePrice.Market(UnusedBasePrice);
        var sameGrade = new[] { 1.00m, 2.00m, 10.00m };

        // 실행: 판매가 정하기
        var price = CardPricing.Decide(gradePrice, null, 3.00m, sameGrade);

        // 확인: 카탈로그 시세가 먼저
        Assert.That(price, Is.EqualTo(3.00m));
    }

    [Test]
    public void 같은_등급_시세가_정렬_안_된_10_1_2면_중앙값_2다()
    {
        // 준비: 시세 등급, 시세·카탈로그 없음, 정렬 안 된 같은 등급 시세
        var gradePrice = GradePrice.Market(UnusedBasePrice);
        var sameGrade = new[] { 10.00m, 1.00m, 2.00m };

        // 실행: 판매가 정하기
        var price = CardPricing.Decide(gradePrice, null, null, sameGrade);

        // 확인: 정렬한 뒤의 가운데 값
        Assert.That(price, Is.EqualTo(2.00m));
    }

    [Test]
    public void 같은_등급_시세가_5_하나면_5다()
    {
        // 준비: 시세 등급, 시세·카탈로그 없음, 같은 등급 시세 1개
        var gradePrice = GradePrice.Market(UnusedBasePrice);
        var sameGrade = new[] { 5.00m };

        // 실행: 판매가 정하기
        var price = CardPricing.Decide(gradePrice, null, null, sameGrade);

        // 확인: 그 값
        Assert.That(price, Is.EqualTo(5.00m));
    }

    [Test]
    public void 같은_등급_시세_목록이_null이면_ArgumentNullException이다()
    {
        // 준비: 시세 등급
        var gradePrice = GradePrice.Market(UnusedBasePrice);

        // 실행과 확인: null 목록으로 판매가 정하기
        Assert.Throws<ArgumentNullException>(() => CardPricing.Decide(gradePrice, null, null, null));
    }

    [Test]
    public void 고정가가_음수면_ArgumentOutOfRangeException이다()
    {
        // 준비: 없음

        // 실행과 확인: -$0.01 고정가 만들기
        Assert.Throws<ArgumentOutOfRangeException>(() => GradePrice.Fixed(-0.01m));
    }

    [Test]
    public void 기본_시세가_음수면_ArgumentOutOfRangeException이다()
    {
        // 준비: 없음

        // 실행과 확인: -$1.00 기본 시세 만들기
        Assert.Throws<ArgumentOutOfRangeException>(() => GradePrice.Market(-1.00m));
    }
}
