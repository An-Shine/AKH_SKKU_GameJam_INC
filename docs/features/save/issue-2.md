# 이슈 2. 진행 상태 왕복

- 기준: [issues.md](issues.md) 이슈 2
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Save/GameSaveStateTests.cs

## 시그니처

기존 public 시그니처는 바꾸지 않고 멤버만 더한다. (새)는 이슈·기획서에 없어 새로 만든 이름이다.

파일: Assets/02_Scripts/Core/OutGame/Save/GameSave.cs (멤버 추가)

```csharp
public decimal Money { get; set; }
public decimal TotalSales { get; set; }
public decimal IncomeRemainderSeconds { get; set; }
public List<int> Reservations { get; set; }            // 팩 인덱스, 산 순서
public List<string> RegisteredIds { get; set; }        // 도감에 등록한 카드 ID
public List<OpenedCardSave> SellBasket { get; set; }   // 담긴 순서
public List<int> KeptHitCounts { get; set; }           // (새) 팩 순서대로 히트 보관 수, 길이는 팩 수
public bool TutorialHitUsed { get; set; }
public BestCardSave BestCard { get; set; }             // 최고 카드가 없으면 null
```

파일: Assets/02_Scripts/Core/OutGame/Save/OpenedCardSave.cs (새)

```csharp
// 팩에서 나온 카드 한 장의 저장 데이터
public sealed class OpenedCardSave
{
    public CardSave Card { get; set; }
    public int Grade { get; set; }
    public bool IsHit { get; set; }
}
```

파일: Assets/02_Scripts/Core/OutGame/Save/BestCardSave.cs (새)

```csharp
// 최고 카드의 저장 데이터
public sealed class BestCardSave
{
    public CardSave Card { get; set; }
    public int Grade { get; set; }
    public decimal MarketPrice { get; set; }
}
```

파일: Assets/02_Scripts/Core/InGame/Economy/Economy.cs (멤버 추가)

```csharp
// 저장된 판매액과 이월 시간 및 예약 되돌리기 (결제 없음, 보유금은 생성자로 받음)
internal void Restore(decimal totalSales, decimal incomeRemainderSeconds, IReadOnlyList<int> reservations);   // (새)
```

파일: Assets/02_Scripts/Core/InGame/Dex/Dex.cs (멤버 추가)

```csharp
// 저장된 등록과 바구니 및 보관 수 되돌리기 (등록 보너스 없음)
internal void Restore(IReadOnlyList<string> registeredIds, IReadOnlyList<OpenedCard> sellBasket, IReadOnlyList<int> keptCounts);   // (새)
```

파일: Assets/02_Scripts/Core/InGame/Progress/BestCardTracker.cs (멤버 추가)

```csharp
// 저장된 최고 카드 되돌리기
internal void Restore(BestCard? best);   // (새)
```

- `Game.ToSave`와 `Game.TryRestore`는 시그니처 그대로 위 값을 함께 저장하고 복원한다.
- `Restore` 세 개는 `Game.TryRestore`만 부르는 `internal`이다. 테스트는 부르지 않고 `Game`의 public 멤버로 확인한다.
- 저장 데이터 타입은 이슈 1처럼 인자 없는 생성자와 get/set 프로퍼티만 가진다. JSON 코드와 특성은 넣지 않는다.
- 이슈 3의 뽑힌 카드는 `OpenedCardSave`를 다시 쓰고, `GameSave`에 프로퍼티를 더해 잇는다. 처리 중인 판과 엔딩 기록은 이슈 3에서 정하므로 여기서는 시나리오로 만들지 않는다.

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| Game.TryRestore | random이 null | ArgumentNullException (이슈 1과 같음) |
| Game.TryRestore | 이슈 2의 값이 null이거나 음수이거나 판에 없는 팩·카드를 가리킴 | 이슈 4에서 정함 (`false`, game은 null) |
| Game.ToSave | 진행 설정 없는 판 | InvalidOperationException (이슈 1과 같음) |

## 테스트 시나리오

