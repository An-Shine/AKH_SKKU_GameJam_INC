-- 레전더리 구간이 길어 미스틱 팩 해금 배수 16→12 (2026-12-24 결정)
update public.packs set unlock_multiplier = 12 where pack_order = 5;
