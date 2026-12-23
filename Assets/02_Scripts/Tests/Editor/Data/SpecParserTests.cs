using System.Linq;
using NUnit.Framework;

// 서버 기획 표 해석과 표별 기본값 대체 테스트
public class SpecParserTests
{
    // 기본값과 구분되도록 이름과 수치 하나씩을 바꾼 서버 응답
    private const string Packs = @"[
        {""pack_order"":5,""fever_limit"":11,""name"":""서버 미스틱"",""normal_grade"":7,""hit_grade"":8,""base_hit_probability"":0.05000,""target_ratio"":1.190,""unlock_multiplier"":65.200,""grade_counts"":{""5"":30,""6"":20,""7"":15,""8"":8}},
        {""pack_order"":1,""fever_limit"":10,""name"":""서버 레어"",""normal_grade"":3,""hit_grade"":5,""base_hit_probability"":0.03000,""target_ratio"":1.340,""unlock_multiplier"":null,""grade_counts"":{""1"":20,""2"":15,""3"":10,""5"":5}},
        {""pack_order"":3,""fever_limit"":15,""name"":""서버 유니크"",""normal_grade"":5,""hit_grade"":7,""base_hit_probability"":0.02500,""target_ratio"":1.260,""unlock_multiplier"":22.700,""grade_counts"":{""3"":20,""4"":15,""5"":10,""7"":5}},
        {""pack_order"":2,""fever_limit"":12,""name"":""서버 에픽"",""normal_grade"":4,""hit_grade"":6,""base_hit_probability"":0.03000,""target_ratio"":1.270,""unlock_multiplier"":12.500,""grade_counts"":{""2"":20,""3"":15,""4"":10,""6"":5}},
        {""pack_order"":4,""fever_limit"":15,""name"":""서버 레전더리"",""normal_grade"":6,""hit_grade"":8,""base_hit_probability"":0.02000,""target_ratio"":1.230,""unlock_multiplier"":46.300,""grade_counts"":{""4"":20,""5"":15,""6"":10,""8"":5}}]";

    private const string Grades = @"[
        {""grade"":1,""rarity"":""Common"",""label"":""C"",""display_color"":""회색"",""fixed_price"":0.11,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":2,""rarity"":""Uncommon"",""label"":""U"",""display_color"":""회색"",""fixed_price"":0.20,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":3,""rarity"":""Rare"",""label"":""R"",""display_color"":""초록"",""fixed_price"":0.40,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":4,""rarity"":""Double rare"",""label"":""RR"",""display_color"":""파랑"",""fixed_price"":1.00,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":5,""rarity"":""Ultra Rare"",""label"":""SR"",""display_color"":""보라"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":2.55},
        {""grade"":6,""rarity"":""Hyper rare"",""label"":""UR"",""display_color"":""보라"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":7.73},
        {""grade"":7,""rarity"":""Illustration rare"",""label"":""AR"",""display_color"":""금색"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":12.34},
        {""grade"":8,""rarity"":""Special illustration rare"",""label"":""SAR"",""display_color"":""금색/무지개"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":21.42}]";

    private const string Settings = @"[
        {""key"":""starting_money_multiplier"",""value"":5.0000},
        {""key"":""registration_bonus_rate"",""value"":0.5000},
        {""key"":""hit_keep_probability_cap"",""value"":null},
        {""key"":""pack_completion_bonus_rate"",""value"":0.1000},
        {""key"":""sales_ending_multiplier"",""value"":83.0000},
        {""key"":""auto_process_unlock_pack_order"",""value"":3.0000},
        {""key"":""auto_process_speed"",""value"":1.5000},
        {""key"":""tutorial_hit_pack_order"",""value"":2.0000},
        {""key"":""price_display_min_grade"",""value"":4.0000},
        {""key"":""save_min_interval_seconds"",""value"":5.0000},
        {""key"":""password_min_length"",""value"":6.0000},
        {""key"":""passive_income_interval_seconds"",""value"":10.0000},
        {""key"":""passive_income_base_amount"",""value"":2.0000}]";

    private const string Tiers = @"[{""registered_count"":30,""extra_amount"":0.50},{""registered_count"":10,""extra_amount"":0.75}]";

    private static GameSpec Parse(string packs = Packs, string grades = Grades, string settings = Settings, string tiers = Tiers)
    {
        return SpecParser.Parse(packs, grades, settings, tiers);
    }

    private static string Replace(string json, string from, string to)
    {
        // 바꿀 글자가 없어 원본으로 통과하는 준비 실수 방지
        Assert.That(json, Does.Contain(from));
        return json.Replace(from, to);
    }

    // 표마다 서버 값을 썼는지: 팩, 등급, 설정, 구간
    private static bool[] UsesServer(GameSpec spec)
    {
        return new[]
        {
            spec.Packs[0].Name == "서버 레어",
            spec.Grades[0].Price.Price == 0.11m,
            spec.Settings.SaveMinIntervalSeconds == 5m && spec.PassiveIncome.BaseAmount == 2m,
            spec.PassiveIncome.Tiers.Any(tier => tier.ExtraAmount == 0.75m)
        };
    }

    [Test]
    public void 네_표가_모두_올바르면_모두_서버_값이다()
    {
        Assert.That(UsesServer(Parse()), Is.EqualTo(new[] { true, true, true, true }));
    }

    [Test]
    public void 올바른_표면_팩_5개와_등급_8개와_구간_2개다()
    {
        var spec = Parse();
        Assert.That(new[] { spec.Packs.Count, spec.Grades.Count, spec.PassiveIncome.Tiers.Count }, Is.EqualTo(new[] { 5, 8, 2 }));
    }

    [Test]
    public void 에픽_팩의_슬롯과_비율이_표와_같다()
    {
        var epic = Parse().Packs[1];
        Assert.That(epic.Slots.FrontGrades, Is.EqualTo(new[] { 2, 2, 2, 2, 2, 2, 3, 3, 3, 4 }));
        Assert.That(new[] { epic.Slots.NormalGrade, epic.Slots.HitGrade }, Is.EqualTo(new[] { 4, 6 }));
        Assert.That(new[] { epic.Slots.BaseHitChance, epic.TargetRatio, epic.UnlockMultiplier.Value }, Is.EqualTo(new[] { 0.03m, 1.27m, 12.5m }));
    }

    [Test]
    public void Fever_천장은_서버_값을_쓰고_기본값은_10_12_15_15_10이다()
    {
        Assert.That(Parse().Packs.Select(pack => pack.Slots.FeverLimit), Is.EqualTo(new[] { 10, 12, 15, 15, 11 }));
        Assert.That(Parse(packs: null).Packs.Select(pack => pack.Slots.FeverLimit), Is.EqualTo(new[] { 10, 12, 15, 15, 10 }));
    }

    [Test]
    public void Fever_천장_열이_없으면_나머지는_서버_값이고_천장만_기본값이다()
    {
        var spec = Parse(packs: Replace(Packs, @"""fever_limit"":11,", ""));
        Assert.That((spec.Packs[4].Name, spec.Packs[4].Slots.FeverLimit), Is.EqualTo(("서버 미스틱", 10)));
    }

    [Test]
    public void 에픽_팩의_등급별_수록_수가_표와_같다()
    {
        var counts = Parse().Packs[1].Cards.CardCountByGrade.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}:{pair.Value}");
        Assert.That(counts, Is.EqualTo(new[] { "2:20", "3:15", "4:10", "6:5" }));
    }

    [Test]
    public void 도감_칸은_모든_팩이_낮은_등급부터_7_6_4_1이다()
    {
        var counts = Parse().Packs.Select(pack => string.Join(" ", Enumerable.Range(1, 8).Where(grade => pack.Cards.DexCountByGrade.ContainsKey(grade))
            .Select(grade => $"{grade}:{pack.Cards.DexCountByGrade[grade]}")));
        Assert.That(counts, Is.EqualTo(new[] { "1:7 2:6 3:4 5:1", "2:7 3:6 4:4 6:1", "3:7 4:6 5:4 7:1", "4:7 5:6 6:4 8:1", "5:7 6:6 7:4 8:1" }));
    }

    [Test]
    public void 팩_행이_섞여_와도_해금_순서대로다()
    {
        Assert.That(Parse().Packs.Select(pack => pack.Name), Is.EqualTo(new[] { "서버 레어", "서버 에픽", "서버 유니크", "서버 레전더리", "서버 미스틱" }));
    }

    [Test]
    public void 고정가_등급과_시세_등급의_가격을_구분한다()
    {
        var grades = Parse().Grades;
        Assert.That(grades.Select(grade => grade.Price.IsFixed), Is.EqualTo(new[] { true, true, true, true, false, false, false, false }));
        Assert.That(grades[7].Price.Price, Is.EqualTo(21.42m));
    }

    [Test]
    public void 시세_등급은_배율_5와_등급별_최저가_10_20_30_70을_쓴다()
    {
        var prices = Parse().Grades.Skip(4).Select(grade => grade.Price).ToArray();
        Assert.That(prices.Select(price => price.Multiplier), Is.EqualTo(new[] { 5m, 5m, 5m, 5m }));
        Assert.That(prices.Select(price => price.MinPrice), Is.EqualTo(new[] { 10m, 20m, 30m, 70m }));
    }

    [Test]
    public void 팩_순서_설정은_0부터_세는_인덱스가_된다()
    {
        var settings = Parse().Settings;
        Assert.That(new[] { settings.TutorialHitPackIndex, settings.AutoProcessPackIndex }, Is.EqualTo(new[] { 1, 2 }));
    }

    [TestCase(@"""base_hit_probability"":0.02500", @"""base_hit_probability"":1.01")]
    [TestCase(@"""base_hit_probability"":0.02500", @"""base_hit_probability"":-0.01")]
    [TestCase(@"""fever_limit"":12", @"""fever_limit"":0")]
    [TestCase(@"""target_ratio"":1.260", @"""target_ratio"":1")]
    [TestCase(@"{""3"":20,""4"":15", @"{""3"":0,""4"":15")]
    [TestCase(@"{""3"":20,""4"":15", @"{""3"":20,""9"":5,""4"":15")]
    [TestCase(@"{""3"":20,""4"":15", @"{""3"":20.5,""4"":15")]
    [TestCase(@"""normal_grade"":5", @"""normal_grade"":6")]
    [TestCase(@"{""3"":20,""4"":15", @"{""3"":8,""4"":5")]
    [TestCase(@"{""3"":20,""4"":15,", @"{""3"":20,")]
    [TestCase(@"""unlock_multiplier"":22.700", @"""unlock_multiplier"":null")]
    [TestCase(@"""unlock_multiplier"":null", @"""unlock_multiplier"":3")]
    [TestCase(@"""pack_order"":4", @"""pack_order"":3")]
    [TestCase(@"""pack_order"":4,", "")]
    [TestCase(@"""name"":""서버 유니크"",", "")]
    public void 팩_한_줄이_잘못되면_팩_표만_기본값이다(string from, string to)
    {
        Assert.That(UsesServer(Parse(packs: Replace(Packs, from, to))), Is.EqualTo(new[] { false, true, true, true }));
    }

    [TestCase(@"""fixed_price"":0.40", @"""fixed_price"":null")]
    [TestCase(@"""fixed_price"":0.40", @"""fixed_price"":0")]
    [TestCase(@"""base_market_price"":7.73", @"""base_market_price"":-1")]
    [TestCase(@"""rarity"":""Rare""", @"""rarity"":""Common""")]
    [TestCase(@"""rarity"":""Rare""", @"""rarity"":""""")]
    [TestCase(@"""grade"":8", @"""grade"":9")]
    [TestCase(@"""uses_market_price"":true,""base_market_price"":7.73", @"""base_market_price"":7.73")]
    public void 등급_한_줄이_잘못되면_등급_표만_기본값이다(string from, string to)
    {
        Assert.That(UsesServer(Parse(grades: Replace(Grades, from, to))), Is.EqualTo(new[] { true, false, true, true }));
    }

    [TestCase(@"{""key"":""passive_income_base_amount"",""value"":2.0000}", @"{""key"":""other"",""value"":1}")]
    [TestCase(@"""passive_income_base_amount"",""value"":2.0000", @"""passive_income_base_amount"",""value"":2.005")]
    [TestCase(@"""passive_income_interval_seconds"",""value"":10.0000", @"""passive_income_interval_seconds"",""value"":0")]
    [TestCase(@"""registration_bonus_rate"",""value"":0.5000", @"""registration_bonus_rate"",""value"":1.1")]
    [TestCase(@"""registration_bonus_rate"",""value"":0.5000", @"""registration_bonus_rate"",""value"":null")]
    [TestCase(@"""sales_ending_multiplier"",""value"":83.0000", @"""sales_ending_multiplier"",""value"":0")]
    [TestCase(@"""tutorial_hit_pack_order"",""value"":2.0000", @"""tutorial_hit_pack_order"",""value"":6")]
    [TestCase(@"""tutorial_hit_pack_order"",""value"":2.0000", @"""tutorial_hit_pack_order"",""value"":1.5")]
    public void 설정_하나가_빠지거나_잘못되면_설정_표만_기본값이다(string from, string to)
    {
        Assert.That(UsesServer(Parse(settings: Replace(Settings, from, to))), Is.EqualTo(new[] { true, true, false, true }));
    }

    [TestCase(@"""registered_count"":10", @"""registered_count"":30")]
    [TestCase(@"""registered_count"":10", @"""registered_count"":-1")]
    [TestCase(@"""extra_amount"":0.50", @"""extra_amount"":0.505")]
    [TestCase(@"""extra_amount"":0.50", @"""extra_amount"":-0.5")]
    [TestCase(@"""extra_amount"":0.50", @"""extra_amount"":null")]
    public void 구간_한_줄이_잘못되면_구간_표만_기본값이다(string from, string to)
    {
        Assert.That(UsesServer(Parse(tiers: Replace(Tiers, from, to))), Is.EqualTo(new[] { true, true, true, false }));
    }

    [Test]
    public void 저장_간격은_서버_값이_5면_5이고_기본값은_3이다()
    {
        Assert.That(Parse().Settings.SaveMinIntervalSeconds, Is.EqualTo(5m));
        Assert.That(Parse(settings: null).Settings.SaveMinIntervalSeconds, Is.EqualTo(3m));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("<html>502</html>")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("[null]")]
    [TestCase("{}")]
    [TestCase("[{\"pack_order\":")]
    public void 네_표를_모두_읽지_못하면_예외_없이_기본값으로_시작한다(string json)
    {
        var spec = SpecParser.Parse(json, json, json, json);
        Assert.That(spec.Packs.Select(pack => pack.Name), Is.EqualTo(new[] { "레어 팩", "에픽 팩", "유니크 팩", "레전더리 팩", "미스틱 팩" }));
        Assert.That(new[] { spec.PassiveIncome.IntervalSeconds, spec.PassiveIncome.AmountFor(0), spec.PassiveIncome.AmountFor(30) }, Is.EqualTo(new[] { 10m, 10m, 20m }));
        Assert.That(spec.Grades.Select(grade => grade.Price.Price), Is.EqualTo(new[] { 1m, 2m, 4m, 8m, 2.55m, 7.73m, 12.34m, 21.42m }));
        Assert.That(spec.Packs.Select(pack => pack.UnlockMultiplier), Is.EqualTo(new decimal?[] { null, 10m, 15m, 25m, 30m }));
        Assert.That(spec.Settings.SalesEndingMultiplier, Is.EqualTo(50m));
    }

    [Test]
    public void 상한_없음을_뜻하는_null은_잘못된_값이_아니다()
    {
        // 준비: 쓰지 않는 상한 설정이 null인 응답
        Assert.That(Settings, Does.Contain(@"""hit_keep_probability_cap"",""value"":null"));
        Assert.That(UsesServer(Parse())[2], Is.True);
    }
}
