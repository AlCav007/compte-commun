// Petits appels au navigateur dont l'appli C# a besoin.
window.compteCommun = {
  surRetour(dotnet) {
    document.addEventListener("visibilitychange", () => {
      if (!document.hidden) dotnet.invokeMethodAsync("AuRetour");
    });
  },
  // Bascule entre les thèmes « aurore » (nuit) et « lagon » (jour) ; le choix est gardé sur l'appareil.
  basculerTheme() {
    const racine = document.documentElement;
    const suivant = racine.dataset.theme === "lagon" ? "aurore" : "lagon";
    racine.dataset.theme = suivant;
    try { localStorage.setItem("cc-theme", suivant); } catch { /* stockage indisponible : le choix vaut pour cette visite */ }
    document.querySelector('meta[name="theme-color"]')?.setAttribute("content", suivant === "lagon" ? "#f1faf8" : "#0f172a");
  },
  hautDePage() { window.scrollTo(0, 0); },
  focus(id) { document.getElementById(id)?.focus(); }
};
