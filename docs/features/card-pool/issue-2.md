# 이슈 2. 등급별 카드풀 크기

- 기준: [issues.md](issues.md) 이슈 2
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/CardPool/CardPoolSizeTests.cs

## 시그니처

```csharp
// Assets/02_Scripts/Core/InGame/CardPool/CardPoolSize.cs
// 팩별 수록 종류 수를 더해 등급별 카드풀 크기(N)를 내는 계산
public sealed class CardPoolSize
{
    // packs: 팩마다 (등급 → 그 등급 수록 종류 수)
    public CardPoolSize(IReadOnlyList<IReadOnlyDictionary<int, int>> packs);
    public int SizeOf(int grade);
}
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| `CardPoolSize(...)` | `packs`가 null | `ArgumentNullException` |
| `CardPoolSize(...)` | 팩 하나가 null | `ArgumentException` |
| `CardPoolSize(...)` | 수록 종류 수가 음수 | `ArgumentOutOfRangeException` |
| `SizeOf(grade)` | 어느 팩도 수록하지 않는 등급 | 0 (예외 아님) |

- `CardPoolSize`, `SizeOf`는 기획서·이슈에 없어 새로 지은 이름이다.
- 입력은 팩 타입 대신 팩마다 "등급 → 수록 종류 수" 사전이다. 팩 구성 타입은 `pack` 기능이 만들고, 그때 이 사전으로 바꿔 넘긴다.
- 수록 종류 수 0은 허용하고 음수만 막는다. "1 이상" 검사는 Data가 기획 표를 읽을 때 한다(기획서 12.1).
- 등급 범위(1~8)는 검사하지 않는다. 어느 팩에도 없는 등급은 0이다.
- 테스트는 기획서 3.3의 기본 팩 구성 5종을 만드는 도우미 메서드를 쓴다.

## 테스트 시나리오

### CardPoolSize

- [x] [정상] CardPoolSize.SizeOf — 기본 팩 구성 5종이면 1~8등급이 차례로 8, 13, 16, 16, 16, 10, 5, 4다 (AC-1)
- [x] [정상] CardPoolSize.SizeOf — 기본 구성에서 레어 팩의 3등급 수록 종류만 4로 바꾸면 1~8등급이 차례로 8, 13, 17, 16, 16, 10, 5, 4다 (AC-2)
- [x] [경계] CardPoolSize.SizeOf — 레어 팩 하나만 있는 구성이면 4등급은 0이다 (AC-3)
- [x] [경계] CardPoolSize.SizeOf — 팩이 없는 빈 목록이면 1등급은 0이다 (추가)
- [x] [예외] CardPoolSize 생성자 — packs가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] CardPoolSize 생성자 — 팩 목록에 null 팩이 있으면 ArgumentException이다 (추가)
- [x] [예외] CardPoolSize 생성자 — 1등급 수록 종류 수가 -1이면 ArgumentOutOfRangeException이다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 기본 5팩 → 8, 13, 16, 16, 16, 10, 5, 4 | SizeOf 정상 기본 구성 |
| AC-2 레어 팩 3등급 4 → 3등급 17, 나머지 같음 | SizeOf 정상 레어 팩 3등급 변경 |
| AC-3 수록하지 않는 등급 → 0 | SizeOf 경계 레어 팩만 있는 구성의 4등급 |
