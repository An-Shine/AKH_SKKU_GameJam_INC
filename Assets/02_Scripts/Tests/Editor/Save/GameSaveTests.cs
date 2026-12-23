using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 판 구성의 저장과 복원 및 수록 목록 복원 테스트
public class GameSaveTests
{
    // 늘 0을 주고 불린 횟수를 세는 가짜 난수
    private sealed class CountingRandom : IRandomSource
    {
        public int Calls { get; private set; }

        public int Next(int maxExclusive)
        {
            // 호출 횟수만 늘리고 첫 번째 고르기
            Calls++;
            return 0;
        }
    }

    private static CardCandidate[] Cards(params string[] ids)
    {
        // 이미지 있는 카드 목록
        return ids.Select(id => new CardCandidate(id, true)).ToArray();
    }

    // 1등급은 받은 카드, 2~6등급은 {prefix}-g{등급} 한 장씩인 등급별 카드
    private static Dictionary<int, IReadOnlyList<CardCandidate>> CreateCardsByGrade(string prefix, IReadOnlyList<CardCandidate> firstGrade)
    {
        var cardsByGrade = new Dictionary<int, IReadOnlyList<CardCandidate>> { [1] = firstGrade };
        for (int grade = 2; grade <= 6; grade++)
        {
            cardsByGrade[grade] = Cards($"{prefix}-g{grade}");
        }
        return cardsByGrade;
    }

    private static GamePack CreatePack(PackCardList cards, decimal price, decimal? unlockCost)
    {
        // 앞 네 장 등급 표 1·1·2·3, 평소 4, 히트 6, 기본 히트 확률 0.03
        return new GamePack(new PackSlots(new[] { 1, 1, 2, 3 }, 4, 6, 0.03m), cards, new PackPrice(price, unlockCost));
    }

    private static GamePack CreatePack(string prefix, decimal price, decimal? unlockCost, params string[] firstGradeIds)
    {
        // 늘 0인 난수로 후보 순서 그대로 전부 수록
        var pool = CreateCardsByGrade(prefix, Cards(firstGradeIds));
        var spec = new PackSpec(pool.ToDictionary(pair => pair.Key, pair => pair.Value.Count));
        return CreatePack(PackCardList.Draw(spec, pool, new CountingRandom()), price, unlockCost);
    }

    private static GamePack[] CreateTwoPacks(decimal secondUnlockCost = 9.13m)
    {
        // 해금 없는 0번 팩과 해금 금액이 있는 1번 팩
        return new[]
        {
            CreatePack("A", 1.00m, null, "A2", "A1", "A3"),
            CreatePack("B", 4.50m, secondUnlockCost, "B1", "B2")
        };
    }

    private static GamePack[] CreateThreePacks()
    {
        // 두 팩 뒤에 가격 20, 해금 50인 2번 팩 추가
        return CreateTwoPacks().Append(CreatePack("C", 20m, 50m, "C1")).ToArray();
    }

    private static Dictionary<string, decimal> CreateCardValues(IEnumerable<GamePack> packs, decimal fifthGradeValue)
    {
        // 5등급만 정한 시세, 나머지는 1
        var values = new Dictionary<string, decimal>();
        foreach (var pack in packs)
        {
            for (int grade = 1; grade <= 8; grade++)
            {
                foreach (var card in pack.Cards.CardsOf(grade))
                {
                    values[card.Id] = grade == 5 ? fifthGradeValue : 1m;
                }
            }
        }
        return values;
    }

    private static Game CreateGame(GamePack[] packs = null, int autoProcessPackIndex = 2, decimal fifthGradeValue = 2.37m)
    {
        // 등록 0.5, 완성 0.1, 튜토리얼 1번, 판매 엔딩 100
        packs ??= CreateThreePacks();
        return new Game(packs, CreateCardValues(packs, fifthGradeValue), 5m, 0.5m, 0.1m, 1,
            new CountingRandom(), 100m, autoProcessPackIndex);
    }

    private static Game RoundTrip(Game game, IRandomSource random = null)
    {
        // 저장한 데이터로 바로 복원
        Game.TryRestore(game.ToSave(), random ?? new CountingRandom(), out var restored);
        return restored;
    }

    private static (T First, T Again) SaveTwice<T>(Func<GameSave, T> select)
    {
        // 처음 저장한 값과 복원한 판을 다시 저장한 값
        var game = CreateGame();
        return (select(game.ToSave()), select(RoundTrip(game).ToSave()));
    }

    private static string[] DescribeCards(IEnumerable<GamePack> packs)
    {
        // 팩 순서와 등급 및 카드 ID를 한 줄씩 나열
        return packs.SelectMany((pack, index) => Enumerable.Range(1, 8)
            .SelectMany(grade => pack.Cards.CardsOf(grade).Select(card => $"{index}/{grade}/{card.Id}"))).ToArray();
    }

