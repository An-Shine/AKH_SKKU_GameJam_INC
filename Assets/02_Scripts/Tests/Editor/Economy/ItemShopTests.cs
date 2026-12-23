using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 자판기 아이템의 구매와 단계별 효과, 저장과 복원 테스트
public class ItemShopTests
{
    // 히트는 늘 놓치고 앞 4장은 정한 칸을 고르는 가짜 난수
    private sealed class FakeRandom : IRandomSource
    {
        public int Roll { get; set; }

        public int Next(int maxExclusive)
        {
            return maxExclusive == PackOpener.HitRollResolution ? maxExclusive - 1 : Math.Min(Roll, maxExclusive - 1);
        }
    }

    private static readonly PassiveIncomeSpec Income = new PassiveIncomeSpec(10m, 10m, new PassiveIncomeTier[0]);

    // 1등급 60%, 2등급 30%, 3등급 10%
    private static readonly int[] FrontGrades = { 1, 1, 1, 1, 1, 1, 2, 2, 2, 3 };

    private static GamePack CreatePack(int feverLimit, decimal? unlockCost)
    {
        // 1~3등급과 히트 5등급 한 장씩
        var pool = new[] { 1, 2, 3, 5 }.ToDictionary(grade => grade,
            grade => (IReadOnlyList<CardCandidate>)new[] { new CardCandidate("G" + grade, true) });
        return new GamePack(new PackSlots(FrontGrades, 3, 5, 0.03m, feverLimit), PackCardList.Restore(pool), new PackPrice(1m, unlockCost));
    }

    private static Game Create(decimal money = 1000m, FakeRandom random = null, decimal endingAmount = 100000m)
    {
        // 천장이 3과 1, 없음인 세 팩
        var packs = new[] { CreatePack(3, null), CreatePack(1, 0m), CreatePack(0, 0m) };
        var values = new Dictionary<string, decimal> { ["G1"] = 1m, ["G2"] = 2m, ["G3"] = 4m, ["G5"] = 10m };
        return new Game(packs, values, money, 0.5m, 0.1m, 1, random ?? new FakeRandom(), endingAmount, 2);
    }

    private static void Buy(Game game, ShopItem item, int count)
    {
        // 같은 아이템을 여러 번 구매
        for (int i = 0; i < count; i++)
        {
            game.TryBuyItem(item);
        }
    }

    private static void OpenAndSell(Game game, int count = 1)
    {
        // 0번 팩을 열어 모두 바구니에 넣기
        for (int i = 0; i < count; i++)
        {
            game.TryBuy(0);
            game.TryStartNextPack();
            while (game.TryProcessNextCard(false))
            {
            }
        }
    }

    [TestCase(ShopItem.PiggyBank, new[] { 30, 60, 120 })]
    [TestCase(ShopItem.RegularCustomer, new[] { 40, 70, 100 })]
    [TestCase(ShopItem.LuckyCharm, new[] { 40, 70, 110 })]
    [TestCase(ShopItem.FeverBooster, new[] { 120 })]
    public void 단계마다_정한_가격을_내고_끝까지_사면_더_살_수_없다(ShopItem item, int[] prices)
    {
        // 준비: 돈이 넉넉한 판
        var game = Create();

        // 실행: 살 수 있을 때까지 구매
        var paid = new List<int>();
        for (decimal before = game.Money; game.TryBuyItem(item); before = game.Money)
        {
            paid.Add((int)(before - game.Money));
        }

        // 확인: 낸 금액과 최대 단계, 다음 가격 없음
        Assert.That(paid, Is.EqualTo(prices));
        Assert.That((game.ItemLevel(item), ItemShop.NextPrice(item, prices.Length), game.TotalSales), Is.EqualTo((prices.Length, (decimal?)null, 0m)));
    }

    [TestCase(29.99, false, 0, 29.99)]
    [TestCase(30, true, 1, 0)]
    public void 보유금이_가격_이상일_때만_살_수_있다(decimal money, bool expected, int level, decimal left)
    {
        var game = Create(money);
        bool isBought = game.TryBuyItem(ShopItem.PiggyBank);
        Assert.That((isBought, game.ItemLevel(ShopItem.PiggyBank), game.Money), Is.EqualTo((expected, level, left)));
    }

