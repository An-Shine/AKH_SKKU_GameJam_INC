# 이슈 2. 새 판 조립

- 기준: [issues.md](issues.md) 이슈 2
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Data/NewGameDraftTests.cs

## 시그니처

기존 public 시그니처는 바꾸지 않는다. (새)는 이슈·기획서에 없어 새로 만든 이름이다.

파일: Assets/02_Scripts/Core/InGame/NewGameDraft.cs

```csharp
// (새) 카드풀과 수록 목록까지 정하고 시세를 기다리는 새 판
public sealed class NewGameDraft
{
    // candidatesByGrade: 등급 → 검색으로 받은 후보 / 후보가 모자라면 false
    public static bool TryCreate(GameSpec spec, IReadOnlyDictionary<int, IReadOnlyList<CardCandidate>> candidatesByGrade,
        IRandomSource random, out NewGameDraft draft);                                     // (새)

    // 등급 → 카드풀에 뽑힌 카드
    public IReadOnlyDictionary<int, IReadOnlyList<CardCandidate>> CardPoolByGrade { get; } // (새)

    // 시세를 조회할 카드 ID (시세 등급의 카드풀 전체)
    public IReadOnlyList<string> CardIdsToPrice { get; }                                   // (새)

    // marketPriceById: 카드 ID → 받은 시세(USD), 받지 못한 카드는 넣지 않음
    public Game Complete(IReadOnlyDictionary<string, decimal> marketPriceById);            // (새)
}
```

- 생성자는 private이다. 난수는 `TryCreate`에서 카드풀(등급 오름차순)과 팩별 수록 목록(해금 순서)을 뽑는 데 쓰고, `Complete`가 만드는 `Game`에도 같은 난수를 넘긴다. `Complete`는 스스로 뽑지 않는다.
- 카드풀은 `CardPoolSize`와 `CardPicker`, 수록 목록은 `PackCardList.Draw`, 판매가는 `CardPricing.Decide`, 금액은 `PackValue`와 `PackPricing`으로 정한다. 카탈로그가 없으므로 `catalogPrice`는 null이다.
- 시세 등급인지는 등급 숫자가 아니라 `GradeRow.Price.IsFixed`로 정한다.
- 판매 엔딩 금액은 마지막 팩 가격, 시작 자금은 첫 팩 가격에 배수를 곱한다. 첫 팩의 해금 배수(null)는 `PriceAll`이 쓰지 않으므로 0을 넣는다.
- 진행 설정이 있는 `Game` 생성자를 쓴다. 자동 수익은 `Game.Tick`에 넘기는 값이라 여기서 쓰지 않는다.
- 후보의 카드 ID는 등급 안팎에서 겹치지 않는다고 본다. 카드 하나의 rarity는 하나다.

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| NewGameDraft.TryCreate | spec, candidatesByGrade, random 중 하나가 null | ArgumentNullException |
| NewGameDraft.TryCreate | 필요한 등급의 후보 목록이 null | ArgumentException (`PackCardList.Draw`와 같음) |
| NewGameDraft.TryCreate | 이미지 있는 후보가 필요한 장수보다 적거나 필요한 등급이 후보에 없음 | false, draft는 null |
| NewGameDraft.Complete | marketPriceById가 null | ArgumentNullException |
| NewGameDraft.Complete | 카드풀 카드의 시세가 음수 | ArgumentOutOfRangeException (`Game` 생성자와 같음) |

## 테스트 시나리오

공통 준비:

- 기획 값은 `SpecParser.Parse(null, null, null, null)`이 돌려주는 빌드 기본값이다. "바꾼 기획 값"은 적힌 값만 바꾸고 나머지는 기본값을 옮긴 `GameSpec`이다.
- 후보는 등급마다 이미지 있는 카드 20장이고 ID는 `g5-01`처럼 등급과 번호다. 난수는 시드를 고정한 `System.Random`을 감싼 테스트용 `IRandomSource`다.
- 시세는 따로 적지 않으면 `CardIdsToPrice`의 모든 카드가 2.00이다.
- 카드 가격은 `game.ToSave().CardValues`로, 판 설정은 `game.ToSave()`의 같은 이름 값으로 읽는다.

### NewGameDraft.TryCreate

- [x] [정상] TryCreate — 등급마다 후보가 20장이면 true다 (AC-1)
- [x] [정상] CardPoolByGrade — 등급 1~8의 장수는 8·13·16·16·16·10·5·4다 (AC-1)
- [x] [정상] CardPoolByGrade — 모든 등급의 카드 ID를 모으면 88개가 서로 다르다 (AC-1)
- [x] [정상] CardIdsToPrice — 카드풀의 5~8등급 카드 ID 35개와 같다 (AC-2)
- [x] [경계] CardIdsToPrice — 5등급을 고정가 3.00으로 바꾼 기획 값이면 6~8등급 카드 ID 19개와 같다 (추가)
- [x] [경계] TryCreate — 7등급 후보가 필요한 수와 같은 5장이면 true다 (추가)
- [x] [경계] TryCreate — 7등급 후보가 4장이면 false다 (AC-8)
- [x] [경계] TryCreate — 7등급 후보가 4장이면 draft는 null이다 (AC-8)
- [x] [경계] TryCreate — 7등급 후보가 5장인데 1장은 이미지가 없으면 false다 (추가)
- [x] [경계] TryCreate — 후보에 7등급이 없으면 false다 (추가)
- [x] [예외] TryCreate — spec이 null이면 ArgumentNullException이다 (추가)
- [x] [예외] TryCreate — candidatesByGrade가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] TryCreate — random이 null이면 ArgumentNullException이다 (추가)
- [x] [예외] TryCreate — 7등급 후보 목록이 null이면 ArgumentException이다 (추가)

