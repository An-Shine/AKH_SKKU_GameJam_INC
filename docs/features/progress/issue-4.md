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

개봉 성공 시 전체5장의 최고 기록을 갱신한다. 분류·히트 선택·정산 뒤 엔딩 조건을 평가하며 전체 도감 완성은 모든 팩 수록 ID가 전역 도감에 있는지로 확인한다. 선택 대기·종료 상태에서 입력 Try 메서드는 false, 정산·Tick은0으로 중단한다. 기존 카드·바구니·예약·이월 시간은 유지한다. 음수 시간이나 null Spec은 중단 상태에서도 기존 예외 계약을 지킨다.

### 실패하는 경우

새 생성자의 대상 팩 인덱스 범위 밖 또는 양수 아닌 판매 목표는 ArgumentOutOfRangeException이다. 기존 생성자 검사는 그대로다. 진행 설정 없는 호환 Game에서 모드 선택은 false다.

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 정상 | 목표1000, 자동팩 해금9.13, Tick으로 보유금 증가 후 일반팩3개 판매 | 수익으로 미해금, 판매14 후 자동 해금 | AC-1 |
| 2 | 정상 | 목표3, 중복 바구니4 정산 | 판매 클리어·선택대기, CanPlay=false | AC-2 |
| 3 | 정상 | 세 팩 공통 A,H 등록 | 도감 엔딩, 등록2종으로 충분 | AC-3 |
| 4 | 정상 | 마지막 H로 클리어·선택대기, 무한 선택 | H 선택 재개·보관, 기존 예약 개봉 가능 | AC-4 |
| 5 | 정상 | 판매 클리어 뒤 종료·이어하기 | Infinite로 같은 예약 재개 | AC-5 |
| 6 | 정상 | 고정가 A100, 시세 H10 팩 개봉 성공 | 분류 전 H 최고 기록, 등록0 | AC-6 |
| 7 | 예외 | 개봉 난수 실패 | 최고null, 예약·플래그 유지 | AC-6 |
| 8 | 정상 | 선택 대기 상태에서 모든 게임 동작 | 구매·개봉·분류·히트선택 false, 정산·Tick0, 상태 동일 | AC-2 |
| 9 | 정상 | 종료 상태에서 모든 게임 동작 | 모두 중단, 상태 동일 | AC-5 |
| 10 | 정상 | 도감 클리어 뒤 무한 선택·정산으로 판매 엔딩 달성 | 두 플래그true, 모드는Infinite 유지 | AC-4, AC-5 |
| 11 | 예외 | 자동 팩 인덱스-1 | ArgumentOutOfRangeException | 추가 |
| 12 | 예외 | 판매 목표0 | ArgumentOutOfRangeException | 추가 |
| 13 | 예외 | 선택 대기 중 음수 Tick | 예외, 돈·시간·모드 유지 | 추가 |
| 14 | 경계 | 앞 팩에서 H,J 획득 후 다음 팩 첫 A로 도감 완성 | 남은4장 분류 중단, NextCardIndex1·바구니 유지 | AC-3, AC-4, 이미 동작 보강 |

검증: Claude 독립 검증 예정. 시작 화면 이동과 세이브 복원은 View·save에서 연결한다.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 시나리오 | OK | 위 표의 시그니처와 AC 대응으로 확정 |
| RED | OK | 신규 13 개 실패, 기존 309 개 통과 |
| GREEN | OK | 보강 후323개 통과, 전체 정지 검사 변이4개와 추가 분류 정지 변이1개 실패 후 복원 |
| 검증 | 대기 | Claude 독립 검증 예정 |
| 리팩터 | OK | 고칠 것 없음, 323 개 통과 유지 |
| 커밋 | OK | 이 이슈의 문서·구현·테스트와 Unity 생성 meta 함께 커밋 |

직접 수행한 TDD 결과이며 완료 조건 충족의 독립 판정은 포함하지 않는다.

최종 점검에서 다른 팩의 H,J를 먼저 등록하고 다음 팩 첫 A가 도감을 완성하는 실제 흐름의 경계 테스트1개를 보강했다. 구현은 이미 동작했고 분류 메서드의 CanPlay 검사만 제거하면 새 테스트가 실패했다. 검사 복원 후323개 통과를 확인했으며 Game 구현은 변경하지 않았다.
