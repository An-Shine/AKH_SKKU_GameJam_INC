using System;
using System.Collections.Generic;
using System.Linq;

// 기획 표 packs의 등급별 카드풀 종류 수와 도감 칸 수
public sealed class PackSpec
{
    private readonly Dictionary<int, int> _cardCountByGrade;

    // cardCountByGrade: 등급 → 그 등급 수록 종류 수
    // dexCountByGrade: 등급 → 그 등급 도감 칸 수, 없으면 수록 카드 전부
    public PackSpec(IReadOnlyDictionary<int, int> cardCountByGrade, IReadOnlyDictionary<int, int> dexCountByGrade = null)
    {
        // 구성 표 없음 거부
        if (cardCountByGrade == null)
        {
            throw new ArgumentNullException(nameof(cardCountByGrade));
        }

        // 음수 수록 종류 수 거부하며 복사
        _cardCountByGrade = new Dictionary<int, int>();
        foreach (var pair in cardCountByGrade)
        {
            if (pair.Value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cardCountByGrade), pair.Value, $"{pair.Key}등급 수록 종류 수는 0 이상");
            }

            _cardCountByGrade[pair.Key] = pair.Value;
        }

        // 채울 수 없는 도감 칸 거부
        if (dexCountByGrade != null && dexCountByGrade.Any(pair => pair.Value < 0
            || pair.Value > (_cardCountByGrade.TryGetValue(pair.Key, out int count) ? count : 0)))
        {
            throw new ArgumentException("도감 칸은 0 이상, 수록 종류 수 이하", nameof(dexCountByGrade));
        }

        DexCountByGrade = dexCountByGrade;
    }

    public IReadOnlyDictionary<int, int> CardCountByGrade => _cardCountByGrade;

    // 없으면 null
    public IReadOnlyDictionary<int, int> DexCountByGrade { get; }
}
