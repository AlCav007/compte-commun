namespace CompteCommun.Models;

public static class Personnes
{
    public const string Alain = "Alain";
    public const string Caro = "Caro";
    public static readonly string[] Toutes = [Alain, Caro];

    public static string Autre(string personne) => personne == Alain ? Caro : Alain;
}

public static class Categories
{
    public const string Defaut = "Sans catégorie";

    public static readonly string[] Toutes =
    [
        Defaut,
        "Enfants", "Santé", "Énergie et abonnements", "Maison et bricolage", "Maison HM",
        "Voiture et transport", "Restaurants et sorties", "Impôts et assurances", "Divers",
    ];
}
