# 이슈 2. 팩 기대값

- 기준: [issues.md](issues.md) 이슈 2
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Pack/PackValueTests.cs

## 시그니처

```csharp
// Assets/02_Scripts/Core/InGame/Pack/PackSlots.cs
// 기획 표 packs 한 줄의 슬롯 구성 (고정 등급, 히트 슬롯 평소·히트 등급, 기본 히트 확률)
public sealed class PackSlots
{
    // fixedGrades: 고정 슬롯 등급, 슬롯 순서대로 / baseHitChance: 0~1 (3%는 0.03m)
    public PackSlots(IReadOnlyList<int> fixedGrades, int normalGrade, int hitGrade, decimal baseHitChance);
    public IReadOnlyList<int> FixedGrades { get; }
    public int NormalGrade { get; }
    public int HitGrade { get; }
    public decimal BaseHitChance { get; }
}
```

```csharp
// Assets/02_Scripts/Core/InGame/Pack/PackValue.cs
// 팩 1개를 뜯었을 때 나오는 카드 판매가의 기대값
public static class PackValue
{
    // salePriceById: 카드 ID → 판매가 (CardPricing.Decide 결과)
    public static decimal Expected(PackSlots slots, PackCardList cards, IReadOnlyDictionary<string, decimal> salePriceById);
}
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| `PackSlots(...)` | `fixedGrades`가 null | `ArgumentNullException` |
| `PackSlots(...)` | `baseHitChance`가 0 미만이거나 1 초과 | `ArgumentOutOfRangeException` |
| `PackValue.Expected(...)` | `slots`가 null | `ArgumentNullException` |
| `PackValue.Expected(...)` | `cards`가 null | `ArgumentNullException` |
| `PackValue.Expected(...)` | `salePriceById`가 null | `ArgumentNullException` |
| `PackValue.Expected(...)` | 고정·평소·히트 등급 가운데 수록 카드가 없는 등급이 있음 | `ArgumentException` |
| `PackValue.Expected(...)` | 수록 카드의 ID가 `salePriceById`에 없음 | `ArgumentException` |

- `PackSlots`, `FixedGrades`, `NormalGrade`, `HitGrade`, `BaseHitChance`, `PackValue`, `Expected`는 기획서·이슈에 없어 새로 지은 이름이다.
- 이슈 1은 `PackSpec` 생성자를 늘리기로 했지만, 기존 public 생성자를 바꾸지 않으려고 슬롯 구성을 새 타입 `PackSlots`로 따로 둔다(card-pool 이슈 4가 `GradeSpec`을 늘리지 않고 `GradePrice`를 둔 것과 같은 방식). Data가 기획 표 `packs` 한 줄로 `PackSpec`과 `PackSlots`를 함께 만든다. 이슈 5(개봉)·7(확률표)도 `PackSlots`를 쓴다. 이슈 3의 목표 비율·해금 배수는 금액 계산 매개변수로 받으므로 `PackSlots`에 넣지 않는다.
- 확률은 `decimal`로 받는다. 판매가(`decimal`)와 곱해도 $0.978처럼 정확히 맞고, 이슈 4의 덧셈(3% + 2 × 1%p)도 정확하다.
- 고정 슬롯 수는 검사하지 않는다(4장 구성 검사는 Data). 같은 등급이 고정 슬롯에 여러 번 있으면 슬롯마다 더한다.
- 등급 평균은 `cards.CardsOf(등급)`의 판매가 평균이다. 반올림하지 않는다.
- 기본 히트 확률이 0이어도 히트 등급 평균을 구하므로 히트 등급 수록 카드가 없으면 예외다.
- 테스트는 이슈 1의 방식대로 `PackCardList.Draw`로 수록 목록을 만든다. 등급마다 후보 수를 수록 종류 수와 같게 두어 후보 전부가 수록되게 하고, 판매가는 ID로 붙인다(뽑힌 순서와 무관).

## 테스트 시나리오

### PackValue

- [x] [정상] PackValue.Expected — 레어 팩(고정 1, 1, 1, 2 / 평소 3 / 히트 5 / 기본 0.03), 1·2·3등급 수록 카드 판매가 $0.10, $0.20, $0.40, 5등급 수록 카드 $2.00, $4.00이면 0.978m이다 (AC-1)
- [x] [정상] PackValue.Expected — AC-1 준비에서 기본 히트 확률만 0이면 0.90m이다 (AC-2)
- [x] [정상] PackValue.Expected — 레전더리 팩(고정 4, 4, 5, 5 / 평소 6 / 히트 8 / 기본 0.02), 4등급 $1.00, 5등급 $1.00, $3.00, 6등급 $10.00, 8등급 $50.00, $150.00이면 17.80m이다 (AC-3)
- [x] [경계] PackValue.Expected — AC-1 준비에서 기본 히트 확률만 1이면 3.50m이다(0.5 + 히트 등급 평균 3.00) (추가)
- [x] [예외] PackValue.Expected — slots가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackValue.Expected — cards가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackValue.Expected — salePriceById가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackValue.Expected — AC-1 준비에서 카드풀에 5등급 키가 없어 히트 등급 수록 카드가 없으면 ArgumentException이다 (추가)
- [x] [예외] PackValue.Expected — AC-1 준비에서 판매가 사전에 5등급 카드 하나의 ID가 없으면 ArgumentException이다 (추가)

### PackSlots

- [x] [예외] PackSlots 생성자 — fixedGrades가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackSlots 생성자 — baseHitChance가 -0.01m이면 ArgumentOutOfRangeException이다 (추가)
- [x] [예외] PackSlots 생성자 — baseHitChance가 1.01m이면 ArgumentOutOfRangeException이다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 레어 팩 → $0.978 | Expected 정상 레어 팩 |
| AC-2 기본 히트 확률 0 → $0.90 | Expected 정상 히트 확률 0 |
| AC-3 레전더리 팩 → $17.80 | Expected 정상 레전더리 팩 |

- 추가한 시나리오: 히트 확률 1(끝값에서 평소 등급이 빠지는지), null 인자 거부, 수록 카드·판매가가 빠진 입력 거부, 확률 범위 밖 거부.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 3, 경계 1, 예외 8, 새 이름 PackSlots(FixedGrades, NormalGrade, HitGrade, BaseHitChance), PackValue.Expected |
| RED | OK | 새 테스트 12개 중 12개 실패(구현 없음 12), 기존 59개 통과 |
| GREEN | OK | 1번째 시도, 실패 12 → 0, 깨뜨려 보기(수록 카드 없음 검사 무력화) 1개 실패 확인 |
| 검증 | OK | ✅ 3 |
| 리팩터 | OK | 고칠 것 없음, 테스트 71 → 71 |

### 사람이 볼 것

- 새로 지은 이름: PackSlots, PackSlots.FixedGrades, PackSlots.NormalGrade, PackSlots.HitGrade, PackSlots.BaseHitChance, PackValue, PackValue.Expected
- 검증 제안 시나리오:
  - [예외] PackValue.Expected — 평소 등급 수록 카드가 없으면 ArgumentException이다 (추가)
  - [예외] PackValue.Expected — 고정 슬롯 등급 수록 카드가 없으면 ArgumentException이다 (추가)
  - [경계] PackSlots 생성자 — baseHitChance가 0m 또는 1m이면 예외 없이 만들어진다 (추가)
