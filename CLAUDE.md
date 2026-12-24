# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 게임

3일 게임잼용 포켓몬 카드팩 개봉 인크리멘탈 게임이다. 팩을 사서 뜯고, 나온 카드를 팔아 더 비싼 팩을 해금한다. 플레이 시간 목표는 10분 안이다(2026-12-23 결정).

- Unity `6000.3.22f1`을 쓴다.
- 렌더 파이프라인은 Built-in이다. URP를 쓰지 않는다.
- 기준 해상도는 1920×1080(FHD), 가로다.
- WebGL 빌드를 itch.io에 올려 브라우저에서 실행한다.

## 범위

- 만드는 것: 팩 구매와 5장 개봉, 카드마다 도감 등록과 판매 중 선택, 도감 편집(등록 취소, 2026-12-24 결정), 정산, 누적 판매액에 따른 상위 팩 해금, 목표 금액 달성 시 게임 클리어(클리어 즉시 엔딩, 가장 비싼 카드 1장 표시, 게임 종료). 성장 축은 상위 팩 해금, 팩 도감 완성으로 오르는 전체 판매 보너스, 보유금으로 사는 아이템 4종이다(2026-12-23 결정). 새 게임의 첫 팩 안내와 상황별 안내(튜토리얼). 일시정지 메뉴와 배경음악·효과음 볼륨 조절(2026-12-23 결정).
- 만들지 않는 것: 도감 엔딩과 히트 카드 보관(2026-12-23 결정), 랭킹과 닉네임(2026-12-23 결정), 자동 처리(2026-12-22 결정, 해금 판정 코드만 남아 있고 화면에서 쓰지 않음), 감정 시스템, 팩 레벨/XP, 개봉 품질 보너스, 박스(대량 구매) 탭, 할인 이벤트, 한글판 카드 이미지, 이메일 확인 메일과 비밀번호 찾기, 엔딩 크레딧, 자체 서버(FastAPI).
- 요청에 없는 기능은 추가하지 않는다. 요청 범위 밖 파일은 고치지 않는다.
- 상세 규칙과 수치는 `docs/기획서.md`, 설계는 `docs/구조설계.md`를 따른다.

## 용어

| 기획의 말 | 코드 이름 |
| --- | --- |
| 팩 | Pack |
| 등급 | Grade |
| 카드풀 | CardPool |
| 도감 | Dex |
| 판매 바구니 | SellBasket |
| 정산 | Settle |
| 누적 판매액 | TotalSales |
| 히트 카드 | Hit |
| 도감 등록 | Register |
| 도감에서 빼기 | Unregister |
| 구매 예약 | Reservation |
| 게임 클리어 | GameClear |
| 아이템 | ShopItem |
| 아이템 자판기 | ItemShop |
| 세이브 | Save |
| 튜토리얼 | Tutorial |
| 기획 표 | Spec |

Core의 `Game`은 게임 상태와 동작을, View의 `GameRunner`는 조립과 자동 수익·저장 시점을 맡는다. 저장소 인터페이스는 만들지 않는다. 구현이 하나씩뿐이라 `GameRunner`가 Data 클래스를 바로 쓴다(2026-12-22 결정).

## 파일 자리

- 스크립트는 `Assets/02_Scripts/{Core,Data,View}`, 테스트는 `Assets/02_Scripts/Tests/Editor`에 둔다. 계층 안에서 인게임과 아웃게임을 나눈다(`Core/InGame`, `Data/OutGame` 등).
- 씬은 `Assets/01_Scenes/GameScene.unity`에 둔다.
- 기획·설계는 `docs/`, 기능별 이슈는 `docs/features/{기능}/`에 둔다. 서버 테이블·RLS는 `supabase/migrations/`, Edge Function은 `supabase/functions/`에 둔다.
- 하네스는 `.claude/` 아래 `settings.json`, `hooks/`, `skills/`, `agents/ac-verifier.md`에 둔다. 커밋 검사는 `.husky/`, `dotnet-tools.json`, `Tools/Lint/Lint.csproj`에 둔다.
- Core는 규칙·게임 상태와 동작·저장 데이터 형태를, Data는 외부 데이터 연결과 저장 구현을, View는 화면·연출과 `GameRunner`를 맡는다. 참조 방향은 View → Core ← Data이며 View는 조립을 위해 Data도 참조한다. Core는 asmdef의 `noEngineReferences`로 Unity 의존성을 막고 동기 코드로 작성한다. 난수는 Core 밖에서 넣고, 비동기는 Data와 View에서 처리한다. `GameRunner`에서 `new`로 조립한다.
- Unity가 생성한 파일과 폴더(`*.csproj`, `*.sln`, `Library`, `Temp`, `Logs`, `UserSettings`)는 손으로 고치지 않는다. 씬·프리팹 수정과 에셋 이동은 Unity Editor에서 하고, `.meta` 파일은 에셋과 함께 관리한다.

## Git

- 별도 브랜치를 만들지 않고 `main`에서 바로 커밋한다.
- 커밋 메시지는 `type: 설명`으로 쓴다. type은 `asset|build|chore|ci|docs|feat|fix|perf|refactor|revert|style|test` 중 하나다.
- 커밋 본문에는 바뀐 점을 항목으로 적는다. pre-commit lint와 commit-msg 형식 검사 훅을 통과시킨다.

## UI

