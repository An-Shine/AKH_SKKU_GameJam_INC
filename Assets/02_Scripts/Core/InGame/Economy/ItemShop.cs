using System;
using System.Collections.Generic;
using System.Linq;

// 자판기 아이템의 단계별 가격과 효과 (2026-12-23 결정)
public static class ItemShop
{
    public const int ItemCount = 4;

    // 황금 저금통 한 단계가 자동 수익 지급마다 더하는 금액
    public const decimal IncomePerLevel = 5m;

    // 단골 손님 한 단계가 판매 금액에 더하는 비율
    public const decimal SaleBonusPerLevel = 0.05m;

    // 아이템 순서대로 1단계부터의 가격, 가격 수가 최대 단계
    private static readonly decimal[][] Prices =
    {
        new[] { 30m, 60m, 120m },
        new[] { 40m, 70m, 100m },
        new[] { 40m, 70m, 110m },
        new[] { 120m }
    };

    public static int MaxLevel(ShopItem item)
    {
        // 가격이 있는 단계까지 구매 가능
        return Prices[(int)item].Length;
    }

    // level: 지금 단계, 다음 단계의 가격이며 끝까지 샀으면 null
    public static decimal? NextPrice(ShopItem item, int level)
    {
        return level < MaxLevel(item) ? Prices[(int)item][level] : (decimal?)null;
    }

    // 행운의 부적을 반영한 앞 4장의 등급 표
    public static IReadOnlyList<int> FrontGrades(IReadOnlyList<int> frontGrades, int level)
    {
        if (level == 0)
        {
            return frontGrades;
        }

        // 단계마다 가장 낮은 등급 10%를 다음 등급과 가장 높은 등급에 5%씩 옮기려고 10칸 표를 20칸으로 늘리기
        var ordered = frontGrades.Distinct().OrderBy(grade => grade).ToArray();
        var grades = frontGrades.Concat(frontGrades).ToList();
        for (int i = 0; i < level; i++)
        {
            Replace(grades, ordered[0], ordered[Math.Min(1, ordered.Length - 1)]);
            Replace(grades, ordered[0], ordered[ordered.Length - 1]);
        }

        return grades;
    }

    // 피버 부스터를 반영한 Fever 천장, 0은 천장 없음
    public static int FeverLimit(int feverLimit, int level)
    {
        // 천장이 있던 팩은 적어도 한 번은 놓쳐야 확정
        return feverLimit == 0 ? 0 : Math.Max(1, feverLimit - level);
    }

    private static void Replace(List<int> grades, int from, int to)
    {
        // 남은 낮은 등급이 있을 때만 한 칸 교체
        int index = grades.IndexOf(from);
        if (index >= 0)
        {
            grades[index] = to;
        }
    }
}
