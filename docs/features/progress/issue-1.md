# 이슈 1. 자동 처리 해금 판정

- 기준: [issues.md](issues.md) 이슈1
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Progress/AutoProcessUnlockTests.cs

## 시그니처

Assets/02_Scripts/Core/InGame/Progress/GameProgress.cs

```csharp
public sealed class GameProgress
{
    public GameProgress(PackPrice autoProcessPack, decimal salesEndingAmount);
    public bool IsAutoProcessUnlocked(decimal totalSales);
}
```

첫 인자는 기획 표가 지정한 유니크 팩의 판 가격이다. 판매 목표는 이후 클리어 판정에서 사용할 양수 금액이다. 가격을 새로 계산하지 않는다.

### 실패하는 경우

판매 목표가0 이하면 ArgumentOutOfRangeException이다. 음수 판매액·해금액은 기존 PackUnlock과 같은 예외를 낸다.

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 경계 | 해금45.40, 판매45.39 | false | AC-1 |
| 2 | 경계 | 해금45.40, 판매45.40 | true | AC-2 |
| 3 | 정상 | 해금45.40, 판매50 | true | AC-2 |
| 4 | 정상 | 다른 판 해금20, 판매20 | true | AC-3 |
| 5 | 경계 | 해금 null인 대상, 판매0 | true | 추가 |
| 6 | 예외 | 음수 판매액 | ArgumentOutOfRangeException | 추가 |
| 7 | 예외 | 판매 목표0 | ArgumentOutOfRangeException | 추가 |

검증: Claude 독립 검증 예정.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 시나리오 | OK | 위 표의 시그니처와 AC 대응으로 확정 |
| RED | OK | 신규 7 개 실패, 기존 280 개 통과 |
| GREEN | OK | 전체 287 개 통과, 해금 판매액을 1센트 높임 변이로 1 개 실패 후 복원 |
| 검증 | 대기 | Claude 독립 검증 예정 |
| 리팩터 | OK | 고칠 것 없음, 287 개 통과 유지 |
| 커밋 | OK | 이 이슈의 문서·구현·테스트와 Unity 생성 meta 함께 커밋 |

직접 수행한 TDD 결과이며 완료 조건 충족의 독립 판정은 포함하지 않는다.
