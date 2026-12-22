# 이슈 4. 이어하기 판정과 깨진 데이터 거부

- 기준: [issues.md](issues.md) 이슈 4
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Save/GameSaveValidationTests.cs

## 시그니처

기존 public 시그니처는 바꾸지 않고 멤버만 더한다. (새)는 이슈·기획서에 없어 새로 만든 이름이다.

파일: Assets/02_Scripts/Core/OutGame/Save/GameSave.cs (멤버 추가)

```csharp
public const int CurrentVersion = 1;                   // (새) 지금 저장 버전
public int Version { get; set; }                       // (새) 저장 버전, 빠진 데이터는 0
public bool HasCleared { get; set; }                   // 클리어한 판(완료 세이브) 여부
```

파일: Assets/02_Scripts/Core/InGame/Game.cs (멤버 추가, ToSave와 TryRestore 본문 수정)

```csharp
// 저장 데이터가 있고 클리어하지 않은 판인지 판정
public static bool CanResume(GameSave save);           // (새)
```

- `ToSave`는 `Version`에 `GameSave.CurrentVersion`을, `HasCleared`에 `Progress.HasCleared`를 넣는다. `Version`의 초깃값은 두지 않는다. 그래야 버전이 빠진 데이터가 0이 되어 거부된다. 앞 이슈의 테스트는 모두 `ToSave`가 만든 데이터를 쓰므로 버전을 더해도 그대로 통과한다.
- `CanResume`은 저장 데이터의 유무와 클리어 여부만 본다. 버전이 다르거나 깨진 데이터는 `TryRestore`가 `false`로 알린다. 그래야 화면이 "이어할 판 없음"과 "불러오기 실패"를 구분하고, 실패한 세이브를 새 게임으로 덮어쓰지 않는다(기획서 12.5).
- 완료 세이브의 엔딩 종류와 최고 카드는 `GameSave`의 `SalesEndingAchieved`, `DexEndingAchieved`, `BestCard`로 읽는다. 판을 복원하지 않는다.
- `TryRestore`는 시그니처 그대로 `false`를 반환할 수 있게 된다. 실패하면 `game`은 null이다. 검사는 `Game`의 private 메서드로 둔다.
- "판에 있는 카드"는 어느 팩이든 그 등급에 수록된 카드다. `CardValues`에 가격만 있는 ID는 판에 있는 카드가 아니다. 뽑힌 5장은 처리 중인 팩이 있으면 그 팩의 수록 카드여야 한다. 이미지 유무는 대조하지 않는다.

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| Game.TryRestore | random이 null (저장 데이터 내용과 관계없음) | ArgumentNullException (이슈 1과 같음) |
| Game.TryRestore | save가 null, 저장 버전이 다름, 클리어한 판 | false, game은 null |
| Game.TryRestore | 팩 목록·카드 가격·진행 목록이나 그 안의 값이 null | false, game은 null |
| Game.TryRestore | 돈·누적 판매액·이월 시간·카드 가격·보관 수가 음수이거나 규칙 값이 생성자의 허용 범위 밖 | false, game은 null |
| Game.TryRestore | 예약이 팩 범위 밖, 보관 수 목록 길이가 팩 수와 다름, 도감 ID 중복 | false, game은 null |
| Game.TryRestore | 도감·바구니·뽑힌 카드·최고 카드가 판에 없는 카드이거나 등급이 수록 등급과 다름 | false, game은 null |
| Game.TryRestore | 처리 중인데 팩 범위 밖, 뽑힌 카드가 5장이 아님, 처리한 장수가 0~5 밖, 다른 팩의 카드, 5장을 다 처리했는데 히트 대기도 아님 | false, game은 null |
| Game.TryRestore | 유휴인데 히트 대기이거나 처리하지 않은 카드가 남음 | false, game은 null |
| Game.TryRestore | 히트 대기인데 처리한 장수가 0이거나 마지막으로 처리한 카드가 히트가 아님 | false, game은 null |
| Game.CanResume | save가 null이거나 HasCleared가 true | false |

## 테스트 시나리오

공통 준비: 이슈 3과 같은 팩 3개를 쓴다. 0번은 가격 1.00·해금 없음·1등급 [A2, A1, A3], 1번은 가격 4.50·해금 0·1등급 [B1, B2], 2번은 가격 20·해금 50·1등급 [C1]이다. 2~6등급은 팩마다 `A-g2`, `B-g6`처럼 한 장씩이다. 모든 팩의 슬롯은 고정 1·1·2·3, 평소 4, 히트 6, 기본 히트 확률 0.03이다. 시작 보유금 5, 카드 시세 1, 등록 보너스 0.5, 팩 완성 보너스 0.1, 보관 가중치 0.01, 판매 엔딩 금액 100, 튜토리얼 팩 인덱스 1, 자동 처리 팩 인덱스 2다. 난수는 히트 판정에 9999(히트 아님), 카드 고르기에 0(첫 번째)을 준다. 시나리오에 적은 값은 이 값 대신 쓴다.