    [Test]
    public void 가격이_1과_4점5인_두_팩을_왕복하면_true이고_가격과_순서가_같다()
    {
        // 준비: 가격 1.00과 4.50인 팩 두 개
        var game = CreateGame(CreateTwoPacks(), 1);

        // 실행: 저장하고 복원
        bool result = Game.TryRestore(game.ToSave(), new CountingRandom(), out var restored);

        // 확인: 성공과 순서대로 같은 가격
        Assert.That((result, restored.Packs.Count, restored.Packs[0].Price.Price, restored.Packs[1].Price.Price),
            Is.EqualTo((true, 2, 1.00m, 4.50m)));
    }

    [Test]
    public void 해금_없음과_9점13인_두_팩을_왕복하면_해금_금액이_같다()
    {
        // 준비: 해금 없음과 9.13인 팩 두 개
        var game = CreateGame(CreateTwoPacks(), 1);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 순서대로 null, 9.13
        Assert.That(restored.Packs.Select(pack => pack.Price.UnlockCost), Is.EqualTo(new decimal?[] { null, 9.13m }));
    }

    [Test]
    public void 팩마다_수록_카드가_정해진_판을_왕복하면_모든_등급의_카드_ID와_순서가_같다()
    {
        // 준비: 1등급이 A2·A1·A3인 0번 팩과 B1·B2인 1번 팩
        var packs = CreateTwoPacks();
        var game = CreateGame(packs, 1);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 원래 팩과 같은 카드 ID와 순서
        Assert.That(DescribeCards(restored.Packs), Is.EqualTo(DescribeCards(packs)));
    }

    [Test]
    public void 이미지_있는_카드와_없는_카드를_왕복하면_이미지_유무가_같다()
    {
        // 준비: 1등급이 A1 이미지 있음, A2 이미지 없음인 0번 팩
        var firstGrade = new[] { new CardCandidate("A1", true), new CardCandidate("A2", false) };
        var packs = CreateThreePacks();
        packs[0] = CreatePack(PackCardList.Restore(CreateCardsByGrade("A", firstGrade)), 1.00m, null);
        var game = CreateGame(packs);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 순서대로 true, false
        Assert.That(restored.Packs[0].Cards.CardsOf(1).Select(card => card.HasImage), Is.EqualTo(new[] { true, false }));
    }

    [Test]
    public void 앞_네_장의_등급_표가_1_1_2_3이면_왕복해도_같다()
    {
        // 준비: 등급 표 1·1·2·3
        var game = CreateGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 같은 등급과 순서
        Assert.That(restored.Packs[0].Slots.FrontGrades, Is.EqualTo(new[] { 1, 1, 2, 3 }));
    }

    [Test]
    public void 평소_4등급과_히트_6등급이면_왕복해도_같다()
    {
        // 준비: 평소 4등급, 히트 6등급
        var game = CreateGame();

        // 실행: 저장하고 복원
        var slots = RoundTrip(game).Packs[0].Slots;

        // 확인: 평소 4, 히트 6
        Assert.That((slots.NormalGrade, slots.HitGrade), Is.EqualTo((4, 6)));
    }

    [Test]
    public void 기본_히트_확률이_0점03이면_왕복해도_같다()
    {
        // 준비: 기본 히트 확률 0.03
        var game = CreateGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 0.03
        Assert.That(restored.Packs[0].Slots.BaseHitChance, Is.EqualTo(0.03m));
    }

    [Test]
    public void 시세_2점37인_카드_1장이_바구니에_있으면_복원한_판의_정산액은_2점37이다()
    {
        // 준비: 복원한 판에서 5등급 카드만 두 번 받아 바구니에 1장
        var restored = RoundTrip(CreateGame(fifthGradeValue: 2.37m));
        var card = new OpenedCard(new CardCandidate("A-g5", true), 5, false);
        restored.Dex.Receive(restored.Packs[0].Cards, card);
        restored.Dex.Receive(restored.Packs[0].Cards, card);

        // 실행: 정산
        decimal amount = restored.Settle();

        // 확인: 시세 그대로 2.37
        Assert.That(amount, Is.EqualTo(2.37m));
    }

    [Test]
    public void 등록_보너스가_0점5면_왕복_뒤_다시_저장해도_0점5다()
    {
        // 준비 및 실행: 등록 보너스 0.5인 판을 저장, 복원, 다시 저장
        var saved = SaveTwice(save => save.RegistrationBonusRate);

        // 확인: 두 값 모두 0.5
        Assert.That(saved, Is.EqualTo((0.5m, 0.5m)));
    }

