/*
 * Tema gelap/terang. <html data-theme> sudah dipasang skrip inline di <head> (Pages/Shared/_ThemeScript.cshtml).
 * - Tombol [data-theme-toggle]: ganti tema, simpan di localStorage ("theme") supaya diingat di kunjungan berikutnya.
 * - Selama pengunjung belum memilih dan default situs "Ikuti perangkat": ikuti perubahan tema perangkat.
 */
(() => {
  const root = document.documentElement;
  const KEY = "theme";
  const stored = () => { try { return localStorage.getItem(KEY); } catch { return null; } };
  const buttons = document.querySelectorAll("[data-theme-toggle]");

  const label = () => {
    const next = root.dataset.theme === "light" ? "gelap" : "terang";
    buttons.forEach((b) => b.setAttribute("aria-label", `Ganti ke tema ${next}`));
  };

  const apply = (theme) => { root.dataset.theme = theme; label(); };

  buttons.forEach((b) => b.addEventListener("click", () => {
    const next = root.dataset.theme === "light" ? "dark" : "light";
    apply(next);
    try { localStorage.setItem(KEY, next); } catch { /* mode privat: tetap berlaku sampai halaman ditutup */ }
  }));

  const device = matchMedia("(prefers-color-scheme: light)");
  device.addEventListener("change", (e) => {
    const s = stored();
    if (s !== "dark" && s !== "light" && root.dataset.themeDefault === "system") apply(e.matches ? "light" : "dark");
  });

  label();
})();
