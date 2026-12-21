using System;

// 자동 처리 해금과 이번 판 진행 상태 관리
public sealed class GameProgress
{
    private readonly PackPrice _autoProcessPack;
    private readonly decimal _salesEndingAmount;

    public GameProgress(PackPrice autoProcessPack, decimal salesEndingAmount)
    {
        // 양수 판매 목표와 대상 팩 해금 금액 검사
        if (salesEndingAmount <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(salesEndingAmount));
        }
        PackUnlock.IsUnlocked(autoProcessPack, 0m);
        _autoProcessPack = autoProcessPack;
        _salesEndingAmount = salesEndingAmount;
    }

    public bool IsAutoProcessUnlocked(decimal totalSales)
    {
        // 대상 팩의 해금 판정과 같은 판매액 기준 사용
        return PackUnlock.IsUnlocked(_autoProcessPack, totalSales);
    }
}
