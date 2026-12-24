using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 도감에서 뺀 카드의 바구니 이동과 등록 보너스 반환 검증
public class DexUnregisterTests
{
    private sealed class ZeroRandom : IRandomSource
    {
        public int Next(int exclusiveMax)
        {
            return 0;
        }
    }

    // 1등급 A($1)와 5등급 히트 H($10)를 수록한 한 팩, 등록 보너스 50%, 완성 보너스 10%
    private static Game Create(decimal money = 10m, decimal endingAmount = 1000m)
    {
        var pool = new Dictionary<int, IReadOnlyList<CardCandidate>>
        {
            [1] = new[] { new CardCandidate("A", true) },
            [5] = new[] { new CardCandidate("H", true) }
        };
        var cards = PackCardList.Restore(pool);
        var pack = new GamePack(new PackSlots(new[] { 1, 1, 1, 1 }, 1, 5, 1m), cards, new PackPrice(1m, null));
        return new Game(new[] { pack }, new Dictionary<string, decimal> { ["A"] = 1m, ["H"] = 10m },
            money, 0.5m, 0.1m, 0, new ZeroRandom(), endingAmount, 0);
    }

    // A와 H를 등록하고 남은 A 3장을 판 완성 상태
    private static Game CreateCompleted()
    {
        var game = Create();
        game.TryBuy(0);
        game.TryStartNextPack();
        while (game.IsBusy)
        {
            game.ProcessNext();
        }

        game.Settle();
        return game;
    }

    [Test]
    public void 도감에서_빼면_등록이_풀리고_바구니에_들어간다()
    {
        // 준비: 완성한 도감과 빈 바구니
        var game = CreateCompleted();
        // 실행: A 빼기
        bool isDone = game.TryUnregister("A");
        // 확인: H만 남고 A는 원래 등급의 일반 카드로 바구니에
        var card = game.Dex.SellBasket.Single();
        Assert.That((isDone, game.Dex.IsRegistered("A"), game.Dex.IsRegistered("H"), card.Card.Id, card.Grade, card.IsHit),
            Is.EqualTo((true, false, true, "A", 1, false)));
    }

    [Test]
    public void 히트_카드를_빼면_히트_카드로_바구니에_들어간다()
    {
        // 준비: 완성한 도감
        var game = CreateCompleted();
        // 실행: 히트 카드 빼기
        game.TryUnregister("H");
        // 확인: 등급과 히트 여부 유지
        var card = game.Dex.SellBasket.Single();
        Assert.That((card.Card.Id, card.Grade, card.IsHit), Is.EqualTo(("H", 5, true)));
    }

    [Test]
    public void 도감에서_빼면_등록_보너스만큼_보유금이_줄고_판매액은_그대로다()
    {
        // 준비: 완성한 도감
        var game = CreateCompleted();
        decimal money = game.Money;
        decimal sales = game.TotalSales;
        // 실행: H($10) 빼기
        game.TryUnregister("H");
        // 확인: 50%인 $5만 반환
        Assert.That((game.Money, game.TotalSales), Is.EqualTo((money - 5m, sales)));
    }

    [Test]
    public void 보유금이_보너스와_같으면_뺄_수_있다()
    {
        // 준비: 팩 값만 내고 H 보너스 $5와 A 보너스 $0.5를 받은 뒤 $5만 남긴 판
        var game = CreateWithMoney(5m);
        // 실행·확인: 0까지 반환
        Assert.That((game.TryUnregister("H"), game.Money), Is.EqualTo((true, 0m)));
    }

    [Test]
    public void 보유금이_모자라면_빼지_못하고_상태가_그대로다()
    {
        // 준비: 반환할 $5보다 1센트 모자란 판
        var game = CreateWithMoney(4.99m);
        // 실행: H 빼기
        bool isDone = game.TryUnregister("H");
        // 확인: 보유금과 도감, 바구니 유지
        Assert.That((isDone, game.Money, game.Dex.IsRegistered("H"), game.Dex.SellBasket.Count), Is.EqualTo((false, 4.99m, true, 0)));
    }

