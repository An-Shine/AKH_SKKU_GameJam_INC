-- 정산 저장 간격을 10초에서 3초로 줄이는 2026-12-22 결정
update public.settings
set value = 3
where key = 'save_min_interval_seconds';
