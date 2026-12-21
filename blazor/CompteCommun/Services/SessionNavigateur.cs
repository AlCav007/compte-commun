using System.Text.Json;
using Microsoft.JSInterop;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;

namespace CompteCommun.Services;

/// <summary>
/// Garde la session Supabase dans le localStorage du téléphone,
/// pour rester connecté d'une visite à l'autre.
/// </summary>
public class SessionNavigateur(IJSRuntime js) : IGotrueSessionPersistence<Session>
{
    private const string Cle = "cc-session";
    private IJSInProcessRuntime Js => (IJSInProcessRuntime)js;

    public void SaveSession(Session session) =>
        Js.InvokeVoid("localStorage.setItem", Cle, JsonSerializer.Serialize(session));

    public void DestroySession() => Js.InvokeVoid("localStorage.removeItem", Cle);

    public Session? LoadSession()
    {
        var json = Js.Invoke<string?>("localStorage.getItem", Cle);
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonSerializer.Deserialize<Session>(json); }
        catch (JsonException) { return null; }
    }

    public Task SaveSessionAsync(Session session, CancellationToken cancellationToken = default)
    {
        SaveSession(session);
        return Task.CompletedTask;
    }

    public Task DestroySessionAsync(CancellationToken cancellationToken = default)
    {
        DestroySession();
        return Task.CompletedTask;
    }

    public Task<Session?> LoadSessionAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(LoadSession());
}
