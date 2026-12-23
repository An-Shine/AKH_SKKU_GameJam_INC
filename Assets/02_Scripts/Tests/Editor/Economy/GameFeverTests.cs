using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 팩별 Fever 게이지와 천장 히트 확정, 저장과 복원 테스트
public class GameFeverTests
{
    // 히트 판정과 카드 고르기 값을 따로 정하는 가짜 난수
    private sealed class FakeRandom : IRandomSource
    {
        public int HitRoll { get; set; } = 9999;

        public int CardRoll { get; set; }

        public int Next(int maxExclusive)
        {
            // 히트 판정이 아니면 후보 안에서 고르기
            return maxExclusive == PackOpener.HitRollResolution ? HitRoll : Math.Min(CardRoll, maxExclusive - 1);
        }
    }

    private static GamePack CreatePack(int feverLimit, decimal? unlockCost)
    {
        // 1등급 A, 히트 5등급 H1·H2, 기본 히트 확률 0.03
        var pool = new Dictionary<int, IReadOnlyList<CardCandidate>>
        {
            [1] = new[] { new CardCandidate("A", true) },
            [5] = new[] { new CardCandidate("H1", true), new CardCandidate("H2", true) }
        };
        var cards = PackCardList.Restore(pool);
        return new GamePack(new PackSlots(new[] { 1, 1, 1, 1 }, 1, 5, 0.03m, feverLimit), cards, new PackPrice(1m, unlockCost));
    }

    private static Game Create(FakeRandom random, int feverLimit = 3)
    {
        // 0번과 2번은 일반 팩, 1번은 튜토리얼 히트 팩
        var packs = new[] { CreatePack(feverLimit, null), CreatePack(feverLimit, 0m), CreatePack(feverLimit, 0m) };
        var values = new Dictionary<string, decimal> { ["A"] = 1m, ["H1"] = 10m, ["H2"] = 10m };
        return new Game(packs, values, 1000m, 0.5m, 0.1m, 1, random, 100000m, 2);
    }

    private static OpenedCard Open(Game game, int packIndex = 0, bool register = true)
    {
        // 팩 하나를 사서 끝까지 처리하고 5번째 카드 반환
        game.TryBuy(packIndex);
        game.TryStartNextPack();
        for (int i = 0; i < 5; i++)
        {
            game.TryProcessNextCard(register && game.CanRegisterNextCard);
        }
        return game.ActiveCards[4];
    }

    private static void OpenMany(Game game, int count, int packIndex = 0)
    {
        // 같은 팩 여러 번 열기
        for (int i = 0; i < count; i++)
        {
            Open(game, packIndex);
        }
    }

    [TestCase(2, 9899, false)]
    [TestCase(2, 9900, true)]
    [TestCase(2, 9969, true)]
    [TestCase(2, 9970, false)]
    [TestCase(0, 9900, false)]
    public void 수록하지_않은_카드는_세_번째_팩부터_정한_구간에서만_나온다(int packIndex, int roll, bool expected)
    {
        var card = Open(Create(new FakeRandom { HitRoll = roll }), packIndex);
        Assert.That((card.Card.IsUnknown, card.IsHit), Is.EqualTo((expected, false)));
    }

