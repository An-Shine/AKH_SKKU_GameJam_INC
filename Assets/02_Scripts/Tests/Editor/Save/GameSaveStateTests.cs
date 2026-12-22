using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 유휴 상태 판의 진행 상태 저장과 복원 테스트
public class GameSaveStateTests
{
    // 히트 판정에는 정한 값, 카드 고르기에는 0을 주는 가짜 난수
    private sealed class FixedRandom : IRandomSource
    {
        private readonly int _hitRoll;

        public FixedRandom(int hitRoll)
        {
            _hitRoll = hitRoll;
        }

        public int Next(int maxExclusive)
        {
            // 히트 판정 해상도로 두 용도 구분
            return maxExclusive == PackOpener.HitRollResolution ? _hitRoll : 0;
        }
    }

    private const int NoHitRoll = 9999;

    private static readonly OpenedCard FifthGradeCard = new OpenedCard(new CardCandidate("A-g5", true), 5, false);
    private static readonly OpenedCard FirstPackHit = new OpenedCard(new CardCandidate("A-g6", true), 6, true);
    private static readonly OpenedCard SecondPackHit = new OpenedCard(new CardCandidate("B-g6", true), 6, true);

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

    private static Game CreateGame(decimal startingMoney = 5m, decimal firstPrice = 1.00m, decimal secondUnlockCost = 9.13m,
        decimal fifthGradeValue = 2.37m, decimal sixthGradeValue = 1m, bool firstCardHasImage = true)
    {
        // 등급별 시세를 정한 팩 세 개
        var packs = new[]
        {
            CreatePack("A", firstPrice, null, new CardCandidate("A2", firstCardHasImage), new CardCandidate("A1", true), new CardCandidate("A3", true)),
            CreatePack("B", 4.50m, secondUnlockCost, new CardCandidate("B1", true), new CardCandidate("B2", true)),
            CreatePack("C", 20m, 50m, new CardCandidate("C1", true))
        };
        var values = packs.SelectMany(pack => Enumerable.Range(1, 6)
            .SelectMany(grade => pack.Cards.CardsOf(grade).Select(card => (card.Id, Grade: grade))))
            .ToDictionary(card => card.Id, card => card.Grade == 5 ? fifthGradeValue : card.Grade == 6 ? sixthGradeValue : 1m);

        // 등록 0.5, 완성 0.1, 보관 가중치 0.01, 튜토리얼 1번, 판매 엔딩 100, 자동 처리 2번
        return new Game(packs, values, startingMoney, 0.5m, 0.1m, 0.01m, 1, new FixedRandom(NoHitRoll), 100m, 2);
    }

    private static Game Restore(GameSave save, int hitRoll = NoHitRoll)
    {
        // 저장 데이터로 새 판 복원
        Game.TryRestore(save, new FixedRandom(hitRoll), out var restored);
        return restored;
    }

    private static Game RoundTrip(Game game, int hitRoll = NoHitRoll)
    {
        // 저장한 데이터로 바로 복원
        return Restore(game.ToSave(), hitRoll);
    }

    private static void Receive(Game game, int packIndex, OpenedCard card)
    {
        // 돈을 바꾸지 않고 도감과 바구니로만 분류
        game.Dex.Receive(packIndex, card, 1m, 0.5m);
    }

    private static void ReceiveHit(Game game, int packIndex, OpenedCard card, bool keep)
    {
        // 히트 카드를 받고 바로 보관 또는 판매 선택
        Receive(game, packIndex, card);
        game.Dex.TryResolveHit(keep);
    }

    private static void PutFifthGradeInBasket(Game game)
    {
        // 등록 뒤 중복 한 장으로 바구니에 A-g5 한 장 추가
        Receive(game, 0, FifthGradeCard);
        Receive(game, 0, FifthGradeCard);
    }

    private static void OpenAndFinishPack(Game game)
    {
        // 다음 예약을 열고 히트는 보관하며 유휴까지 처리
        game.TryStartNextPack();
        while (game.IsBusy)
        {
            if (!game.TryProcessNextCard())
            {
                game.TryResolveHit(true);
            }
        }
    }

    private static Game CreateGameWithThreeReservations()
    {
        // 보유금 7.00으로 0번, 1번, 0번 순서 구매
        var game = CreateGame(startingMoney: 7.00m, secondUnlockCost: 0m);
        game.TryBuy(0);
        game.TryBuy(1);
        game.TryBuy(0);
        return game;
    }

    private static Game CreateGameWithMixedBasket()
    {
        // 바구니를 A-g5, 판매한 히트 B-g6, A-g5 순서로 채우기
        var game = CreateGame();
        PutFifthGradeInBasket(game);
        ReceiveHit(game, 1, SecondPackHit, false);
        Receive(game, 0, FifthGradeCard);
        return game;
    }

