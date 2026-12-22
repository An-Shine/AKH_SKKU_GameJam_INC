# 이슈 1. 팩 수록 목록

- 기준: [issues.md](issues.md) 이슈 1
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Pack/PackCardListTests.cs

## 시그니처

```csharp
// Assets/02_Scripts/Core/InGame/Pack/PackSpec.cs
// 기획 표 packs의 한 줄 (이 이슈에서는 등급별 수록 종류 수만)
public sealed class PackSpec
{
    // cardCountByGrade: 등급 → 그 등급 수록 종류 수
    public PackSpec(IReadOnlyDictionary<int, int> cardCountByGrade);
    public IReadOnlyDictionary<int, int> CardCountByGrade { get; }
}
```

```csharp
// Assets/02_Scripts/Core/InGame/Pack/PackCardList.cs
// 팩 하나의 수록 목록 (등급 → 그 등급 수록 카드)
public sealed class PackCardList
{
    // cardPoolByGrade: 등급 → 그 등급 카드풀 후보
    public static PackCardList Draw(PackSpec spec, IReadOnlyDictionary<int, IReadOnlyList<CardCandidate>> cardPoolByGrade, IRandomSource random);
    public IReadOnlyList<CardCandidate> CardsOf(int grade);
}
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| `PackSpec(...)` | `cardCountByGrade`가 null | `ArgumentNullException` |
| `PackSpec(...)` | 수록 종류 수가 음수 | `ArgumentOutOfRangeException` |
| `PackCardList.Draw(...)` | `spec`이 null | `ArgumentNullException` |
| `PackCardList.Draw(...)` | `cardPoolByGrade`가 null | `ArgumentNullException` |
| `PackCardList.Draw(...)` | `random`이 null | `ArgumentNullException` |
| `PackCardList.Draw(...)` | 팩이 수록하는 등급의 후보 목록이 null | `ArgumentException` |
| `PackCardList.Draw(...)` | 팩이 수록하는 등급이 카드풀에 없음 | 예외 없이 그 등급은 빈 목록 |
| `PackCardList.Draw(...)` | 후보가 수록 종류 수보다 적음 | 예외 없이 있는 만큼 전부(`CardPicker.Pick`과 같음) |
| `CardsOf(grade)` | 팩이 수록하지 않는 등급 | 빈 목록 (예외 아님) |

- `PackSpec`, `CardCountByGrade`, `PackCardList`, `Draw`, `CardsOf`는 기획서·이슈에 없어 새로 지은 이름이다(`Spec`은 CLAUDE.md 용어 「기획 표」).
- `PackSpec`은 pack 기능 전체가 쓰는 팩 구성 타입이다. 이번에는 등급별 수록 종류 수만 담는다. 뒤 이슈에서 고정 등급(이슈 2·5·7), 평소·히트 등급과 기본 히트 확률(이슈 2·4·5·7), 목표 비율·해금 배수(이슈 3)를 생성자 매개변수와 프로퍼티로 늘린다. 테스트는 기획서 3.3의 레어 팩 구성을 만드는 도우미 메서드를 쓰고, 생성자가 늘면 그 도우미만 고친다(card-pool 이슈 1의 `GradeSpec` 도우미와 같은 방식).
- `CardCountByGrade`는 card-pool 이슈 2 `CardPoolSize` 생성자의 팩 한 줄과 같은 꼴(`IReadOnlyDictionary<int, int>`)이라 그대로 넘길 수 있다.
- `PackSpec`은 받은 사전을 복사해 둔다. 수록 종류 수 0은 허용하고 음수만 막는다("1 이상" 검사는 Data, 기획서 12.1).
- 카드풀은 등급 → 후보 목록 사전으로 받는다. 등급마다 `CardPicker.Pick`(card-pool 이슈 3)으로 뽑으므로 이미지 없는 후보 제외, 겹침 방지, 모자라면 있는 만큼이 그대로 따라온다.
- 같은 난수 순서면 같은 결과가 나오도록 등급을 오름차순으로 돌며 뽑는다.
- `Draw`는 받은 카드풀에서만 뽑고 다른 팩을 모른다. 팩끼리 겹치지 않게 하는 일은 `NewGameDraft`가 뽑은 카드를 뺀 카드풀을 넘겨서 한다(2026-12-23 변경, 그 전에는 겹쳐도 됐다).
- 테스트는 정한 숫자를 차례로 돌려주는 가짜 `IRandomSource`(테스트 파일 안의 private 클래스, 값은 `maxExclusive`로 나눈 나머지)와, 등급마다 ID가 `g{등급}-c0`, `g{등급}-c1`…인 이미지 있는 후보를 만드는 도우미를 쓴다.

## 테스트 시나리오

### PackCardList

- [x] [정상] PackCardList.Draw — 레어 팩 구성과 1·2·3·5등급 후보가 10장씩인 카드풀이면 CardsOf(1·2·3·5)의 장 수가 차례로 8, 5, 3, 2다 (AC-1)
- [x] [정상] PackCardList.Draw — 같은 준비면 1·2·3·5등급마다 CardsOf의 ID가 서로 다르다 (AC-1)
- [x] [정상] PackCardList.Draw — 같은 준비면 CardsOf(g)의 모든 ID가 카드풀 g등급 후보의 ID다 (AC-2)
- [x] [정상] PackCardList.Draw — 같은 숫자 목록을 돌려주는 가짜 난수 두 개로 같은 구성·카드풀을 뽑으면 1·2·3·5등급마다 두 결과의 ID 목록이 같다 (AC-3)
- [x] [경계] PackCardList.Draw — 레어 팩 구성, 5등급 후보가 "g5-c0" 1장뿐이면 CardsOf(5)는 "g5-c0" 한 장이다 (AC-4)
- [x] [경계] PackCardList.CardsOf — 레어 팩 수록 목록에서 수록하지 않는 4등급이면 빈 목록이다 (추가)
- [x] [경계] PackCardList.Draw — 레어 팩 구성, 카드풀에 5등급 키가 없으면 CardsOf(5)는 빈 목록이다 (추가)
- [x] [예외] PackCardList.Draw — spec이 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackCardList.Draw — cardPoolByGrade가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackCardList.Draw — random이 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackCardList.Draw — 레어 팩 구성, 카드풀의 1등급 후보 목록이 null이면 ArgumentException이다 (추가)

### PackSpec

- [x] [경계] PackSpec 생성자 — 1등급 수록 종류 수 0이면 CardCountByGrade[1]이 0이다 (추가)
- [x] [예외] PackSpec 생성자 — cardCountByGrade가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] PackSpec 생성자 — 1등급 수록 종류 수가 -1이면 ArgumentOutOfRangeException이다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 레어 팩 → 8, 5, 3, 2장, 등급마다 서로 다름 | Draw 정상 장 수 / Draw 정상 ID가 서로 다름 |
| AC-2 모든 카드가 카드풀의 그 등급 카드 | Draw 정상 그 등급 후보 ID |
| AC-3 같은 카드풀·같은 난수 → 같은 결과 | Draw 정상 같은 숫자 목록 두 번 |
| AC-4 5등급 1장뿐 → 그 1장 | Draw 경계 5등급 후보 1장 |

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 4, 경계 4, 예외 6, 새 이름 PackSpec, PackSpec.CardCountByGrade, PackCardList, PackCardList.Draw, PackCardList.CardsOf |
| RED | OK | 새 테스트 14개 중 14개 실패(구현 없음 14), 기존 45개 통과 |
| GREEN | OK | 1번째 시도, 실패 14 → 0, 깨뜨려 보기(음수 검사 `< 0` → `< 1`) 1개 실패 확인 |
| 검증 | OK | ✅ 4 |
| 리팩터 | OK | 고칠 것 없음, 테스트 59 → 59 |

### 사람이 볼 것

- 새로 지은 이름: PackSpec, PackSpec.CardCountByGrade, PackCardList, PackCardList.Draw, PackCardList.CardsOf
- 검증 제안 시나리오:
  - [경계] PackCardList.Draw — 1등급 후보가 정확히 8장이면 CardsOf(1)은 8장이고 ID가 모두 다르다 (AC-1)
  - [경계] PackCardList.Draw — 1등급 수록 종류 수 0인 구성이면 CardsOf(1)은 빈 목록이다 (AC-1)
  - [정상] PackCardList.Draw — 이미지 없는 후보가 섞인 카드풀이면 CardsOf의 모든 카드에 이미지가 있다 (AC-2)
  - [정상] PackCardList.Draw — 서로 다른 난수면 1등급 ID 목록이 달라진다 (AC-3)
  - [경계] PackSpec 생성자 — 원본 사전을 나중에 바꿔도 CardCountByGrade는 그대로다 (추가)
