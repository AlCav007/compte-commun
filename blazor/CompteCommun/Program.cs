using System.Globalization;
using CompteCommun;
using CompteCommun.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

CultureInfo.DefaultThreadCurrentCulture = Format.Culture;
CultureInfo.DefaultThreadCurrentUICulture = Format.Culture;

// Adresse du projet Supabase et clé publique : wwwroot/appsettings.json.
var url = builder.Configuration["Supabase:Url"] ?? throw new InvalidOperationException("Supabase:Url manquant dans appsettings.json");
var cle = builder.Configuration["Supabase:Key"] ?? throw new InvalidOperationException("Supabase:Key manquant dans appsettings.json");

builder.Services.AddSingleton(sp => new Supabase.Client(url, cle, new Supabase.SupabaseOptions
{
    AutoRefreshToken = true,
    AutoConnectRealtime = false,
    SessionHandler = new SessionNavigateur(sp.GetRequiredService<IJSRuntime>()),
}));
builder.Services.AddSingleton<DepensesService>();
builder.Services.AddSingleton<PreferencesLocales>();
builder.Services.AddSingleton<Notifications>();

await builder.Build().RunAsync();
