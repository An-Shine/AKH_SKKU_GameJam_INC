# 이슈 3. 처리 중 상태 왕복

- 기준: [issues.md](issues.md) 이슈 3
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Save/GameSaveProcessingTests.cs

## 시그니처

기존 public 시그니처는 바꾸지 않고 멤버만 더한다. (새)는 이슈·기획서에 없어 새로 만든 이름이다.

파일: Assets/02_Scripts/Core/OutGame/Save/GameSave.cs (멤버 추가)

```csharp
public int? ActivePackIndex { get; set; }              // 처리 중인 팩 인덱스, 유휴면 null
public List<OpenedCardSave> ActiveCards { get; set; }  // 뽑힌 순서
public int NextCardIndex { get; set; }                 // 처리한 장수
public bool HitPending { get; set; }                   // (새) 마지막으로 처리한 히트 카드의 선택 대기 여부
public bool SalesEndingAchieved { get; set; }
public bool DexEndingAchieved { get; set; }
```

파일: Assets/02_Scripts/Core/InGame/Dex/Dex.cs (이슈 2의 internal Restore에 매개변수 추가)

```csharp
// 저장된 등록과 바구니 및 보관 수와 히트 대기 되돌리기 (등록 보너스 없음)
internal void Restore(IReadOnlyList<string> registeredIds, IReadOnlyList<OpenedCard> sellBasket, IReadOnlyList<int> keptCounts,
    OpenedCard? pendingHit, int pendingHitPackIndex);   // 대기가 없으면 pendingHit은 null이고 pendingHitPackIndex는 쓰지 않음
```

파일: Assets/02_Scripts/Core/InGame/Progress/GameProgress.cs (멤버 추가)

```csharp
// 저장된 엔딩 달성 기록 되돌리기 (클리어 판정 없음)
internal void Restore(bool salesEndingAchieved, bool dexEndingAchieved);   // (새)
```

파일: Assets/02_Scripts/Core/InGame/Game.cs (본문만 수정)

- `Game.ToSave`와 `Game.TryRestore`는 시그니처 그대로 위 값을 함께 저장하고 복원한다. `ActiveCards`, `ActivePackIndex`, `NextCardIndex`는 이미 있는 private set으로 되돌린다.
- 히트 대기 카드는 따로 저장하지 않는다. `HitPending`이 true면 대기 카드는 `ActiveCards[NextCardIndex - 1]`이고 출처 팩은 `ActivePackIndex`다. 카드를 처리한 순간 `NextCardIndex`가 이미 늘었기 때문이다.
- `ActiveCards`와 `NextCardIndex`는 유휴일 때도 판에 있는 값을 그대로 저장한다.
- 엔딩 기록 두 개의 이름은 `GameProgress`와 같다. 이슈 4는 이 두 값으로 엔딩 종류를 읽는다. 클리어 여부와 저장 버전은 이슈 4에서 정하며, 클리어한 판의 복원은 여기서 시나리오로 만들지 않는다.
- `Restore`는 `Game.TryRestore`만 부르는 `internal`이다. 테스트는 부르지 않고 `Game`의 public 멤버로 확인한다.
- 저장 데이터 타입에 JSON 코드와 특성은 넣지 않는다.

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| Game.TryRestore | random이 null | ArgumentNullException (이슈 1과 같음) |
| Game.TryRestore | 처리한 장수가 범위 밖이거나, 처리 중인 팩 없이 히트 대기만 있거나, ActiveCards가 null | 이슈 4에서 정함 (`false`, game은 null) |
| Game.ToSave | 진행 설정 없는 판 | InvalidOperationException (이슈 1과 같음) |

## 테스트 시나리오

공통 준비: 이슈 2와 같은 팩 3개를 쓴다. 0번은 가격 1.00·해금 없음·1등급 [A2, A1, A3], 1번은 가격 4.50·해금 0·1등급 [B1, B2], 2번은 가격 20·해금 50·1등급 [C1]이다. 2~6등급은 팩마다 `A-g2`, `B-g6`처럼 한 장씩이다. 모든 팩의 슬롯은 고정 1·1·2·3, 평소 4, 히트 6, 기본 히트 확률 0.03이다. 시작 보유금 5, 카드 시세 1(5등급은 2.37), 등록 보너스 0.5, 팩 완성 보너스 0.1, 보관 가중치 0.01, 판매 엔딩 금액 100, 튜토리얼 팩 인덱스 1, 자동 처리 팩 인덱스 2다. 시나리오에 적은 값은 이 값 대신 쓴다. 난수는 히트 판정에 9999(히트 아님), 카드 고르기에 0(첫 번째)을 준다. "왕복"은 `ToSave` 결과를 `TryRestore`에 넣는 것이다.

