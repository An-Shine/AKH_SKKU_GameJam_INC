# 팩 개봉과 카드 드래그 View 프로토타입 설계

> 이전 프로토타입 설계다. 현재 작업대 UI와 판매 목록 동작은 [작업대 UI 동작과 연결](workbench-ui.md)을 따른다.

빈 테이블에서 팩을 구매하고, 두 번 클릭해 개봉한 다음, 네모 카드 5장을 좌우 구역으로 보내면 다시 구매할 수 있는 흐름의 설계다. 조정자 응답 없이 직접 결정하라는 Orca 안내에 따라 아래 추천안을 채택해 구현했다. Play 검증 결과는 별도 보고한다.

사용자의 추가 지시에 따라 카드 데이터는 붙이지 않는다. 카드 이름·등급·가격·등급별 색과 임시 카드풀도 만들지 않는다. 앞뒷면은 단색으로 구분하고, 도감과 판매 바구니에는 카드 오브젝트만 쌓는다.

## 범위와 근거

- 프로젝트 규칙: [CLAUDE.md](../../../CLAUDE.md)의 파일 자리, UI, 코드 규칙
- 구조 기준: [구조설계](../../구조설계.md)의 4장, 8장, 11장
- 원래 게임의 카드 구성과 화면 위치: [기획서](../../기획서.md)의 2장, 3.2절과 [구조설계](../../구조설계.md)의 11장
- 이번 프로토타입의 우선 기준: 작업 요청과 후속 지시인 “데이터 없이 네모 카드 5장을 좌우로 드래그 앤 드롭”

일반 게임의 도감 등록·중복 판정·판매·정산·돈 차감·예약·해금·저장 기능은 포함하지 않는다. 양쪽 구역은 화면상의 도착 지점이고, 신규 카드 여부와 관계없이 어디로든 보낼 수 있다. Play를 종료하면 카드 배치도 사라진다.

코드는 `Assets/02_Scripts/View/InGame/`에만 추가한다. `View.asmdef`를 그대로 사용하고 Core·Data·Tests, `docs/features/card-pool/`, 기획서는 수정하지 않는다. 실제 씬 구성은 승인 후 Unity Editor의 `unity` CLI로 진행한다.

## 전체 동작 흐름

1. 시작하면 테이블은 비어 있고 왼쪽 팩 패널의 구매 버튼 3개가 활성화된다.
2. 구매 버튼을 누르면 중앙에 작은 단색 팩 하나가 나타난다. 모든 구매 버튼이 비활성화된다.
3. 중앙 팩을 클릭하면 같은 오브젝트가 확대된다.
4. 확대 팩을 다시 클릭하면 즉시 숨기고 카드 뒷면 5장을 조금씩 겹쳐 놓는다.
5. 맨 윗장을 클릭하면 앞면 색으로 바뀐다. 카드에 데이터나 문자는 붙이지 않는다.
6. 공개 카드 한 장을 왼쪽 `DEX` 또는 오른쪽 `SELL BASKET`에 드롭하면 해당 구역에 쌓인다. 나머지 구역에서는 카드가 테이블의 원래 자리로 즉시 돌아온다.
7. 남은 카드도 맨 위부터 공개하고 옮긴다. 마지막 카드가 구역에 들어가면 테이블이 비고 구매 버튼이 다시 활성화된다.

도착한 카드는 다음 팩을 구매해도 구역에 남긴다. 구역 카드의 재이동은 지원하지 않는다.

## 화면 배치

기준 화면은 1920×1080이다. `Screen Space - Overlay` Canvas에 `CanvasScaler`의 `Scale With Screen Size`, 기준 해상도 1920×1080, Match 0.5를 적용할 계획이다.

아래 좌표는 화면 좌상단 기준 `(x, y)`이다. 고정 패널은 좌상단 앵커·피벗을 쓰고 `anchoredPosition`에는 `(x, -y)`를 넣는다. 드래그 레이어는 전체 화면에 stretch한다.

