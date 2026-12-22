using System;

// TCGdex 검색과 상세 및 이미지 주소
public static class CardUrl
{
    private const string Api = "https://api.tcgdex.net/v2/en/cards";
    private const string Images = "https://assets.tcgdex.net/en/sv";

    public static string Search(string rarity)
    {
        // eq가 없으면 이름에 Rare가 든 다른 등급까지 섞임
        return $"{Api}?rarity=eq:{Uri.EscapeDataString(rarity)}&id=like:sv*";
    }

    public static string Detail(string cardId)
    {
        // 카드 한 장의 상세 주소
        return $"{Api}/{cardId}";
    }

    public static string LowImage(string cardId)
    {
        // 목록과 도감에 쓰는 작은 이미지
        return $"{ImageBase(cardId)}/low.jpg";
    }

    public static string HighImage(string cardId)
    {
        // 개봉 연출과 확대에 쓰는 큰 이미지
        return $"{ImageBase(cardId)}/high.jpg";
    }

    private static string ImageBase(string cardId)
    {
        // "세트-번호"를 "세트/번호"로 변환
        return $"{Images}/{cardId.Replace('-', '/')}";
    }
}
