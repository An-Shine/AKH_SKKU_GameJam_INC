using System;

// 뽑은 카드 중 시세가 가장 높은 한 장만 유지
public sealed class BestCardTracker
{
    public BestCard? Best { get; private set; }

    // 저장된 최고 카드 되돌리기
    internal void Restore(BestCard? best)
    {
        // 시세 비교 없이 기록 교체
        Best = best;
    }

    public void Record(OpenedCard card, decimal marketPrice)
    {
        // 불완전한 카드와 음수 가격을 기록 전에 거부
        if (string.IsNullOrEmpty(card.Card.Id) || card.Grade < 1 || card.Grade > 8)
        {
            throw new ArgumentException("유효한 카드 ID와 등급 필요", nameof(card));
        }
        if (marketPrice < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(marketPrice));
        }

        // 실제 시세 등급만 비교하고 동률은 먼저 뽑은 기록 유지
        if (card.Grade >= 5 && (!Best.HasValue || marketPrice > Best.Value.MarketPrice))
        {
            Best = new BestCard(card, marketPrice);
        }
    }
}
