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

## 작업대

스크립트는 `Assets/02_Scripts/View/InGame`, 배치는 `GameScene`의 `PrototypeCanvas`에 있다.

| 파일 | 맡은 것 |
| --- | --- |
| TableView | 예약 팩 표시와 개봉, 카드 뒤집기, 자동 분류 이동, 히트 카드의 보관·판매 구역 판정 |
| CardView, CardFace | 카드 입력과 히트 드래그, 뒷면·이미지·등급 색과 약자 표시 |
| PackPanelView | 팩 이름, 가격, 히트 확률이나 해금 금액, 구매, 패널 접기 |
| SaleBasketView | 바구니 목록, 정산, 보기 탭의 카드 확대 |
| HudView | 보유금, 누적 판매액, 안내 문구, 로그아웃 |

- 일반 카드는 뒤집으면 0.6초 뒤 신규는 도감, 중복은 바구니로 이동하고, 도착할 때 분류를 확정한다. 히트 카드만 드래그한다.
- 화면은 진행 상태를 따로 갖지 않고 `Game`에서 다시 그린다. 그래서 분류 중이나 히트 선택 중에 껐다 켜도 남은 카드부터 이어진다.
- 아직 없는 것: 해금한 팩의 이미지 미리 받기, 도감 목록 화면, 자동 처리, 개봉 연출.

## 직접 확인 (2026-12-22, Unity 에디터, 실제 서버, 시험용 계정)

씬 대신 임시 오브젝트로 확인했다: 틀린 비밀번호, 진행 중인 판 이어서 시작, 로그아웃 뒤 같은 상태로 복원, 자동 로그인, 세이브 없는 계정의 새 게임, 정산으로 클리어, 클리어한 계정의 엔딩 화면, 깨진 세이브, 카드 받기 시간 초과와 다시 시도, 저장 실패 때 로그아웃 막기.

Play 모드에서는 `GameScene`에 화면 좌표로 클릭과 드래그를 보내 확인했다: 로그인, 깨진 세이브에서 새 게임, 구매와 개봉 중 예약, 신규와 중복 분류, 분류 중 로그아웃 뒤 이어하기, 히트 카드 원위치·보관·판매, 히트 대기 중 이어하기, 카드 확대, 판매, 판매 목표 달성으로 엔딩, 엔딩 뒤 새 게임. 콘솔 오류는 없었다. 중복·히트 팩과 엔딩 직전 상태는 세이브를 고쳐 만들었다.

확인하지 않은 것: 새로 가입할 때의 "회원가입 완료" 표시, WebGL 빌드. 자동 처리는 아직 넣지 않았다.
