using System;
using System.Collections.Generic;

// 기획 표 packs의 한 줄 (이 이슈에서는 등급별 수록 종류 수만)
public sealed class PackSpec
{
    private readonly Dictionary<int, int> _cardCountByGrade;

    // cardCountByGrade: 등급 → 그 등급 수록 종류 수
    public PackSpec(IReadOnlyDictionary<int, int> cardCountByGrade)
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
    }

    public IReadOnlyDictionary<int, int> CardCountByGrade => _cardCountByGrade;
}
