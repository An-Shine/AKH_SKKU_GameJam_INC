using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 카드 처리 중인 판의 저장과 복원 테스트
public class GameSaveProcessingTests
{
    // 히트 판정에는 9999, 카드 고르기에는 정한 순서의 값(없으면 0)을 주고 횟수를 세는 가짜 난수
    private sealed class FakeRandom : IRandomSource
    {
        private readonly Queue<int> _picks;

        public FakeRandom(params int[] picks)
        {
            _picks = new Queue<int>(picks);
        }

        public int CallCount { get; private set; }

        public int Next(int maxExclusive)
        {
            // 히트 판정 해상도로 두 용도 구분
            CallCount++;
            if (maxExclusive == PackOpener.HitRollResolution)
            {
                return 9999;
            }
            return _picks.Count > 0 ? _picks.Dequeue() : 0;
        }
    }

    private static GamePack CreatePack(string prefix, decimal price, decimal? unlockCost, params CardCandidate[] firstGrade)
    {
        // 1등급은 받은 카드, 2~6등급은 {prefix}-g{등급} 한 장씩 수록
        var cardsByGrade = new Dictionary<int, IReadOnlyList<CardCandidate>> { [1] = firstGrade };
        for (int grade = 2; grade <= 6; grade++)
        {
            cardsByGrade[grade] = new[] { new CardCandidate($"{prefix}-g{grade}", true) };
        }
        return new GamePack(new PackSlots(new[] { 1, 1, 2, 3 }, 4, 6, 0.03m), PackCardList.Restore(cardsByGrade),
            new PackPrice(price, unlockCost));
    }

    private static Game CreateGame(decimal startingMoney = 5m, decimal fifthGradeValue = 2.37m, decimal salesEndingAmount = 100m,
        bool firstCardHasImage = true, params int[] picks)
    {
        // 5등급 시세만 따로 정한 팩 세 개
        var packs = new[]
        {
            CreatePack("A", 1.00m, null, new CardCandidate("A2", firstCardHasImage), new CardCandidate("A1", true), new CardCandidate("A3", true)),
            CreatePack("B", 4.50m, 0m, new CardCandidate("B1", true), new CardCandidate("B2", true)),
            CreatePack("C", 20m, 50m, new CardCandidate("C1", true))
        };
        var values = packs.SelectMany(pack => Enumerable.Range(1, 6)
            .SelectMany(grade => pack.Cards.CardsOf(grade).Select(card => (card.Id, Grade: grade))))
            .ToDictionary(card => card.Id, card => card.Grade == 5 ? fifthGradeValue : 1m);

        // 등록 0.5, 완성 0.1, 보관 가중치 0.01, 튜토리얼 1번, 자동 처리 2번
        return new Game(packs, values, startingMoney, 0.5m, 0.1m, 0.01m, 1, new FakeRandom(picks), salesEndingAmount, 2);
    }

    private static Game Restore(GameSave save)
    {
        // 저장 데이터로 새 판 복원
        Game.TryRestore(save, new FakeRandom(), out var restored);
        return restored;
    }

    private static Game RoundTrip(Game game)
    {
        // 저장한 데이터로 바로 복원
        return Restore(game.ToSave());
    }

    private static void BuyAndOpen(Game game, int packIndex)
    {
        // 팩 하나를 사서 바로 열기
        game.TryBuy(packIndex);
        game.TryStartNextPack();
    }

    private static bool[] Process(Game game, int count)
    {
        // 정한 횟수만큼 처리하고 반환값 모으기
        var results = new bool[count];
        for (int index = 0; index < count; index++)
        {
            results[index] = game.TryProcessNextCard();
        }
        return results;
    }

    private static Game CreateTwoProcessedGame(int packIndex = 0, bool firstCardHasImage = true)
    {
        // 팩 하나를 열고 5장 중 2장 처리
        var game = CreateGame(firstCardHasImage: firstCardHasImage);
        BuyAndOpen(game, packIndex);
        Process(game, 2);
        return game;
    }

