using System;

// 팩의 현재 히트 확률 계산 (기본 + 보관 수 × 보관 가중치 + 추가 보너스, 1을 넘으면 1)
public static class PackHitChance
{
    // 현재 히트 확률
    public static decimal Current(decimal baseHitChance, int keptCount, decimal keepWeight, decimal extraBonus)
    {
        // 입력 범위 검사
        if (baseHitChance < 0m || baseHitChance > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(baseHitChance), baseHitChance, "기본 히트 확률은 0~1");
        }
        if (keptCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(keptCount), keptCount, "보관 수는 0 이상");
        }
        if (keepWeight < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(keepWeight), keepWeight, "보관 가중치는 0 이상");
        }
        if (extraBonus < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(extraBonus), extraBonus, "추가 보너스는 0 이상");
        }

        // 기본 + 보관 보너스 + 추가 보너스 합산
        var chance = baseHitChance + keptCount * keepWeight + extraBonus;

        // 1을 넘으면 1로 자르기
        return Math.Min(chance, 1m);
    }
}
