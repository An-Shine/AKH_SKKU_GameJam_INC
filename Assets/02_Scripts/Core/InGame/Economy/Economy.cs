using System;
using System.Collections.Generic;

// 보유금과 누적 판매액 및 결제된 팩 예약 관리
public sealed class Economy
{
    // 뜯지 않은 팩을 모두 합친 예약 상한
    public const int MaxReservations = 5;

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

    public decimal IncomeRemainderSeconds { get; private set; }

    // 저장된 판매액과 이월 시간 및 예약 되돌리기 (결제 없음, 보유금은 생성자로 받음)
    internal void Restore(decimal totalSales, decimal incomeRemainderSeconds, IReadOnlyList<int> reservations)
    {
        // 판매액과 이월 시간 반영
        TotalSales = totalSales;
        IncomeRemainderSeconds = incomeRemainderSeconds;

        // 산 순서대로 결제 없이 예약 추가
        foreach (int packIndex in reservations)
        {
            _reservations.Enqueue(packIndex);
        }
    }

    // extraPerInterval: 등록 수와 관계없이 지급마다 더하는 금액
    public decimal Tick(decimal elapsedSeconds, int registeredCount, PassiveIncomeSpec spec, decimal extraPerInterval = 0m)
    {
        // 시간과 기획 표 검사 후 현재 등록 수의 지급 단가 계산
        if (elapsedSeconds < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        }
        if (spec == null)
        {
            throw new ArgumentNullException(nameof(spec));
        }
        decimal perInterval = spec.AmountFor(registeredCount) + extraPerInterval;

        // 완료된 시간만 간격 수로 환산하고 나머지 이월
        decimal accumulated = IncomeRemainderSeconds + elapsedSeconds;
        decimal remainder = accumulated % spec.IntervalSeconds;
        decimal intervals = (accumulated - remainder) / spec.IntervalSeconds;
        decimal paid = intervals * perInterval;
        decimal money = Money + paid;

        // 모든 계산 성공 뒤 보유금과 이월 시간만 반영
        Money = money;
        IncomeRemainderSeconds = remainder;
        return paid;
    }

    public void AddRegistrationBonus(decimal bonus)
    {
        // 등록 보너스는 보유금에만 반영
        if (bonus < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(bonus));
        }
        Money += bonus;
    }

    // extraBonusRate: 도감 완성 보너스에 더하는 비율
    public decimal Settle(Dex dex, IReadOnlyDictionary<string, decimal> cardValues, IReadOnlyList<PackCardList> packCards, decimal completionBonusPerPack, decimal extraBonusRate = 0m)
    {
        // 두 잔액의 범위 확인 후 한 번에 반영
        decimal amount = AmountOf(dex, cardValues, packCards, completionBonusPerPack, extraBonusRate);
        decimal money = Money + amount;
        decimal totalSales = TotalSales + amount;
        Money = money;
        TotalSales = totalSales;
        dex.ClearSellBasket();
        return amount;
    }

    // 상태를 바꾸지 않고 지금 정산하면 받을 금액 계산
    public decimal AmountOf(Dex dex, IReadOnlyDictionary<string, decimal> cardValues, IReadOnlyList<PackCardList> packCards, decimal completionBonusPerPack, decimal extraBonusRate = 0m)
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

        // 최종 합계만 센트 단위로 반올림
        return Math.Round(value * (1m + completed * completionBonusPerPack + extraBonusRate), 2, MidpointRounding.AwayFromZero);
    }

    public bool IsUnlocked(int packIndex)
    {
        // 유효 인덱스의 누적 판매액 해금 판정
        ValidatePackIndex(packIndex);
        return PackUnlock.IsUnlocked(_packPrices[packIndex], TotalSales);
    }

    public bool TryBuy(int packIndex)
    {
        // 미해금과 잔액 부족 및 가득 찬 예약이면 상태 변경 없이 중단
        if (!IsUnlocked(packIndex) || Money < _packPrices[packIndex].Price || _reservations.Count >= MaxReservations)
        {
            return false;
        }

        // 결제한 팩만 예약 뒤에 추가
        _reservations.Enqueue(packIndex);
        Money -= _packPrices[packIndex].Price;
        return true;
    }

    public bool TrySpend(decimal amount)
    {
        // 잔액 부족이면 상태 변경 없이 중단
        if (Money < amount)
        {
            return false;
        }

        Money -= amount;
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

    private void ValidatePackIndex(int packIndex)
    {
        // 팩 목록 범위 검사
        if (packIndex < 0 || packIndex >= _packPrices.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(packIndex));
        }
    }
}