- 2장 처리한 판: 0번 팩을 1번 사서 열고 2장을 처리한다. 뽑힌 카드는 [A2, A2, A-g2, A-g3, A-g4], 보유금은 4.50(5 - 1.00 + 0.50), 바구니는 A2 1장이다.
- 히트 대기 판: 1번 팩을 1번 사서 열고 5장을 처리한다. 뽑힌 카드는 [B1, B1, B-g2, B-g3, B-g6]이고 튜토리얼 히트 B-g6이 선택을 기다린다.
- 판매 엔딩 판: 판매 엔딩 금액 3, 5등급 시세 2.00이다. `Dex.Receive`로 A-g5를 두 번 받아 바구니에 1장을 두고, 2장 처리한 판과 같이 진행한 뒤 정산한다. 정산액은 A-g5 2.00과 A2 1.00을 더한 3.00이다.
- 도감 엔딩 판: `Dex.Receive`로 세 팩의 수록 카드 중 A1만 빼고 모두 한 번씩 등록한다. 0번 팩의 첫 카드 고르기 난수는 0, 두 번째는 1을 주어 [A2, A1, A-g2, A-g3, A-g4]를 뽑고 2장을 처리한다.

### Game.ToSave / Game.TryRestore

- [x] [정상] 왕복 — 1번 팩을 사서 열고 2장을 처리했으면 복원한 ActivePackIndex는 1이다 (AC-1)
- [x] [정상] 왕복 — 2장 처리한 판이면 복원한 ActiveCards의 카드 ID는 [A2, A2, A-g2, A-g3, A-g4]다 (AC-1)
- [x] [정상] 왕복 — 2장 처리한 판이면 복원한 ActiveCards의 Grade는 [1, 1, 2, 3, 4]다 (AC-1)
- [x] [정상] 왕복 — 1번 팩을 사서 열고 2장을 처리했으면 복원한 ActiveCards의 IsHit는 [false, false, false, false, true]다 (AC-1)
- [x] [정상] 왕복 — 2장 처리한 판이면 복원한 NextCardIndex는 2다 (AC-1)
- [x] [정상] 복원한 판 TryProcessNextCard — 2장 처리한 판을 왕복한 뒤 3번 부르면 모두 true를 반환한다 (AC-2)
- [x] [정상] 복원한 판 TryProcessNextCard — 2장 처리한 판을 왕복한 뒤 3번 부르면 IsBusy는 false다 (AC-2) (이미 동작)
- [x] [정상] 복원한 판 TryProcessNextCard — 2장 처리한 판을 왕복한 뒤 3번 불러도 TryRestore에 넣은 난수가 불린 횟수는 0이다 (AC-2) (이미 동작)
- [x] [정상] 왕복 — 히트 대기 판이면 복원한 Dex.PendingHit의 카드 ID는 B-g6이다 (AC-3)
- [x] [정상] 왕복 — 히트 대기 판이면 복원한 Dex.PendingHitPackIndex는 1이다 (AC-3)
- [x] [정상] 복원한 판 TryProcessNextCard — 히트 대기 판을 왕복한 뒤 부르면 false다 (AC-3) (이미 동작)
- [x] [정상] 복원한 판 TryStartNextPack — 시작 보유금 6에서 0번 팩을 더 사 예약 [0]이 남은 히트 대기 판을 왕복한 뒤 부르면 false다 (AC-3)
- [x] [정상] 복원한 판 TryResolveHit — 히트 대기 판을 왕복한 뒤 보관을 고르면 true를 반환한다 (AC-4)
- [x] [정상] 복원한 판 TryResolveHit — 히트 대기 판을 왕복한 뒤 보관을 고르면 Dex.KeptCount(1)은 0에서 1이 된다 (AC-4)
- [x] [정상] 복원한 판 TryResolveHit — 히트 대기 판을 왕복한 뒤 보관을 고르면 Dex.PendingHit은 null이다 (AC-4) (이미 동작)
- [x] [정상] 복원한 판 TryResolveHit — 히트 대기 판을 왕복한 뒤 판매를 고르면 SellBasket의 마지막 카드 ID는 B-g6이다 (추가)
- [x] [정상] 왕복 — 판매 엔딩 판이면 복원한 Progress.SalesEndingAchieved는 true다 (AC-5)
- [x] [정상] 왕복 — 판매 엔딩 판이면 복원한 Progress.HasCleared는 false다 (AC-5) (이미 동작)
- [x] [정상] 왕복 — 판매 엔딩 판이면 복원한 Progress.Mode는 Playing이다 (AC-5) (이미 동작)
- [x] [정상] 복원한 판 TryProcessNextCard — 판매 엔딩 판을 왕복한 뒤 남은 3장을 모두 처리하면 Progress.HasCleared는 true다 (AC-6)
- [x] [정상] 복원한 판 TryProcessNextCard — 판매 엔딩 판을 왕복한 뒤 남은 3장을 모두 처리하면 Progress.Mode는 Ended다 (AC-6)
- [x] [정상] 왕복 — 도감 엔딩 판이면 복원한 Progress.DexEndingAchieved는 true다 (AC-7)
- [x] [정상] 왕복 — 도감 엔딩 판이면 복원한 Progress.HasCleared는 false다 (AC-7) (이미 동작)
- [x] [경계] 복원한 판 TryProcessNextCard — 판매 엔딩 판을 왕복한 뒤 남은 3장 중 2장만 처리하면 Progress.HasCleared는 false다 (AC-6) (이미 동작)
- [x] [경계] 왕복 — 도감 엔딩 판이면 복원한 Progress.SalesEndingAchieved는 false다 (추가) (이미 동작)
- [x] [경계] 왕복 — 판매 엔딩 판이면 복원한 Progress.DexEndingAchieved는 false다 (추가) (이미 동작)
- [x] [경계] 복원한 판 TryProcessNextCard — 0번 팩을 사서 열기만 하고 왕복한 뒤 부르면 true다 (추가)
- [x] [경계] 복원한 판 TryProcessNextCard — 2장 처리한 판을 왕복한 뒤 신규 A-g2 1장을 처리하면 Money는 4.50에서 5.00이 된다 (추가)
- [x] [경계] 복원한 판 TryStartNextPack — 0번 팩을 2번 사서 하나를 열고 2장 처리한 판을 왕복한 뒤 부르면 false다 (추가)
- [x] [경계] 왕복 — 0번 팩의 5장을 모두 처리해 유휴면 복원한 IsBusy는 false다 (추가) (이미 동작)
- [x] [경계] 왕복 — 0번 팩 1등급 첫 카드 A2의 이미지가 없고 2장 처리한 판이면 복원한 ActiveCards[0].Card.HasImage는 false다 (추가)
- [x] [경계] TryRestore — 2장 처리한 판을 저장한 뒤 원래 판에서 1장을 더 처리해도 복원한 NextCardIndex는 2다 (추가)
- [x] [경계] TryRestore — 2장 처리한 판을 복원한 뒤 저장 데이터의 ActiveCards를 비워도 복원한 ActiveCards의 Count는 5다 (추가)
- [x] [예외] 복원한 판 TryResolveHit — 2장 처리해 히트 대기가 없는 판을 왕복한 뒤 보관을 고르면 false다 (추가) (이미 동작)

