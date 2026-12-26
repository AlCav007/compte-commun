using CompteCommun.Models;
using CompteCommun.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CompteCommun.Pages;

/// <summary>Ajout d'une dépense, ou modification si un identifiant est donné dans l'adresse.</summary>
public partial class Ajouter
{
    [Inject] private PreferencesLocales Preferences { get; set; } = default!;
    [Inject] private Notifications Notifications { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;
    [Inject] private IJSRuntime Js { get; set; } = default!;

    [Parameter] public string? Id { get; set; }

    private string Payeur { get; set; } = Personnes.Alain;
    private string MontantSaisi { get; set; } = "";
    private DateTime Date { get; set; } = DateTime.Today;
    private string Libelle { get; set; } = "";
    private string Categorie { get; set; } = Categories.Defaut;
    private bool PourLAutre { get; set; }
    private string Remarque { get; set; } = "";
    private bool AVerifier { get; set; }

    private Depense? _origine;
    private string? _idCharge = "";
    private bool EnCours { get; set; }
    private bool ConfirmerSuppression { get; set; }

    private bool EnModification => Id is not null;
    private bool Introuvable => EnModification && _origine is null && Service.Charge;
    private string Titre => EnModification ? "Modifier la dépense" : "Ajouter une dépense";

    private string FavoriChoisi { get; set; } = "";

    /// <summary>Dépenses marquées favorites sur cet appareil (celles qui existent encore), par ordre alphabétique.</summary>
    private List<Depense> Favorites =>
        Service.Depenses.Where(d => Preferences.EstFavori(d.Id))
            .OrderBy(d => d.Libelle, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>Remplit le formulaire avec la dépense favorite choisie. La date reste celle d'aujourd'hui.</summary>
    private void ChoisirFavori(ChangeEventArgs e)
    {
        FavoriChoisi = e.Value?.ToString() ?? "";
        if (Service.TrouverDepense(FavoriChoisi) is not { } d) return;
        Payeur = d.Payeur;
        MontantSaisi = Format.SaisieMontant(d.Montant);
        Libelle = d.Libelle;
        Categorie = Categories.Toutes.Contains(d.Categorie) ? d.Categorie : Categories.Defaut;
        PourLAutre = d.PourLAutre;
        Remarque = d.Remarque;
        AVerifier = false;
    }

    private string Apercu =>
        Format.LireMontant(MontantSaisi) is decimal m && m > 0
            ? $"{Personnes.Autre(Payeur)} devra {Format.Euros(m * (PourLAutre ? 1 : 0.5m))} à {Payeur}."
            : "";

    protected override void OnParametersSet()
    {
        // Ne remplir le formulaire qu'une fois par dépense ouverte, pas à chaque rechargement des données.
        if (_idCharge == Id && (_origine is not null || !EnModification)) return;
        _idCharge = Id;
        ConfirmerSuppression = false;
        _origine = Id is null ? null : Service.TrouverDepense(Id);
        if (_origine is { } d)
        {
            Payeur = d.Payeur;
            MontantSaisi = Format.SaisieMontant(d.Montant);
            Date = d.Date;
            Libelle = d.Libelle;
            Categorie = Categories.Toutes.Contains(d.Categorie) ? d.Categorie : Categories.Defaut;
            PourLAutre = d.PourLAutre;
            Remarque = d.Remarque;
            AVerifier = d.AVerifier;
        }
        else
        {
            Vider();
        }
    }

    // Ouverture directe d'une adresse de modification avant la fin du chargement :
    // remplir le formulaire dès que les données arrivent.
    protected override void DonneesChangees()
    {
        if (EnModification && _origine is null) OnParametersSet();
    }

    private void Vider()
    {
        Payeur = Preferences.PayeurHabituel == Personnes.Caro ? Personnes.Caro : Personnes.Alain;
        MontantSaisi = "";
        Date = DateTime.Today;
        FavoriChoisi = "";
        Libelle = "";
        Categorie = Categories.Defaut;
        PourLAutre = false;
        Remarque = "";
        AVerifier = false;
    }

    private async Task EnregistrerAsync()
    {
        if (Format.LireMontant(MontantSaisi) is not decimal montant || montant <= 0)
        {
            Notifications.Afficher("Montant invalide");
            await Js.InvokeVoidAsync("compteCommun.focus", "e-amount");
            return;
        }

        var depense = _origine ?? new Depense();
        depense.Payeur = Payeur;
        depense.Montant = montant;
        depense.Date = Date;
        depense.Libelle = string.IsNullOrWhiteSpace(Libelle) ? "Dépense" : Libelle.Trim();
        depense.Categorie = Categorie;
        depense.Part = PourLAutre ? 1m : 0.5m;
        depense.Remarque = Remarque.Trim();
        depense.AVerifier = AVerifier;

        EnCours = true;
        try
        {
            await Service.EnregistrerAsync(depense);
            Preferences.PayeurHabituel = Payeur;
            if (EnModification)
            {
                Notifications.Afficher("Dépense modifiée");
                Nav.NavigateTo("historique");
            }
            else
            {
                Notifications.Afficher("Dépense enregistrée");
                Vider();
                await Js.InvokeVoidAsync("compteCommun.focus", "e-amount");
            }
        }
        catch
        {
            Notifications.Afficher("Échec de l'enregistrement, réessayez");
        }
        finally
        {
            EnCours = false;
        }
    }

    private void Annuler() => Nav.NavigateTo("historique");

    private async Task SupprimerAsync()
    {
        if (Id is null) return;
        if (!ConfirmerSuppression) { ConfirmerSuppression = true; return; }
        try
        {
            await Service.SupprimerDepenseAsync(Id);
            Notifications.Afficher("Dépense supprimée");
            Nav.NavigateTo("historique");
        }
        catch
        {
            Notifications.Afficher("Échec de la suppression");
        }
    }
}