    [Test]
    public void 클리어한_뒤에는_살_수_없다()
    {
        // 준비: 한 번 팔면 클리어하는 판
        var game = Create(endingAmount: 1m);
        OpenAndSell(game);
        game.Settle();

        Assert.That((game.CanPlay, game.TryBuyItem(ShopItem.PiggyBank)), Is.EqualTo((false, false)));
    }

    [TestCase(0, 10)]
    [TestCase(1, 15)]
    [TestCase(3, 25)]
    public void 저금통은_단계마다_자동_수익을_5달러_올린다(int level, decimal expected)
    {
        var game = Create();
        Buy(game, ShopItem.PiggyBank, level);
        Assert.That((game.IncomePerInterval(Income), game.Tick(10m, Income), game.TotalSales), Is.EqualTo((expected, expected, 0m)));
    }

    [TestCase(0, 8)]
    [TestCase(1, 8.4)]
    [TestCase(3, 9.2)]
    public void 단골_손님은_단계마다_판매_금액과_누적_판매액을_5퍼센트_올린다(int level, decimal expected)
    {
        // 준비: 1달러 4장과 4달러 1장
        var game = Create();
        Buy(game, ShopItem.RegularCustomer, level);
        OpenAndSell(game);

        // 확인: 카드값 합계는 그대로, 정산액만 증가
        Assert.That((game.SellBasketAmount, game.SaleBonusRate), Is.EqualTo((8m, level * 0.05m)));
        Assert.That((game.Settle(), game.TotalSales), Is.EqualTo((expected, expected)));
    }

    [Test]
    public void 단골_손님은_도감_완성_보너스와_더한다()
    {
        // 준비: 세 팩이 같은 카드 네 종류를 쓰므로 네 장을 모두 등록하면 세 팩 완성 (+30%)
        var random = new FakeRandom();
        var game = Create(random: random);
        Buy(game, ShopItem.RegularCustomer, 2);
        foreach (int roll in new[] { 0, 6, 9 })
        {
            random.Roll = roll;
            game.TryBuy(1);
            game.TryStartNextPack();
            while (game.ProcessNext())
            {
            }
        }

        Assert.That((game.CompletionBonusRate, game.SaleBonusRate), Is.EqualTo((0.3m, 0.4m)));
    }

    [TestCase(0, 60, 30, 10)]
    [TestCase(1, 50, 35, 15)]
    [TestCase(2, 40, 40, 20)]
    [TestCase(3, 30, 45, 25)]
    public void 부적은_단계마다_낮은_등급_10퍼센트를_위_두_등급에_나눈다(int level, int low, int middle, int high)
    {
        var game = Create();
        Buy(game, ShopItem.LuckyCharm, level);
        var grades = game.FrontGrades(0);
        Assert.That(new[] { 1, 2, 3 }.Select(grade => grades.Count(front => front == grade) * 100 / grades.Count), Is.EqualTo(new[] { low, middle, high }));
    }

    [Test]
    public void 부적은_다음에_여는_팩부터_앞_4장에_적용된다()
    {
        // 준비: 부적이 없으면 1등급인 첫 칸을 고르는 난수
        var game = Create();
        game.TryBuy(0);
        game.TryBuy(0);
        game.TryStartNextPack();
        Buy(game, ShopItem.LuckyCharm, 1);
        var before = game.ActiveCards.Take(4).Select(card => card.Grade).ToArray();
        while (game.TryProcessNextCard(false))
        {
        }
        game.TryStartNextPack();

        // 확인: 이미 연 팩은 그대로, 다음 팩만 2등급, 5번째 카드와 히트 확률은 그대로
        Assert.That(before, Is.EqualTo(new[] { 1, 1, 1, 1 }));
        Assert.That(game.ActiveCards.Take(4).Select(card => card.Grade), Is.EqualTo(new[] { 2, 2, 2, 2 }));
        Assert.That((game.ActiveCards[4].Grade, game.HitChance(0)), Is.EqualTo((3, 0.03m)));
    }

