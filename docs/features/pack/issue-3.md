# 이슈 3. 판마다 정하는 금액

- 기준: [issues.md](issues.md) 이슈 3
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Pack/PackPricingTests.cs

## 시그니처

```csharp
// Assets/02_Scripts/Core/InGame/Pack/PackPricing.cs
// 그 판의 팩 가격·해금 금액·판매 엔딩 금액·시작 자금 계산 (모두 센트 반올림, 0.5센트 올림)
public static class PackPricing
{
    // 팩 가격 = 기대값 ÷ 목표 비율
    public static decimal Price(decimal expectedValue, decimal targetRatio);
    // 해금 금액 = 직전 팩 가격 × 해금 배수
    public static decimal UnlockCost(decimal previousPrice, decimal unlockMultiplier);
    // 판매 엔딩 금액 = 미스틱 팩 가격 × 판매 엔딩 배수
    public static decimal SalesEnding(decimal mysticPrice, decimal salesEndingMultiplier);
    // 시작 자금 = 레어 팩 가격 × 시작 자금 배수
    public static decimal StartingMoney(decimal rarePrice, decimal startingMoneyMultiplier);
    // 팩 순서대로 가격과 해금 금액 (세 목록은 같은 길이, unlockMultipliers[0]은 쓰지 않음)
    public static IReadOnlyList<PackPrice> PriceAll(IReadOnlyList<decimal> expectedValues, IReadOnlyList<decimal> targetRatios, IReadOnlyList<decimal> unlockMultipliers);
}
```

