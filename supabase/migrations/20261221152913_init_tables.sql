begin;

-- 기획서 12장 기준 서버 표와 접근 권한 준비
create table public.grades (
    grade smallint primary key check (grade between 1 and 8),
    rarity text not null unique,
    label text not null,
    display_color text not null,
    fixed_price numeric(12,2),
    uses_market_price boolean not null,
    base_market_price numeric(12,2),
    check (
        (grade between 1 and 4 and not uses_market_price
            and fixed_price >= 0 and fixed_price is not null and base_market_price is null)
        or (grade between 5 and 8 and uses_market_price
            and fixed_price is null and base_market_price >= 0 and base_market_price is not null)
    )
);

-- 순서를 팩 식별자로 사용하고 등급별 수록 종류 수를 JSON 객체로 저장
create table public.packs (
    pack_order smallint primary key check (pack_order > 0),
    name text not null,
    fixed_grades smallint[] not null,
    normal_grade smallint not null references public.grades (grade),
    hit_grade smallint not null references public.grades (grade),
    base_hit_probability numeric(6,5) not null check (base_hit_probability between 0 and 1),
    target_ratio numeric(6,3) not null check (target_ratio > 1),
    unlock_multiplier numeric(8,3) check (unlock_multiplier > 0),
    grade_counts jsonb not null check (jsonb_typeof(grade_counts) = 'object'),
    check (array_ndims(fixed_grades) = 1 and cardinality(fixed_grades) = 4
        and array_position(fixed_grades, null) is null
        and fixed_grades <@ array[1,2,3,4,5,6,7,8]::smallint[])
);

-- 단일 수치는 정확한 십진수로 저장하고 미적용 상한은 NULL로 표현
create table public.settings (
    key text primary key,
    value numeric(12,4),
    description text not null
);

-- 토큰에서 계정 ID 기본값을 읽고 계정별 한 행을 새 게임과 이어하기에서 함께 사용
create table public.saves (
    user_id uuid primary key default auth.uid() references auth.users (id) on delete cascade,
    data jsonb not null,
    updated_at timestamptz not null default now()
);

-- 클라이언트 시각 대신 서버에서 마지막 저장 시각 부여
create function public.touch_save_updated_at()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
    new.updated_at := now();
    return new;
end;
$$;

create trigger saves_updated_at
before insert or update on public.saves
for each row execute function public.touch_save_updated_at();

-- 카드 이름과 이미지 기본 주소를 포함한 TCGdex 대체 데이터
create table public.card_catalog (
    card_id text primary key,
    name text not null,
    grade smallint not null references public.grades (grade),
    image_url text not null,
    market_price numeric(12,2) check (market_price >= 0)
);

-- 계정마다 고유한 플레이어 번호를 한 번 배정하는 서버 전용 매핑
create table public.players (
    user_id uuid primary key references auth.users (id) on delete cascade,
    player_number bigint generated always as identity unique
);

-- 플레이어 번호를 키로 사용한 계정별 최고가 카드 한 장과 기록 시각
create table public.best_cards (
    player_number bigint primary key references public.players (player_number) on delete cascade,
    card_id text not null references public.card_catalog (card_id),
    market_price numeric(12,2) not null check (market_price >= 0),
    recorded_at timestamptz not null default now()
);

alter table public.packs enable row level security;
alter table public.grades enable row level security;
alter table public.settings enable row level security;
alter table public.saves enable row level security;
alter table public.card_catalog enable row level security;
alter table public.players enable row level security;
alter table public.best_cards enable row level security;

-- Supabase 기본 권한과 무관한 클라이언트 권한의 명시적 제한
revoke all on table public.packs, public.grades, public.settings, public.saves,
    public.card_catalog, public.players, public.best_cards from public, anon, authenticated;
grant select on public.packs, public.grades, public.settings, public.card_catalog to anon, authenticated;
grant select, insert, update on public.saves to authenticated;
grant all on public.packs, public.grades, public.settings, public.saves,
    public.card_catalog, public.players, public.best_cards to service_role;
revoke all on sequence public.players_player_number_seq from public, anon, authenticated;
grant usage, select on sequence public.players_player_number_seq to service_role;
revoke all on function public.touch_save_updated_at() from public, anon, authenticated;

create policy packs_public_read on public.packs for select to anon, authenticated using (true);
create policy grades_public_read on public.grades for select to anon, authenticated using (true);
create policy settings_public_read on public.settings for select to anon, authenticated using (true);
create policy card_catalog_public_read on public.card_catalog for select to anon, authenticated using (true);

create policy saves_own_read on public.saves for select to authenticated
    using ((select auth.uid()) = user_id);
create policy saves_own_insert on public.saves for insert to authenticated
    with check ((select auth.uid()) = user_id);
create policy saves_own_update on public.saves for update to authenticated
    using ((select auth.uid()) = user_id) with check ((select auth.uid()) = user_id);

-- 소유자 권한으로 원본의 RLS를 통과하되 계정 ID 없이 상위 기록만 공개
-- 같은 시세에서는 먼저 기록한 순서 적용과 동일 시각의 플레이어 번호 보조 정렬
create view public.best_cards_ranking with (security_barrier = true, security_invoker = false) as
select
    row_number() over (order by market_price desc, recorded_at asc, player_number asc) as rank,
    player_number,
    card_id,
    market_price
from public.best_cards
order by market_price desc, recorded_at asc, player_number asc
limit coalesce((select value::integer from public.settings where key = 'ranking_limit'), 10);

revoke all on public.best_cards_ranking from public, anon, authenticated;
grant select on public.best_cards_ranking to anon, authenticated;

commit;
