using ClosedXML.Excel;
using CompteCommun.Models;

namespace CompteCommun.Services;

/// <summary>
/// Export Excel : un premier onglet « Synthèse » (statut du compte et statistiques),
/// puis un onglet par année avec toutes les dépenses de l'année.
/// </summary>
public static class ExportExcel
{
    public const string OngletSynthese = "Synthèse";

    private const string FormatEuros = "#,##0.00 \"€\"";
    private const string FormatDate = "dd/mm/yyyy";
    private static readonly XLColor Entete = XLColor.FromHtml("#0D9488");
    private static readonly XLColor Bande = XLColor.FromHtml("#E2F4F0");

    public static byte[] Creer(
        IReadOnlyCollection<Depense> depenses,
        IReadOnlyCollection<Remboursement> remboursements,
        DateTime maintenant)
    {
        using var classeur = new XLWorkbook();
        var solde = Solde.Calculer(depenses, remboursements);

        EcrireSynthese(classeur.Worksheets.Add(OngletSynthese), depenses, remboursements, solde, maintenant);

        foreach (var annee in depenses.Select(d => d.Date.Year).Distinct().OrderDescending())
            EcrireAnnee(classeur.Worksheets.Add(annee.ToString()), depenses.Where(d => d.Date.Year == annee));

        using var flux = new MemoryStream();
        classeur.SaveAs(flux);
        return flux.ToArray();
    }

    // ───────────── Onglet 1 : statut et statistiques ─────────────

