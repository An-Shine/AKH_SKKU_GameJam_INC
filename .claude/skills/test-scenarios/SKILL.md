---
name: test-scenarios
description: Core 이슈 하나의 시그니처를 정하고, 완료 조건으로 테스트 시나리오를 뽑아 docs/features/{기능}/issue-{N}.md에 적는다. "/test-scenarios card-pool 1", "card-pool 이슈 2 시나리오 뽑아 줘" 같은 요청에 쓴다. 코드는 쓰지 않는다.
---

# 시그니처와 테스트 시나리오

```
이슈 읽기 → 시그니처 ⏸ 승인 → issue-{N}.md에 적기 → 시나리오 뽑기 → 완료 조건 대조 → ⏸ 승인
```

## 입력

`$ARGUMENTS` = `{기능} {N}` (예: `card-pool 1`). `docs/features/{기능}/issues.md`나 그 이슈가 없으면 있는 기능·이슈를 보여 주고 멈춘다.

## 지키는 것

- 만드는 파일은 `docs/features/{기능}/issue-{N}.md` 하나다. `Assets` 아래는 고치지 않는다.
- 두 번 멈춘다: 시그니처 승인, 시나리오 승인. 승인 전에 다음으로 가지 않는다.
- 승인받은 시그니처를 몰래 바꾸지 않는다. 모자라면 무엇을 왜 바꿀지 보이고 다시 승인받는다.
- 다음 이슈에서 바뀔 임시 동작은 시나리오로 만들지 않는다. 다음 이슈의 테스트와 부딪힌다.

## 1. 읽고 시그니처 정하기 ⏸

읽을 것: 그 이슈와 `issues.md` 머리말, 앞 이슈의 `issue-*.md`(승인된 시그니처는 이어 쓴다), 이 이슈가 건드릴 기존 Core 코드, `CLAUDE.md`의 파일 자리·코드 규칙.

이 이슈에 필요한 타입만 정한다. 타입마다:

- 파일 자리: `Assets/02_Scripts/Core/InGame/{기능 PascalCase}/{타입}.cs` (세이브 등 아웃게임은 `Core/OutGame`)
- 종류: class, sealed class, readonly struct, enum, interface, static class (Core라 MonoBehaviour·ScriptableObject는 쓸 수 없다)
- 생성자와 막는 값, 메서드(이름·매개변수·반환), 프로퍼티
- 실패하는 경우: 잘못된 생성자 값은 예외(`ArgumentNullException`, `ArgumentOutOfRangeException`, `ArgumentException`), 찾기·시도 메서드는 `bool Try~(..., out ...)`
- 난수는 매개변수(`int roll`, `double roll` 또는 난수 인터페이스)로 받는다. 돈은 `decimal`

C# 선언만 보인다(본문 없이 `;`). 실패하는 경우는 표로 붙인다. 이슈·기획서에 없는 이름을 새로 만들었으면 표시한다. **멈추고** "이 시그니처로 확정할까요?"를 묻는다.

## 2. issue-{N}.md 위쪽에 적기

```markdown
# 이슈 {N}. {제목}

- 기준: [issues.md](issues.md) 이슈 {N}
- 상태: 시그니처 승인
- 테스트 파일: Assets/02_Scripts/Tests/Editor/{기능 PascalCase}/{대상 타입}Tests.cs

## 시그니처
(파일마다 코드 블록 하나)

### 실패하는 경우
| 대상 | 경우 | 결과 |
```

## 3. 시나리오 뽑기와 대조 ⏸

- 종류: [정상] 완료 조건의 기본 동작, [경계] 0·1·끝값·하나 모자람/넘침·빈 목록, [예외] 막는 값과 `false`, 실패 뒤 상태가 그대로인지
- 형식: `- [ ] [경계] 대상 — 조건이면 기대 동작이다 (AC-n)`. 조건은 구체적인 값으로, 기대 동작은 반환값·프로퍼티·예외 타입으로 적는다. 시나리오 하나에 확인 하나
- 완료 조건마다 시나리오가 하나 이상 있어야 한다. 이슈에 없던 시나리오(경계·예외)는 `(추가)`로 붙인다

```markdown
## 테스트 시나리오
### {대상 타입}
- [ ] [정상] ...

## 완료 조건 대조
| 완료 조건 | 시나리오 |
```

보일 것: 정상/경계/예외 수, 대조 표, 추가한 시나리오와 이유. **멈추고** "이 시나리오로 확정할까요?"를 묻는다. 승인되면 상태를 「시나리오 승인」으로 바꾸고 멈춘다.