    private static Game CreateGameWithTutorialHit()
    {
        // 시세 9인 튜토리얼 히트 B-g6을 뽑고 처리까지 완료
        var game = CreateGame(secondUnlockCost: 0m, sixthGradeValue: 9m);
        game.TryBuy(1);
        OpenAndFinishPack(game);
        return game;
    }

    [Test]
    public void 시세_56점78을_정산하고_44점44인_팩을_샀으면_복원한_보유금은_12점34다()
    {
        // 준비: 보유금 0에서 56.78을 정산하고 44.44 결제
        var game = CreateGame(startingMoney: 0m, firstPrice: 44.44m, fifthGradeValue: 56.78m);
        PutFifthGradeInBasket(game);
        game.Settle();
        game.TryBuy(0);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 보유금 12.34
        Assert.That(restored.Money, Is.EqualTo(12.34m));
    }

    [Test]
    public void 시세_56점78인_카드를_정산했으면_복원한_누적_판매액은_56점78이다()
    {
        // 준비: 바구니의 56.78 카드 1장 정산
        var game = CreateGame(fifthGradeValue: 56.78m);
        PutFifthGradeInBasket(game);
        game.Settle();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 누적 판매액 56.78
        Assert.That(restored.TotalSales, Is.EqualTo(56.78m));
    }

    [Test]
    public void 간격_10초에서_3점5초가_지났으면_복원한_이월_시간은_3점5초다()
    {
        // 준비: 지급 간격 10초에서 3.5초 경과
        var game = CreateGame();
        game.Tick(3.5m, new PassiveIncomeSpec(10m, 1.00m, Array.Empty<PassiveIncomeTier>()));

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 이월 3.5초
        Assert.That(restored.IncomeRemainderSeconds, Is.EqualTo(3.5m));
    }

    [Test]
    public void 팩을_0번_1번_0번_순서로_샀으면_복원한_예약_순서가_같다()
    {
        // 준비: 0번, 1번, 0번 순서의 예약
        var game = CreateGameWithThreeReservations();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 같은 순서
        Assert.That(restored.Reservations, Is.EqualTo(new[] { 0, 1, 0 }));
    }

    [Test]
    public void 예약_3개를_결제하고_0점50이_남았으면_복원한_보유금은_0점50이다()
    {
        // 준비: 7.00에서 6.50을 결제한 판
        var game = CreateGameWithThreeReservations();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 다시 결제하지 않은 0.50
        Assert.That(restored.Money, Is.EqualTo(0.50m));
    }

    [Test]
    public void 도감에_A1과_A2만_등록했으면_복원한_도감도_두_장뿐이다()
    {
        // 준비: A1, A2 등록
        var game = CreateGame();
        Receive(game, 0, new OpenedCard(new CardCandidate("A1", true), 1, false));
        Receive(game, 0, new OpenedCard(new CardCandidate("A2", true), 1, false));

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 순서와 관계없이 A1, A2
        Assert.That(restored.Dex.RegisteredIds, Is.EquivalentTo(new[] { "A1", "A2" }));
    }

    [Test]
    public void 등록_보너스를_받아_보유금이_6이면_복원한_보유금도_6이다()
    {
        // 준비: 1.00을 내고 신규 4장 보너스 2.00을 받은 판
        var game = CreateGame();
        game.TryBuy(0);
        OpenAndFinishPack(game);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 보너스를 다시 더하지 않은 6.00
        Assert.That(restored.Money, Is.EqualTo(6.00m));
    }

    [Test]
    public void 바구니에_일반_히트_일반_카드가_있으면_복원한_카드_순서가_같다()
    {
        // 준비: A-g5, B-g6, A-g5 순서의 바구니
        var game = CreateGameWithMixedBasket();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 같은 장수와 순서
        Assert.That(restored.Dex.SellBasket.Select(card => card.Card.Id), Is.EqualTo(new[] { "A-g5", "B-g6", "A-g5" }));
    }

    [Test]
    public void 바구니에_5_6_5등급_카드가_있으면_복원한_등급이_같다()
    {
        // 준비: 5, 6, 5등급 순서의 바구니
        var game = CreateGameWithMixedBasket();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 같은 등급
        Assert.That(restored.Dex.SellBasket.Select(card => card.Grade), Is.EqualTo(new[] { 5, 6, 5 }));
    }

    [Test]
    public void 바구니의_두_번째만_히트면_복원한_히트_여부가_같다()
    {
        // 준비: 두 번째만 히트인 바구니
        var game = CreateGameWithMixedBasket();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 두 번째만 true
        Assert.That(restored.Dex.SellBasket.Select(card => card.IsHit), Is.EqualTo(new[] { false, true, false }));
    }

