using CompteCommun.Models;
using CompteCommun.Services;

namespace CompteCommun.Pages;

public partial class Accueil
{

    private Solde S => Service.Solde;

    /// <summary>Dépenses faites depuis le dernier remboursement : les « avancé par » repartent de zéro après un remboursement.</summary>
    private List<Depense> Courantes => Solde.DepuisDernierRemboursement(Service.Depenses, Service.Remboursements);

    private decimal AvanceParAlain => Courantes.Where(d => d.Payeur == Personnes.Alain).Sum(d => d.Montant);
    private decimal AvanceParCaro => Courantes.Where(d => d.Payeur == Personnes.Caro).Sum(d => d.Montant);

    private string Resume
    {
        get
        {
            var n = Service.Remboursements.Count;
            var depuis = n > 0 ? " depuis le dernier remboursement" : "";
            return $"{Courantes.Count} dépense{(Courantes.Count > 1 ? "s" : "")}{depuis}, {n} remboursement{(n > 1 ? "s" : "")} enregistré{(n > 1 ? "s" : "")}.";
        }
    }

    private static DateTime DateDe(object operation) =>
        operation is Depense d ? d.Date : ((Remboursement)operation).Date;

    /// <summary>Les 8 dernières dépenses ou remboursements, du plus récent au plus ancien.</summary>
    private List<object> Recentes =>
        Service.Depenses.Select(d => (Op: (object)d, d.Date, d.CreeLe))
            .Concat(Service.Remboursements.Select(r => (Op: (object)r, r.Date, r.CreeLe)))
            .OrderByDescending(x => x.Date).ThenByDescending(x => x.CreeLe)
            .Take(8)
            .Select(x => x.Op)
            .ToList();

    private Task SeDeconnecterAsync() => Service.SeDeconnecterAsync();
}
