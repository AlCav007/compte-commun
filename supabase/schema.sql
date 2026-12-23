-- À coller une seule fois dans Supabase : SQL Editor > New query > Run.

create table if not exists public.depenses (
  id uuid primary key default gen_random_uuid(),
  payer text not null check (payer in ('Alain','Caro')),
  amount numeric(10,2) not null check (amount > 0),
  date date not null default current_date,
  label text not null default '',
  category text not null default 'Divers',
  part numeric(3,2) not null default 0.5 check (part in (0.5, 1)),
  note text not null default '',
  verify boolean not null default false,
  source text,
  created_at timestamptz not null default now()
);

create table if not exists public.remboursements (
  id uuid primary key default gen_random_uuid(),
  from_person text not null check (from_person in ('Alain','Caro')),
  amount numeric(10,2) not null check (amount > 0),
  date date not null default current_date,
  note text not null default '',
  created_at timestamptz not null default now()
);

-- Seul le compte commun connecté peut lire et écrire.
alter table public.depenses enable row level security;
alter table public.remboursements enable row level security;
drop policy if exists "compte commun" on public.depenses;
drop policy if exists "compte commun" on public.remboursements;
create policy "compte commun" on public.depenses for all to authenticated using (true) with check (true);
create policy "compte commun" on public.remboursements for all to authenticated using (true) with check (true);

-- Droits d'accès explicites pour le compte connecté.
grant usage on schema public to authenticated;
grant select, insert, update, delete on public.depenses, public.remboursements to authenticated;

-- Mise à jour en direct entre les deux téléphones.
-- (Chaque table n'est ajoutée que si elle n'y est pas déjà : le script peut être relancé sans erreur.)
do $$
declare t text;
begin
  foreach t in array array['depenses', 'remboursements'] loop
    if not exists (
      select 1 from pg_publication_tables
      where pubname = 'supabase_realtime' and schemaname = 'public' and tablename = t
    ) then
      execute format('alter publication supabase_realtime add table public.%I', t);
    end if;
  end loop;
end $$;
