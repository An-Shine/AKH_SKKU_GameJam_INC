using System;
using NUnit.Framework;

// rarity를 등급으로 바꾸는 GradeTable과 GradeSpec 테스트
public class GradeTableTests
{
    // 기획서 2.2의 기본 등급 표 8줄
    private static GradeTable CreateDefaultTable()
    {
        return new GradeTable(new[]
        {
            new GradeSpec(1, "Common"),
            new GradeSpec(2, "Uncommon"),
            new GradeSpec(3, "Rare"),
            new GradeSpec(4, "Double rare"),
            new GradeSpec(5, "Ultra Rare"),
            new GradeSpec(6, "Hyper rare"),
            new GradeSpec(7, "Illustration rare"),
            new GradeSpec(8, "Special illustration rare"),
        });
    }

    [Test]
    public void Common을_찾으면_true와_등급_1이다()
    {
        // 준비: 기본 등급 표
        var table = CreateDefaultTable();

        // 실행: "Common" 찾기
        var found = table.TryGetGrade("Common", out var grade);

        // 확인: 찾음과 등급 1
        Assert.That((found, grade), Is.EqualTo((true, 1)));
    }

    [Test]
    public void Special_illustration_rare를_찾으면_true와_등급_8이다()
    {
        // 준비: 기본 등급 표
        var table = CreateDefaultTable();

        // 실행: "Special illustration rare" 찾기
        var found = table.TryGetGrade("Special illustration rare", out var grade);

        // 확인: 찾음과 등급 8
        Assert.That((found, grade), Is.EqualTo((true, 8)));
    }

    [Test]
    public void ACE_SPEC_Rare를_찾으면_false와_등급_0이다()
    {
        // 준비: 기본 등급 표
        var table = CreateDefaultTable();

        // 실행: 표에 없는 "ACE SPEC Rare" 찾기
        var found = table.TryGetGrade("ACE SPEC Rare", out var grade);

        // 확인: 못 찾음과 등급 0
        Assert.That((found, grade), Is.EqualTo((false, 0)));
    }

    [Test]
    public void 소문자_common을_찾으면_false다()
    {
        // 준비: 기본 등급 표
        var table = CreateDefaultTable();

        // 실행: 대소문자만 다른 "common" 찾기
        var found = table.TryGetGrade("common", out _);

        // 확인: 못 찾음
        Assert.That(found, Is.False);
    }

    [Test]
    public void 숫자_글자_1을_찾으면_false다()
    {
        // 준비: 기본 등급 표
        var table = CreateDefaultTable();

        // 실행: 숫자 글자 "1" 찾기
        var found = table.TryGetGrade("1", out _);

        // 확인: 못 찾음
        Assert.That(found, Is.False);
    }

    [Test]
    public void 뒤에_공백이_붙은_Common을_찾으면_false다()
    {
        // 준비: 기본 등급 표
        var table = CreateDefaultTable();

        // 실행: 뒤에 공백이 붙은 "Common " 찾기
        var found = table.TryGetGrade("Common ", out _);

        // 확인: 못 찾음
        Assert.That(found, Is.False);
    }

    [Test]
    public void null을_찾으면_false와_등급_0이다()
    {
        // 준비: 기본 등급 표
        var table = CreateDefaultTable();

        // 실행: null 찾기
        var found = table.TryGetGrade(null, out var grade);

        // 확인: 못 찾음과 등급 0
        Assert.That((found, grade), Is.EqualTo((false, 0)));
    }

    [Test]
    public void 빈_표에서_Common을_찾으면_false다()
    {
        // 준비: 줄이 없는 빈 표
        var table = new GradeTable(Array.Empty<GradeSpec>());

        // 실행: "Common" 찾기
        var found = table.TryGetGrade("Common", out _);

        // 확인: 못 찾음
        Assert.That(found, Is.False);
    }

    [Test]
    public void 생성자에_null을_넘기면_ArgumentNullException이다()
    {
        // 준비: 없음

        // 실행과 확인: null로 표 만들기
        Assert.Throws<ArgumentNullException>(() => new GradeTable(null));
    }

    [Test]
    public void 같은_rarity가_두_줄이면_ArgumentException이다()
    {
        // 준비: "Common"이 등급 1과 2로 두 줄
        var specs = new[]
        {
            new GradeSpec(1, "Common"),
            new GradeSpec(2, "Common"),
        };

        // 실행과 확인: 표 만들기
        Assert.Throws<ArgumentException>(() => new GradeTable(specs));
    }

    [Test]
    public void 등급_1_Common으로_만들면_Grade가_1이다()
    {
        // 준비: 없음

        // 실행: 등급 1, "Common"으로 한 줄 만들기
        var spec = new GradeSpec(1, "Common");

        // 확인: Grade 1
        Assert.That(spec.Grade, Is.EqualTo(1));
    }

    [Test]
    public void 등급_0으로_만들면_ArgumentOutOfRangeException이다()
    {
        // 준비: 없음

        // 실행과 확인: 등급 0으로 한 줄 만들기
        Assert.Throws<ArgumentOutOfRangeException>(() => new GradeSpec(0, "Common"));
    }

    [Test]
    public void rarity가_빈_글자면_ArgumentException이다()
    {
        // 준비: 없음

        // 실행과 확인: 빈 rarity로 한 줄 만들기
        Assert.Throws<ArgumentException>(() => new GradeSpec(1, ""));
    }

    [Test]
    public void rarity가_null이면_ArgumentException이다()
    {
        // 준비: 없음

        // 실행과 확인: null rarity로 한 줄 만들기
        Assert.Throws<ArgumentException>(() => new GradeSpec(1, null));
    }
}
