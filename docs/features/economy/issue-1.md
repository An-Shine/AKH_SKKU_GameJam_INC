# 이슈 1. 판매액으로 팩 해금

- 기준: [issues.md](issues.md) 이슈 1
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Economy/PackUnlockTests.cs

## 시그니처

Assets/02_Scripts/Core/InGame/Economy/PackUnlock.cs

```csharp
public static class PackUnlock
{
    public static bool IsUnlocked(PackPrice pack, decimal totalSales);
}
```

### 실패하는 경우

누적 판매액 또는 null이 아닌 해금 금액이 음수면 ArgumentOutOfRangeException이다. 상태 없는 순수 판정이다.

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 정상 | 해금 null, 판매액 0 | true | AC-1 |
| 2 | 경계 | 해금 9.13, 판매액 9.12 | false | AC-2 |
| 3 | 경계 | 해금 9.13, 판매액 9.13 | true | AC-3 |
| 4 | 정상 | 해금 9.13, 판매액 10 | true | AC-3 |
| 5 | 정상 | PackPricing.UnlockCost(0.73, 12.5), 판매액 9.13 | true | AC-4 |
| 6 | 예외 | 음수 판매액 | ArgumentOutOfRangeException | 추가 |
| 7 | 예외 | 음수 해금 금액 | ArgumentOutOfRangeException | 추가 |

자율 실행 요청으로 시그니처·시나리오를 확정했다. 완료 조건 검증은 Claude 독립 검증 예정이다.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 시나리오 | OK | 위 표의 시그니처와 AC 대응으로 확정 |
| RED | OK | 신규 7 개 실패, 기존 190 개 통과 |
| GREEN | OK | 전체 197 개 통과, 해금 경계 비교 제외 변이로 2 개 실패 후 복원 |
| 검증 | 대기 | Claude 독립 검증 예정 |
| 리팩터 | OK | 고칠 것 없음, 197 개 통과 유지 |
| 커밋 | OK | 이 이슈의 문서·구현·테스트와 Unity 생성 meta 함께 커밋 |

직접 수행한 TDD 결과이며 완료 조건 충족의 독립 판정은 포함하지 않는다.
