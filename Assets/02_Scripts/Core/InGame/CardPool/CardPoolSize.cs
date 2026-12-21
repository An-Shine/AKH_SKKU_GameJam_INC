using System;
using System.Collections.Generic;

// 팩별 수록 종류 수를 더해 등급별 카드풀 크기(N)를 내는 계산
public sealed class CardPoolSize
{
    // packs: 팩마다 (등급 → 그 등급 수록 종류 수)
    public CardPoolSize(IReadOnlyList<IReadOnlyDictionary<int, int>> packs)
    {
        throw new NotImplementedException();
    }

    public int SizeOf(int grade)
    {
        throw new NotImplementedException();
    }
}