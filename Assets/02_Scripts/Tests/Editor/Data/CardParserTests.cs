using System.Linq;
using NUnit.Framework;

// TCGdex 검색과 상세 응답 해석 테스트
public class CardParserTests
{
    [Test]
    public void 검색_응답의_카드_ID와_이미지_유무를_읽는다()
    {
        // 준비: 이미지가 있는 카드와 없는 카드
        const string json = @"[{""id"":""sv06.5-080"",""localId"":""080"",""name"":""A"",""image"":""https://assets.tcgdex.net/en/sv/sv06.5/080""},{""id"":""sv01-002"",""localId"":""002"",""name"":""B""}]";

        // 실행: 해석
        CardParser.TryParseCandidates(json, out var candidates);

        // 확인: ID는 그대로, 이미지 유무는 true와 false
        Assert.That(candidates.Select(card => (card.Id, card.HasImage)), Is.EqualTo(new[] { ("sv06.5-080", true), ("sv01-002", false) }));
    }

    [Test]
    public void 검색_응답에_같은_카드가_두_번_있으면_한_장만_남긴다()
    {
        // 준비와 실행: 같은 ID 두 줄 해석
        CardParser.TryParseCandidates(@"[{""id"":""sv01-001"",""image"":""a""},{""id"":""sv01-001"",""image"":""a""}]", out var candidates);

        // 확인: 한 장
        Assert.That(candidates.Count, Is.EqualTo(1));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("<html>502</html>")]
    [TestCase("null")]
    [TestCase("{}")]
    [TestCase("[null]")]
    [TestCase(@"[{""name"":""A""}]")]
    [TestCase(@"[{""id"":""""}]")]
    [TestCase(@"[{""id"":")]
    public void 검색_응답이_잘못되면_예외_없이_실패다(string json)
    {
        // 실행과 확인: false
        Assert.That(CardParser.TryParseCandidates(json, out _), Is.False);
    }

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
