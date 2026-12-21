begin;

-- 기획서 2장의 rarity 원문과 표시 색 유지 및 5~8등급 최종 대체 시세 지정
insert into public.grades (grade, rarity, label, display_color, fixed_price, uses_market_price, base_market_price)
values
    (1, 'Common', 'C', '회색', 0.10, false, null),
    (2, 'Uncommon', 'U', '회색', 0.20, false, null),
    (3, 'Rare', 'R', '초록', 0.40, false, null),
    (4, 'Double rare', 'RR', '파랑', 1.00, false, null),
    (5, 'Ultra Rare', 'SR', '보라', null, true, 2.55),
    (6, 'Hyper rare', 'UR', '보라', null, true, 7.73),
    (7, 'Illustration rare', 'AR', '금색', null, true, 12.34),
    (8, 'Special illustration rare', 'SAR', '금색/무지개', null, true, 21.42)
on conflict (grade) do update set
    rarity = excluded.rarity,
    label = excluded.label,
    display_color = excluded.display_color,
    fixed_price = excluded.fixed_price,
    uses_market_price = excluded.uses_market_price,
    base_market_price = excluded.base_market_price;

-- 기획서 3장의 팩 구성과 비율 저장 및 판마다 계산하는 팩 가격 제외
-- 시작 팩의 해금 배수는 NULL이며 수록 수 객체의 키는 등급 숫자
insert into public.packs (pack_order, name, fixed_grades, normal_grade, hit_grade,
    base_hit_probability, target_ratio, unlock_multiplier, grade_counts)
values
    (1, '레어 팩', array[1,1,1,2], 3, 5, 0.03, 1.34, null, '{"1":8,"2":5,"3":3,"5":2}'),
    (2, '에픽 팩', array[2,2,3,3], 4, 6, 0.03, 1.27, 12.5, '{"2":8,"3":5,"4":3,"6":2}'),
    (3, '유니크 팩', array[3,3,4,4], 5, 7, 0.025, 1.26, 22.7, '{"3":8,"4":5,"5":3,"7":2}'),
    (4, '레전더리 팩', array[4,4,5,5], 6, 8, 0.02, 1.23, 46.3, '{"4":8,"5":5,"6":3,"8":2}'),
    (5, '미스틱 팩', array[5,5,6,6], 7, 8, 0.05, 1.19, 65.2, '{"5":6,"6":5,"7":3,"8":2}')
on conflict (pack_order) do update set
    name = excluded.name,
    fixed_grades = excluded.fixed_grades,
    normal_grade = excluded.normal_grade,
    hit_grade = excluded.hit_grade,
    base_hit_probability = excluded.base_hit_probability,
    target_ratio = excluded.target_ratio,
    unlock_multiplier = excluded.unlock_multiplier,
    grade_counts = excluded.grade_counts;

-- 기획서 11장의 나머지 단일 수치와 3장의 팩당 카드 수 저장
-- 비율은 0~1 단위이며 팩을 가리키는 값은 packs의 순서 사용
-- 상한 없음은 NULL이며 파산 방지 조건과 최초 개봉 판정은 게임 규칙에서 처리
insert into public.settings (key, value, description)
values
    ('starting_money_multiplier', 5, '레어 팩 가격 대비 시작 자금 배수'),
    ('registration_bonus_rate', 0.50, '처음 얻은 일반 카드 가치 대비 등록 보너스 비율'),
    ('hit_keep_probability_increment', 0.01, '히트 카드 한 장 보관 시 해당 팩 히트 확률 증가량'),
    ('hit_keep_probability_cap', null, '히트 보관 가중치 상한 없음 및 미적용'),
    ('pack_completion_bonus_rate', 0.10, '팩 하나 완성 시 모든 판매에 누적 적용하는 보너스 비율'),
    ('sales_ending_multiplier', 83, '미스틱 팩 가격 대비 판매 엔딩 금액 배수'),
    ('auto_process_unlock_pack_order', 3, '자동 처리 해금 기준인 유니크 팩 순서'),
    ('auto_process_speed', 1.5, '자동 처리 연출 배속 임시값'),
    ('reservation_cap', null, '구매 예약 상한 없음 및 미적용'),
    ('tutorial_hit_pack_order', 2, '새 게임 첫 개봉 히트 확정 대상인 에픽 팩 순서'),
    ('bankruptcy_rescue_pack_order', 1, '보유금 부족과 빈 바구니 및 예약 없음 판정에 사용하는 레어 팩 순서'),
    ('bankruptcy_rescue_pack_count', 1, '파산 방지 조건 충족 시 무료 지급 팩 수'),
    ('api_concurrency', 8, 'TCGdex 검색과 상세 조회를 합친 동시 요청 수'),
    ('api_timeout_seconds', 5, 'TCGdex 요청 하나의 타임아웃 초'),
    ('price_display_min_grade', 4, '카드 아래 가격 즉시 표시 시작 등급'),
    ('ranking_limit', 10, '시작 화면 랭킹 표시 최대 인원'),
    ('nickname_candidate_count', 50, '클라이언트 SO의 닉네임 후보 수'),
    ('save_min_interval_seconds', 10, '정산 저장에만 적용하는 서버 세이브 최소 간격 초'),
    ('password_min_length', 6, '회원가입 비밀번호 최소 글자 수'),
    ('cards_per_pack', 5, '팩 하나의 카드 수')
on conflict (key) do update set
    value = excluded.value,
    description = excluded.description;

commit;
