# GameRunner와 화면 연결

- 기준: docs/기획서.md 12.4, 12.5, docs/구조설계.md 11장
- 파일: Assets/02_Scripts/View/GameRunner.cs, GameScreen.cs

씬에 `GameRunner` 하나를 둔다. 화면은 `Changed`를 받을 때마다 `GameRunner`의 값을 읽어 다시 그린다.

| `Screen` | 보여 줄 것 | 누르면 부를 것 |
| --- | --- | --- |
| Login | 이메일 칸, 비밀번호 칸, 시작 버튼, `Message` | `Submit(email, password)` |
| Loading | 로딩 화면, `Message` | 없음 |
| Playing | 메인 화면, `IsSaveFailed`면 "저장 실패", `Message`가 있으면 안내 | 아래 게임 동작, `SignOut()` |
| Ending | `LastBestCard`(없을 수 있음), 새 게임, 로그아웃 | `StartNewGame()`, `SignOut()` |
| BrokenSave | `Message`, 새 게임, 로그아웃 | `StartNewGame()`, `SignOut()` |
| Retry | `Message`, 다시 시도 | `Retry()` |

- `IsBusy`가 true면 버튼을 막는다. 막지 않아도 두 번째 입력은 무시된다.
- 구매, 개봉, 분류, 히트 선택, 정산은 `Game`이 아니라 `GameRunner`의 같은 이름 메서드를 부른다. `Game`을 직접 부르면 저장과 엔딩 화면 전환이 빠진다. `Game`은 읽기만 한다.
- 클리어하면 `Game`이 남은 채 바로 `Ending`으로 바뀐다.
- 로그아웃할 때 저장에 실패하면 진행을 잃지 않게 원래 화면에 남는다.

## 프리팹

`Assets/06_Prefabs/OutGame/OutGame.prefab`을 씬에 하나 놓으면 `GameRunner`와 로그인·로딩·엔딩 화면이 함께 들어간다.

- 씬에 EventSystem이 하나 있어야 한다. 프리팹에는 넣지 않았다.
- Canvas Sort Order는 100이라 게임 화면 위에 그려진다. `Playing`이면 세 화면이 모두 꺼진다.
- 화면 프리팹을 따로 놓으면 `_runner`가 비어 있다. 연결은 `OutGame.prefab` 안에 있다.
- 폰트는 `Assets/05_Fonts/PixelKkwakchan13 SDF.asset`이다. 14픽셀 격자 폰트라 글자 크기는 14의 배수(28, 42, 56)로 쓰고, 두 줄 문구는 Line Spacing을 30으로 둔다. `UsedCharacters.txt`에 있는 글자만 나온다(`▶`, `◀`, `✕`는 폰트에 없다).

## 직접 확인 (2026-12-22, Unity 에디터, 실제 서버, 시험용 계정)

씬 대신 임시 오브젝트로 확인했다: 틀린 비밀번호, 진행 중인 판 이어서 시작, 로그아웃 뒤 같은 상태로 복원, 자동 로그인, 세이브 없는 계정의 새 게임, 정산으로 클리어, 클리어한 계정의 엔딩 화면, 깨진 세이브, 카드 받기 시간 초과와 다시 시도, 저장 실패 때 로그아웃 막기.

확인하지 않은 것: Play 모드에서의 실행, 새로 가입할 때의 "회원가입 완료" 표시, WebGL 빌드. 자동 처리는 아직 넣지 않았다.