- 기본 데이터: 시작 보유금 6에서 0번 팩을 2번 사고 하나를 열어 2장을 처리한 판의 `ToSave`다. 예약은 [0], 도감은 [A2], 바구니는 A2 1장, 뽑힌 카드는 [A2, A2, A-g2, A-g3, A-g4], 처리한 장수는 2다.
- 히트 대기 데이터: 1번 팩을 1번 사서 열고 5장을 처리한 판의 `ToSave`다. 뽑힌 카드는 [B1, B1, B-g2, B-g3, B-g6]이고, B-g6이 선택을 기다리며 최고 카드다.
- 두 팩 데이터: 0번과 1번 팩만 있고 자동 처리 팩 인덱스가 1인 새 판의 `ToSave`다.
- 클리어한 판: 6등급 시세 9, 판매 엔딩 금액 1.00이다. 1번 팩을 사서 5장을 처리하고 B-g6을 보관한 뒤, 바구니의 B1 1장을 정산해 1.00으로 클리어한다.
- 데이터를 고치는 시나리오는 적힌 값만 고치고 나머지는 그대로 둔다. "각각"은 데이터를 매번 새로 만들어 한 곳씩만 고치고, 반환값을 모아 한 번에 확인한다는 뜻이다.

### Game.CanResume

- [x] [정상] CanResume — 저장 데이터가 null이면 false다 (AC-1)
- [x] [정상] CanResume — 기본 데이터면 true다 (AC-2)
- [x] [정상] CanResume — 클리어한 판의 ToSave면 false다 (AC-3)
- [x] [경계] CanResume — 판매 엔딩 금액 1.00인 판에서 0번 팩의 2장을 처리하고 A2를 정산해, 엔딩은 달성했지만 처리 중이라 클리어 전인 데이터면 true다 (추가)
- [x] [경계] CanResume — 기본 데이터의 Version이 CurrentVersion + 1이면 true다 (추가)

### Game.ToSave

- [x] [정상] ToSave — 새로 만든 판이면 Version은 1이다 (AC-4)
- [x] [정상] ToSave — 클리어한 판이면 HasCleared는 true다 (AC-3)
- [x] [정상] ToSave — 클리어한 판이면 SalesEndingAchieved는 true, DexEndingAchieved는 false다 (AC-3) (이미 동작)
- [x] [정상] ToSave — 클리어한 판이면 BestCard는 ID B-g6, Grade 6, MarketPrice 9다 (AC-3) (이미 동작)

### Game.TryRestore

- [x] [경계] TryRestore — 새 판의 데이터에서 Money, TotalSales, IncomeRemainderSeconds가 모두 0이면 true다 (AC-5) (이미 동작)
- [x] [경계] TryRestore — 두 팩 데이터의 Reservations가 [1]이면 true다 (AC-6) (이미 동작)
- [x] [예외] TryRestore — save가 null이면 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 Version이 CurrentVersion + 1이면 false다 (AC-4)
- [x] [예외] TryRestore — 기본 데이터의 Version이 CurrentVersion + 1이면 game은 null이다 (AC-4)
- [x] [예외] TryRestore — 기본 데이터의 Version이 0이면(버전이 빠진 데이터) false다 (AC-4)
- [x] [예외] TryRestore — 클리어한 판의 ToSave면 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 Money가 -1이면 false다 (AC-5)
- [x] [예외] TryRestore — 기본 데이터의 TotalSales가 -1이면 false다 (AC-5)
- [x] [예외] TryRestore — 기본 데이터의 IncomeRemainderSeconds가 -1이면 false다 (AC-5)
- [x] [예외] TryRestore — 두 팩 데이터의 Reservations가 [2]면 false다 (AC-6)
- [x] [예외] TryRestore — 두 팩 데이터의 Reservations가 [-1]이면 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 RegisteredIds에 X를 더하면 false다 (AC-7)
- [x] [예외] TryRestore — 기본 데이터의 바구니 카드 ID가 X면 false다 (AC-7)
- [x] [예외] TryRestore — 기본 데이터의 ActiveCards[4] 카드 ID가 X면 false다 (AC-7)
- [x] [예외] TryRestore — 기본 데이터의 CardValues에 X의 가격 1을 더하고 바구니 카드 ID를 X로 바꿔도 false다 (AC-7)
- [x] [예외] TryRestore — 기본 데이터의 바구니 카드 A2의 Grade가 2면 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 ActiveCards[4] 카드 A-g4의 Grade가 3이면 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 RegisteredIds가 [A2, A2]면 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 NextCardIndex가 6이면 false다 (AC-8)
- [x] [예외] TryRestore — 기본 데이터의 NextCardIndex가 -1이면 false다 (추가)
- [x] [예외] TryRestore — 히트 대기 데이터의 ActivePackIndex가 null이면 false다 (AC-8)
- [x] [예외] TryRestore — 히트 대기 데이터의 NextCardIndex가 0이면 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 HitPending이 true면(마지막으로 처리한 카드가 일반 카드) false다 (추가)
- [x] [예외] TryRestore — 히트 대기 데이터의 HitPending이 false면(5장을 다 처리했는데 처리 중) false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 ActivePackIndex가 null이면(유휴인데 처리하지 않은 3장이 남음) false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 ActivePackIndex가 3이면 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 ActivePackIndex가 1이면(뽑힌 카드는 0번 팩) false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 ActiveCards에서 마지막 카드를 빼 4장이면 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 Packs가 null이면 예외 없이 false다 (AC-9)
- [x] [예외] TryRestore — 기본 데이터의 CardValues가 null이면 예외 없이 false다 (AC-9)
- [x] [예외] TryRestore — 기본 데이터의 Packs가 빈 목록이면 예외 없이 false다 (AC-9)
- [x] [예외] TryRestore — 기본 데이터의 CardValues에서 수록 카드 A1을 빼면 예외 없이 false다 (AC-9)
- [x] [예외] TryRestore — 기본 데이터의 CardValues에서 A1이 -1이면 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 Reservations, RegisteredIds, SellBasket, KeptHitCounts, ActiveCards를 각각 null로 바꾸면 모두 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 Packs[0], RegisteredIds[0], SellBasket[0], ActiveCards[4]를 각각 null로 바꾸면 모두 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 SellBasket[0].Card, SellBasket[0].Card.Id, ActiveCards[4].Card, ActiveCards[4].Card.Id를 각각 null로 바꾸면 모두 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 0번 팩에서 FixedGrades, CardsByGrade, 1등급 목록, 1등급 첫 카드, 1등급 첫 카드의 Id를 각각 null로 바꾸면 모두 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 KeptHitCounts를 각각 [0, 0], [0, 0, 0, 0], [0, -1, 0]으로 바꾸면 모두 false다 (추가)
- [x] [예외] TryRestore — 히트 대기 데이터의 BestCard에서 Card를 null, Card.Id를 X, Grade를 5, MarketPrice를 -1로 각각 바꾸면 모두 false다 (추가)
- [x] [예외] TryRestore — 기본 데이터의 RegistrationBonusRate 1.1, SalesEndingAmount 0, TutorialHitPackIndex 3, AutoProcessPackIndex 3을 각각 넣으면 모두 false다 (추가)

