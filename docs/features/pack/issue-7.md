# 이슈 7. 등급별 확률표

- 기준: [issues.md](issues.md) 이슈 7
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Pack/PackGradeChancesTests.cs

## 시그니처

```csharp
// Assets/02_Scripts/Core/InGame/Pack/PackGradeChances.cs
public static class PackGradeChances
{
    public static IReadOnlyDictionary<int, decimal> Calculate(PackSlots slots, decimal hitChance);
}
```

새 이름: PackGradeChances, Calculate. 기존 시그니처는 유지한다. hitChance는 PackHitChance.Current 결과(decimal 0~1)다. 반환 사전의 키는 사용하는 등급, 값은 한 장이 해당 등급일 확률(0~1)이다. 60%는 0.6m이다. 현재 확률이 0인 사용 등급도 키는 남기며 사용하지 않는 등급은 넣지 않는다.

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| Calculate | slots null | ArgumentNullException |
| Calculate | hitChance가 0 미만 또는 1 초과 | ArgumentOutOfRangeException |

고정 4슬롯 검사는 기존 PackSlots 계약대로 Data 책임이다. 유효한 5장 팩 구성을 받는다.

## 동작 흐름

확률표 조회가 Calculate를 호출하면 null과 확률 범위를 먼저 검사한다. 등급별 사전에 고정 슬롯마다 1/5, 평소 등급에 (1-p)/5, 히트 등급에 p/5를 더한다. 같은 등급은 누적한다. decimal만 사용하고 반올림하지 않는다. 완성한 사전을 반환하면 끝나며 저장 상태와 난수를 쓰지 않아 매번 현재 확률로 다시 호출할 수 있다. Core 동기 계산이므로 Awake·Start·Update 초기화는 없다.

## 테스트 시나리오

- [x] [정상] PackGradeChances.Calculate: 레어_3퍼센트이면_60_20_19점4_0점6퍼센트다 (AC-1)
- [x] [정상] PackGradeChances.Calculate: 보관_반영_5퍼센트이면_평소19_히트1퍼센트다 (AC-2)
- [x] [정상] PackGradeChances.Calculate: 미스틱_5퍼센트이면_40_40_19_1퍼센트다 (AC-3)
- [x] [정상] PackGradeChances.Calculate: 모든_팩과_경계_확률에서_합은1이고_사용_등급만_있다 (AC-4)
- [x] [경계] PackGradeChances.Calculate: 확률0이면_평소20_히트0퍼센트다 (추가)
- [x] [경계] PackGradeChances.Calculate: 확률1이면_평소0_히트20퍼센트다 (추가)
- [x] [경계] PackGradeChances.Calculate: 고정_평소_히트가_동일_등급이면_합쳐서1이다 (추가)
- [x] [경계] PackGradeChances.Calculate: 작은_decimal_확률도_반올림하지_않는다 (추가)
- [x] [예외] PackGradeChances.Calculate: slots가_null이면_거부한다 (추가)
- [x] [예외] PackGradeChances.Calculate: 확률이_음수이면_거부한다 (추가)
- [x] [예외] PackGradeChances.Calculate: 확률이_1초과이면_거부한다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 | 레어 3% 정확한 전체 사전 |
| AC-2 | Current로 보관 반영 5%의 평소·히트 확률 |
| AC-3 | 미스틱 5% 전체 사전 |
| AC-4 | 5종 팩 × 0/3/100%에서 합과 키 집합 |

정상 4, 경계 4, 예외 3을 자율 승인했다. 끝값, 같은 등급 누적, 미세 decimal 유지, 잘못된 입력을 추가했다. 사전 점검에서 이슈 6 완료 변경만 남아 있으며, 커밋하지 않고 두 이슈를 순서대로 진행하라는 요청에 따라 유지한다.

## 완료 조건 검증

동일 작업자가 issues.md, 시그니처, 테스트와 구현을 재독해 ac-verifier 기준으로 검증했다. 별도 에이전트는 사용하지 않았다.

| 조건 | 판정 | 근거 |
| --- | --- | --- |
| AC-1 | met | 레어_3퍼센트이면_60_20_19점4_0점6퍼센트다: 사전 전체를 0.6m/0.2m/0.194m/0.006m와 비교 / Calculate의 고정 비중 및 히트 비중 누적 |
| AC-2 | met | 보관_반영_5퍼센트이면_평소19_히트1퍼센트다: Current 결과를 입력하여 0.19m/0.01m 확인 / hitChance를 그대로 사용 |
| AC-3 | met | 미스틱_5퍼센트이면_40_40_19_1퍼센트다: 0.4m/0.4m/0.19m/0.01m 전체 사전 / 등급 상수 분기 없음 |
| AC-4 | met | 모든_팩과_경계_확률에서_합은1이고_사용_등급만_있다: 5종 × 3확률의 합과 정확한 키 집합 / AddChance로 중복 누적 |

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | 이슈 6 완료, 기준 테스트 136, Play 진입 없음 |
| 시나리오 | OK | 정상 4, 경계 4, 예외 3, 새 이름 PackGradeChances.Calculate, 자율 승인 |
| RED | OK | 새 11개 모두 구현 없음으로 실패, 기존 136개 통과, 린트 통과 |
| GREEN | OK | 1번째 시도 내 null 검사 → 계산 → 범위 검사 순서로 실패 11 → 10 → 2 → 0, 전체 147 통과, 누적 제거 시 4개 실패 확인 후 원복 |
| 검증 | OK | AC-1/2/3/4 met, 동일 작업자 재독 검증 |
| 리팩터 | OK | 고침 0, 건너뜀 1, 테스트 147 유지, 린트 exit 0 |
| 커밋 | 보류 | 요청에 따라 커밋·push 없음 |

### 사람이 볼 것

- 새로 지은 이름: PackGradeChances, Calculate, private AddChance
- 검증 제안 시나리오: [경계] Calculate: 같은 slots에 3%와 5%를 연속 입력해 이전 표가 바뀌지 않음 (AC-2)
- 리팩터 건너뜀 R1: 5장 분모의 상수화는 짧은 식에서 의미가 명확하여 생략, 누적 중복은 이미 AddChance에서 처리
- 이슈별 파일: PackGradeChances.cs와 .meta, PackGradeChancesTests.cs와 .meta, 이 문서
- 작업 중 외부 변경: .claude/hooks/stop-tests.ps1이 git status에 나타났으나 이 작업에서 수정하지 않음
