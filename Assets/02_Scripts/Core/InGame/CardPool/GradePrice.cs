using System;

// 등급 하나의 판매가 규칙 (고정가 등급, 또는 시세 등급과 기본 시세)
public readonly struct GradePrice
{
    private GradePrice(bool isFixed, decimal price)
    {
        // 음수 가격 막기
        if (price < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(price), price, "가격은 0 이상");
        }

        IsFixed = isFixed;
        Price = price;
    }

    // 1~4등급 고정가
    public static GradePrice Fixed(decimal price)
    {
        return new GradePrice(true, price);
    }

    // 5~8등급, 시세를 하나도 못 받았을 때의 기본 시세
    public static GradePrice Market(decimal basePrice)
    {
        return new GradePrice(false, basePrice);
    }

    public bool IsFixed { get; }

    // 고정가, 또는 기본 시세
    public decimal Price { get; }
}