using System.Globalization;

// 달러 금액과 판매 보너스 비율 표시
public static class MoneyText
{
    public static string Format(decimal value)
    {
        // 쉼표와 소수점 두 자리의 문화권 고정 표기
        return "$" + value.ToString("N2", CultureInfo.InvariantCulture);
    }

    public static string FormatBonus(decimal rate)
    {
        // 0.2를 +20%로 표기
        return "+" + (rate * 100m).ToString("0.#", CultureInfo.InvariantCulture) + "%";
    }
}
