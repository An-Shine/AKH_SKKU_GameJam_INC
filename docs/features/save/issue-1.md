# 이슈 1. 판 구성 왕복

- 기준: [issues.md](issues.md) 이슈 1
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Save/GameSaveTests.cs

## 시그니처

기존 public 시그니처는 바꾸지 않고 멤버만 더한다. (새)는 이슈·기획서에 없어 새로 만든 이름이다.

파일: Assets/02_Scripts/Core/OutGame/Save/GameSave.cs (새)

```csharp
// 한 판의 저장 데이터
public sealed class GameSave
{
    public List<PackSave> Packs { get; set; }
    public Dictionary<string, decimal> CardValues { get; set; }   // 카드 ID → 판매가
    public decimal RegistrationBonusRate { get; set; }
    public decimal CompletionBonusPerPack { get; set; }
    public decimal KeptHitWeight { get; set; }
    public decimal SalesEndingAmount { get; set; }
    public int TutorialHitPackIndex { get; set; }                 // 0부터 셈
    public int AutoProcessPackIndex { get; set; }                 // 0부터 셈
}
```

파일: Assets/02_Scripts/Core/OutGame/Save/PackSave.cs (새)

```csharp
// 팩 하나의 저장 데이터
public sealed class PackSave
{
    public decimal Price { get; set; }
    public decimal? UnlockCost { get; set; }
    public List<int> FixedGrades { get; set; }
    public int NormalGrade { get; set; }
    public int HitGrade { get; set; }
    public decimal BaseHitChance { get; set; }
    public Dictionary<int, List<CardSave>> CardsByGrade { get; set; }   // 등급 → 수록 카드
}
```

파일: Assets/02_Scripts/Core/OutGame/Save/CardSave.cs (새)

```csharp
// 카드 한 장의 저장 데이터
public sealed class CardSave
{
    public string Id { get; set; }
    public bool HasImage { get; set; }
}
```

파일: Assets/02_Scripts/Core/InGame/Game.cs (멤버 추가)

```csharp
public IReadOnlyList<GamePack> Packs { get; }                                            // (새)
public GameSave ToSave();                                                                // (새)
public static bool TryRestore(GameSave save, IRandomSource random, out Game game);       // (새)
```

파일: Assets/02_Scripts/Core/InGame/Pack/PackCardList.cs (멤버 추가)

```csharp
// 이미 정해진 수록 목록으로 만들기 (뽑기·이미지 유무 거르기 없음)
public static PackCardList Restore(IReadOnlyDictionary<int, IReadOnlyList<CardCandidate>> cardsByGrade);   // (새)
```

- 저장 데이터 타입은 인자 없는 생성자와 get/set 프로퍼티만 가진다. JSON 코드와 특성은 넣지 않는다. 이슈 2~4의 값(보유금, 예약, 도감, 처리 중 상태, 저장 버전 등)은 `GameSave`에 프로퍼티를 더해 잇는다.
- `ToSave`와 `TryRestore`는 목록을 복사한다. 저장 데이터를 나중에 고쳐도 판이 바뀌지 않는다.
- 이슈 1의 저장 데이터에는 보유금이 없다. 복원한 판의 보유금은 이슈 2에서 정하므로 시나리오로 확인하지 않는다.

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| Game.TryRestore | random이 null | ArgumentNullException |
| Game.TryRestore | save가 null이거나 내용이 맞지 않음 | 이슈 4에서 정함 (`false`, game은 null) |
| Game.ToSave | 진행 설정 없는 기존 생성자로 만든 판(Progress가 null) | InvalidOperationException |
| PackCardList.Restore | cardsByGrade가 null | ArgumentNullException |
| PackCardList.Restore | 한 등급의 카드 목록이 null | ArgumentException |

## 테스트 시나리오

공통 준비: 팩 3개. 0번은 가격 1.00·해금 없음, 1번은 가격 4.50·해금 9.13, 2번은 가격 20·해금 50이다. 모든 팩의 슬롯은 고정 1·1·2·3, 평소 4, 히트 6, 기본 히트 확률 0.03이다. 1~6등급 카드를 수록하고 팩마다 카드 ID가 다르다. 등록 보너스 0.5, 팩 완성 보너스 0.1, 보관 가중치 0.01, 판매 엔딩 금액 100, 튜토리얼 팩 인덱스 1, 자동 처리 팩 인덱스 2다. "왕복"은 `ToSave` 결과를 `TryRestore`에 넣는 것이다.

### Game.ToSave / Game.TryRestore

