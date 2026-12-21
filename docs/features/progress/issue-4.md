# 이슈 4. Game 진행 연결

- 기준: [issues.md](issues.md) 이슈4
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Progress/GameProgressIntegrationTests.cs

## 시그니처

Core/InGame/Game.cs에 기존 생성자를 유지하고 아래 오버로드와 멤버를 추가한다.

```csharp
public Game(IReadOnlyList<GamePack> packs, IReadOnlyDictionary<string, decimal> cardValues,
    decimal startingMoney, decimal registrationBonusRate, decimal completionBonusPerPack,
    decimal keptHitWeight, int tutorialHitPackIndex, IRandomSource random,
    decimal salesEndingAmount, int autoProcessPackIndex);
public GameProgress Progress { get; }
public BestCard? BestCard { get; }
public bool CanPlay { get; }
public bool AutoProcessUnlocked { get; }
public bool TryChooseInfiniteMode();
public bool TryEndGame();
public bool TryResume();
```

판매 목표는 PackPricing.SalesEnding 결과를 전달한다. 자동 처리 팩 인덱스는 기획 표의 순서를0 기반으로 바꿔 전달한다. 기존 생성자는 진행 설정 없이 동작하는 호환 경로(Progress=null, CanPlay=true)로 유지하며 실제 게임 조립은 새 오버로드를 사용한다.

개봉 성공 시 전체5장의 최고 기록을 갱신한다. 분류·히트 선택·정산 뒤 엔딩 플래그를 기록하고 실제 유휴 여부를 함께 전달한다. 처리 중에는 Playing을 유지하고 마지막 카드 또는 히트 선택 완료 시에만 클리어한다(2026-12-22 사용자 결정). 전체 도감 완성은 모든 팩 수록 ID가 전역 도감에 있는지로 확인한다. 선택 대기·종료 상태는 처리 중인 팩과 히트 대기가 없으며 구매·개봉은false, 정산·Tick은0으로 중단한다. 분류·히트 선택은 기존의 처리할 카드 없음 검사로 중단한다. 예약·바구니·이월 시간은 유지한다. 음수 시간이나 null Spec은 중단 상태에서도 기존 예외 계약을 지킨다.

### 실패하는 경우

새 생성자의 대상 팩 인덱스 범위 밖 또는 양수 아닌 판매 목표는 ArgumentOutOfRangeException이다. 기존 생성자 검사는 그대로다. 진행 설정 없는 호환 Game에서 모드 선택은 false다.

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 정상 | 목표1000, 자동팩 해금9.13, Tick으로 보유금 증가 후 일반팩3개 판매 | 수익으로 미해금, 판매14 후 자동 해금 | AC-1 |
| 2 | 정상 | 유휴에서 목표3, 중복 바구니4 정산 | 즉시 판매 클리어·선택대기, 처리팩·히트대기 없음 | AC-2 |
| 3 | 정상 | 세 팩 공통 A,H 등록 후 히트 선택 완료 | 유휴에서 도감 엔딩, 등록2종으로 충분 | AC-3 |
| 4 | 정상 | H 등록으로 조건 충족한 히트 선택 대기 후 보관 | 처리 중 Playing, 히트 선택 완료 후 유휴 클리어, 무한 선택 후 예약 재개 | AC-4 |
| 5 | 정상 | 판매 클리어 뒤 종료·이어하기 | Infinite로 같은 예약 재개 | AC-5 |
| 6 | 정상 | 고정가 A100, 시세 H10 팩 개봉 성공 | 분류 전 H 최고 기록, 등록0 | AC-6 |
| 7 | 예외 | 개봉 난수 실패 | 최고null, 예약·플래그 유지 | AC-6 |
| 8 | 정상 | 유휴인 선택 대기에서 구매·개봉·정산·Tick | false 또는0으로 중단, 팩·히트대기 없음과 기존 데이터 유지 | AC-2 |
| 9 | 정상 | 유휴인 종료 상태에서 구매·개봉·정산·Tick | 모두 중단, 팩·히트대기 없음과 기존 데이터 유지 | AC-5 |
| 10 | 정상 | 도감 클리어 뒤 무한 선택·정산으로 판매 엔딩 달성 | 두 플래그true, 모드는Infinite 유지 | AC-4, AC-5 |
| 11 | 예외 | 자동 팩 인덱스-1 | ArgumentOutOfRangeException | 추가 |
| 12 | 예외 | 판매 목표0 | ArgumentOutOfRangeException | 추가 |
| 13 | 예외 | 선택 대기 중 음수 Tick | 예외, 돈·시간·모드 유지 | 추가 |
| 14 | 경계 | 앞 팩에서 H,J 획득 후 다음 팩 첫 A로 조건 충족 | 남은4장 계속 분류, 마지막 일반 카드 완료 순간 유휴 클리어 | AC-3, AC-7 |
| 15 | 정상 | 팩 처리 중 정산으로 판매 목표 도달 | 판매 플래그 기록·Playing 유지, 마지막 일반 카드 처리 후 클리어 | AC-8 |
| 16 | 정상 | 히트 대기 중 도감 충족·정산으로 판매 충족 | 둘 다 기록하지만 Playing 유지, 마지막 히트 판매 후 한 번만 유휴 클리어 | AC-9 |

GameProgress.Evaluate의 기존2인자는 유휴 평가이며 새3인자 오버로드에 실제 유휴 여부를 전달한다. 기존 공개 시그니처는 변경하지 않는다. 유휴 정산 즉시 클리어는 사용자 확인이 필요한 구현 기본값이다.

검증: Claude 독립 검증 예정. 시작 화면 이동과 세이브 복원은 View·save에서 연결한다.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 시나리오 | OK | 분류 중단·대기 히트 재개 조건을 팩 처리 완료 후 클리어로 교체 |
| RED | OK | 기존4개 시나리오 갱신과 신규2개로6개 실패, 나머지323개 통과 |
| GREEN | OK | 전체329개 통과, Game이 처리 중에도 유휴로 전달하는 변이에서4개 실패 후 복원 |
| 검증 | 대기 | Claude 독립 검증 예정 |
| 리팩터 | OK | 불필요한 분류·히트 선택의 CanPlay 검사 제거, 기존 처리 상태 검사 유지, 329개 통과 |
| 커밋 | OK | Game 연결·테스트·시나리오 문서 함께 커밋 |

유휴 클리어와 처리 중 엔딩 기록을 구분한다. 선택 대기·종료 상태에 팩이나 히트 대기가 없음을 테스트하며 무한 모드에서 예약만 이어간다. 기존 공개 시그니처는 유지했다.
