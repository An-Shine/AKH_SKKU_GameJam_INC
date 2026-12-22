using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// 응답 본문을 예외 없이 JSON으로 읽기
internal static class WebJson
{
    public static JToken Read(string json)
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

    public static string ReadText(JToken token, string key)
    {
        // 객체의 글자 값만 읽기
        return token is JObject row && row[key] is JValue { Type: JTokenType.String } value ? (string)value : null;
    }
}
