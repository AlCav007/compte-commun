# Compte commun Alain / Caro

Petite appli web, utilisée sur téléphone par deux personnes (Alain et Caro), pour suivre leurs dépenses partagées
et savoir qui doit combien à l'autre. Tout est en français : interface, noms de classes et de méthodes, messages de commit.

## Règles métier
- Deux personnes seulement : `Alain` et `Caro` (constantes dans `Models/Constantes.cs`, et contrainte `check` en base).
- Une dépense est payée par l'une des deux, avec une **part due par l'autre** : `0.5` (partagé 50/50) ou `1` (entièrement pour l'autre, ex. « Maison HM », achats pour Caro). Aucune autre valeur.
- Catégories fixes : Enfants, Santé, Énergie et abonnements, Maison et bricolage, Maison HM, Voiture et transport, Restaurants et sorties, Impôts et assurances, Divers, Sans catégorie (catégorie par défaut d'une nouvelle dépense).
- Une dépense peut être marquée **« à vérifier »** (`verify`) : lignes reprises de l'Excel dont la lecture était incertaine.
- Un **remboursement** est un versement d'une personne à l'autre ; il diminue la dette.
- **Solde** (`Models/Solde.cs`) : positif = Caro doit à Alain, négatif = Alain doit à Caro.
  Dépense d'Alain : `+ montant × part` ; dépense de Caro : `- montant × part` ; remboursement de Caro : `- montant` ; remboursement d'Alain : `+ montant`.
- L'historique de départ vient d'un fichier Excel (91 dépenses, `source` = « Excel ligne N », voir `supabase/seed.sql`).

## Données : Supabase
- Tables `public.depenses` et `public.remboursements` : voir `supabase/schema.sql` (colonnes en anglais : `payer`, `amount`, `date`, `label`, `category`, `part`, `note`, `verify`, `source`, `from_person`, `created_at`).
- Accès : un seul compte Supabase partagé (e-mail + mot de passe appelé « code commun »), tapé dans l'appli et gardé sur le téléphone. Règles RLS : seul le rôle `authenticated` lit et écrit.
- `supabase/fix-acces.sql` : les `grant` explicites au rôle `authenticated`, qui ont été nécessaires.
- L'utilisateur Supabase doit être créé avec « Auto Confirm User », et les inscriptions sont fermées.
- **Le dépôt est public** : n'y mettre ni e-mail, ni mot de passe, ni clé secrète. Seules l'URL du projet et la clé publique (publishable) sont dans le code, ce qui est normal.

## Deux versions de l'appli
1. **Ancienne page** : `index.html` + `config.js` à la racine (HTML/JS, client supabase-js). Toujours en ligne à https://alcav007.github.io/compte-commun/.
2. **Version Blazor** (la version à faire évoluer) : `blazor/`, Blazor WebAssembly autonome, **.NET 10**, package NuGet `Supabase`. En ligne à https://alcav007.github.io/compte-commun/blazor/.

```
blazor/CompteCommun.slnx
blazor/CompteCommun/
  Program.cs                  client Supabase (session gardée dans localStorage), services, culture fr-BE
  wwwroot/appsettings.json    URL Supabase + clé publique
  wwwroot/css/app.css         styles (thème sombre, pensé pour téléphone)
  wwwroot/js/app.js           petits appels JS (retour sur l'appli, focus)
  Models/                     Depense, Remboursement (attributs Postgrest), Solde, Constantes
  Services/DepensesService.cs connexion, lecture/écriture, temps réel ; événement Changed
  Services/Format.cs          euros, dates, lecture des montants tapés (« 12,50 »)
  Pages/                      Accueil (solde), Ajouter (/ajouter, /ajouter/{id}), Historique, Rembourser (/rembourser, /rembourser/{id})
  Components/                 Connexion, LigneDepense, LigneRemboursement, PageBase
blazor/CompteCommun.Tests/    tests xUnit (calcul du solde, lecture des montants)
```

Conventions Blazor :
- Chaque écran ou composant = `.razor` (interface) + `.razor.cs` (code-behind, classe `partial`).
- Les pages héritent de `PageBase` (`@inherits PageBase`) : elles se réaffichent quand `DepensesService.Changed` est levé.
- Les propriétés calculées des modèles (`Du`, `PourLAutre`, `APersonne`) doivent porter `[JsonIgnore]`, sinon elles partent dans les requêtes Supabase et l'insertion échoue.
- La colonne `date` est un jour sans heure : le setter de `Date` enlève l'heure et le fuseau.

## Commandes
```
dotnet watch --project blazor/CompteCommun     # lancer en local avec rechargement auto
dotnet test blazor/CompteCommun.Tests          # tests
dotnet publish blazor/CompteCommun -c Release  # compilation comme en production
```
En local, l'appli utilise par défaut la vraie base Supabase.

**Base de test (recommandé pour essayer l'écriture, l'import, etc.)** : créer un second projet Supabase, y exécuter `supabase/schema.sql` puis `supabase/fix-acces.sql`, créer un utilisateur avec « Auto Confirm User » et fermer les inscriptions. Copier `wwwroot/appsettings.Development.json.example` en `wwwroot/appsettings.Development.json` (ignoré par git) avec l'URL et la clé publique du projet de test. `dotnet watch` (environnement Development) lit ce fichier en plus de `appsettings.json` et prend le dessus ; le site publié l'ignore.

## Publication
- `.github/workflows/publier-blazor.yml` se lance à chaque push sur `main` : tests, `dotnet publish`, puis publication sur GitHub Pages (Source = GitHub Actions).
- Le site publié contient l'ancienne page à la racine et la version Blazor dans `/blazor/` (`DOSSIER_BLAZOR: blazor`). Pour que Blazor prenne l'adresse principale : `DOSSIER_BLAZOR: ""`.
- Le workflow remplace `<base href="/" />` de `wwwroot/index.html` par le bon chemin et copie l'index en `404.html` pour les liens directs : garder cette balise telle quelle.
- Travailler sur une branche et passer par une pull request pour ne pas casser le site en ligne.
