using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 일반 카드의 신규 등록과 중복 분류 검증
public class DexTests
{
    private static OpenedCard Card(string id = "A", int grade = 3)
    {
        return new OpenedCard(new CardCandidate(id, true), grade, false);
    }

    [Test]
    public void 신규_일반_카드는_등록되고_절반_보너스이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();

        // 실행: 신규 카드 수신
        decimal bonus = dex.Receive(0, Card(), 0.40m, 0.5m);

        // 확인: 등록과 보너스 및 바구니 상태
        Assert.That((dex.IsRegistered("A"), bonus, dex.SellBasket.Count), Is.EqualTo((true, 0.20m, 0)));
    }

    [Test]
    public void 두번째_일반_카드는_보너스_없이_바구니에_쌓인다()
    {
        // 준비: A 등록
        var dex = new Dex();
        dex.Receive(0, Card(), 0.40m, 0.5m);

        // 실행: 같은 카드 재수신
        decimal bonus = dex.Receive(0, Card(), 0.40m, 0.5m);

        // 확인: 중복 등록 방지와 바구니 카드
        Assert.That((bonus, dex.RegisteredIds.Count, dex.SellBasket.Count, dex.SellBasket[0].Card.Id), Is.EqualTo((0m, 1, 1, "A")));
    }

    [Test]
    public void 같은_중복_두장은_바구니에_누적된다()
    {
        // 준비: A 등록
        var dex = new Dex();
        dex.Receive(0, Card(), 0.40m, 0.5m);

        // 실행: 두 장 추가
        dex.Receive(0, Card(), 0.40m, 0.5m);
        dex.Receive(0, Card(), 0.40m, 0.5m);

        // 확인: 카드 ID와 개수
        Assert.That(dex.SellBasket.Select(card => card.Card.Id), Is.EqualTo(new[] { "A", "A" }));
    }

    [Test]
    public void 다른_팩에서_얻은_같은_ID도_중복이다()
    {
        // 준비: 팩 0에서 A 등록
        var dex = new Dex();
        dex.Receive(0, Card(), 0.40m, 0.5m);

        // 실행: 팩 1에서 A 수신
        decimal bonus = dex.Receive(1, Card(), 0.40m, 0.5m);

        // 확인: 전역 ID 기준 분류
        Assert.That((bonus, dex.SellBasket[0].Card.Id), Is.EqualTo((0m, "A")));
    }

    [Test]
    public void 비율_0이면_등록되고_보너스_0이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: 비율 0
        decimal bonus = dex.Receive(0, Card(), 0.40m, 0m);
        // 확인: 등록과 반환값
        Assert.That((dex.IsRegistered("A"), bonus), Is.EqualTo((true, 0m)));
    }

    [Test]
    public void 비율_1이면_전액_보너스이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: 비율 1
        decimal bonus = dex.Receive(0, Card(), 0.40m, 1m);
        // 확인: 카드 가치 전액
        Assert.That(bonus, Is.EqualTo(0.40m));
    }

    [Test]
    public void 가치_0이면_등록되고_보너스_0이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: 가치 0
        decimal bonus = dex.Receive(0, Card(), 0m, 0.5m);
        // 확인: 등록과 반환값
        Assert.That((dex.IsRegistered("A"), bonus), Is.EqualTo((true, 0m)));
    }

    [Test]
    public void 반센트_보너스는_정확히_반환한다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: 1센트의 절반
        decimal bonus = dex.Receive(0, Card(), 0.01m, 0.5m);
        // 확인: 기획 비율 그대로
        Assert.That(bonus, Is.EqualTo(0.005m));
    }

    [Test]
    public void 빈_ID_조회는_false이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: null과 빈 ID 조회
        var result = (dex.IsRegistered(null), dex.IsRegistered(""));
        // 확인: 미등록 결과
        Assert.That(result, Is.EqualTo((false, false)));
    }

    [Test]
    public void 음수_팩_인덱스는_상태를_바꾸지_않고_거부한다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행: 잘못된 인덱스 예외 수집
        var error = Assert.Catch(() => dex.Receive(-1, Card(), 0.40m, 0.5m));
        // 확인: 예외 타입과 상태 유지
        Assert.That((error.GetType(), dex.RegisteredIds.Count, dex.SellBasket.Count), Is.EqualTo((typeof(ArgumentOutOfRangeException), 0, 0)));
    }

    [Test]
    public void 음수_카드_가치는_예외이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행 및 확인: 음수 가치 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => dex.Receive(0, Card(), -1m, 0.5m));
    }

    [Test]
    public void 음수_비율은_예외이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행 및 확인: 음수 비율 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => dex.Receive(0, Card(), 1m, -0.01m));
    }

    [Test]
    public void 비율_1_초과는_예외이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행 및 확인: 비율 상한 검사
        Assert.Throws<ArgumentOutOfRangeException>(() => dex.Receive(0, Card(), 1m, 1.01m));
    }

    [Test]
    public void 기본_카드_구조체는_예외이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행 및 확인: ID 없는 기본값 거부
        Assert.Throws<ArgumentException>(() => dex.Receive(0, default, 1m, 0.5m));
    }

    [Test]
    public void 등급_9는_예외이다()
    {
        // 준비: 빈 도감
        var dex = new Dex();
        // 실행 및 확인: 등급 범위 검사
        Assert.Throws<ArgumentException>(() => dex.Receive(0, Card(grade: 9), 1m, 0.5m));
    }

    [Test]
    public void 공개_ID_목록은_내부_등록을_바꾸지_못한다()
    {
        // 준비: A 등록 후 공개 목록 참조
        var dex = new Dex();
        dex.Receive(0, Card(), 1m, 0.5m);

        // 실행: 수정 가능한 사본이면 변경 시도
        if (dex.RegisteredIds is ICollection<string> ids && !ids.IsReadOnly)
        {
            ids.Clear();
        }

        // 확인: 내부 A 유지
        Assert.That(dex.IsRegistered("A"), Is.True);
    }

    [Test]
    public void 공개_바구니는_읽기_전용이다()
    {
        // 준비: 중복 A
        var dex = new Dex();
        dex.Receive(0, Card(), 1m, 0.5m);
        dex.Receive(0, Card(), 1m, 0.5m);
        // 실행: 공개 목록의 수정 가능성 조회
        bool writable = dex.SellBasket is ICollection<OpenedCard> basket && !basket.IsReadOnly;
        // 확인: 바구니 직접 수정 차단
        Assert.That(writable, Is.False);
    }
}
