using System;
using System.Collections.Generic;
using NUnit.Framework;

// 실제 정산과 도감 및 개봉에 연결한 클리어 정지와 재개 검증
public class GameProgressIntegrationTests
{
    private sealed class FixedRandom : IRandomSource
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

    private static Game Create(decimal target = 1000m, FixedRandom random = null, int autoIndex = 2, decimal normalValue = 1m)
    {
        // 같은 A H를 공유하는 세 팩과 유니크 해금액 준비
        var pool = new Dictionary<int, IReadOnlyList<CardCandidate>>
        {
            [1] = new[] { new CardCandidate("A", true) },
            [5] = new[] { new CardCandidate("H", true) }
        };
        var cards = PackCardList.Draw(new PackSpec(new Dictionary<int, int> { [1] = 1, [5] = 1 }), pool, new FixedRandom());
        var slots = new PackSlots(new[] { 1, 1, 1, 1 }, 1, 5, 0.03m);
        var packs = new[]
        {
            new GamePack(slots, cards, new PackPrice(1m, null)),
            new GamePack(slots, cards, new PackPrice(1m, 0m)),
            new GamePack(slots, cards, new PackPrice(2m, 9.13m))
        };
        return new Game(packs, new Dictionary<string, decimal> { ["A"] = normalValue, ["H"] = 10m }, 100m, 0.5m, 0.1m, 0.01m, 1, random ?? new FixedRandom(), target, autoIndex);
    }

    private static PassiveIncomeSpec Income()
    {
        return new PassiveIncomeSpec(10m, 1m, Array.Empty<PassiveIncomeTier>());
    }

    private static void ProcessFive(Game game)
    {
        for (int index = 0; index < 5; index++)
        {
            game.TryProcessNextCard();
        }
    }

    private static Game SalesClear()
    {
        // 다음 예약과 일부 이월을 남긴 판매 클리어
        var game = Create(3m);
        game.TryBuy(0);
        game.TryBuy(0);
        game.TryStartNextPack();
        ProcessFive(game);
        game.Tick(7m, Income());
        game.Settle();
        return game;
    }

    [Test]
    public void 자동_수익은_자동_처리_해금을_대신하지_않는다()
    {
        // 준비: 판매0에서 자동 수익만 획득
        var game = Create();
        game.Tick(100m, Income());
        bool before = game.AutoProcessUnlocked;
        // 실행: 일반 팩 세 개의 중복14장 판매
        for (int index = 0; index < 3; index++)
        {
            game.TryBuy(0);
            game.TryStartNextPack();
            ProcessFive(game);
        }
        game.Settle();
        // 확인: 실제 판매액만 해금에 사용
        Assert.That((before, game.AutoProcessUnlocked, game.TotalSales), Is.EqualTo((false, true, 14m)));
    }

    [Test]
    public void 정산으로_판매_클리어를_판정한다()
    {
        // 준비 및 실행: 실제 구매와 정산
        var game = SalesClear();
        // 확인: 판매 엔딩 선택 대기
        Assert.That((game.Progress.SalesEndingAchieved, game.Progress.DexEndingAchieved, game.Progress.HasCleared, game.Progress.Mode, game.CanPlay), Is.EqualTo((true, false, true, GameMode.ClearChoice, false)));
    }