공통 준비: 이슈 1과 같은 팩 3개를 쓴다. 0번은 가격 1.00·해금 없음, 1번은 가격 4.50·해금 9.13, 2번은 가격 20·해금 50이다. 모든 팩의 슬롯은 고정 1·1·2·3, 평소 4, 히트 6, 기본 히트 확률 0.03이다. 0번 팩 1등급은 [A2, A1, A3]이고, 나머지 등급의 카드는 `A-g5`(0번 팩 5등급), `B-g6`(1번 팩 6등급)처럼 부른다. 시작 보유금 5, 카드 시세 1(5등급은 2.37), 등록 보너스 0.5, 팩 완성 보너스 0.1, 보관 가중치 0.01, 판매 엔딩 금액 100, 튜토리얼 팩 인덱스 1, 자동 처리 팩 인덱스 2다. 시나리오에 적은 값은 이 값 대신 쓴다. 난수는 히트 판정에 9999(히트 아님), 카드 고르기에 0(첫 번째)을 준다. "왕복"은 `ToSave` 결과를 `TryRestore`에 넣는 것이고, 저장하는 판은 모두 유휴 상태다.

### Game.ToSave / Game.TryRestore

- [x] [정상] 왕복 — 시작 보유금 0, 0번 팩 가격 44.44, 5등급 시세 56.78인 판에서 그 카드 1장을 정산하고 0번 팩을 1번 사면 복원한 Money는 12.34다 (AC-1)
- [x] [정상] 왕복 — 바구니의 시세 56.78 카드 1장을 정산했으면 복원한 TotalSales는 56.78이다 (AC-1)
- [x] [정상] 왕복 — 지급 간격 10초로 3.5초를 Tick했으면 복원한 IncomeRemainderSeconds는 3.5다 (AC-1)
- [x] [정상] 왕복 — 시작 보유금 7.00, 1번 팩 해금 금액 0인 판에서 0번, 1번, 0번 순서로 사면 복원한 Reservations는 [0, 1, 0]이다 (AC-2)
- [x] [정상] 왕복 — 같은 구매 뒤 보유금이 0.50이면 복원한 Money는 0.50이다 (AC-2)
- [x] [정상] 왕복 — 도감에 A1, A2만 등록했으면 복원한 Dex.RegisteredIds는 순서와 관계없이 A1, A2 두 개다 (AC-3)
- [x] [정상] 왕복 — 0번 팩을 사서 5장을 모두 처리해 신규 4장 보너스 2.00을 받아 보유금이 6.00이면 복원한 Money는 6.00이다 (AC-3)
- [x] [정상] 왕복 — 바구니가 A-g5, 판매하기로 한 히트 B-g6, A-g5 순서면 복원한 SellBasket의 카드 ID는 [A-g5, B-g6, A-g5]다 (AC-4)
- [x] [정상] 왕복 — 같은 바구니면 복원한 SellBasket의 Grade는 [5, 6, 5]다 (AC-4)
- [x] [정상] 왕복 — 같은 바구니면 복원한 SellBasket의 IsHit는 [false, true, false]다 (AC-4)
- [x] [정상] 왕복 — 1번 팩의 히트 카드를 2번 보관했으면 복원한 Dex.KeptCount는 0번, 1번, 2번 팩 순서로 0, 2, 0이다 (AC-5)
- [x] [정상] 복원한 판 TryStartNextPack — 시작 보유금 9.00, 1번 팩 해금 금액 0인 판에서 1번 팩을 2번 사서 하나를 열어 모두 처리한 뒤 왕복하고 남은 예약을 열면 true이고 ActiveCards의 5번째 IsHit는 false다 (AC-6)
- [x] [정상] 왕복 — 1번 팩(해금 금액 0)의 튜토리얼 히트로 시세 9인 B-g6을 뽑았으면 복원한 BestCard는 ID B-g6, Grade 6, MarketPrice 9다 (AC-7)
- [x] [정상] TryRestore — 0번 팩을 1번 사서 보유금 4.00일 때 저장하고, 원래 판에서 0번 팩을 더 사고 정산해도 복원한 Money는 4.00이다 (AC-8)
- [x] [정상] TryRestore — 예약이 [0]일 때 저장하고, 원래 판에서 0번 팩을 더 사도 복원한 Reservations는 [0]이다 (AC-8)
- [x] [정상] TryRestore — 바구니에 A-g5 1장이 있을 때 저장하고, 원래 판에서 정산해도 복원한 SellBasket의 카드 ID는 [A-g5]다 (AC-8)
- [x] [정상] 복원한 판 Settle — 바구니에 시세 2.37인 A-g5 1장을 두고 왕복한 뒤 정산하면 복원한 판의 TotalSales는 2.37이다 (추가)
- [x] [경계] 왕복 — 팩을 연 적이 없으면 복원한 BestCard는 null이다 (AC-7) (이미 동작)
- [x] [경계] 왕복 — 새로 만든 판이면 복원한 Reservations, Dex.RegisteredIds, Dex.SellBasket의 Count는 모두 0이다 (추가) (이미 동작)
- [x] [경계] 왕복 — 시작 보유금이 5.185면 복원한 Money는 반올림 없이 5.185다 (추가)
- [x] [경계] 왕복 — 이미지 없는 카드가 바구니에 1장 있으면 복원한 SellBasket[0].Card.HasImage는 false다 (추가)
- [x] [경계] 복원한 판 Tick — 간격 10초, 기본 금액 1.00으로 3.5초가 이월된 판을 왕복한 뒤 6.5초를 Tick하면 1.00을 반환한다 (추가)
- [x] [경계] 복원한 판 TryStartNextPack — 1번 팩(해금 금액 0)을 사기만 하고 왕복한 뒤 열면 true이고 ActiveCards의 5번째 IsHit는 true다 (추가)
- [x] [경계] 복원한 판 TryStartNextPack — 최고 카드가 시세 9인 B-g6이고 예약 [0]이 남은 판을 왕복한 뒤, 히트 판정 난수 0으로 0번 팩에서 시세 9인 A-g6을 뽑아도 BestCard의 ID는 B-g6이다 (추가)
- [x] [경계] TryRestore — 예약 1개, 등록 1종, 바구니 1장, 0번 팩 보관 1인 판을 복원한 뒤 저장 데이터의 Reservations, RegisteredIds, SellBasket, KeptHitCounts를 비워도 복원한 판의 네 값은 모두 1이다 (추가)
- [x] [예외] 복원한 판 TryBuy — 보유금 0.50인 판을 왕복한 뒤 가격 1.00인 0번 팩을 사면 false이고 Money는 0.50이다 (추가)

