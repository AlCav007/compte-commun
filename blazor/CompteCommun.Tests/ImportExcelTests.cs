using System.Text;
using CompteCommun.Services;
using Xunit;

namespace CompteCommun.Tests;

public class ImportExcelTests
{
    private static List<CompteCommun.Models.LigneImport> LireCsv(string contenu) =>
        ImportExcel.Lire(new MemoryStream(Encoding.UTF8.GetBytes(contenu)), "test.csv");

    [Fact]
    public void LitUneLigneComplete()
    {
        var l = Assert.Single(LireCsv(
            "payer,amount,date,label,category,part,note,verify,source\n" +
            "Alain,12.50,2025-03-04,Pain,Divers,0.5,ok,true,Excel ligne 2\n"));

        Assert.True(l.Valide);
        Assert.Equal("Alain", l.Payeur);
        Assert.Equal(12.5m, l.Montant);
        Assert.Equal(new DateTime(2025, 3, 4), l.Date);
        Assert.Equal("Divers", l.Categorie);
        Assert.Equal(0.5m, l.Part);
        Assert.True(l.AVerifier);
        Assert.Equal("Excel ligne 2", l.Source);
    }

    [Fact]
    public void OrdreDesColonnesLibreEtEntetesFrancais()
    {
        var l = Assert.Single(LireCsv("Montant;Payeur;Date;Libellé\n7,5;caro;04/03/2025;Café\n"));

        Assert.True(l.Valide);
        Assert.Equal("Caro", l.Payeur);
        Assert.Equal(7.5m, l.Montant);
        Assert.Equal(new DateTime(2025, 3, 4), l.Date);
    }

    [Fact]
    public void CategorieInconnueDevientSansCategorieAvecUnAvis()
    {
        var l = Assert.Single(LireCsv("payer,amount,date,category\nAlain,5,2025-01-01,Vacances\n"));

        Assert.Equal("Sans catégorie", l.Categorie);
        Assert.NotNull(l.Avis);
        Assert.True(l.Valide);
    }

    [Fact]
    public void LignesInvalidesSontSignaleesEtLesLignesVidesIgnorees()
    {
        var lignes = LireCsv("payer,amount,date,part\nPaul,0,,0.3\n,,,\nAlain,5,2025-01-01,1\n");

        Assert.Equal(2, lignes.Count);
        Assert.False(lignes[0].Valide);
        Assert.Equal(4, lignes[0].Erreurs.Count);
        Assert.True(lignes[1].Valide);
        Assert.Equal(1m, lignes[1].Part);
    }

    [Fact]
    public void SansColonnesConnuesLeveUneErreur() =>
        Assert.Throws<InvalidDataException>(() => LireCsv("a,b\n1,2\n"));

    [Fact]
    public void VersDepenseRemplitLesValeursParDefaut()
    {
        var l = Assert.Single(LireCsv("payer,amount,date\nCaro,3,2025-01-01\n"));
        var d = l.VersDepense();

        Assert.Equal("Dépense", d.Libelle);
        Assert.Equal("Import Excel ligne 2", d.Source);
        Assert.Equal(0.5m, d.Part);
    }
}