    private static Game CreatePendingHitGame(decimal startingMoney = 5m)
    {
        // 1번 팩의 5장을 처리해 튜토리얼 히트 B-g6 선택 대기
        var game = CreateGame(startingMoney);
        BuyAndOpen(game, 1);
        Process(game, 5);
        return game;
    }

    private static Game CreateSalesEndingGame()
    {
        // 바구니에 A-g5 1장을 두고 0번 팩의 2장 처리
        var game = CreateGame(fifthGradeValue: 2.00m, salesEndingAmount: 3m);
        var card = new OpenedCard(new CardCandidate("A-g5", true), 5, false);
        game.Dex.Receive(0, card, 2.00m, 0.5m);
        game.Dex.Receive(0, card, 2.00m, 0.5m);
        BuyAndOpen(game, 0);
        Process(game, 2);

        // 처리 중 정산으로 판매 목표 3.00 도달
        game.Settle();
        return game;
    }

    private static Game CreateDexEndingGame()
    {
        // A1만 빼고 모든 수록 카드 등록
        var game = CreateGame(picks: new[] { 0, 1 });
        for (int packIndex = 0; packIndex < game.Packs.Count; packIndex++)
        {
            for (int grade = 1; grade <= 6; grade++)
            {
                foreach (var card in game.Packs[packIndex].Cards.CardsOf(grade).Where(card => card.Id != "A1"))
                {
                    game.Dex.Receive(packIndex, new OpenedCard(card, grade, false), 1m, 0.5m);
                }
            }
        }

        // 0번 팩의 두 번째 카드 A1로 도감 완성
        BuyAndOpen(game, 0);
        Process(game, 2);
        return game;
    }

    [Test]
    public void 팩_1번을_처리하는_중이면_복원한_처리_중인_팩은_1번이다()
    {
        // 준비: 1번 팩의 2장을 처리한 판
        var game = CreateTwoProcessedGame(1);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 1번 팩
        Assert.That(restored.ActivePackIndex, Is.EqualTo(1));
    }

    [Test]
    public void 카드_2장을_처리했으면_복원한_뽑힌_카드의_ID와_순서가_같다()
    {
        // 준비: 2장 처리한 판
        var game = CreateTwoProcessedGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 뽑힌 순서의 카드 ID
        Assert.That(restored.ActiveCards.Select(card => card.Card.Id), Is.EqualTo(new[] { "A2", "A2", "A-g2", "A-g3", "A-g4" }));
    }

    [Test]
    public void 카드_2장을_처리했으면_복원한_뽑힌_카드의_등급이_같다()
    {
        // 준비: 2장 처리한 판
        var game = CreateTwoProcessedGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 뽑힌 순서의 등급
        Assert.That(restored.ActiveCards.Select(card => card.Grade), Is.EqualTo(new[] { 1, 1, 2, 3, 4 }));
    }

    [Test]
    public void 다섯_번째만_히트인_팩을_처리하는_중이면_복원한_히트_여부가_같다()
    {
        // 준비: 튜토리얼 히트가 든 1번 팩의 2장을 처리한 판
        var game = CreateTwoProcessedGame(1);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 5번째만 true
        Assert.That(restored.ActiveCards.Select(card => card.IsHit), Is.EqualTo(new[] { false, false, false, false, true }));
    }

    [Test]
    public void 카드_2장을_처리했으면_복원한_처리한_장수는_2다()
    {
        // 준비: 2장 처리한 판
        var game = CreateTwoProcessedGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 처리한 장수 2
        Assert.That(restored.NextCardIndex, Is.EqualTo(2));
    }

    [Test]
    public void 카드_2장을_처리한_판을_복원하면_남은_3장이_모두_처리된다()
    {
        // 준비: 2장 처리하고 복원한 판
        var restored = RoundTrip(CreateTwoProcessedGame());

        // 실행: 3번 처리
        var results = Process(restored, 3);

        // 확인: 모두 true
        Assert.That(results, Is.EqualTo(new[] { true, true, true }));
    }

