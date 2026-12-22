// 기획 표 settings의 단일 수치
public sealed class SettingsSpec
{
    public decimal StartingMoneyMultiplier { get; set; }
    public decimal RegistrationBonusRate { get; set; }
    public decimal KeptHitWeight { get; set; }
    public decimal CompletionBonusPerPack { get; set; }
    public decimal SalesEndingMultiplier { get; set; }

    // 팩 인덱스는 0부터 셈
    public int AutoProcessPackIndex { get; set; }
    public int TutorialHitPackIndex { get; set; }

    public decimal AutoProcessSpeed { get; set; }
    public int ApiConcurrency { get; set; }
    public decimal ApiTimeoutSeconds { get; set; }
    public int PriceDisplayMinGrade { get; set; }
    public decimal SaveMinIntervalSeconds { get; set; }
    public int PasswordMinLength { get; set; }
}