    // 완성한 판을 저장해 보유금만 바꾼 뒤 되돌린 판
    private static Game CreateWithMoney(decimal money)
    {
        var save = CreateCompleted().ToSave();
        save.Money = money;
        Game.TryRestore(save, new ZeroRandom(), out var game);
        return game;
    }

    [TestCase(null)]
    [TestCase("없음")]
    public void 등록하지_않은_카드는_뺄_수_없다(string cardId)
    {
        // 준비: 완성한 도감
        var game = CreateCompleted();
        decimal money = game.Money;
        // 실행·확인: 상태 변경 없이 실패
        Assert.That((game.TryUnregister(cardId), game.Money, game.Dex.RegisteredIds.Count, game.Dex.SellBasket.Count), Is.EqualTo((false, money, 2, 0)));
    }

    [Test]
    public void 같은_카드를_두_번_빼면_두_번째는_실패한다()
    {
        // 준비: A를 한 번 뺀 판
        var game = CreateCompleted();
        game.TryUnregister("A");
        // 실행·확인: 바구니에는 한 장만
        Assert.That((game.TryUnregister("A"), game.Dex.SellBasket.Count), Is.EqualTo((false, 1)));
    }

    [Test]
    public void 완성한_팩에서_빼면_완성_보너스가_사라진다()
    {
        // 준비: 완성 보너스 10%
        var game = CreateCompleted();
        decimal before = game.CompletionBonusRate;
        // 실행: A 빼기
        game.TryUnregister("A");
        // 확인: 완성 해제
        Assert.That((before, game.CompletionBonusRate), Is.EqualTo((0.1m, 0m)));
    }

    [Test]
    public void 뺀_카드는_다시_나오면_등록할_수_있다()
    {
        // 준비: A를 뺀 뒤 새 팩 개봉
        var game = CreateCompleted();
        game.TryUnregister("A");
        game.TryBuy(0);
        // 실행: 첫 카드 A 공개
        game.TryStartNextPack();
        // 확인: 빈칸에 다시 등록 가능
        Assert.That(game.CanRegisterNextCard, Is.True);
    }

    [Test]
    public void 바구니가_가득_찬_뒤_빼면_자동_판매_대상이다()
    {
        // 준비: 바구니 15장
        var game = CreateCompleted();
        for (int i = 0; i < Game.MaxBasketCards; i++)
        {
            game.Dex.AddToSellBasket(new OpenedCard(new CardCandidate("A", true), 1, false));
        }

        // 실행: 16번째로 들어가는 A 빼기
        game.TryUnregister("A");
        // 확인: 상한 초과
        Assert.That(game.IsBasketOverLimit, Is.True);
    }

    [Test]
    public void 클리어한_판에서는_뺄_수_없다()
    {
        // 준비: 목표 $1를 넘긴 판
        var game = Create(endingAmount: 1m);
        game.TryBuy(0);
        game.TryStartNextPack();
        while (game.IsBusy)
        {
            game.ProcessNext();
        }

        game.Settle();
        // 실행·확인: 종료한 판의 도감 유지
        Assert.That((game.CanPlay, game.TryUnregister("A"), game.Dex.RegisteredIds.Count), Is.EqualTo((false, false, 2)));
    }

    [Test]
    public void 뺀_상태를_저장하고_되돌릴_수_있다()
    {
        // 준비: H를 뺀 판
        var game = CreateCompleted();
        game.TryUnregister("H");
        // 실행: 저장과 복원
        bool isRestored = Game.TryRestore(game.ToSave(), new ZeroRandom(), out var restored);
        // 확인: 도감 1장과 바구니의 H
        Assert.That((isRestored, restored.Dex.RegisteredIds.Single(), restored.Dex.SellBasket.Single().Card.Id, restored.Money),
            Is.EqualTo((true, "A", "H", game.Money)));
    }
}
