namespace CompteCommun.Models;

/// <summary>
/// Résultat du calcul du solde.
/// <see cref="Montant"/> positif : Caro doit à Alain. Négatif : Alain doit à Caro.
/// </summary>
public record Solde(decimal Montant, decimal AvanceParAlain, decimal AvanceParCaro)
{
    public bool Quittes => Math.Abs(Montant) < 0.005m;
    public string Debiteur => Montant > 0 ? Personnes.Caro : Personnes.Alain;
    public string Creancier => Personnes.Autre(Debiteur);
    public decimal MontantAbsolu => Math.Abs(Montant);

    public static Solde Calculer(IEnumerable<Depense> depenses, IEnumerable<Remboursement> remboursements)
    {
        decimal solde = 0, alain = 0, caro = 0;
        foreach (var d in depenses)
        {
            var du = d.Montant * d.Part;
            if (d.Payeur == Personnes.Alain) { solde += du; alain += d.Montant; }
            else { solde -= du; caro += d.Montant; }
        }
        foreach (var r in remboursements)
            solde += r.DePersonne == Personnes.Caro ? -r.Montant : r.Montant;
        return new Solde(Math.Round(solde, 2), alain, caro);
    }
}
