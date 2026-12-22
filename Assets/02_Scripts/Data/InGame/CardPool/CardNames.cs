using System.Collections.Generic;

// 카드 ID로 한글 이름 찾기
public static class CardNames
{
    private static readonly Dictionary<string, string> NameById = Parse(CardNameData.Text);

    // 표에 없으면 null
    public static string Find(string cardId)
    {
        return cardId != null && NameById.TryGetValue(cardId, out var name) ? name : null;
    }

    private static Dictionary<string, string> Parse(string text)
    {
        // "이름=카드 ID 목록" 줄을 카드 ID → 이름으로 펼치기
        var nameById = new Dictionary<string, string>();
        foreach (var line in text.Split('\n'))
        {
            var parts = line.Trim().Split('=');
            if (parts.Length != 2)
            {
                continue;
            }

            foreach (var cardId in parts[1].Split(','))
            {
                nameById[cardId] = parts[0];
            }
        }

        return nameById;
    }
}
