# 이슈 1. rarity를 등급으로 바꾸기

- 기준: [issues.md](issues.md) 이슈 1
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/CardPool/GradeTableTests.cs

## 시그니처

```csharp
// Assets/02_Scripts/Core/InGame/CardPool/GradeSpec.cs
// 기획 표 grades의 한 줄 (이 이슈에서는 등급과 rarity만)
public readonly struct GradeSpec
{
    public GradeSpec(int grade, string rarity);
    public int Grade { get; }
    public string Rarity { get; }
}
```

```csharp
// Assets/02_Scripts/Core/InGame/CardPool/GradeTable.cs
// rarity 글자로 등급을 찾는 표
public sealed class GradeTable
{
    public GradeTable(IReadOnlyList<GradeSpec> specs);
    public bool TryGetGrade(string rarity, out int grade);
}
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| `GradeSpec(...)` | `grade`가 1보다 작음 | `ArgumentOutOfRangeException` |
| `GradeSpec(...)` | `rarity`가 null이거나 빈 글자 | `ArgumentException` |
| `GradeTable(...)` | `specs`가 null | `ArgumentNullException` |
| `GradeTable(...)` | 같은 rarity가 두 줄 | `ArgumentException` |
| `TryGetGrade(rarity, out grade)` | 표에 없는 글자, 대소문자만 다른 글자, 숫자 글자, null | `false`, `grade`는 0 |

- 글자 비교는 대소문자를 구분한다(Ordinal). 앞뒤 공백도 다른 글자로 본다.
- 테스트는 기획서 2.2의 기본 등급 표 8줄을 만드는 도우미 메서드를 쓴다. 이슈 4에서 `GradeSpec`에 고정가·기본 시세가 늘면 그 도우미만 고친다.

## 테스트 시나리오

### GradeTable

- [x] [정상] GradeTable.TryGetGrade — 기본 등급 표에서 "Common"을 찾으면 true와 등급 1이다 (AC-1)
- [x] [정상] GradeTable.TryGetGrade — 기본 등급 표에서 "Special illustration rare"를 찾으면 true와 등급 8이다 (AC-2)
- [x] [예외] GradeTable.TryGetGrade — 기본 등급 표에서 "ACE SPEC Rare"를 찾으면 false와 등급 0이다 (AC-3)
- [x] [경계] GradeTable.TryGetGrade — 기본 등급 표에서 소문자 "common"을 찾으면 false다 (AC-4)
- [x] [경계] GradeTable.TryGetGrade — 기본 등급 표에서 숫자 글자 "1"을 찾으면 false다 (AC-5)
- [x] [경계] GradeTable.TryGetGrade — 기본 등급 표에서 뒤에 공백이 붙은 "Common "을 찾으면 false다 (추가)
- [x] [예외] GradeTable.TryGetGrade — 기본 등급 표에서 null을 찾으면 false와 등급 0이다 (추가)
- [x] [경계] GradeTable.TryGetGrade — 줄이 없는 빈 표에서 "Common"을 찾으면 false다 (추가)
- [x] [예외] GradeTable 생성자 — specs가 null이면 ArgumentNullException이다 (추가)
- [x] [예외] GradeTable 생성자 — "Common"이 등급 1과 등급 2로 두 줄이면 ArgumentException이다 (추가)

### GradeSpec

- [x] [경계] GradeSpec 생성자 — 등급 1, "Common"이면 Grade가 1이다 (추가)
- [x] [예외] GradeSpec 생성자 — 등급 0이면 ArgumentOutOfRangeException이다 (추가)
- [x] [예외] GradeSpec 생성자 — rarity가 빈 글자면 ArgumentException이다 (추가)
- [x] [예외] GradeSpec 생성자 — rarity가 null이면 ArgumentException이다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 "Common" → 1등급 | TryGetGrade 정상 "Common" |
| AC-2 "Special illustration rare" → 8등급 | TryGetGrade 정상 "Special illustration rare" |
| AC-3 "ACE SPEC Rare" → 찾지 못함 | TryGetGrade 예외 "ACE SPEC Rare" |
| AC-4 "common" → 찾지 못함 | TryGetGrade 경계 소문자 |
| AC-5 "1" → 찾지 못함 | TryGetGrade 경계 숫자 글자 |
