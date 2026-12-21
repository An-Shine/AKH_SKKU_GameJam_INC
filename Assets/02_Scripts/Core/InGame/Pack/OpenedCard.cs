// 팩에서 나온 카드 한 장 (카드, 등급, 히트 카드 여부)
public readonly struct OpenedCard
{
    public OpenedCard(CardCandidate card, int grade, bool isHit)
    {
        // 값 저장
        Card = card;
        Grade = grade;
        IsHit = isHit;
    }

    public CardCandidate Card { get; }

    public int Grade { get; }

    public bool IsHit { get; }
}
