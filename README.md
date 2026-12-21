# Compte commun Alain / Caro

Petite application web (à ouvrir sur téléphone) pour suivre les dépenses partagées entre Alain et Caro :
saisie des dépenses (50/50 ou entièrement pour l'autre), catégories, solde « qui doit combien », remboursements.

- `index.html` : l'application (HTML + JavaScript, sans étape de compilation)
- `config.js` : adresse du projet Supabase et clé publique
- `supabase/schema.sql` : tables et règles de sécurité, à exécuter une fois dans Supabase
- `supabase/seed.sql` : reprise des 91 dépenses du fichier Excel

## Mise en route
1. Supabase : créer un projet, exécuter `schema.sql` puis `seed.sql` dans le SQL Editor.
2. Supabase > Authentication > Users : créer un utilisateur (e-mail + mot de passe = « code commun »),
   puis désactiver les nouvelles inscriptions (Authentication > Sign In / Providers > Allow new users to sign up).
3. Remplir `config.js` avec l'URL du projet et la clé publique. L'e-mail et le code se tapent dans l'appli (une fois par téléphone).
4. GitHub > Settings > Pages : publier depuis la branche `main`, dossier racine.

## Version Blazor (C#)

Le dossier `blazor/` contient la même application réécrite en Blazor WebAssembly (.NET 10),
avec la même base Supabase. Elle tourne entièrement dans le navigateur : pas de serveur à payer.

```
blazor/
  CompteCommun/
    Program.cs                 démarrage, client Supabase, services
    wwwroot/appsettings.json   URL du projet Supabase et clé publique (remplace config.js)
    Models/                    Depense, Remboursement, Solde (calcul du solde), listes de personnes et catégories
    Services/DepensesService   connexion, lecture/écriture des données, mise à jour en direct
    Pages/                     les 4 écrans : Accueil (solde), Ajouter, Historique, Rembourser
                               chaque écran = .razor (interface) + .razor.cs (code-behind)
    Components/                Connexion, lignes de liste, PageBase
  CompteCommun.Tests/          tests du calcul du solde et de la saisie des montants
```

Lancer sur son PC : installer le SDK .NET 10, puis `dotnet run --project blazor/CompteCommun`.
Lancer les tests : `dotnet test blazor/CompteCommun.Tests`.

### Publication
La GitHub Action `.github/workflows/publier-blazor.yml` compile l'appli et publie le site à chaque modification de `main`.
1. Une seule fois : GitHub > Settings > Pages > Source = **GitHub Actions**.
2. Phase d'essai : l'ancienne page reste à https://alcav007.github.io/compte-commun/ et la version Blazor est à
   https://alcav007.github.io/compte-commun/blazor/ (connexion à refaire une fois par téléphone).
3. Pour basculer : dans le workflow, mettre `DOSSIER_BLAZOR: ""`. La version Blazor prend alors l'adresse principale.
