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
  // Télécharge un fichier produit par l'appli (flux .NET) sous le nom donné.
  async telecharger(nom, flux) {
    const blob = new Blob([await flux.arrayBuffer()], { type: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" });
    const url = URL.createObjectURL(blob);
    const lien = document.createElement("a");
    lien.href = url;
    lien.download = nom;
    document.body.appendChild(lien);
    lien.click();
    lien.remove();
    setTimeout(() => URL.revokeObjectURL(url), 10000);
  },
  hautDePage() { window.scrollTo(0, 0); },
  focus(id) { document.getElementById(id)?.focus(); }
};
