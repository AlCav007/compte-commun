using ClosedXML.Excel;
using CompteCommun.Models;
using CompteCommun.Services;
using Xunit;

namespace CompteCommun.Tests;

public class ExportExcelTests
{
    private static Depense Dep(string payeur, decimal montant, string date, string categorie = "Divers", decimal part = 0.5m) =>
        new() { Payeur = payeur, Montant = montant, Date = DateTime.Parse(date), Libelle = "x", Categorie = categorie, Part = part };

    private static XLWorkbook Lire(byte[] octets) => new(new MemoryStream(octets));

    private static readonly Depense[] Depenses =
    [
        Dep("Alain", 100, "2025-03-01", "Enfants"),
        Dep("Caro", 40, "2025-06-10", "Divers", 1m),
        Dep("Alain", 60, "2026-01-05", "Enfants"),
    ];

    [Fact]
    public void UnOngletSyntheseEnPremierPuisUnOngletParAnneeDuPlusRecentAuPlusAncien()
    {
        using var classeur = Lire(ExportExcel.Creer(Depenses, [], new DateTime(2026, 2, 1)));

        Assert.Equal(["Synthèse", "2026", "2025"], classeur.Worksheets.Select(w => w.Name));
    }

    [Fact]
    public void LOngletAnneeContientSesDepensesEtLeTotal()
    {
        using var classeur = Lire(ExportExcel.Creer(Depenses, [], new DateTime(2026, 2, 1)));
        var f = classeur.Worksheet("2025");

        Assert.Equal("Date", f.Cell(1, 1).GetString());
        Assert.Equal(40m, f.Cell(2, 3).GetValue<decimal>());   // la plus récente d'abord
        Assert.Equal(100m, f.Cell(3, 3).GetValue<decimal>());
        Assert.Equal("Total 2025", f.Cell(4, 1).GetString());
        Assert.Equal(140m, f.Cell(4, 3).GetValue<decimal>());
        Assert.Equal(40m + 50m, f.Cell(4, 7).GetValue<decimal>()); // dû par l'autre : 40 × 1 + 100 × 0,5
    }

    [Fact]
    public void LaSyntheseIndiqueLeStatutEtLesTotaux()
    {
        var remboursements = new[] { new Remboursement { DePersonne = "Caro", Montant = 20, Date = new DateTime(2025, 7, 1) } };
        using var classeur = Lire(ExportExcel.Creer(Depenses, remboursements, new DateTime(2026, 2, 1)));
        var f = classeur.Worksheet("Synthèse");
        var texte = string.Join("\n", f.CellsUsed().Select(c => c.GetString()));

        // Solde : Alain 100×0,5 + Caro −40×1 + Alain 60×0,5 − remboursement de Caro 20 = 20.
        Assert.Contains("Caro doit à Alain", texte);
        Assert.Contains("Par année", texte);
        Assert.Contains("Par catégorie", texte);
        Assert.Contains("Enfants", texte);
        Assert.Contains("Remboursements", texte);
    }

    [Fact]
    public void SansAucuneDepenseSeulLOngletSyntheseExiste()
    {
        using var classeur = Lire(ExportExcel.Creer([], [], new DateTime(2026, 2, 1)));

        Assert.Equal(["Synthèse"], classeur.Worksheets.Select(w => w.Name));
    }
}
