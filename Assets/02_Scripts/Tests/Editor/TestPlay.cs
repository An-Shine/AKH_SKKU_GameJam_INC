// 테스트에서 등록할 수 있는 카드는 등록하고 나머지는 파는 진행 도우미
public static class TestPlay
{
    public static bool ProcessNext(this Game game)
    {
        // 다음 카드를 등록할 수 있으면 등록, 아니면 판매
        return game.TryProcessNextCard(game.CanRegisterNextCard);
    }

    public static void Receive(this Dex dex, PackCardList cards, OpenedCard card)
    {
        // 돈을 바꾸지 않고 도감이나 바구니로만 분류
        if (dex.CanRegister(cards, card))
        {
            dex.Register(cards, card);
        }
        else
        {
            dex.AddToSellBasket(card);
        }
    }
}
