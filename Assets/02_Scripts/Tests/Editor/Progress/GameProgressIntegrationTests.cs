using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 실제 정산과 도감 및 개봉에 연결한 클리어 종료 검증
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
        return new Game(packs, new Dictionary<string, decimal> { ["A"] = normalValue, ["H"] = 10m }, 100m, 0.5m, 0.1m, 1, random ?? new FixedRandom(), target, autoIndex);
    }

    private static PassiveIncomeSpec Income()
    {
        return new PassiveIncomeSpec(10m, 1m, Array.Empty<PassiveIncomeTier>());
    }

    private static void ProcessFive(Game game)
    {
        for (int index = 0; index < 5; index++)
        {
            game.ProcessNext();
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
        // 확인: 판매 엔딩으로 종료
        Assert.That((game.Progress.SalesEndingAchieved, game.Progress.HasCleared, game.Progress.Mode, game.CanPlay, game.IsBusy), Is.EqualTo((true, true, GameMode.Ended, false, false)));
    }

    [Test]
    public void 도감을_모두_채워도_엔딩이_아니다()
    {
        // 준비: 히트가 나오는 공통 수록 팩
        var game = Create(random: new FixedRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryStartNextPack();
        // 실행: 수록한 A H를 모두 등록
        ProcessFive(game);
        // 확인: 모든 팩을 완성해도 계속 진행
        Assert.That((game.Packs.All(pack => game.Dex.IsPackComplete(pack.Cards)), game.Progress.HasCleared, game.Progress.Mode, game.CanPlay), Is.EqualTo((true, false, GameMode.Playing, true)));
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
    public void 클리어_뒤에는_유휴에서_경제와_개봉을_중단한다()
    {
        // 준비: 종료와 기존 예약 및 이월
        var game = SalesClear();
        var before = (game.Money, game.TotalSales, game.Reservations.Count, game.IncomeRemainderSeconds);
        // 실행: 유휴 상태의 경제와 개봉 명령 호출
        var actions = (game.TryBuy(0), game.TryStartNextPack(), game.Settle(), game.Tick(10m, Income()));
        // 확인: 반환값과 상태 유지
        Assert.That((actions, (game.Money, game.TotalSales, game.Reservations.Count, game.IncomeRemainderSeconds), game.IsBusy), Is.EqualTo(((false, false, 0m, 0m), before, false)));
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
        // 준비: 종료 상태
        var game = SalesClear();
        decimal money = game.Money;
        // 실행: 음수 시간 수집
        var error = Assert.Catch(() => game.Tick(-1m, Income()));
        // 확인: 예외와 상태 유지
        Assert.That((error.GetType(), game.Money, game.IncomeRemainderSeconds, game.Progress.Mode), Is.EqualTo((typeof(ArgumentOutOfRangeException), money, 7m, GameMode.Ended)));
    }

    [Test]
    public void 처리_중_정산으로_목표를_넘어도_마지막_카드에서_클리어한다()
    {
        // 준비: 일반 카드 세 장 분류와 중복 두 장
        var game = Create(1m);
        game.TryBuy(0);
        game.TryStartNextPack();
        game.ProcessNext();
        game.ProcessNext();
        game.ProcessNext();
        // 실행: 처리 중 정산 후 마지막 두 장 분류
        decimal paid = game.Settle();
        var before = (game.Progress.Mode, game.Progress.SalesEndingAchieved, game.Progress.HasCleared, game.IsBusy, game.NextCardIndex);
        bool fourth = game.ProcessNext();
        var justBeforeLast = (game.Progress.Mode, game.Progress.HasCleared, game.NextCardIndex);
        bool last = game.ProcessNext();
        // 확인: 이미 달성한 판매 엔딩으로 마지막 카드 뒤 클리어
        Assert.That((paid, before, fourth, justBeforeLast, last, game.Progress.Mode, game.Progress.SalesEndingAchieved, game.IsBusy), Is.EqualTo((2m, (GameMode.Playing, true, false, true, 3), true, (GameMode.Playing, false, 4), true, GameMode.Ended, true, false)));
    }

    [Test]
    public void 등록_보너스는_목표_금액에_세지_않는다()
    {
        // 준비: 목표 5와 히트 등록 보너스 5
        var game = Create(5m, new FixedRandom { HitRoll = 0 });
        game.TryBuy(0);
        game.TryStartNextPack();
        // 실행: A와 H 등록
        ProcessFive(game);
        // 확인: 보유금만 늘고 클리어 전
        Assert.That((game.Money, game.TotalSales, game.Progress.HasCleared), Is.EqualTo((104.5m, 0m, false)));
    }
}
