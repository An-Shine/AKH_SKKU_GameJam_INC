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

    private void ValidatePackIndex(int packIndex)
    {
        // 팩 목록 범위 검사
        if (packIndex < 0 || packIndex >= _packPrices.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(packIndex));
        }
    }
}
