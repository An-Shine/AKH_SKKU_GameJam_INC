using System;

// 도감 등록 종류 수 문턱과 누적 추가 지급액
public readonly struct PassiveIncomeTier
{
    public PassiveIncomeTier(int registeredCount, decimal extraAmount)
    {
        // 음수 문턱과 추가 금액 및 센트 미만 값 거부
        if (registeredCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(registeredCount));
        }
        if (extraAmount < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(extraAmount));
        }
        if (decimal.Round(extraAmount, 2) != extraAmount)
        {
            throw new ArgumentException("추가 금액은 센트 단위", nameof(extraAmount));
        }

        // 유효한 문턱과 추가 금액 저장
        RegisteredCount = registeredCount;
        ExtraAmount = extraAmount;
    }

    public int RegisteredCount { get; }
    public decimal ExtraAmount { get; }
}
