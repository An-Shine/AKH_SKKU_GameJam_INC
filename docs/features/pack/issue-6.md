# 이슈 6. 튜토리얼 히트 확정

- 기준: [issues.md](issues.md) 이슈 6
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Pack/PackTutorialHitTests.cs

## 시그니처

```csharp
// Assets/02_Scripts/Core/InGame/Pack/PackOpener.cs 추가 오버로드
public static IReadOnlyList<OpenedCard> Open(PackSlots slots, PackCardList cards, decimal hitChance, IRandomSource random, int packOrder, int tutorialHitPackOrder, bool tutorialHitUsed, out bool tutorialHitConsumed);
```

기존 4인자 Open은 유지한다. packOrder는 현재 팩의 기획 표 순서, tutorialHitPackOrder는 settings.tutorial_hit_pack_order 값이다. 순서가 같고 tutorialHitUsed가 false일 때 확정한다. 호출자는 두 순서의 기준을 기획 표와 동일하게 맞춘다. Core는 에픽 이름이나 숫자 2를 하드코딩하지 않는다.

tutorialHitConsumed는 이번 호출에서 확정을 소비했는지다. 호출자는 개봉 성공 뒤 기존 저장 플래그에 OR로 반영한다. 자연 히트 여부와 무관하게 대상의 첫 개봉이면 소비한다. Core는 상태를 저장하지 않으므로 다음 호출 때 갱신한 플래그를 넘겨 중복 확정을 막는다. 생성·Awake·Start·Update 없이 Open 호출에서 시작하고 5장 반환으로 끝나는 동기 기능이다.

새로 지은 이름: packOrder, tutorialHitPackOrder, tutorialHitUsed, tutorialHitConsumed. 반환 타입을 더하지 않고 out 매개변수로 소비 여부를 알린다. 기존 난수 호출 순서를 유지한다.

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| Open | slots/cards/random null | ArgumentNullException |
| Open | hitChance가 0 미만 또는 1 초과 | ArgumentOutOfRangeException |
| Open | 실제 선택할 등급의 수록 카드 없음 | ArgumentException |

팩 순서의 유효 범위는 기획 표를 검사하는 Data 책임이다.

## 실행 순서

오버로드는 소비 여부를 false로 준비하고 입력 확률이 범위 밖이면 예외로 중단한다. 팩 순서 일치와 미사용을 모두 만족하면 forceHit를 true로 두고 기존 Open에 확률 1을 넘긴다. 기존 Open은 slots/cards/random의 null을 검사하고 고정 등급별 PickCard를 호출한다. PickCard는 수록 카드가 비었으면 중단하고, 아니면 외부 난수의 인덱스로 카드 하나를 고른다. 이어 히트 판정 난수를 한 번 받고 평소 또는 히트 등급에서 다섯째 카드를 고른다. 성공한 경우에만 forceHit를 소비 결과로 알린다. 예외 때는 저장 플래그를 바꾸지 않으며 재시도할 수 있다.

## 테스트 시나리오

- [x] [정상] PackOpener.Open: 에픽_미사용이면_다섯번째가_6등급_히트다 (AC-1)
- [x] [정상] PackOpener.Open: 에픽_미사용이면_확정을_썼다고_알린다 (AC-1)
- [x] [정상] PackOpener.Open: 에픽_사용함이면_다섯번째가_4등급이다 (AC-2)
- [x] [정상] PackOpener.Open: 레어_미사용이면_평소_등급이고_확정을_쓰지_않는다 (AC-3)
- [x] [경계] PackOpener.Open: 대상_순서가_5이면_5번째_팩에서도_확정이다 (추가)
- [x] [경계] PackOpener.Open: 확정을_썼어도_자연_히트는_유지한다 (추가)
- [x] [경계] PackOpener.Open: 확정이면_확률_0에서도_히트다 (추가)
- [x] [경계] PackOpener.Open: 소비를_다음_호출에_넘기면_재확정하지_않는다 (추가)
- [x] [경계] PackOpener.Open: 확정해도_앞_네장과_다섯장_구성을_유지한다 (추가)
- [x] [예외] PackOpener.Open: slots가_null이면_거부한다 (추가)
- [x] [예외] PackOpener.Open: cards가_null이면_거부한다 (추가)
- [x] [예외] PackOpener.Open: random이_null이면_거부한다 (추가)
- [x] [예외] PackOpener.Open: 확률이_음수이면_거부한다 (추가)
- [x] [예외] PackOpener.Open: 확률이_1초과이면_거부한다 (추가)
- [x] [예외] PackOpener.Open: 히트_수록이_없으면_확정_개봉도_거부한다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 | 에픽 미사용 6등급 히트 / 확정 소비 알림 |
| AC-2 | 에픽 사용함 4등급 |
| AC-3 | 레어 미사용 평소 등급 / 미소비 |

