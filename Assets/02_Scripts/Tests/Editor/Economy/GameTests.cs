using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 핵심 루프 조립의 진행 순서와 등록·판매 선택 및 경제 연결 검증
public class GameTests
{
    private sealed class RollRandom : IRandomSource
    {
        public int HitRoll { get; set; } = 9999;
        public bool Throw { get; set; }

        public int Next(int exclusiveMax)
        {
            if (Throw)
            {
                throw new InvalidOperationException("난수 실패");
            }
            return exclusiveMax == PackOpener.HitRollResolution ? HitRoll : 0;
        }
    }

    private static PackCardList Cards(bool unique = false)
    {
        // 테스트 수록 목록 준비
        var pool = new Dictionary<int, IReadOnlyList<CardCandidate>>();
        foreach (int grade in unique ? Enumerable.Range(1, 6) : new[] { 1, 5 })
        {
            pool[grade] = new[] { new CardCandidate(unique ? "C" + grade : grade == 1 ? "A" : "H", true) };
        }
        return PackCardList.Draw(new PackSpec(pool.ToDictionary(pair => pair.Key, _ => 1)), pool, new RollRandom());
    }

    private static Game Create(RollRandom random = null, decimal money = 10m, bool unique = false)
    {
        // 가격과 수록 구성을 같게 한 두 팩
        var cards = Cards(unique);
        var slots = unique ? new PackSlots(new[] { 1, 2, 3, 4 }, 5, 6, 0m) : new PackSlots(new[] { 1, 1, 1, 1 }, 1, 5, 0.03m);
        var packs = new[] { new GamePack(slots, cards, new PackPrice(1m, null)), new GamePack(slots, cards, new PackPrice(1m, 0m)) };
        var values = unique ? Enumerable.Range(1, 6).ToDictionary(grade => "C" + grade, _ => 0m) : new Dictionary<string, decimal> { ["A"] = 1m, ["H"] = 10m };
        return new Game(packs, values, money, 0.5m, 0.1m, 1, random ?? new RollRandom());
    }

    private static void ProcessFive(Game game)
    {
        // 한 팩의 다섯 장을 표시 완료한 입력
        for (int index = 0; index < 5; index++)
        {
            game.ProcessNext();
        }
    }

    private static PassiveIncomeSpec IncomeSpec(bool withTiers = false)
    {
        // 실제 등록 종류 수 전달을 확인하는 테스트 기획 표
        return new PassiveIncomeSpec(10m, 1m, withTiers
            ? new[] { new PassiveIncomeTier(1, 0.5m), new PassiveIncomeTier(2, 0.5m) }
            : Array.Empty<PassiveIncomeTier>());
    }

    [Test]
    public void 구매한_팩은_한번만_결제하고_5장을_준비한다()
    {
        // 준비: 새 게임과 구매
        var game = Create();
        game.TryBuy(0);
        // 실행: 개봉과 중복 개봉
        bool started = game.TryStartNextPack();
        bool again = game.TryStartNextPack();
        // 확인: 한 번만 시작
        Assert.That((started, again, game.Money, game.ActiveCards.Count, game.ActivePackIndex, game.Reservations.Count, game.TutorialHitUsed), Is.EqualTo((true, false, 9m, 5, (int?)0, 0, false)));
    }

    [Test]
    public void 일반_카드는_순차_등록하고_중복은_바구니에_쌓인다()
    {
        // 준비: 일반 A 다섯 장
        var game = Create();
        game.TryBuy(0);
        game.TryStartNextPack();
        // 실행: 다섯 장 분류와 추가 입력
        ProcessFive(game);
        bool extra = game.ProcessNext();
        // 확인: 한 번 보너스와 중복 네 장
        Assert.That((game.Money, game.TotalSales, game.Dex.RegisteredIds.Count, game.Dex.SellBasket.Count, game.IsBusy, extra), Is.EqualTo((9.5m, 0m, 1, 4, false, false)));
    }

