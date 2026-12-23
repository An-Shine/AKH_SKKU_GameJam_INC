using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

// 서버 기획 표 JSON을 검사해 기획 값으로 바꾸고 문제가 있는 표만 빌드 기본값 사용
public static class SpecParser
{
    private const int PackCount = 5;
    private const int GradeCount = 8;

    // 서버 packs 표에 열이 없어 빌드 값으로 정하는 앞 4장의 등급 비율과 낮은 등급부터의 도감 칸 수 (2026-12-23 결정)
    // 5번째 카드의 평소 등급보다 두 단계 낮은 등급 60%, 한 단계 낮은 등급 30%, 같은 등급 10%
    private static readonly int[] FrontGradeOffsets = { -2, -2, -2, -2, -2, -2, -1, -1, -1, 0 };
    private static readonly int[] DexCounts = { 7, 6, 4, 1 };

    // 서버 packs 표에 fever_limit 열이 없을 때 쓰는 팩 순서별 Fever 천장
    private static readonly int[] DefaultFeverLimits = { 10, 12, 15, 15, 10 };

    // 서버 grades 표에 열이 없어 빌드 값으로 정하는 시세 배율과 5~8등급 최저가 (2026-12-23 결정)
    private const decimal MarketPriceMultiplier = 5m;
    private static readonly Dictionary<int, decimal> MinMarketPrices = new Dictionary<int, decimal> { { 5, 10m }, { 6, 20m }, { 7, 30m }, { 8, 70m } };

    public static GameSpec Parse(string packsJson, string gradesJson, string settingsJson, string tiersJson)
    {
        // 표마다 따로 해석하고 실패한 표만 같은 해석 코드로 기본값 읽기
        var packs = ReadPacks(packsJson) ?? ReadPacks(DefaultSpecJson.Packs);
        var grades = ReadGrades(gradesJson) ?? ReadGrades(DefaultSpecJson.Grades);
        var settings = ReadSettings(settingsJson) ?? ReadSettings(DefaultSpecJson.Settings);
        var tiers = ReadTiers(tiersJson) ?? ReadTiers(DefaultSpecJson.Tiers);

        // 자동 수익은 settings의 간격과 기본액에 구간 표를 합쳐 조립
        var passiveIncome = new PassiveIncomeSpec(settings["passive_income_interval_seconds"], settings["passive_income_base_amount"], tiers);
        return new GameSpec(packs, grades, ToSettings(settings), passiveIncome);
    }

    private static IReadOnlyList<PackRow> ReadPacks(string json)
    {
        // 순서 1~5가 하나씩 있고 모든 줄이 허용 범위인 표만 사용
        var rows = ReadRows<PackJson>(json)?.OrderBy(row => row.Order).ToList();
        if (rows == null || !rows.Select(row => row.Order).SequenceEqual(Enumerable.Range(1, PackCount)) || !rows.All(IsValid))
        {
            return null;
        }
        return rows.Select(row => new PackRow(row.Name,
            new PackSlots(FrontGradeOffsets.Select(offset => row.NormalGrade + offset).ToArray(), row.NormalGrade, row.HitGrade, row.BaseHitChance,
                row.FeverLimit ?? DefaultFeverLimits[row.Order - 1]),
            new PackSpec(row.GradeCounts, GradesOf(row).Zip(DexCounts, (grade, count) => (grade, count)).ToDictionary(pair => pair.grade, pair => pair.count)), row.TargetRatio, row.UnlockMultiplier)).ToArray();
    }

    private static IEnumerable<int> GradesOf(PackJson row)
    {
        // 카드풀의 등급을 낮은 것부터 나열
        return row.GradeCounts.Keys.OrderBy(grade => grade);
    }