    [Test]
    public void 수록하지_않은_카드는_0달러에_팔리고_돈과_도감과_게이지를_바꾸지_않는다()
    {
        // 준비: 게이지가 1인 판에서 5번째 카드만 남기고 처리
        var random = new FakeRandom();
        var game = Create(random);
        Open(game, 2);
        random.HitRoll = 9900;
        game.TryBuy(2);
        game.TryStartNextPack();
        for (int i = 0; i < 4; i++)
        {
            game.TryProcessNextCard(false);
        }
        game.Settle();
        var before = (game.Money, game.TotalSales, game.Dex.RegisteredIds.Count, game.FeverCount(2), game.BestCard?.Card.Id);

        // 실행: 저장했다가 되돌린 판에서 바구니에 넣고, 한 번 더 되돌린 뒤 정산
        var restored = Game.TryRestore(game.ToSave(), random, out game, new[] { 3, 3, 3 });
        var canRegister = game.CanRegisterNextCard;
        var isDone = game.TryProcessNextCard(false);
        restored &= Game.TryRestore(game.ToSave(), random, out game, new[] { 3, 3, 3 });
        var basketCount = game.Dex.SellBasket.Count;
        var amount = game.Settle();

        // 확인: 0달러에 팔리고 나머지는 그대로
        Assert.That((restored, canRegister, isDone, game.IsBusy), Is.EqualTo((true, false, true, false)));
        Assert.That((basketCount, amount, game.Dex.SellBasket.Count), Is.EqualTo((1, 0m, 0)));
        Assert.That((game.Money, game.TotalSales, game.Dex.RegisteredIds.Count, game.FeverCount(2), game.BestCard?.Card.Id), Is.EqualTo(before));
    }

    [Test]
    public void 새_게임의_게이지는_모두_0이다()
    {
        var game = Create(new FakeRandom());
        Assert.That(Enumerable.Range(0, 3).Select(game.FeverCount), Is.EqualTo(new[] { 0, 0, 0 }));
    }

    [Test]
    public void 히트가_안_나올_때마다_그_팩만_1씩_오른다()
    {
        var game = Create(new FakeRandom());
        OpenMany(game, 2);
        Open(game, 2);
        Assert.That(Enumerable.Range(0, 3).Select(game.FeverCount), Is.EqualTo(new[] { 2, 0, 1 }));
    }

    [Test]
    public void 다섯째_카드를_처리하기_전에는_오르지_않는다()
    {
        // 준비: 네 장까지 처리한 팩
        var game = Create(new FakeRandom());
        game.TryBuy(0);
        game.TryStartNextPack();
        for (int i = 0; i < 4; i++)
        {
            game.ProcessNext();
        }

        // 실행: 마지막 카드 처리
        int before = game.FeverCount(0);
        game.ProcessNext();

        // 확인: 처리한 뒤에만 1
        Assert.That((before, game.FeverCount(0)), Is.EqualTo((0, 1)));
    }

    [Test]
    public void 천장이_3이면_두_번_놓쳐도_확정이_아니고_세_번_놓치면_확정이다()
    {
        var game = Create(new FakeRandom());
        OpenMany(game, 2);
        var before = (game.IsFeverFull(0), game.HitChance(0));
        Open(game);
        Assert.That((before, game.IsFeverFull(0), game.HitChance(0)), Is.EqualTo(((false, 0.03m), true, 1m)));
    }

    [Test]
    public void 가득_차면_미스_난수여도_다섯째가_히트이고_다시_0이다()
    {
        var game = Create(new FakeRandom());
        OpenMany(game, 3);
        var card = Open(game);
        Assert.That((card.IsHit, card.Grade, game.FeverCount(0), game.IsFeverFull(0)), Is.EqualTo((true, 5, 0, false)));
    }