    [Test]
    public void 등급이_하나뿐인_표는_부적이_있어도_그대로다()
    {
        Assert.That(ItemShop.FrontGrades(new[] { 1, 1 }, 3).Distinct(), Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void 부스터는_모든_팩의_천장을_1_줄이되_1보다_작아지지_않고_없는_천장은_그대로다()
    {
        var game = Create();
        var before = Enumerable.Range(0, 3).Select(game.FeverLimit).ToArray();
        Buy(game, ShopItem.FeverBooster, 1);
        Assert.That(before, Is.EqualTo(new[] { 3, 1, 0 }));
        Assert.That(Enumerable.Range(0, 3).Select(game.FeverLimit), Is.EqualTo(new[] { 2, 1, 0 }));
    }

    [Test]
    public void 부스터를_사서_게이지가_천장에_닿으면_다음_팩이_히트다()
    {
        // 준비: 천장 3에서 두 번 놓친 팩
        var game = Create();
        OpenAndSell(game, 2);
        bool before = game.IsFeverFull(0);

        // 실행: 부스터 구매 뒤 개봉
        Buy(game, ShopItem.FeverBooster, 1);
        bool after = game.IsFeverFull(0);
        game.TryBuy(0);
        game.TryStartNextPack();

        Assert.That((before, after, game.ActiveCards[4].IsHit), Is.EqualTo((false, true, true)));
    }

    [Test]
    public void 가득_찬_게이지는_부스터를_사면_새_천장까지만_센다()
    {
        var game = Create();
        OpenAndSell(game, 3);
        Buy(game, ShopItem.FeverBooster, 1);
        Assert.That((game.FeverCount(0), game.FeverLimit(0), game.IsFeverFull(0)), Is.EqualTo((2, 2, true)));
    }

    [Test]
    public void 저장하고_복원하면_산_단계와_효과가_이어진다()
    {
        // 준비: 네 아이템을 서로 다르게 산 판을 JSON까지 왕복
        var game = Create();
        Buy(game, ShopItem.PiggyBank, 3);
        Buy(game, ShopItem.RegularCustomer, 1);
        Buy(game, ShopItem.LuckyCharm, 2);
        Buy(game, ShopItem.FeverBooster, 1);
        OpenAndSell(game, 2);
        SaveJson.TryRead(SaveJson.Write(game.ToSave()), out var save);

        // 실행: 원래 천장으로 복원
        bool result = Game.TryRestore(save, new FakeRandom(), out var restored, new[] { 3, 1, 0 });

        // 확인: 단계와 천장, 게이지가 같음
        var items = (ShopItem[])Enum.GetValues(typeof(ShopItem));
        Assert.That(result, Is.True);
        Assert.That(items.Select(restored.ItemLevel), Is.EqualTo(new[] { 3, 1, 2, 1 }));
        Assert.That((restored.FeverLimit(0), restored.FeverCount(0), restored.IsFeverFull(0), restored.Money), Is.EqualTo((2, 2, true, game.Money)));
    }

    [Test]
    public void 아이템이_없던_세이브는_0단계로_이어진다()
    {
        var save = Create().ToSave();
        save.ItemLevels = null;
        bool result = Game.TryRestore(save, new FakeRandom(), out var game);
        Assert.That((result, game.ItemLevel(ShopItem.PiggyBank), game.SaleBonusRate), Is.EqualTo((true, 0, 0m)));
    }

    [TestCase(new[] { 0, 0, 0 })]
    [TestCase(new[] { -1, 0, 0, 0 })]
    [TestCase(new[] { 0, 0, 0, 2 })]
    [TestCase(new[] { 4, 0, 0, 0 })]
    public void 단계_수가_다르거나_범위를_넘는_세이브는_거부한다(int[] levels)
    {
        var save = Create().ToSave();
        save.ItemLevels = levels.ToList();
        Assert.That(Game.TryRestore(save, new FakeRandom(), out _), Is.False);
    }
}