    [Test]
    public void 복원한_판에서_남은_3장을_처리하면_유휴가_된다()
    {
        // 준비: 2장 처리하고 복원한 판
        var restored = RoundTrip(CreateTwoProcessedGame());

        // 실행: 3번 처리
        Process(restored, 3);

        // 확인: 처리 중 아님
        Assert.That(restored.IsBusy, Is.EqualTo(false));
    }

    [Test]
    public void 복원한_판에서_남은_3장을_처리해도_난수를_쓰지_않는다()
    {
        // 준비: 횟수를 세는 난수로 복원한 판
        var random = new FakeRandom();
        Game.TryRestore(CreateTwoProcessedGame().ToSave(), random, out var restored);

        // 실행: 3번 처리
        Process(restored, 3);

        // 확인: 난수 호출 0번
        Assert.That(random.CallCount, Is.EqualTo(0));
    }

    [Test]
    public void 히트_선택_대기_중이면_복원한_대기_카드는_같은_카드다()
    {
        // 준비: B-g6 선택 대기 판
        var game = CreatePendingHitGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: B-g6 대기
        Assert.That(restored.Dex.PendingHit?.Card.Id, Is.EqualTo("B-g6"));
    }

    [Test]
    public void 히트_선택_대기_중이면_복원한_대기_카드의_출처는_1번_팩이다()
    {
        // 준비: 1번 팩에서 나온 히트 선택 대기 판
        var game = CreatePendingHitGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 출처 1번 팩
        Assert.That(restored.Dex.PendingHitPackIndex, Is.EqualTo(1));
    }

    [Test]
    public void 히트_선택_대기_판을_복원하면_다음_카드를_처리하지_않는다()
    {
        // 준비: 히트 선택 대기로 복원한 판
        var restored = RoundTrip(CreatePendingHitGame());

        // 실행: 다음 카드 처리
        bool processed = restored.TryProcessNextCard();

        // 확인: 처리 거부
        Assert.That(processed, Is.EqualTo(false));
    }

    [Test]
    public void 예약이_남은_히트_선택_대기_판을_복원하면_다음_팩을_열지_않는다()
    {
        // 준비: 0번 팩 예약을 남기고 히트 선택 대기로 복원한 판
        var game = CreatePendingHitGame(6m);
        game.TryBuy(0);
        var restored = RoundTrip(game);

        // 실행: 다음 팩 열기
        bool started = restored.TryStartNextPack();

        // 확인: 개봉 거부
        Assert.That(started, Is.EqualTo(false));
    }

    [Test]
    public void 히트_선택_대기_판을_복원해_보관을_고르면_성공한다()
    {
        // 준비: 히트 선택 대기로 복원한 판
        var restored = RoundTrip(CreatePendingHitGame());

        // 실행: 보관 선택
        bool resolved = restored.TryResolveHit(true);

        // 확인: 선택 성공
        Assert.That(resolved, Is.EqualTo(true));
    }

    [Test]
    public void 히트_선택_대기_판을_복원해_보관을_고르면_출처_팩의_보관_수가_0에서_1이_된다()
    {
        // 준비: 히트 선택 대기로 복원한 판
        var restored = RoundTrip(CreatePendingHitGame());
        int before = restored.Dex.KeptCount(1);

        // 실행: 보관 선택
        restored.TryResolveHit(true);

        // 확인: 1번 팩 보관 수 0 → 1
        Assert.That((before, restored.Dex.KeptCount(1)), Is.EqualTo((0, 1)));
    }

    [Test]
    public void 히트_선택_대기_판을_복원해_보관을_고르면_대기가_풀린다()
    {
        // 준비: 히트 선택 대기로 복원한 판
        var restored = RoundTrip(CreatePendingHitGame());

        // 실행: 보관 선택
        restored.TryResolveHit(true);

        // 확인: 대기 없음
        Assert.That(restored.Dex.PendingHit, Is.EqualTo(null));
    }

