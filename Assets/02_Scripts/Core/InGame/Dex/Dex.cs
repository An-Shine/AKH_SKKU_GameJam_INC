using System;
using System.Collections.Generic;
using System.Linq;

// 도감 등록과 판매 바구니 상태
public sealed class Dex
{
    private readonly HashSet<string> _registeredIds = new HashSet<string>(StringComparer.Ordinal);
    private readonly List<OpenedCard> _sellBasket = new List<OpenedCard>();

    public IReadOnlyCollection<string> RegisteredIds => _registeredIds.ToArray();

    public IReadOnlyList<OpenedCard> SellBasket => _sellBasket.AsReadOnly();

    // 저장된 등록과 바구니 되돌리기
    internal void Restore(IReadOnlyList<string> registeredIds, IReadOnlyList<OpenedCard> sellBasket)
    {
        // 등록과 바구니 복사
        _registeredIds.UnionWith(registeredIds);
        _sellBasket.AddRange(sellBasket);
    }

    public void ClearSellBasket()
    {
        // 정산된 바구니만 제거하고 등록 상태 유지
        _sellBasket.Clear();
    }

    public bool IsRegistered(string cardId)
    {
        // 카드 ID 기준 전역 등록 조회
        return cardId != null && _registeredIds.Contains(cardId);
    }

    // 팩의 한 등급에서 등록한 카드 수
    public int RegisteredCount(PackCardList cards, int grade)
    {
        // 목록 없음 거부
        if (cards == null)
        {
            throw new ArgumentNullException(nameof(cards));
        }

        return cards.CardsOf(grade).Count(card => IsRegistered(card.Id));
    }

    // 아직 등록하지 않았고 그 등급의 도감 칸이 남은 카드인지 여부
    public bool CanRegister(PackCardList cards, OpenedCard card)
    {
        return RegisteredCount(cards, card.Grade) < cards.DexCountOf(card.Grade) && !IsRegistered(card.Card.Id);
    }

    public bool IsPackComplete(PackCardList cards)
    {
        // 목록 없음 거부
        if (cards == null)
        {
            throw new ArgumentNullException(nameof(cards));
        }

        // 빈 도감을 완성으로 보상하는 상태 방지
        var grades = Enumerable.Range(1, 8).Where(grade => cards.DexCountOf(grade) > 0).ToList();
        if (grades.Count == 0)
        {
            throw new ArgumentException("도감 칸이 없는 팩", nameof(cards));
        }

        // 등급마다 정한 칸을 모두 채웠는지 검사
        return grades.All(grade => RegisteredCount(cards, grade) >= cards.DexCountOf(grade));
    }

    public void Register(PackCardList cards, OpenedCard card)
    {
        // 같은 카드와 꽉 찬 등급 거부
        if (!CanRegister(cards, card))
        {
            throw new InvalidOperationException("도감에 등록할 수 없는 카드");
        }

        _registeredIds.Add(card.Card.Id);
    }

    // 등록을 풀고 판매 바구니로 옮기기
    public void Unregister(OpenedCard card)
    {
        // 등록하지 않은 카드 거부
        if (!_registeredIds.Remove(card.Card.Id))
        {
            throw new InvalidOperationException("도감에 등록하지 않은 카드");
        }

        AddToSellBasket(card);
    }

    public void AddToSellBasket(OpenedCard card)
    {
        // 빈 카드 거부 후 바구니 뒤에 누적
        if (string.IsNullOrEmpty(card.Card.Id))
        {
            throw new ArgumentException("카드 ID 확인 필요", nameof(card));
        }

        _sellBasket.Add(card);
    }
}
