using CompteCommun.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CompteCommun.Layout;

public partial class MainLayout : IDisposable
{
    [Inject] private DepensesService Service { get; set; } = default!;
    [Inject] private Notifications Notifications { get; set; } = default!;
    [Inject] private IJSRuntime Js { get; set; } = default!;

    private DotNetObjectReference<MainLayout>? _ref;

    protected override async Task OnInitializedAsync()
    {
        Service.Changed += Rafraichir;
        Notifications.Changed += Rafraichir;
        await Service.InitialiserAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        // Relit les données quand on revient sur l'appli (téléphone déverrouillé, onglet réaffiché).
        _ref = DotNetObjectReference.Create(this);
        await Js.InvokeVoidAsync("compteCommun.surRetour", _ref);
    }

    [JSInvokable]
    public Task AuRetour() => Service.ChargerAsync();

    private async Task BasculerTheme() => await Js.InvokeVoidAsync("compteCommun.basculerTheme");

    private void Rafraichir() => InvokeAsync(StateHasChanged);

    public void Dispose()
    {
        Service.Changed -= Rafraichir;
        Notifications.Changed -= Rafraichir;
        _ref?.Dispose();
    }
}
