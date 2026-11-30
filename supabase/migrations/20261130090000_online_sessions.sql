-- Online sessions (lobbies) that players join with a short join code.
-- Clients read rows through RLS and change state only through the security-definer RPCs below.

create table if not exists public.game_sessions (
  id uuid primary key default gen_random_uuid(),
  join_code text not null unique check (join_code ~ '^[A-Z2-9]{6}$'),
  host_id uuid not null references auth.users(id) on delete cascade,
  name text not null check (char_length(name) between 1 and 120),
  max_players integer not null default 4 check (max_players between 2 and 16),
  status text not null default 'waiting' check (status in ('waiting', 'in_progress', 'closed')),
  created_at timestamptz not null default now()
);

create table if not exists public.session_players (
  session_id uuid not null references public.game_sessions(id) on delete cascade,
  user_id uuid not null references auth.users(id) on delete cascade,
  display_name text not null default '' check (char_length(display_name) <= 60),
  is_ready boolean not null default false,
  joined_at timestamptz not null default now(),
  primary key (session_id, user_id)
);

create index if not exists session_players_user_id_idx on public.session_players (user_id);

-- SECURITY DEFINER avoids recursive RLS when policies on session_players check membership.
create or replace function public.is_session_member(p_session_id uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1 from public.session_players sp
    where sp.session_id = p_session_id and sp.user_id = (select auth.uid())
  );
$$;

create or replace function public.generate_join_code()
returns text
language plpgsql
volatile
set search_path = ''
as $$
declare
  alphabet constant text := 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
  candidate text;
begin
  loop
    candidate := '';
    for i in 1..6 loop
      candidate := candidate || substr(alphabet, 1 + floor(random() * length(alphabet))::int, 1);
    end loop;
    exit when not exists (select 1 from public.game_sessions where join_code = candidate);
  end loop;
  return candidate;
end;
$$;

create or replace function public.create_session(p_name text, p_max_players integer, p_display_name text)
returns public.game_sessions
language plpgsql
security definer
set search_path = ''
as $$
declare
  uid uuid := (select auth.uid());
  s public.game_sessions;
begin
  if uid is null then
    raise exception 'not_authenticated';
  end if;

  insert into public.game_sessions (join_code, host_id, name, max_players)
  values (public.generate_join_code(), uid, trim(p_name), p_max_players)
  returning * into s;

  insert into public.session_players (session_id, user_id, display_name)
  values (s.id, uid, coalesce(p_display_name, ''));

  return s;
end;
$$;

create or replace function public.join_session(p_code text, p_display_name text)
returns public.game_sessions
language plpgsql
security definer
set search_path = ''
as $$
declare
  uid uuid := (select auth.uid());
  s public.game_sessions;
  player_count integer;
begin
  if uid is null then
    raise exception 'not_authenticated';
  end if;

  -- Lock the session row so concurrent joins cannot exceed max_players.
  select * into s from public.game_sessions
  where join_code = upper(trim(p_code))
  for update;

  if not found then
    raise exception 'session_not_found';
  end if;

  if exists (select 1 from public.session_players where session_id = s.id and user_id = uid) then
    return s;
  end if;

  if s.status <> 'waiting' then
    raise exception 'session_not_joinable';
  end if;

  select count(*) into player_count from public.session_players where session_id = s.id;
  if player_count >= s.max_players then
    raise exception 'session_full';
  end if;

  insert into public.session_players (session_id, user_id, display_name)
  values (s.id, uid, coalesce(p_display_name, ''));

  return s;
end;
$$;

create or replace function public.set_ready(p_session_id uuid, p_ready boolean)
returns void
language plpgsql
security definer
set search_path = ''
as $$
begin
  update public.session_players sp
  set is_ready = p_ready
  from public.game_sessions s
  where sp.session_id = p_session_id
    and sp.user_id = (select auth.uid())
    and s.id = sp.session_id
    and s.status = 'waiting';

  if not found then
    raise exception 'not_a_waiting_member';
  end if;
end;
$$;

create or replace function public.start_session(p_session_id uuid)
returns void
language plpgsql
security definer
set search_path = ''
as $$
begin
  update public.game_sessions
  set status = 'in_progress'
  where id = p_session_id
    and host_id = (select auth.uid())
    and status = 'waiting';

  if not found then
    raise exception 'not_host_or_not_waiting';
  end if;
end;
$$;

-- Leaving removes the caller. If the host leaves, the session is closed for everyone.
create or replace function public.leave_session(p_session_id uuid)
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
  uid uuid := (select auth.uid());
begin
  if uid is null then
    raise exception 'not_authenticated';
  end if;

  delete from public.session_players
  where session_id = p_session_id and user_id = uid;

  update public.game_sessions
  set status = 'closed'
  where id = p_session_id and host_id = uid and status <> 'closed';
end;
$$;

alter table public.game_sessions enable row level security;
alter table public.session_players enable row level security;

drop policy if exists "Members can read their sessions" on public.game_sessions;
create policy "Members can read their sessions" on public.game_sessions
  for select to authenticated using (public.is_session_member(id));

drop policy if exists "Members can read session players" on public.session_players;
create policy "Members can read session players" on public.session_players
  for select to authenticated using (public.is_session_member(session_id));

grant usage on schema public to authenticated;
grant select on public.game_sessions to authenticated;
grant select on public.session_players to authenticated;

revoke all on function public.generate_join_code() from public, anon, authenticated;
revoke all on function public.is_session_member(uuid) from public, anon;
grant execute on function public.is_session_member(uuid) to authenticated;

revoke all on function public.create_session(text, integer, text) from public, anon;
revoke all on function public.join_session(text, text) from public, anon;
revoke all on function public.set_ready(uuid, boolean) from public, anon;
revoke all on function public.start_session(uuid) from public, anon;
revoke all on function public.leave_session(uuid) from public, anon;
grant execute on function public.create_session(text, integer, text) to authenticated;
grant execute on function public.join_session(text, text) to authenticated;
grant execute on function public.set_ready(uuid, boolean) to authenticated;
grant execute on function public.start_session(uuid) to authenticated;
grant execute on function public.leave_session(uuid) to authenticated;
