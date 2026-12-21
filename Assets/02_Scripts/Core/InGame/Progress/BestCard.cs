// 이번 판에서 뽑은 최고 카드의 식별 정보와 고정 시세
public readonly struct BestCard
{
    internal BestCard(OpenedCard card, decimal marketPrice)
    {
        Card = card.Card;
        Grade = card.Grade;
        MarketPrice = marketPrice;
    }

    public CardCandidate Card { get; }
    public int Grade { get; }
    public decimal MarketPrice { get; }
}