- uGUI + TextMeshPro, 비동기와 연출에는 UniTask + DOTween을 쓴다.
- 한글 폰트는 쓰는 글자만 골라 정적 SDF 아틀라스로 굽는다. UI 문구를 바꾸면 아틀라스를 다시 굽는다(`docs/구조설계.md` 11장).

## 코드 규칙

Microsoft .NET 코딩 컨벤션을 따른다.

| 대상 | 규칙 | 예 |
| --- | --- | --- |
| 클래스·메서드·프로퍼티·이벤트 | PascalCase | Pack, Settle, TotalSales |
| private 필드 | _camelCase | _totalSales |
| 매개변수·지역 변수 | camelCase | roll |
| const·static readonly | PascalCase | CardsPerPack |
| 인터페이스 | I + PascalCase | IRandomSource |
| 들여쓰기 | 공백 4칸 | |
| 중괄호 | 새 줄에서 연다 | |

Unity에서 더 지키는 것:

- 인스펙터로 내보낼 필드는 `[SerializeField] private _camelCase`로 쓴다. public 필드는 쓰지 않는다.
- `Awake`, `Update` 같은 Unity 메서드에도 `private`을 적는다.
- 코드에 한국어 주석을 단다. 클래스 위에는 무엇을 하는 클래스인지 한 줄, 메서드 안에는 단계마다 한 줄을 적는다. 주석은 마침표 없이 명사형으로 끝낸다(`// 등급 표에서 rarity 찾기`).
- 돈(가격, 보유금, 판매액)은 달러 단위 `decimal`로 다룬다. `float`·`double`은 $0.10 같은 값을 정확히 담지 못해 합계가 어긋난다.
- 난수는 Core 안에서 만들지 않는다. `System.Random`이나 `UnityEngine.Random`을 Core에서 쓰지 않고, 밖에서 받은 값(`roll` 등)이나 인터페이스로 받는다.
- 코드를 고친 뒤에는 Console에 컴파일 오류가 없는지 확인한다.
- C# 파일을 만들거나 고친 뒤에는 `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 통과시킨다.

## TDD 이슈 사이클

`docs/features/{기능}/issues.md`의 이슈는 한 이슈씩 이 순서로 만든다. 이슈 양식은 `docs/features/README.md`를 따른다. N은 이슈 번호다. 이슈 하나는 Core 동작 하나다(예: "중복 카드는 바구니에 들어간다").

1. `/test-scenarios N`: 시그니처와 테스트 시나리오를 정한다 (Skill)

2. `/tdd-red N`: 실패하는 테스트와 stub을 쓴다 (Skill)

3. `/tdd-green N`: 테스트가 모두 통과하는 만큼만 구현한다 (Skill)

4. 화면 연결: 사람이 한다. Core 이슈에서는 건너뛴다. View는 Core 1~4 기능이 끝난 뒤 몰아서 붙인다

5. `ac-verifier` 에이전트: 완료 조건을 따로 검증한다. 테스트 통과가 완료 조건 충족은 아니다

6. `/tdd-refactor N`: 테스트를 지키며 구조를 고친다. 테스트가 깨지면 바로 되돌린다

7. 커밋

단계마다 사람이 결과를 본다. 사람이 부르지 않은 다음 단계를 스스로 시작하지 않는다. 단, 사람이 `/tdd-auto-loop`로 부르면 그 Skill을 따라 끝까지 진행한다.

- 자율 루프(`/tdd-auto-loop`)는 Core만 돌린다. Data와 View는 루프로 만들지 않는다.
- 테스트는 EditMode만 쓴다. 이슈 완료 조건은 EditMode 테스트로 확인할 수 있는 것만 적는다.
- 완료 조건 검증에서 빠진 곳이 나오면 실패하는 테스트부터 더한다(2단계로 돌아간다).

## 테스트 실행

- 테스트 전에 재컴파일한다. `unity command script recompile --result-only`로 시작하고, `unity command script recompile_status --result-only`의 `status`가 `completed`·`up_to_date`·`idle`이 될 때까지 조회한다. `failed`나 `compilationFailed`가 `true`면 `errors`를 먼저 고친다. 재컴파일하지 않으면 예전 빌드로 테스트한다. (`--wait`는 `com.unity.pipeline` 1.0.1에서 동작하지 않는다)
- `unity command test run editor --detach`로 job ID를 받고, `unity job status <job-id> --json`으로 결과를 읽는다. `--detach` 없이 기다리면 시간 초과로 끝날 수 있다.
- 판정은 `data.state`로 한다. `completed`면 통과, `failed`면 실패다. 맨 위 `success`는 테스트가 실패해도 `true`라서 판정에 쓰지 않는다.
- 실패한 테스트는 `data.result[]` 가운데 `status`가 `Failed`인 항목의 `fullName`과 `message`로 읽는다. 개수 필드는 따로 없다.
- `data.state`가 `failed`이고 `data.errorDetails`에 `No EditMode tests found`가 있으면 테스트가 0개라는 뜻이다. 실패로 보지 않는다.
- Stop 훅(`.claude/hooks/stop-tests.ps1`)이 대화를 끝낼 때 Core·Data·Tests에 커밋 안 된 변경이 있으면 이 규칙대로 재컴파일과 테스트를 돌린다. 훅이 실패를 돌려주면 그 테스트나 컴파일 오류를 고친 뒤 다시 끝낸다.
