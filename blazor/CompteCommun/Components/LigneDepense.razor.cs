using CompteCommun.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace CompteCommun.Components;

/// <summary>Une ligne de liste ; un clic ouvre la fiche pour la modifier.</summary>
public partial class LigneDepense
{
    [Parameter, EditorRequired] public Depense Depense { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;

    private void Ouvrir() => Nav.NavigateTo($"ajouter/{Depense.Id}");

    private void Touche(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") Ouvrir();
    }
}
