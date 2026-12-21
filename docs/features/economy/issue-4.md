# 이슈 4. 파산 방지

- 기준: [issues.md](issues.md) 이슈 4
- 상태: 시나리오 승인
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Economy/BankruptcyTests.cs

## 시그니처

Assets/02_Scripts/Core/InGame/Economy/Economy.cs에 추가한다.

```csharp
public bool TryGrantFreePack(int basketCount, bool isBusy);
```

첫 팩 인덱스 0을 무료 예약한다. isBusy는 현재 팩의 분류 또는 히트 선택 중임을 나타내며 Game이 실제 상태를 전달한다. 금액과 판매액은 바꾸지 않는다.

### 실패하는 경우

음수 basketCount는 ArgumentOutOfRangeException이다. 유휴가 아니거나, 잔액이 레어 가격 이상이거나, 바구니·예약이 있으면 false이며 상태는 유지한다.

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 정상 | 가격0.73, 잔액0.72, 바구니0, 유휴, 예약0 | true, 예약[0], 잔액0.72, 판매액0 | AC-1 |
| 2 | 경계 | 무료 지급 직후 다시 검사 | false, 예약1개 유지 | AC-2 |
| 3 | 경계 | 잔액0.73 | false | AC-3 |
| 4 | 정상 | 잔액1 | false | AC-3 |
| 5 | 정상 | 잔액0, 바구니1 | false, 상태 유지 | AC-4 |
| 6 | 정상 | 잔액0, 유료 예약1개 | false, 기존 예약 유지 | AC-4 |
| 7 | 정상 | 잔액0, 현재 팩 처리 중 | false, 상태 유지 | AC-4 |
| 8 | 예외 | 바구니 수 -1 | ArgumentOutOfRangeException | 추가 |

완료 조건 검증은 Claude 독립 검증 예정이다.

## ?먯쑉 猷⑦봽 寃곌낵

| ?④퀎 | 寃곌낵 | ?붿빟 |
| --- | --- | --- |
| ?쒕굹由ъ삤 | OK | ???쒖쓽 ?쒓렇?덉쿂? AC ??묒쑝濡??뺤젙 |
| RED | OK | ?좉퇋 8 媛??ㅽ뙣, 湲곗〈 231 媛??듦낵 |
| GREEN | OK | ?꾩껜 239 媛??듦낵, 유휴 상태 검사 제거 蹂?대줈 1 媛??ㅽ뙣 ??蹂듭썝 |
| 寃利?| ?湲?| Claude ?낅┰ 寃利??덉젙 |
| 由ы뙥??| OK | 怨좎튌 寃??놁쓬, 239 媛??듦낵 ?좎? |
| 而ㅻ컠 | OK | ???댁뒋??臾몄꽌쨌援ы쁽쨌?뚯뒪?몄? Unity ?앹꽦 meta ?④퍡 而ㅻ컠 |

吏곸젒 ?섑뻾??TDD 寃곌낵?대ŉ ?꾨즺 議곌굔 異⑹”???낅┰ ?먯젙? ?ы븿?섏? ?딅뒗??
