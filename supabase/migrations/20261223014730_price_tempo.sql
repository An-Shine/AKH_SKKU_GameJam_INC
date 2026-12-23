-- 초반 템포를 올리는 카드값·해금 배수·엔딩 배수·자동 수익 변경 (2026-12-23 결정)
update public.grades as g
set fixed_price = v.price
from (values (1, 1.00), (2, 2.00), (3, 4.00), (4, 8.00)) as v (grade, price)
where g.grade = v.grade;

update public.packs as p
set unlock_multiplier = v.multiplier
from (values (2, 10), (3, 15), (4, 25), (5, 30)) as v (pack_order, multiplier)
where p.pack_order = v.pack_order;

update public.settings set value = 50 where key = 'sales_ending_multiplier';
update public.settings set value = 10 where key = 'passive_income_base_amount';
update public.passive_income_tiers set extra_amount = 5.00 where registered_count in (10, 30);
