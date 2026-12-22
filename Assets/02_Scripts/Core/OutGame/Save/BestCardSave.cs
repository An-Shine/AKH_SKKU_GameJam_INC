// 최고 카드의 저장 데이터
public sealed class BestCardSave
{
    public CardSave Card { get; set; }

    public int Grade { get; set; }

    public decimal MarketPrice { get; set; }
}
