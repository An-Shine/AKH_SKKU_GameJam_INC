-- 레어·에픽 구간을 줄이고 유니크·레전더리·미스틱 구간에 나누는 해금 배수와 목표 금액 배수 (2026-12-23 결정)
update public.packs as p
set unlock_multiplier = v.multiplier
from (values (2, 5), (3, 7), (4, 12), (5, 16)) as v (pack_order, multiplier)
where p.pack_order = v.pack_order;

update public.settings set value = 22 where key = 'sales_ending_multiplier';