    [Test]
    public void 히트_선택_대기_판을_복원해_판매를_고르면_바구니_마지막에_담긴다()
    {
        // 준비: 히트 선택 대기로 복원한 판
        var restored = RoundTrip(CreatePendingHitGame());

        // 실행: 판매 선택
        restored.TryResolveHit(false);

        // 확인: 마지막 카드 B-g6
        Assert.That(restored.Dex.SellBasket.LastOrDefault().Card.Id, Is.EqualTo("B-g6"));
    }

    [Test]
    public void 처리_중_정산으로_판매_목표에_닿았으면_복원한_판매_엔딩_기록은_true다()
    {
        // 준비: 판매 엔딩 판
        var game = CreateSalesEndingGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 판매 엔딩 달성
        Assert.That(restored.Progress.SalesEndingAchieved, Is.EqualTo(true));
    }

    [Test]
    public void 처리_중_정산으로_판매_목표에_닿았어도_복원한_판은_클리어가_아니다()
    {
        // 준비: 판매 엔딩 판
        var game = CreateSalesEndingGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 클리어 전
        Assert.That(restored.Progress.HasCleared, Is.EqualTo(false));
    }

    [Test]
    public void 처리_중_정산으로_판매_목표에_닿았어도_복원한_모드는_Playing이다()
    {
        // 준비: 판매 엔딩 판
        var game = CreateSalesEndingGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 진행 중
        Assert.That(restored.Progress.Mode, Is.EqualTo(GameMode.Playing));
    }

    [Test]
    public void 판매_엔딩_판을_복원해_남은_3장을_모두_처리하면_클리어한다()
    {
        // 준비: 판매 엔딩을 달성하고 복원한 판
        var restored = RoundTrip(CreateSalesEndingGame());

        // 실행: 3번 처리
        Process(restored, 3);

        // 확인: 클리어
        Assert.That(restored.Progress.HasCleared, Is.EqualTo(true));
    }

    [Test]
    public void 판매_엔딩_판을_복원해_남은_3장을_모두_처리하면_모드는_Ended다()
    {
        // 준비: 판매 엔딩을 달성하고 복원한 판
        var restored = RoundTrip(CreateSalesEndingGame());

        // 실행: 3번 처리
        Process(restored, 3);

        // 확인: 종료
        Assert.That(restored.Progress.Mode, Is.EqualTo(GameMode.Ended));
    }

    [Test]
    public void 처리_중_도감을_완성했으면_복원한_도감_엔딩_기록은_true다()
    {
        // 준비: 도감 엔딩 판
        var game = CreateDexEndingGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 도감 엔딩 달성
        Assert.That(restored.Progress.DexEndingAchieved, Is.EqualTo(true));
    }

    [Test]
    public void 처리_중_도감을_완성했어도_복원한_판은_클리어가_아니다()
    {
        // 준비: 도감 엔딩 판
        var game = CreateDexEndingGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 클리어 전
        Assert.That(restored.Progress.HasCleared, Is.EqualTo(false));
    }

    [Test]
    public void 판매_엔딩_판을_복원해_남은_3장_중_2장만_처리하면_클리어가_아니다()
    {
        // 준비: 판매 엔딩을 달성하고 복원한 판
        var restored = RoundTrip(CreateSalesEndingGame());

        // 실행: 2번 처리
        Process(restored, 2);

        // 확인: 클리어 전
        Assert.That(restored.Progress.HasCleared, Is.EqualTo(false));
    }

    [Test]
    public void 도감_엔딩만_달성했으면_복원한_판매_엔딩_기록은_false다()
    {
        // 준비: 도감 엔딩 판
        var game = CreateDexEndingGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 판매 엔딩 미달성
        Assert.That(restored.Progress.SalesEndingAchieved, Is.EqualTo(false));
    }

    [Test]
    public void 판매_엔딩만_달성했으면_복원한_도감_엔딩_기록은_false다()
    {
        // 준비: 판매 엔딩 판
        var game = CreateSalesEndingGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 도감 엔딩 미달성
        Assert.That(restored.Progress.DexEndingAchieved, Is.EqualTo(false));
    }