    private static bool IsValid(PackJson row)
    {
        // 확률과 천장 및 비율 범위, 도감 칸을 채울 수 있는 카드풀인지와 슬롯 등급의 수록 여부, 첫 팩만 해금 배수가 없는지 검사
        return !string.IsNullOrEmpty(row.Name)
            && row.GradeCounts != null
            && row.GradeCounts.Count == DexCounts.Length
            && row.GradeCounts.Keys.All(grade => grade >= 1 && grade <= GradeCount)
            && GradesOf(row).Zip(DexCounts, (grade, count) => row.GradeCounts[grade] >= count).All(isEnough => isEnough)
            && FrontGradeOffsets.Select(offset => row.NormalGrade + offset).Append(row.HitGrade).All(row.GradeCounts.ContainsKey)
            && row.BaseHitChance >= 0m && row.BaseHitChance <= 1m
            && (row.FeverLimit == null || row.FeverLimit >= 1)
            && row.TargetRatio > 1m
            && (row.Order == 1 ? row.UnlockMultiplier == null : row.UnlockMultiplier > 0m);
    }

    private static IReadOnlyList<GradeRow> ReadGrades(string json)
    {
        // 등급 1~8이 하나씩 있고 rarity가 겹치지 않으며 쓰는 가격이 양수인 표만 사용
        var rows = ReadRows<GradeJson>(json)?.OrderBy(row => row.Grade).ToList();
        if (rows == null
            || !rows.Select(row => row.Grade).SequenceEqual(Enumerable.Range(1, GradeCount))
            || rows.Select(row => row.Rarity).Distinct().Count() != GradeCount
            || !rows.All(row => !string.IsNullOrEmpty(row.Rarity) && row.Label != null && row.DisplayColor != null && row.Price > 0m))
        {
            return null;
        }
        return rows.Select(row => new GradeRow(row.Grade, row.Rarity, row.Label, row.DisplayColor,
            row.UsesMarketPrice ? GradePrice.Market(row.Price.Value, MarketPriceMultiplier, MinMarketPrices.GetValueOrDefault(row.Grade)) : GradePrice.Fixed(row.Price.Value))).ToArray();
    }

    private static Dictionary<string, decimal> ReadSettings(string json)
    {
        // 값이 있는 키만 모으고 겹친 키는 잘못된 표로 처리
        var rows = ReadRows<SettingJson>(json)?.Where(row => row.Key != null && row.Value.HasValue).ToList();
        if (rows == null || rows.Select(row => row.Key).Distinct().Count() != rows.Count)
        {
            return null;
        }
        var values = rows.ToDictionary(row => row.Key, row => row.Value.Value);

        // 게임이 쓰는 키가 모두 있고 허용 범위인지 검사
        bool Has(string key, Func<decimal, bool> isValid) => values.TryGetValue(key, out decimal value) && isValid(value);
        bool HasWhole(string key, int min, int max) => Has(key, value => value % 1m == 0m && value >= min && value <= max);
        bool isValidTable = Has("starting_money_multiplier", value => value > 0m)
            && Has("registration_bonus_rate", value => value >= 0m && value <= 1m)
            && Has("pack_completion_bonus_rate", value => value >= 0m)
            && Has("sales_ending_multiplier", value => value > 0m)
            && HasWhole("auto_process_unlock_pack_order", 1, PackCount)
            && Has("auto_process_speed", value => value > 0m)
            && HasWhole("tutorial_hit_pack_order", 1, PackCount)
            && HasWhole("price_display_min_grade", 1, GradeCount)
            && Has("save_min_interval_seconds", value => value >= 0m)
            && HasWhole("password_min_length", 1, 100)
            && Has("passive_income_interval_seconds", value => value > 0m)
            && Has("passive_income_base_amount", IsCents);
        return isValidTable ? values : null;
    }

    private static SettingsSpec ToSettings(IReadOnlyDictionary<string, decimal> values)
    {
        // 검사를 마친 값 옮기기, 1부터 세는 팩 순서는 0부터 세는 인덱스로 변환
        return new SettingsSpec
        {
            StartingMoneyMultiplier = values["starting_money_multiplier"],
            RegistrationBonusRate = values["registration_bonus_rate"],
            CompletionBonusPerPack = values["pack_completion_bonus_rate"],
            SalesEndingMultiplier = values["sales_ending_multiplier"],
            AutoProcessPackIndex = (int)values["auto_process_unlock_pack_order"] - 1,
            AutoProcessSpeed = values["auto_process_speed"],
            TutorialHitPackIndex = (int)values["tutorial_hit_pack_order"] - 1,
            PriceDisplayMinGrade = (int)values["price_display_min_grade"],
            SaveMinIntervalSeconds = values["save_min_interval_seconds"],
            PasswordMinLength = (int)values["password_min_length"]
        };
    }