    [Test]
    public void 팩_1번의_히트를_2번_보관했으면_복원한_보관_수는_0_2_0이다()
    {
        // 준비: 1번 팩 히트 카드 2번 보관
        var game = CreateGame();
        ReceiveHit(game, 1, SecondPackHit, true);
        ReceiveHit(game, 1, SecondPackHit, true);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 팩 순서대로 0, 2, 0
        Assert.That(Enumerable.Range(0, 3).Select(index => restored.Dex.KeptCount(index)), Is.EqualTo(new[] { 0, 2, 0 }));
    }

    [Test]
    public void 튜토리얼_히트를_쓴_판을_복원해_튜토리얼_팩을_열면_히트가_확정되지_않는다()
    {
        // 준비: 1번 팩 2개를 사서 하나를 연 뒤 복원한 판
        var game = CreateGame(startingMoney: 9.00m, secondUnlockCost: 0m);
        game.TryBuy(1);
        game.TryBuy(1);
        OpenAndFinishPack(game);
        var restored = RoundTrip(game);

        // 실행: 남은 예약 열기
        bool started = restored.TryStartNextPack();

        // 확인: 개봉 성공과 히트 아닌 5번째 카드
        Assert.That((started, restored.ActiveCards.ElementAtOrDefault(4).IsHit), Is.EqualTo((true, false)));
    }

    [Test]
    public void 최고_카드가_시세_9인_6등급이면_복원한_최고_카드의_ID와_등급과_시세가_같다()
    {
        // 준비: 시세 9인 B-g6을 뽑은 판
        var game = CreateGameWithTutorialHit();

        // 실행: 저장하고 복원
        var best = RoundTrip(game).BestCard;

        // 확인: B-g6, 6등급, 시세 9
        Assert.That((best?.Card.Id, best?.Grade, best?.MarketPrice), Is.EqualTo(("B-g6", (int?)6, (decimal?)9m)));
    }

    [Test]
    public void 저장한_뒤_원래_판에서_사고_정산해도_복원한_보유금은_저장한_순간의_4다()
    {
        // 준비: 보유금 4.00에서 저장
        var game = CreateGame();
        game.TryBuy(0);
        var save = game.ToSave();

        // 실행: 원래 판에서 구매와 정산을 한 뒤 복원
        game.TryBuy(0);
        PutFifthGradeInBasket(game);
        game.Settle();
        var restored = Restore(save);

        // 확인: 저장한 순간의 4.00
        Assert.That(restored.Money, Is.EqualTo(4.00m));
    }

    [Test]
    public void 저장한_뒤_원래_판에서_팩을_더_사도_복원한_예약은_저장한_순간의_1개다()
    {
        // 준비: 예약이 0번 하나일 때 저장
        var game = CreateGame();
        game.TryBuy(0);
        var save = game.ToSave();

        // 실행: 원래 판에서 더 산 뒤 복원
        game.TryBuy(0);
        var restored = Restore(save);

        // 확인: 저장한 순간의 예약
        Assert.That(restored.Reservations, Is.EqualTo(new[] { 0 }));
    }

    [Test]
    public void 저장한_뒤_원래_판에서_정산해도_복원한_바구니는_저장한_순간의_1장이다()
    {
        // 준비: 바구니에 A-g5 1장일 때 저장
        var game = CreateGame();
        PutFifthGradeInBasket(game);
        var save = game.ToSave();

        // 실행: 원래 판에서 정산한 뒤 복원
        game.Settle();
        var restored = Restore(save);

        // 확인: 저장한 순간의 바구니
        Assert.That(restored.Dex.SellBasket.Select(card => card.Card.Id), Is.EqualTo(new[] { "A-g5" }));
    }

    [Test]
    public void 바구니에_시세_2점37인_카드가_있으면_복원한_판을_정산한_누적_판매액은_2점37이다()
    {
        // 준비: 바구니에 A-g5 1장을 두고 복원한 판
        var game = CreateGame(fifthGradeValue: 2.37m);
        PutFifthGradeInBasket(game);
        var restored = RoundTrip(game);

        // 실행: 정산
        restored.Settle();

        // 확인: 누적 판매액 2.37
        Assert.That(restored.TotalSales, Is.EqualTo(2.37m));
    }

    [Test]
    public void 팩을_연_적이_없으면_복원한_최고_카드는_null이다()
    {
        // 준비: 새로 만든 판
        var game = CreateGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 최고 카드 없음
        Assert.That(restored.BestCard, Is.EqualTo(null));
    }

