// Petits appels au navigateur dont l'appli C# a besoin.
window.compteCommun = {
  surRetour(dotnet) {
    document.addEventListener("visibilitychange", () => {
      if (!document.hidden) dotnet.invokeMethodAsync("AuRetour");
    });
  },
  hautDePage() { window.scrollTo(0, 0); },
  focus(id) { document.getElementById(id)?.focus(); }
};