| 구역 | 좌상단 | 크기 | 내용 |
| --- | --- | --- | --- |
| 안내 문구 | (40, 24) | 1840×64 | 현재 단계의 영문 안내 |
| 팩 패널 | (40, 120) | 280×800 | 팩 3개, 이름·표시용 가격·`BUY` 버튼 |
| 도감 구역 | (350, 200) | 340×680 | `DEX`, 카드가 쌓일 공간 |
| 테이블 | (720, 120) | 660×800 | 팩과 카드더미 |
| 판매 구역 | (1420, 200) | 460×680 | `SELL BASKET`, 카드가 쌓일 공간 |

팩 패널과 도감 구역을 분리해 카드 드롭이 구매 버튼을 가리지 않게 한다. 테이블의 팩과 카드더미는 패널 중앙에 놓는다. 팩은 180×260에서 300×420으로 즉시 확대하고, 카드는 220×310으로 표시한다.

팩 이름은 `PACK A`, `PACK B`, `PACK C`로 표시한다. 가격은 `$1`, `$2`, `$3`인 정적 UI 문구이며 실제 구매 계산은 없다. 세 버튼은 팩의 단색만 다르게 표시하고 같은 흐름을 실행한다.

카드더미는 5장 각각을 10픽셀씩 어긋나게 놓아 장수를 알아볼 수 있게 한다. 도착한 카드는 0.7배로 줄이고, 구역 안에서 8장 단위로 겹침 위치를 반복한다. 모든 카드 오브젝트는 남지만 오래된 카드가 새 카드 아래에 가려질 수 있다. 별도의 스크롤·조회 기능은 만들지 않는다.

이미지·스프라이트·텍스처·폰트 에셋은 추가하지 않는다. 단색 `Image`, `Button`, 기존 TMP 기본 폰트와 Canvas 구성 요소만 사용한다. 화면 문구는 영어·숫자만 사용하며 별 문자는 필요하지 않다.

## 씬 계층과 연결

`Assets/01_Scenes/GameScene.unity`의 기존 카메라·라이트는 유지하고 아래 오브젝트를 추가할 계획이다. 같은 이름의 오브젝트가 있으면 중복 생성하지 않고 먼저 확인한다.

```text
GameScene
├─ Main Camera                       기존 오브젝트
├─ Directional Light                 기존 오브젝트
├─ EventSystem                       EventSystem + StandaloneInputModule
└─ PrototypeCanvas                   Canvas + CanvasScaler + GraphicRaycaster
   ├─ Background                     Image
   ├─ FlowHint                       TextMeshProUGUI
   ├─ PackPanel                      Image
   │  ├─ Title                       TextMeshProUGUI
   │  ├─ PackA                       Image + 이름·가격 TMP + BuyButton
   │  ├─ PackB                       Image + 이름·가격 TMP + BuyButton
   │  └─ PackC                       Image + 이름·가격 TMP + BuyButton
   ├─ DexZone                        Image + PrototypeDropZoneView
   │  ├─ Title                       TextMeshProUGUI
   │  └─ Cards                       RectTransform
   ├─ Table                          Image + PrototypeTableView
   │  ├─ Pack                        Image + Button、초기 비활성
   │  │  └─ Label                    TextMeshProUGUI
   │  └─ CardStack                   RectTransform
   ├─ SellBasketZone                 Image + PrototypeDropZoneView
   │  ├─ Title                       TextMeshProUGUI
   │  └─ Cards                       RectTransform
   ├─ CardTemplate                   Image + PrototypeCardView、비활성 원본
   └─ DragLayer                      RectTransform、전체 화면
```

`CardTemplate`에는 자식 TMP와 데이터 컴포넌트를 붙이지 않는다. 컨트롤러가 개봉 시 이 원본을 복제해 `CardStack` 아래 활성 카드 5장을 만든다. 런타임 카드 생성은 씬·프리팹 파일 편집 없이 수행한다.

현재 `ProjectSettings/ProjectSettings.asset`의 `activeInputHandler`가 0이고 입력 시스템 패키지를 사용하지 않으므로 `StandaloneInputModule`을 제안한다. 프로젝트 입력 설정이나 입력 액션 에셋은 추가·수정하지 않는다. 배경·안내 TMP·구역에 쌓인 카드의 raycast는 꺼 입력을 가리지 않게 한다.

## 스크립트와 호출 관계

