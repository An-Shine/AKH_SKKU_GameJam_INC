using NUnit.Framework;

// TCGdex 주소 만들기 테스트
public class CardUrlTests
{
    [Test]
    public void 상세_주소는_카드_ID로_끝난다()
    {
        // 실행과 확인: 상세 주소
        Assert.That(CardUrl.Detail("sv06.5-080"), Is.EqualTo("https://api.tcgdex.net/v2/en/cards/sv06.5-080"));
    }

    [Test]
    public void 작은_이미지_주소는_옮겨_둔_버킷의_카드_ID로_만든다()
    {
        // 실행과 확인: 작은 이미지
        Assert.That(CardUrl.LowImage("sv06.5-080"), Is.EqualTo(SupabaseConfig.Url + "/storage/v1/object/public/cards/sv06.5-080.jpg"));
    }

    [Test]
    public void 큰_이미지_주소는_세트와_번호로_만든다()
    {
        // 실행과 확인: 큰 이미지
        Assert.That(CardUrl.HighImage("sv06.5-080"), Is.EqualTo("https://assets.tcgdex.net/en/sv/sv06.5/080/high.jpg"));
    }

    [Test]
    public void ME_카드의_큰_이미지_주소는_ME_시리즈_폴더로_만든다()
    {
        // 실행과 확인: 시리즈 폴더
        Assert.That(CardUrl.HighImage("me02.5-080"), Is.EqualTo("https://assets.tcgdex.net/en/me/me02.5/080/high.jpg"));
    }
}
