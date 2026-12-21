# 이슈 1. 판매액으로 팩 해금

- 기준: [issues.md](issues.md) 이슈 1
- 상태: 시나리오 승인
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Economy/PackUnlockTests.cs

## 시그니처

Assets/02_Scripts/Core/InGame/Economy/PackUnlock.cs

```csharp
public static class PackUnlock
{
    public static bool IsUnlocked(PackPrice pack, decimal totalSales);
}
```

### 실패하는 경우

누적 판매액 또는 null이 아닌 해금 금액이 음수면 ArgumentOutOfRangeException이다. 상태 없는 순수 판정이다.

## 테스트 시나리오와 완료 조건 대조

| # | 종류 | 준비와 실행 | 기대 | AC |
| --- | --- | --- | --- | --- |
| 1 | 정상 | 해금 null, 판매액 0 | true | AC-1 |
| 2 | 경계 | 해금 9.13, 판매액 9.12 | false | AC-2 |
| 3 | 경계 | 해금 9.13, 판매액 9.13 | true | AC-3 |
| 4 | 정상 | 해금 9.13, 판매액 10 | true | AC-3 |
| 5 | 정상 | PackPricing.UnlockCost(0.73, 12.5), 판매액 9.13 | true | AC-4 |
| 6 | 예외 | 음수 판매액 | ArgumentOutOfRangeException | 추가 |
| 7 | 예외 | 음수 해금 금액 | ArgumentOutOfRangeException | 추가 |

자율 실행 요청으로 시그니처·시나리오를 확정했다. 완료 조건 검증은 Claude 독립 검증 예정이다.

## ?먯쑉 猷⑦봽 寃곌낵

| ?④퀎 | 寃곌낵 | ?붿빟 |
| --- | --- | --- |
| ?쒕굹由ъ삤 | OK | ???쒖쓽 ?쒓렇?덉쿂? AC ??묒쑝濡??뺤젙 |
| RED | OK | ?좉퇋 7 媛??ㅽ뙣, 湲곗〈 190 媛??듦낵 |
| GREEN | OK | ?꾩껜 197 媛??듦낵, 해금 경계 비교 제외 蹂?대줈 2 媛??ㅽ뙣 ??蹂듭썝 |
| 寃利?| ?湲?| Claude ?낅┰ 寃利??덉젙 |
| 由ы뙥??| OK | 怨좎튌 寃??놁쓬, 197 媛??듦낵 ?좎? |
| 而ㅻ컠 | OK | ???댁뒋??臾몄꽌쨌援ы쁽쨌?뚯뒪?몄? Unity ?앹꽦 meta ?④퍡 而ㅻ컠 |

吏곸젒 ?섑뻾??TDD 寃곌낵?대ŉ ?꾨즺 議곌굔 異⑹”???낅┰ ?먯젙? ?ы븿?섏? ?딅뒗??
