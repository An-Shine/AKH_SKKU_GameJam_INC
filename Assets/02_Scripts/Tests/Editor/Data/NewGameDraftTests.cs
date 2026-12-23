using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 기획 값과 후보 및 시세로 새 판을 조립하는 NewGameDraft 테스트
public class NewGameDraftTests
{
    private const int Seed = 20261222;

    // 시드를 고정해 같은 순서를 되풀이하는 난수
    private sealed class SeededRandom : IRandomSource
    {
        private readonly Random _random = new Random(Seed);

        public int Next(int maxExclusive)
        {
            return _random.Next(maxExclusive);
        }
    }

    // 빌드 기본값 기획
    private static GameSpec CreateSpec()
    {
        return SpecParser.Parse(null, null, null, null);
    }

    // ID가 g5-01처럼 등급과 번호이고 이미지가 있는 후보 count장
    private static IReadOnlyList<CardCandidate> CreateCards(int grade, int count)
    {
        return Enumerable.Range(1, count).Select(number => new CardCandidate($"g{grade}-{number:00}", true)).ToList();
    }

    // 1~8등급 후보 20장씩
    private static Dictionary<int, IReadOnlyList<CardCandidate>> CreateCandidates()
    {
        return Enumerable.Range(1, 8).ToDictionary(grade => grade, grade => CreateCards(grade, 20));
    }

    // 후보가 넉넉한 새 판 초안
    private static NewGameDraft CreateDraft(GameSpec spec = null)
    {
        NewGameDraft.TryCreate(spec ?? CreateSpec(), CreateCandidates(), new SeededRandom(), out var draft);
        return draft;
    }

    // 조회할 카드 모두 2.00인 시세
    private static Dictionary<string, decimal> CreatePrices(NewGameDraft draft)
    {
        return draft.CardIdsToPrice.ToDictionary(id => id, _ => 2.00m);
    }

    // 5등급은 비우고 6~8등급은 모두 50.00인 시세
    private static Dictionary<string, decimal> CreatePricesWithoutGrade5(NewGameDraft draft)
    {
        return new[] { 6, 7, 8 }.SelectMany(grade => IdsOf(draft, grade)).ToDictionary(id => id, _ => 50.00m);
    }

    // 시세가 모두 2.00인 새 판
    private static Game CreateGame()
    {
        var draft = CreateDraft();
        return draft.Complete(CreatePrices(draft));
    }

    // 카드풀의 한 등급 카드 ID
    private static IEnumerable<string> IdsOf(NewGameDraft draft, int grade)
    {
        return draft.CardPoolByGrade[grade].Select(card => card.Id);
    }