세 파일 모두 `Assets/02_Scripts/View/InGame/`에 둔다. namespace 없이 작성하고 씬의 참조는 `[SerializeField] private _camelCase`로 연결한다.

| 파일·클래스 | 맡는 일 | 호출 관계 |
| --- | --- | --- |
| `PrototypeTableView.cs` / `PrototypeTableView` | 구매 버튼 연결, 테이블 상태, 팩 크기, 카드 생성·공개·완료 처리 | 버튼 → `BuyPack` / `ClickPack`, 카드 → `RevealCard` / `BeginCardDrag` / `FinishCardDrag`, 컨트롤러 → 카드 표시·구역 수용 |
| `PrototypeCardView.cs` / `PrototypeCardView` | 맨 윗장 클릭, 드래그 이벤트, 이동 좌표와 원위치 복구 | `IPointerClickHandler` 및 drag handler → 컨트롤러에 허용 여부·종료 처리 요청 |
| `PrototypeDropZoneView.cs` / `PrototypeDropZoneView` | 드롭 지점 포함 여부, 수용 카드 부모·축소·겹침 배치 | 컨트롤러 → `Contains` / `AcceptCard`, 구역 → 카드 입력 비활성화 |

카드 데이터 파일·더미 카드풀·난수·Core의 `Game` 연결은 만들지 않는다. 실제 데이터 연결은 별도 작업으로 남긴다.

### 필요한 변수와 참조

| 소유 클래스 | 필드 | 저장 내용과 필요 이유 |
| --- | --- | --- |
| Table | `_buyButtons`, `_packButton`, `_packLabel` | 구매 입력 차단과 팩 입력·표시 연결 |
| Table | `_cardTemplate`, `_cardStack`, `_dragLayer` | 카드 복제 위치, 드래그 최상단 위치, 좌표 변환 기준 |
| Table | `_dexZone`, `_sellBasketZone`, `_flowHint` | 도착 지점 판정과 다음 입력 안내 |
| Table | `_state` | 현재 허용되는 입력을 한 곳에서 판정하는 상태 |
| Table | `_cards` | 아직 테이블에 남은 카드 목록, Count로 마지막 장 완료 판정 |
| Table | `_activeCard` | 공개·드래그가 허용되는 현재 맨 윗장 참조 |
| Card | `_owner`, `_image`, `_rectTransform` | 입력 전달 대상과 앞뒷면 색·위치 변경 대상 |
| Card | `_isFaceUp`, `_isDragging`, `_isPlaced` | 뒷면 드래그, 클릭 중복, 도착 카드 재입력 방지 |
| Card | `_originParent`, `_originSiblingIndex`, `_originPosition`, `_originScale` | 구역 밖 드롭 때 부모·순서·위치·크기 복구 |
| Card | `_pointerOffset` | 잡은 위치를 유지해 드래그 시작 시 카드가 튀지 않게 하는 오프셋 |
| DropZone | `_dropRect`, `_cardsRoot`, `_placedCount` | 드롭 경계, 카드 부모, 다음 카드 겹침 위치 |

`CardsPerPack`은 5인 상수로 둔다. 상태는 Table 파일 안의 enum으로 정의한다. 같은 정보를 저장하는 공개 여부 변수는 Table에 추가하지 않고 Card의 앞뒷면과 Table 상태로 판단한다.

### 초기화와 종료

`PrototypeTableView.Awake()`는 씬 참조를 확인하고 구매·팩 버튼 리스너를 등록한다. 필수 참조가 빠졌으면 오류를 남기고 컨트롤러를 비활성화해 입력 연결을 중단한다. 정상일 때 팩을 숨기고 빈 카드 목록과 `_activeCard = null`, `_state = Empty`로 시작한다.

카드 원본은 비활성 상태로 유지한다. 복제된 카드의 `Initialize(owner)`가 입력 대상과 컴포넌트 참조를 준비하고 뒷면 색으로 맞춘다. 구역은 `Awake()`에서 참조와 `_placedCount = 0`을 준비한다. `Start()`나 `Update()`에서 반복 조회하는 처리는 필요하지 않다.

