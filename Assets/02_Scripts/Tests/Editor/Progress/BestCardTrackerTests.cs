using System;
using NUnit.Framework;

// 최고 카드 한 장과 등급 및 동률 획득 순서 검증
public class BestCardTrackerTests
{
    private static OpenedCard Card(string id, int grade = 5)
    {
        return new OpenedCard(new CardCandidate(id, true), grade, false);
    }

    [Test]
    public void 여러_시세_중_최고_한_장을_유지한다()
    {
        // 준비: 새 기록
        var tracker = new BestCardTracker();
        // 실행: 등급과 가격이 다른 네 장
        tracker.Record(Card("A", 5), 2m);
        tracker.Record(Card("B", 6), 9m);
        tracker.Record(Card("C", 7), 5m);
        tracker.Record(Card("D", 8), 7m);
        // 확인: 등급 순서가 아닌 가격 최고
        Assert.That((tracker.Best.Value.Card.Id, tracker.Best.Value.Grade, tracker.Best.Value.MarketPrice), Is.EqualTo(("B", 6, 9m)));
    }

    [Test]
    public void 등급_4의_높은_판매가는_후보가_아니다()
    {
        // 준비: 새 기록
        var tracker = new BestCardTracker();
        // 실행: 고정가 등급과 시세 등급
        tracker.Record(Card("A", 4), 100m);
        tracker.Record(Card("B", 5), 1m);
        // 확인: 시세 대상만 포함
        Assert.That(tracker.Best.Value.Card.Id, Is.EqualTo("B"));
    }

    [Test]
    public void 더_비싼_카드가_나오면_교체한다()
    {
        // 준비: 기존 최고 A
        var tracker = new BestCardTracker();
        tracker.Record(Card("A"), 5m);
        // 실행: 새 최고
        tracker.Record(Card("B"), 9m);
        // 확인: 교체
        Assert.That(tracker.Best.Value.Card.Id, Is.EqualTo("B"));
    }

    [Test]
    public void 동률은_먼저_뽑은_카드가_남는다()
    {
        // 준비: 새 기록
        var tracker = new BestCardTracker();
        // 실행: 같은 가격 네 장
        foreach (string id in new[] { "A", "B", "C", "D" })
        {
            tracker.Record(Card(id), 5m);
        }
        // 확인: 처음 카드 유지
        Assert.That(tracker.Best.Value.Card.Id, Is.EqualTo("A"));
    }

    [Test]
    public void 대상이_없으면_기록은_null이다()
    {
        // 준비: 새 기록
        var tracker = new BestCardTracker();
        // 실행 및 확인: 아직 카드 없음
        Assert.That(tracker.Best, Is.Null);
    }

    [Test]
    public void 대상이_한_장이면_그_카드이다()
    {
        // 준비: 새 기록
        var tracker = new BestCardTracker();
        // 실행: 한 장 획득
        tracker.Record(Card("A"), 1m);
        // 확인: 한 장 표시
        Assert.That(tracker.Best.Value.Card.Id, Is.EqualTo("A"));
    }

    [Test]
    public void 음수_가격은_기존_기록을_바꾸지_않는다()
    {
        // 준비: 유효한 기존 기록
        var tracker = new BestCardTracker();
        tracker.Record(Card("A"), 1m);
        // 실행: 잘못된 가격
        var error = Assert.Catch(() => tracker.Record(Card("B"), -1m));
        // 확인: 예외와 기록 유지
        Assert.That((error.GetType(), tracker.Best.Value.Card.Id), Is.EqualTo((typeof(ArgumentOutOfRangeException), "A")));
    }

    [Test]
    public void 기본_카드는_예외이다()
    {
        // 준비: 새 기록
        var tracker = new BestCardTracker();
        // 실행 및 확인: 카드 ID 검사
        Assert.Throws<ArgumentException>(() => tracker.Record(default, 1m));
    }

    [Test]
    public void 등급_9는_예외이다()
    {
        // 준비: 새 기록
        var tracker = new BestCardTracker();
        // 실행 및 확인: 등급 범위 검사
        Assert.Throws<ArgumentException>(() => tracker.Record(Card("A", 9), 1m));
    }

    [Test]
    public void 시세_0도_유효한_기록이다()
    {
        // 준비: 새 기록
        var tracker = new BestCardTracker();
        // 실행: 0원 시세
        tracker.Record(Card("A"), 0m);
        // 확인: 기록 존재
        Assert.That((tracker.Best.Value.Card.Id, tracker.Best.Value.MarketPrice), Is.EqualTo(("A", 0m)));
    }
}