추가한 이유: 보유금 반올림, 이미지 유무 누락, 저장 데이터와 판의 목록 공유, 쓰지 않은 튜토리얼 히트를 쓴 것으로 되살리는 실수는 완료 조건만으로 드러나지 않는다. 복원한 판에서 정산·자동 수익·최고 카드 비교·구매가 이어지는지도 확인한다. 깨진 데이터의 예외는 이슈 4에서 다룬다.

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 | 왕복 Money 12.34, 왕복 TotalSales 56.78, 왕복 IncomeRemainderSeconds 3.5 |
| AC-2 | 왕복 Reservations [0, 1, 0], 왕복 Money 0.50 |
| AC-3 | 왕복 RegisteredIds, 등록 보너스를 받은 판의 왕복 Money 6.00 |
| AC-4 | 왕복 SellBasket의 카드 ID·장수·순서, Grade, IsHit |
| AC-5 | 왕복 KeptCount 0, 2, 0 |
| AC-6 | 튜토리얼 히트를 쓴 판을 복원해 1번 팩 열기 |
| AC-7 | 왕복 BestCard B-g6·6·9, 왕복 BestCard null |
| AC-8 | 저장 뒤 원래 판을 바꾼 다음의 Money, Reservations, SellBasket |

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 17, 경계 8, 예외 1 |
| RED | OK | 새 테스트 26개 중 24개 실패(아직 안 함 24), 2개는 이미 동작 |
| GREEN | OK | 1번째 시도, 실패 24 → 0, 깨뜨려 보기 2개 실패 확인 |
| 검증 | OK | ✅ 8 |
| 리팩터 | OK | 고침 2, 건너뜀 0, 테스트 375개 통과 |
| 커밋 | OK | 이 문서가 든 커밋 |

### 사람이 볼 것

- 새로 지은 이름: OpenedCardSave, BestCardSave, GameSave.KeptHitCounts, Economy.Restore, Dex.Restore, BestCardTracker.Restore(뒤 세 개는 internal)
- 시그니처 자리에 적지 않았지만 고친 파일: Game.cs(ToSave와 TryRestore 본문)
- 검증 제안 시나리오: 최고 카드가 이미지 없는 카드일 때 HasImage 왕복(AC-7 경계)
- 알리기만 한 것: BestCard 생성자가 OpenedCard를 받아 복원할 때 쓰지 않는 isHit 값을 넣음
