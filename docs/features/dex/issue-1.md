# 이슈 1. 일반 카드 분류

- 기준: [issues.md](issues.md) 이슈 1
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Dex/DexTests.cs

## 시그니처

파일: Assets/02_Scripts/Core/InGame/Dex/Dex.cs

```csharp
public sealed class Dex
{
    public Dex();
    public IReadOnlyCollection<string> RegisteredIds { get; }
    public IReadOnlyList<OpenedCard> SellBasket { get; }
    public bool IsRegistered(string cardId);
    public decimal Receive(int packIndex, OpenedCard card, decimal cardValue, decimal registrationBonusRate);
}
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| Receive | 음수 packIndex 또는 cardValue, 비율이 0~1 밖 | ArgumentOutOfRangeException, 상태 유지 |
| Receive | 기본 구조체처럼 카드 ID 없음, 등급이 1~8 밖 | ArgumentException, 상태 유지 |
| IsRegistered | null 또는 빈 ID | false |

## 테스트 시나리오

- [x] [정상] 신규 A $0.40, 비율 0.5이면 등록되고 $0.20 반환, 바구니 0장이다 (AC-1)
- [x] [정상] A를 다시 받으면 보너스 0, 등록 1종, 바구니 A 1장이다 (AC-2)
- [x] [정상] A를 두 번 더 받으면 바구니 A 2장이다 (AC-3)
- [x] [정상] 다른 팩의 같은 ID도 중복이다 (AC-4)
- [x] [경계] 비율 0이면 신규 등록과 보너스 0이다 (추가)
- [x] [경계] 비율 1이면 신규 카드 가치 전액이다 (추가)
- [x] [경계] 가치 0이면 등록되고 보너스 0이다 (추가)
- [x] [경계] $0.01, 비율 0.5이면 $0.005 그대로 반환한다 (추가)
- [x] [경계] 조회 ID가 null 또는 빈 글자면 false다 (추가)
- [x] [예외] 팩 인덱스 -1이면 예외이고 도감과 바구니가 비어 있다 (추가)
- [x] [예외] 카드 가치 -1이면 예외다 (추가)
- [x] [예외] 비율 -0.01이면 예외다 (추가)
- [x] [예외] 비율 1.01이면 예외다 (추가)
- [x] [예외] 기본 OpenedCard이면 예외다 (추가)
- [x] [예외] 등급 9이면 예외다 (추가)
- [x] [경계] 노출한 등록 ID 목록을 바꿔도 내부 등록 상태를 바꿀 수 없다 (추가)
- [x] [경계] 판매 바구니는 외부에서 수정할 수 없다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 | 신규 A 등록 |
| AC-2 | 두 번째 A |
| AC-3 | 세 번째 A |
| AC-4 | 다른 팩 A |

자율 실행 요청에 따라 시그니처와 시나리오를 확정했다. 검증은 직접 수행하며 독립 검증이 아니다.

## 완료 조건 검증

독립 검증 아님. AC-1은 신규_일반_카드는_등록되고_절반_보너스이다, AC-2는 두번째_일반_카드는_보너스_없이_바구니에_쌓인다, AC-3은 같은_중복_두장은_바구니에_누적된다, AC-4는 다른_팩에서_얻은_같은_ID도_중복이다로 대조했다. Receive의 HashSet.Add 반환값에 따른 분류와 일치한다. 검증 중 AC-3의 바구니 전체 ID 목록을 검사하도록 단언을 강화했다.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | 에디터 ready, Play stopped |
| 시나리오 | OK | 17개, AC 4개 대응 |
| RED | OK | 신규 17개 미구현 실패, 기존 147개 통과 |
| GREEN | OK | 전체 164개 통과, 신규 판정 반전 시 6개 실패 후 복원 |
| 검증 | OK | AC 4개 충족, 독립 검증 아님 |
| 리팩터 | OK | 고칠 것 없음, 164개 통과 유지 |
| 커밋 | OK | 이 문서와 구현 및 테스트 함께 커밋 |

### 사람이 볼 것

- 새 이름 Dex. 별도 서브에이전트 없이 직접 수행했다.
- 등록 보너스는 반환만 하며 보유금 반영은 economy에서 연결한다.
