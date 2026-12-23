using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 레전더리·미스틱 팩이 아직 안 나온 카드부터 주는 규칙과 저장·복원 테스트
public class GameNoRepeatTests
{
    private const int MysticIndex = 4;

    // 히트는 늘 놓치고 후보의 첫 카드를 고르는 가짜 난수
    private sealed class FirstRandom : IRandomSource
    {
        public int Next(int maxExclusive)
        {
            return maxExclusive == PackOpener.HitRollResolution ? maxExclusive - 1 : 0;
        }
    }

    private static Game Create(int cardCount)
    {
        // 다섯 팩 모두 1등급 cardCount장과 히트 한 장
        var packs = Enumerable.Range(0, 5).Select(index => new GamePack(new PackSlots(new[] { 1 }, 1, 3, 0.03m, 5),
            PackCardList.Restore(new Dictionary<int, IReadOnlyList<CardCandidate>>
            {
                [1] = Enumerable.Range(0, cardCount).Select(number => new CardCandidate($"{index}-{number}", true)).ToArray(),
                [3] = new[] { new CardCandidate($"{index}-H", true) }
            }), new PackPrice(1m, index == 0 ? (decimal?)null : 0m))).ToArray();
        var values = packs.SelectMany(pack => pack.Cards.CardsOf(1).Concat(pack.Cards.CardsOf(3))).ToDictionary(card => card.Id, card => 1m);
        return new Game(packs, values, 100m, 0.5m, 0.1m, 1, new FirstRandom(), 100000m, 1);
    }

    private static string[] Open(Game game, int packIndex, bool register = false)
    {
        // 팩 하나를 사서 끝까지 처리하고 나온 카드 ID 반환
        game.TryBuy(packIndex);
        game.TryStartNextPack();
        var ids = game.ActiveCards.Select(card => card.Card.Id).ToArray();
        while (game.TryProcessNextCard(register))
        {
        }

        return ids;
    }

    private static Game Reload(GameSave save)
    {
        Assert.That(Game.TryRestore(save, new FirstRandom(), out var game), Is.True);
        return game;
    }

    [TestCase(MysticIndex, 10)]
    [TestCase(MysticIndex - 1, 10)]
    [TestCase(MysticIndex - 2, 1)]
    public void 레전더리와_미스틱_팩만_두_번_열어도_카드가_겹치지_않는다(int packIndex, int expected)
    {
        var game = Create(10);
        var ids = Open(game, packIndex).Concat(Open(game, packIndex));
        Assert.That(ids.Distinct().Count(), Is.EqualTo(expected));
    }

    [Test]
    public void 모두_나오면_처음부터_다시_나온다()
    {
        // 7장 중 5장을 연 뒤 남은 2장이 먼저 나오고 다시 첫 카드부터
        var game = Create(7);
        Open(game, MysticIndex);
        Assert.That(Open(game, MysticIndex), Is.EqualTo(new[] { "4-5", "4-6", "4-0", "4-1", "4-2" }));
    }

    [Test]
    public void 이어해도_나온_카드를_기억한다()
    {
        var game = Create(10);
        var before = Open(game, MysticIndex);
        Assert.That(Open(Reload(game.ToSave()), MysticIndex).Intersect(before), Is.Empty);
    }

    [Test]
    public void 기록이_없던_세이브는_등록한_카드를_나온_것으로_친다()
    {
        // 준비: 5장을 등록하고 기록을 지운 세이브
        var game = Create(10);
        var before = Open(game, MysticIndex, true);
        var save = game.ToSave();
        save.DrawnIds = null;
        Assert.That(Open(Reload(save), MysticIndex).Intersect(before), Is.Empty);
    }

    [Test]
    public void 수록하지_않은_카드가_기록된_세이브는_거부한다()
    {
        var save = Create(10).ToSave();
        save.DrawnIds = new List<string> { "없는 카드" };
        Assert.That(Game.TryRestore(save, new FirstRandom(), out _), Is.False);
    }
}
