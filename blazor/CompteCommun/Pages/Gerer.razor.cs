using CompteCommun.Models;
using CompteCommun.Services;
using Microsoft.AspNetCore.Components;

namespace CompteCommun.Pages;

/// <summary>Liste de toutes les dépenses avec modification sur place et suppression (avec confirmation).</summary>
public partial class Gerer
{
    [Inject] private Notifications Notifications { get; set; } = default!;

    private string Recherche { get; set; } = "";

    private string? IdEnEdition { get; set; }
    private string? IdASupprimer { get; set; }
    private bool EnCours { get; set; }

    // Champs du formulaire de la dépense en cours de modification.
    private string Payeur { get; set; } = Personnes.Alain;
    private string MontantSaisi { get; set; } = "";
    private DateTime Date { get; set; } = DateTime.Today;
    private string Libelle { get; set; } = "";
    private string Categorie { get; set; } = Categories.Defaut;
    private bool PourLAutre { get; set; }
    private string Remarque { get; set; } = "";
    private bool AVerifier { get; set; }

    private List<Depense> Liste =>
        Service.Depenses
            .Where(Correspond)
            .OrderByDescending(d => d.Date).ThenByDescending(d => d.CreeLe)
            .ToList();

    private bool Correspond(Depense d) =>
        string.IsNullOrWhiteSpace(Recherche)
        || d.Libelle.Contains(Recherche, StringComparison.CurrentCultureIgnoreCase)
        || d.Categorie.Contains(Recherche, StringComparison.CurrentCultureIgnoreCase)
        || (d.Remarque ?? "").Contains(Recherche, StringComparison.CurrentCultureIgnoreCase);

    private void Modifier(Depense d)
    {
        IdASupprimer = null;
        IdEnEdition = d.Id;
        Payeur = d.Payeur;
        MontantSaisi = Format.SaisieMontant(d.Montant);
        Date = d.Date;
        Libelle = d.Libelle;
        Categorie = Categories.Toutes.Contains(d.Categorie) ? d.Categorie : Categories.Defaut;
        PourLAutre = d.PourLAutre;
        Remarque = d.Remarque ?? "";
        AVerifier = d.AVerifier;
    }

    private void AnnulerEdition() => IdEnEdition = null;

    private async Task EnregistrerAsync()
    {
        var depense = IdEnEdition is null ? null : Service.TrouverDepense(IdEnEdition);
        if (depense is null)
        {
            IdEnEdition = null;
            Notifications.Afficher("Cette dépense n'existe plus");
            return;
        }
        if (Format.LireMontant(MontantSaisi) is not decimal montant || montant <= 0)
        {
            Notifications.Afficher("Montant invalide");
            return;
        }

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
            Notifications.Afficher("Dépense modifiée");
            IdEnEdition = null;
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

    private async Task SupprimerAsync(Depense d)
    {
        // Premier clic : demander confirmation. Second clic : supprimer.
        if (IdASupprimer != d.Id) { IdASupprimer = d.Id; return; }

        EnCours = true;
        try
        {
            await Service.SupprimerDepenseAsync(d.Id);
            Notifications.Afficher("Dépense supprimée");
            IdASupprimer = null;
        }
        catch
        {
            Notifications.Afficher("Échec de la suppression");
        }
        finally
        {
            EnCours = false;
        }
    }
}
