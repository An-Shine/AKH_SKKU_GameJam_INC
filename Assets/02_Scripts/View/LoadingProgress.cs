// 새 게임을 준비하는 단계와 그 단계에서 받은 수
public readonly struct LoadingProgress
{
    public LoadingProgress(LoadingStep step, int count, int total)
    {
        // 받은 값 저장
        Step = step;
        Count = count;
        Total = total;
    }

    public LoadingStep Step { get; }

    public int Count { get; }

    public int Total { get; }

    // 0부터 1까지
    public float Ratio => Total == 0 ? 0f : (float)Count / Total;
}

// 새 게임을 준비하는 단계
public enum LoadingStep
{
    // 새 게임 준비가 아님
    None,

    // 등급별 카드 목록
    Cards,

    // 뽑힌 카드의 시세
    Prices,

    // 첫 팩의 카드 그림
    Images
}