```csharp
// Assets/02_Scripts/Core/InGame/Pack/PackPrice.cs
// 팩 하나의 그 판 가격과 해금 금액 (첫 팩은 해금 금액 없음)
public readonly struct PackPrice
{
    public PackPrice(decimal price, decimal? unlockCost);
    public decimal Price { get; }
    public decimal? UnlockCost { get; }
}
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| `PackPricing.Price(...)` | `targetRatio`가 0 이하 | `ArgumentOutOfRangeException` |
| `PackPricing.PriceAll(...)` | `expectedValues`·`targetRatios`·`unlockMultipliers` 중 하나가 null | `ArgumentNullException` |
| `PackPricing.PriceAll(...)` | 세 목록의 길이가 다름 | `ArgumentException` |
| `PackPricing.PriceAll(...)` | 목표 비율 중 0 이하가 있음 | `ArgumentOutOfRangeException` (`Price`와 같음) |
| `PackPricing.PriceAll(...)` | 빈 목록 | 예외 없이 빈 목록 |

- `PackPricing`, `Price`, `UnlockCost`, `SalesEnding`, `StartingMoney`, `PriceAll`, `PackPrice`, `PackPrice.Price`, `PackPrice.UnlockCost`는 기획서·이슈에 없어 새로 지은 이름이다.
- 기존 `PackSpec`, `PackSlots`, `PackCardList`, `PackValue`는 바꾸지 않는다. 기대값은 이슈 2의 `PackValue.Expected` 결과를 `decimal`로 받는다. 목표 비율·해금 배수는 이슈 2의 결정대로 `PackSlots`에 넣지 않고 매개변수로 받는다.
- 반올림은 issues.md 머리말 결정을 따른다: `Math.Round(값, 2, MidpointRounding.AwayFromZero)`. `UnlockCost`는 받은 직전 팩 가격에 배수를 곱한 뒤 반올림한다. `PriceAll`은 반올림한 직전 팩 가격을 `UnlockCost`에 넘긴다.
- `PriceAll`의 세 목록은 기획 표 `packs`의 줄 순서(레어~미스틱)와 같은 길이다. 첫 팩 해금 배수는 기획서 8의 「시작」이라 값이 없으므로 `unlockMultipliers[0]`은 읽지 않는다(Data는 0을 넣으면 된다).
- 미스틱·레어가 몇 번째 팩인지는 Core가 정하지 않는다. `SalesEnding`, `StartingMoney`는 그 팩 가격을 받는다. 판매 엔딩 배수(83)·시작 자금 배수(5)는 기획 표 `settings`에서 오므로 매개변수로 받는다.
- 음수 기대값·가격·배수 검사는 하지 않는다(기획 표 검사는 Data). 0으로 나누기만 막는다.

## 테스트 시나리오

### PackPricing

- [x] [정상] PackPricing.Price — 기대값 0.978m, 목표 비율 1.34m이면 0.73m이다 (AC-1)
- [x] [정상] PackPricing.UnlockCost — 직전 팩 가격 0.73m, 해금 배수 12.5m이면 9.13m이다 (AC-2)
- [x] [정상] PackPricing.SalesEnding — 미스틱 팩 가격 40.13m, 판매 엔딩 배수 83m이면 3330.79m이다 (AC-3)
- [x] [정상] PackPricing.StartingMoney — 레어 팩 가격 0.73m, 시작 자금 배수 5m이면 3.65m이다 (AC-4)
- [x] [정상] PackPricing.PriceAll — 기대값 1.34, 2.54, 6.30, 12.30, 23.80, 목표 비율 1.34, 1.27, 1.26, 1.23, 1.19, 해금 배수 0, 12.5, 22.7, 46.3, 65.2이면 Price가 차례로 1.00m, 2.00m, 5.00m, 10.00m, 20.00m이다 (AC-5)
- [x] [정상] PackPricing.PriceAll — 같은 준비면 첫 팩의 UnlockCost는 null이다 (AC-5)
- [x] [정상] PackPricing.PriceAll — 같은 준비면 2~5번째 팩의 UnlockCost가 차례로 12.50m, 45.40m, 231.50m, 652.00m이다 (AC-5)
- [x] [경계] PackPricing.PriceAll — 기대값 0.978, 2.54, 목표 비율 1.34, 1.27, 해금 배수 0, 12.5이면 2번째 팩의 UnlockCost는 반올림한 직전 가격 0.73으로 낸 9.13m이다(반올림 전 0.72985로 내면 9.12) (추가)
- [x] [경계] PackPricing.Price — 기대값 0.01m, 목표 비율 2m이면 0.005를 올려 0.01m이다 (추가)
- [x] [경계] PackPricing.PriceAll — 세 목록이 모두 비었으면 빈 목록이다 (추가)
- [x] [예외] PackPricing.Price — 목표 비율 0m이면 ArgumentOutOfRangeException이다 (추가)
- [x] [예외] PackPricing.PriceAll — expectedValues가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackPricing.PriceAll — targetRatios가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackPricing.PriceAll — unlockMultipliers가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackPricing.PriceAll — 기대값 5개, 목표 비율 4개, 해금 배수 5개면 ArgumentException이다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 기대값 $0.978, 목표 비율 1.34 → $0.73 | Price 정상 |
| AC-2 직전 $0.73 × 12.5 → $9.13 | UnlockCost 정상 |
| AC-3 미스틱 $40.13 × 83 → $3,330.79 | SalesEnding 정상 |
| AC-4 레어 $0.73 × 5 → $3.65 | StartingMoney 정상 |
| AC-5 첫 팩은 해금 금액 없음, 나머지는 바로 앞 팩 가격으로 | PriceAll 정상 가격 / 첫 팩 null / 2~5번째 해금 금액, PriceAll 경계 반올림한 직전 가격 |

- 추가한 시나리오: 반올림한 직전 가격으로 해금 금액을 내는지(issues.md 머리말 결정), 0.5센트 올림, 빈 목록, 0으로 나누기 거부, null·길이 다른 목록 거부.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 7, 경계 3, 예외 5, 새 이름 PackPricing(Price, UnlockCost, SalesEnding, StartingMoney, PriceAll), PackPrice(Price, UnlockCost) |
| RED | OK | 새 테스트 15개 중 15개 실패(구현 없음 15), 기존 71개 통과 |
| GREEN | OK | 1번째 시도, 실패 15 → 0, 깨뜨려 보기(AwayFromZero → ToEven) 3개 실패 확인 |
| 검증 | OK | ✅ 5 |
| 리팩터 | OK | 고침 0, 건너뜀 1, 테스트 86 → 86 |

### 사람이 볼 것

- 새로 지은 이름: PackPricing, PackPricing.Price, PackPricing.UnlockCost, PackPricing.SalesEnding, PackPricing.StartingMoney, PackPricing.PriceAll, PackPrice, PackPrice.Price, PackPrice.UnlockCost
- 검증 제안 시나리오:
  - [예외] PackPricing.Price — 목표 비율 -1m이면 ArgumentOutOfRangeException이다 (AC-1)
  - [예외] PackPricing.PriceAll — 목표 비율 중 하나가 0m이면 ArgumentOutOfRangeException이다 (AC-5)
  - [예외] PackPricing.PriceAll — 해금 배수 목록 길이만 다르면 ArgumentException이다 (AC-5)
  - [경계] PackPricing.PriceAll — 첫 팩 해금 배수가 99m이어도 첫 팩 UnlockCost는 null이다 (AC-5)
  - [경계] PackPricing.UnlockCost — 0.73 × 12.48 = 9.1104면 9.11이다 (AC-2)
- 리팩터 건너뜀: UnlockCost·SalesEnding·StartingMoney의 "곱한 뒤 반올림" 식이 같지만 합치면 public 시그니처가 바뀜
