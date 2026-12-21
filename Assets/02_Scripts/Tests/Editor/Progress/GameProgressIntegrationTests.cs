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
        Assert.That((game.Progress.SalesEndingAchieved, game.Progress.DexEndingAchieved, game.Progress.HasCleared, game.Progress.Mode, game.CanPlay, game.IsBusy, game.Dex.PendingHit.HasValue), Is.EqualTo((true, false, true, GameMode.ClearChoice, false, false, false)));
    }

    [Test]
    public void 팩이_겹쳐도_분류와_히트_선택을_모두_마치면_도감_엔딩이다()
    {
        // 준비: 히트가 나오는 공통 수록 팩
        var game = Create(random: new FixedRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryStartNextPack();
        // 실행: A H 두 종류 등록과 마지막 히트 선택
        ProcessFive(game);
        bool resolved = game.TryResolveHit(true);
        // 확인: 팩별 수록 수를 중복 합산하지 않는 완성
        Assert.That((resolved, game.Dex.RegisteredIds.Count, game.Progress.DexEndingAchieved, game.Progress.Mode, game.IsBusy, game.Dex.PendingHit.HasValue), Is.EqualTo((true, 2, true, GameMode.ClearChoice, false, false)));
    }

    [Test]
    public void 히트_선택_완료_후_클리어하고_무한_모드로_예약을_이어간다()
    {
        // 준비: 마지막 히트로 도감 조건만 충족
        var game = Create(random: new FixedRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryBuy(0);
        game.TryStartNextPack();
        ProcessFive(game);
        var before = (game.Progress.Mode, game.Progress.HasCleared, game.Progress.DexEndingAchieved, game.IsBusy, game.Dex.PendingHit.HasValue);
        bool premature = game.TryChooseInfiniteMode();
        // 실행: 히트 선택을 끝내 클리어한 뒤 예약 재개
        bool resolved = game.TryResolveHit(true);
        var cleared = (game.Progress.Mode, game.IsBusy, game.Dex.PendingHit.HasValue, game.Reservations.Count);
        bool chosen = game.TryChooseInfiniteMode();
        bool started = game.TryStartNextPack();
        // 확인: 히트 선택과 클리어 시점 분리 및 예약 보존
        Assert.That((before, premature, resolved, cleared, chosen, started, game.Dex.KeptCount(0), game.Progress.Mode, game.Reservations.Count), Is.EqualTo(((GameMode.Playing, false, true, true, true), false, true, (GameMode.ClearChoice, false, false, 1), true, true, 1, GameMode.Infinite, 0)));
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
    public void 클리어_선택_대기에는_유휴에서_경제와_개봉을_중단한다()
    {
        // 준비: 선택 대기와 기존 예약 및 이월
        var game = SalesClear();
        var before = (game.Money, game.TotalSales, game.Reservations.Count, game.IncomeRemainderSeconds);
        // 실행: 유휴 상태의 경제와 개봉 명령 호출
        var actions = (game.TryBuy(0), game.TryStartNextPack(), game.Settle(), game.Tick(10m, Income()));
        // 확인: 반환값과 상태 유지
        Assert.That((actions, (game.Money, game.TotalSales, game.Reservations.Count, game.IncomeRemainderSeconds), game.IsBusy, game.Dex.PendingHit.HasValue), Is.EqualTo(((false, false, 0m, 0m), before, false, false)));
    }

    [Test]
    public void 종료_상태도_유휴에서_경제와_개봉을_중단한다()
    {
        // 준비: 종료 상태
        var game = SalesClear();
        game.TryEndGame();
        var before = (game.Money, game.TotalSales, game.Reservations.Count, game.IncomeRemainderSeconds);
        // 실행: 유휴 상태의 경제와 개봉 명령 호출
        var actions = (game.TryBuy(0), game.TryStartNextPack(), game.Settle(), game.Tick(10m, Income()));
        // 확인: 종료 상태와 데이터 유지
        Assert.That((actions, (game.Money, game.TotalSales, game.Reservations.Count, game.IncomeRemainderSeconds), game.Progress.Mode, game.IsBusy, game.Dex.PendingHit.HasValue), Is.EqualTo(((false, false, 0m, 0m), before, GameMode.Ended, false, false)));
    }

    [Test]
    public void 무한_모드의_남은_엔딩은_재선택을_띄우지_않는다()
    {
        // 준비: 도감 엔딩 뒤 무한 선택
        var game = Create(3m, new FixedRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryStartNextPack();
        ProcessFive(game);
        game.TryResolveHit(true);
        game.TryChooseInfiniteMode();
        // 실행: 남은 판매 엔딩 달성
        game.Settle();
        // 확인: 두 엔딩을 기록해도 선택 대기로 돌아가지 않음
        Assert.That((game.Progress.DexEndingAchieved, game.Progress.SalesEndingAchieved, game.Progress.Mode, game.CanPlay, game.IsBusy, game.Dex.PendingHit.HasValue), Is.EqualTo((true, true, GameMode.Infinite, true, false, false)));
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
    public void 첫_카드로_도감_조건을_충족해도_팩_분류를_끝낸_뒤_클리어한다()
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
        // 실행: A 등록으로 조건 충족 후 남은 네 장 처리
        game.TryProcessNextCard();
        var before = (game.Progress.Mode, game.Progress.HasCleared, game.Progress.DexEndingAchieved, game.NextCardIndex);
        bool secondCard = game.TryProcessNextCard();
        bool thirdCard = game.TryProcessNextCard();
        bool fourthCard = game.TryProcessNextCard();
        bool lastCard = game.TryProcessNextCard();
        // 확인: 달성 기록은 먼저 보존하고 마지막 처리에서 클리어
        Assert.That((before, secondCard, thirdCard, fourthCard, lastCard, game.NextCardIndex, game.IsBusy, game.Progress.Mode, game.Dex.SellBasket.Count), Is.EqualTo(((GameMode.Playing, false, true, 1), true, true, true, true, 5, false, GameMode.ClearChoice, 7)));
    }

    [Test]
    public void 처리_중_정산으로_목표를_넘어도_마지막_카드에서_클리어한다()
    {
        // 준비: 일반 카드 세 장 분류와 중복 두 장
        var game = Create(1m);
        game.TryBuy(0);
        game.TryStartNextPack();
        game.TryProcessNextCard();
        game.TryProcessNextCard();
        game.TryProcessNextCard();
        // 실행: 처리 중 정산 후 마지막 두 장 분류
        decimal paid = game.Settle();
        var before = (game.Progress.Mode, game.Progress.SalesEndingAchieved, game.Progress.HasCleared, game.IsBusy, game.NextCardIndex);
        bool fourth = game.TryProcessNextCard();
        var justBeforeLast = (game.Progress.Mode, game.Progress.HasCleared, game.NextCardIndex);
        bool last = game.TryProcessNextCard();
        // 확인: 이미 달성한 판매 엔딩으로 마지막 카드 뒤 클리어
        Assert.That((paid, before, fourth, justBeforeLast, last, game.Progress.Mode, game.Progress.SalesEndingAchieved, game.Progress.DexEndingAchieved, game.IsBusy), Is.EqualTo((2m, (GameMode.Playing, true, false, true, 3), true, (GameMode.Playing, false, 4), true, GameMode.ClearChoice, true, false, false)));
    }

    [Test]
    public void 같은_팩에서_두_엔딩을_충족해도_히트_선택_후_한번만_클리어한다()
    {
        // 준비: 히트 등록으로 도감 조건을 충족한 선택 대기
        var game = Create(1m, new FixedRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryStartNextPack();
        ProcessFive(game);
        var before = (game.Progress.Mode, game.Progress.DexEndingAchieved, game.Progress.HasCleared, game.Dex.PendingHit.HasValue);
        // 실행: 같은 팩 처리 중 판매 목표도 달성한 뒤 마지막 히트 판매
        decimal paid = game.Settle();
        var both = (game.Progress.Mode, game.Progress.SalesEndingAchieved, game.Progress.DexEndingAchieved, game.Progress.HasCleared);
        bool resolved = game.TryResolveHit(false);
        bool again = game.TryResolveHit(false);
        bool notifyAgain = game.Progress.Evaluate(game.TotalSales, true, true);
        // 확인: 두 플래그는 보존하고 마지막 선택 뒤 한 번만 알림
        Assert.That((before, paid, both, resolved, again, notifyAgain, game.Progress.Mode, game.Progress.HasCleared, game.IsBusy, game.Dex.PendingHit.HasValue), Is.EqualTo(((GameMode.Playing, true, false, true), 3.9m, (GameMode.Playing, true, true, false), true, false, false, GameMode.ClearChoice, true, false, false)));
    }
}
