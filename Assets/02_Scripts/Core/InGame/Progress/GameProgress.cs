using System;

// 자동 처리 해금과 이번 판 진행 상태 관리
public sealed class GameProgress
{
    private readonly PackPrice _autoProcessPack;
    private readonly decimal _salesEndingAmount;

    public bool SalesEndingAchieved { get; private set; }
    public bool HasCleared { get; private set; }
    public GameMode Mode { get; private set; } = GameMode.Playing;
    public bool CanPlay => Mode == GameMode.Playing;

    public bool Evaluate(decimal totalSales, bool isIdle = true)
    {
        // 상태 변경 전에 판매액 범위와 진행 가능 상태 검사
        if (totalSales < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(totalSales));
        }
        if (!CanPlay)
        {
            return false;
        }

        // 판매 목표를 넘은 기록을 되돌리지 않고, 처리 중인 팩이 끝났을 때만 클리어
        SalesEndingAchieved |= totalSales >= _salesEndingAmount;
        if (isIdle && !HasCleared && SalesEndingAchieved)
        {
            HasCleared = true;
            Mode = GameMode.Ended;
            return true;
        }
        return false;
    }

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

    // 저장된 엔딩 달성 기록 되돌리기 (클리어 판정 없음)
    internal void Restore(bool salesEndingAchieved)
    {
        // 달성 기록만 반영하고 클리어는 다음 유휴 평가에 맡김
        SalesEndingAchieved = salesEndingAchieved;
    }

    public bool IsAutoProcessUnlocked(decimal totalSales)
    {
        // 대상 팩의 해금 판정과 같은 판매액 기준 사용
        return PackUnlock.IsUnlocked(_autoProcessPack, totalSales);
    }
}
