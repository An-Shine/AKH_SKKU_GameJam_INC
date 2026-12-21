# 이슈 3. 등급별 카드 뽑기

- 기준: [issues.md](issues.md) 이슈 3
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/CardPool/CardPickerTests.cs

## 시그니처

```csharp
// Assets/02_Scripts/Core/IRandomSource.cs
// Core 밖에서 넣는 난수
public interface IRandomSource
{
    // 0 이상 maxExclusive 미만 정수
    int Next(int maxExclusive);
}
```

```csharp
// Assets/02_Scripts/Core/InGame/CardPool/CardCandidate.cs
// 카드풀 후보 카드 한 장 (이 이슈에서는 ID와 이미지 유무만)
public readonly struct CardCandidate
{
    public CardCandidate(string id, bool hasImage);
    public string Id { get; }
    public bool HasImage { get; }
}
```

```csharp
// Assets/02_Scripts/Core/InGame/CardPool/CardPicker.cs
// 한 등급 후보에서 이미지 있는 카드를 N장 겹치지 않게 뽑기
public static class CardPicker
{
    public static IReadOnlyList<CardCandidate> Pick(IReadOnlyList<CardCandidate> candidates, int count, IRandomSource random);
}
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| `CardCandidate(...)` | `id`가 null이거나 빈 글자 | `ArgumentException` |
| `CardPicker.Pick(...)` | `candidates`가 null | `ArgumentNullException` |
| `CardPicker.Pick(...)` | `random`이 null | `ArgumentNullException` |
| `CardPicker.Pick(...)` | `count`가 음수 | `ArgumentOutOfRangeException` |
| `CardPicker.Pick(...)` | 이미지 있는 후보가 `count`보다 적음 | 예외 없이 있는 만큼 전부 |

- `IRandomSource`, `CardCandidate`, `CardPicker`, `Pick`은 기획서·이슈에 없어 새로 지은 이름이다.
- 난수는 `IRandomSource`로 받는다. N장을 겹치지 않게 뽑으려면 난수가 여러 번 필요해서 값 하나(`roll`)로는 모자란다. 게임에서는 View·Data가 `System.Random`을 감싼 구현을 넣고, 테스트는 정한 숫자를 차례로 돌려주는 가짜를 넣는다.
- `IRandomSource`는 팩 개봉·히트 판정에서도 쓰므로 기능 폴더가 아닌 `Core/` 바로 아래에 둔다.
- 후보 목록의 카드 ID는 서로 다르다고 전제한다. 같은 ID가 두 번 오면 두 번 뽑힐 수 있으며, 중복 제거는 Data가 한다(ac-verifier 검증 뒤 2026-12-21 결정).
- 결과 순서는 정하지 않는다. 테스트는 어떤 카드가 뽑혔는지(ID 집합)만 확인한다. 단, 같은 난수 순서면 같은 순서로 나와야 한다(AC-2).
- 테스트는 정한 숫자를 차례로 돌려주는 가짜 `IRandomSource`(테스트 파일 안의 private 클래스)와, ID가 `c0`, `c1`…인 후보를 만드는 도우미를 쓴다.

## 테스트 시나리오

### CardPicker

- [x] [정상] CardPicker.Pick — 이미지 있는 후보 10장에서 N=3이면 3장이 나온다 (AC-1)
- [x] [정상] CardPicker.Pick — 이미지 있는 후보 10장에서 N=3이면 3장의 ID가 서로 다르다 (AC-1)
- [x] [정상] CardPicker.Pick — 같은 숫자 목록을 돌려주는 가짜 난수 두 개로 같은 후보·N=3을 뽑으면 두 결과의 ID 목록이 같다 (AC-2)
- [x] [경계] CardPicker.Pick — 후보 5장 중 2장이 이미지가 없고 N=3이면 이미지 있는 3장이 모두 나온다 (AC-3)
- [x] [경계] CardPicker.Pick — 이미지 있는 후보 2장에서 N=3이면 그 2장만 나온다 (AC-4)
- [x] [경계] CardPicker.Pick — 이미지 있는 후보 10장에서 N=0이면 빈 목록이다 (AC-5)
- [x] [경계] CardPicker.Pick — 이미지 있는 후보 10장에서 N=10이면 10장 전부 나온다 (추가)
- [x] [예외] CardPicker.Pick — candidates가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] CardPicker.Pick — random이 null이면 ArgumentNullException이다 (추가)
- [x] [예외] CardPicker.Pick — N이 -1이면 ArgumentOutOfRangeException이다 (추가)

### CardCandidate

- [x] [예외] CardCandidate 생성자 — id가 빈 글자면 ArgumentException이다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 후보 10장, N=3 → 서로 다른 3장 | Pick 정상 3장 / Pick 정상 ID가 서로 다름 |
| AC-2 같은 난수면 같은 결과 | Pick 정상 같은 숫자 목록 두 번 |
| AC-3 이미지 없는 카드 제외 | Pick 경계 5장 중 2장 이미지 없음 |
| AC-4 후보가 모자라면 있는 만큼 | Pick 경계 2장에 N=3 |
| AC-5 N=0이면 빈 목록 | Pick 경계 N=0 |