- [x] [정상] 왕복 — 팩이 가격 1.00·해금 없음과 가격 4.50·해금 9.13 두 개뿐이면(튜토리얼·자동 처리 인덱스 1) true를 반환하고 복원한 Packs의 Price는 순서대로 1.00, 4.50이다 (AC-1)
- [x] [정상] 왕복 — 같은 두 팩이면 복원한 Packs의 UnlockCost는 순서대로 null, 9.13이다 (AC-1)
- [x] [정상] 왕복 — 0번 팩 1등급이 [A2, A1, A3], 1번 팩 1등급이 [B1, B2]이면 두 팩의 모든 등급에서 카드 ID와 순서가 원래 판과 같다 (AC-2)
- [x] [정상] 왕복 — PackCardList.Restore로 만든 1등급이 [A1 이미지 있음, A2 이미지 없음]이면 복원한 HasImage는 true, false다 (AC-2)
- [x] [정상] 왕복 — 고정 슬롯이 1·1·2·3이면 복원한 FixedGrades는 [1, 1, 2, 3]이다 (AC-3)
- [x] [정상] 왕복 — 평소 4등급, 히트 6등급이면 복원한 NormalGrade는 4, HitGrade는 6이다 (AC-3)
- [x] [정상] 왕복 — 기본 히트 확률이 0.03이면 복원한 BaseHitChance는 0.03이다 (AC-3)
- [x] [정상] 복원한 판 Settle — 5등급 카드 시세가 2.37이고 Dex.Receive로 그 카드만 두 번 받아 바구니에 1장이면(완성한 팩 없음) 정산액은 2.37이다 (AC-4)
- [x] [정상] 왕복 뒤 ToSave — 등록 보너스가 0.5이면 RegistrationBonusRate는 처음과 다시 저장한 값 모두 0.5다 (AC-5)
- [x] [정상] 왕복 뒤 ToSave — 팩 완성 보너스가 0.1이면 CompletionBonusPerPack은 처음과 다시 저장한 값 모두 0.1이다 (AC-5)
- [x] [정상] 왕복 뒤 ToSave — 보관 가중치가 0.01이면 KeptHitWeight는 처음과 다시 저장한 값 모두 0.01이다 (AC-5)
- [x] [정상] 왕복 뒤 ToSave — 판매 엔딩 금액이 100이면 SalesEndingAmount는 처음과 다시 저장한 값 모두 100이다 (AC-5)
- [x] [정상] 왕복 뒤 ToSave — 팩 3개 중 튜토리얼 팩이 2번째면 TutorialHitPackIndex는 처음과 다시 저장한 값 모두 1이다 (AC-6)
- [x] [정상] 왕복 뒤 ToSave — 팩 3개 중 자동 처리 팩이 3번째면 AutoProcessPackIndex는 처음과 다시 저장한 값 모두 2다 (AC-6)
- [x] [정상] 복원한 판 TryStartNextPack — Tick으로 1.00 이상 지급받아 0번 팩을 사서 열면 TryRestore에 넣은 난수가 1번 이상 불린다 (추가)
- [x] [경계] 왕복 — 1번 팩의 해금 금액이 0이면 복원한 UnlockCost는 null이 아니라 0이다 (추가)
- [x] [경계] 왕복 뒤 ToSave — 5등급 카드 시세가 2.375이면 CardValues의 그 카드 값은 반올림 없이 2.375다 (추가)
- [x] [경계] 왕복 — 7등급을 수록하지 않은 팩이면 복원한 CardsOf(7)의 Count는 0이다 (추가)
- [x] [경계] ToSave — 저장 데이터의 0번 팩 1등급 목록과 FixedGrades를 비워도 원래 판의 CardsOf(1)과 FixedGrades는 그대로다 (추가)
- [x] [경계] TryRestore — 복원한 뒤 저장 데이터의 0번 팩 1등급 목록과 CardValues를 비워도 복원한 판을 다시 저장한 값은 비우기 전과 같다 (추가)
- [x] [경계] TryRestore — 복원하는 동안 난수를 부른 횟수는 0이다 (추가)
- [x] [예외] TryRestore — 올바른 저장 데이터에 random이 null이면 ArgumentNullException이다 (추가)
- [x] [예외] ToSave — 판매 엔딩 금액과 자동 처리 팩을 받지 않는 기존 생성자로 만든 판이면 InvalidOperationException이다 (추가)

### PackCardList.Restore

- [x] [정상] Restore — 1등급 [A2, A1], 5등급 [H]를 넣으면 CardsOf(1)은 A2, A1 순서이고 CardsOf(5)는 H다 (AC-2)
- [x] [경계] Restore — 만든 뒤 넣은 1등급 목록을 비워도 CardsOf(1)의 Count는 그대로 2다 (추가)
- [x] [예외] Restore — cardsByGrade가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] Restore — 1등급의 목록이 null이면 ArgumentException이다 (추가)

추가한 이유: 해금 0과 해금 없음의 혼동, 시세 반올림, 저장 데이터와 판의 목록 공유, 복원 중 난수 사용은 완료 조건만으로 드러나지 않는다. 예외 시나리오는 「실패하는 경우」 표를 확인한다.

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 | 왕복 Price, 왕복 UnlockCost |
| AC-2 | 왕복 카드 ID와 순서, 왕복 HasImage, PackCardList.Restore 정상 |
| AC-3 | 왕복 FixedGrades, 왕복 NormalGrade·HitGrade, 왕복 BaseHitChance |
| AC-4 | 복원한 판 Settle 2.37 |
| AC-5 | 다시 저장한 RegistrationBonusRate, CompletionBonusPerPack, KeptHitWeight, SalesEndingAmount |
| AC-6 | 다시 저장한 TutorialHitPackIndex, AutoProcessPackIndex |

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 16, 경계 7, 예외 4 |
| RED | OK | 새 테스트 27개 중 27개 실패(구현 없음 27) |
| GREEN | OK | 1번째 시도, 실패 27 → 0, 깨뜨려 보기 23개 실패 확인 |
| 검증 | OK | ✅ 6 |
| 리팩터 | OK | 고침 2, 건너뜀 0, 테스트 349개 통과 |
| 커밋 | OK | 이슈 밖 output/ 때문에 한 번 멈춤, .gitignore에 넣고 이어서 커밋 |

### 사람이 볼 것

- 새로 지은 이름: GameSave, PackSave, CardSave, Game.Packs, Game.ToSave, Game.TryRestore, PackCardList.Restore
- 검증 제안 시나리오: 두 팩의 슬롯 구성과 확률이 서로 다를 때도 각자 원래 값으로 복원되는지(AC-3 경계)
- 알리기만 한 것: Dex.cs의 등급 상한 8이 매직 넘버로 남음
