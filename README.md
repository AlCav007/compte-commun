# Compte commun Alain / Caro

Petite application web (à ouvrir sur téléphone) pour suivre les dépenses partagées entre Alain et Caro :
saisie des dépenses (50/50 ou entièrement pour l'autre), catégories, solde « qui doit combien », remboursements.

- `index.html` : l'application (HTML + JavaScript, sans étape de compilation)
- `config.js` : adresse du projet Supabase, clé publique et e-mail du compte commun
- `supabase/schema.sql` : tables et règles de sécurité, à exécuter une fois dans Supabase
- `supabase/seed.sql` : reprise des 91 dépenses du fichier Excel

## Mise en route
1. Supabase : créer un projet, exécuter `schema.sql` puis `seed.sql` dans le SQL Editor.
2. Supabase > Authentication > Users : créer un utilisateur (e-mail + mot de passe = « code commun »),
   puis désactiver les nouvelles inscriptions (Authentication > Sign In / Providers > Allow new users to sign up).
3. Remplir `config.js` avec l'URL du projet, la clé publique (anon) et l'e-mail du compte.
4. GitHub > Settings > Pages : publier depuis la branche `main`, dossier racine.
