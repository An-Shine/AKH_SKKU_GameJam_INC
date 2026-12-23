using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 첫 팩 안내의 단계와 상황별 안내의 때, 저장과 복원 테스트
public class TutorialTests
{
    // 히트는 늘 놓치고 앞 4장은 첫 칸을 고르는 가짜 난수
    private sealed class FakeRandom : IRandomSource
    {
        public int Next(int maxExclusive)
        {
            return maxExclusive == PackOpener.HitRollResolution ? maxExclusive - 1 : 0;
        }
    }

    private static Game Create(decimal money = 100m, decimal unlockCost = 1000m, decimal? lastUnlockCost = null)
    {
        // 1등급 두 장과 2등급, 히트 3등급 한 장씩인 팩, 셋째 팩은 해금 금액을 줄 때만
        var costs = new List<decimal?> { null, unlockCost };
        if (lastUnlockCost != null)
        {
            costs.Add(lastUnlockCost);
        }

        var packs = costs.Select((cost, index) =>
        {
            var pool = new Dictionary<int, IReadOnlyList<CardCandidate>>
            {
                [1] = new[] { new CardCandidate($"{index}A", true), new CardCandidate($"{index}B", true) },
                [2] = new[] { new CardCandidate($"{index}C", true) },
                [3] = new[] { new CardCandidate($"{index}H", true) }
            };
            return new GamePack(new PackSlots(new[] { 1 }, 2, 3, 0.03m, 5), PackCardList.Restore(pool), new PackPrice(1m, cost));
        }).ToArray();
        var values = new[] { "A", "B", "C", "H" }.SelectMany(name => costs.Select((_, index) => index + name)).ToDictionary(id => id, id => 1m);
        var game = new Game(packs, values, money, 0.5m, 0.1m, 1, new FakeRandom(), 100000m, 1);
        game.StartTutorials();
        return game;
    }

    private static void OpenAndSell(Game game)
    {
        // 첫 팩을 열어 모두 바구니에 넣기
        game.TryBuy(0);
        game.TryStartNextPack();
        while (game.TryProcessNextCard(false))
        {
        }
    }

