using System;
using System.Collections.Generic;

// 팩별 수록 종류 수를 더해 등급별 카드풀 크기(N)를 내는 계산
public sealed class CardPoolSize
{
    private readonly Dictionary<int, int> _sizeByGrade = new Dictionary<int, int>();

    // packs: 팩마다 (등급 → 그 등급 수록 종류 수)
    public CardPoolSize(IReadOnlyList<IReadOnlyDictionary<int, int>> packs)
    {
        // 팩 목록 없음 거부
        if (packs == null)
        {
            throw new ArgumentNullException(nameof(packs));
        }

        // 팩마다 등급별 합계에 더하기
        foreach (var pack in packs)
        {
            AddPack(pack);
        }
    }

    public int SizeOf(int grade)
    {
        // 어느 팩에도 없는 등급은 0
        _sizeByGrade.TryGetValue(grade, out var size);
        return size;
    }

    // 팩 하나의 등급별 수록 종류 수를 합계에 더하기
    private void AddPack(IReadOnlyDictionary<int, int> pack)
    {
        // 빈 팩 줄 거부
        if (pack == null)
        {
            throw new ArgumentException("팩 목록에 null 팩이 있음", "packs");
        }

        foreach (var entry in pack)
        {
            // 음수 수록 종류 수 거부
            if (entry.Value < 0)
            {
                throw new ArgumentOutOfRangeException("packs", entry.Value, "수록 종류 수는 0 이상");
            }

            // 등급별 합계에 더하기
            _sizeByGrade.TryGetValue(entry.Key, out var sum);
            _sizeByGrade[entry.Key] = sum + entry.Value;
        }
    }
}