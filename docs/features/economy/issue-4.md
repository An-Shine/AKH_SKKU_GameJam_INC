# 이슈 4. 자동 수익

- 기준: [issues.md](issues.md) 이슈 4, 기획서 5.3의 2026-12-22 결정
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Economy/PassiveIncomeTests.cs

## 시그니처

파일: Assets/02_Scripts/Core/InGame/Economy/PassiveIncomeTier.cs

```csharp
public readonly struct PassiveIncomeTier
{
    public PassiveIncomeTier(int registeredCount, decimal extraAmount);
    public int RegisteredCount { get; }
    public decimal ExtraAmount { get; }
}
```

파일: Assets/02_Scripts/Core/InGame/Economy/PassiveIncomeSpec.cs

```csharp
public sealed class PassiveIncomeSpec
{
    public PassiveIncomeSpec(decimal intervalSeconds, decimal baseAmount, IReadOnlyList<PassiveIncomeTier> tiers);
    public decimal IntervalSeconds { get; }
    public decimal BaseAmount { get; }
    public IReadOnlyList<PassiveIncomeTier> Tiers { get; }
    public decimal AmountFor(int registeredCount);
}
```

Economy.cs에 추가하고 TryGrantFreePack은 삭제한다.

```csharp
public decimal IncomeRemainderSeconds { get; }
public decimal Tick(decimal elapsedSeconds, int registeredCount, PassiveIncomeSpec spec);
```

입력 금액의 소수 셋째 자리 이하가 0이 아니면 잘못된 Spec으로 거부한다. 큰 시간은 반복문 없이 완료 간격 수를 계산한다. 현재 호출의 등록 수를 모든 완료 간격에 적용한다. 실패 시 돈·판매액·이월 시간을 변경하지 않는다.

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| Spec 생성자 | 간격 0 이하, 기본액 음수 | ArgumentOutOfRangeException |
| Spec 생성자 | 구간 목록 null | ArgumentNullException |
| Spec 생성자 | 중복 문턱 또는 센트 미만 기본액 | ArgumentException |
| Tier 생성자 | 음수 문턱·추가액 | ArgumentOutOfRangeException |
| Tier 생성자 | 센트 미만 추가액 | ArgumentException |
| AmountFor, Tick | 음수 등록 수 또는 시간 | ArgumentOutOfRangeException |
| Tick | Spec null | ArgumentNullException |
| 계산 | decimal 범위 초과 | OverflowException, 상태 유지 |

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 정상 | 기본 Spec, 등록0, Tick(10) | 지급1, Money+1, 판매0 | AC-1 |
| 2 | 경계 | Tick(9.9) 후 Tick(0.1) | 지급0과1, 이월9.9와0 | AC-2 |
| 3 | 정상 | Tick(35), 등록0 | 지급3, 이월5 | AC-3 |
| 4 | 경계 | 등록9 | 간격당1 | AC-4 |
| 5 | 경계 | 등록10 | 간격당1.5 | AC-4 |
| 6 | 경계 | 등록29 | 간격당1.5 | AC-4 |
| 7 | 경계 | 등록30 | 간격당2 | AC-4 |
| 8 | 정상 | 등록30, Tick(35), 기존 유료 예약 | 지급6, 이월5, 판매액·예약 유지 | AC-5 |
| 9 | 정상 | 간격3, 기본2, 문턱2에서+0.25, Tick(9) | 지급6.75 | AC-6 |
| 10 | 예외 | 7초 이월 후 Tick(-1) | 예외, 상태 유지 | AC-7 |
| 11 | 정상 | 구간 순서30,10 | 누적2 | 추가 |
| 12 | 경계 | 원본 구간 목록 변경 | Spec 값 유지 | 추가 |
| 13 | 정상 | Tick(17)와 Tick(10), Tick(27) 비교 | 지급합계·이월 동일 | 추가 |
| 14 | 경계 | Tick(0) | 금액·시간 유지 | 추가 |
| 15 | 정상 | Tick(1000000) | 지급100000, 이월0 | 추가 |
| 16 | 예외 | 음수 등록 수 | ArgumentOutOfRangeException | 추가 |
| 17 | 예외 | 지급 간격0 | ArgumentOutOfRangeException | 추가 |
| 18 | 예외 | 기본액 -1 | ArgumentOutOfRangeException | 추가 |
| 19 | 예외 | 기본액0.005 | ArgumentException | 추가 |
| 20 | 예외 | 중복 문턱10 | ArgumentException | 추가 |
| 21 | 예외 | null 구간 | ArgumentNullException | 추가 |
| 22 | 예외 | 음수 문턱 | ArgumentOutOfRangeException | 추가 |
| 23 | 예외 | 추가액 -1 | ArgumentOutOfRangeException | 추가 |
| 24 | 예외 | 추가액0.005 | ArgumentException | 추가 |
| 25 | 예외 | null Spec | ArgumentNullException | 추가 |
| 26 | 예외 | 최대 잔액에서 지급1 | OverflowException, 잔액·이월·판매액 유지 | 추가 |

검증: Claude 독립 검증 예정. 기본 Spec 값은 테스트에서만 만들고 Core에는 넣지 않는다. 무료 팩 관련 테스트8개와 Game 파산 테스트1개는 제거한다.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 시나리오 | OK | 26개, AC-1~7 대응 |
| RED | OK | 신규26개 실패, 무료 팩 테스트9개 제거 후 기존248개 통과 |
| GREEN | OK | 전체274개 통과, 문턱 포함 제거6개·이월 제거6개 실패 확인 후 복원 |
| 검증 | 대기 | Claude 독립 검증 예정 |
| 리팩터 | OK | 고칠 것 없음, 274개 통과 유지 |
| 커밋 | OK | 자동 수익 규칙과 기존 무료 팩 제거, 기획·구조·새 마이그레이션 함께 커밋 |

새 마이그레이션은 작성만 했으며 원격에 적용하지 않았다. 기존 적용 파일은 수정하지 않았다. Game의 실제 등록 수 전달 테스트는 이슈5에서 이어서 수행한다.
