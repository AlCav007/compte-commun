using Microsoft.JSInterop;

namespace CompteCommun.Services;

/// <summary>Petites préférences propres à ce téléphone (qui paie d'habitude).</summary>
public class PreferencesLocales(IJSRuntime js)
{
    private IJSInProcessRuntime Js => (IJSInProcessRuntime)js;

    public string? PayeurHabituel
    {
        get => Js.Invoke<string?>("localStorage.getItem", "cc-payer");
        set => Js.InvokeVoid("localStorage.setItem", "cc-payer", value ?? "");
    }
}
