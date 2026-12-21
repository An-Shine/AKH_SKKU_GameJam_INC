# 이슈 4. 현재 히트 확률

- 기준: [issues.md](issues.md) 이슈 4
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Pack/PackHitChanceTests.cs

## 시그니처

```csharp
// Assets/02_Scripts/Core/InGame/Pack/PackHitChance.cs
// 팩의 현재 히트 확률 계산 (기본 + 보관 수 × 보관 가중치 + 추가 보너스, 1을 넘으면 1)
public static class PackHitChance
{
    // baseHitChance: 0~1 (PackSlots.BaseHitChance) / keptCount: 그 팩에서 보관한 히트 카드 수 / keepWeight: 1%p는 0.01m / extraBonus: 아이템 보너스, 지금은 0m
    public static decimal Current(decimal baseHitChance, int keptCount, decimal keepWeight, decimal extraBonus);
}
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| `PackHitChance.Current(...)` | `baseHitChance`가 0 미만이거나 1 초과 | `ArgumentOutOfRangeException` |
| `PackHitChance.Current(...)` | `keptCount`가 0 미만 | `ArgumentOutOfRangeException` |
| `PackHitChance.Current(...)` | `keepWeight`가 0 미만 | `ArgumentOutOfRangeException` |
| `PackHitChance.Current(...)` | `extraBonus`가 0 미만 | `ArgumentOutOfRangeException` |

- `PackHitChance`, `Current`는 기획서·이슈에 없어 새로 지은 이름이다.
- 기존 `PackSlots`, `PackValue`, `PackPricing` 등은 바꾸지 않는다. 기본 히트 확률은 이슈 2의 `PackSlots.BaseHitChance`와 같은 `decimal`(0~1)로 받는다. `PackSlots`를 통째로 받지 않고 값을 받아 이슈 5(개봉)·7(확률표)이 결과 `decimal`만 넘겨받게 한다.
- 확률은 모두 `decimal`이다. 3% + 2 × 1%p = 0.05m처럼 정확히 맞는다.
- 보관 가중치는 기획 표 값(+1%p)이므로 매개변수로 받는다. 보관 가중치 상한은 받지 않는다(issues.md 머리말 결정, 기획서 4.2 "만들어 두고 적용하지 않는다").
- 결과가 1을 넘으면 1이다. 반올림하지 않는다. 보관 수 세기는 `dex`가 한다.

## 테스트 시나리오

### PackHitChance

- [x] [정상] PackHitChance.Current — 기본 0.03m, 보관 0, 가중치 0.01m, 추가 보너스 0m이면 0.03m이다 (AC-1)
- [x] [정상] PackHitChance.Current — 기본 0.03m, 보관 2, 가중치 0.01m, 추가 보너스 0m이면 0.05m이다 (AC-2)
- [x] [정상] PackHitChance.Current — 기본 0.03m, 보관 2, 가중치 0.01m, 추가 보너스 0.04m이면 0.09m이다 (AC-3)
- [x] [경계] PackHitChance.Current — 기본 0.05m, 보관 100, 가중치 0.01m, 추가 보너스 0m이면 1m이다 (AC-4)
- [x] [경계] PackHitChance.Current — 기본 0.05m, 보관 95, 가중치 0.01m, 추가 보너스 0m이면 합이 딱 1이라 1m이다 (추가)
- [x] [경계] PackHitChance.Current — 기본 0.05m, 보관 94, 가중치 0.01m, 추가 보너스 0m이면 1 바로 아래라 0.99m이다 (추가)
- [x] [경계] PackHitChance.Current — 기본 0.03m, 보관 0, 가중치 0.01m, 추가 보너스 2m이면 추가 보너스만으로 넘쳐 1m이다 (추가)
- [x] [예외] PackHitChance.Current — baseHitChance가 -0.01m이면 ArgumentOutOfRangeException이다 (추가)
- [x] [예외] PackHitChance.Current — baseHitChance가 1.01m이면 ArgumentOutOfRangeException이다 (추가)
- [x] [예외] PackHitChance.Current — keptCount가 -1이면 ArgumentOutOfRangeException이다 (추가)
- [x] [예외] PackHitChance.Current — keepWeight가 -0.01m이면 ArgumentOutOfRangeException이다 (추가)
- [x] [예외] PackHitChance.Current — extraBonus가 -0.01m이면 ArgumentOutOfRangeException이다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 기본 3%, 보관 0, 보너스 0 → 3% | Current 정상 보관 0 |
| AC-2 기본 3%, 보관 2, 가중치 1%p → 5% | Current 정상 보관 2 |
| AC-3 AC-2 + 추가 보너스 4%p → 9% | Current 정상 추가 보너스 |
| AC-4 기본 5%, 보관 100 → 100% | Current 경계 보관 100, 합이 딱 1, 1 바로 아래, 추가 보너스로 넘침 |

- 추가한 시나리오: 1에 걸리는 끝값과 바로 아래(상한이 1에서 정확히 걸리는지), 추가 보너스만으로 넘칠 때도 1인지, 확률 범위 밖·음수 보관 수·음수 가중치·음수 보너스 거부.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 3, 경계 4, 예외 5, 새 이름 PackHitChance.Current |
| RED | OK | 새 테스트 12개 중 12개 실패(구현 없음 12), 기존 86개 통과 |
| GREEN | OK | 1번째 시도, 실패 12 → 0, 깨뜨려 보기(1 상한 제거) 2개 실패 확인 |
| 검증 | OK | ✅ 4 |
| 리팩터 | OK | 고칠 것 없음, 테스트 98 → 98 |

### 사람이 볼 것

- 새로 지은 이름: PackHitChance, PackHitChance.Current
- 검증 제안 시나리오:
  - [경계] PackHitChance.Current — baseHitChance 0m, 보관 0, 보너스 0m이면 0m이다 (AC-1)
  - [경계] PackHitChance.Current — baseHitChance 1m이면 예외 없이 1m이다 (AC-4)
  - [경계] PackHitChance.Current — keepWeight 0m이면 보관 수가 많아도 기본 확률 그대로다 (AC-2)
  - [경계] PackHitChance.Current — extraBonus 0m이면 기본+보관 값 그대로다 (AC-3)
