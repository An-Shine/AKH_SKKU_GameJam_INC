# 이슈 5. Game 핵심 루프 연결

- 기준: [issues.md](issues.md) 이슈 5
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Economy/GameTests.cs

## 시그니처

Assets/02_Scripts/Core/InGame/Economy/GamePack.cs

```csharp
public sealed class GamePack
{
    public GamePack(PackSlots slots, PackCardList cards, PackPrice price);
    public PackSlots Slots { get; }
    public PackCardList Cards { get; }
    public PackPrice Price { get; }
}
```

Assets/02_Scripts/Core/InGame/Game.cs

```csharp
public sealed class Game
{
    public Game(IReadOnlyList<GamePack> packs, IReadOnlyDictionary<string, decimal> cardValues,
        decimal startingMoney, decimal registrationBonusRate, decimal completionBonusPerPack,
        decimal keptHitWeight, int tutorialHitPackIndex, IRandomSource random);
    public Dex Dex { get; }
    public decimal Money { get; }
    public decimal TotalSales { get; }
    public IReadOnlyList<int> Reservations { get; }
    public IReadOnlyList<OpenedCard> ActiveCards { get; }
    public int? ActivePackIndex { get; }
    public int NextCardIndex { get; }
    public bool IsBusy { get; }
    public bool TutorialHitUsed { get; }
    public bool IsUnlocked(int packIndex);
    public bool TryBuy(int packIndex);
    public bool TryStartNextPack();
    public bool TryProcessNextCard();
    public bool TryResolveHit(bool keep);
    public decimal Settle();
    public bool TryGrantFreePack();
}
```

GamePack은 고정 4슬롯과 평소·히트 슬롯의 유효 등급 및 실제 수록 카드를 확인한다. Game은 팩 목록과 가격 사전 및 슬롯 배열을 복사하고 Economy와 Dex를 새로 만든다. View는 ActiveCards[NextCardIndex]를 표시하고 한 장 처리가 끝날 때 TryProcessNextCard를 호출한다. 히트 선택 중에는 IsBusy가 유지된다. 카드 분류 완료 후 ActivePackIndex만 해제하고 ActiveCards는 마지막 개봉 결과로 유지한다. 다음 팩 시작 시 결과를 교체한다.

