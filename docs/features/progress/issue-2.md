# 이슈 2. 클리어와 모드 전환

- 기준: [issues.md](issues.md) 이슈2
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Progress/GameClearTests.cs

## 시그니처

Core/InGame/Progress/GameMode.cs에 enum을 추가한다.

```csharp
public enum GameMode { Playing, ClearChoice, Infinite, Ended }
```

Core/InGame/Progress/GameProgress.cs에 추가한다.

```csharp
public bool SalesEndingAchieved { get; }
public bool DexEndingAchieved { get; }
public bool HasCleared { get; }
public GameMode Mode { get; }
public bool CanPlay { get; }
public bool Evaluate(decimal totalSales, bool dexComplete);
public bool Evaluate(decimal totalSales, bool dexComplete, bool isIdle);
public bool TryChooseInfiniteMode();
public bool TryEndGame();
public bool TryResume();
```

Evaluate는 엔딩 플래그를 먼저 누적하고 isIdle=true인 호출에서만 새 클리어를 true로 알린다. 처리 중 isIdle=false면 조건이 충족되어도 Playing을 유지한다(2026-12-22 사용자 결정). 기존2인자 시그니처는 유휴 평가(isIdle=true)로 유지한다. 선택 대기·종료 상태에서는 평가를 진행하지 않는다. 무한 모드에서는 플래그만 기록하며 다시 알리지 않는다. TryResume은 종료한 클리어 판을 무한 모드로 바꾼다.

### 실패하는 경우

Evaluate의 음수 판매액은 ArgumentOutOfRangeException이며 상태를 유지한다. 잘못된 순서의 선택·종료·이어하기는 false이며 상태를 유지한다.

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 경계 | 목표100, 판매99.99, 미완성 | 알림false, 플래그false, Playing·플레이가능 | AC-1 |
| 2 | 경계 | 유휴, 목표100, 판매100, 미완성 | 판매true, 클리어true, 알림true, 선택대기·플레이불가 | AC-2 |
| 3 | 정상 | 유휴, 판매0, 도감완성 | 도감true, 판매false, 알림true | AC-3 |
| 4 | 정상 | 유휴, 두 조건 동시에 만족 | 두 플래그true, 알림1회 | AC-4 |
| 5 | 경계 | 같은 완료 상태 재평가 | 추가 알림false | AC-4 |
| 6 | 정상 | 판매 클리어 뒤 무한 선택, 이후 도감완성 | 두 플래그true, 알림false, Infinite·플레이가능 | AC-5 |
| 7 | 정상 | 도감 클리어 뒤 종료·이어하기 | HasCleared 유지, Infinite·플레이가능 | AC-6 |
| 8 | 예외 | 클리어 전 선택·종료·이어하기 | 모두false, Playing 유지 | AC-7 |
| 9 | 예외 | 무한 선택 후 재선택·종료·이어하기 | 모두false, Infinite 유지 | AC-7 |
| 10 | 경계 | 종료 상태 재평가 | 추가 엔딩·알림 없음, 플레이불가 | 추가 |
| 11 | 예외 | 음수 판매액 | 예외, 상태 유지 | 추가 |
| 12 | 경계 | PackPricing.SalesEnding(40.13,83) 목표, 판매3330.78 뒤3330.79 | 경계에서만true | 추가 |
| 13 | 정상 | 처리 중 판매100, 도감미완성 | 판매true, HasCleared·알림false, Playing | AC-8 |
| 14 | 정상 | 처리 중 판매0, 도감완성 | 도감true, HasCleared·알림false, Playing | AC-8 |
| 15 | 경계 | 처리 중 판매100 기록 후 유휴 입력0·미완성 | 이전 판매 달성을 보존해 클리어 | AC-9 |
| 16 | 정상 | 처리 중 두 조건 달성 후 유휴 평가와 재평가 | 두 플래그 유지, 첫 유휴만 알림true | AC-4, AC-9 |

검증: Claude 독립 검증 예정.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 시나리오 | OK | 위 표의 시그니처와 AC 대응으로 확정 |
| RED | OK | 신규 4 개 실패, 기존 323 개 통과 |
| GREEN | OK | 전체 327 개 통과, 유휴 조건 제거 변이로 4 개 실패 후 복원 |
| 검증 | 대기 | Claude 독립 검증 예정 |
| 리팩터 | OK | 고칠 것 없음, 327 개 통과 유지 |
| 커밋 | OK | 이 이슈의 문서·구현·테스트와 Unity 생성 meta 함께 커밋 |

직접 수행한 TDD 결과이며 완료 조건 충족의 독립 판정은 포함하지 않는다.
