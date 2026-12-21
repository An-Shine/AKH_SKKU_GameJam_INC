using System;
using System.Collections.Generic;
using System.Linq;

// 외부 기획 표에서 받은 자동 수익 간격과 금액 및 구간
public sealed class PassiveIncomeSpec
{
    public PassiveIncomeSpec(decimal intervalSeconds, decimal baseAmount, IReadOnlyList<PassiveIncomeTier> tiers)
    {
        // 간격과 기본 지급액의 단위 검사
        if (intervalSeconds <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(intervalSeconds));
        }
        if (baseAmount < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(baseAmount));
        }
        if (decimal.Round(baseAmount, 2) != baseAmount)
        {
            throw new ArgumentException("기본 금액은 센트 단위", nameof(baseAmount));
        }
        if (tiers == null)
        {
            throw new ArgumentNullException(nameof(tiers));
        }

        // 중복 문턱을 거부하고 외부 목록과 분리
        var copy = tiers.ToArray();
        var thresholds = new HashSet<int>();
        foreach (var tier in copy)
        {
            if (!thresholds.Add(tier.RegisteredCount))
            {
                throw new ArgumentException("등록 수 문턱 중복", nameof(tiers));
            }
        }
        IntervalSeconds = intervalSeconds;
        BaseAmount = baseAmount;
        Tiers = Array.AsReadOnly(copy);
    }

    public decimal IntervalSeconds { get; }
    public decimal BaseAmount { get; }
    public IReadOnlyList<PassiveIncomeTier> Tiers { get; }

    public decimal AmountFor(int registeredCount)
    {
        // 등록 종류 수 범위 검사
        if (registeredCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(registeredCount));
        }

        // 문턱을 충족한 모든 구간을 순서와 관계없이 누적
        decimal amount = BaseAmount;
        foreach (var tier in Tiers)
        {
            if (registeredCount >= tier.RegisteredCount)
            {
                amount += tier.ExtraAmount;
            }
        }
        return amount;
    }
}
