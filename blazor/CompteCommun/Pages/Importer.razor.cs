using CompteCommun.Models;
using CompteCommun.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace CompteCommun.Pages;

/// <summary>Importation de dépenses depuis un fichier Excel : lecture, correction à l'écran, puis ajout à la base.</summary>
public partial class Importer
{
    private const long TailleMax = 10 * 1024 * 1024;

    [Inject] private Notifications Notifications { get; set; } = default!;

    private List<LigneImport> Lignes { get; set; } = [];
    private LigneImport? EnEdition { get; set; }
    private string NomFichier { get; set; } = "";
    private string? Erreur { get; set; }
    private bool EnCours { get; set; }

    private int NbInvalides => Lignes.Count(l => !l.Valide);
    private decimal TotalValide => Lignes.Where(l => l.Valide).Sum(l => l.Montant!.Value);
    private bool PeutAjouter => !EnCours && Lignes.Count > 0 && NbInvalides == 0;

    private async Task ChargerFichierAsync(InputFileChangeEventArgs e)
    {
        Erreur = null;
        EnEdition = null;
        try
        {
            // Copie en mémoire : la lecture des .xlsx a besoin d'un flux qu'on peut parcourir librement.
            using var memoire = new MemoryStream();
            await using (var flux = e.File.OpenReadStream(TailleMax)) await flux.CopyToAsync(memoire);
            memoire.Position = 0;

            Lignes = ImportExcel.Lire(memoire, e.File.Name);
            NomFichier = e.File.Name;
            if (Lignes.Count == 0) Erreur = "Aucune dépense trouvée dans ce fichier.";
        }
        catch (Exception ex)
        {
            Lignes = [];
            Erreur = ex is InvalidDataException ? ex.Message : "Lecture impossible : " + ex.Message;
        }
    }

    private void Fermer() => EnEdition = null;

    private void Retirer(LigneImport l)
    {
        Lignes.Remove(l);
        if (EnEdition == l) EnEdition = null;
    }

    private void Vider()
    {
        Lignes = [];
        EnEdition = null;
        NomFichier = "";
        Erreur = null;
    }

    private async Task AjouterAsync()
    {
        if (!PeutAjouter) return;
        EnCours = true;
        try
        {
            var depenses = Lignes.Select(l => l.VersDepense()).ToList();
            await Service.AjouterDepensesAsync(depenses);
            Notifications.Afficher($"{depenses.Count} dépense{(depenses.Count > 1 ? "s" : "")} ajoutée{(depenses.Count > 1 ? "s" : "")}");
            Vider();
        }
        catch
        {
            Notifications.Afficher("Échec de l'ajout, rien n'a été enregistré");
        }
        finally
        {
            EnCours = false;
        }
    }
}
