using System;
using System.Collections.Generic;

// 검사를 마친 기획 표 전체
public sealed class GameSpec
{
    public GameSpec(IReadOnlyList<PackRow> packs, IReadOnlyList<GradeRow> grades, SettingsSpec settings, PassiveIncomeSpec passiveIncome)
    {
        // 빠진 표 거부 후 저장
        Packs = packs ?? throw new ArgumentNullException(nameof(packs));
        Grades = grades ?? throw new ArgumentNullException(nameof(grades));
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        PassiveIncome = passiveIncome ?? throw new ArgumentNullException(nameof(passiveIncome));
    }

    // 해금 순서
    public IReadOnlyList<PackRow> Packs { get; }

    // 1~8등급 순서
    public IReadOnlyList<GradeRow> Grades { get; }

    public SettingsSpec Settings { get; }

    public PassiveIncomeSpec PassiveIncome { get; }
}
