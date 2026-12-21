# 이슈 3. 최고 시세1장

- 기준: [issues.md](issues.md) 이슈3, 기획서9.1의 2026-12-22 사용자 결정
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Progress/BestCardTrackerTests.cs

## 시그니처

Core/InGame/Progress/BestCard.cs

```csharp
public readonly struct BestCard
{
    internal BestCard(OpenedCard card, decimal marketPrice);
    public CardCandidate Card { get; }
    public int Grade { get; }
    public decimal MarketPrice { get; }
}
```

Core/InGame/Progress/BestCardTracker.cs

```csharp
public sealed class BestCardTracker
{
    public BestCard? Best { get; }
    public void Record(OpenedCard card, decimal marketPrice);
}
```

기록 대상은5~8등급이며 히트 여부는 기준이 아니다. 가격이 같으면 기존 기록을 유지한다. 분류·판매·보관과 독립된 기록이며 대상이 없으면 null이다.

### 실패하는 경우

Record는 음수 가격이면 ArgumentOutOfRangeException, ID 없는 기본 카드나 등급1~8 밖이면 ArgumentException이다. 실패 시 기존 기록을 유지한다.

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 정상 | 5~8등급 가격2,9,5,7 순서 기록 | 가격9인 카드 유지 | AC-1 |
| 2 | 경계 | 등급4 가격100, 등급5 가격1 | 등급5 가격1 | AC-2 |
| 3 | 정상 | A 가격5 뒤 B 가격9 | B로 교체 | AC-3 |
| 4 | 경계 | 동률 A,B,C,D 순서 | 먼저 뽑은 A | AC-4 |
| 5 | 경계 | 아무 기록 없음 | null | AC-5 |
| 6 | 경계 | 대상1장 | 그 카드 | AC-5 |
| 7 | 예외 | 기존 A 이후 음수 가격 | 예외, A 유지 | 추가 |
| 8 | 예외 | 기본 OpenedCard | ArgumentException | 추가 |
| 9 | 예외 | 등급9 | ArgumentException | 추가 |
| 10 | 경계 | 등급5 가격0 | 유효한0원 기록 | 추가 |

검증: Claude 독립 검증 예정. 서버 표와 기존 마이그레이션은 수정하지 않는다.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 시나리오 | OK | 위 표의 시그니처와 AC 대응으로 확정 |
| RED | OK | 신규 10 개 실패, 기존 299 개 통과 |
| GREEN | OK | 전체 309 개 통과, 동률도 새 기록으로 교체 변이로 1 개 실패 후 복원 |
| 검증 | 대기 | Claude 독립 검증 예정 |
| 리팩터 | OK | 고칠 것 없음, 309 개 통과 유지 |
| 커밋 | OK | 이 이슈의 문서·구현·테스트와 Unity 생성 meta 함께 커밋 |

직접 수행한 TDD 결과이며 완료 조건 충족의 독립 판정은 포함하지 않는다.
