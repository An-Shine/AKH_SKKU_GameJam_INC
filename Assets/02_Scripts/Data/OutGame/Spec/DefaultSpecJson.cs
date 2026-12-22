// 서버 표를 못 읽을 때 쓰는 빌드 기본값 (서버 응답과 같은 모양, supabase/migrations의 값과 함께 수정)
internal static class DefaultSpecJson
{
    public const string Packs = @"[
        {""pack_order"":1,""name"":""레어 팩"",""fixed_grades"":[1,1,1,2],""normal_grade"":3,""hit_grade"":5,""base_hit_probability"":0.03,""target_ratio"":1.34,""unlock_multiplier"":null,""grade_counts"":{""1"":8,""2"":5,""3"":3,""5"":2}},
        {""pack_order"":2,""name"":""에픽 팩"",""fixed_grades"":[2,2,3,3],""normal_grade"":4,""hit_grade"":6,""base_hit_probability"":0.03,""target_ratio"":1.27,""unlock_multiplier"":12.5,""grade_counts"":{""2"":8,""3"":5,""4"":3,""6"":2}},
        {""pack_order"":3,""name"":""유니크 팩"",""fixed_grades"":[3,3,4,4],""normal_grade"":5,""hit_grade"":7,""base_hit_probability"":0.025,""target_ratio"":1.26,""unlock_multiplier"":22.7,""grade_counts"":{""3"":8,""4"":5,""5"":3,""7"":2}},
        {""pack_order"":4,""name"":""레전더리 팩"",""fixed_grades"":[4,4,5,5],""normal_grade"":6,""hit_grade"":8,""base_hit_probability"":0.02,""target_ratio"":1.23,""unlock_multiplier"":46.3,""grade_counts"":{""4"":8,""5"":5,""6"":3,""8"":2}},
        {""pack_order"":5,""name"":""미스틱 팩"",""fixed_grades"":[5,5,6,6],""normal_grade"":7,""hit_grade"":8,""base_hit_probability"":0.05,""target_ratio"":1.19,""unlock_multiplier"":65.2,""grade_counts"":{""5"":6,""6"":5,""7"":3,""8"":2}}]";

    public const string Grades = @"[
        {""grade"":1,""rarity"":""Common"",""label"":""C"",""display_color"":""회색"",""fixed_price"":0.10,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":2,""rarity"":""Uncommon"",""label"":""U"",""display_color"":""회색"",""fixed_price"":0.20,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":3,""rarity"":""Rare"",""label"":""R"",""display_color"":""초록"",""fixed_price"":0.40,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":4,""rarity"":""Double rare"",""label"":""RR"",""display_color"":""파랑"",""fixed_price"":1.00,""uses_market_price"":false,""base_market_price"":null},
        {""grade"":5,""rarity"":""Ultra Rare"",""label"":""SR"",""display_color"":""보라"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":2.55},
        {""grade"":6,""rarity"":""Hyper rare"",""label"":""UR"",""display_color"":""보라"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":7.73},
        {""grade"":7,""rarity"":""Illustration rare"",""label"":""AR"",""display_color"":""금색"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":12.34},
        {""grade"":8,""rarity"":""Special illustration rare"",""label"":""SAR"",""display_color"":""금색/무지개"",""fixed_price"":null,""uses_market_price"":true,""base_market_price"":21.42}]";

    public const string Settings = @"[
        {""key"":""starting_money_multiplier"",""value"":5},
        {""key"":""registration_bonus_rate"",""value"":0.50},
        {""key"":""hit_keep_probability_increment"",""value"":0.01},
        {""key"":""pack_completion_bonus_rate"",""value"":0.10},
        {""key"":""sales_ending_multiplier"",""value"":83},
        {""key"":""auto_process_unlock_pack_order"",""value"":3},
        {""key"":""auto_process_speed"",""value"":1.5},
        {""key"":""tutorial_hit_pack_order"",""value"":2},
        {""key"":""api_concurrency"",""value"":8},
        {""key"":""api_timeout_seconds"",""value"":5},
        {""key"":""price_display_min_grade"",""value"":4},
        {""key"":""save_min_interval_seconds"",""value"":3},
        {""key"":""password_min_length"",""value"":6},
        {""key"":""passive_income_interval_seconds"",""value"":10},
        {""key"":""passive_income_base_amount"",""value"":1.00}]";

    public const string Tiers = @"[{""registered_count"":10,""extra_amount"":0.50},{""registered_count"":30,""extra_amount"":0.50}]";
}
