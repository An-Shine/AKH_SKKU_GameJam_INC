// 팩 하나의 그 판 가격과 해금 금액 (첫 팩은 해금 금액 없음)
public readonly struct PackPrice
{
    public PackPrice(decimal price, decimal? unlockCost)
    {
        // 가격과 해금 금액 담기
        Price = price;
        UnlockCost = unlockCost;
    }

    public decimal Price { get; }

    public decimal? UnlockCost { get; }
}
