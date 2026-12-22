using System;

using System.Linq;

// 한 판의 팩 슬롯과 수록 목록 및 계산된 가격 연결
public sealed class GamePack
{
    public GamePack(PackSlots slots, PackCardList cards, PackPrice price)
    {
        // 필수 구성과 고정 슬롯 수 검사
        if (slots == null)
        {
            throw new ArgumentNullException(nameof(slots));
        }
        if (cards == null)
        {
            throw new ArgumentNullException(nameof(cards));
        }
        if (slots.FixedGrades.Count != 4)
        {
            throw new ArgumentException("고정 슬롯은 4개", nameof(slots));
        }

        // 모든 슬롯이 실제 수록된 유효 등급을 사용하는지 검사
        foreach (int grade in slots.FixedGrades.Concat(new[] { slots.NormalGrade, slots.HitGrade }))
        {
            if (grade < 1 || grade > 8 || cards.CardsOf(grade).Count == 0)
            {
                throw new ArgumentException("슬롯 등급과 수록 카드 불일치", nameof(slots));
            }
        }

        // 외부 고정 슬롯 배열 변경과 분리한 구성 보관
        Slots = new PackSlots(slots.FixedGrades.ToArray(), slots.NormalGrade, slots.HitGrade, slots.BaseHitChance,
            slots.FeverLimit);
        Cards = cards;
        Price = price;
    }

    public PackSlots Slots { get; }

    public PackCardList Cards { get; }

    public PackPrice Price { get; }
}