    [Test]
    public void 팩을_열기만_한_판을_복원하면_첫_카드를_처리한다()
    {
        // 준비: 0번 팩을 열기만 하고 복원한 판
        var game = CreateGame();
        BuyAndOpen(game, 0);
        var restored = RoundTrip(game);

        // 실행: 첫 카드 처리
        bool processed = restored.TryProcessNextCard();

        // 확인: 처리 성공
        Assert.That(processed, Is.EqualTo(true));
    }

    [Test]
    public void 복원한_판에서_신규_카드를_처리하면_보유금은_4점50에서_5가_된다()
    {
        // 준비: 2장 처리하고 복원한 판
        var restored = RoundTrip(CreateTwoProcessedGame());
        decimal before = restored.Money;

        // 실행: 신규 A-g2 처리
        restored.TryProcessNextCard();

        // 확인: 등록 보너스 0.50 반영
        Assert.That((before, restored.Money), Is.EqualTo((4.50m, 5.00m)));
    }

    [Test]
    public void 예약이_남은_처리_중인_판을_복원하면_다음_팩을_열지_않는다()
    {
        // 준비: 0번 팩을 2번 사서 하나만 열고 2장 처리한 뒤 복원한 판
        var game = CreateGame();
        game.TryBuy(0);
        BuyAndOpen(game, 0);
        Process(game, 2);
        var restored = RoundTrip(game);

        // 실행: 다음 팩 열기
        bool started = restored.TryStartNextPack();

        // 확인: 개봉 거부
        Assert.That(started, Is.EqualTo(false));
    }

    [Test]
    public void 다섯_장을_모두_처리해_유휴면_복원한_판도_유휴다()
    {
        // 준비: 0번 팩의 5장을 모두 처리한 판
        var game = CreateGame();
        BuyAndOpen(game, 0);
        Process(game, 5);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 처리 중 아님
        Assert.That(restored.IsBusy, Is.EqualTo(false));
    }

    [Test]
    public void 뽑힌_첫_카드에_이미지가_없으면_복원한_첫_카드도_이미지가_없다()
    {
        // 준비: 이미지 없는 A2를 뽑아 2장 처리한 판
        var game = CreateTwoProcessedGame(firstCardHasImage: false);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 첫 카드가 있고 이미지 없음
        Assert.That(restored.ActiveCards.Take(1).Select(card => card.Card.HasImage), Is.EqualTo(new[] { false }));
    }

    [Test]
    public void 저장한_뒤_원래_판에서_더_처리해도_복원한_처리한_장수는_2다()
    {
        // 준비: 2장 처리한 순간의 저장 데이터
        var game = CreateTwoProcessedGame();
        var save = game.ToSave();

        // 실행: 원래 판에서 1장 더 처리한 뒤 복원
        game.TryProcessNextCard();
        var restored = Restore(save);

        // 확인: 저장한 순간의 2장
        Assert.That(restored.NextCardIndex, Is.EqualTo(2));
    }

    [Test]
    public void 복원한_뒤_저장_데이터의_뽑힌_카드를_비워도_복원한_판은_5장이다()
    {
        // 준비: 2장 처리한 판의 복원
        var save = CreateTwoProcessedGame().ToSave();
        var restored = Restore(save);

        // 실행: 저장 데이터의 목록 비우기 (저장되지 않은 목록은 확인 단계에서 실패)
        save.ActiveCards?.Clear();

        // 확인: 복원한 판의 5장 유지
        Assert.That(restored.ActiveCards.Count, Is.EqualTo(5));
    }

    [Test]
    public void 히트_대기가_없는_판을_복원해_보관을_고르면_실패한다()
    {
        // 준비: 히트 대기 없이 2장 처리하고 복원한 판
        var restored = RoundTrip(CreateTwoProcessedGame());

        // 실행: 보관 선택
        bool resolved = restored.TryResolveHit(true);

        // 확인: 선택 거부
        Assert.That(resolved, Is.EqualTo(false));
    }
}
