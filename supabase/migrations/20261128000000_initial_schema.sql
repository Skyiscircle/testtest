create extension if not exists pgcrypto;

create table if not exists public.boards (
  id uuid primary key default gen_random_uuid(),
  owner_id uuid not null default auth.uid() references auth.users(id) on delete cascade,
  name text not null check (char_length(name) between 1 and 120),
  created_at timestamptz not null default now()
);

create table if not exists public.sticky_notes (
  id uuid primary key default gen_random_uuid(),
  board_id uuid not null references public.boards(id) on delete cascade,
  text text not null default '',
  author_id text not null default '',
  author_name text not null default '',
  color_r real not null default 1,
  color_g real not null default 0.945,
  color_b real not null default 0.463,
  color_a real not null default 1,
  size_x real not null default 2,
  size_y real not null default 2,
  font_size real not null default 18,
  text_color_r real not null default 0,
  text_color_g real not null default 0,
  text_color_b real not null default 0,
  text_color_a real not null default 1,
  position_x real not null default 0,
  position_y real not null default 0,
  group_id text not null default '',
  vote_count integer not null default 0,
  is_locked boolean not null default false,
  is_anonymous boolean not null default false,
  creation_time bigint not null default (extract(epoch from now())::bigint),
  updated_at timestamptz not null default now()
);

create index if not exists sticky_notes_board_id_creation_time_idx
  on public.sticky_notes (board_id, creation_time);

alter table public.boards enable row level security;
alter table public.sticky_notes enable row level security;

drop policy if exists "Owners can read their boards" on public.boards;
create policy "Owners can read their boards" on public.boards
  for select to authenticated using (owner_id = (select auth.uid()));
drop policy if exists "Owners can create boards" on public.boards;
create policy "Owners can create boards" on public.boards
  for insert to authenticated with check (owner_id = (select auth.uid()));
drop policy if exists "Owners can update their boards" on public.boards;
create policy "Owners can update their boards" on public.boards
  for update to authenticated using (owner_id = (select auth.uid())) with check (owner_id = (select auth.uid()));
drop policy if exists "Owners can delete their boards" on public.boards;
create policy "Owners can delete their boards" on public.boards
  for delete to authenticated using (owner_id = (select auth.uid()));

drop policy if exists "Board owners can read notes" on public.sticky_notes;
create policy "Board owners can read notes" on public.sticky_notes
  for select to authenticated using (
    exists (select 1 from public.boards b where b.id = board_id and b.owner_id = (select auth.uid()))
  );
drop policy if exists "Board owners can create notes" on public.sticky_notes;
create policy "Board owners can create notes" on public.sticky_notes
  for insert to authenticated with check (
    exists (select 1 from public.boards b where b.id = board_id and b.owner_id = (select auth.uid()))
  );
drop policy if exists "Board owners can update notes" on public.sticky_notes;
create policy "Board owners can update notes" on public.sticky_notes
  for update to authenticated using (
    exists (select 1 from public.boards b where b.id = board_id and b.owner_id = (select auth.uid()))
  ) with check (
    exists (select 1 from public.boards b where b.id = board_id and b.owner_id = (select auth.uid()))
  );
drop policy if exists "Board owners can delete notes" on public.sticky_notes;
create policy "Board owners can delete notes" on public.sticky_notes
  for delete to authenticated using (
    exists (select 1 from public.boards b where b.id = board_id and b.owner_id = (select auth.uid()))
  );

grant usage on schema public to authenticated;
grant select, insert, update, delete on public.boards to authenticated;
grant select, insert, update, delete on public.sticky_notes to authenticated;
