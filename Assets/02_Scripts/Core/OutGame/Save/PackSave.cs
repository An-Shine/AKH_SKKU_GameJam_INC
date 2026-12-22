using System.Collections.Generic;

// 팩 하나의 저장 데이터
public sealed class PackSave
{
    public decimal Price { get; set; }

    public decimal? UnlockCost { get; set; }

    public List<int> FixedGrades { get; set; }

    public int NormalGrade { get; set; }

    public int HitGrade { get; set; }

    public decimal BaseHitChance { get; set; }

    // 등급 → 수록 카드
    public Dictionary<int, List<CardSave>> CardsByGrade { get; set; }
}
