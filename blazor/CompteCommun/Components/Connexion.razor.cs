using CompteCommun.Services;
using Microsoft.AspNetCore.Components;

namespace CompteCommun.Components;

public partial class Connexion
{
    [Inject] private DepensesService Service { get; set; } = default!;

    private string Email { get; set; } = "";
    private string Code { get; set; } = "";
    private string? Erreur { get; set; }
    private bool EnCours { get; set; }

    private async Task SeConnecterAsync()
    {
        EnCours = true;
        Erreur = await Service.SeConnecterAsync(Email, Code);
        Code = "";
        EnCours = false;
    }
}
