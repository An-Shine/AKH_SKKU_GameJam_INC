using NUnit.Framework;

// TCGdex 상세 응답 해석 테스트
public class CardParserTests
{
    [Test]
    public void 변형이_여러_개면_가장_높은_시세다()
    {
        // 준비: 변형 두 개와 같은 자리의 글자 값
        const string json = @"{""id"":""sv01-001"",""pricing"":{""tcgplayer"":{""unit"":""USD"",""updated"":""2026-12-21T09:53:56.969Z"",
            ""holofoil"":{""lowPrice"":1.00,""highPrice"":10000,""marketPrice"":7.44},""reverse-holofoil"":{""marketPrice"":9.10}}}}";

        // 실행과 확인: 높은 쪽
        Assert.That(CardParser.ParseMarketPrice(json), Is.EqualTo(9.10m));
    }

    [Test]
    public void 시세가_없는_변형은_빼고_고른다()
    {
        // 실행과 확인: 숫자가 있는 변형의 정수 시세
        Assert.That(CardParser.ParseMarketPrice(@"{""pricing"":{""tcgplayer"":{""normal"":{""marketPrice"":null},""holofoil"":{""marketPrice"":3}}}}"), Is.EqualTo(3m));
    }

    [TestCase(@"{""pricing"":{""tcgplayer"":null}}")]
    [TestCase(@"{""pricing"":{}}")]
    [TestCase(@"{""pricing"":null}")]
    [TestCase(@"{""id"":""sv01-001""}")]
    [TestCase(@"{""pricing"":{""tcgplayer"":{""unit"":""USD"",""holofoil"":{""marketPrice"":null},""normal"":{}}}}")]
    [TestCase(@"{""pricing"":{""tcgplayer"":{""holofoil"":{""marketPrice"":0}}}}")]
    [TestCase(@"{""pricing"":{""tcgplayer"":{""holofoil"":{""marketPrice"":-1}}}}")]
    [TestCase(@"{""pricing"":{""tcgplayer"":{""holofoil"":{""marketPrice"":""비쌈""}}}}")]
    [TestCase(@"{""pricing"":{""cardmarket"":{""unit"":""EUR"",""avg"":312.43,""marketPrice"":5.00},""tcgplayer"":null}}")]
    [TestCase(@"{""pricing"":{""cardmarket"":{""unit"":""EUR"",""avg"":312.43}}}")]
    public void 달러_시세가_없으면_시세_없음이다(string json)
    {
        // 실행과 확인: null
        Assert.That(CardParser.ParseMarketPrice(json), Is.Null);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("<html>502</html>")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase(@"{""pricing"":")]
    public void 상세_응답이_JSON_객체가_아니면_예외_없이_시세_없음이다(string json)
    {
        // 실행과 확인: null
        Assert.That(CardParser.ParseMarketPrice(json), Is.Null);
    }
}