    [Test]
    public void 팩_완성_보너스가_0점1이면_왕복_뒤_다시_저장해도_0점1이다()
    {
        // 준비 및 실행: 팩 완성 보너스 0.1인 판을 저장, 복원, 다시 저장
        var saved = SaveTwice(save => save.CompletionBonusPerPack);

        // 확인: 두 값 모두 0.1
        Assert.That(saved, Is.EqualTo((0.1m, 0.1m)));
    }

    [Test]
    public void 판매_엔딩_금액이_100이면_왕복_뒤_다시_저장해도_100이다()
    {
        // 준비 및 실행: 판매 엔딩 금액 100인 판을 저장, 복원, 다시 저장
        var saved = SaveTwice(save => save.SalesEndingAmount);

        // 확인: 두 값 모두 100
        Assert.That(saved, Is.EqualTo((100m, 100m)));
    }

    [Test]
    public void 튜토리얼_팩이_2번째면_왕복_뒤_다시_저장해도_인덱스가_1이다()
    {
        // 준비 및 실행: 튜토리얼 팩이 2번째인 판을 저장, 복원, 다시 저장
        var saved = SaveTwice(save => save.TutorialHitPackIndex);

        // 확인: 두 값 모두 1
        Assert.That(saved, Is.EqualTo((1, 1)));
    }

    [Test]
    public void 자동_처리_팩이_3번째면_왕복_뒤_다시_저장해도_인덱스가_2다()
    {
        // 준비 및 실행: 자동 처리 팩이 3번째인 판을 저장, 복원, 다시 저장
        var saved = SaveTwice(save => save.AutoProcessPackIndex);

        // 확인: 두 값 모두 2
        Assert.That(saved, Is.EqualTo((2, 2)));
    }

    [Test]
    public void 복원한_판에서_팩을_열면_복원할_때_넣은_난수를_쓴다()
    {
        // 준비: 자동 수익 1.00을 받아 0번 팩을 산 복원한 판
        var random = new CountingRandom();
        var restored = RoundTrip(CreateGame(), random);
        restored.Tick(10m, new PassiveIncomeSpec(10m, 1.00m, Array.Empty<PassiveIncomeTier>()));
        restored.TryBuy(0);
        int before = random.Calls;

        // 실행: 산 팩 열기
        restored.TryStartNextPack();

        // 확인: 넣은 난수가 1번 이상 불림
        Assert.That(random.Calls - before, Is.GreaterThanOrEqualTo(1));
    }

    [Test]
    public void 해금_금액이_0이면_왕복해도_null이_아니라_0이다()
    {
        // 준비: 1번 팩의 해금 금액 0
        var game = CreateGame(CreateTwoPacks(0m), 1);

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 해금 없음이 아닌 0
        Assert.That(restored.Packs[1].Price.UnlockCost, Is.EqualTo((decimal?)0m));
    }

    [Test]
    public void 시세가_2점375면_왕복_뒤_다시_저장해도_반올림하지_않는다()
    {
        // 준비: 5등급 카드 시세 2.375
        var game = CreateGame(fifthGradeValue: 2.375m);

        // 실행: 복원한 판을 다시 저장
        var again = RoundTrip(game).ToSave();

        // 확인: 센트 미만까지 같은 값
        Assert.That(again.CardValues["A-g5"], Is.EqualTo(2.375m));
    }

    [Test]
    public void 등급별_도감_칸_수는_왕복해도_같다()
    {
        // 준비: 1등급 3종 가운데 2칸, 6등급 1칸인 0번 팩
        var packs = CreateThreePacks();
        packs[0] = CreatePack(PackCardList.Restore(CreateCardsByGrade("A", Cards("A1", "A2", "A3")), new Dictionary<int, int> { [1] = 2, [6] = 1 }), 1.00m, null);

        // 실행: 저장하고 복원
        var cards = RoundTrip(CreateGame(packs)).Packs[0].Cards;

        // 확인: 정한 등급만 칸이 있음
        Assert.That(new[] { 1, 2, 6 }.Select(cards.DexCountOf), Is.EqualTo(new[] { 2, 0, 1 }));
    }

    [Test]
    public void 등급_7을_수록하지_않은_팩을_왕복하면_7등급은_0장이다()
    {
        // 준비: 1~6등급만 수록한 팩
        var game = CreateGame();

        // 실행: 저장하고 복원
        var restored = RoundTrip(game);

        // 확인: 7등급 0장
        Assert.That(restored.Packs[0].Cards.CardsOf(7).Count, Is.EqualTo(0));
    }