    [Test]
    public void 다섯_장을_모두_처리해야_다음_예약을_열_수_있다()
    {
        // 준비: 히트 팩의 네 장까지 처리하고 다음 팩 예약
        var game = Create(new RollRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryBuy(1);
        game.TryStartNextPack();
        for (int index = 0; index < 4; index++)
        {
            game.ProcessNext();
        }
        // 실행: 히트를 고르기 전과 판 뒤의 개봉
        var waiting = (game.IsBusy, game.TryStartNextPack(), game.Reservations.Count);
        bool sold = game.TryProcessNextCard(false);
        bool started = game.TryStartNextPack();
        // 확인: 선택 전후 진행 차이
        Assert.That((waiting, sold, started, game.ActivePackIndex, game.Reservations.Count), Is.EqualTo(((true, false, 1), true, true, (int?)1, 0)));
    }

    [Test]
    public void 등록할_수_있는_카드도_팔_수_있다()
    {
        // 준비: 처음 나온 A
        var game = Create();
        game.TryBuy(0);
        game.TryStartNextPack();
        bool canRegister = game.CanRegisterNextCard;
        // 실행: 등록하지 않고 판매
        bool sold = game.TryProcessNextCard(false);
        // 확인: 보너스와 등록 없이 바구니에만 추가
        Assert.That((canRegister, sold, game.Money, game.Dex.IsRegistered("A"), game.Dex.SellBasket.Count), Is.EqualTo((true, true, 9m, false, 1)));
    }

    [Test]
    public void 이미_등록한_카드를_등록하려_하면_상태를_바꾸지_않는다()
    {
        // 준비: A 등록 뒤 또 나온 A
        var game = Create();
        game.TryBuy(0);
        game.TryStartNextPack();
        game.TryProcessNextCard(true);
        // 실행: 다시 등록
        bool again = game.TryProcessNextCard(true);
        // 확인: 같은 카드에서 멈춤
        Assert.That((game.CanRegisterNextCard, again, game.NextCardIndex, game.Money, game.Dex.SellBasket.Count), Is.EqualTo((false, false, 1, 9.5m, 0)));
    }

    [Test]
    public void 히트를_등록하면_보너스를_받고_팔면_바구니에_들어간다()
    {
        // 준비: 네 장을 판 히트 팩 두 판
        var games = new[] { true, false }.Select(register =>
        {
            var game = Create(new RollRandom { HitRoll = 0 });
            game.TryBuy(0);
            game.TryStartNextPack();
            for (int index = 0; index < 4; index++)
            {
                game.TryProcessNextCard(false);
            }
            // 실행: 히트 등록 또는 판매
            game.TryProcessNextCard(register);
            return (game.Money, game.Dex.IsRegistered("H"), game.Dex.SellBasket.Count, game.IsBusy);
        });
        // 확인: 등록은 $10의 50% 보너스, 판매는 바구니 한 장 추가
        Assert.That(games, Is.EqualTo(new[] { (14m, true, 4, false), (9m, false, 5, false) }));
    }

    [Test]
    public void 에픽_첫_개봉만_히트_확정이다()
    {
        // 준비: 미스 난수와 에픽
        var game = Create();
        game.TryBuy(1);
        game.TryStartNextPack();
        bool firstHit = game.ActiveCards[4].IsHit;
        ProcessFive(game);
        // 실행: 에픽 재개봉
        game.TryBuy(1);
        game.TryStartNextPack();
        // 확인: 플래그와 단 한 번 확정
        Assert.That((firstHit, game.TutorialHitUsed, game.ActiveCards[4].IsHit), Is.EqualTo((true, true, false)));
    }

    [Test]
    public void Game_정산에도_완성_보너스가_적용된다()
    {
        // 준비: 두 팩 공통 A와 H 등록
        var game = Create(new RollRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryStartNextPack();
        ProcessFive(game);
        // 실행: 일반 중복 3장 정산
        decimal amount = game.Settle();
        // 확인: 20퍼센트 가산
        Assert.That((amount, game.Money, game.TotalSales, game.Dex.SellBasket.Count), Is.EqualTo((3.6m, 18.1m, 3.6m, 0)));
    }

    [Test]
    public void 시작_전_분류는_상태를_바꾸지_않는다()
    {
        // 준비: 빈 테이블
        var game = Create();
        // 실행: 분류 시도
        bool processed = game.ProcessNext();
        // 확인: 초기 상태 유지
        Assert.That((processed, game.Money, game.Dex.RegisteredIds.Count, game.NextCardIndex), Is.EqualTo((false, 10m, 0, 0)));
    }

    [TestCase(0, false)]
    [TestCase(15, false)]
    [TestCase(16, true)]
    public void 바구니가_16장부터_자동_판매_대상이다(int count, bool expected)
    {
        // 준비: count장이 든 바구니
        var game = Create();
        FillBasket(game, count);
        // 확인: 상한 15장을 넘었는지 여부
        Assert.That(game.IsBasketOverLimit, Is.EqualTo(expected));
    }

    [Test]
    public void 상한을_넘긴_바구니를_정산하면_16장을_모두_팔고_다시_비어_있다()
    {
        // 준비: $1 카드 16장
        var game = Create();
        FillBasket(game, 16);
        // 실행: 정산
        decimal amount = game.Settle();
        // 확인: 전체 판매와 빈 바구니
        Assert.That((amount, game.Dex.SellBasket.Count, game.IsBasketOverLimit), Is.EqualTo((16m, 0, false)));
    }

    private static void FillBasket(Game game, int count)
    {
        // 1등급 카드를 바구니에 count장 추가
        for (int i = 0; i < count; i++)
        {
            game.Dex.AddToSellBasket(new OpenedCard(new CardCandidate("A", true), 1, false));
        }
    }

    [Test]
    public void 예약_없이_개봉은_false이다()
    {
        // 준비: 예약 없는 게임
        var game = Create();
        // 실행: 개봉 시도
        bool started = game.TryStartNextPack();
        // 확인: 준비 상태 유지
        Assert.That((started, game.IsBusy, game.ActiveCards.Count, game.Money), Is.EqualTo((false, false, 0, 10m)));
    }

    [Test]
    public void 개봉_난수_실패는_결제된_예약을_잃지_않는다()
    {
        // 준비: 예외 난수와 예약
        var game = Create(new RollRandom { Throw = true });
        game.TryBuy(1);
        // 실행: 개봉 실패 수집
        var error = Assert.Catch(() => game.TryStartNextPack());
        // 확인: 예약과 플래그 유지
        Assert.That((error.GetType(), game.Money, game.Reservations.Count, game.Reservations[0], game.IsBusy, game.TutorialHitUsed), Is.EqualTo((typeof(InvalidOperationException), 9m, 1, 1, false, false)));
    }

    [Test]
    public void null_게임_팩_목록은_예외이다()
    {
        // 준비: 팩 없음
        // 실행 및 확인: 입력 거부
        Assert.Throws<ArgumentNullException>(() => new Game(null, new Dictionary<string, decimal>(), 1m, 0.5m, 0.1m, 0, new RollRandom()));
    }

    [Test]
    public void 수록_카드_가격이_누락되면_예외이다()
    {
        // 준비: H 가격 없음
        var pack = new GamePack(new PackSlots(new[] { 1, 1, 1, 1 }, 1, 5, 0m), Cards(), new PackPrice(1m, null));
        // 실행 및 확인: 시작 전 가격 검사
        Assert.Throws<ArgumentException>(() => new Game(new[] { pack }, new Dictionary<string, decimal> { ["A"] = 1m }, 1m, 0.5m, 0.1m, 0, new RollRandom()));
    }

    [Test]
    public void null_게임_난수는_예외이다()
    {
        // 준비: 유효한 팩
        var pack = new GamePack(new PackSlots(new[] { 1, 1, 1, 1 }, 1, 5, 0m), Cards(), new PackPrice(1m, null));
        // 실행 및 확인: 난수 없음 거부
        Assert.Throws<ArgumentNullException>(() => new Game(new[] { pack }, new Dictionary<string, decimal> { ["A"] = 1m, ["H"] = 10m }, 1m, 0.5m, 0.1m, 0, null));
    }

    [Test]
    public void 음수_게임_등록_비율은_예외이다()
    {
        // 준비: 유효한 팩
        var pack = new GamePack(new PackSlots(new[] { 1, 1, 1, 1 }, 1, 5, 0m), Cards(), new PackPrice(1m, null));
        // 실행 및 확인: 설정 범위 검사
        Assert.Throws<ArgumentOutOfRangeException>(() => new Game(new[] { pack }, new Dictionary<string, decimal> { ["A"] = 1m, ["H"] = 10m }, 1m, -0.1m, 0.1m, 0, new RollRandom()));
    }

    [Test]
    public void 여러_팩의_바구니는_수동_정산까지_누적된다()
    {
        // 준비: 레어 예약 두 개
        var game = Create();
        game.TryBuy(0);
        game.TryBuy(0);
        game.TryStartNextPack();
        ProcessFive(game);
        game.TryStartNextPack();
        ProcessFive(game);
        var before = (game.Dex.SellBasket.Count, game.TotalSales);
        // 실행: 한 번에 정산
        decimal amount = game.Settle();
        // 확인: 9장 누적 판매
        Assert.That((before, amount, game.Money, game.TotalSales), Is.EqualTo(((9, 0m), 9m, 17.5m, 9m)));
    }

    [Test]
    public void 등록_보너스_범위_초과는_도감과_진행도_유지한다()
    {
        // 준비: 보너스를 더할 수 없는 잔액
        var pack = new GamePack(new PackSlots(new[] { 1, 1, 1, 1 }, 1, 5, 0m), Cards(), new PackPrice(1m, null));
        var game = new Game(new[] { pack }, new Dictionary<string, decimal> { ["A"] = decimal.MaxValue, ["H"] = 1m }, decimal.MaxValue, 0.5m, 0.1m, 0, new RollRandom());
        game.TryBuy(0);
        game.TryStartNextPack();
        // 실행: 잔액 범위를 넘기는 등록 보너스
        var error = Assert.Catch(() => game.ProcessNext());
        // 확인: 반쪽 등록 없이 재시도할 수 있는 상태
        Assert.That((error.GetType(), game.Dex.IsRegistered("A"), game.NextCardIndex, game.Money, game.Dex.SellBasket.Count), Is.EqualTo((typeof(OverflowException), false, 0, decimal.MaxValue - 1m, 0)));
    }

    [Test]
    public void 유휴_자동_수익은_판매액과_해금을_진행하지_않는다()
    {
        // 준비: 충분한 돈과 잠긴 다음 팩
        var slots = new PackSlots(new[] { 1, 1, 1, 1 }, 1, 5, 0.03m);
        var cards = Cards();
        var packs = new[] { new GamePack(slots, cards, new PackPrice(1m, null)), new GamePack(slots, cards, new PackPrice(2m, 9.13m)) };
        var game = new Game(packs, new Dictionary<string, decimal> { ["A"] = 1m, ["H"] = 10m }, 10m, 0.5m, 0.1m, 1, new RollRandom());
        // 실행: 열 간격의 자동 수익
        decimal paid = game.Tick(100m, IncomeSpec());
        // 확인: 돈만 증가하고 실제 판매 해금은 잠김
        Assert.That((paid, game.Money, game.TotalSales, game.IsUnlocked(1), game.Reservations.Count, game.IsBusy), Is.EqualTo((10m, 20m, 0m, false, 0, false)));
    }

    [Test]
    public void 개봉_중_자동_수익도_팩_진행과_예약을_바꾸지_않는다()
    {
        // 준비: 현재 팩과 다음 예약
        var game = Create();
        game.TryBuy(0);
        game.TryBuy(0);
        game.TryStartNextPack();
        // 실행: 개봉 중 시간 전달
        decimal paid = game.Tick(10m, IncomeSpec());
        // 확인: 금액 외 진행 상태 유지
        Assert.That((paid, game.Money, game.TotalSales, game.ActivePackIndex, game.NextCardIndex, game.Reservations.Count, game.ActiveCards.Count), Is.EqualTo((1m, 9m, 0m, (int?)0, 0, 1, 5)));
    }

    [Test]
    public void 등록한_히트도_등록_종류_수에_포함한다()
    {
        // 준비: 일반 A와 히트 H 등록
        var game = Create(new RollRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryStartNextPack();
        ProcessFive(game);
        // 실행: 구간 수익
        decimal paid = game.Tick(10m, IncomeSpec(true));
        // 확인: 두 종류 구간 반영
        Assert.That((paid, game.Money, game.Dex.RegisteredIds.Count), Is.EqualTo((2m, 16.5m, 2)));
    }

    [Test]
    public void 중복_일반_카드는_자동_수익_문턱을_추가로_올리지_않는다()
    {
        // 준비: 같은 A 세 장 분류
        var game = Create();
        game.TryBuy(0);
        game.TryStartNextPack();
        game.ProcessNext();
        game.ProcessNext();
        game.ProcessNext();
        // 실행: 현재 등록 종류 수로 지급
        decimal paid = game.Tick(10m, IncomeSpec(true));
        // 확인: 한 종류 구간만 반영
        Assert.That((paid, game.Money, game.Dex.RegisteredIds.Count, game.Dex.SellBasket.Count, game.NextCardIndex), Is.EqualTo((1.5m, 11m, 1, 2, 3)));
    }

    [Test]
    public void Game_시간도_간격_미만을_이월한다()
    {
        // 준비: 새 게임
        var game = Create();
        var spec = IncomeSpec();
        // 실행: 간격을 나눈 두 입력
        decimal first = game.Tick(7m, spec);
        decimal remainder = game.IncomeRemainderSeconds;
        decimal second = game.Tick(3m, spec);
        // 확인: 이월과 한 번 지급
        Assert.That((first, remainder, second, game.IncomeRemainderSeconds, game.Money, game.TotalSales), Is.EqualTo((0m, 7m, 1m, 0m, 11m, 0m)));
    }

    [Test]
    public void Game_음수_시간도_상태를_유지하고_거부한다()
    {
        // 준비: 7초 이월
        var game = Create();
        var spec = IncomeSpec();
        game.Tick(7m, spec);
        // 실행: 음수 시간
        var error = Assert.Catch(() => game.Tick(-1m, spec));
        // 확인: 원래 시간과 금액 유지
        Assert.That((error.GetType(), game.Money, game.TotalSales, game.IncomeRemainderSeconds), Is.EqualTo((typeof(ArgumentOutOfRangeException), 10m, 0m, 7m)));
    }

    [Test]
    public void 카드_가격은_이번_판_가격이다()
    {
        // 준비: A는 $1, H는 $10인 판
        var game = Create();
        // 실행: 두 카드 가격 조회
        var values = (game.CardValue("A"), game.CardValue("H"));
        // 확인: 판에 넣은 가격
        Assert.That(values, Is.EqualTo((1m, 10m)));
    }

    [TestCase(null)]
    [TestCase("없는 카드")]
    public void 수록하지_않은_카드의_가격은_예외이다(string cardId)
    {
        // 준비: 새 게임
        var game = Create();
        // 실행과 확인: 없는 카드 거부
        Assert.Throws<ArgumentException>(() => game.CardValue(cardId));
    }

    [Test]
    public void 빈_바구니의_합계는_0이다()
    {
        // 준비: 새 게임
        var game = Create();
        // 실행과 확인: 팔 카드 없음
        Assert.That(game.SellBasketAmount, Is.EqualTo(0m));
    }

    [Test]
    public void 바구니_합계와_보너스_비율은_팔지_않고_알려_준다()
    {
        // 준비: 모든 팩을 완성하고 $1.05짜리 중복 카드 한 장이 든 바구니 (보너스 2팩 20%)
        var card = new CardCandidate("A", true);
        var cards = PackCardList.Restore(new Dictionary<int, IReadOnlyList<CardCandidate>> { [1] = new[] { card } });
        var slots = new PackSlots(new[] { 1, 1, 1, 1 }, 1, 1, 0m);
        var packs = new[] { new GamePack(slots, cards, new PackPrice(1m, null)), new GamePack(slots, cards, new PackPrice(1m, 0m)) };
        var game = new Game(packs, new Dictionary<string, decimal> { ["A"] = 1.05m }, 10m, 0m, 0.1m, 1, new RollRandom());
        game.TryBuy(0);
        game.TryStartNextPack();
        game.ProcessNext();
        game.ProcessNext();
        // 실행: 합계 조회 뒤 정산
        decimal amount = game.SellBasketAmount;
        decimal rate = game.CompletionBonusRate;
        var before = (game.Dex.SellBasket.Count, game.Money, game.TotalSales);
        decimal settled = game.Settle();
        // 확인: 조회는 상태를 바꾸지 않고, 합계에 보너스를 더하면 정산액
        Assert.That((amount, rate, before, settled), Is.EqualTo((1.05m, 0.2m, (1, 9m, 0m), 1.26m)));
    }

    [Test]
    public void 완성한_팩이_없으면_보너스_비율은_0이다()
    {
        // 준비: 새 게임
        var game = Create();
        // 실행과 확인: 완성한 팩 없음
        Assert.That(game.CompletionBonusRate, Is.EqualTo(0m));
    }

    [Test]
    public void 히트를_등록해도_히트_확률은_그대로다()
    {
        // 준비: 첫 팩에서 히트
        var game = Create(new RollRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryStartNextPack();
        // 실행: 히트까지 등록
        ProcessFive(game);
        // 확인: 두 팩 모두 기본 확률
        Assert.That((game.Dex.IsRegistered("H"), game.HitChance(0), game.HitChance(1)), Is.EqualTo((true, 0.03m, 0.03m)));
    }

    [TestCase(-1)]
    [TestCase(2)]
    public void 없는_팩의_히트_확률은_예외이다(int packIndex)
    {
        // 준비: 팩이 두 개인 판
        var game = Create();
        // 실행과 확인: 범위 밖 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => game.HitChance(packIndex));
    }
}
