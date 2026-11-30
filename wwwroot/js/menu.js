/*
 * Menu mobile di navbar: tombol #menu-button membuka/menutup #mobile-menu.
 * Tertutup saat link diklik, saat Escape ditekan (fokus kembali ke tombol),
 * dan saat layar melebar ke breakpoint md (menu desktop mengambil alih).
 */
(() => {
  const button = document.getElementById("menu-button");
  const panel = document.getElementById("mobile-menu");
  if (!button || !panel) return;

  const isOpen = () => button.getAttribute("aria-expanded") === "true";
  const setOpen = (open) => {
    button.setAttribute("aria-expanded", String(open));
    button.setAttribute("aria-label", open ? "Tutup menu" : "Buka menu");
    panel.hidden = !open;
  };

  button.addEventListener("click", () => setOpen(!isOpen()));
  panel.addEventListener("click", (e) => {
    if (e.target instanceof Element && e.target.closest("a")) setOpen(false);
  });
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && isOpen()) {
      setOpen(false);
      button.focus();
    }
  });
  // md di Tailwind = 48rem
  matchMedia("(min-width: 48rem)").addEventListener("change", (e) => {
    if (e.matches) setOpen(false);
  });
})();
