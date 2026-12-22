using System;

// TCGdex 검색과 상세 및 큰 이미지 주소, 옮겨 둔 작은 이미지 주소
public static class CardUrl
{
    private const string Api = "https://api.tcgdex.net/v2/en/cards";
    private const string LargeImages = "https://assets.tcgdex.net/en";

    // TCGdex 이미지 서버가 느려 작은 이미지만 옮겨 둔 공개 버킷
    private const string SmallImages = SupabaseConfig.Url + "/storage/v1/object/public/cards";

    public static string Search(string rarity)
    {
        // eq가 없으면 이름에 Rare가 든 다른 등급까지 섞임, %7C는 sv와 me를 한 번에 찾는 또는(|)
        return $"{Api}?rarity=eq:{Uri.EscapeDataString(rarity)}&id=like:sv*%7Cme*";
    }

    public static string Detail(string cardId)
    {
        // 카드 한 장의 상세 주소
        return $"{Api}/{cardId}";
    }

    public static string LowImage(string cardId)
    {
        // 목록과 도감에 쓰는 작은 이미지
        return $"{SmallImages}/{cardId}.jpg";
    }

    public static string HighImage(string cardId)
    {
        // 개봉 연출과 확대에 쓰는 큰 이미지, 카드 ID 앞 두 글자가 시리즈 폴더
        return $"{LargeImages}/{cardId.Substring(0, 2)}/{cardId.Replace('-', '/')}/high.jpg";
    }
}
