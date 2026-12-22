using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

// 저장 줄 세우기 테스트
public class SaveQueueTests
{
    private List<string> _sent;
    private Queue<UniTaskCompletionSource<bool>> _replies;
    private SaveQueue _queue;

    [SetUp]
    public void SetUp()
    {
        // 보낸 저장을 적고 답은 테스트가 정하는 가짜 전송
        _sent = new List<string>();
        _replies = new Queue<UniTaskCompletionSource<bool>>();
        _queue = new SaveQueue(json =>
        {
            _sent.Add(json);
            var reply = new UniTaskCompletionSource<bool>();
            _replies.Enqueue(reply);
            return reply.Task;
        });
    }

    private void Save(params string[] jsons)
    {
        // 기다리지 않고 차례로 저장 요청
        foreach (var json in jsons)
        {
            _queue.SaveAsync(json).Forget();
        }
    }

    private void Reply(bool isSuccess)
    {
        // 가장 먼저 보낸 저장에 답하기
        _replies.Dequeue().TrySetResult(isSuccess);
    }

    [Test]
    public void 보내는_중에_들어온_저장은_바로_보내지_않는다()
    {
        // 실행: A를 보내는 중에 B
        Save("A", "B");

        // 확인: A만 보냄
        Assert.That(_sent, Is.EqualTo(new[] { "A" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void 보내는_중에_B와_C가_들어오면_끝난_뒤_C만_이어서_보낸다(bool isSuccess)
    {
        // 준비: A를 보내는 중에 B와 C
        Save("A", "B", "C");

        // 실행: A와 C가 차례로 끝남
        Reply(isSuccess);
        Reply(true);

        // 확인: B는 건너뜀
        Assert.That(_sent, Is.EqualTo(new[] { "A", "C" }));
    }

    [Test]
    public void 실패했고_밀린_저장이_없으면_다시_보내지_않고_실패를_알린다()
    {
        // 준비와 실행: A 실패
        Save("A");
        Reply(false);

        // 확인: 한 번만 보냈고 실패 상태
        Assert.That((_sent.Count, _queue.HasFailed, _queue.IsSending), Is.EqualTo((1, true, false)));
    }

    [Test]
    public void 실패한_뒤_다음_저장이_성공하면_실패_표시가_사라진다()
    {
        // 준비: A 실패
        Save("A");
        Reply(false);

        // 실행: B 성공
        Save("B");
        Reply(true);

        // 확인: 두 번 보냈고 실패 아님
        Assert.That((_sent.Count, _queue.HasFailed), Is.EqualTo((2, false)));
    }

    [Test]
    public void 보내다_취소되면_밀린_저장을_버리고_다음_저장을_받는다()
    {
        // 준비: A를 보내는 중에 B, 화면이 닫혀 A 취소
        Save("A", "B");
        _replies.Dequeue().TrySetCanceled();

        // 실행: 새 저장 C
        Save("C");

        // 확인: B 없이 C 전송
        Assert.That(_sent, Is.EqualTo(new[] { "A", "C" }));
    }
}