Game이 필요한 이유는 예약의 출고 시점, 카드 처리 순서, 히트 선택 대기, 보너스 지급을 각 규칙 클래스만으로 정할 수 없기 때문이다. 마지막 이슈의 범위는 핵심 경제 루프 조립이며 시간·연출·자동 처리·클리어는 포함하지 않는다.

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| Game 생성자 | 팩 목록·가격 사전·난수 null | ArgumentNullException |
| Game 생성자 | 빈 팩 목록, null 팩, 수록 카드 가격 누락 | ArgumentException |
| Game 생성자 | 등록 비율 0~1 밖, 음수 완성 보너스·보관 가중치·가격, 튜토리얼 인덱스 범위 밖 | ArgumentOutOfRangeException |
| GamePack 생성자 | null 슬롯·수록 목록 | ArgumentNullException |
| GamePack 생성자 | 고정 슬롯 수가 4 아님, 등급 1~8 밖 또는 슬롯 수록 카드 없음 | ArgumentException |
| TryStartNextPack | 현재 팩 처리 중·히트 선택 중·예약 없음 | false, 상태 유지 |
| TryProcessNextCard | 진행 중인 카드 없음·히트 선택 중 | false, 상태 유지 |
| TryResolveHit | 현재 팩 또는 대기 히트 없음 | false, 상태 유지 |
| TryStartNextPack | 외부 난수가 예외 | 예외 전달, 예약과 게임 상태 유지 |
| TryProcessNextCard | 등록 보너스로 금액 범위 초과 | OverflowException, 등록·바구니·금액·진행 위치 유지 |

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 정상 | 레어 구매 후 개봉, 연속 개봉 시도 | 5장, 한 번 차감, 중복 개봉 false, 튜토리얼 미소비 | AC-1 |
| 2 | 정상 | 같은 일반 A 5장 순차 처리 | 보너스 한 번, 바구니4장, 판매액0, 분류 뒤 유휴 | AC-2 |
| 3 | 정상 | 히트와 다음 팩 예약, 선택 전·후 진행 | 선택 전 개봉·분류 false, 판매 선택 후 다음 예약 가능 | AC-3 |
| 4 | 정상 | 에픽 첫 개봉과 두 번째 개봉, 미스 난수 | 첫 히트·플래그 true, 두 번째 미스 | AC-4 |
| 5 | 정상 | 레어 첫 히트 보관 뒤 난수350으로 재개봉 | 기본3%+보관1%=4%로 히트 | AC-5 |
| 6 | 정상 | A,H 수록 두 팩 완성, 바구니3달러, 보너스0.1 | 정산3.6, 보유13.1, 판매3.6, 바구니0 | AC-6 |
| 7 | 정상 | 돈0으로 분류 중·분류 후 파산 검사 | 처리 중 false, 분류 후 빈 바구니에서만 true | AC-7 |
| 8 | 경계 | 팩 시작 전 분류 시도 | false, 상태 유지 | 추가 |
| 9 | 경계 | 예약 없이 다음 팩 개봉 시도 | false, 상태 유지 | 추가 |
| 10 | 경계 | 히트 보관 후 다시 선택 | false, 보관 수1 유지 | 추가 |
| 11 | 예외 | 난수가 개봉 중 예외 | 결제된 예약 유지, ActivePackIndex null, 확정 미소비 | 추가 |
| 12 | 예외 | null 팩 목록 | ArgumentNullException | 추가 |
| 13 | 예외 | 수록 H의 가격 누락 | ArgumentException | 추가 |
| 14 | 예외 | 고정 슬롯이 3개인 GamePack | ArgumentException | 추가 |
| 15 | 예외 | null 난수 | ArgumentNullException | 추가 |
| 16 | 예외 | 등록 보너스 비율 -0.1 | ArgumentOutOfRangeException | 추가 |
| 17 | 정상 | 일반 5장 팩 두 개 처리 후 한 번 정산 | 자동 정산 없이 중복9장 누적, 지급9 | AC-2, AC-6 |
| 18 | 예외 | 최대 보유금 근처에서 고가 신규 카드 분류 | OverflowException, 등록·진행·돈 유지 | 추가 |

완료 조건 검증은 Claude 독립 검증 예정이다.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 시나리오 | OK | 위 표의 시그니처와 AC 대응으로 확정 |
| RED | OK | 신규 18 개 실패, 기존 239 개 통과 |
| GREEN | OK | 전체 257 개 통과, 히트 선택 전 팩 완료 허용 변이로 4 개 실패 후 복원 |
| 검증 | 대기 | Claude 독립 검증 예정 |
| 리팩터 | OK | 고칠 것 없음, 257 개 통과 유지 |
| 커밋 | OK | 이 이슈의 문서·구현·테스트와 Unity 생성 meta 함께 커밋 |

직접 수행한 TDD 결과이며 완료 조건 충족의 독립 판정은 포함하지 않는다.

RED는 최초 17개 실패 후 GREEN 256개 통과, 금액 범위 초과 보강 테스트 1개 실패 후 수정한 두 실행의 합계다. 등록 상태를 바꾸기 전에 보너스를 더할 수 있는지 검사하여 부분 등록을 방지했다.

기존 공개 시그니처는 바꾸지 않았다. 새 Game과 GamePack만 추가했으며 시간·연출·자동 정산·클리어 판정은 포함하지 않았다. 이슈 1~4 결과 표의 문자 인코딩과 상태 줄을 최종 점검에서 바로잡았다.
