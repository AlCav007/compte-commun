using CompteCommun.Models;
using CompteCommun.Services;
using Microsoft.AspNetCore.Components;

namespace CompteCommun.Pages;

/// <summary>Enregistrement d'un remboursement entre Alain et Caro, ou modification d'un remboursement existant.</summary>
public partial class Rembourser
{
    [Inject] private Notifications Notifications { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;

    [Parameter] public string? Id { get; set; }

    private string DePersonne { get; set; } = Personnes.Caro;
    private string MontantSaisi { get; set; } = "";
    private DateTime Date { get; set; } = DateTime.Today;
    private string Remarque { get; set; } = "";

    private Remboursement? _origine;
    private string? _idCharge = "";
    private bool EnCours { get; set; }
    private bool ConfirmerSuppression { get; set; }

    private bool EnModification => Id is not null;
    private bool Introuvable => EnModification && _origine is null && Service.Charge;
    private string Titre => EnModification ? "Modifier le remboursement" : "Enregistrer un remboursement";

    private string RappelSolde
    {
        get
        {
            var s = Service.Solde;
            return s.Quittes
                ? "Le solde est à zéro."
                : $"Solde actuel : {s.Debiteur} doit {Format.Euros(s.MontantAbsolu)} à {s.Creancier}.";
        }
    }

    protected override void OnParametersSet()
    {
        if (_idCharge == Id && (_origine is not null || !EnModification)) return;
        _idCharge = Id;
        ConfirmerSuppression = false;
        _origine = Id is null ? null : Service.TrouverRemboursement(Id);
        if (_origine is { } r)
        {
            DePersonne = r.DePersonne;
            MontantSaisi = Format.SaisieMontant(r.Montant);
            Date = r.Date;
            Remarque = r.Remarque;
        }
        else
        {
            Vider();
        }
    }

    protected override void DonneesChangees()
    {
        if (EnModification && _origine is null) OnParametersSet();
    }

    /// <summary>Remet le formulaire à zéro, avec par défaut la personne qui doit de l'argent.</summary>
    private void Vider()
    {
        DePersonne = Service.Solde.Montant < 0 ? Personnes.Alain : Personnes.Caro;
        MontantSaisi = "";
        Date = DateTime.Today;
        Remarque = "";
    }

    private void ToutLeSolde()
    {
        var s = Service.Solde;
        if (s.Quittes) return;
        DePersonne = s.Debiteur;
        MontantSaisi = Format.SaisieMontant(s.MontantAbsolu);
    }

    private async Task EnregistrerAsync()
    {
        if (Format.LireMontant(MontantSaisi) is not decimal montant || montant <= 0)
        {
            Notifications.Afficher("Montant invalide");
            return;
        }

        var remboursement = _origine ?? new Remboursement();
        remboursement.DePersonne = DePersonne;
        remboursement.Montant = montant;
        remboursement.Date = Date;
        remboursement.Remarque = Remarque.Trim();

        EnCours = true;
        try
        {
            await Service.EnregistrerAsync(remboursement);
            Notifications.Afficher(EnModification ? "Remboursement modifié" : "Remboursement enregistré");
            if (EnModification) Nav.NavigateTo("rembourser");
            else Vider();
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

    private void Annuler() => Nav.NavigateTo("rembourser");

    private async Task SupprimerAsync()
    {
        if (Id is null) return;
        if (!ConfirmerSuppression) { ConfirmerSuppression = true; return; }
        try
        {
            await Service.SupprimerRemboursementAsync(Id);
            Notifications.Afficher("Remboursement supprimé");
            Nav.NavigateTo("rembourser");
        }
        catch
        {
            Notifications.Afficher("Échec de la suppression");
        }
    }
}
