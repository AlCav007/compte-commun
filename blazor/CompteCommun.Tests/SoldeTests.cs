using CompteCommun.Models;
using CompteCommun.Services;

namespace CompteCommun.Tests;

public class SoldeTests
{
    private static Depense D(string payeur, decimal montant, decimal part = 0.5m) =>
        new() { Payeur = payeur, Montant = montant, Part = part };

    [Fact]
    public void Partage_50_50_l_autre_doit_la_moitie()
    {
        var s = Solde.Calculer([D(Personnes.Alain, 100m)], []);
        Assert.Equal(50m, s.Montant);
        Assert.Equal(Personnes.Caro, s.Debiteur);
        Assert.Equal(Personnes.Alain, s.Creancier);
    }

    [Fact]
    public void Depense_entierement_pour_l_autre_compte_en_entier()
    {
        var s = Solde.Calculer([D(Personnes.Caro, 30m, 1m)], []);
        Assert.Equal(-30m, s.Montant);
        Assert.Equal(Personnes.Alain, s.Debiteur);
        Assert.Equal(30m, s.MontantAbsolu);
    }

    [Fact]
    public void Remboursement_reduit_le_solde_et_peut_solder()
    {
        var depenses = new[] { D(Personnes.Alain, 100m), D(Personnes.Caro, 40m) }; // Caro doit 50 - 20 = 30
        var rb = new Remboursement { DePersonne = Personnes.Caro, Montant = 30m };
        var s = Solde.Calculer(depenses, [rb]);
        Assert.True(s.Quittes);
        Assert.Equal(100m, s.AvanceParAlain);
        Assert.Equal(40m, s.AvanceParCaro);
    }

    [Fact]
    public void Remboursement_d_Alain_augmente_ce_que_Caro_doit()
    {
        var s = Solde.Calculer([], [new Remboursement { DePersonne = Personnes.Alain, Montant = 12.5m }]);
        Assert.Equal(12.5m, s.Montant);
    }
}

public class FormatTests
{
    [Theory]
    [InlineData("12,50", 12.50)]
    [InlineData("12.5", 12.5)]
    [InlineData(" 1 234,567 ", 1234.57)]
    public void Lit_les_montants_tapes(string texte, double attendu) =>
        Assert.Equal((decimal)attendu, Format.LireMontant(texte));

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    public void Refuse_les_montants_illisibles(string texte) => Assert.Null(Format.LireMontant(texte));

    [Fact]
    public void Affiche_les_euros_a_la_belge() =>
        Assert.Equal("4 004,69 €", Format.Euros(4004.69m).Replace('\u202f', ' ').Replace('\u00a0', ' '));
}
