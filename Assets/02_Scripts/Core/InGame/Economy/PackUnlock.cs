using System;

// 누적 판매액으로 팩 해금 판정
public static class PackUnlock
{
    public static bool IsUnlocked(PackPrice pack, decimal totalSales)
    {
        // 음수 판매액과 해금 금액 거부
        if (totalSales < 0m || pack.UnlockCost < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(totalSales), "판매액과 해금 금액은 0 이상");
        }

        // 첫 팩 또는 누적 판매액이 해금 금액에 도달한 팩 판정
        return !pack.UnlockCost.HasValue || totalSales >= pack.UnlockCost.Value;
    }
}
