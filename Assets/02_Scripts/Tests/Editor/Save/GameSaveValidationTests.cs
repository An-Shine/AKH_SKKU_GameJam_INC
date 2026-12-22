using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 이어하기 판정과 깨진 저장 데이터 거부 테스트
public class GameSaveValidationTests
{
    // 히트 판정에는 9999, 카드 고르기에는 0을 주는 가짜 난수
    private sealed class FakeRandom : IRandomSource
    {
        public int Next(int maxExclusive)
        {
            // 히트 판정 해상도로 두 용도 구분
            return maxExclusive == PackOpener.HitRollResolution ? 9999 : 0;
        }
    }

    private static GamePack CreatePack(string prefix, decimal price, decimal? unlockCost, params string[] firstGradeIds)
    {
        // 1등급은 받은 카드, 2~6등급은 {prefix}-g{등급} 한 장씩 수록
        var cardsByGrade = new Dictionary<int, IReadOnlyList<CardCandidate>>
        {
            [1] = firstGradeIds.Select(id => new CardCandidate(id, true)).ToArray()
        };
        for (int grade = 2; grade <= 6; grade++)
        {
            cardsByGrade[grade] = new[] { new CardCandidate($"{prefix}-g{grade}", true) };
        }
        return new GamePack(new PackSlots(new[] { 1, 1, 2, 3 }, 4, 6, 0.03m), PackCardList.Restore(cardsByGrade),
            new PackPrice(price, unlockCost));
    }

    private static Game CreateGame(decimal startingMoney = 5m, decimal sixthGradeValue = 1m, decimal salesEndingAmount = 100m,
        int packCount = 3)
    {
        // 앞에서부터 정한 수만큼의 팩과 6등급만 따로 정한 시세
        var packs = new[]
        {
            CreatePack("A", 1.00m, null, "A2", "A1", "A3"),
            CreatePack("B", 4.50m, 0m, "B1", "B2"),
            CreatePack("C", 20m, 50m, "C1")
        }.Take(packCount).ToArray();
        var values = packs.SelectMany(pack => Enumerable.Range(1, 6)
            .SelectMany(grade => pack.Cards.CardsOf(grade).Select(card => (card.Id, Grade: grade))))
            .ToDictionary(card => card.Id, card => card.Grade == 6 ? sixthGradeValue : 1m);

        // 등록 0.5, 완성 0.1, 보관 가중치 0.01, 튜토리얼 1번, 자동 처리 마지막 팩
        return new Game(packs, values, startingMoney, 0.5m, 0.1m, 0.01m, 1, new FakeRandom(), salesEndingAmount, packCount - 1);
    }

    private static void Process(Game game, int count)
    {
        // 정한 횟수만큼 카드 처리
        for (int index = 0; index < count; index++)
        {
            game.TryProcessNextCard();
        }
    }

    private static GameSave CreateBasicSave()
    {
        // 0번 팩을 2번 사고 하나를 열어 2장 처리
        var game = CreateGame(6m);
        game.TryBuy(0);
        game.TryBuy(0);
        game.TryStartNextPack();
        Process(game, 2);
        return game.ToSave();
    }

    private static GameSave CreatePendingHitSave()
    {
        // 1번 팩의 5장을 처리해 튜토리얼 히트 B-g6 선택 대기
        var game = CreateGame();
        game.TryBuy(1);
        game.TryStartNextPack();
        Process(game, 5);
        return game.ToSave();
    }

    private static GameSave CreateTwoPackSave()
    {
        // 0번과 1번 팩만 있는 새 판
        return CreateGame(packCount: 2).ToSave();
    }

    private static Game CreateClearedGame()
    {
        // B-g6을 보관하고 B1 1장을 정산해 판매 목표 1.00으로 클리어
        var game = CreateGame(sixthGradeValue: 9m, salesEndingAmount: 1.00m);
        game.TryBuy(1);
        game.TryStartNextPack();
        Process(game, 5);
        game.TryResolveHit(true);
        game.Settle();
        return game;
    }

