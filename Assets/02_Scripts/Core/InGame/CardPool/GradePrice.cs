using System;

// 등급 하나의 판매가 규칙 (고정가 등급, 또는 시세 등급의 기본 시세와 배율, 최저가)
public readonly struct GradePrice
{
    private GradePrice(bool isFixed, decimal price, decimal multiplier, decimal minPrice)
    {
        // 음수 가격 막기
        if (price < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(price), price, "가격은 0 이상");
        }

        // 0 이하 배율과 음수 최저가 막기
        if (multiplier <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(multiplier), multiplier, "배율은 0 초과");
        }

        if (minPrice < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(minPrice), minPrice, "최저가는 0 이상");
        }

        IsFixed = isFixed;
        Price = price;
        Multiplier = multiplier;
        MinPrice = minPrice;
    }

    // 1~4등급 고정가
    public static GradePrice Fixed(decimal price)
    {
        return new GradePrice(true, price, 1m, 0m);
    }

    // 5~8등급, 시세를 하나도 못 받았을 때의 기본 시세와 판매가 배율, 최저가
    public static GradePrice Market(decimal basePrice, decimal multiplier = 1m, decimal minPrice = 0m)
    {
        return new GradePrice(false, basePrice, multiplier, minPrice);
    }

    public bool IsFixed { get; }

    // 고정가, 또는 기본 시세
    public decimal Price { get; }

    // 시세에 곱해 판매가로 만드는 배율
    public decimal Multiplier { get; }

    // 시세 등급 판매가의 아래 끝
    public decimal MinPrice { get; }
}