using System.Globalization;

namespace CompteCommun.Services;

/// <summary>Mise en forme et lecture des montants et des dates, à la belge.</summary>
public static class Format
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("fr-BE");

    public static string Euros(decimal montant) => montant.ToString("C", Culture);

    public static string Date(DateTime date) => date.ToString("dd/MM/yyyy", Culture);

    public static string Mois(string cleMois)
    {
        var d = DateTime.ParseExact(cleMois + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture);
        return d.ToString("MMMM yyyy", Culture);
    }

    public static string CleMois(DateTime date) => date.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    /// <summary>Lit un montant tapé au clavier (« 12,50 », « 12.5 », « 1 234,00 »). Null si illisible.</summary>
    public static decimal? LireMontant(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte)) return null;
        var t = new string(texte.Where(c => !char.IsWhiteSpace(c)).ToArray()).Replace(',', '.');
        return decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out var n)
            ? Math.Round(n, 2)
            : null;
    }

    public static string SaisieMontant(decimal montant) => montant.ToString("0.00", Culture);
}
