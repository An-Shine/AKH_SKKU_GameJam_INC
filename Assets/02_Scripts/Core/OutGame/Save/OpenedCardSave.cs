// 팩에서 나온 카드 한 장의 저장 데이터
public sealed class OpenedCardSave
{
    public CardSave Card { get; set; }

    public int Grade { get; set; }

    public bool IsHit { get; set; }
}