    [Test]
    public void 팩이_겹쳐도_전체_ID가_등록되면_도감_엔딩이다()
    {
        // 준비: 히트가 나오는 공통 수록 팩
        var game = Create(random: new FixedRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryStartNextPack();
        // 실행: A H 두 종류 등록
        ProcessFive(game);
        // 확인: 팩별 수록 수를 중복 합산하지 않는 완성
        Assert.That((game.Dex.RegisteredIds.Count, game.Progress.DexEndingAchieved, game.Progress.Mode), Is.EqualTo((2, true, GameMode.ClearChoice)));
    }

    [Test]
    public void 무한_모드는_대기_히트와_예약을_이어간다()
    {
        // 준비: 마지막 히트로 도감 클리어
        var game = Create(random: new FixedRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryBuy(0);
        game.TryStartNextPack();
        ProcessFive(game);
        bool blocked = game.TryResolveHit(true);
        // 실행: 무한 선택 후 원래 히트와 예약 처리
        bool chosen = game.TryChooseInfiniteMode();
        bool resolved = game.TryResolveHit(true);
        bool started = game.TryStartNextPack();
        // 확인: 같은 지점의 재개
        Assert.That((blocked, chosen, resolved, started, game.Dex.KeptCount(0), game.Progress.Mode, game.Reservations.Count), Is.EqualTo((false, true, true, true, 1, GameMode.Infinite, 0)));
    }

    [Test]
    public void 종료_뒤_이어하기는_같은_판의_무한_모드이다()
    {
        // 준비: 판매 클리어 후 종료
        var game = SalesClear();
        bool ended = game.TryEndGame();
        // 실행: 이어하기와 예약 개봉
        bool resumed = game.TryResume();
        bool started = game.TryStartNextPack();
        // 확인: 플래그를 유지한 재개
        Assert.That((ended, resumed, started, game.Progress.HasCleared, game.Progress.Mode, game.Reservations.Count), Is.EqualTo((true, true, true, true, GameMode.Infinite, 0)));
    }

    [Test]
    public void 개봉_성공_순간_분류_전에_최고_카드를_기록한다()
    {
        // 준비: 고정가 A가 더 비싸도 시세 대상은 H
        var game = Create(random: new FixedRandom { HitRoll = 0 }, normalValue: 100m);
        game.TryBuy(0);
        // 실행: 분류 없이 개봉만 성공
        game.TryStartNextPack();
        // 확인: 뽑은 카드 전체의 최고 기록
        Assert.That((game.BestCard.Value.Card.Id, game.BestCard.Value.MarketPrice, game.Dex.RegisteredIds.Count), Is.EqualTo(("H", 10m, 0)));
    }

    [Test]
    public void 실패한_개봉은_최고_기록과_예약을_바꾸지_않는다()
    {
        // 준비: 예외 난수와 유료 예약
        var game = Create(random: new FixedRandom { Throw = true });
        game.TryBuy(0);
        // 실행: 실패 수집
        var error = Assert.Catch(() => game.TryStartNextPack());
        // 확인: 성공 처리 전 상태 유지
        Assert.That((error.GetType(), game.BestCard.HasValue, game.Reservations.Count, game.TutorialHitUsed, game.Progress.HasCleared), Is.EqualTo((typeof(InvalidOperationException), false, 1, false, false)));
    }

    [Test]
    public void 클리어_선택_대기는_모든_게임_동작을_중단한다()
    {
        // 준비: 선택 대기와 기존 예약 및 이월
        var game = SalesClear();
        var before = (game.Money, game.TotalSales, game.Reservations.Count, game.IncomeRemainderSeconds);
        // 실행: 진행 명령 모두 호출
        var actions = (game.TryBuy(0), game.TryStartNextPack(), game.TryProcessNextCard(), game.TryResolveHit(false), game.Settle(), game.Tick(10m, Income()));
        // 확인: 반환값과 상태 유지
        Assert.That((actions, (game.Money, game.TotalSales, game.Reservations.Count, game.IncomeRemainderSeconds)), Is.EqualTo(((false, false, false, false, 0m, 0m), before)));
    }

    [Test]
    public void 종료_상태도_모든_게임_동작을_중단한다()
    {
        // 준비: 종료 상태
        var game = SalesClear();
        game.TryEndGame();
        var before = (game.Money, game.TotalSales, game.Reservations.Count, game.IncomeRemainderSeconds);
        // 실행: 진행 명령 모두 호출
        var actions = (game.TryBuy(0), game.TryStartNextPack(), game.TryProcessNextCard(), game.TryResolveHit(false), game.Settle(), game.Tick(10m, Income()));
        // 확인: 종료 상태와 데이터 유지
        Assert.That((actions, (game.Money, game.TotalSales, game.Reservations.Count, game.IncomeRemainderSeconds), game.Progress.Mode), Is.EqualTo(((false, false, false, false, 0m, 0m), before, GameMode.Ended)));
    }

    [Test]
    public void 무한_모드의_남은_엔딩은_재선택을_띄우지_않는다()
    {
        // 준비: 도감 엔딩 뒤 무한 선택
        var game = Create(3m, new FixedRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryStartNextPack();
        ProcessFive(game);
        game.TryChooseInfiniteMode();
        game.TryResolveHit(true);
        // 실행: 남은 판매 엔딩 달성
        game.Settle();
        // 확인: 두 엔딩을 기록해도 선택 대기로 돌아가지 않음
        Assert.That((game.Progress.DexEndingAchieved, game.Progress.SalesEndingAchieved, game.Progress.Mode, game.CanPlay), Is.EqualTo((true, true, GameMode.Infinite, true)));
    }

    [Test]
    public void 자동_팩_인덱스_음수는_예외이다()
    {
        // 준비 및 실행: 범위 밖 설정
        // 확인: 생성 시 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(autoIndex: -1));
    }

    [Test]
    public void 판매_목표_0인_Game은_예외이다()
    {
        // 준비 및 실행: 잘못된 목표
        // 확인: 생성 시 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(0m));
    }

    [Test]
    public void 정지_중에도_음수_시간_예외_계약을_지킨다()
    {
        // 준비: 선택 대기
        var game = SalesClear();
        decimal money = game.Money;
        // 실행: 음수 시간 수집
        var error = Assert.Catch(() => game.Tick(-1m, Income()));
        // 확인: 예외와 상태 유지
        Assert.That((error.GetType(), game.Money, game.IncomeRemainderSeconds, game.Progress.Mode), Is.EqualTo((typeof(ArgumentOutOfRangeException), money, 7m, GameMode.ClearChoice)));
    }

    [Test]
    public void 첫_카드로_도감을_완성하면_남은_분류를_중단한다()
    {
        // 준비: 두 번째 팩에서 H와 J를 먼저 얻을 수 있는 수록 구성
        var firstPool = new Dictionary<int, IReadOnlyList<CardCandidate>>
        {
            [1] = new[] { new CardCandidate("A", true) },
            [5] = new[] { new CardCandidate("H", true) }
        };
        var secondPool = new Dictionary<int, IReadOnlyList<CardCandidate>>
        {
            [5] = new[] { new CardCandidate("H", true) },
            [7] = new[] { new CardCandidate("J", true) }
        };
        var first = PackCardList.Draw(new PackSpec(new Dictionary<int, int> { [1] = 1, [5] = 1 }), firstPool, new FixedRandom());
        var second = PackCardList.Draw(new PackSpec(new Dictionary<int, int> { [5] = 1, [7] = 1 }), secondPool, new FixedRandom());
        var packs = new[]
        {
            new GamePack(new PackSlots(new[] { 1, 1, 1, 1 }, 1, 5, 0.03m), first, new PackPrice(1m, null)),
            new GamePack(new PackSlots(new[] { 5, 5, 5, 5 }, 5, 7, 0.03m), second, new PackPrice(1m, 0m))
        };
        var game = new Game(packs, new Dictionary<string, decimal> { ["A"] = 1m, ["H"] = 10m, ["J"] = 20m }, 100m, 0.5m, 0.1m, 0.01m, 1, new FixedRandom(), 1000m, 1);
        game.TryBuy(1);
        game.TryStartNextPack();
        ProcessFive(game);
        game.TryResolveHit(true);
        game.TryBuy(0);
        game.TryStartNextPack();
        // 실행: A 등록으로 도감 완성 후 다음 분류 시도
        game.TryProcessNextCard();
        bool next = game.TryProcessNextCard();
        // 확인: 미처리 카드가 남아 있어도 즉시 정지
        Assert.That((next, game.NextCardIndex, game.IsBusy, game.Progress.Mode, game.Dex.SellBasket.Count), Is.EqualTo((false, 1, true, GameMode.ClearChoice, 3)));
    }
}