    private static void EcrireSynthese(IXLWorksheet f, IReadOnlyCollection<Depense> depenses,
        IReadOnlyCollection<Remboursement> remboursements, Solde solde, DateTime maintenant)
    {
        var ligne = 1;
        f.Cell(ligne, 1).Value = "Compte commun Alain · Caro";
        f.Cell(ligne, 1).Style.Font.SetBold().Font.SetFontSize(16);
        f.Cell(++ligne, 1).Value = "Export du " + maintenant.ToString("dd/MM/yyyy HH:mm", Format.Culture);
        f.Cell(ligne, 1).Style.Font.SetItalic();
        ligne += 2;

        // Statut : qui doit quoi, aujourd'hui.
        Titre(f, ligne++, "Statut");
        f.Cell(ligne, 1).Value = "Situation";
        f.Cell(ligne++, 2).Value = solde.Quittes ? "Vous êtes quittes" : $"{solde.Debiteur} doit à {solde.Creancier}";
        f.Cell(ligne, 1).Value = "Montant dû";
        Euros(f.Cell(ligne++, 2), solde.MontantAbsolu);
        f.Cell(ligne, 1).Value = "Solde (positif : Caro doit à Alain)";
        Euros(f.Cell(ligne++, 2), solde.Montant);

        var depuis = Solde.DepuisDernierRemboursement(depenses, remboursements);
        var dernier = remboursements.OrderByDescending(r => r.Date).ThenByDescending(r => r.CreeLe).FirstOrDefault();
        f.Cell(ligne, 1).Value = "Dernier remboursement";
        f.Cell(ligne++, 2).Value = dernier is null
            ? "aucun"
            : $"{Format.Date(dernier.Date)} : {dernier.DePersonne} → {dernier.APersonne}, {Format.Euros(dernier.Montant)}";
        f.Cell(ligne, 1).Value = "Dépenses depuis ce remboursement";
        f.Cell(ligne++, 2).Value = depuis.Count;
        f.Cell(ligne, 1).Value = "Avancé par Alain depuis ce remboursement";
        Euros(f.Cell(ligne++, 2), depuis.Where(d => d.Payeur == Personnes.Alain).Sum(d => d.Montant));
        f.Cell(ligne, 1).Value = "Avancé par Caro depuis ce remboursement";
        Euros(f.Cell(ligne++, 2), depuis.Where(d => d.Payeur == Personnes.Caro).Sum(d => d.Montant));
        ligne++;

        // Totaux depuis le début.
        Titre(f, ligne++, "Depuis le début");
        f.Cell(ligne, 1).Value = "Nombre de dépenses";
        f.Cell(ligne++, 2).Value = depenses.Count;
        f.Cell(ligne, 1).Value = "Total des dépenses";
        Euros(f.Cell(ligne++, 2), depenses.Sum(d => d.Montant));
        f.Cell(ligne, 1).Value = "Dépenses à vérifier";
        f.Cell(ligne++, 2).Value = depenses.Count(d => d.AVerifier);
        f.Cell(ligne, 1).Value = "Nombre de remboursements";
        f.Cell(ligne++, 2).Value = remboursements.Count;
        f.Cell(ligne, 1).Value = "Total remboursé";
        Euros(f.Cell(ligne++, 2), remboursements.Sum(r => r.Montant));
        ligne++;

        // Par année.
        Titre(f, ligne++, "Par année");
        Entetes(f, ligne++, "Année", "Dépenses", "Total", "Payé par Alain", "Payé par Caro");
        foreach (var g in depenses.GroupBy(d => d.Date.Year).OrderByDescending(g => g.Key))
        {
            f.Cell(ligne, 1).Value = g.Key;
            f.Cell(ligne, 1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
            f.Cell(ligne, 2).Value = g.Count();
            Euros(f.Cell(ligne, 3), g.Sum(d => d.Montant));
            Euros(f.Cell(ligne, 4), g.Where(d => d.Payeur == Personnes.Alain).Sum(d => d.Montant));
            Euros(f.Cell(ligne, 5), g.Where(d => d.Payeur == Personnes.Caro).Sum(d => d.Montant));
            ligne++;
        }
        ligne++;

        // Par catégorie, toutes années confondues.
        Titre(f, ligne++, "Par catégorie (toutes années)");
        Entetes(f, ligne++, "Catégorie", "Dépenses", "Total", "Part du total");
        var total = depenses.Sum(d => d.Montant);
        foreach (var g in depenses.GroupBy(d => d.Categorie).OrderByDescending(g => g.Sum(d => d.Montant)))
        {
            f.Cell(ligne, 1).Value = g.Key;
            f.Cell(ligne, 2).Value = g.Count();
            Euros(f.Cell(ligne, 3), g.Sum(d => d.Montant));
            f.Cell(ligne, 4).Value = total > 0 ? g.Sum(d => d.Montant) / total : 0;
            f.Cell(ligne, 4).Style.NumberFormat.Format = "0.0%";
            ligne++;
        }
        ligne++;

        // Remboursements.
        Titre(f, ligne++, "Remboursements");
        Entetes(f, ligne++, "Date", "De", "À", "Montant", "Remarque");
        foreach (var r in remboursements.OrderByDescending(r => r.Date).ThenByDescending(r => r.CreeLe))
        {
            f.Cell(ligne, 1).Value = r.Date;
            f.Cell(ligne, 1).Style.DateFormat.Format = FormatDate;
            f.Cell(ligne, 1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
            f.Cell(ligne, 2).Value = r.DePersonne;
            f.Cell(ligne, 3).Value = r.APersonne;
            Euros(f.Cell(ligne, 4), r.Montant);
            f.Cell(ligne, 5).Value = r.Remarque;
            ligne++;
        }
        if (remboursements.Count == 0) f.Cell(ligne, 1).Value = "Aucun remboursement enregistré.";

        f.Column(1).Width = 42;
        f.Column(2).Width = 34;
        foreach (var c in new[] { 3, 4, 5 }) f.Column(c).Width = 18;
        f.SheetView.ZoomScale = 100;
    }

    // ───────────── Onglets suivants : une année chacun ─────────────

    private static void EcrireAnnee(IXLWorksheet f, IEnumerable<Depense> depensesAnnee)
    {
        var liste = depensesAnnee.OrderByDescending(d => d.Date).ThenByDescending(d => d.CreeLe).ToList();

        string[] colonnes = ["Date", "Payé par", "Montant", "Libellé", "Catégorie", "Part due par l'autre", "Dû par l'autre", "Remarque", "À vérifier", "Source"];
        Entetes(f, 1, colonnes);

        var ligne = 2;
        foreach (var d in liste)
        {
            f.Cell(ligne, 1).Value = d.Date;
            f.Cell(ligne, 1).Style.DateFormat.Format = FormatDate;
            f.Cell(ligne, 1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
            f.Cell(ligne, 2).Value = d.Payeur;
            Euros(f.Cell(ligne, 3), d.Montant);
            f.Cell(ligne, 4).Value = d.Libelle;
            f.Cell(ligne, 5).Value = d.Categorie;
            f.Cell(ligne, 6).Value = d.Part;
            f.Cell(ligne, 6).Style.NumberFormat.Format = "0%";
            Euros(f.Cell(ligne, 7), d.Du);
            f.Cell(ligne, 8).Value = d.Remarque;
            f.Cell(ligne, 9).Value = d.AVerifier ? "oui" : "";
            f.Cell(ligne, 10).Value = d.Source ?? "";
            if (ligne % 2 == 1) f.Range(ligne, 1, ligne, colonnes.Length).Style.Fill.SetBackgroundColor(Bande);
            ligne++;
        }

        // Ligne de total de l'année (valeurs calculées ici, lisibles dans tout tableur).
        f.Cell(ligne, 1).Value = "Total " + liste[0].Date.Year;
        Euros(f.Cell(ligne, 3), liste.Sum(d => d.Montant));
        Euros(f.Cell(ligne, 7), liste.Sum(d => d.Du));
        f.Range(ligne, 1, ligne, colonnes.Length).Style.Font.SetBold().Border.SetTopBorder(XLBorderStyleValues.Thin);

        f.SheetView.FreezeRows(1);
        f.Range(1, 1, ligne - 1, colonnes.Length).SetAutoFilter();
        int[] largeurs = [12, 11, 13, 34, 24, 20, 15, 28, 11, 18];
        for (var i = 0; i < largeurs.Length; i++) f.Column(i + 1).Width = largeurs[i];
    }

    // ───────────── Mise en forme ─────────────

    private static void Titre(IXLWorksheet f, int ligne, string texte)
    {
        f.Cell(ligne, 1).Value = texte;
        f.Cell(ligne, 1).Style.Font.SetBold().Font.SetFontSize(13).Font.SetFontColor(Entete);
    }

    private static void Entetes(IXLWorksheet f, int ligne, params string[] titres)
    {
        for (var i = 0; i < titres.Length; i++)
        {
            var c = f.Cell(ligne, i + 1);
            c.Value = titres[i];
            c.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
            c.Style.Fill.SetBackgroundColor(Entete);
        }
    }

    private static void Euros(IXLCell cellule, decimal montant)
    {
        cellule.Value = montant;
        cellule.Style.NumberFormat.Format = FormatEuros;
    }
}