    [Test]
    public void 저장_데이터의_목록을_비워도_원래_판은_그대로다()
    {
        // 준비: 판과 그 저장 데이터
        var game = CreateGame();
        var save = game.ToSave();

        // 실행: 저장 데이터의 0번 팩 1등급 목록과 등급 표 비우기
        save.Packs[0].CardsByGrade[1].Clear();
        save.Packs[0].FrontGrades.Clear();

        // 확인: 원래 판의 1등급 3장과 등급 표 4칸 유지
        Assert.That((game.Packs[0].Cards.CardsOf(1).Count, game.Packs[0].Slots.FrontGrades.Count), Is.EqualTo((3, 4)));
    }

    [Test]
    public void 복원한_뒤_저장_데이터를_비워도_복원한_판은_그대로다()
    {
        // 준비: 복원한 판과 비우기 전 카드 가격
        var save = CreateGame().ToSave();
        Game.TryRestore(save, new CountingRandom(), out var restored);
        string valuesBefore = DescribeValues(save);

        // 실행: 저장 데이터를 비운 뒤 복원한 판을 다시 저장
        save.Packs[0].CardsByGrade[1].Clear();
        save.CardValues.Clear();
        var again = restored.ToSave();

        // 확인: 비우기 전과 같은 1등급 목록과 카드 가격
        Assert.That((string.Join("|", again.Packs[0].CardsByGrade[1].Select(card => card.Id)), DescribeValues(again)),
            Is.EqualTo(("A2|A1|A3", valuesBefore)));
    }

    private static string DescribeValues(GameSave save)
    {
        // 카드 가격을 ID 순서로 한 줄에 나열
        return string.Join("|", save.CardValues.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={pair.Value}"));
    }

    [Test]
    public void 복원하는_동안에는_난수를_쓰지_않는다()
    {
        // 준비: 저장 데이터와 횟수를 세는 난수
        var save = CreateGame().ToSave();
        var random = new CountingRandom();

        // 실행: 복원
        bool result = Game.TryRestore(save, random, out _);

        // 확인: 복원 성공과 난수 0번
        Assert.That((result, random.Calls), Is.EqualTo((true, 0)));
    }

    [Test]
    public void 복원할_때_난수가_null이면_ArgumentNullException이다()
    {
        // 준비: 올바른 저장 데이터
        var save = CreateGame().ToSave();

        // 실행 및 확인: 난수 없음 거부
        Assert.Throws<ArgumentNullException>(() => Game.TryRestore(save, null, out _));
    }

    [Test]
    public void 진행_설정_없이_만든_판을_저장하면_InvalidOperationException이다()
    {
        // 준비: 판매 엔딩 금액과 자동 처리 팩을 받지 않는 생성자로 만든 판
        var packs = CreateThreePacks();
        var game = new Game(packs, CreateCardValues(packs, 2.37m), 5m, 0.5m, 0.1m, 1, new CountingRandom());

        // 실행 및 확인: 저장 거부
        Assert.Throws<InvalidOperationException>(() => game.ToSave());
    }

    [Test]
    public void 등급별_카드를_넣어_수록_목록을_복원하면_넣은_순서_그대로다()
    {
        // 준비: 1등급 A2·A1, 5등급 H
        var cardsByGrade = new Dictionary<int, IReadOnlyList<CardCandidate>> { [1] = Cards("A2", "A1"), [5] = Cards("H") };

        // 실행: 수록 목록 복원
        var list = PackCardList.Restore(cardsByGrade);

        // 확인: 1등급은 A2, A1 순서이고 5등급은 H
        Assert.That((string.Join("|", list.CardsOf(1).Select(card => card.Id)), string.Join("|", list.CardsOf(5).Select(card => card.Id))),
            Is.EqualTo(("A2|A1", "H")));
    }

    [Test]
    public void 수록_목록을_복원한_뒤_넣은_목록을_비워도_그대로다()
    {
        // 준비: 1등급 두 장으로 복원한 수록 목록
        var firstGrade = Cards("A2", "A1").ToList();
        var list = PackCardList.Restore(new Dictionary<int, IReadOnlyList<CardCandidate>> { [1] = firstGrade });

        // 실행: 넣은 목록 비우기
        firstGrade.Clear();

        // 확인: 1등급 2장 유지
        Assert.That(list.CardsOf(1).Count, Is.EqualTo(2));
    }

    [Test]
    public void 등급별_카드가_null이면_수록_목록_복원은_ArgumentNullException이다()
    {
        // 준비 및 실행: 등급별 카드 없음
        // 확인: 복원 거부
        Assert.Throws<ArgumentNullException>(() => PackCardList.Restore(null));
    }

    [Test]
    public void 등급_1의_목록이_null이면_수록_목록_복원은_ArgumentException이다()
    {
        // 준비: 1등급의 카드 목록이 null
        var cardsByGrade = new Dictionary<int, IReadOnlyList<CardCandidate>> { [1] = null };

        // 실행 및 확인: 복원 거부
        Assert.Throws<ArgumentException>(() => PackCardList.Restore(cardsByGrade));
    }
}
