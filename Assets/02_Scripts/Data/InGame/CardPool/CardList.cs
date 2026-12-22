using System.Collections.Generic;
using System.Linq;

// 빌드에 넣어 둔 등급별 카드 후보
public static class CardList
{
    // 등급 → 그 등급의 모든 카드
    public static IReadOnlyDictionary<int, IReadOnlyList<CardCandidate>> CandidatesByGrade { get; } = Parse(CardListData.Text);

    private static Dictionary<int, IReadOnlyList<CardCandidate>> Parse(string text)
    {
        // "등급/세트=번호 목록" 줄을 카드 ID로 펼쳐 등급끼리 모으기
        return text.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)
            .Select(line => line.Split('/', '='))
            .GroupBy(parts => int.Parse(parts[0]))
            .ToDictionary(lines => lines.Key, lines => (IReadOnlyList<CardCandidate>)lines
                .SelectMany(parts => parts[2].Split(',').Select(number => new CardCandidate($"{parts[1]}-{number}", true)))
                .ToArray());
    }
}