Table의 `OnDestroy()`는 자신이 등록한 버튼 리스너만 해제한다. 드래그 도중 카드가 비활성화되면 카드의 `OnDisable()`에서 취소를 요청한다. 컨트롤러가 활성 상태일 때만 원위치를 복구하고 `FaceUp`으로 돌려 입력 잠금이 남지 않게 한다. 씬 종료 중에는 오브젝트를 다시 만들지 않는다.

## 상태와 조건 검사 순서

모든 전이는 버튼·포인터 이벤트에서 시작한다. 시간 기반 연출과 비동기 처리는 없다.

| 현재 상태 | 입력 | 조건 검사와 내부 처리 순서 | 다음 상태 |
| --- | --- | --- | --- |
| `Empty` | 구매 버튼 | `Empty`가 아니면 중단 → 먼저 상태 잠금 → 구매 버튼 모두 차단 → 작은 팩의 색·이름 지정과 활성화 | `PackPlaced` |
| `PackPlaced` | 팩 클릭 | 해당 상태 확인 → 크기를 확대 크기로 즉시 변경 → 안내 변경 | `PackEnlarged` |
| `PackEnlarged` | 팩 클릭 | 해당 상태 확인 → 팩 숨김 → 카드 5장 복제·초기화 → 목록 등록 → 마지막 sibling만 현재 카드로 지정 | `StackReady` |
| `StackReady` | 카드 클릭 | `_activeCard`와 같은 카드인지 확인 → 미공개인지 확인 → `ShowFront()`로 색 변경 → 다음 드래그 안내 | `FaceUp` |
| `FaceUp` | 드래그 시작 | 현재 카드인지 확인 → 앞면이며 미배치인지 확인 → 원위치 저장 → DragLayer로 이동 | `Dragging` |
| `Dragging` | 구역 밖 드롭 | 현재 카드인지 확인 → 양쪽 구역의 `Contains()`가 모두 false → 부모·sibling·좌표·크기 복구 | `FaceUp` |
| `Dragging` | 구역 안 드롭 | 현재 카드인지 확인 → 해당 구역 `AcceptCard()` 실행 → 테이블 목록에서 제거 → 남은 수 감소 → 다음 맨 윗장 지정 | `StackReady` 또는 `Empty` |

`AcceptCard()`는 카드에 배치 완료 표시를 먼저 남기고 구역의 `Cards` 자식으로 옮긴다. 이어서 축소 크기와 겹침 위치를 적용하고 raycast·드래그를 막는다. 그 뒤 컨트롤러가 테이블의 남은 장수를 줄인다.

남은 장수가 0이면 `_activeCard`를 비우고 구매 버튼을 활성화한다. 양쪽 구역에 보낸 카드는 유지한다. 다음 구매가 다시 같은 흐름을 시작한다. 남은 장수가 있으면 새 맨 윗장은 뒷면으로 대기하며 별도 클릭이 있어야 공개된다.

두 번 누르거나 드롭 종료 이벤트가 중복되어도 현재 상태·카드 참조·배치 완료 여부를 순서대로 확인해 이미 옮긴 카드의 장수가 다시 줄지 않게 한다. 공개 전 드래그와 아래 카드 클릭도 같은 검사로 중단한다.

## 드래그와 드롭 판정

`PrototypeCardView`는 `IBeginDragHandler`, `IDragHandler`, `IEndDragHandler`와 클릭용 `IPointerClickHandler`를 구현한다. 드래그를 인식한 입력이 종료 직후 공개 클릭으로 처리되지 않게 해당 입력의 drag 여부도 검사한다.

`OnBeginDrag`는 Table의 허용 검사를 통과한 경우에만 원위치를 저장한다. 그다음 `DragLayer`로 부모를 옮기고, 포인터의 Canvas 로컬 좌표와 카드 위치 차이를 저장한다. `OnDrag`는 드래그 중일 때만 화면 좌표를 변환하고 오프셋을 더해 카드를 이동한다. Canvas 배율을 무시한 화면 픽셀 직접 대입은 하지 않는다.

