# 이슈 2. 결제와 구매 예약

- 기준: [issues.md](issues.md) 이슈 2
- 상태: 시나리오 승인
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Economy/EconomyPurchaseTests.cs

## 시그니처

Assets/02_Scripts/Core/InGame/Economy/Economy.cs

```csharp
public sealed class Economy
{
    public Economy(decimal startingMoney, IReadOnlyList<PackPrice> packPrices);
    public decimal Money { get; }
    public decimal TotalSales { get; }
    public IReadOnlyList<int> Reservations { get; }
    public bool IsUnlocked(int packIndex);
    public bool TryBuy(int packIndex);
    public bool TryTakeReservation(out int packIndex);
}
```

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| 생성자 | 음수 시작 자금, 0 이하 가격, 음수 해금액 | ArgumentOutOfRangeException |
| 생성자 | null 가격 목록 | ArgumentNullException |
| 생성자 | 빈 목록, 첫 팩 해금액이 null 아님 또는 이후 팩 해금액이 null | ArgumentException |
| IsUnlocked, TryBuy | 팩 인덱스가 목록 범위 밖 | ArgumentOutOfRangeException |
| TryBuy | 미해금 또는 잔액 부족 | false, 상태 유지 |
| TryTakeReservation | 예약 없음 | false, out은 -1, 상태 유지 |

팩 가격 목록은 생성 시 복사한다. Reservations는 외부에서 내부 대기열을 변경할 수 없는 사본이다. FIFO 출고는 개봉이 아니며 Game이 현재 팩 종료 후에만 호출한다.

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 정상 | 3.65에서 0.73 팩 구매 | 성공, Money 2.92, 예약 [0], 판매액 0 | AC-1 |
| 2 | 경계 | 0.73에서 0.73 구매 | 성공, 잔액 0 | AC-2 |
| 3 | 경계 | 0.72에서 0.73 구매 | false, 모든 상태 유지 | AC-2 |
| 4 | 정상 | 잔액 100, 판매액 0에서 해금액 9.13 팩 구매 | false, 금액·예약 유지 | AC-3 |
| 5 | 정상 | 해금된 0,1,0 구매 후 차례로 꺼냄 | 순서 0,1,0, 추가 차감 없음 | AC-4 |
| 6 | 경계 | 빈 예약 꺼냄 | false, out -1, 금액 유지 | AC-5 |
| 7 | 예외 | 시작 자금 -1 | ArgumentOutOfRangeException | 추가 |
| 8 | 예외 | 가격 목록 null | ArgumentNullException | 추가 |
| 9 | 예외 | 가격 목록 빈 배열 | ArgumentException | 추가 |
| 10 | 예외 | 팩 가격 0 | ArgumentOutOfRangeException | 추가 |
| 11 | 예외 | 첫 팩 해금액 존재 | ArgumentException | 추가 |
| 12 | 예외 | 둘째 팩 해금액 null | ArgumentException | 추가 |
| 13 | 예외 | 구매 인덱스 -1 | ArgumentOutOfRangeException | 추가 |
| 14 | 예외 | 조회 인덱스 Count | ArgumentOutOfRangeException | 추가 |
| 15 | 경계 | 생성 뒤 원본 가격 목록 변경 | 처음 가격으로 결제 | 추가 |
| 16 | 경계 | 노출한 예약 사본 변경 | 내부 FIFO 유지 | 추가 |

완료 조건 검증은 Claude 독립 검증 예정이다.

## ?먯쑉 猷⑦봽 寃곌낵

| ?④퀎 | 寃곌낵 | ?붿빟 |
| --- | --- | --- |
| ?쒕굹由ъ삤 | OK | ???쒖쓽 ?쒓렇?덉쿂? AC ??묒쑝濡??뺤젙 |
| RED | OK | ?좉퇋 16 媛??ㅽ뙣, 湲곗〈 197 媛??듦낵 |
| GREEN | OK | ?꾩껜 213 媛??듦낵, 구매 잔액 경계 제외 蹂?대줈 1 媛??ㅽ뙣 ??蹂듭썝 |
| 寃利?| ?湲?| Claude ?낅┰ 寃利??덉젙 |
| 由ы뙥??| OK | 怨좎튌 寃??놁쓬, 213 媛??듦낵 ?좎? |
| 而ㅻ컠 | OK | ???댁뒋??臾몄꽌쨌援ы쁽쨌?뚯뒪?몄? Unity ?앹꽦 meta ?④퍡 而ㅻ컠 |

吏곸젒 ?섑뻾??TDD 寃곌낵?대ŉ ?꾨즺 議곌굔 異⑹”???낅┰ ?먯젙? ?ы븿?섏? ?딅뒗??
