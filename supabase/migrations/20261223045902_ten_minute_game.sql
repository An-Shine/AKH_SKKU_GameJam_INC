-- 한 판을 10분 안에 끝내는 해금 배수와 목표 금액 배수 (2026-12-23 결정)
update public.packs as p
set unlock_multiplier = v.multiplier
from (values (2, 8), (3, 10), (4, 12), (5, 15)) as v (pack_order, multiplier)
where p.pack_order = v.pack_order;

update public.settings set value = 20 where key = 'sales_ending_multiplier';