    // 등급마다 "등급:서로 다른 카드 가격"
    private static string[] DescribePrices(NewGameDraft draft, Game game, params int[] grades)
    {
        var values = game.ToSave().CardValues;
        return grades.Select(grade => $"{grade}:{string.Join(",", IdsOf(draft, grade).Select(id => values[id]).Distinct().Select(price => price.ToString("0.00##")))}").ToArray();
    }

    // 팩마다 등급별 수록 카드 ID를 순서대로 이은 글자
    private static string[] DescribeCards(Game game)
    {
        return game.Packs.SelectMany(pack => Enumerable.Range(1, 8)
            .Select(grade => $"{grade}:{string.Join(",", pack.Cards.CardsOf(grade).Select(card => card.Id))}")).ToArray();
    }

    [Test]
    public void 등급마다_후보가_20장이면_true다()
    {
        // 준비: 기본 기획 값과 등급마다 후보 20장
        var spec = CreateSpec();
        var candidates = CreateCandidates();

        // 실행: 초안 만들기
        var created = NewGameDraft.TryCreate(spec, candidates, new SeededRandom(), out _);

        // 확인: 성공
        Assert.That(created, Is.True);
    }

    [Test]
    public void 등급_1부터_8의_카드풀_장수는_8_13_16_16_16_10_5_4다()
    {
        // 준비: 후보가 넉넉한 초안
        var draft = CreateDraft();

        // 실행: 등급별 장수 읽기
        var counts = Enumerable.Range(1, 8).Select(grade => draft.CardPoolByGrade[grade].Count).ToArray();

        // 확인: 팩별 수록 수의 합
        Assert.That(counts, Is.EqualTo(new[] { 8, 13, 16, 16, 16, 10, 5, 4 }));
    }

    [Test]
    public void 모든_등급의_카드풀_ID를_모으면_88개가_서로_다르다()
    {
        // 준비: 후보가 넉넉한 초안
        var draft = CreateDraft();

        // 실행: 모든 등급의 ID 모으기
        var ids = draft.CardPoolByGrade.Values.SelectMany(cards => cards).Select(card => card.Id).ToList();

        // 확인: 전체 수와 서로 다른 수 모두 88
        Assert.That(new[] { ids.Count, ids.Distinct().Count() }, Is.EqualTo(new[] { 88, 88 }));
    }

    [Test]
    public void 시세를_조회할_카드는_카드풀의_5부터_8등급_35개와_같다()
    {
        // 준비: 후보가 넉넉한 초안
        var draft = CreateDraft();

        // 실행: 조회할 카드 ID 읽기
        var ids = draft.CardIdsToPrice;

        // 확인: 5~8등급 카드풀 ID 35개
        Assert.That(ids, Has.Count.EqualTo(35).And.EquivalentTo(new[] { 5, 6, 7, 8 }.SelectMany(grade => IdsOf(draft, grade))));
    }

    [Test]
    public void 등급_5를_고정가로_바꾼_기획_값이면_시세를_조회할_카드는_6부터_8등급_19개와_같다()
    {
        // 준비: 5등급만 고정가 3.00으로 바꾼 기획 값
        var spec = CreateSpec();
        var grades = spec.Grades.Select(row => row.Grade == 5
            ? new GradeRow(row.Grade, row.Rarity, row.Label, row.DisplayColor, GradePrice.Fixed(3.00m))
            : row).ToList();
        var draft = CreateDraft(new GameSpec(spec.Packs, grades, spec.Settings, spec.PassiveIncome));

        // 실행: 조회할 카드 ID 읽기
        var ids = draft.CardIdsToPrice;

        // 확인: 6~8등급 카드풀 ID 19개
        Assert.That(ids, Has.Count.EqualTo(19).And.EquivalentTo(new[] { 6, 7, 8 }.SelectMany(grade => IdsOf(draft, grade))));
    }

    [Test]
    public void 등급_7_후보가_필요한_수와_같은_5장이면_true다()
    {
        // 준비: 7등급만 후보 5장
        var candidates = CreateCandidates();
        candidates[7] = CreateCards(7, 5);

        // 실행: 초안 만들기
        var created = NewGameDraft.TryCreate(CreateSpec(), candidates, new SeededRandom(), out _);

        // 확인: 성공
        Assert.That(created, Is.True);
    }

    [Test]
    public void 등급_7_후보가_4장이면_false다()
    {
        // 준비: 7등급만 후보 4장
        var candidates = CreateCandidates();
        candidates[7] = CreateCards(7, 4);

        // 실행: 초안 만들기
        var created = NewGameDraft.TryCreate(CreateSpec(), candidates, new SeededRandom(), out _);

        // 확인: 실패
        Assert.That(created, Is.False);
    }

    [Test]
    public void 등급_7_후보가_4장이면_draft는_null이다()
    {
        // 준비: 7등급만 후보 4장
        var candidates = CreateCandidates();
        candidates[7] = CreateCards(7, 4);

        // 실행: 초안 만들기
        NewGameDraft.TryCreate(CreateSpec(), candidates, new SeededRandom(), out var draft);

        // 확인: 초안 없음
        Assert.That(draft, Is.Null);
    }

    [Test]
    public void 등급_7_후보_5장_중_1장에_이미지가_없으면_false다()
    {
        // 준비: 7등급 후보 4장과 이미지 없는 1장
        var candidates = CreateCandidates();
        candidates[7] = CreateCards(7, 4).Append(new CardCandidate("g7-05", false)).ToList();

        // 실행: 초안 만들기
        var created = NewGameDraft.TryCreate(CreateSpec(), candidates, new SeededRandom(), out _);

        // 확인: 실패
        Assert.That(created, Is.False);
    }

    [Test]
    public void 후보에_7등급이_없으면_false다()
    {
        // 준비: 7등급을 뺀 후보
        var candidates = CreateCandidates();
        candidates.Remove(7);

        // 실행: 초안 만들기
        var created = NewGameDraft.TryCreate(CreateSpec(), candidates, new SeededRandom(), out _);

        // 확인: 실패
        Assert.That(created, Is.False);
    }

    [Test]
    public void spec이_null이면_ArgumentNullException이다()
    {
        // 준비: 넉넉한 후보
        var candidates = CreateCandidates();

        // 실행·확인: 기획 값 없음 거부
        Assert.Throws<ArgumentNullException>(() => NewGameDraft.TryCreate(null, candidates, new SeededRandom(), out _));
    }

    [Test]
    public void candidatesByGrade가_null이면_ArgumentNullException이다()
    {
        // 준비: 기본 기획 값
        var spec = CreateSpec();

        // 실행·확인: 후보 없음 거부
        Assert.Throws<ArgumentNullException>(() => NewGameDraft.TryCreate(spec, null, new SeededRandom(), out _));
    }

    [Test]
    public void random이_null이면_ArgumentNullException이다()
    {
        // 준비: 기본 기획 값과 넉넉한 후보
        var spec = CreateSpec();
        var candidates = CreateCandidates();

        // 실행·확인: 난수 없음 거부
        Assert.Throws<ArgumentNullException>(() => NewGameDraft.TryCreate(spec, candidates, null, out _));
    }

    [Test]
    public void 등급_7_후보_목록이_null이면_ArgumentException이다()
    {
        // 준비: 7등급 목록만 null인 후보
        var spec = CreateSpec();
        var candidates = CreateCandidates();
        candidates[7] = null;

        // 실행·확인: null 목록 거부
        Assert.Throws<ArgumentException>(() => NewGameDraft.TryCreate(spec, candidates, new SeededRandom(), out _));
    }

    [Test]
    public void 판을_완성하면_팩_5개의_등급별_수록_장수가_기획_표와_같다()
    {
        // 준비: 후보가 넉넉한 초안과 시세
        var draft = CreateDraft();
        var prices = CreatePrices(draft);

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 팩마다 수록된 등급과 장수
        var counts = game.Packs.Select(pack => string.Join(" ", Enumerable.Range(1, 8)
            .Where(grade => pack.Cards.CardsOf(grade).Count > 0)
            .Select(grade => $"{grade}:{pack.Cards.CardsOf(grade).Count}")));
        Assert.That(counts, Is.EqualTo(new[] { "1:8 2:5 3:3 5:2", "2:8 3:5 4:3 6:2", "3:8 4:5 5:3 7:2", "4:8 5:5 6:3 8:2", "5:6 6:5 7:3 8:2" }));
    }

    [Test]
    public void 판을_완성하면_모든_팩의_수록_카드는_카드풀의_같은_등급에_있다()
    {
        // 준비: 후보가 넉넉한 초안과 시세
        var draft = CreateDraft();
        var prices = CreatePrices(draft);

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 같은 등급 카드풀에 없는 수록 카드 없음
        var strays = game.Packs.SelectMany(pack => Enumerable.Range(1, 8)
            .SelectMany(grade => pack.Cards.CardsOf(grade).Select(card => card.Id).Except(IdsOf(draft, grade))));
        Assert.That(strays, Is.Empty);
    }

    [Test]
    public void 판을_완성하면_팩끼리_겹치는_카드가_없다()
    {
        // 준비: 시세를 모두 받은 새 판
        var game = CreateGame();

        // 실행: 모든 팩의 수록 카드 모으기
        var ids = game.Packs.SelectMany(pack => Enumerable.Range(1, 8).SelectMany(grade => pack.Cards.CardsOf(grade)))
            .Select(card => card.Id).ToList();

        // 확인: 수록 장수의 합과 서로 다른 카드 수 모두 88
        Assert.That(new[] { ids.Count, ids.Distinct().Count() }, Is.EqualTo(new[] { 88, 88 }));
    }

    [Test]
    public void 등급_5_시세가_2달러이고_6부터_8등급이_50달러면_레어_팩_가격은_6_85다()
    {
        // 준비: 5등급 2.00, 6~8등급 50.00인 시세
        var draft = CreateDraft();
        var prices = CreatePricesWithoutGrade5(draft);
        foreach (var id in IdsOf(draft, 5))
        {
            prices.Add(id, 2.00m);
        }

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 첫 팩 가격
        Assert.That(game.Packs[0].Price.Price, Is.EqualTo(6.85m));
    }

    [Test]
    public void 시세가_모두_2달러면_팩_가격은_6_85와_16_03과_27_38과_46_34와_77_31이다()
    {
        // 준비: 모두 2.00인 시세
        var draft = CreateDraft();
        var prices = CreatePrices(draft);

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 해금 순서대로 팩 가격
        Assert.That(game.Packs.Select(pack => pack.Price.Price), Is.EqualTo(new[] { 6.85m, 16.03m, 27.38m, 46.34m, 77.31m }));
    }

    [Test]
    public void 시세가_모두_2달러면_해금_금액은_없음과_68_50과_240_45와_684_50과_1390_20이다()
    {
        // 준비: 모두 2.00인 시세
        var draft = CreateDraft();
        var prices = CreatePrices(draft);

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 해금 순서대로 해금 금액
        Assert.That(game.Packs.Select(pack => pack.Price.UnlockCost), Is.EqualTo(new decimal?[] { null, 68.50m, 240.45m, 684.50m, 1390.20m }));
    }

    [Test]
    public void 시세가_모두_2달러면_판매_엔딩_금액은_3865_50이다()
    {
        // 준비: 모두 2.00인 시세
        var draft = CreateDraft();
        var prices = CreatePrices(draft);

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 마지막 팩 가격의 50배
        Assert.That(game.ToSave().SalesEndingAmount, Is.EqualTo(3865.50m));
    }

    [Test]
    public void 시세가_모두_2달러면_보유금은_34_25다()
    {
        // 준비: 모두 2.00인 시세
        var draft = CreateDraft();
        var prices = CreatePrices(draft);

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 첫 팩 가격의 5배
        Assert.That(game.Money, Is.EqualTo(34.25m));
    }

    [Test]
    public void 새_판이면_첫_팩만_해금되어_있다()
    {
        // 준비: 모두 2.00인 시세
        var draft = CreateDraft();
        var prices = CreatePrices(draft);

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 팩 다섯 개의 해금 여부
        Assert.That(Enumerable.Range(0, 5).Select(game.IsUnlocked), Is.EqualTo(new[] { true, false, false, false, false }));
    }

    [Test]
    public void 카드풀의_1부터_4등급_카드_가격은_1과_2와_4와_8이다()
    {
        // 준비: 모두 2.00인 시세
        var draft = CreateDraft();
        var prices = CreatePrices(draft);

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 등급마다 모든 카드가 고정가
        Assert.That(DescribePrices(draft, game, 1, 2, 3, 4), Is.EqualTo(new[] { "1:1.00", "2:2.00", "3:4.00", "4:8.00" }));
    }

    [Test]
    public void 카드마다_다른_시세를_주면_각_카드의_가격은_받은_시세의_5배다()
    {
        // 준비: 조회할 순서대로 20.01, 20.02, …인 시세 (5배가 모든 등급의 최저가보다 큼)
        var draft = CreateDraft();
        var ids = draft.CardIdsToPrice;
        var market = ids.Select((_, index) => 20.01m + index * 0.01m).ToArray();
        var prices = ids.Select((id, index) => (id, index)).ToDictionary(pair => pair.id, pair => market[pair.index]);

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 같은 순서로 읽은 카드 가격이 시세의 5배
        var values = game.ToSave().CardValues;
        Assert.That(ids.Select(id => values[id]), Is.EqualTo(market.Select(price => price * 5m)));
    }

    [Test]
    public void 판_설정을_바꾼_기획_값이면_판_설정_다섯_값이_그대로다()
    {
        // 준비: 판 설정 다섯 값을 바꾼 기획 값 (Parse가 매번 새 객체를 만들어 다른 테스트와 무관)
        var spec = CreateSpec();
        spec.Settings.RegistrationBonusRate = 0.4m;
        spec.Settings.CompletionBonusPerPack = 0.2m;
        spec.Settings.KeptHitWeight = 0.02m;
        spec.Settings.TutorialHitPackIndex = 3;
        spec.Settings.AutoProcessPackIndex = 4;
        var draft = CreateDraft(spec);

        // 실행: 판 완성 후 저장 데이터 읽기
        var save = draft.Complete(CreatePrices(draft)).ToSave();

        // 확인: 등록 보너스, 팩 완성 보너스, 보관 가중치, 튜토리얼 팩, 자동 처리 팩
        Assert.That(new[] { save.RegistrationBonusRate, save.CompletionBonusPerPack, save.KeptHitWeight, save.TutorialHitPackIndex, save.AutoProcessPackIndex },
            Is.EqualTo(new[] { 0.4m, 0.2m, 0.02m, 3m, 4m }));
    }

    [Test]
    public void 같은_입력과_같은_시드로_두_번_만들면_수록_카드_ID가_순서까지_같다()
    {
        // 준비: 첫 판
        var first = CreateGame();

        // 실행: 같은 입력으로 둘째 판 만들기
        var second = CreateGame();

        // 확인: 팩별·등급별 수록 카드 ID
        Assert.That(DescribeCards(second), Is.EqualTo(DescribeCards(first)));
    }

    [Test]
    public void 같은_입력과_같은_시드로_두_번_만들면_카드_가격과_팩_가격이_같다()
    {
        // 준비: 첫 판
        var first = CreateGame();

        // 실행: 같은 입력으로 둘째 판 만들기
        var second = CreateGame();

        // 확인: 카드 ID순 가격과 팩 가격
        Assert.That(DescribeAllPrices(second), Is.EqualTo(DescribeAllPrices(first)));
    }

    // 카드 ID순 가격 뒤에 팩 가격을 이은 목록
    private static string[] DescribeAllPrices(Game game)
    {
        return game.ToSave().CardValues.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}:{pair.Value}")
            .Concat(game.Packs.Select(pack => $"{pack.Price.Price}/{pack.Price.UnlockCost}")).ToArray();
    }

