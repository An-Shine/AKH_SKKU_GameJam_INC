-- 레전더리 팩의 중복을 줄이려고 RR 20→30종, UR 10→15종 (2026-12-23 결정)
update public.packs set grade_counts = '{"4":30,"5":15,"6":15,"8":5}'::jsonb where pack_order = 4;
