using CompteCommun.Models;
using CompteCommun.Services;

namespace CompteCommun.Pages;

public partial class Accueil
{

    private Solde S => Service.Solde;

    private string Resume
    {
        get
        {
            var n = Service.Remboursements.Count;
            return $"{Service.Depenses.Count} dépenses et {n} remboursement{(n > 1 ? "s" : "")} enregistrés.";
        }
    }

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
