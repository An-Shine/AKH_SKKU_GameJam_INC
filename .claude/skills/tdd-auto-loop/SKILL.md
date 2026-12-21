---
name: tdd-auto-loop
description: Core 기능 이름과 이슈 번호(또는 2-5 같은 범위)를 받아 시나리오 → RED → GREEN → 완료 조건 검증 → 리팩터 → 커밋을 사람에게 묻지 않고 끝까지 돌린다. 단계마다 서브에이전트를 따로 띄우고 결과는 JSON으로만 받는다. 모호하거나 조건이 어긋나면 STOP하고 issue-{N}.md에 이유를 남긴다. "/tdd-auto-loop pack 1", "/tdd-auto-loop dex 2-5", "pack 이슈 전부 자동으로 돌려 줘" 같은 요청에 쓴다.
---

# TDD 자율 루프

`CLAUDE.md` 「TDD 이슈 사이클」을 **사람에게 묻지 않고** 끝까지 돌린다. Core만 다룬다. Data와 View는 이 루프로 만들지 않는다.

```
0 사전 점검 → 1 시나리오 → 2 RED → 3 GREEN(최대 3번) → 4 검증 → 5 리팩터 → 6 커밋
```

| 단계 | 누가 | 모델 |
| --- | --- | --- |
| 0 사전 점검, 6 커밋 | 이 세션 | — |
| 1 시나리오 | `general-purpose` 서브에이전트, `test-scenarios` Skill | 기본 |
| 2 RED | `general-purpose` 서브에이전트, `tdd-red` Skill | 기본 |
| 3 GREEN | `general-purpose` 서브에이전트, `tdd-green` Skill | 기본 |
| 4 검증 | `ac-verifier` 서브에이전트 | `model: sonnet`, `effort: medium` |
| 5 리팩터 | `general-purpose` 서브에이전트, `tdd-refactor` Skill | `model: sonnet`, `effort: medium` |

- 손으로 돌리는 사이클에서는 리팩터 단계를 Codex 워커가 맡는다. 자율 루프에서는 Codex 결과를 기다리느라 루프가 끊기므로 위 표대로 Claude sonnet 서브에이전트가 한다(2026-12-22 사용자 결정).
- C# 코드는 서브에이전트가 직접 쓰고 고친다(2026-12-22부터 허락됨).

## 입력

- `$ARGUMENTS`: `{기능} {N}` 또는 `{기능} {a}-{b}`. 기능은 `docs/features/` 아래 폴더 이름이다(예: `pack 1`, `dex 2-5`).
- 범위면 한 이슈씩 차례로 돌린다. 한 이슈가 STOP이면 거기서 멈추고 다음 이슈로 가지 않는다.
- 기능 이름이 없거나 그 폴더가 없으면 STOP한다. 있는 기능 폴더와 `/tdd-auto-loop {기능} {N}` 형식을 알린다.
- 서브에이전트에게는 언제나 `"{기능} {N}"`을 넘긴다.

## 지키는 것

- **이 세션은 `.cs` 파일을 읽지 않는다.** 이 세션이 읽는 것은 `issues.md`, `issue-{N}.md`, `git status`, 서브에이전트 JSON뿐이다. 코드는 서브에이전트만 본다.
- **서브에이전트는 하나씩 차례로 띄운다.** Unity 에디터가 하나라서 둘이 동시에 재컴파일·테스트하면 job이 `running`에서 멈춘다. 백그라운드로 띄우지 않는다(`run_in_background: false`).
- 누구도 Play 모드에 들어가지 않는다. 테스트는 EditMode만 쓴다.
- 검증 서브에이전트에게는 GREEN 서브에이전트의 설명을 넘기지 않는다. 기능 이름과 이슈 번호, 출력 형식만 준다.
- 진행은 단계마다 한 줄로 알린다.
  ```
  [pack 2][사전 점검] OK
  [pack 2][시나리오] OK (정상 4, 경계 5, 예외 3)
  [pack 2][RED] OK (새 테스트 12개 중 12개 실패)
  [pack 2][GREEN] OK (1번째 시도, 실패 12 → 0, 깨뜨려 보기 실패 확인)
  [pack 2][검증] OK (✅ 4)
  [pack 2][리팩터] OK (고침 2, 건너뜀 1)
  [pack 2][커밋] OK a1b2c3d
  [pack 3][GREEN] STOP(3번 실패)
  ```

