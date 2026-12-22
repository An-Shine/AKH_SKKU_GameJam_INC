using System;
using System.Collections.Generic;
using System.Linq;

// 도감 등록과 판매 바구니 분류 상태
public sealed class Dex
{
    private readonly HashSet<string> _registeredIds = new HashSet<string>(StringComparer.Ordinal);
    private readonly List<OpenedCard> _sellBasket = new List<OpenedCard>();
    private readonly Dictionary<int, int> _keptCountByPack = new Dictionary<int, int>();
    private OpenedCard? _pendingHit;
    private int _pendingHitPackIndex;

    public IReadOnlyCollection<string> RegisteredIds => _registeredIds.ToArray();

    public IReadOnlyList<OpenedCard> SellBasket => _sellBasket.AsReadOnly();

    // 저장된 등록과 바구니 및 보관 수와 히트 대기 되돌리기 (등록 보너스 없음)
    internal void Restore(IReadOnlyList<string> registeredIds, IReadOnlyList<OpenedCard> sellBasket, IReadOnlyList<int> keptCounts,
        OpenedCard? pendingHit, int pendingHitPackIndex)
    {
        // 보너스 계산 없이 등록과 바구니 복사
        _registeredIds.UnionWith(registeredIds);
        _sellBasket.AddRange(sellBasket);

        // 팩 순서대로 보관 수 반영
        for (int packIndex = 0; packIndex < keptCounts.Count; packIndex++)
        {
            _keptCountByPack[packIndex] = keptCounts[packIndex];
        }

        // 선택 대기 히트와 출처 팩 반영
        _pendingHit = pendingHit;
        _pendingHitPackIndex = pendingHitPackIndex;
    }

    public void ClearSellBasket()
    {
        // 정산된 바구니만 제거하고 등록과 히트 상태 유지
        _sellBasket.Clear();
    }

    public OpenedCard? PendingHit => _pendingHit;

    public int? PendingHitPackIndex => _pendingHit.HasValue ? _pendingHitPackIndex : (int?)null;

    public int KeptCount(int packIndex)
    {
        // 팩 인덱스 검사 후 보관하지 않은 팩은 0 반환
        if (packIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(packIndex));
        }

        return _keptCountByPack.TryGetValue(packIndex, out int count) ? count : 0;
    }

    public bool TryResolveHit(bool keep)
    {
        // 대기 없는 재입력 거부
        if (!_pendingHit.HasValue)
        {
            return false;
        }

        // 출처 팩의 보관 수 증가 또는 바구니 누적
        if (keep)
        {
            _keptCountByPack[_pendingHitPackIndex] = KeptCount(_pendingHitPackIndex) + 1;
        }
        else
        {
            _sellBasket.Add(_pendingHit.Value);
        }

        // 완료한 선택 대기 해제
        _pendingHit = null;
        return true;
    }

    public bool IsRegistered(string cardId)
    {
        // 카드 ID 기준 전역 등록 조회
        return cardId != null && _registeredIds.Contains(cardId);
    }

    public bool IsPackComplete(PackCardList cards)
    {
        // 목록 없음 거부
        if (cards == null)
        {
            throw new ArgumentNullException(nameof(cards));
        }

        // 유효 등급 전체의 수록 ID를 전역 도감과 대조
        bool hasCards = false;
        for (int grade = 1; grade <= 8; grade++)
        {
            foreach (var card in cards.CardsOf(grade))
            {
                hasCards = true;
                if (!IsRegistered(card.Id))
                {
                    return false;
                }
            }
        }

        // 빈 목록을 완성으로 보상하는 상태 방지
        if (!hasCards)
        {
            throw new ArgumentException("수록 카드가 없는 팩", nameof(cards));
        }

        return true;
    }

    public decimal Receive(int packIndex, OpenedCard card, decimal cardValue, decimal registrationBonusRate)
    {
        // 상태 변경 전 입력 범위 검사
        if (packIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(packIndex));
        }

        if (cardValue < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(cardValue));
        }

        if (registrationBonusRate < 0m || registrationBonusRate > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(registrationBonusRate));
        }

        if (string.IsNullOrEmpty(card.Card.Id) || card.Grade < 1 || card.Grade > 8)
        {
            throw new ArgumentException("카드 ID와 등급 확인 필요", nameof(card));
        }

        // 선택 대기 중 새 카드로 기존 히트가 사라지는 상태 방지
        if (_pendingHit.HasValue)
        {
            throw new InvalidOperationException("히트 카드 보관 또는 판매 선택 필요");
        }

        // 히트는 신규 여부와 관계없이 무보너스 자동 등록 후 대기
        if (card.IsHit)
        {
            _registeredIds.Add(card.Card.Id);
            _pendingHit = card;
            _pendingHitPackIndex = packIndex;
            return 0m;
        }

        // 신규 등록 성공이면 비율만큼 보너스 반환
        if (_registeredIds.Add(card.Card.Id))
        {
            return cardValue * registrationBonusRate;
        }

        // 중복 카드는 기존 바구니 뒤에 누적
        _sellBasket.Add(card);
        return 0m;
    }
}
