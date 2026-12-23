using CompteCommun.Models;
using Supabase.Gotrue.Exceptions;
using Supabase.Realtime.PostgresChanges;
using static Supabase.Postgrest.Constants;

namespace CompteCommun.Services;

/// <summary>
/// Accès aux données Supabase : connexion au compte commun, lecture et écriture
/// des dépenses et remboursements, calcul du solde. Partagé par toutes les pages.
/// </summary>
public class DepensesService(Supabase.Client client)
{
    public IReadOnlyList<Depense> Depenses { get; private set; } = [];
    public IReadOnlyList<Remboursement> Remboursements { get; private set; } = [];
    public Solde Solde { get; private set; } = new(0, 0, 0);

    public bool Initialise { get; private set; }
    public bool Connecte => client.Auth.CurrentSession?.AccessToken is not null;
    public bool Charge { get; private set; }

    /// <summary>Message d'état à afficher en haut de l'écran (chargement, erreur…).</summary>
    public string? Etat { get; private set; }

    /// <summary>Prévient les pages qu'il faut se réafficher.</summary>
    public event Action? Changed;

    private bool _chargementEnCours;
    private bool _tempsReelActif;

    public async Task InitialiserAsync()
    {
        if (Initialise) return;
        try
        {
            await client.InitializeAsync(); // recharge la session gardée sur le téléphone
        }
        catch (Exception e)
        {
            Etat = "Connexion à Supabase impossible : " + e.Message;
        }
        Initialise = true;
        if (Connecte) await EntrerAsync();
        Notifier();
    }

    /// <summary>Se connecte avec l'e-mail et le code commun. Renvoie un message d'erreur, ou null si c'est bon.</summary>
    public async Task<string?> SeConnecterAsync(string email, string code)
    {
        try
        {
            await client.Auth.SignIn(email.Trim(), code);
        }
        catch (GotrueException e)
        {
            var m = (e.Content ?? "") + " " + e.Message;
            if (m.Contains("invalid login", StringComparison.OrdinalIgnoreCase) || m.Contains("invalid_credentials"))
                return "E-mail ou code incorrect. Vérifiez l'e-mail exact du compte dans Supabase (Authentication > Users).";
            if (m.Contains("not confirmed", StringComparison.OrdinalIgnoreCase))
                return "Le compte n'est pas confirmé. Dans Supabase (Authentication > Users), confirmez l'utilisateur ou recréez-le avec « Auto Confirm User » coché.";
            return "Connexion impossible : " + e.Message;
        }
        catch (Exception e)
        {
            return "Connexion impossible : " + e.Message;
        }
        await EntrerAsync();
        return null;
    }

    public async Task SeDeconnecterAsync()
    {
        try { await client.Auth.SignOut(); } catch { /* la session locale est effacée quand même */ }
        Depenses = [];
        Remboursements = [];
        Charge = false;
        Notifier();
    }

    private async Task EntrerAsync()
    {
        Etat = "Chargement…";
        Notifier();
        await ChargerAsync();
        _ = EcouterLesChangementsAsync(); // sans attendre : le temps réel est un plus
    }

    /// <summary>Relit toutes les dépenses et tous les remboursements.</summary>
    public async Task ChargerAsync()
    {
        if (!Connecte || _chargementEnCours) return;
        _chargementEnCours = true;
        try
        {
            var depenses = client.From<Depense>().Limit(5000).Get();
            var remboursements = client.From<Remboursement>().Limit(5000).Get();
            await Task.WhenAll(depenses, remboursements);
            Depenses = depenses.Result.Models;
            Remboursements = remboursements.Result.Models;
            Solde = Solde.Calculer(Depenses, Remboursements);
            Charge = true;
            Etat = null;
        }
        catch (Exception e)
        {
            Etat = "Impossible de lire les données : " + e.Message;
        }
        finally
        {
            _chargementEnCours = false;
            Notifier();
        }
    }

    /// <summary>Mise à jour en direct quand l'autre téléphone enregistre quelque chose.</summary>
    private async Task EcouterLesChangementsAsync()
    {
        if (_tempsReelActif) return;
        try
        {
            await client.Realtime.ConnectAsync();
            await client.From<Depense>().On(PostgresChangesOptions.ListenType.All, (_, _) => _ = ChargerAsync());
            await client.From<Remboursement>().On(PostgresChangesOptions.ListenType.All, (_, _) => _ = ChargerAsync());
            _tempsReelActif = true;
        }
        catch
        {
            // Pas de temps réel : les données sont quand même relues à chaque retour sur l'appli.
        }
    }

    public Depense? TrouverDepense(string id) => Depenses.FirstOrDefault(d => d.Id == id);
    public Remboursement? TrouverRemboursement(string id) => Remboursements.FirstOrDefault(r => r.Id == id);

    public async Task EnregistrerAsync(Depense depense)
    {
        if (string.IsNullOrEmpty(depense.Id)) await client.From<Depense>().Insert(depense);
        else await client.From<Depense>().Update(depense);
        await ChargerAsync();
    }

    /// <summary>Ajoute plusieurs dépenses d'un coup (importation). Tout est ajouté ou rien.</summary>
    public async Task AjouterDepensesAsync(IReadOnlyCollection<Depense> depenses)
    {
        if (depenses.Count == 0) return;
        await client.From<Depense>().Insert(depenses.ToList());
        await ChargerAsync();
    }

    public async Task SupprimerDepenseAsync(string id)
    {
        await client.From<Depense>().Filter("id", Operator.Equals, id).Delete();
        await ChargerAsync();
    }

    public async Task EnregistrerAsync(Remboursement remboursement)
    {
        if (string.IsNullOrEmpty(remboursement.Id)) await client.From<Remboursement>().Insert(remboursement);
        else await client.From<Remboursement>().Update(remboursement);
        await ChargerAsync();
    }

    public async Task SupprimerRemboursementAsync(string id)
    {
        await client.From<Remboursement>().Filter("id", Operator.Equals, id).Delete();
        await ChargerAsync();
    }

    private void Notifier() => Changed?.Invoke();
}
