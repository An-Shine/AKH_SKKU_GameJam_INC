using System;
using System.Collections.Generic;
using System.Linq;

// 팩 하나를 열어 카드 5장 내기 (앞 4장은 등급 표, 5번째는 히트 슬롯)
public static class PackOpener
{
    // 히트 판정 난수 해상도 (random.Next(HitRollResolution), 0.01%p 단위)
    public const int HitRollResolution = 10000;

    // 수록하지 않은 카드가 나오는 첫 팩의 순서 (0부터, 유니크 팩)
    public const int FirstUnknownPackOrder = 2;

    // 아직 안 나온 카드부터 주는 첫 팩의 순서 (0부터, 레전더리 팩)
    public const int FirstNoRepeatPackOrder = 3;

    // 평소 등급 몫에서 0.7%를 떼어 낸 판정 구간
    private const int UnknownRollStart = 9900;
    private const int UnknownRollEnd = 9970;

    // hitChance: 0~1 / drawnIds: 이미 나온 카드 ID, 주면 안 나온 카드부터 뽑아 기록
    public static IReadOnlyList<OpenedCard> Open(PackSlots slots, PackCardList cards, decimal hitChance, IRandomSource random, bool hasUnknown = false, ICollection<string> drawnIds = null)
    {
        // 슬롯 구성·수록 목록·난수 없음 거부
        if (slots == null)
        {
            throw new ArgumentNullException(nameof(slots));
        }

        if (cards == null)
        {
            throw new ArgumentNullException(nameof(cards));
        }

        if (random == null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        // 0~1 밖의 확률 거부
        if (hitChance < 0m || hitChance > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(hitChance), hitChance, "히트 확률은 0~1");
        }

        // 앞의 카드마다 등급 표에서 등급을 정한 뒤 그 등급 수록 카드 하나
        var opened = new List<OpenedCard>();
        for (int i = 0; i < PackSlots.FrontCardCount; i++)
        {
            var grade = slots.FrontGrades[random.Next(slots.FrontGrades.Count)];
            opened.Add(new OpenedCard(PickCard(cards, grade, random, drawnIds), grade, false));
        }

        // 히트 판정 (확률이 0이나 1이어도 늘 한 번 굴리기)
        var roll = random.Next(HitRollResolution);
        var isHit = roll < hitChance * HitRollResolution;
        if (hasUnknown && !isHit && roll >= UnknownRollStart && roll < UnknownRollEnd)
        {
            opened.Add(new OpenedCard(new CardCandidate(CardCandidate.UnknownId, false), slots.NormalGrade, false));
            return opened;
        }

        // 히트면 히트 등급, 아니면 평소 등급에서 카드 하나
        var hitSlotGrade = isHit ? slots.HitGrade : slots.NormalGrade;
        opened.Add(new OpenedCard(PickCard(cards, hitSlotGrade, random, drawnIds), hitSlotGrade, isHit));
        return opened;
    }

    // 기획 표의 팩 순서와 저장된 확정 사용 여부로 튜토리얼 히트 적용
    public static IReadOnlyList<OpenedCard> Open(PackSlots slots, PackCardList cards, decimal hitChance, IRandomSource random, int packOrder, int tutorialHitPackOrder, bool tutorialHitUsed, out bool tutorialHitConsumed, ICollection<string> drawnIds = null)
    {
        // 강제 확정으로 가려질 수 있는 입력 확률 범위 검사
        tutorialHitConsumed = false;
        if (hitChance < 0m || hitChance > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(hitChance), hitChance, "히트 확률은 0~1");
        }

        // 설정된 대상 팩의 미사용 확정만 히트 확률 1로 적용
        var forceHit = packOrder == tutorialHitPackOrder && !tutorialHitUsed;
        var opened = Open(slots, cards, forceHit ? 1m : hitChance, random, packOrder >= FirstUnknownPackOrder, packOrder >= FirstNoRepeatPackOrder ? drawnIds : null);

        // 개봉 성공 뒤 이번 호출의 확정 소비 알림
        tutorialHitConsumed = forceHit;
        return opened;
    }

    // 그 등급 수록 카드 하나 뽑기
    private static CardCandidate PickCard(PackCardList cards, int grade, IRandomSource random, ICollection<string> drawnIds)
    {
        // 수록 카드 없는 등급 거부
        var gradeCards = cards.CardsOf(grade);
        if (gradeCards.Count == 0)
        {
            throw new ArgumentException($"{grade}등급 수록 카드가 없음", nameof(cards));
        }

        // 기록을 받지 않으면 수록 목록에서 난수 index로 하나
        if (drawnIds == null)
        {
            return gradeCards[random.Next(gradeCards.Count)];
        }

        // 그 등급이 모두 나왔으면 기록을 지우고 처음부터
        var freshCards = gradeCards.Where(card => !drawnIds.Contains(card.Id)).ToList();
        if (freshCards.Count == 0)
        {
            foreach (var card in gradeCards)
            {
                drawnIds.Remove(card.Id);
            }

            freshCards.AddRange(gradeCards);
        }

        // 안 나온 카드 중 하나를 뽑아 기록
        var picked = freshCards[random.Next(freshCards.Count)];
        drawnIds.Add(picked.Id);
        return picked;
    }
}