    [Test]
    public void 첫_팩을_사서_팔_때까지_단계가_차례로_끝난다()
    {
        // 준비: 새 판과 단계 기록
        var game = Create();
        var steps = new List<int> { TutorialRules.DoneStep(game, false) };

        // 실행: 구매, 개봉, 뒤집기, 판매, 등록, 남은 카드, 정산
        game.TryBuy(0);
        steps.Add(TutorialRules.DoneStep(game, false));
        game.TryStartNextPack();
        steps.Add(TutorialRules.DoneStep(game, false));
        steps.Add(TutorialRules.DoneStep(game, true));
        game.TryProcessNextCard(false);
        steps.Add(TutorialRules.DoneStep(game, false));
        game.TryProcessNextCard(true);
        steps.Add(TutorialRules.DoneStep(game, false));
        game.TryProcessNextCard(false);
        steps.Add(TutorialRules.DoneStep(game, true));
        while (game.TryProcessNextCard(false))
        {
        }

        steps.Add(TutorialRules.DoneStep(game, false));
        game.Settle();
        steps.Add(TutorialRules.DoneStep(game, false));

        // 확인: 남은 카드를 고르는 동안에는 6단계 유지
        Assert.That(steps, Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6, 6, 7, 8 }));
    }

    [Test]
    public void Fever_안내는_두_번_연속_놓친_뒤에_나온다()
    {
        var game = Create();
        OpenAndSell(game);
        bool afterFirst = TutorialRules.IsDue(game, Tutorial.Fever);
        OpenAndSell(game);
        Assert.That((afterFirst, TutorialRules.IsDue(game, Tutorial.Fever)), Is.EqualTo((false, true)));
    }

    // 팩 가격은 $1
    [TestCase(32, 3, false)]
    [TestCase(33, 3, true)]
    [TestCase(33, 2, false)]
    public void 자판기_안내는_팩을_세_개_사고_아이템을_살_수_있을_때_나온다(int money, int purchases, bool expected)
    {
        var game = Create(money);
        for (int i = 0; i < purchases; i++)
        {
            game.TryBuy(0);
        }

        Assert.That(TutorialRules.IsDue(game, Tutorial.ItemShop), Is.EqualTo(expected));
    }

    [Test]
    public void 새_팩_안내는_둘째_팩이_열리면_나온다()
    {
        var game = Create(unlockCost: 5m);
        OpenAndSell(game);
        bool before = TutorialRules.IsDue(game, Tutorial.NewPack);
        game.Settle();
        Assert.That((before, TutorialRules.IsDue(game, Tutorial.NewPack)), Is.EqualTo((false, true)));
    }

    // 5장을 팔면 누적 판매액 $5
    [TestCase(5, true)]
    [TestCase(6, false)]
    public void 모든_팩_해금_안내는_마지막_팩까지_열려야_나온다(int lastUnlockCost, bool expected)
    {
        var game = Create(unlockCost: 4m, lastUnlockCost: lastUnlockCost);
        OpenAndSell(game);
        bool before = TutorialRules.IsDue(game, Tutorial.AllPacks);
        game.Settle();
        Assert.That((before, TutorialRules.IsDue(game, Tutorial.AllPacks)), Is.EqualTo((false, expected)));
    }

    [Test]
    public void 바구니_안내는_12장부터_나온다()
    {
        // 준비: 10장을 담고 두 장 더
        var game = Create();
        OpenAndSell(game);
        OpenAndSell(game);
        game.TryBuy(0);
        game.TryStartNextPack();
        game.TryProcessNextCard(false);
        bool at11 = TutorialRules.IsDue(game, Tutorial.BasketLimit);
        game.TryProcessNextCard(false);
        Assert.That((at11, TutorialRules.IsDue(game, Tutorial.BasketLimit)), Is.EqualTo((false, true)));
    }

    [Test]
    public void 화면에서_정하는_안내는_상태만으로_나오지_않는다()
    {
        var game = Create();
        Assert.That(TutorialRules.IsDue(game, Tutorial.FirstPack) || TutorialRules.IsDue(game, Tutorial.AutoBasket) || TutorialRules.IsDue(game, Tutorial.DexComplete), Is.False);
    }

    [Test]
    public void 본_안내는_저장하고_이어해도_다시_나오지_않는다()
    {
        var game = Create();
        game.FinishTutorial(Tutorial.FirstPack);
        bool result = Game.TryRestore(game.ToSave(), new FakeRandom(), out var restored);
        Assert.That((result, restored.IsTutorialPending(Tutorial.FirstPack), restored.IsTutorialPending(Tutorial.Fever)), Is.EqualTo((true, false, true)));
    }

    [Test]
    public void 산_팩_수는_산_만큼만_늘고_이어해도_남는다()
    {
        // 준비: 두 번만 살 수 있는 보유금
        var game = Create(2m);
        for (int i = 0; i < 3; i++)
        {
            game.TryBuy(0);
        }

        Game.TryRestore(game.ToSave(), new FakeRandom(), out var restored);
        Assert.That((game.PurchasedPackCount, restored.PurchasedPackCount), Is.EqualTo((2, 2)));
    }

    [Test]
    public void 건너뛰면_모든_안내가_사라진다()
    {
        var game = Create();
        game.SkipTutorials();
        Assert.That(((Tutorial[])Enum.GetValues(typeof(Tutorial))).Any(game.IsTutorialPending), Is.False);
    }

    [Test]
    public void 안내가_없던_세이브는_안내_없이_이어진다()
    {
        var save = Create().ToSave();
        save.PendingTutorials = null;
        bool result = Game.TryRestore(save, new FakeRandom(), out var game);
        Assert.That((result, game.IsTutorialPending(Tutorial.FirstPack)), Is.EqualTo((true, false)));
    }

    [Test]
    public void 모르는_안내가_든_세이브는_거부한다()
    {
        var save = Create().ToSave();
        save.PendingTutorials = new List<Tutorial> { (Tutorial)99 };
        Assert.That(Game.TryRestore(save, new FakeRandom(), out _), Is.False);
    }
}
