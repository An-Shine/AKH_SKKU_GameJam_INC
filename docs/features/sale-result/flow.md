# 판매 결과 UI 동작

판매 버튼을 누르면 이번에 정산한 카드 장수와 실제 지급액이 화면 중앙에 표시된다. 결과 박스는 2초 뒤 숨겨지고, 그 전에 다시 판매하면 새 결과로 교체된다. 구현은 [SaleBasketView.cs](../../../Assets/02_Scripts/View/InGame/SaleBasketView.cs)와 [SaleResultView.cs](../../../Assets/02_Scripts/View/InGame/SaleResultView.cs)에 있다.

GameScene의 `PrototypeCanvas/SaleResultPresenter/SaleResultPanel`은 초록색 픽셀 테두리와 크림색 바탕을 사용한다. 화면 중앙 앵커의 640×280 영역에 제목, 장수, 금액을 세로로 배치한다. 테두리는 `Assets/03_UI/SaleResultPanel.png`이고, 글자는 기존 한글 TMP 폰트로 별도 표시한다. Image와 CanvasGroup은 입력을 가로채지 않는다.

## 참조와 초기화

`SaleBasketView._saleResult`는 결과 표시 컴포넌트다. `SaleResultView._panel`은 숨기고 켤 박스이고, `_countLabel`과 `_amountLabel`은 판매 장수와 금액 TMP다. `_hideDelay`는 자동 숨김 예약을 취소하기 위한 트윈 참조다. `DisplaySeconds`는 표시 시간을 정한다.

`SaleResultView.Awake()`는 박스를 숨긴다. 판매 목록의 `OnEnable()`은 판매 버튼에 `SellAll()`을 연결하고, `GameRunner.Changed`를 구독한다. 결과 UI에는 `Start()`나 `Update()`가 없으며 버튼과 화면 갱신 이벤트에서 동작한다.

## 판매와 종료 순서

1. `SellAll()`은 플레이 화면이 아니거나 현재 게임이 없으면 중단한다.
2. 바구니가 비워지기 전에 `SellBasket.Count`를 지역 변수 `cardCount`에 보관한다. 장수가 0이면 정산을 호출하지 않는다.
3. `GameRunner.Settle()`은 Core에서 바구니를 정산하고 실제 지급액을 반환한다. `Changed` 알림으로 판매 목록과 금액 HUD도 갱신된다.
4. 지급액이 양수이고 여전히 플레이 화면이면 `Show(cardCount, amount)`를 호출한다. 엔딩 화면으로 전환된 경우에는 결과 박스를 띄우지 않는다.
5. `Show()`는 양수 장수와 금액을 확인하고 이전 자동 숨김 예약을 취소한다. 장수 문구와 `MoneyText.Format(amount)`를 적용한 뒤 박스를 켠다. 금액에는 Core가 적용한 판매 보너스도 포함된다.
6. `DOVirtual.DelayedCall()`은 표시 시간이 끝나면 `Hide()`를 호출한다. 게임 시간 배율과 관계없이 실행된다. `Hide()`는 예약을 정리하고 박스를 숨겨 다음 판매를 기다린다.

연속 클릭 시 첫 정산으로 Core 바구니가 비워져 추가 지급이나 새 결과 표시가 발생하지 않는다. 새 카드가 들어온 뒤 판매하면 `Show()`가 문구와 예약을 교체하므로 새 결과의 표시 시간이 확보된다. 화면 전환, 판 교체, 컴포넌트 비활성화 시에는 `Hide()`로 이전 결과를 정리한다.

## 확인

임시 판을 주입한 Play 모드에서 Core 정산과 결과 UI를 확인했다. 3장 합계 $0.30에 완성 보너스 10%를 적용한 $0.33이 실제 보유금 증가량과 결과 문구에 일치했다. 빈 바구니 재클릭, 연속 판매의 장수·금액 교체, 자동 숨김 시간 재시작, 로그인 화면 전환 시 숨김도 통과했다.

검증 중 네트워크 시작을 임시로 막았고, 종료 후 GameRunner 활성 상태를 복구해 씬을 저장했다. 실제 계정 저장은 검증하지 않았다. Unity 컴파일은 `completed`, 오류 배열은 비어 있고 lint 명령은 종료 코드 0이었다.

직접 확인할 때는 GameScene에서 Play를 시작하고 로그인한다. 팩을 개봉해 중복 카드를 판매 바구니에 모은 다음 오른쪽 아래 판매 버튼을 누른다. [Play 화면 캡처](../../../output/sale-result/preview.png)는 12장을 정산한 표시 예시다.
