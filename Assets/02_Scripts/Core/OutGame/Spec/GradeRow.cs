using System;

// 기획 표 grades의 한 줄
public sealed class GradeRow
{
    public GradeRow(int grade, string rarity, string label, string displayColor, GradePrice price)
    {
        // 표시와 검색에 쓰는 글자 확인 후 저장
        Grade = grade;
        Rarity = rarity ?? throw new ArgumentNullException(nameof(rarity));
        Label = label ?? throw new ArgumentNullException(nameof(label));
        DisplayColor = displayColor ?? throw new ArgumentNullException(nameof(displayColor));
        Price = price;
    }

    public int Grade { get; }

    // TCGdex 검색에 쓰는 원문
    public string Rarity { get; }

    public string Label { get; }

    public string DisplayColor { get; }

    // 고정가, 또는 시세 등급의 기본 시세
    public GradePrice Price { get; }
}
