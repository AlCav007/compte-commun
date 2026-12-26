using CompteCommun.Models;
using CompteCommun.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace CompteCommun.Components;

/// <summary>Une ligne de liste ; un clic ouvre la fiche pour la modifier.</summary>
public partial class LigneDepense
{
    [Parameter, EditorRequired] public Depense Depense { get; set; } = default!;
    /// <summary>Affiche l'étoile qui permet de marquer la dépense comme favorite.</summary>
    [Parameter] public bool Favorisable { get; set; }
    [Inject] private NavigationManager Nav { get; set; } = default!;
    [Inject] private PreferencesLocales Preferences { get; set; } = default!;

    private bool EstFavori => Preferences.EstFavori(Depense.Id);

    private void BasculerFavori() => Preferences.BasculerFavori(Depense.Id);

    private void Ouvrir() => Nav.NavigateTo($"ajouter/{Depense.Id}");

    private void Touche(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") Ouvrir();
    }
}