    private static GameSave CreateClearedSave()
    {
        // 클리어한 판의 저장 데이터
        return CreateClearedGame().ToSave();
    }

    private static bool TryRestore(GameSave save)
    {
        // 가짜 난수로 복원하고 성공 여부만 반환
        return Game.TryRestore(save, new FakeRandom(), out _);
    }

    private static bool[] TryRestoreEach(Func<GameSave> createSave, params Action<GameSave>[] edits)
    {
        // 매번 새 데이터를 한 곳만 고쳐 복원하고 반환값 모으기
        return edits.Select(edit =>
        {
            var save = createSave();
            edit(save);
            return TryRestore(save);
        }).ToArray();
    }

    [Test]
    public void 저장_데이터가_null이면_이어할_수_없다()
    {
        // 준비: 저장 데이터 없음
        GameSave save = null;

        // 실행: 이어하기 판정
        bool canResume = Game.CanResume(save);

        // 확인: 이어하기 불가
        Assert.That(canResume, Is.EqualTo(false));
    }

    [Test]
    public void 진행_중인_판의_데이터면_이어할_수_있다()
    {
        // 준비: 기본 데이터
        var save = CreateBasicSave();

        // 실행: 이어하기 판정
        bool canResume = Game.CanResume(save);

        // 확인: 이어하기 가능
        Assert.That(canResume, Is.EqualTo(true));
    }

    [Test]
    public void 클리어한_판의_데이터면_이어할_수_없다()
    {
        // 준비: 클리어한 판의 데이터
        var save = CreateClearedSave();

        // 실행: 이어하기 판정
        bool canResume = Game.CanResume(save);

        // 확인: 이어하기 불가
        Assert.That(canResume, Is.EqualTo(false));
    }

    [Test]
    public void 엔딩은_달성했지만_처리_중이라_클리어_전이면_이어할_수_있다()
    {
        // 준비: 0번 팩의 2장을 처리하고 A2를 정산해 판매 목표 1.00에 닿은 판
        var game = CreateGame(salesEndingAmount: 1.00m);
        game.TryBuy(0);
        game.TryStartNextPack();
        Process(game, 2);
        game.Settle();
        var save = game.ToSave();

        // 실행: 이어하기 판정
        bool canResume = Game.CanResume(save);

        // 확인: 이어하기 가능
        Assert.That(canResume, Is.EqualTo(true));
    }

    [Test]
    public void 저장_버전이_달라도_이어하기_판정은_true다()
    {
        // 준비: 기본 데이터에서 다음 버전으로 변경
        var save = CreateBasicSave();
        save.Version = GameSave.CurrentVersion + 1;

        // 실행: 이어하기 판정
        bool canResume = Game.CanResume(save);

        // 확인: 이어하기 가능
        Assert.That(canResume, Is.EqualTo(true));
    }

    [Test]
    public void 새_판을_저장하면_버전은_1이다()
    {
        // 준비: 새 판
        var game = CreateGame();

        // 실행: 저장
        var save = game.ToSave();

        // 확인: 버전 1
        Assert.That(save.Version, Is.EqualTo(1));
    }

    [Test]
    public void 클리어한_판을_저장하면_클리어_여부는_true다()
    {
        // 준비: 클리어한 판
        var game = CreateClearedGame();

        // 실행: 저장
        var save = game.ToSave();

        // 확인: 클리어
        Assert.That(save.HasCleared, Is.EqualTo(true));
    }

    [Test]
    public void 판매_엔딩으로_클리어한_판을_저장하면_판매_엔딩만_true다()
    {
        // 준비: 클리어한 판
        var game = CreateClearedGame();

        // 실행: 저장
        var save = game.ToSave();

        // 확인: 판매 엔딩만 달성
        Assert.That((save.SalesEndingAchieved, save.DexEndingAchieved), Is.EqualTo((true, false)));
    }

