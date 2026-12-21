using System;
using System.Collections.Generic;

// 보유금과 누적 판매액 및 결제된 팩 예약 관리
public sealed class Economy
{
    private readonly PackPrice[] _packPrices;
    private readonly Queue<int> _reservations = new Queue<int>();

    public Economy(decimal startingMoney, IReadOnlyList<PackPrice> packPrices)
    {
        // 시작 자금과 가격 목록 검사
        if (startingMoney < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(startingMoney));
        }
        if (packPrices == null)
        {
            throw new ArgumentNullException(nameof(packPrices));
        }
        if (packPrices.Count == 0)
        {
            throw new ArgumentException("팩 가격 목록 필요", nameof(packPrices));
        }

        // 유효한 가격과 첫 팩만 무조건 해금인 구성 복사
        _packPrices = new PackPrice[packPrices.Count];
        for (int index = 0; index < packPrices.Count; index++)
        {
            var pack = packPrices[index];
            if (pack.Price <= 0m || pack.UnlockCost < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(packPrices));
            }
            if ((index == 0 && pack.UnlockCost.HasValue) || (index > 0 && !pack.UnlockCost.HasValue))
            {
                throw new ArgumentException("첫 팩만 해금 금액 없음", nameof(packPrices));
            }
            _packPrices[index] = pack;
        }
        Money = startingMoney;
    }

    public decimal Money { get; private set; }

    public decimal TotalSales { get; private set; }

    public IReadOnlyList<int> Reservations => _reservations.ToArray();

    public void AddRegistrationBonus(decimal bonus)
    {
        // 등록 보너스는 보유금에만 반영
        if (bonus < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(bonus));
        }
        Money += bonus;
    }

    public decimal Settle(Dex dex, IReadOnlyDictionary<string, decimal> cardValues, IReadOnlyList<PackCardList> packCards, decimal completionBonusPerPack)
    {
        // 정산 전에 입력 목록과 설정 검사
        if (dex == null)
        {
            throw new ArgumentNullException(nameof(dex));
        }
        if (cardValues == null)
        {
            throw new ArgumentNullException(nameof(cardValues));
        }
        if (packCards == null)
        {
            throw new ArgumentNullException(nameof(packCards));
        }
        if (packCards.Count != _packPrices.Length)
        {
            throw new ArgumentException("가격표와 수록 목록 수 불일치", nameof(packCards));
        }
        if (completionBonusPerPack < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(completionBonusPerPack));
        }

        // 팩별 완성 수를 가산 보너스로 합산
        int completed = 0;
        foreach (var cards in packCards)
        {
            if (cards == null)
            {
                throw new ArgumentException("팩 수록 목록 없음", nameof(packCards));
            }
            if (dex.IsPackComplete(cards))
            {
                completed++;
            }
        }

        // 바구니 카드의 값을 모두 확인한 뒤 가치 합산
        decimal value = 0m;
        foreach (var card in dex.SellBasket)
        {
            if (!cardValues.TryGetValue(card.Card.Id, out decimal cardValue))
            {
                throw new ArgumentException("바구니 카드 가격 누락", nameof(cardValues));
            }
            if (cardValue < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(cardValues));
            }
            value += cardValue;
        }

        // 최종 합계 반올림과 두 잔액의 범위 확인 후 한 번에 반영
        decimal amount = Math.Round(value * (1m + completed * completionBonusPerPack), 2, MidpointRounding.AwayFromZero);
        decimal money = Money + amount;
        decimal totalSales = TotalSales + amount;
        Money = money;
        TotalSales = totalSales;
        dex.ClearSellBasket();
        return amount;
    }

    public bool IsUnlocked(int packIndex)
    {
        // 유효 인덱스의 누적 판매액 해금 판정
        ValidatePackIndex(packIndex);
        return PackUnlock.IsUnlocked(_packPrices[packIndex], TotalSales);
    }

    public bool TryBuy(int packIndex)
    {
        // 미해금과 잔액 부족이면 상태 변경 없이 중단
        if (!IsUnlocked(packIndex) || Money < _packPrices[packIndex].Price)
        {
            return false;
        }

        // 결제한 팩만 예약 뒤에 추가
        _reservations.Enqueue(packIndex);
        Money -= _packPrices[packIndex].Price;
        return true;
    }

    public bool TryTakeReservation(out int packIndex)
    {
        // 빈 예약의 실패 값 반환
        packIndex = -1;
        if (_reservations.Count == 0)
        {
            return false;
        }

        // 추가 결제 없이 가장 먼저 산 팩 출고
        packIndex = _reservations.Dequeue();
        return true;
    }

    public bool TryGrantFreePack(int basketCount, bool isBusy)
    {
        // 잘못된 바구니 수 거부
        if (basketCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(basketCount));
        }

        // 유휴 상태의 잔액 부족과 빈 바구니 및 빈 예약만 허용
        if (isBusy || Money >= _packPrices[0].Price || basketCount > 0 || _reservations.Count > 0)
        {
            return false;
        }

        // 금액 변경 없이 무료 레어 한 개 예약
        _reservations.Enqueue(0);
        return true;
    }

    private void ValidatePackIndex(int packIndex)
    {
        // 팩 목록 범위 검사
        if (packIndex < 0 || packIndex >= _packPrices.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(packIndex));
        }
    }
}
