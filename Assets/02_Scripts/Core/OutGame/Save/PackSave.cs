using System.Collections.Generic;

// 팩 하나의 저장 데이터
public sealed class PackSave
{
    public decimal Price { get; set; }

    public decimal? UnlockCost { get; set; }

    // 앞의 카드마다 하나를 고르는 등급 표
    public List<int> FrontGrades { get; set; }

    public int NormalGrade { get; set; }

    public int HitGrade { get; set; }

    public decimal BaseHitChance { get; set; }

    // 등급 → 수록 카드
    public Dictionary<int, List<CardSave>> CardsByGrade { get; set; }

    // 등급 → 도감 칸 수, 수록 카드를 모두 등록하는 팩이면 null
    public Dictionary<int, int> DexCountByGrade { get; set; }
}
