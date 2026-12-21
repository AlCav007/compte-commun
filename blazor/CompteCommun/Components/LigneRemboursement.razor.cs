using CompteCommun.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace CompteCommun.Components;

/// <summary>Une ligne de liste ; un clic ouvre la fiche pour la modifier.</summary>
public partial class LigneRemboursement
{
    [Parameter, EditorRequired] public Remboursement Remboursement { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;

    private void Ouvrir() => Nav.NavigateTo($"rembourser/{Remboursement.Id}");

    private void Touche(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") Ouvrir();
    }
}
