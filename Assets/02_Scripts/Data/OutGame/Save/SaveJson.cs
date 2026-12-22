using Newtonsoft.Json;

// 저장 데이터와 JSON 사이 변환, 내용이 맞는지는 Game.TryRestore가 판단
public static class SaveJson
{
    public static string Write(GameSave save)
    {
        // 돈과 시세는 decimal 그대로 숫자로 기록
        return JsonConvert.SerializeObject(save);
    }

    // JSON 모양이 아니면 false
    public static bool TryRead(string json, out GameSave save)
    {
        // 응답 없음과 JSON 오류 및 null은 실패
        try
        {
            save = string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<GameSave>(json);
        }
        catch (JsonException)
        {
            save = null;
        }

        return save != null;
    }
}
