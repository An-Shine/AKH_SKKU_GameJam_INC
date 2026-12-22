using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

// 401 뒤 한 번만 갱신하고 다시 보내는지 테스트
public class AuthRetryTests
{
    [TestCase(new long[] { 401, 401 }, true, 401, 2, 1)]
    [TestCase(new long[] { 401, 200 }, true, 200, 2, 1)]
    [TestCase(new long[] { 401 }, false, 401, 1, 1)]
    [TestCase(new long[] { 200 }, true, 200, 1, 0)]
    [TestCase(new long[] { 500 }, true, 500, 1, 0)]
    [TestCase(new long[] { 0 }, true, 0, 1, 0)]
    public void 거부된_요청만_한_번_갱신하고_다시_보낸다(long[] statuses, bool canRefresh, long expectedStatus, int expectedSends, int expectedRefreshes)
    {
        // 준비: 정한 순서로 답하는 가짜 서버
        var replies = new Queue<long>(statuses);
        var sends = 0;
        var refreshes = 0;

        // 실행: 요청
        var response = AuthRetry.SendAsync(() =>
        {
            sends++;
            return UniTask.FromResult(new WebResponse(replies.Dequeue(), null));
        }, () =>
        {
            refreshes++;
            return UniTask.FromResult(canRefresh);
        }).GetAwaiter().GetResult();

        // 확인: 마지막 상태와 보낸 횟수 및 갱신 횟수
        Assert.That((response.Status, sends, refreshes), Is.EqualTo((expectedStatus, expectedSends, expectedRefreshes)));
    }
}