    [Test]
    public void 새_판의_저장_데이터를_복원하면_true다()
    {
        // 준비: 완성한 새 판의 저장 데이터
        var save = CreateGame().ToSave();

        // 실행: 복원
        var restored = Game.TryRestore(save, new SeededRandom(), out _);

        // 확인: 성공
        Assert.That(restored, Is.True);
    }

    [Test]
    public void 등급_5_15장의_시세가_1부터_15달러면_시세가_빠진_카드의_가격은_40이다()
    {
        // 준비: 5등급 첫 카드는 시세 없음, 나머지 15장은 1.00~15.00, 6~8등급은 50.00
        var draft = CreateDraft();
        var ids = IdsOf(draft, 5).ToList();
        var prices = CreatePricesWithoutGrade5(draft);
        for (var i = 1; i < ids.Count; i++)
        {
            prices.Add(ids[i], i);
        }

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 5등급 시세만의 중앙값 8.00의 5배
        Assert.That(game.ToSave().CardValues[ids[0]], Is.EqualTo(40.00m));
    }

    [Test]
    public void 등급_8_시세만_하나도_없으면_8등급_카드_4장의_가격은_107_10이다()
    {
        // 준비: 8등급을 뺀 시세
        var draft = CreateDraft();
        var ids = IdsOf(draft, 8).ToList();
        var prices = CreatePrices(draft);
        foreach (var id in ids)
        {
            prices.Remove(id);
        }

        // 실행: 판 완성
        var game = draft.Complete(prices);

        // 확인: 8등급 4장 모두 기본 시세 21.42의 5배
        var values = game.ToSave().CardValues;
        Assert.That(ids.Select(id => values[id]), Is.EqualTo(new[] { 107.10m, 107.10m, 107.10m, 107.10m }));
    }

