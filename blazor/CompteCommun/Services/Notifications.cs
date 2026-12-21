namespace CompteCommun.Services;

/// <summary>Messages courts affichés en bas de l'écran (« Dépense enregistrée »…).</summary>
public class Notifications
{
    public string? Message { get; private set; }
    public event Action? Changed;
    private CancellationTokenSource? _cts;

    public async void Afficher(string message)
    {
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();
        Message = message;
        Changed?.Invoke();
        try { await Task.Delay(2200, cts.Token); }
        catch (TaskCanceledException) { return; }
        Message = null;
        Changed?.Invoke();
    }
}