## 자율 모드 문구

모든 서브에이전트 요청 끝에 그대로 붙인다.

```
[자율 모드]
- 하위 Skill에서 사람의 승인을 받으라는 곳(⏸)은 스스로 승인한 것으로 보고 통과한다. issue-{N}.md 상태도 승인된 상태로 바꾼다.
- 사람에게 묻지 않는다. 모호하거나 정할 수 없으면 추측하지 말고 status를 "STOP"으로, stop_reason에 이유를 적어 끝낸다.
- 테스트는 CLAUDE.md 「테스트 실행」대로 재컴파일 후 EditMode만 돌린다. Play 모드에 들어가지 않는다.
- 커밋·push 하지 않는다.
- 출력은 아래 JSON 한 블록만 쓴다. 그 밖의 글은 쓰지 않는다. 키를 더하거나 빼지 않는다.
```

## 다시 하기

- **GREEN만** 최대 3번 띄운다. `status`가 `"STOP"`이거나 `failing_after > 0`이면 새 서브에이전트로 다시 한다. 3번째도 그러면 「STOP(3번 실패)」다.
- 다른 단계는 JSON 모양이 틀리면(파싱 실패, 키 빠짐) 같은 요청으로 1번 다시 한다. 또 틀리면 STOP이다.
- 서브에이전트가 `"STOP"`을 돌려주면 다시 하지 않는다(GREEN 제외).

## 0단계. 사전 점검 (이 세션)

- `docs/features/{기능}/issues.md`에 `## 이슈 {N}.` 절과 「완료 조건」이 있다.
- `git status --short`가 비어 있다. 이번 이슈 파일만 골라 커밋하려면 시작이 깨끗해야 한다.
- `issue-{N}.md` 상태가 이미 「REFACTOR 완료」면 「건너뜀」으로 쓰고 다음 이슈로 간다.
- `issue-{N}.md`가 이미 있고 상태가 중간(시그니처 승인, 시나리오 승인, RED 확인, GREEN 확인)이면 STOP한다. 손으로 하던 이슈일 수 있다.
- `unity command editor status --result-only`의 `status`가 `ready`이고 `playMode`가 `stopped`다.

STOP 조건: 이슈나 완료 조건 없음, 기능 폴더 없음, 커밋 안 된 변경 있음, 중간 상태의 issue-{N}.md, 에디터 응답 없음 또는 Play 중

## 1단계. 시나리오

```
Skill 도구로 test-scenarios를 "{기능} {N}"으로 불러 그 Skill을 따르라.
- 시그니처 승인과 시나리오 승인을 스스로 통과하고 issue-{N}.md 상태를 「시나리오 승인」으로 둔다.
- 앞 이슈의 승인된 시그니처와 기존 Core 코드를 이어 쓴다. 기존 public 시그니처를 바꿔야 하면 STOP한다.
- 지금 코드로 이미 통과할 시나리오는 줄 끝에 「(이미 동작)」을 붙인다. 코드를 읽고 확신할 때만 붙인다.
{자율 모드 문구}
```

```json
{
  "step": "scenario",
  "issue": 2,
  "status": "OK",
  "issue_doc": "docs/features/pack/issue-2.md",
  "test_file": "Assets/02_Scripts/Tests/Editor/Pack/PackPriceTests.cs",
  "signature_files": ["Assets/02_Scripts/Core/InGame/Pack/PackPrice.cs"],
  "scenarios": { "normal": 4, "boundary": 5, "exception": 3 },
  "already_working": [],
  "new_names": ["PackPrice"],
  "stop_reason": null
}
```

STOP 조건:
- 서브에이전트가 STOP
- 시나리오 합계가 5개보다 적다
- 완료 조건 가운데 `(AC-n)` 시나리오가 하나도 없는 것이 있다
- 기존 public 시그니처를 바꿔야 한다

