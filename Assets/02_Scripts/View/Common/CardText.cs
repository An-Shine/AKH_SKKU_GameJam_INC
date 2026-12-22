// 카드 아래에 보일 이름과 가격
public static class CardText
{
    public static string NameAndPrice(string cardId, decimal value)
    {
        // 이름 표에 없는 카드는 가격만
        var name = CardNames.Find(cardId);
        return name == null ? MoneyText.Format(value) : name + "\n" + MoneyText.Format(value);
    }
}
