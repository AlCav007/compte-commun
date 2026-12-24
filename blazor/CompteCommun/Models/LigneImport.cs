using System.Globalization;
using CompteCommun.Services;

namespace CompteCommun.Models;

/// <summary>
/// Une dépense lue dans un fichier Excel, en attente d'être ajoutée à la base.
/// Les champs sont modifiables ; <see cref="Erreurs"/> dit ce qui empêche l'ajout.
/// </summary>
public class LigneImport
{
    public int Numero { get; init; }

    public string Payeur { get; set; } = "";
    public string MontantSaisi { get; set; } = "";
    public DateTime? Date { get; set; }
    public string Libelle { get; set; } = "";
    public string Categorie { get; set; } = Categories.Defaut;
    public decimal? Part { get; set; } = 0.5m;
    public string Remarque { get; set; } = "";
    public bool AVerifier { get; set; }
    public string? Source { get; set; }

    /// <summary>Message sur la lecture du fichier (ex. catégorie inconnue remplacée), à titre d'information.</summary>
    public string? Avis { get; set; }

    public decimal? Montant => Format.LireMontant(MontantSaisi);

    public List<string> Erreurs
    {
        get
        {
            var e = new List<string>();
            if (!Personnes.Toutes.Contains(Payeur)) e.Add("payeur invalide (Alain ou Caro)");
            if (Montant is not > 0) e.Add("montant invalide");
            if (Date is null) e.Add("date manquante");
            if (Part is not (0.5m or 1m)) e.Add("part invalide (0,5 ou 1)");
            return e;
        }
    }

    public bool Valide => Erreurs.Count == 0;

    public Depense VersDepense() => new()
    {
        Payeur = Payeur,
        Montant = Montant!.Value,
        Date = Date!.Value,
        Libelle = string.IsNullOrWhiteSpace(Libelle) ? "Dépense" : Libelle.Trim(),
        Categorie = Categories.Toutes.Contains(Categorie) ? Categorie : Categories.Defaut,
        Part = Part!.Value,
        Remarque = Remarque.Trim(),
        AVerifier = AVerifier,
        Source = string.IsNullOrWhiteSpace(Source) ? $"Import Excel ligne {Numero}" : Source.Trim(),
    };

    /// <summary>Même dépense (date, payeur, montant, libellé) déjà présente dans la base ?</summary>
    public bool ExisteDeja(IEnumerable<Depense> existantes) =>
        Valide && existantes.Any(d =>
            d.Date == Date!.Value.Date && d.Payeur == Payeur && d.Montant == Montant
            && string.Equals(d.Libelle.Trim(), Libelle.Trim(), StringComparison.CurrentCultureIgnoreCase));
}
