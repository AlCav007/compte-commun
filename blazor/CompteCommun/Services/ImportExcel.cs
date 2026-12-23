using System.Globalization;
using System.Text;
using CompteCommun.Models;
using ExcelDataReader;

namespace CompteCommun.Services;

/// <summary>
/// Lecture d'un fichier Excel (.xlsx, .xls) ou CSV de dépenses, avec le même schéma que la table
/// <c>depenses</c> : payer, amount, date, label, category, part, note, verify, source.
/// La première ligne contient les noms de colonnes ; l'ordre n'a pas d'importance.
/// </summary>
public static class ImportExcel
{
    public const string ColonnesAttendues = "payer, amount, date, label, category, part, note, verify, source";

    private static readonly Dictionary<string, string> Alias = new()
    {
        ["payer"] = "payer", ["payeur"] = "payer",
        ["amount"] = "amount", ["montant"] = "amount",
        ["date"] = "date",
        ["label"] = "label", ["libelle"] = "label",
        ["category"] = "category", ["categorie"] = "category",
        ["part"] = "part",
        ["note"] = "note", ["remarque"] = "note",
        ["verify"] = "verify", ["averifier"] = "verify",
        ["source"] = "source",
    };

    /// <summary>Lit le fichier. Lève <see cref="InvalidDataException"/> si le fichier est illisible ou sans colonnes connues.</summary>
    public static List<LigneImport> Lire(Stream flux, string nomFichier)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); // nécessaire pour les anciens .xls

        IExcelDataReader lecteur;
        try
        {
            lecteur = nomFichier.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
                ? ExcelReaderFactory.CreateCsvReader(flux)
                : ExcelReaderFactory.CreateReader(flux);
        }
        catch (Exception e)
        {
            throw new InvalidDataException("Fichier illisible (formats acceptés : .xlsx, .xls, .csv). " + e.Message);
        }

        using (lecteur)
        {
            if (!lecteur.Read()) throw new InvalidDataException("Le fichier est vide.");

            var colonnes = new Dictionary<string, int>();
            for (var i = 0; i < lecteur.FieldCount; i++)
            {
                var cle = Normaliser(lecteur.GetValue(i)?.ToString());
                if (Alias.TryGetValue(cle, out var nom)) colonnes.TryAdd(nom, i);
            }
            if (!colonnes.ContainsKey("amount") || !colonnes.ContainsKey("payer"))
                throw new InvalidDataException($"Colonnes introuvables sur la première ligne. Colonnes attendues : {ColonnesAttendues}.");

            var lignes = new List<LigneImport>();
            var numero = 1;
            while (lecteur.Read())
            {
                numero++;
                object? Cellule(string nom) => colonnes.TryGetValue(nom, out var i) && i < lecteur.FieldCount ? lecteur.GetValue(i) : null;

                var toutVide = Enumerable.Range(0, lecteur.FieldCount)
                    .All(i => string.IsNullOrWhiteSpace(lecteur.GetValue(i)?.ToString()));
                if (toutVide) continue;

                lignes.Add(LireLigne(numero, Cellule));
            }
            return lignes;
        }
    }

    private static LigneImport LireLigne(int numero, Func<string, object?> cellule)
    {
        var ligne = new LigneImport { Numero = numero };
        var avis = new List<string>();

        var payeur = Texte(cellule("payer"));
        ligne.Payeur = Personnes.Toutes.FirstOrDefault(p => string.Equals(p, payeur, StringComparison.OrdinalIgnoreCase)) ?? payeur;

        ligne.MontantSaisi = LireMontant(cellule("amount"));
        ligne.Date = LireDate(cellule("date"));
        ligne.Libelle = Texte(cellule("label"));
        ligne.Remarque = Texte(cellule("note"));
        ligne.AVerifier = LireBooleen(cellule("verify"));
        var source = Texte(cellule("source"));
        ligne.Source = source == "" ? null : source;

        var categorie = Texte(cellule("category"));
        var connue = Categories.Toutes.FirstOrDefault(c => string.Equals(c, categorie, StringComparison.OrdinalIgnoreCase));
        if (connue is not null) ligne.Categorie = connue;
        else
        {
            ligne.Categorie = Categories.Defaut;
            if (categorie != "") avis.Add($"catégorie « {categorie} » inconnue, remplacée par « {Categories.Defaut} »");
        }

        var partBrute = cellule("part");
        if (partBrute is null || Texte(partBrute) == "") ligne.Part = 0.5m;
        else ligne.Part = Format.LireMontant(Texte(partBrute)) is decimal p && p is 0.5m or 1m ? p : null;

        ligne.Avis = avis.Count == 0 ? null : string.Join(" ; ", avis);
        return ligne;
    }

    private static string Texte(object? valeur) =>
        valeur switch
        {
            null => "",
            double d => d.ToString(CultureInfo.InvariantCulture),
            _ => valeur.ToString()?.Trim() ?? "",
        };

    private static string LireMontant(object? valeur) =>
        valeur switch
        {
            double d => Math.Round((decimal)d, 2).ToString("0.00", Format.Culture),
            decimal m => m.ToString("0.00", Format.Culture),
            _ => Texte(valeur),
        };

    private static DateTime? LireDate(object? valeur)
    {
        switch (valeur)
        {
            case DateTime d: return d.Date;
            case double serie: return DateTime.FromOADate(serie).Date;
        }
        var t = Texte(valeur);
        if (DateTime.TryParse(t, Format.Culture, DateTimeStyles.None, out var fr)) return fr.Date;
        if (DateTime.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.None, out var inv)) return inv.Date;
        return null;
    }

    private static bool LireBooleen(object? valeur) =>
        valeur switch
        {
            bool b => b,
            double d => d != 0,
            _ => Texte(valeur).ToLowerInvariant() is "true" or "vrai" or "oui" or "yes" or "x" or "1",
        };

    /// <summary>Minuscules, sans accents, espaces ni tirets : « À vérifier » → « averifier ».</summary>
    private static string Normaliser(string? nom)
    {
        if (string.IsNullOrWhiteSpace(nom)) return "";
        var sb = new StringBuilder();
        foreach (var c in nom.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}
