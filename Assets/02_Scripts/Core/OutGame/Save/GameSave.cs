using System.Collections.Generic;

// 한 판의 저장 데이터
public sealed class GameSave
{
    public List<PackSave> Packs { get; set; }

    // 카드 ID → 판매가
    public Dictionary<string, decimal> CardValues { get; set; }

    public decimal RegistrationBonusRate { get; set; }

    public decimal CompletionBonusPerPack { get; set; }

    public decimal KeptHitWeight { get; set; }

    public decimal SalesEndingAmount { get; set; }

    // 0부터 셈
    public int TutorialHitPackIndex { get; set; }

    // 0부터 셈
    public int AutoProcessPackIndex { get; set; }
}
