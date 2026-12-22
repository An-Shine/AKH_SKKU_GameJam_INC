using System;

// 기획 표 packs의 한 줄
public sealed class PackRow
{
    public PackRow(string name, PackSlots slots, PackSpec cards, decimal targetRatio, decimal? unlockMultiplier)
    {
        // 필수 구성 확인 후 저장
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Slots = slots ?? throw new ArgumentNullException(nameof(slots));
        Cards = cards ?? throw new ArgumentNullException(nameof(cards));
        TargetRatio = targetRatio;
        UnlockMultiplier = unlockMultiplier;
    }

    public string Name { get; }

    public PackSlots Slots { get; }

    // 등급별 수록 종류 수
    public PackSpec Cards { get; }

    // 기대값 ÷ 가격
    public decimal TargetRatio { get; }

    // 직전 팩 가격에 곱하는 값, 첫 팩은 null
    public decimal? UnlockMultiplier { get; }
}