추가한 이유: 서버 데이터는 어느 참조 값이든 null일 수 있고 값끼리 맞지 않을 수 있다. 검사에서 빠지면 예외가 밖으로 나오거나, 복원에 성공한 뒤 다음 팩을 영영 열지 못하는 판이 된다. 클리어한 판을 `TryRestore`에 바로 넣어 다시 플레이하는 길도 막는다. 엔딩만 달성한 처리 중인 판은 이어할 수 있어야 하므로 클리어와 구분한다.

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 | CanResume null |
| AC-2 | CanResume 기본 데이터 |
| AC-3 | CanResume 클리어한 판, ToSave HasCleared, 엔딩 두 개, BestCard |
| AC-4 | ToSave Version 1, 다른 버전의 반환값과 game null, 버전 0 |
| AC-5 | Money·TotalSales·IncomeRemainderSeconds가 각각 -1, 세 값이 모두 0이면 성공 |
| AC-6 | 두 팩의 예약 [2] 실패, 예약 [1] 성공 |
| AC-7 | 도감·바구니·뽑힌 카드의 X, 가격만 있는 X |
| AC-8 | 처리한 장수 6, 처리 중인 팩 없는 히트 대기 |
| AC-9 | Packs null과 빈 목록, CardValues null과 수록 카드 가격 누락 |

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 7, 경계 4, 예외 39 |
| RED | OK | 새 테스트 50개 중 46개 실패(구현 없음 5, 아직 안 함 41), 4개는 이미 동작 |
| GREEN | OK | 1번째 시도, 실패 46 → 0, 깨뜨려 보기 2개 실패 확인 |
| 검증 | OK | ✅ 9 |
| 리팩터 | OK | 고침 1, 건너뜀 0, 테스트 459개 통과 |
| 커밋 | OK | 이 문서가 든 커밋 |

### 사람이 볼 것

- 새로 지은 이름: GameSave.CurrentVersion, GameSave.Version, Game.CanResume
- 검증 제안 시나리오(코드는 이미 거르지만 지키는 테스트가 없음):
  - 0번 팩의 FixedGrades 3개, 수록 카드 없는 NormalGrade 7, BaseHitChance -0.01과 1.01, Price 0이면 false
  - 0번 팩 CardsByGrade에 키 9가 있으면 false
  - 0번 팩에 UnlockCost가 있거나 1번 팩의 UnlockCost가 null 또는 -1이면 false
  - RegistrationBonusRate, CompletionBonusPerPack, KeptHitWeight가 음수면 false
  - 도감 엔딩으로 클리어한 판의 HasCleared와 DexEndingAchieved는 true
- 검증이 찾은 빈틈: 히트 대기 카드가 도감에 등록되지 않은 데이터는 복원에 성공한다. 「실패하는 경우」 표에 없는 조합
- 알리기만 한 것: 등급 상한 8과 고정 슬롯 수 4가 여러 파일에 흩어짐. Game.IsValidPack은 팩 생성자의 허용 범위를 다시 적은 것이라 GamePack 검사를 바꾸면 함께 고쳐야 함