    private static IReadOnlyList<PassiveIncomeTier> ReadTiers(string json)
    {
        // 문턱이 겹치지 않고 금액이 센트 단위인 표만 사용
        var rows = ReadRows<TierJson>(json);
        if (rows == null
            || rows.Select(row => row.RegisteredCount).Distinct().Count() != rows.Count
            || !rows.All(row => row.RegisteredCount >= 0 && IsCents(row.ExtraAmount)))
        {
            return null;
        }
        return rows.Select(row => new PassiveIncomeTier(row.RegisteredCount, row.ExtraAmount)).ToArray();
    }

    private static bool IsCents(decimal amount)
    {
        // 센트 단위의 0 이상 금액
        return amount >= 0m && decimal.Round(amount, 2) == amount;
    }

    private static List<T> ReadRows<T>(string json) where T : class
    {
        // 응답 없음과 JSON 오류 및 빈 표를 모두 못 읽은 표로 처리
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }
        try
        {
            var rows = JsonConvert.DeserializeObject<List<T>>(json);
            return rows == null || rows.Count == 0 || rows.Contains(null) ? null : rows;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // packs 응답 한 줄, 빠진 열은 오류
    [JsonObject(ItemRequired = Required.Always)]
    private sealed class PackJson
    {
        [JsonProperty("pack_order")] public int Order { get; set; }
        [JsonProperty("name")] public string Name { get; set; }
        [JsonProperty("normal_grade")] public int NormalGrade { get; set; }
        [JsonProperty("hit_grade")] public int HitGrade { get; set; }
        [JsonProperty("base_hit_probability")] public decimal BaseHitChance { get; set; }
        [JsonProperty("fever_limit", Required = Required.Default)] public int? FeverLimit { get; set; }
        [JsonProperty("target_ratio")] public decimal TargetRatio { get; set; }
        [JsonProperty("unlock_multiplier", Required = Required.AllowNull)] public decimal? UnlockMultiplier { get; set; }
        [JsonProperty("grade_counts")] public Dictionary<int, int> GradeCounts { get; set; }
    }

    // grades 응답 한 줄, 빠진 열은 오류
    [JsonObject(ItemRequired = Required.Always)]
    private sealed class GradeJson
    {
        [JsonProperty("grade")] public int Grade { get; set; }
        [JsonProperty("rarity")] public string Rarity { get; set; }
        [JsonProperty("label")] public string Label { get; set; }
        [JsonProperty("display_color")] public string DisplayColor { get; set; }
        [JsonProperty("uses_market_price")] public bool UsesMarketPrice { get; set; }
        [JsonProperty("fixed_price", Required = Required.AllowNull)] public decimal? FixedPrice { get; set; }
        [JsonProperty("base_market_price", Required = Required.AllowNull)] public decimal? BaseMarketPrice { get; set; }

        // 등급이 실제로 쓰는 가격
        [JsonIgnore] public decimal? Price => UsesMarketPrice ? BaseMarketPrice : FixedPrice;
    }

    // settings 응답 한 줄
    private sealed class SettingJson
    {
        [JsonProperty("key")] public string Key { get; set; }
        [JsonProperty("value")] public decimal? Value { get; set; }
    }

    // passive_income_tiers 응답 한 줄, 빠진 열은 오류
    [JsonObject(ItemRequired = Required.Always)]
    private sealed class TierJson
    {
        [JsonProperty("registered_count")] public int RegisteredCount { get; set; }
        [JsonProperty("extra_amount")] public decimal ExtraAmount { get; set; }
    }
}
