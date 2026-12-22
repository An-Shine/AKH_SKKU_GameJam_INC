using System.Linq;
using Newtonsoft.Json.Linq;

// TCGdex 상세 응답을 시세로 해석
public static class CardParser
{
    // 달러 시세가 없으면 null
    public static decimal? ParseMarketPrice(string json)
    {
        // 유로 시세(cardmarket)는 보지 않고 tcgplayer만 사용
        if (!(WebJson.Read(json) is JObject card) || !(card["pricing"] is JObject pricing) || !(pricing["tcgplayer"] is JObject variants))
        {
            return null;
        }

        // 변형마다 0보다 큰 숫자 시세만 모아 가장 높은 값 선택
        return variants.PropertyValues().OfType<JObject>()
            .Select(variant => variant["marketPrice"])
            .Where(price => price != null && (price.Type == JTokenType.Float || price.Type == JTokenType.Integer))
            .Select(price => (decimal?)price)
            .Where(price => price > 0m)
            .Max();
    }
}