### NewGameDraft.Complete

- [x] [정상] Complete — 팩 5개의 등급별 수록 장수가 레어 1등급 8·2등급 5·3등급 3·5등급 2, 에픽 2등급 8·3등급 5·4등급 3·6등급 2, 유니크 3등급 8·4등급 5·5등급 3·7등급 2, 레전더리 4등급 8·5등급 5·6등급 3·8등급 2, 미스틱 5등급 6·6등급 5·7등급 3·8등급 2다 (AC-3)
- [x] [정상] Complete — 모든 팩의 수록 카드는 카드풀의 같은 등급에 있다 (AC-3)
- [x] [정상] Complete — 팩 5개의 수록 카드 88장이 서로 다르다 (AC-3, 2026-12-23 추가)
- [x] [정상] Complete — 5등급 시세가 모두 2.00이고 6~8등급 시세가 모두 50.00이면 레어 팩 가격은 0.71이다 (AC-4)
- [x] [정상] Complete — 시세가 모두 2.00이면 팩 가격은 0.71·1.76·3.81·6.50·8.40이다 (추가)
- [x] [정상] Complete — 시세가 모두 2.00이면 해금 금액은 없음·8.88·39.95·176.40·423.80이다 (추가)
- [x] [정상] Complete — 시세가 모두 2.00이면 판매 엔딩 금액은 697.20이다 (추가)
- [x] [정상] Complete — 시세가 모두 2.00이면 보유금은 3.55다 (AC-5)
- [x] [정상] Complete — 새 판이면 해금 여부는 첫 팩만 true, 나머지 네 팩은 false다 (AC-5)
- [x] [정상] Complete — 카드풀의 1~4등급 카드 가격은 0.10·0.20·0.40·1.00이다 (추가)
- [x] [정상] Complete — `CardIdsToPrice` 순서대로 시세 1.01, 1.02, …를 주면 각 카드의 가격은 받은 시세와 같다 (추가)
- [x] [정상] Complete — 등록 보너스 0.4, 팩 완성 보너스 0.2, 보관 가중치 0.02, 튜토리얼 팩 인덱스 3, 자동 처리 팩 인덱스 4로 바꾼 기획 값이면 판 설정 다섯 값이 그대로다 (추가)
- [x] [정상] Complete — 후보와 시세가 같고 시드가 같은 난수로 두 번 만들면 두 판의 팩별·등급별 수록 카드 ID가 순서까지 같다 (AC-9)
- [x] [정상] Complete — 후보와 시세가 같고 시드가 같은 난수로 두 번 만들면 두 판의 카드 가격과 팩 가격이 같다 (AC-9)
- [x] [정상] Complete — 새 판의 ToSave를 Game.TryRestore에 넣으면 true다 (AC-10)
- [x] [경계] Complete — 5등급 15장의 시세가 1.00~15.00이고 1장은 없으며 6~8등급이 모두 50.00이면 빠진 카드의 가격은 8.00이다 (AC-6)
- [x] [경계] Complete — 8등급 시세만 하나도 없으면 8등급 카드 4장의 가격은 21.42다 (AC-7)
- [x] [경계] Complete — 시세가 빈 목록이면 5~8등급 카드 가격은 2.55·7.73·12.34·21.42다 (추가)
- [x] [예외] Complete — marketPriceById가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] Complete — 5등급 카드 1장의 시세가 -1이면 ArgumentOutOfRangeException이다 (추가)

추가한 이유: 이미지 없는 후보와 빠진 등급은 실제 검색 결과에서 생길 수 있고, 거르지 않으면 카드가 모자란 판이 만들어진다. 팩 가격·해금·엔딩 금액과 판 설정은 옮기는 값이 많아 순서가 바뀌거나 빠져도 다른 시나리오로는 드러나지 않는다. 시세를 하나도 받지 못해도 새 게임은 시작되어야 한다.

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 | TryCreate true, 등급별 장수, 겹치지 않는 88개 |
| AC-2 | CardIdsToPrice 35개 |
| AC-3 | 팩별 수록 장수, 수록 카드가 카드풀에 있음, 팩끼리 겹치지 않음 |
| AC-4 | 레어 팩 가격 0.71 |
| AC-5 | 보유금 3.55, 첫 팩만 해금 |
| AC-6 | 시세 없는 5등급 1장은 중앙값 8.00 |
| AC-7 | 8등급 기본 시세 21.42 |
| AC-8 | 7등급 4장이면 false와 null |
| AC-9 | 두 판의 수록 카드, 두 판의 카드 가격과 팩 가격 |
| AC-10 | ToSave와 TryRestore |

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 18, 경계 9, 예외 6, 새 이름 NewGameDraft |
| RED | OK | 새 테스트 33개 중 33개 실패(구현 없음 33) |
| GREEN | OK | 1번째 시도, 실패 33 → 0, 깨뜨려 보기 26개 실패 확인, 전체 568개 통과 |
| 검증 | OK | ✅ 10 |
| 리팩터 | OK | 고침 2, 건너뜀 0 |
| 커밋 | OK | 이 문서가 든 커밋 |

### 사람이 볼 것

- 새로 지은 이름: NewGameDraft, TryCreate, CardPoolByGrade, CardIdsToPrice, Complete
- 검증 제안 시나리오: 5등급 15장의 시세가 1.00~14.00과 100.00이고 1장은 없으면 빠진 카드의 가격은 8.00이다(AC-6). 지금 테스트의 시세 1~15는 평균과 중앙값이 모두 8.00이라 둘을 구분하지 못한다. 중앙값 계산은 CardPricingTests가 따로 확인한다.
- 리팩터에서 건너뛴 것·알리기만 한 것: 없음