    [Test]
    public void 새로_만든_판이면_복원한_예약과_도감과_바구니는_모두_비어_있다()
    {
        // 준비: 새로 만든 판
        var game = CreateGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 세 목록 모두 0개
        Assert.That((restored.Reservations.Count, restored.Dex.RegisteredIds.Count, restored.Dex.SellBasket.Count), Is.EqualTo((0, 0, 0)));
    }

    [Test]
    public void 보유금이_5점185면_복원해도_반올림하지_않는다()
    {
        // 준비: 센트 미만이 있는 보유금
        var game = CreateGame(startingMoney: 5.185m);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 5.185 그대로
        Assert.That(restored.Money, Is.EqualTo(5.185m));
    }

    [Test]
    public void 이미지_없는_카드가_바구니에_있으면_복원한_카드도_이미지가_없다()
    {
        // 준비: 이미지 없는 A2 1장이 든 바구니
        var game = CreateGame(firstCardHasImage: false);
        var card = new OpenedCard(new CardCandidate("A2", false), 1, false);
        Receive(game, 0, card);
        Receive(game, 0, card);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 이미지 없는 카드 1장
        Assert.That(restored.Dex.SellBasket.Select(basketCard => basketCard.Card.HasImage), Is.EqualTo(new[] { false }));
    }

    [Test]
    public void 이월_3점5초인_판을_복원해_6점5초가_지나면_1을_지급한다()
    {
        // 준비: 3.5초가 이월된 채 복원한 판
        var spec = new PassiveIncomeSpec(10m, 1.00m, Array.Empty<PassiveIncomeTier>());
        var game = CreateGame();
        game.Tick(3.5m, spec);
        var restored = RoundTrip(game);

        // 실행: 6.5초 경과
        decimal paid = restored.Tick(6.5m, spec);

        // 확인: 한 간격분 1.00
        Assert.That(paid, Is.EqualTo(1.00m));
    }

    [Test]
    public void 튜토리얼_팩을_사기만_한_판을_복원해_열면_히트가_확정된다()
    {
        // 준비: 1번 팩을 사고 열지 않은 채 복원한 판
        var game = CreateGame(secondUnlockCost: 0m);
        game.TryBuy(1);
        var restored = RoundTrip(game);

        // 실행: 예약 열기
        bool started = restored.TryStartNextPack();

        // 확인: 개봉 성공과 히트인 5번째 카드
        Assert.That((started, restored.ActiveCards.ElementAtOrDefault(4).IsHit), Is.EqualTo((true, true)));
    }

    [Test]
    public void 복원한_판에서_최고_카드와_시세가_같은_카드를_뽑아도_최고_카드는_그대로다()
    {
        // 준비: 최고 카드 B-g6과 0번 팩 예약을 두고 히트 난수로 복원한 판
        var game = CreateGameWithTutorialHit();
        game.TryBuy(0);
        var restored = RoundTrip(game, 0);

        // 실행: 시세가 같은 A-g6이 나오는 0번 팩 열기
        restored.TryStartNextPack();

        // 확인: A-g6을 뽑아도 최고 카드는 B-g6
        Assert.That((restored.ActiveCards.ElementAtOrDefault(4).Card.Id, restored.BestCard?.Card.Id), Is.EqualTo(("A-g6", "B-g6")));
    }

    [Test]
    public void 복원한_뒤_저장_데이터의_진행_목록을_비워도_복원한_판은_그대로다()
    {
        // 준비: 예약 1개, 등록 1종, 바구니 1장, 0번 팩 보관 1인 판의 복원
        var game = CreateGame();
        game.TryBuy(0);
        ReceiveHit(game, 0, FirstPackHit, true);
        ReceiveHit(game, 0, FirstPackHit, false);
        var save = game.ToSave();
        var restored = Restore(save);

        // 실행: 저장 데이터의 네 목록 비우기 (저장되지 않은 목록은 확인 단계에서 실패)
        save.Reservations?.Clear();
        save.RegisteredIds?.Clear();
        save.SellBasket?.Clear();
        save.KeptHitCounts?.Clear();

        // 확인: 네 값 모두 1
        Assert.That((restored.Reservations.Count, restored.Dex.RegisteredIds.Count, restored.Dex.SellBasket.Count, restored.Dex.KeptCount(0)),
            Is.EqualTo((1, 1, 1, 1)));
    }

    [Test]
    public void 보유금이_0점50인_판을_복원해_1인_팩을_사면_실패하고_보유금은_그대로다()
    {
        // 준비: 보유금 0.50으로 복원한 판
        var restored = RoundTrip(CreateGame(startingMoney: 0.50m));

        // 실행: 가격 1.00인 0번 팩 구매
        bool bought = restored.TryBuy(0);

        // 확인: 구매 실패와 보유금 0.50
        Assert.That((bought, restored.Money), Is.EqualTo((false, 0.50m)));
    }
}