추가 시나리오는 설정 대상 변경, 0 확률, 자연 히트, 두 번 호출, 고정 슬롯 유지와 입력 예외를 보호한다. 정상 4, 경계 5, 예외 6을 자율 승인했다.

## 완료 조건 검증

동일 작업자가 구현 설명 대신 issues.md, 시그니처, 테스트와 코드를 다시 읽어 ac-verifier 기준으로 검증했다. 별도 에이전트는 작업 지시에 따라 사용하지 않았다.

| 조건 | 판정 | 근거 |
| --- | --- | --- |
| AC-1 | met | 에픽_미사용이면_다섯번째가_6등급_히트다, 에픽_미사용이면_확정을_썼다고_알린다: 6등급 수록 카드와 IsHit 및 소비 확인 / PackOpener.Open 오버로드의 forceHit와 성공 후 out 대입 |
| AC-2 | met | 에픽_사용함이면_다섯번째가_4등급이다: 비히트 난수와 사용 플래그 true에서 4등급 / !tutorialHitUsed 조건 |
| AC-3 | met | 레어_미사용이면_평소_등급이고_확정을_쓰지_않는다: 순서 1/2에서 평소 3등급과 소비 false / 팩 순서 동등 비교 |

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | main, 시작 변경 없음, ready/stopped, 기준 테스트 121 |
| 시나리오 | OK | 정상 4, 경계 5, 예외 6, 시그니처와 시나리오 자율 승인 |
| RED | OK | 새 15개 모두 구현 없음으로 실패, 기존 121개 통과, 린트 통과 |
| GREEN | OK | 최소 위임 구현 후 130 통과/6 실패, 확정 추가 후 136 통과, 사용 여부 조건 반전 시 8개 실패, 원복 후 전체 통과 |
| 검증 | OK | AC-1/2/3 met, 동일 작업자 재독 검증 |
| 리팩터 | OK | 고침 0, 건너뜀 1, 테스트 136 유지, 린트 exit 0 |
| 커밋 | 보류 | 요청에 따라 커밋·push 없음 |

### 사람이 볼 것

- 새로 지은 이름: packOrder, tutorialHitPackOrder, tutorialHitUsed, tutorialHitConsumed (Open 오버로드 매개변수)
- 검증 제안 시나리오: [경계] Open: 대상 팩 미사용이고 원래 확률이 1m이어도 소비 true (AC-1)
- 검증 제안 시나리오: [예외] Open: 확정 개봉 실패 뒤 out 소비 값이 false (추가)
- 리팩터 건너뜀 R1: 확률 범위 검사가 두 오버로드에 있지만 강제 확률로 입력이 가려지는 것을 막으며, 짧은 검사를 별도 메서드로 추출할 실익 없음
- 작업 예외: 최초 RED job은 도메인 리로드로 Job Not Found, 안정화 후 새 job으로 121 통과/15 실패 확인
- 이슈별 파일: PackOpener.cs, PackTutorialHitTests.cs와 Unity 생성 .meta, 이 문서