    [Test]
    public void 시세가_빈_목록이면_5부터_8등급_카드_가격은_기본_시세의_5배다()
    {
        // 준비: 시세를 하나도 받지 못한 초안
        var draft = CreateDraft();

        // 실행: 판 완성
        var game = draft.Complete(new Dictionary<string, decimal>());

        // 확인: 등급마다 모든 카드가 기본 시세의 5배
        Assert.That(DescribePrices(draft, game, 5, 6, 7, 8), Is.EqualTo(new[] { "5:12.75", "6:38.65", "7:61.70", "8:107.10" }));
    }

    [Test]
    public void marketPriceById가_null이면_ArgumentNullException이다()
    {
        // 준비: 후보가 넉넉한 초안
        var draft = CreateDraft();

        // 실행·확인: 시세 목록 없음 거부
        Assert.Throws<ArgumentNullException>(() => draft.Complete(null));
    }

    [Test]
    public void 등급_5_카드_1장의_시세가_음수면_ArgumentOutOfRangeException이다()
    {
        // 준비: 5등급 첫 카드만 -1인 시세
        var draft = CreateDraft();
        var prices = CreatePrices(draft);
        prices[IdsOf(draft, 5).First()] = -1m;

        // 실행·확인: 음수 시세 거부
        Assert.Throws<ArgumentOutOfRangeException>(() => draft.Complete(prices));
    }
}
