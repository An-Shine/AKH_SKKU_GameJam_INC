using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// 빌드에 넣어 둔 카드 시세
public static class CardPrices
{
    // 카드 ID → 달러 시세, 시세가 없는 카드는 빠짐
    public static IReadOnlyDictionary<string, decimal> ById { get; } = Parse(CardPriceData.Text);

    private static Dictionary<string, decimal> Parse(string text)
    {
        // "세트=번호:시세 목록" 줄을 카드 ID → 시세로 펼치기
        return text.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)
            .Select(line => line.Split('='))
            .SelectMany(parts => parts[1].Split(',').Select(entry => entry.Split(':'))
                .Select(entry => (Id: $"{parts[0]}-{entry[0]}", Price: decimal.Parse(entry[1], CultureInfo.InvariantCulture))))
            .ToDictionary(card => card.Id, card => card.Price);
    }
}
