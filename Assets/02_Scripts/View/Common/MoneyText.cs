using System.Globalization;

// 달러 금액 표시
public static class MoneyText
{
    public static string Format(decimal value)
    {
        // 쉼표와 소수점 두 자리의 문화권 고정 표기
        return "$" + value.ToString("N2", CultureInfo.InvariantCulture);
    }
}