추가한 이유: 히트 판매, 처리한 장수 0, 처리 중 다음 팩 개봉, 두 엔딩 기록이 뒤바뀌는 실수, 저장 데이터와 판의 목록 공유는 완료 조건만으로 드러나지 않는다. 깨진 데이터의 예외는 이슈 4에서 다룬다.

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 | 왕복 ActivePackIndex 1, ActiveCards의 카드 ID·Grade·IsHit, NextCardIndex 2 |
| AC-2 | 남은 3장 처리의 반환값, IsBusy false, 난수 0번 |
| AC-3 | 왕복 PendingHit B-g6, PendingHitPackIndex 1, TryProcessNextCard false, TryStartNextPack false |
| AC-4 | 보관 선택의 반환값, KeptCount(1) 1, PendingHit null |
| AC-5 | 왕복 SalesEndingAchieved true, HasCleared false, Mode Playing |
| AC-6 | 남은 3장 처리 뒤 HasCleared true, Mode Ended, 2장만 처리하면 HasCleared false |
| AC-7 | 왕복 DexEndingAchieved true, HasCleared false |

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 23, 경계 10, 예외 1 |
| RED | OK | 새 테스트 34개 중 22개 실패(아직 안 함 22), 12개는 이미 동작 |
| GREEN | OK | 1번째 시도, 실패 22 → 0, 깨뜨려 보기 56개 실패 확인 |
| 검증 | OK | ✅ 7 |
| 리팩터 | OK | 고칠 것 없음, 테스트 409개 통과 |
| 커밋 | OK | 이 문서가 든 커밋 |

### 사람이 볼 것

- 새로 지은 이름: GameSave.HitPending, GameProgress.Restore(internal)
- 검증 제안 시나리오: 복원한 판에서 히트를 고른 뒤 남은 예약 팩을 열 수 있는지(AC-4 경계), 유휴 판의 ActiveCards와 NextCardIndex 왕복
- 알리기만 한 것: Dex.cs의 등급 상한 8이 숫자로 남음