    [Test]
    public void 클리어한_판을_저장하면_최고_카드는_시세_9인_6등급_B_g6이다()
    {
        // 준비: 클리어한 판
        var game = CreateClearedGame();

        // 실행: 저장
        var save = game.ToSave();

        // 확인: 최고 카드의 ID·등급·시세
        Assert.That((save.BestCard.Card.Id, save.BestCard.Grade, save.BestCard.MarketPrice), Is.EqualTo(("B-g6", 6, 9m)));
    }

    [Test]
    public void 보유금과_누적_판매액과_이월_시간이_모두_0이면_복원한다()
    {
        // 준비: 새 판의 데이터에서 세 값을 0으로 변경
        var save = CreateGame().ToSave();
        save.Money = 0m;
        save.TotalSales = 0m;
        save.IncomeRemainderSeconds = 0m;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 성공
        Assert.That(restored, Is.EqualTo(true));
    }

    [Test]
    public void 팩이_2개이고_예약이_1번이면_복원한다()
    {
        // 준비: 두 팩 데이터에서 예약을 1번으로 변경
        var save = CreateTwoPackSave();
        save.Reservations = new List<int> { 1 };

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 성공
        Assert.That(restored, Is.EqualTo(true));
    }

    [Test]
    public void 저장_데이터가_null이면_복원에_실패한다()
    {
        // 준비: 저장 데이터 없음
        GameSave save = null;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 저장_버전이_다르면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 다음 버전으로 변경
        var save = CreateBasicSave();
        save.Version = GameSave.CurrentVersion + 1;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 저장_버전이_다르면_판을_만들지_않는다()
    {
        // 준비: 기본 데이터에서 다음 버전으로 변경
        var save = CreateBasicSave();
        save.Version = GameSave.CurrentVersion + 1;

        // 실행: 복원
        Game.TryRestore(save, new FakeRandom(), out var game);

        // 확인: 판 없음
        Assert.That(game, Is.EqualTo(null));
    }

    [Test]
    public void 저장_버전이_빠져_0이면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 버전을 0으로 변경
        var save = CreateBasicSave();
        save.Version = 0;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 클리어한_판의_데이터면_복원에_실패한다()
    {
        // 준비: 클리어한 판의 데이터
        var save = CreateClearedSave();

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 보유금이_음수면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 보유금을 -1로 변경
        var save = CreateBasicSave();
        save.Money = -1m;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 누적_판매액이_음수면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 누적 판매액을 -1로 변경
        var save = CreateBasicSave();
        save.TotalSales = -1m;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 이월_시간이_음수면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 이월 시간을 -1로 변경
        var save = CreateBasicSave();
        save.IncomeRemainderSeconds = -1m;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 팩이_2개인데_예약이_2번이면_복원에_실패한다()
    {
        // 준비: 두 팩 데이터에서 예약을 2번으로 변경
        var save = CreateTwoPackSave();
        save.Reservations = new List<int> { 2 };

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 예약이_음수면_복원에_실패한다()
    {
        // 준비: 두 팩 데이터에서 예약을 -1번으로 변경
        var save = CreateTwoPackSave();
        save.Reservations = new List<int> { -1 };

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 도감에_판에_없는_카드가_있으면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 도감에 X 추가
        var save = CreateBasicSave();
        save.RegisteredIds.Add("X");

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 바구니에_판에_없는_카드가_있으면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 바구니 카드를 X로 변경
        var save = CreateBasicSave();
        save.SellBasket[0].Card.Id = "X";

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 뽑힌_카드에_판에_없는_카드가_있으면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 다섯 번째 카드를 X로 변경
        var save = CreateBasicSave();
        save.ActiveCards[4].Card.Id = "X";

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 가격만_있고_수록되지_않은_카드가_바구니에_있으면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 X의 가격을 더하고 바구니 카드를 X로 변경
        var save = CreateBasicSave();
        save.CardValues["X"] = 1m;
        save.SellBasket[0].Card.Id = "X";

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 바구니_카드의_등급이_수록_등급과_다르면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 1등급 A2의 등급을 2로 변경
        var save = CreateBasicSave();
        save.SellBasket[0].Grade = 2;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 뽑힌_카드의_등급이_수록_등급과_다르면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 4등급 A-g4의 등급을 3으로 변경
        var save = CreateBasicSave();
        save.ActiveCards[4].Grade = 3;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 도감_ID가_중복이면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 도감을 A2 두 개로 변경
        var save = CreateBasicSave();
        save.RegisteredIds = new List<string> { "A2", "A2" };

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 처리한_장수가_6이면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 처리한 장수를 6으로 변경
        var save = CreateBasicSave();
        save.NextCardIndex = 6;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 처리한_장수가_음수면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 처리한 장수를 -1로 변경
        var save = CreateBasicSave();
        save.NextCardIndex = -1;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 처리_중인_팩_없이_히트_대기만_있으면_복원에_실패한다()
    {
        // 준비: 히트 대기 데이터에서 처리 중인 팩 제거
        var save = CreatePendingHitSave();
        save.ActivePackIndex = null;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 히트_대기인데_처리한_장수가_0이면_복원에_실패한다()
    {
        // 준비: 히트 대기 데이터에서 처리한 장수를 0으로 변경
        var save = CreatePendingHitSave();
        save.NextCardIndex = 0;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 히트_대기인데_마지막으로_처리한_카드가_일반_카드면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 히트 대기로 변경
        var save = CreateBasicSave();
        save.HitPending = true;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 다섯_장을_다_처리했는데_히트_대기_없이_처리_중이면_복원에_실패한다()
    {
        // 준비: 히트 대기 데이터에서 히트 대기 해제
        var save = CreatePendingHitSave();
        save.HitPending = false;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 유휴인데_처리하지_않은_카드가_남으면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 처리 중인 팩 제거
        var save = CreateBasicSave();
        save.ActivePackIndex = null;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 처리_중인_팩이_팩_범위_밖이면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 처리 중인 팩을 3번으로 변경
        var save = CreateBasicSave();
        save.ActivePackIndex = 3;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 뽑힌_카드가_처리_중인_팩의_카드가_아니면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 처리 중인 팩을 1번으로 변경
        var save = CreateBasicSave();
        save.ActivePackIndex = 1;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 뽑힌_카드가_4장이면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 마지막 뽑힌 카드 제거
        var save = CreateBasicSave();
        save.ActiveCards.RemoveAt(4);

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 팩_목록이_null이면_예외_없이_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 팩 목록 제거
        var save = CreateBasicSave();
        save.Packs = null;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 카드_가격이_null이면_예외_없이_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 카드 가격 제거
        var save = CreateBasicSave();
        save.CardValues = null;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 팩_목록이_비었으면_예외_없이_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 팩 목록 비우기
        var save = CreateBasicSave();
        save.Packs.Clear();

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 수록_카드의_가격이_빠졌으면_예외_없이_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 A1의 가격 제거
        var save = CreateBasicSave();
        save.CardValues.Remove("A1");

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 카드_가격이_음수면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 A1의 가격을 -1로 변경
        var save = CreateBasicSave();
        save.CardValues["A1"] = -1m;

        // 실행: 복원
        bool restored = TryRestore(save);

        // 확인: 복원 실패
        Assert.That(restored, Is.EqualTo(false));
    }

    [Test]
    public void 진행_목록이_하나라도_null이면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 진행 목록 하나씩 제거
        var edits = new Action<GameSave>[]
        {
            save => save.Reservations = null,
            save => save.RegisteredIds = null,
            save => save.SellBasket = null,
            save => save.KeptHitCounts = null,
            save => save.ActiveCards = null
        };

        // 실행: 한 곳씩 고친 데이터마다 복원
        var results = TryRestoreEach(CreateBasicSave, edits);

        // 확인: 모두 복원 실패
        Assert.That(results, Is.EqualTo(new[] { false, false, false, false, false }));
    }

    [Test]
    public void 목록_안의_값이_하나라도_null이면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 목록 안의 값 하나씩 제거
        var edits = new Action<GameSave>[]
        {
            save => save.Packs[0] = null,
            save => save.RegisteredIds[0] = null,
            save => save.SellBasket[0] = null,
            save => save.ActiveCards[4] = null
        };

        // 실행: 한 곳씩 고친 데이터마다 복원
        var results = TryRestoreEach(CreateBasicSave, edits);

        // 확인: 모두 복원 실패
        Assert.That(results, Is.EqualTo(new[] { false, false, false, false }));
    }

    [Test]
    public void 바구니나_뽑힌_카드의_식별_정보가_null이면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 카드 식별 정보 하나씩 제거
        var edits = new Action<GameSave>[]
        {
            save => save.SellBasket[0].Card = null,
            save => save.SellBasket[0].Card.Id = null,
            save => save.ActiveCards[4].Card = null,
            save => save.ActiveCards[4].Card.Id = null
        };

        // 실행: 한 곳씩 고친 데이터마다 복원
        var results = TryRestoreEach(CreateBasicSave, edits);

        // 확인: 모두 복원 실패
        Assert.That(results, Is.EqualTo(new[] { false, false, false, false }));
    }

    [Test]
    public void 팩_구성의_값이_하나라도_null이면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 0번 팩 구성의 값 하나씩 제거
        var edits = new Action<GameSave>[]
        {
            save => save.Packs[0].FixedGrades = null,
            save => save.Packs[0].CardsByGrade = null,
            save => save.Packs[0].CardsByGrade[1] = null,
            save => save.Packs[0].CardsByGrade[1][0] = null,
            save => save.Packs[0].CardsByGrade[1][0].Id = null
        };

        // 실행: 한 곳씩 고친 데이터마다 복원
        var results = TryRestoreEach(CreateBasicSave, edits);

        // 확인: 모두 복원 실패
        Assert.That(results, Is.EqualTo(new[] { false, false, false, false, false }));
    }

    [Test]
    public void 보관_수_목록의_길이가_팩_수와_다르거나_음수가_있으면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 보관 수 목록 변경
        var edits = new Action<GameSave>[]
        {
            save => save.KeptHitCounts = new List<int> { 0, 0 },
            save => save.KeptHitCounts = new List<int> { 0, 0, 0, 0 },
            save => save.KeptHitCounts = new List<int> { 0, -1, 0 }
        };

        // 실행: 한 곳씩 고친 데이터마다 복원
        var results = TryRestoreEach(CreateBasicSave, edits);

        // 확인: 모두 복원 실패
        Assert.That(results, Is.EqualTo(new[] { false, false, false }));
    }

    [Test]
    public void 최고_카드의_값이_맞지_않으면_복원에_실패한다()
    {
        // 준비: 히트 대기 데이터에서 최고 카드의 값 하나씩 변경
        var edits = new Action<GameSave>[]
        {
            save => save.BestCard.Card = null,
            save => save.BestCard.Card.Id = "X",
            save => save.BestCard.Grade = 5,
            save => save.BestCard.MarketPrice = -1m
        };

        // 실행: 한 곳씩 고친 데이터마다 복원
        var results = TryRestoreEach(CreatePendingHitSave, edits);

        // 확인: 모두 복원 실패
        Assert.That(results, Is.EqualTo(new[] { false, false, false, false }));
    }

    [Test]
    public void 규칙_값이_허용_범위_밖이면_복원에_실패한다()
    {
        // 준비: 기본 데이터에서 규칙 값 하나씩 변경
        var edits = new Action<GameSave>[]
        {
            save => save.RegistrationBonusRate = 1.1m,
            save => save.SalesEndingAmount = 0m,
            save => save.TutorialHitPackIndex = 3,
            save => save.AutoProcessPackIndex = 3
        };

        // 실행: 한 곳씩 고친 데이터마다 복원
        var results = TryRestoreEach(CreateBasicSave, edits);

        // 확인: 모두 복원 실패
        Assert.That(results, Is.EqualTo(new[] { false, false, false, false }));
    }
}
