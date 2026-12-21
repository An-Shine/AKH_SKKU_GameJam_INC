using System;
using System.Collections.Generic;
using System.Linq;

// 도감 등록과 판매 바구니 분류 상태
public sealed class Dex
{
    private readonly HashSet<string> _registeredIds = new HashSet<string>(StringComparer.Ordinal);
    private readonly List<OpenedCard> _sellBasket = new List<OpenedCard>();

    public IReadOnlyCollection<string> RegisteredIds => _registeredIds.ToArray();

    public IReadOnlyList<OpenedCard> SellBasket => _sellBasket.AsReadOnly();

    public bool IsRegistered(string cardId)
    {
        // 카드 ID 기준 전역 등록 조회
        return cardId != null && _registeredIds.Contains(cardId);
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
