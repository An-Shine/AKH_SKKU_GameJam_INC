using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// TCGdex 검색과 상세 응답을 카드 후보와 시세로 해석
public static class CardParser
{
    // 해석하지 못하면 false
    public static bool TryParseCandidates(string json, out IReadOnlyList<CardCandidate> candidates)
    {
        // 배열이 아니거나 ID가 없는 카드가 섞인 응답은 실패
        candidates = null;
        if (!(ReadJson(json) is JArray cards) || !cards.All(card => !string.IsNullOrEmpty(ReadText(card, "id"))))
        {
            return false;
        }

        // 겹친 카드는 한 장만 남기고 이미지 유무 기록
        candidates = cards.GroupBy(card => ReadText(card, "id"))
            .Select(same => new CardCandidate(same.Key, !string.IsNullOrEmpty(ReadText(same.First(), "image"))))
            .ToArray();
        return true;
    }

    // 달러 시세가 없으면 null
    public static decimal? ParseMarketPrice(string json)
    {
        // 유로 시세(cardmarket)는 보지 않고 tcgplayer만 사용
        if (!(ReadJson(json) is JObject card) || !(card["pricing"] is JObject pricing) || !(pricing["tcgplayer"] is JObject variants))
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

    private static string ReadText(JToken token, string key)
    {
        // 객체의 글자 값만 읽기
        return token is JObject row && row[key] is JValue { Type: JTokenType.String } value ? (string)value : null;
    }

    private static JToken ReadJson(string json)
    {
        // 응답 없음과 JSON 오류는 null, 소수는 decimal로 정확히 읽기
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            using var reader = new JsonTextReader(new StringReader(json)) { FloatParseHandling = FloatParseHandling.Decimal };
            return JToken.ReadFrom(reader);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