## 2단계. RED

```
Skill 도구로 tdd-red를 "{기능} {N}"으로 불러 그 Skill을 따르라.
- stub과 테스트 파일을 직접 만든다. .meta는 Unity가 재컴파일 때 만든다.
- 새 테스트의 실패 이유를 셋으로 나눠 센다.
  not_implemented: NotImplementedException
  not_doing_yet: 있는 코드가 아직 그 일을 하지 않음(기대값과 다른 값, 예외가 안 남)
  other: 컴파일 오류, 테스트 준비 코드의 예외, 잘못된 Assert
- 처음부터 통과한 테스트가 「(이미 동작)」 표시가 없는 시나리오면 unexpected_pass에 넣는다.
- 린트(dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn)를 통과시킨다.
{자율 모드 문구}
```

```json
{
  "step": "red",
  "issue": 2,
  "status": "OK",
  "new_tests": 12,
  "failed": { "not_implemented": 10, "not_doing_yet": 2, "other": 0 },
  "other_details": [],
  "unexpected_pass": [],
  "existing_passed": 45,
  "existing_failed": 0,
  "lint_ok": true,
  "files_changed": ["Assets/02_Scripts/Core/InGame/Pack/PackPrice.cs", "Assets/02_Scripts/Tests/Editor/Pack/PackPriceTests.cs"],
  "stop_reason": null
}
```

STOP 조건: `failed.other` ≥ 1, `unexpected_pass` 있음, `existing_failed` ≥ 1, `new_tests`가 1단계 시나리오 합계와 다름, `lint_ok`가 false

## 3단계. GREEN (최대 3번)

```
Skill 도구로 tdd-green을 "{기능} {N}"으로 불러 그 Skill을 따르라. 이번이 {k}번째 시도다.
- 구현 코드를 직접 쓴다. 테스트 파일은 고치지 않는다. 테스트를 고쳐야만 통과한다고 판단하면 needs_test_change를 true로 두고 STOP한다.
- 깨뜨려 보기를 한다: 핵심 분기 하나를 일부러 바꿔 테스트가 실패하는지 보고, 반드시 되돌린 뒤 전체 통과를 다시 확인한다.
{자율 모드 문구}
```

```json
{
  "step": "green",
  "issue": 2,
  "status": "OK",
  "attempt": 1,
  "failing_before": 12,
  "failing_after": 0,
  "total_passed": 57,
  "mutation": { "changed": "가격 비교 < 를 <= 로", "caught_by": 2, "reverted": true },
  "needs_test_change": false,
  "test_files_modified": false,
  "lint_ok": true,
  "files_changed": ["Assets/02_Scripts/Core/InGame/Pack/PackPrice.cs"],
  "stop_reason": null
}
```

STOP 조건:
- 3번 시도해도 `failing_after`가 0이 아니다 → 「STOP(3번 실패)」
- `needs_test_change` 또는 `test_files_modified`가 true
- `mutation.reverted`가 false
- `files_changed`가 1단계 `signature_files` 밖이다
- `lint_ok`가 false

`mutation.caught_by`가 0이면 STOP하지 않고 결과 표의 「사람이 볼 것」에 「그 분기를 지키는 테스트 없음」으로 남긴다.

## 4단계. 검증

`subagent_type: ac-verifier`, `model: sonnet`, `effort: medium`. GREEN과 다른 새 서브에이전트다.

```
{기능} {N}을 검증하라. 너의 정의(검증 방법)대로 판단하되, 출력은 아래 JSON 한 블록만 쓴다.
verdict는 met(✅) / partial(⚠️) / unmet(❌)이다.
{자율 모드 문구}
```

```json
{
  "step": "verify",
  "issue": 2,
  "status": "OK",
  "acs": [
    { "id": "AC-1", "verdict": "met", "evidence": "PackPriceTests.기대값_3_00이면_팩_가격_4_50이다 / PackPrice.cs:21" }
  ],
  "boundary_gaps": [],
  "suggested_scenarios": [],
  "stop_reason": null
}
```

