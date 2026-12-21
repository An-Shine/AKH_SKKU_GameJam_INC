# 이슈 3. 바구니 정산

- 기준: [issues.md](issues.md) 이슈 3
- 상태: 시나리오 승인
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Economy/EconomySettleTests.cs

## 시그니처

Assets/02_Scripts/Core/InGame/Economy/Economy.cs에 추가한다.

```csharp
public void AddRegistrationBonus(decimal bonus);
public decimal Settle(Dex dex, IReadOnlyDictionary<string, decimal> cardValues,
    IReadOnlyList<PackCardList> packCards, decimal completionBonusPerPack);
```

Assets/02_Scripts/Core/InGame/Dex/Dex.cs에 추가한다. 기존 시그니처는 변경하지 않는다.

```csharp
public void ClearSellBasket();
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| AddRegistrationBonus | 음수 | ArgumentOutOfRangeException |
| Settle | dex, cardValues, packCards가 null | ArgumentNullException |
| Settle | 팩 수가 가격표와 다름, null 팩 항목, 바구니 카드 가격 누락 | ArgumentException |
| Settle | 음수 완성 보너스 또는 바구니 카드 가격 | ArgumentOutOfRangeException |
| Settle | 금액 계산이 decimal 범위 초과 | OverflowException |

실패 시 보유금·판매액·바구니는 유지한다. 빈 바구니는 지급액 0이다. ClearSellBasket은 등록·대기 히트·보관 수를 변경하지 않는다. 완성 판정은 Dex.IsPackComplete에 위임하며 유효한 수록 목록을 받는다.

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 정상 | 1달러 보유, 바구니 A 0.4+B 1, 미완성 팩 정산 | 지급1.4, 보유2.4, 판매1.4, 바구니0 | AC-1 |
| 2 | 정상 | 10달러 바구니, 완성2팩, 비율0.1 | 지급12, 보유금과 판매액 각각12 증가 | AC-2 |
| 3 | 정상 | 10달러 바구니, 완성5팩, 비율0.1 | 지급15 | AC-3 |
| 4 | 경계 | A0.03+B0.02, 완성1팩, 비율0.1 | 최종0.055를 올린0.06 | AC-4 |
| 5 | 정상 | 보유1, 판매0에 등록 보너스0.2 | 보유1.2, 판매0 | AC-5 |
| 6 | 경계 | 한 번 정산 후 다시 정산 | 지급0, 돈과 판매액 유지 | AC-6 |
| 7 | 정상 | 바구니9.13 정산, 다음팩 해금9.13 | 해금 및 다음팩 구매 성공 | AC-7 |
| 8 | 예외 | 바구니 카드의 가격 누락 | ArgumentException, 돈·판매액·바구니 유지 | 추가 |
| 9 | 예외 | 바구니 카드의 가격 음수 | ArgumentOutOfRangeException, 상태 유지 | 추가 |
| 10 | 예외 | null Dex | ArgumentNullException | 추가 |
| 11 | 예외 | null 가격 사전 | ArgumentNullException | 추가 |
| 12 | 예외 | null 팩 목록 | ArgumentNullException | 추가 |
| 13 | 예외 | 가격표1개, 수록목록0개 | ArgumentException | 추가 |
| 14 | 예외 | 완성 보너스 -0.1 | ArgumentOutOfRangeException | 추가 |
| 15 | 예외 | 등록 보너스 -0.1 | ArgumentOutOfRangeException | 추가 |
| 16 | 예외 | 보유금 decimal.MaxValue에 정산1 | OverflowException, 모든 상태 유지 | 추가 |
| 17 | 정상 | 바구니 A와 선택 대기 H 상태에서 정산 | 바구니만 비우고 A·H 등록과 대기 유지 | 추가 |
| 18 | 경계 | 0.03 바구니, 완성1팩, 보너스0.5 | 0.045를 0.05로 올림, ToEven과 구별 | 추가, GREEN 이후 보강 시 이미 동작 |

완료 조건 검증은 Claude 독립 검증 예정이다.

## ?먯쑉 猷⑦봽 寃곌낵

| ?④퀎 | 寃곌낵 | ?붿빟 |
| --- | --- | --- |
| ?쒕굹由ъ삤 | OK | ???쒖쓽 ?쒓렇?덉쿂? AC ??묒쑝濡??뺤젙 |
| RED | OK | ?좉퇋 17 媛??ㅽ뙣, 湲곗〈 213 媛??듦낵 |
| GREEN | OK | ?꾩껜 230 媛??듦낵, AwayFromZero를 ToEven으로 변경 蹂?대줈 1 媛??ㅽ뙣 ??蹂듭썝 |
| 寃利?| ?湲?| Claude ?낅┰ 寃利??덉젙 |
| 由ы뙥??| OK | 怨좎튌 寃??놁쓬, 230 媛??듦낵 ?좎? |
| 而ㅻ컠 | OK | ???댁뒋??臾몄꽌쨌援ы쁽쨌?뚯뒪?몄? Unity ?앹꽦 meta ?④퍡 而ㅻ컠 |

吏곸젒 ?섑뻾??TDD 寃곌낵?대ŉ ?꾨즺 議곌굔 異⑹”???낅┰ ?먯젙? ?ы븿?섏? ?딅뒗??

GREEN 이후 반올림 경계 시나리오 1개를 보강했다. 구현은 이미 동작했고 ToEven 변이에서 새 경계 테스트가 실패함을 확인한 뒤 원래 정책으로 복원했다.
