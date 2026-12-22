# 작업대 UI 동작과 연결

> 게임에 연결하기 전의 프로토타입 설명이다. 지금 동작과 스크립트 이름은 [GameRunner와 화면 연결](../view/game-runner.md#작업대)을 따른다.

`GameScene`은 빈 작업대에서 시작한다. 왼쪽에서 팩을 구매하고 중앙에서 확대·개봉하면 기본 사각형 카드 5장이 나온다. 공개한 카드를 오른쪽에 놓으면 판매 대기 목록에 들어간다. 판매 버튼은 그 목록을 비우고 상단 누적 판매액을 갱신한다.

구매·판매는 UI 시험용이다. 실제 Core의 결제·해금·도감·정산 규칙과 저장은 연결하지 않는다. 테스트 시작 보유금은 $9999이고 판매 수입을 더해 상단 Money에 표시한다. 구매 비용 차감은 연결하지 않는다. 팩 가격은 화면의 임시 문구이고, 카드 5장의 임시 판매 가격은 $0.10부터 $0.50까지다. Play를 종료하면 판매 목록과 누적액을 초기화한다.

## 화면 구성

- 왼쪽: 1열 4행이 보이는 팩 목록과 접기 버튼, 전체 항목은 5개
- 작업대 왼쪽 중앙: 기능을 연결하지 않은 `Collection` Image
- 작업대 중앙: 구매 전 비어 있는 팩·카드 표시 공간
- 오른쪽 위: 누적 판매액 Image와 TMP 텍스트
- 오른쪽: `Sell`·`Insight` 탭, 2열 카드 목록, 합계, 판매 버튼

목록은 uGUI `ScrollRect`와 `RectMask2D`를 사용한다. `horizontal = false`, `vertical = true`, `MovementType.Clamped`로 구성한다. 왼쪽 Content에는 `VerticalLayoutGroup`, 오른쪽 Content에는 `VerticalLayoutGroup`과 행마다 `HorizontalLayoutGroup`을 둔다. 오른쪽은 두 장마다 행 하나를 추가한다.

마우스 휠과 좌클릭 드래그가 같은 ScrollRect를 움직인다. 구매 버튼과 판매 항목 위에서 드래그를 시작해도 부모 ScrollRect가 처리한다. 내용이 보이는 영역보다 짧으면 스크롤하지 않는다. 팩 목록은 4행 영역에 5개 항목이 있어 다섯 번째 팩을 세로 스크롤로 확인할 수 있다.

## 스크립트와 필요한 값

| 파일 | 참조·상태 | 역할 |
| --- | --- | --- |
| [PrototypeTableView.cs](../../../Assets/02_Scripts/View/InGame/PrototypeTableView.cs) | `_buyButtons`, `_packButton`, `_cardTemplate`, `_cards`, `_activeCard`, `_state` | 입력 차단, 팩 표시, 카드 생성·순서와 완료 판정 |
| [PrototypeCardView.cs](../../../Assets/02_Scripts/View/InGame/PrototypeCardView.cs) | `Price`, `_owner`, `_isFaceUp`, `_isDragging`, `_isPlaced`, 원위치 필드 | 임시 가격, 공개·드래그, 실패한 드롭의 원위치 복구 |
| [PrototypeDropZoneView.cs](../../../Assets/02_Scripts/View/InGame/PrototypeDropZoneView.cs) | `_dropRect`, `_saleBasket` | 오른쪽 패널의 포인터 포함 판정과 판매 목록 호출 |
| [PrototypePackPanelView.cs](../../../Assets/02_Scripts/View/InGame/PrototypePackPanelView.cs) | `_panel`, `_toggleButton`, `_toggleLabel`, `_gradeLabels`, `_openX`, `_isCollapsed`, `_slide` | 팩 등급 표기와 구매 패널 슬라이드 |
| [PrototypeSaleBasketView.cs](../../../Assets/02_Scripts/View/InGame/PrototypeSaleBasketView.cs) | `_cards`, `_total`, `_totalSales`, `_isInsight`, 행·항목 원본, 금액 텍스트, `_previewButton` | 2열 목록과 합계, 판매, 중앙 확대 |

`_total`은 판매 대기 카드의 합계이고 `_totalSales`는 판매 버튼으로 확정한 누적액이다. 둘은 `decimal`로 따로 보관한다. `Price`는 카드 원본을 판매 항목으로 옮겨도 유지되므로 확대와 목록 재배치가 금액을 바꾸지 않는다.

## 초기화

Table의 `Awake()`는 필수 참조를 검사하고 구매·팩 클릭 리스너를 연결한다. 팩과 카드 원본을 숨기고 빈 테이블 상태로 시작한다. 카드가 만들어지기 전에는 작업대에 실제 카드 오브젝트가 없다.

PackPanel의 `Awake()`는 열린 위치를 저장하고 접기 버튼을 연결한다. `SpecParser`로 빌드 기본 팩 데이터를 읽어 등급명을 연결한다. 한글 폰트 연결 전이므로 데이터의 팩 이름에 대응하는 Rare·Epic·Unique·Legendary·Mystic를 사용한다. 각 행의 별도 팩 이름은 임시 표기다.

SaleBasket의 `Awake()`는 행·항목 원본과 확대 카드를 숨기고, 탭·판매·확대 종료 버튼을 연결한다. 빈 목록 합계와 상단 누적액을 0으로 맞춘다. 반복 검사하는 `Update()`나 별도의 `Start()` 처리는 없다.

## 구매와 개봉의 실행 순서

1. 구매 버튼이 `BuyPack()`을 호출한다. 빈 테이블이 아니면 중단하고, 비어 있으면 상태를 `PackPlaced`로 바꾸며 구매 버튼을 막는다.
2. 팩 클릭이 `ClickPack()`을 호출한다. `PackPlaced`이면 팩을 확대해 `PackEnlarged`로 바꾼다. 확대 상태가 아니면 개봉을 중단한다.
3. 확대 팩 클릭은 팩을 숨기고 카드 원본을 5개 복제한다. 각 카드의 `Initialize()`는 owner·Image·RectTransform·임시 가격을 보관하고 뒷면으로 만든다.
4. `PrepareNextCard()`가 맨 윗장을 `_activeCard`로 지정하고 그 카드만 raycast를 켠다.
5. 카드 클릭이 `RevealCard()`를 호출한다. 현재 맨 윗장인 경우에만 `ShowFront()`로 색을 바꾸고 `FaceUp` 상태로 전환한다.

## 드래그와 판매 목록 등록

`OnBeginDrag()`는 왼쪽 버튼인지, 앞면인지, 이미 배치한 카드인지 순서대로 검사한다. Table이 현재 카드의 드래그를 허용하면 원래 부모·sibling·위치·크기를 저장하고 `DragLayer`로 옮긴다. `OnDrag()`는 포인터를 Canvas 로컬 좌표로 변환해 오프셋을 유지하며 이동한다.

`OnEndDrag()`는 `FinishCardDrag()`에 놓은 포인터 위치를 전달한다. 현재 드래그 카드인지 검사한 뒤 판매 패널에 포함되는지 판정한다. 구역 밖이면 원래 부모·위치로 돌아가 공개 상태를 유지한다. Collection은 드롭 구역으로 연결하지 않는다.

구역 안이면 DropZone의 `AcceptCard()`가 SaleBasket의 `AddCard()`를 호출한다. 이미 등록한 카드면 중단한다. 홀수 번째 카드를 넣을 때 새 행을 만들고, 두 번째 카드는 같은 행에 추가한다. 항목에 가격을 표시하고 카드의 입력을 끈 뒤 합계를 갱신한다.

Table은 수용이 끝난 카드만 남은 목록에서 제거한다. 카드가 남으면 다음 뒷면을 기다리고, 마지막 장이면 빈 상태로 돌아가 구매 버튼을 다시 켠다. 판매 목록은 다음 팩을 구매해도 남는다.

## 접기·확대·판매의 완료 처리

접기 버튼은 `_isCollapsed`를 바꾸고 `<`를 `>`로 전환한다. 진행 중인 DOTween을 끊은 뒤 현재 위치에서 목표 위치까지 슬라이드한다. 접힌 패널은 화면 밖에 있고 손잡이만 남는다. 다시 누르면 열린 위치로 이동하고 `<`로 복귀한다.

`Insight` 탭은 `_isInsight`를 켠다. 판매 항목을 선택하면 `Preview()`가 원본 카드의 Image 외형을 별도 중앙 Image에 복사한다. 실제 카드는 목록에 남으므로 부모·순서·스크롤 위치를 유지한다. 중앙 카드를 다시 누르거나 Sell 탭을 누르면 확대를 닫는다.

판매 버튼의 `SellAll()`은 빈 목록이면 중단한다. 카드가 있으면 확대를 닫고 대기 합계를 누적액에 더한다. 대기 목록과 합계를 비우고 행을 제거한 뒤 스크롤을 맨 위로 돌린다. 빈 판매 버튼을 비활성화하므로 같은 금액을 다시 더하지 않는다.

드래그 중 비활성화되면 Card의 `OnDisable()`이 취소를 요청한다. 씬 종료 시 각 컨트롤러는 자신이 등록한 리스너와 슬라이드 트윈을 정리한다.

## 확인 방법과 한계

GameScene을 열고 Play한 뒤 Buy → 팩 두 번 클릭 → 카드 클릭 → 오른쪽 패널 드롭을 반복한다. Insight → 판매 카드 클릭 → 중앙 확대 카드 클릭으로 복귀를 확인한다. 판매 버튼은 목록을 지우고 상단 Sales를 올린다. Collection에는 클릭 기능이 없다.

실제 카드 이미지와 팩 이미지는 연결하지 않았다. 카드·팩은 기본 Image 사각형이며, 배경만 별도 픽셀 작업대 이미지다. Core 게임, 실제 보유금 차감과 저장은 이번 UI 프로토타입의 확인 범위 밖이다.