    [TestCase(0, "H1")]
    [TestCase(1, "H2")]
    public void 확정_히트의_카드는_히트_등급_수록_카드_중_난수로_정한다(int cardRoll, string expected)
    {
        var random = new FakeRandom { CardRoll = cardRoll };
        var game = Create(random);
        OpenMany(game, 3);
        Assert.That(Open(game).Card.Id, Is.EqualTo(expected));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void 자연_히트도_등록과_판매에_관계없이_0으로_돌린다(bool register)
    {
        var random = new FakeRandom();
        var game = Create(random);
        OpenMany(game, 2);
        random.HitRoll = 0;
        Open(game, 0, register);
        Assert.That(game.FeverCount(0), Is.EqualTo(0));
    }

    [Test]
    public void 튜토리얼_히트도_게이지가_0이다()
    {
        var game = Create(new FakeRandom());
        var isHit = Open(game, 1).IsHit;
        Assert.That((isHit, game.FeverCount(1)), Is.EqualTo((true, 0)));
    }

    [Test]
    public void 미리_예약한_팩도_여는_순간에_가득_차_있으면_확정이다()
    {
        // 준비: 게이지가 0일 때 네 팩 예약
        var game = Create(new FakeRandom());
        for (int i = 0; i < 4; i++)
        {
            game.TryBuy(0);
        }

        // 실행: 네 팩을 차례로 열기
        var hits = new List<bool>();
        for (int i = 0; i < 4; i++)
        {
            game.TryStartNextPack();
            hits.Add(game.ActiveCards[4].IsHit);
            for (int card = 0; card < 5; card++)
            {
                game.ProcessNext();
            }
        }

        // 확인: 네 번째만 확정
        Assert.That(hits, Is.EqualTo(new[] { false, false, false, true }));
    }

    [Test]
    public void 천장이_0이면_게이지가_오르지_않고_확정도_없다()
    {
        var game = Create(new FakeRandom(), 0);
        OpenMany(game, 5);
        Assert.That((game.FeverCount(0), game.IsFeverFull(0)), Is.EqualTo((0, false)));
    }

    [Test]
    public void 음수_천장은_거부한다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PackSlots(new[] { 1, 1, 1, 1 }, 1, 5, 0.03m, -1));
    }

    [TestCase(-1)]
    [TestCase(3)]
    public void 없는_팩의_게이지는_거부한다(int packIndex)
    {
        var game = Create(new FakeRandom());
        Assert.Throws<ArgumentOutOfRangeException>(() => game.FeverCount(packIndex));
    }

    [Test]
    public void 저장하고_복원하면_게이지와_확정이_이어진다()
    {
        // 준비: 0번은 가득, 2번은 1인 판을 JSON까지 왕복
        var game = Create(new FakeRandom());
        OpenMany(game, 3);
        Open(game, 2);
        SaveJson.TryRead(SaveJson.Write(game.ToSave()), out var save);

        // 실행: 지금 기획 천장으로 복원
        bool result = Game.TryRestore(save, new FakeRandom(), out var restored, new[] { 3, 3, 3 });

        // 확인: 같은 게이지와 확정
        Assert.That((result, restored.FeverCount(0), restored.FeverCount(2), Open(restored).IsHit), Is.EqualTo((true, 3, 1, true)));
    }

    [Test]
    public void 천장이_없던_세이브는_0부터_지금_천장으로_시작한다()
    {
        // 준비: 게이지 값이 없는 옛 세이브
        var save = Create(new FakeRandom(), 0).ToSave();
        save.FeverCounts = null;

        // 실행: 천장 3으로 복원해 세 번 놓치기
        Game.TryRestore(save, new FakeRandom(), out var game, new[] { 3, 3, 3 });
        int before = game.FeverCount(0);
        OpenMany(game, 3);

        // 확인: 0에서 시작해 확정까지
        Assert.That((before, game.IsFeverFull(0)), Is.EqualTo((0, true)));
    }

    [Test]
    public void 천장이_저장된_게이지보다_낮아지면_가득_찬_것으로_본다()
    {
        var game = Create(new FakeRandom());
        OpenMany(game, 3);
        Game.TryRestore(game.ToSave(), new FakeRandom(), out var restored, new[] { 2, 2, 2 });
        Assert.That((restored.FeverCount(0), restored.IsFeverFull(0)), Is.EqualTo((2, true)));
    }

    [TestCase(new[] { 0, 0 })]
    [TestCase(new[] { 0, -1, 0 })]
    public void 게이지_수가_팩_수와_다르거나_음수인_세이브는_거부한다(int[] counts)
    {
        var save = Create(new FakeRandom()).ToSave();
        save.FeverCounts = counts.ToList();
        Assert.That(Game.TryRestore(save, new FakeRandom(), out _, new[] { 3, 3, 3 }), Is.False);
    }
}