`OnEndDrag`는 포인터를 놓은 화면 좌표로 Table의 `FinishCardDrag()`를 호출한다. Table은 먼저 왼쪽 구역, 다음 오른쪽 구역에 대해 `RectTransformUtility.RectangleContainsScreenPoint`로 검사한다. 구역은 서로 겹치지 않으며, Overlay Canvas에는 이벤트 카메라로 null을 사용한다.

드롭 기준은 카드 중심이나 카드 전체 면적이 아니라 포인터를 놓은 위치다. 구역 제목을 포함한 패널 전체가 드롭 영역이다. 배경 raycast나 `IDropHandler` 이벤트 전달에 의존하지 않아 드래그 카드가 구역을 가려도 판정할 수 있다.

## 승인할 선택과 추천안

아래 추천안을 포함해 설계 승인을 요청한다. 마지막 행은 사용자의 후속 지시로 확정된 범위다.

| 선택 | 추천안 | 이유와 제한 |
| --- | --- | --- |
| 테이블 사용 중 구매 차단 / 구매 대기열 | 구매 버튼 전부 차단 | 한 번에 한 팩의 이동만 확인, 반복 구매는 처리 완료 뒤 가능 |
| 즉시 공개 / 짧은 뒤집기 연출 | 즉시 색 전환 | 개봉·분류 흐름을 바로 확인, DOTween 불필요 |
| 맨 윗장 공개 클릭 유지 / 즉시 드래그 | 클릭 공개 유지 | 원래 요청의 클릭 → 드래그 흐름 유지, 정보 표시 없이 색만 전환 |
| 포인터 위치 / 카드 중심 기준 드롭 | 포인터 위치 | 잡고 놓은 위치를 기준으로 판정, 부분 겹침만으로 수용하지 않음 |
| 도착 카드 재이동 허용 / 금지 | 금지 | 5장 처리와 구매 재활성화의 경계를 단순하게 유지 |
| 구역 밖 드롭 시 이동 연출 / 즉시 복귀 | 즉시 복귀 | 별도 tween과 입력 잠금 타이머 불필요 |
| 구역 카드 보존 / 다음 팩 구매 시 초기화 | Play 동안 보존 | 좌우로 보낸 카드가 쌓이는 결과 확인, 오래된 카드는 겹침으로 가려짐 |
| 더미 데이터 / 데이터 없는 카드 | 데이터 없는 네모 카드 | 사용자 후속 지시 확정, 이름·등급·더미풀 제거 |

## 승인 후 확인 계획

아래는 아직 실행하지 않은 확인 계획이다. 설계 승인 전에는 코드·씬을 생성하지 않는다.

1. Unity CLI로 GameScene에 Canvas·UI·스크립트 참조를 구성하고 저장한다. 기존 오브젝트는 보존하고 새 `.meta`는 Unity가 생성하게 한다.
2. `unity command script recompile --result-only`를 실행한 뒤 `unity command script recompile_status --result-only`가 `completed`, `up_to_date`, `idle` 중 하나인지 확인한다. 컴파일 오류 0을 확인한다.
3. `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 실행한다. 다른 작업자의 변경으로 실패하면 원문과 관련 경로를 보고하고 해당 파일은 수정하지 않는다.
4. Play에서 구매 → 작은 팩 클릭 → 확대 팩 클릭 → 뒷면 5장 → 맨 위 공개 → 왼쪽·오른쪽 드롭 → 마지막 장 뒤 재구매를 실제 입력으로 확인한다.
5. 사용 중 구매 차단, 아래 카드·미공개 카드 드래그 차단, 구역 밖 복귀, 도착 카드 재입력 차단도 확인한다. 다음 팩을 사도 좌우 카드가 남는지 확인한다.
6. 가능하면 Game view 스크린샷을 저장한다. 최종 보고에 확인된 단계, 확인하지 못한 단계, 컴파일·lint 결과 원문, 변경 파일, `git status --short` 원문을 포함한다.

사용자 확인 방법은 GameScene을 열고 Play한 뒤 왼쪽 `BUY`, 중앙 팩 두 번, 카드 맨 윗장 한 번을 차례로 클릭하는 것이다. 공개된 네모 카드를 `DEX`나 `SELL BASKET` 안으로 끌어 놓고 5장을 모두 보낸 뒤 다시 `BUY`를 누른다.
