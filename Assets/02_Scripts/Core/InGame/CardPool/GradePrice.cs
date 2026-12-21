using System;

// 등급 하나의 판매가 규칙 (고정가 등급, 또는 시세 등급과 기본 시세)
public readonly struct GradePrice
{
    // 1~4등급 고정가
    public static GradePrice Fixed(decimal price)
    {
        throw new NotImplementedException();
    }

    // 5~8등급, 시세를 하나도 못 받았을 때의 기본 시세
    public static GradePrice Market(decimal basePrice)
    {
        throw new NotImplementedException();
    }

    public bool IsFixed => throw new NotImplementedException();

    // 고정가, 또는 기본 시세
    public decimal Price => throw new NotImplementedException();
}