STOP 조건:
- `partial`이나 `unmet`이 하나라도 있다(「완료 조건이 충족되지 않는다」). `suggested_scenarios`를 STOP 절에 함께 적는다. 사람이 보고 RED로 돌아갈지 정한다.
- `acs`에 issues.md의 완료 조건이 빠졌다

## 5단계. 리팩터

`subagent_type: general-purpose`, `model: sonnet`, `effort: medium`.

```
Skill 도구로 tdd-refactor를 "{기능} {N}"으로 불러 그 Skill을 따르라.
- 고칠 목록 승인은 스스로 통과한다. 단, 동작(반환값·예외 타입·문구·매개변수 이름)이 바뀔 수 있는 항목과 public 시그니처 변경은 고치지 않고 skipped로 둔다.
- 이번 이슈 파일(issue-{N}.md 시그니처 자리)만 고친다. 다른 파일에서 찾은 것은 reported에 적는다.
{자율 모드 문구}
```

```json
{
  "step": "refactor",
  "issue": 2,
  "status": "OK",
  "tests_before": 57,
  "tests_after": 57,
  "items": [
    { "id": "R1", "kind": "중복", "result": "fixed", "note": "같은 합계 식을 지역 변수로" },
    { "id": "R2", "kind": "이름", "result": "skipped", "note": "예외 매개변수 이름이 바뀜" }
  ],
  "reported": [],
  "lint_ok": true,
  "files_changed": ["Assets/02_Scripts/Core/InGame/Pack/PackPrice.cs"],
  "stop_reason": null
}
```

STOP 조건: `tests_after` ≠ `tests_before`, 깨진 채 되돌리지 못함, 테스트 파일이나 이슈 밖 파일을 바꿈, `lint_ok`가 false

## 6단계. 커밋 (이 세션)

- 1~5단계 JSON의 `signature_files`, `test_file`, `files_changed`와 각 `.meta`, `issue-{N}.md`만 `git add`한다. `git add .`나 `-A`는 쓰지 않는다.
- 그 밖의 변경이 `git status --short`에 남아 있으면 커밋하지 않고 STOP한다.
- 메시지는 `feat: {기능} 이슈 {N} {이슈 제목}`, 본문은 단계별 결과 한 줄씩과 Co-Authored-By 줄이다. pre-commit lint와 commit-msg 훅을 통과시킨다(`--no-verify` 금지).
- push하지 않는다. 범위가 끝나면 사람이 결과를 보고 push를 요청한다.

STOP 조건: 커밋할 파일 밖의 변경이 남음, 커밋 실패(훅 실패 포함)

## STOP일 때

이 세션이 `issue-{N}.md` 끝에 덧붙인다(파일이 없으면 만든다).

```markdown
## 자율 루프 STOP

- 단계: GREEN
- 이유: 3번 시도해도 실패 2개가 남음(기대값_3_00이면_팩_가격_4_50이다 외 1개)
- 마지막 JSON: (그 단계의 JSON 그대로)
- 남은 변경: 커밋하지 않음. git status 목록
```

커밋하지 않고, 묻지 않고 끝낸다. 범위 실행이면 다음 이슈로 가지 않는다.

## 끝날 때

이슈마다 `issue-{N}.md` 끝에 「자율 루프 결과」 절을 쓰고 그 이슈 커밋에 함께 넣는다. 마지막 응답에는 이슈별 한 줄 요약(OK / STOP 단계)을 먼저 쓰고, 그 아래 이슈마다 표를 둔다.

```markdown
## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 4, 경계 5, 예외 3, 새 이름 PackPrice |
| RED | OK | 새 테스트 12개 중 12개 실패(구현 없음 10, 아직 안 함 2) |
| GREEN | OK | 1번째 시도, 실패 12 → 0, 깨뜨려 보기 2개 실패 확인 |
| 검증 | OK | ✅ 4 |
| 리팩터 | OK | 고침 1, 건너뜀 1 |
| 커밋 | OK | a1b2c3d |

### 사람이 볼 것

- 새로 지은 이름: PackPrice
- 검증 제안 시나리오: (suggested_scenarios)
- 리팩터에서 건너뛴 것·알리기만 한 것: (skipped, reported)
```
