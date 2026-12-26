using System.Globalization;
using System.Text;
using CompteCommun.Models;
using CompteCommun.Services;

namespace CompteCommun.Pages;

/// <summary>Liste des dépenses, filtrable par catégorie, personne et mois, avec les totaux par catégorie.</summary>
public partial class Historique
{
    private string FiltreCategorie { get; set; } = "";
    private string FiltrePersonne { get; set; } = "";
    private string FiltreMois { get; set; } = "";

    private string Recherche { get; set; } = "";

    /// <summary>Minuscules sans accents, pour comparer « Énergie » et « energie ».</summary>
    private static string Normaliser(string? texte)
    {
        if (string.IsNullOrEmpty(texte)) return "";
        var s = texte.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().ToLowerInvariant();
    }

    /// <summary>Vrai si chaque mot tapé se trouve dans le libellé, la remarque, la catégorie, le payeur, le montant ou la date.</summary>
    private bool CorrespondALaRecherche(Depense d)
    {
        var mots = Normaliser(Recherche).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (mots.Length == 0) return true;
        var texte = Normaliser(string.Join(' ', d.Libelle, d.Remarque, d.Categorie, d.Payeur,
            d.Montant.ToString("0.00", CultureInfo.InvariantCulture), d.Montant.ToString("0.00", CultureInfo.CurrentCulture),
            Format.Date(d.Date)));
        return mots.All(texte.Contains);
    }

    private List<Depense> Liste =>
        Service.Depenses
            .Where(CorrespondALaRecherche)
            .Where(d => FiltreCategorie == "" || d.Categorie == FiltreCategorie)
            .Where(d => FiltrePersonne == "" || d.Payeur == FiltrePersonne)
            .Where(d => FiltreMois == "" || Format.CleMois(d.Date) == FiltreMois)
            .OrderByDescending(d => d.Date).ThenByDescending(d => d.CreeLe)
            .ToList();

    private Remboursement? DernierRemboursement =>
        Service.Remboursements.OrderByDescending(r => r.Date).ThenByDescending(r => r.CreeLe).FirstOrDefault();

    /// <summary>Dépenses (filtrées) faites depuis le dernier remboursement : c'est sur elles que portent les totaux.</summary>
    private List<Depense> Courante => Solde.DepuisDernierRemboursement(Liste, Service.Remboursements);

    /// <summary>Remboursements à intercaler dans la liste (sans catégorie, donc masqués si on filtre dessus).</summary>
    private IEnumerable<Remboursement> RemboursementsAffiches =>
        FiltreCategorie != "" || Recherche.Trim() != "" ? []
        : Service.Remboursements
            .Where(r => FiltrePersonne == "" || r.DePersonne == FiltrePersonne)
            .Where(r => FiltreMois == "" || Format.CleMois(r.Date) == FiltreMois);

    /// <summary>Dépenses et remboursements mélangés, du plus récent au plus ancien.</summary>
    private List<(DateTime Date, DateTime CreeLe, Depense? Depense, Remboursement? Remboursement)> Lignes =>
        Liste.Select(d => (d.Date, d.CreeLe, (Depense?)d, (Remboursement?)null))
            .Concat(RemboursementsAffiches.Select(r => (r.Date, r.CreeLe, (Depense?)null, (Remboursement?)r)))
            .OrderByDescending(x => x.Date).ThenByDescending(x => x.CreeLe)
            .ToList();

    private IEnumerable<string> Mois =>
        Service.Depenses.Select(d => Format.CleMois(d.Date)).Distinct().OrderDescending();

    private List<(string Categorie, decimal Total)> ParCategorie =>
        Courante.GroupBy(d => d.Categorie)
            .Select(g => (g.Key, g.Sum(d => d.Montant)))
            .OrderByDescending(x => x.Item2)
            .ToList();

    /// <summary>Total de toutes les dépenses par année, de la plus récente à la plus ancienne (indépendant des filtres et des remboursements).</summary>
    private List<(int Annee, int Nombre, decimal Total)> ParAnnee =>
        Service.Depenses.GroupBy(d => d.Date.Year)
            .Select(g => (g.Key, g.Count(), g.Sum(d => d.Montant)))
            .OrderByDescending(x => x.Key)
            .ToList();

    private string Largeur(decimal total)
    {
        var max = ParCategorie.Count > 0 ? ParCategorie[0].Total : 1;
        var pct = max > 0 ? total / max * 100 : 0;
        return pct.ToString("0.0", CultureInfo.InvariantCulture) + "%";
    }
}
