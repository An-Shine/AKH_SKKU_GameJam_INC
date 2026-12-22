using System;

// 저장할 일과 지난 시간으로 지금 저장할지 판단
public sealed class SaveTiming
{
    private readonly decimal _minIntervalSeconds;
    private decimal _elapsedSeconds;
    private bool _hasSkippedSettle;

    public SaveTiming(decimal minIntervalSeconds)
    {
        // 음수 간격 거부
        if (minIntervalSeconds < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(minIntervalSeconds));
        }

        // 최소 간격 보관
        _minIntervalSeconds = minIntervalSeconds;
    }

    // 일어난 일을 알리고 지금 저장할지 반환
    public bool Notify(SaveTrigger trigger)
    {
        // 간격이 모자란 정산은 건너뛴 정산으로 기억
        if (trigger == SaveTrigger.Settled && _elapsedSeconds < _minIntervalSeconds)
        {
            _hasSkippedSettle = true;
            return false;
        }

        // 나머지는 지금 저장
        MarkSaved();
        return true;
    }

    // 지난 시간을 더하고 건너뛴 정산을 지금 저장할지 반환
    public bool Tick(decimal elapsedSeconds)
    {
        // 음수 시간 거부
        if (elapsedSeconds < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        }

        // 마지막 저장 뒤 지난 시간 누적
        _elapsedSeconds += elapsedSeconds;

        // 건너뛴 정산이 없거나 간격이 모자라면 대기
        if (!_hasSkippedSettle || _elapsedSeconds < _minIntervalSeconds)
        {
            return false;
        }

        // 건너뛴 정산을 지금 저장
        MarkSaved();
        return true;
    }

    // 지금을 마지막 저장으로 기록
    private void MarkSaved()
    {
        // 지난 시간과 건너뛴 정산 초기화
        _elapsedSeconds = 0m;
        _hasSkippedSettle = false;
    }
}
