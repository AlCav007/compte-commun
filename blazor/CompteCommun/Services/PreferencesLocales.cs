using System.Text.Json;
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

    // Dépenses favorites : identifiants gardés sur cet appareil (chaque téléphone a ses favorites).
    private HashSet<string>? _favoris;

    private HashSet<string> LireFavoris()
    {
        if (_favoris is not null) return _favoris;
        try
        {
            var json = Js.Invoke<string?>("localStorage.getItem", "cc-favoris");
            _favoris = string.IsNullOrEmpty(json) ? [] : (JsonSerializer.Deserialize<HashSet<string>>(json) ?? []);
        }
        catch
        {
            _favoris = [];
        }
        return _favoris;
    }

    public IReadOnlyCollection<string> Favoris => LireFavoris();

    public bool EstFavori(string idDepense) => LireFavoris().Contains(idDepense);

    /// <summary>Marque la dépense comme favorite, ou retire la marque. Renvoie vrai si elle est maintenant favorite.</summary>
    public bool BasculerFavori(string idDepense)
    {
        var favoris = LireFavoris();
        var maintenantFavori = favoris.Add(idDepense);
        if (!maintenantFavori) favoris.Remove(idDepense);
        Js.InvokeVoid("localStorage.setItem", "cc-favoris", JsonSerializer.Serialize(favoris));
        return maintenantFavori;
    }
}
