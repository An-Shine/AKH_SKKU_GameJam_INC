# 이슈 5. 팩 개봉

- 기준: [issues.md](issues.md) 이슈 5
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Pack/PackOpenerTests.cs

## 시그니처

```csharp
// Assets/02_Scripts/Core/InGame/Pack/OpenedCard.cs
// 팩에서 나온 카드 한 장 (카드, 등급, 히트 카드 여부)
public readonly struct OpenedCard
{
    public OpenedCard(CardCandidate card, int grade, bool isHit);
    public CardCandidate Card { get; }
    public int Grade { get; }
    public bool IsHit { get; }
}
```

```csharp
// Assets/02_Scripts/Core/InGame/Pack/PackOpener.cs
// 팩 하나를 열어 카드 5장 내기 (앞 4장 고정 등급, 5번째 히트 슬롯)
public static class PackOpener
{
    // 히트 판정 난수 해상도 (random.Next(HitRollResolution), 0.01%p 단위)
    public const int HitRollResolution = 10000;

    // hitChance: 0~1 (PackHitChance.Current 결과)
    public static IReadOnlyList<OpenedCard> Open(PackSlots slots, PackCardList cards, decimal hitChance, IRandomSource random);
}
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| `PackOpener.Open(...)` | `slots`가 null | `ArgumentNullException` |
| `PackOpener.Open(...)` | `cards`가 null | `ArgumentNullException` |
| `PackOpener.Open(...)` | `random`이 null | `ArgumentNullException` |
| `PackOpener.Open(...)` | `hitChance`가 0 미만이거나 1 초과 | `ArgumentOutOfRangeException` |
| `PackOpener.Open(...)` | 뽑아야 하는 등급(고정 등급, 또는 히트 판정으로 정해진 평소·히트 등급)에 수록 카드가 없음 | `ArgumentException` |

- `OpenedCard`, `Card`, `Grade`, `IsHit`, `PackOpener`, `Open`, `HitRollResolution`은 기획서·이슈에 없어 새로 지은 이름이다.
- 기존 타입(`PackSlots`, `PackCardList`, `PackHitChance`, `CardCandidate`, `IRandomSource`)은 바꾸지 않는다. 새 멤버도 더하지 않는다.
- 히트 확률은 이슈 4의 결과 `decimal`(0~1)을 그대로 받는다. 보관 수·가중치는 받지 않는다.
- **히트 판정**: `roll = random.Next(HitRollResolution)`(0~9999)을 받아 `roll < hitChance × HitRollResolution`(decimal 비교)이면 히트다. 그래서
  - `hitChance` 0m이면 `roll < 0`이 될 수 없어 절대 히트하지 않는다.
  - `hitChance` 1m이면 `roll < 10000`이 늘 참이라 항상 히트한다.
  - `hitChance` 0.03m이면 roll 0~299가 히트, 300~9999가 히트 아님이다.
  - 0.01%p보다 잘게 쪼갠 확률(예 0.00005m)은 `roll < 0.5`처럼 비교되어 결과적으로 0.01%p 단위로 올림된다. 기획 수치는 모두 0.01%p 단위라 문제 없다.
- **난수 쓰는 순서**(같은 난수면 같은 결과, 테스트의 순서 난수가 이 순서를 따른다):
  1. 고정 슬롯마다 슬롯 순서대로 `random.Next(cards.CardsOf(등급).Count)`로 그 등급 수록 카드 하나
  2. `random.Next(HitRollResolution)`로 히트 판정 (hitChance가 0이나 1이어도 늘 한 번 부른다)
  3. 정해진 등급(히트면 `HitGrade`, 아니면 `NormalGrade`)에서 `random.Next(cards.CardsOf(등급).Count)`로 카드 하나
- 결과는 5장(고정 슬롯 수 + 1)이고 슬롯 순서대로다. 고정 슬롯 카드와 평소 등급 카드는 `IsHit` false, 히트 등급 카드는 `IsHit` true다. 고정 슬롯 수는 검사하지 않는다(4장 구성 검사는 Data).
- 슬롯끼리는 따로 뽑으므로 같은 카드가 한 팩에 두 번 나올 수 있다(issues.md 머리말 결정).
- 수록 카드가 없는 등급은 실제로 뽑을 때만 막는다. 히트하지 않으면 히트 등급이 비어 있어도 예외가 아니다.
- 이슈 6(튜토리얼 히트 확정)의 "히트 강제"는 이번에 만들지 않는다.

## 테스트 시나리오

준비: 레어 팩 `PackSlots`(고정 1, 1, 1, 2 / 평소 3 / 히트 5 / 기본 0.03), `PackCardList.Draw`로 만든 수록 목록(1등급 8, 2등급 5, 3등급 3, 5등급 2, 후보 수 = 수록 수). 난수는 정해 둔 값을 차례로 내는 순서 난수다.

### PackOpener

- [x] [정상] PackOpener.Open — 레어 팩, hitChance 0.03m, 히트 판정 roll 9999이면 5장이다 (AC-1)
- [x] [정상] PackOpener.Open — 레어 팩, hitChance 0.03m, 히트 판정 roll 9999이면 Grade가 차례로 1, 1, 1, 2, 3이다 (AC-1)
- [x] [정상] PackOpener.Open — 레어 팩, hitChance 0.03m, 히트 판정 roll 9999이면 5번째 IsHit가 false이다 (AC-1)
- [x] [정상] PackOpener.Open — 레어 팩, hitChance 0.03m, 히트 판정 roll 9999이면 앞 4장 IsHit가 모두 false이다 (추가)
- [x] [정상] PackOpener.Open — 레어 팩, hitChance 0.03m, 히트 판정 roll 0이면 5번째 Grade가 5이고 Card가 5등급 수록 카드다 (AC-2)
- [x] [정상] PackOpener.Open — 레어 팩, hitChance 0.03m, 히트 판정 roll 0이면 5번째 IsHit가 true이다 (AC-2)
- [x] [정상] PackOpener.Open — 같은 수록 목록과 같은 순서 난수로 두 번 열면 두 결과의 Card·Grade·IsHit가 차례로 같다 (AC-3)
- [x] [정상] PackOpener.Open — 레어 팩, 난수 순서가 고정 슬롯 index 2, 0, 1, 4 / roll 9999 / 평소 index 1이면 Card가 차례로 1등급 수록 목록[2], [0], [1], 2등급 [4], 3등급 [1]이다 (AC-1)
- [x] [정상] PackOpener.Open — 레어 팩, hitChance 0.03m, 히트·미히트 두 경우 모두 나온 5장의 Card가 그 Grade의 수록 목록 안에 있다 (AC-5)
- [x] [경계] PackOpener.Open — hitChance 0m, 히트 판정 roll 0이면 5번째 Grade가 3이고 IsHit가 false이다 (AC-4)
- [x] [경계] PackOpener.Open — hitChance 0m, 히트 판정 roll 9999이면 5번째 Grade가 3이고 IsHit가 false이다 (AC-4)
- [x] [경계] PackOpener.Open — hitChance 1m, 히트 판정 roll 9999이면 5번째 Grade가 5이고 IsHit가 true이다 (추가)
- [x] [경계] PackOpener.Open — hitChance 0.03m, 히트 판정 roll 299이면 히트(Grade 5, IsHit true)다 (추가)
- [x] [경계] PackOpener.Open — hitChance 0.03m, 히트 판정 roll 300이면 히트 아님(Grade 3, IsHit false)이다 (추가)
- [x] [경계] PackOpener.Open — 히트 판정에서 random.Next에 넘긴 maxExclusive가 10000(HitRollResolution)이다 (추가)
- [x] [경계] PackOpener.Open — hitChance 0.03m, roll 9999이고 5등급 수록 카드가 없어도 예외 없이 5번째 Grade가 3이다 (추가)
- [x] [예외] PackOpener.Open — slots가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackOpener.Open — cards가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackOpener.Open — random이 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackOpener.Open — hitChance가 -0.01m이면 ArgumentOutOfRangeException이다 (추가)
- [x] [예외] PackOpener.Open — hitChance가 1.01m이면 ArgumentOutOfRangeException이다 (추가)
- [x] [예외] PackOpener.Open — 고정 등급 2의 수록 카드가 없으면 ArgumentException이다 (추가)
- [x] [예외] PackOpener.Open — hitChance 0.03m, roll 0이고 5등급 수록 카드가 없으면 ArgumentException이다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 히트 안 걸림 → 5장, 등급 1, 1, 1, 2, 3, 5번째 히트 아님 | Open 정상 5장, 등급 순서, 5번째 IsHit false, 슬롯별 카드 index |
| AC-2 히트 걸림 → 5번째 5등급 수록 카드, 히트 | Open 정상 roll 0 등급·카드, IsHit true |
| AC-3 같은 목록·같은 난수 → 같은 결과 | Open 정상 두 번 열기 |
| AC-4 히트 확률 0 → 어떤 난수에서도 평소 등급 | Open 경계 hitChance 0 roll 0, roll 9999 |
| AC-5 5장 모두 그 팩 수록 목록 카드 | Open 정상 히트·미히트 모두 수록 목록 안 |

- 추가한 시나리오와 이유:
  - 고정 해상도 경계: hitChance 1이면 최대 roll에서도 히트, 0.03에서 roll 299/300이 경계, `Next(10000)`로 부르는지. 해상도 비교식이 정확한지 확인한다.
  - 앞 4장 IsHit false: 히트 카드 여부가 5번째에만 붙는지 확인한다.
  - 히트하지 않으면 히트 등급이 비어도 예외 없음, 히트하면 예외: 실제 뽑는 등급만 막는다는 결정을 고정한다.
  - null·확률 범위 밖·고정 등급 수록 카드 없음 거부.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 9, 경계 7, 예외 7, 새 이름 OpenedCard(Card, Grade, IsHit), PackOpener.Open, PackOpener.HitRollResolution |
| RED | OK | 새 테스트 23개 중 23개 실패(구현 없음 23), 기존 98개 통과 |
| GREEN | OK | 1번째 시도, 실패 23 → 0, 깨뜨려 보기(히트 판정 `<` → `<=`) 2개 실패 확인 |
| 검증 | OK | ✅ 5 |
| 리팩터 | OK | 고칠 것 없음, 테스트 121 → 121 |

### 사람이 볼 것

- 새로 지은 이름: OpenedCard, OpenedCard.Card, OpenedCard.Grade, OpenedCard.IsHit, PackOpener, PackOpener.Open, PackOpener.HitRollResolution
- 검증 제안 시나리오:
  - [경계] PackOpener.Open — hitChance 0.00005m이고 roll 0이면 히트다(0.01%p 올림) (AC-2)
  - [경계] PackOpener.Open — 고정 등급 1의 수록 카드가 없으면 ArgumentException이다 (추가)
  - [경계] PackOpener.Open — hitChance 1m이고 5등급 수록 카드가 없으면 ArgumentException이다 (AC-2)
  - [정상] PackOpener.Open — 히트 경로에서도 결과가 5장이다 (AC-2)
