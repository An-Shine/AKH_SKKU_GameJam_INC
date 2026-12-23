using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 저장 데이터의 JSON 왕복 테스트
public class SaveJsonTests
{
    // 늘 0을 주는 가짜 난수
    private sealed class ZeroRandom : IRandomSource
    {
        public int Next(int maxExclusive)
        {
            return 0;
        }
    }

    private static Game CreateGame()
    {
        // 빌드 기본값 기획과 등급마다 후보 60장으로 만든 새 판
        var candidates = Enumerable.Range(1, 8).ToDictionary(grade => grade, grade => (IReadOnlyList<CardCandidate>)Enumerable.Range(1, 60)
            .Select(number => new CardCandidate($"g{grade}-{number:00}", true)).ToArray());
        NewGameDraft.TryCreate(SpecParser.Parse(null, null, null, null), candidates, new ZeroRandom(), out var draft);
        return draft.Complete(Enumerable.Range(5, 4).SelectMany(grade => draft.CardPoolByGrade[grade]).ToDictionary(card => card.Id, card => 2.00m));
    }

    private static Game CreateProcessingGame()
    {
        // 중복 카드 한 장을 바구니에 담고 팩 3개를 사서 첫 팩의 2장 처리
        var game = CreateGame();
        var card = new OpenedCard(game.Packs[0].Cards.CardsOf(1)[0], 1, false);
        game.Dex.Receive(game.Packs[0].Cards, card);
        game.Dex.Receive(game.Packs[0].Cards, card);
        for (var i = 0; i < 3; i++)
        {
            game.TryBuy(0);
        }
        game.TryStartNextPack();
        game.ProcessNext();
        game.ProcessNext();
        return game;
    }

    private static GameSave RoundTrip(GameSave save)
    {
        // JSON으로 바꿨다가 되돌리기
        SaveJson.TryRead(SaveJson.Write(save), out var read);
        return read;
    }

    private static Game Restore(GameSave save)
    {
        // 저장 데이터로 판 복원
        Game.TryRestore(save, new ZeroRandom(), out var game);
        return game;
    }

    [Test]
    public void 처리_중인_판을_왕복하면_보유금과_예약과_도감과_바구니와_처리한_장수가_같다()
    {
        // 준비: 값이 모두 비어 있지 않은 처리 중인 판
        var game = CreateProcessingGame();
        Assume.That(game.Reservations.Count > 0 && game.Dex.SellBasket.Count > 0 && game.NextCardIndex == 2);

        // 실행: 왕복한 데이터로 복원
        var restored = Restore(RoundTrip(game.ToSave()));

        // 확인: 진행 상태 다섯 값
        Assert.That((restored.Money, string.Join(",", restored.Reservations), string.Join(",", restored.Dex.RegisteredIds.OrderBy(id => id)),
                string.Join(",", restored.Dex.SellBasket.Select(card => card.Card.Id)), restored.NextCardIndex),
            Is.EqualTo((game.Money, string.Join(",", game.Reservations), string.Join(",", game.Dex.RegisteredIds.OrderBy(id => id)),
                string.Join(",", game.Dex.SellBasket.Select(card => card.Card.Id)), game.NextCardIndex)));
    }

    [Test]
    public void 왕복한_데이터로_복원한_판을_다시_저장하면_처음_JSON과_같다()
    {
        // 준비: 처리 중인 판의 JSON
        var json = SaveJson.Write(CreateProcessingGame().ToSave());

        // 실행: 되돌려 복원한 뒤 다시 저장
        SaveJson.TryRead(json, out var save);
        var again = SaveJson.Write(Restore(save).ToSave());

        // 확인: 빠진 항목 없음
        Assert.That(again, Is.EqualTo(json));
    }

    [Test]
    public void 소수_시세와_큰_보유금은_왕복해도_정확히_같다()
    {
        // 준비: 센트보다 작은 자리가 있는 시세와 큰 보유금
        var save = CreateGame().ToSave();
        var cardId = save.CardValues.Keys.First();
        save.CardValues[cardId] = 2.375m;
        save.Money = 1234567.89m;

        // 실행: 왕복
        var read = RoundTrip(save);

        // 확인: 두 값
        Assert.That((read.CardValues[cardId], read.Money), Is.EqualTo((2.375m, 1234567.89m)));
    }

    [Test]
    public void 첫_팩의_해금_금액과_최고_카드가_없으면_왕복해도_없다()
    {
        // 실행: 새 판 왕복
        var read = RoundTrip(CreateGame().ToSave());

        // 확인: 두 값 모두 null
        Assert.That((read.Packs[0].UnlockCost, read.BestCard), Is.EqualTo(((decimal?)null, (BestCardSave)null)));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("3")]
    [TestCase("{\"Version\":1,\"Money\":")]
    [TestCase("{\"Version\":\"하나\"}")]
    [TestCase("{\"Version\":99999999999}")]
    [TestCase("{\"Money\":1e40}")]
    [TestCase("{\"Packs\":7}")]
    [TestCase("<html></html>")]
    public void JSON_모양이_아니면_예외_없이_실패다(string json)
    {
        // 실행과 확인: false
        Assert.That(SaveJson.TryRead(json, out _), Is.False);
    }

    [Test]
    public void 저장_버전이_빠지면_읽혀도_복원에_실패한다()
    {
        // 준비: 버전 항목만 지운 JSON
        var json = SaveJson.Write(CreateGame().ToSave());
        var withoutVersion = json.Replace("\"Version\":2,", "");
        Assume.That(withoutVersion, Is.Not.EqualTo(json));

        // 실행: 되돌리기
        SaveJson.TryRead(withoutVersion, out var save);

        // 확인: 복원 실패
        Assert.That(Game.TryRestore(save, new ZeroRandom(), out _), Is.False);
    }

    [Test]
    public void 모르는_항목이_더_있어도_무시하고_복원한다()
    {
        // 준비: 모르는 항목을 앞에 넣은 JSON
        var json = "{\"NewThing\":{\"a\":[1]}," + SaveJson.Write(CreateGame().ToSave()).Substring(1);

        // 실행: 되돌리기
        SaveJson.TryRead(json, out var save);

        // 확인: 복원 성공
        Assert.That(Game.TryRestore(save, new ZeroRandom(), out _), Is.True);
    }

    [Test]
    public void 되돌린_가격표는_대소문자가_다른_카드_ID를_찾지_못한다()
    {
        // 실행: 왕복
        var read = RoundTrip(CreateGame().ToSave());

        // 확인: 소문자 ID만 있음
        Assert.That((read.CardValues.ContainsKey("g1-01"), read.CardValues.ContainsKey("G1-01")), Is.EqualTo((true, false)));
    }
}
