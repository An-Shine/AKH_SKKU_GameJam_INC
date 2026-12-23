// 서버 표를 못 읽을 때 쓰는 빌드 기본값 (서버 응답과 같은 모양, supabase/migrations의 값과 함께 수정)
internal static class DefaultSpecJson
{
    public const string Packs = @"[
        {""pack_order"":1,""name"":""레어 팩"",""normal_grade"":3,""hit_grade"":5,""base_hit_probability"":0.03,""target_ratio"":1.34,""unlock_multiplier"":null,""grade_counts"":{""1"":20,""2"":15,""3"":10,""5"":5}},
        {""pack_order"":2,""name"":""에픽 팩"",""normal_grade"":4,""hit_grade"":6,""base_hit_probability"":0.03,""target_ratio"":1.27,""unlock_multiplier"":10,""grade_counts"":{""2"":20,""3"":15,""4"":10,""6"":5}},
        {""pack_order"":3,""name"":""유니크 팩"",""normal_grade"":5,""hit_grade"":7,""base_hit_probability"":0.025,""target_ratio"":1.26,""unlock_multiplier"":15,""grade_counts"":{""3"":20,""4"":15,""5"":10,""7"":5}},
        {""pack_order"":4,""name"":""레전더리 팩"",""normal_grade"":6,""hit_grade"":8,""base_hit_probability"":0.02,""target_ratio"":1.23,""unlock_multiplier"":25,""grade_counts"":{""4"":20,""5"":15,""6"":10,""8"":5}},
        {""pack_order"":5,""name"":""미스틱 팩"",""normal_grade"":7,""hit_grade"":8,""base_hit_probability"":0.05,""target_ratio"":1.19,""unlock_multiplier"":30,""grade_counts"":{""5"":30,""6"":20,""7"":15,""8"":8}}]";

    public const string Grades = @"[
        {""grade"":1,""rarity"":""Common"",""label"":""C"",""display_color"":""회색"",""fixed_price"":1.00,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":2,""rarity"":""Uncommon"",""label"":""U"",""display_color"":""회색"",""fixed_price"":2.00,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":3,""rarity"":""Rare"",""label"":""R"",""display_color"":""초록"",""fixed_price"":4.00,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":4,""rarity"":""Double rare"",""label"":""RR"",""display_color"":""파랑"",""fixed_price"":8.00,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":5,""rarity"":""Ultra Rare"",""label"":""SR"",""display_color"":""보라"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":2.55},
        {""grade"":6,""rarity"":""Hyper rare"",""label"":""UR"",""display_color"":""보라"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":7.73},
        {""grade"":7,""rarity"":""Illustration rare"",""label"":""AR"",""display_color"":""금색"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":12.34},
        {""grade"":8,""rarity"":""Special illustration rare"",""label"":""SAR"",""display_color"":""금색/무지개"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":21.42}]";

    public const string Settings = @"[
        {""key"":""starting_money_multiplier"",""value"":5},
        {""key"":""registration_bonus_rate"",""value"":0.50},
        {""key"":""pack_completion_bonus_rate"",""value"":0.10},
        {""key"":""sales_ending_multiplier"",""value"":50},
        {""key"":""auto_process_unlock_pack_order"",""value"":3},
        {""key"":""auto_process_speed"",""value"":1.5},
        {""key"":""tutorial_hit_pack_order"",""value"":2},
        {""key"":""price_display_min_grade"",""value"":4},
        {""key"":""save_min_interval_seconds"",""value"":3},
        {""key"":""password_min_length"",""value"":6},
        {""key"":""passive_income_interval_seconds"",""value"":10},
        {""key"":""passive_income_base_amount"",""value"":10.00}]";

    public const string Tiers = @"[{""registered_count"":10,""extra_amount"":5.00},{""registered_count"":30,""extra_amount"":5.00}]";
}
