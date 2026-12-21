-- Correctif : donne au compte connecté le droit de lire et écrire les deux tables.
-- Sans danger si exécuté plusieurs fois.
grant usage on schema public to authenticated;
grant select, insert, update, delete on public.depenses, public.remboursements to authenticated;
select (select count(*) from public.depenses) as depenses, (select count(*) from public.remboursements) as remboursements;
