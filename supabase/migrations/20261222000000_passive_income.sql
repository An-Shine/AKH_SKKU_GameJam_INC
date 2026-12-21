begin;

-- 무료 팩 파산 방지를 정기 수익으로 대체하는 2026-12-22 결정
delete from public.settings
where key in ('bankruptcy_rescue_pack_order', 'bankruptcy_rescue_pack_count');

insert into public.settings (key, value, description)
values
    ('passive_income_interval_seconds', 10, '자동 수익 지급 간격 초, 0 초과'),
    ('passive_income_base_amount', 1.00, '자동 수익 기본 지급액 USD, 센트 단위')
on conflict (key) do update set
    value = excluded.value,
    description = excluded.description;

-- 반복되는 구간 행을 단일 숫자형 settings와 분리
create table public.passive_income_tiers (
    registered_count integer primary key check (registered_count >= 0),
    extra_amount numeric not null check (
        extra_amount >= 0 and extra_amount <= 79228162514264337593543950335
        and extra_amount = round(extra_amount, 2)
    )
);

insert into public.passive_income_tiers (registered_count, extra_amount)
values (10, 0.50), (30, 0.50);

-- 기존 기획 표와 같은 공개 읽기 및 서버 전용 쓰기 권한
alter table public.passive_income_tiers enable row level security;
revoke all on table public.passive_income_tiers from public, anon, authenticated;
grant select on public.passive_income_tiers to anon, authenticated;
grant all on table public.passive_income_tiers to service_role;
create policy passive_income_tiers_public_read on public.passive_income_tiers
    for select to anon, authenticated using (true);

commit;
