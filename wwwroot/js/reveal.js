/*
 * Animasi masuk ringan untuk elemen [data-reveal] (section dari <portfolio-section>).
 * Hanya elemen yang masih di bawah layar saat halaman dimuat yang disembunyikan
 * (kelas .reveal-pending), lalu dimunculkan sekali saat terlihat. Elemen yang sudah
 * terlihat tidak disentuh, jadi tidak ada kedipan. Tanpa JS, atau dengan
 * prefers-reduced-motion, tidak ada yang disembunyikan.
 */
(() => {
  if (!("IntersectionObserver" in window)) return;
  if (matchMedia("(prefers-reduced-motion: reduce)").matches) return;

  const observer = new IntersectionObserver(
    (entries) => {
      for (const entry of entries) {
        if (!entry.isIntersecting) continue;
        entry.target.classList.remove("reveal-pending");
        observer.unobserve(entry.target);
      }
    },
    { rootMargin: "0px 0px -10% 0px" },
  );

  for (const el of document.querySelectorAll("[data-reveal]")) {
    if (el.getBoundingClientRect().top < innerHeight) continue;
    el.classList.add("reveal-pending");
    observer.observe(el);
  }
})();
