using System.Globalization;
using CompteCommun.Models;
using CompteCommun.Services;

namespace CompteCommun.Pages;

/// <summary>Liste des dépenses, filtrable par catégorie, personne et mois, avec les totaux par catégorie.</summary>
public partial class Historique
{
    private string FiltreCategorie { get; set; } = "";
    private string FiltrePersonne { get; set; } = "";
    private string FiltreMois { get; set; } = "";

    private List<Depense> Liste =>
        Service.Depenses
            .Where(d => FiltreCategorie == "" || d.Categorie == FiltreCategorie)
            .Where(d => FiltrePersonne == "" || d.Payeur == FiltrePersonne)
            .Where(d => FiltreMois == "" || Format.CleMois(d.Date) == FiltreMois)
            .OrderByDescending(d => d.Date).ThenByDescending(d => d.CreeLe)
            .ToList();

    private IEnumerable<string> Mois =>
        Service.Depenses.Select(d => Format.CleMois(d.Date)).Distinct().OrderDescending();

    private List<(string Categorie, decimal Total)> ParCategorie =>
        Liste.GroupBy(d => d.Categorie)
            .Select(g => (g.Key, g.Sum(d => d.Montant)))
            .OrderByDescending(x => x.Item2)
            .ToList();

    private string Largeur(decimal total)
    {
        var max = ParCategorie.Count > 0 ? ParCategorie[0].Total : 1;
        var pct = max > 0 ? total / max * 100 : 0;
        return pct.ToString("0.0", CultureInfo.InvariantCulture) + "%";
    }
}
