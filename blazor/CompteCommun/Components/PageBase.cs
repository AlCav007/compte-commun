using CompteCommun.Services;
using Microsoft.AspNetCore.Components;

namespace CompteCommun.Components;

/// <summary>
/// Base des pages : se réaffiche automatiquement quand les données changent
/// (enregistrement sur ce téléphone ou sur l'autre).
/// </summary>
public abstract class PageBase : ComponentBase, IDisposable
{
    [Inject] protected DepensesService Service { get; set; } = default!;

    protected override void OnInitialized() => Service.Changed += SurChangement;

    private void SurChangement() => InvokeAsync(() =>
    {
        DonneesChangees();
        StateHasChanged();
    });

    /// <summary>Appelé après chaque rechargement des données, avant le réaffichage.</summary>
    protected virtual void DonneesChangees() { }

    public virtual void Dispose() => Service.Changed -= SurChangement;
}
