# 이슈 4. 카드 판매가

- 기준: [issues.md](issues.md) 이슈 4
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/CardPool/CardPricingTests.cs

## 시그니처

```csharp
// Assets/02_Scripts/Core/InGame/CardPool/GradePrice.cs
// 등급 하나의 판매가 규칙 (고정가 등급, 또는 시세 등급과 기본 시세)
public readonly struct GradePrice
{
    public static GradePrice Fixed(decimal price);       // 1~4등급
    public static GradePrice Market(decimal basePrice);  // 5~8등급
    public bool IsFixed { get; }
    public decimal Price { get; }   // 고정가, 또는 시세를 하나도 못 받았을 때의 기본 시세
}
```

```csharp
// Assets/02_Scripts/Core/InGame/CardPool/CardPricing.cs
// 카드 한 장의 판매가 정하기 (고정가 → 시세 → 카탈로그 시세 → 같은 등급 중앙값 → 기본 시세)
public static class CardPricing
{
    public static decimal Decide(GradePrice gradePrice, decimal? marketPrice, decimal? catalogPrice, IReadOnlyList<decimal> sameGradeMarketPrices);
}
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| `GradePrice.Fixed(price)` | `price`가 음수 | `ArgumentOutOfRangeException` |
| `GradePrice.Market(basePrice)` | `basePrice`가 음수 | `ArgumentOutOfRangeException` |
| `CardPricing.Decide(...)` | `sameGradeMarketPrices`가 null | `ArgumentNullException` |

- `GradePrice`, `Fixed`, `Market`, `CardPricing`, `Decide`는 기획서·이슈에 없어 새로 지은 이름이다.
- 이슈 1의 `GradeSpec`을 늘리지 않고 `GradePrice`를 따로 둔다. `GradeSpec` 생성자를 바꾸면 이슈 1 테스트를 고쳐야 해서다. Data가 기획 표 `grades` 한 줄로 둘을 함께 만든다.
- 고정가 등급과 시세 등급은 `Fixed`·`Market`로만 만든다. 고정가와 기본 시세가 둘 다 있거나 둘 다 없는 상태를 막는다.
- 이 카드의 시세와 카탈로그 시세는 없을 수 있어 `decimal?`로 받는다. `sameGradeMarketPrices`에는 그 판 같은 등급 카드 가운데 시세가 있는 카드의 시세만 담는다.
- 돈은 `decimal`이고 반올림하지 않는다(짝수 개 평균 $1.015도 그대로). 표시 반올림은 View가 정한다.
- 고정가 등급이면 시세·카탈로그·같은 등급 목록을 보지 않는다(목록 null 검사는 한다).

## 테스트 시나리오

### CardPricing

- [x] [정상] CardPricing.Decide — 고정가 $0.40 등급에 시세 $5.00이면 $0.40이다 (AC-1)
- [x] [정상] CardPricing.Decide — 시세 등급에 시세 $2.55면 $2.55다 (AC-2)
- [x] [정상] CardPricing.Decide — 시세 등급에 시세 없음, 카탈로그 시세 $3.00이면 $3.00이다 (AC-3)
- [x] [정상] CardPricing.Decide — 시세 등급에 시세·카탈로그 없음, 같은 등급 시세 $1.00, $2.00, $10.00이면 $2.00이다 (AC-4)
- [x] [경계] CardPricing.Decide — 시세 등급에 시세·카탈로그 없음, 같은 등급 시세 $1.00, $2.00, $4.00, $10.00이면 $3.00이다 (AC-5)
- [x] [경계] CardPricing.Decide — 기본 시세 $2.55인 시세 등급에 시세·카탈로그 없음, 같은 등급 시세가 빈 목록이면 $2.55다 (AC-6)
- [x] [경계] CardPricing.Decide — 시세 등급에 시세 $2.55와 카탈로그 시세 $3.00이 둘 다 있으면 $2.55다 (추가)
- [x] [경계] CardPricing.Decide — 시세 등급에 시세 없음, 카탈로그 $3.00과 같은 등급 시세 $1.00, $2.00, $10.00이 둘 다 있으면 $3.00이다 (추가)
- [x] [경계] CardPricing.Decide — 시세 등급에 시세·카탈로그 없음, 같은 등급 시세가 정렬 안 된 $10.00, $1.00, $2.00이면 $2.00이다 (추가)
- [x] [경계] CardPricing.Decide — 시세 등급에 시세·카탈로그 없음, 같은 등급 시세가 $5.00 하나면 $5.00이다 (추가)
- [x] [예외] CardPricing.Decide — 같은 등급 시세 목록이 null이면 ArgumentNullException이다 (추가)

### GradePrice

- [x] [예외] GradePrice.Fixed — 가격 -$0.01이면 ArgumentOutOfRangeException이다 (추가)
- [x] [예외] GradePrice.Market — 기본 시세 -$1.00이면 ArgumentOutOfRangeException이다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 3등급 시세 $5 → 고정가 $0.40 | Decide 정상 고정가 등급 |
| AC-2 5등급 시세 $2.55 → $2.55 | Decide 정상 시세 |
| AC-3 시세 없음, 카탈로그 $3 → $3 | Decide 정상 카탈로그 |
| AC-4 같은 등급 [1, 2, 10] → $2 | Decide 정상 홀수 개 중앙값 |
| AC-5 같은 등급 [1, 2, 4, 10] → $3 | Decide 경계 짝수 개 평균 |
| AC-6 같은 등급 시세 없음 → 기본 시세 $2.55 | Decide 경계 빈 목록 |
