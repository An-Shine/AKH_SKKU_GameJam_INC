-- 팩별 카드풀 확대 (2026-12-23 결정)
update public.packs as p
set grade_counts = v.counts::jsonb
from (values
    (1, '{"1":20,"2":15,"3":10,"5":5}'),
    (2, '{"2":20,"3":15,"4":10,"6":5}'),
    (3, '{"3":20,"4":15,"5":10,"7":5}'),
    (4, '{"4":20,"5":15,"6":10,"8":5}'),
    (5, '{"5":30,"6":20,"7":15,"8":8}')) as v (pack_order, counts)
where p.pack_order = v.pack_order;
