/*
 * Host figur Hairline di Hero: menyiapkan stage dan svg seperti bench paket
 * Hairline, lalu memasang figur yang memanggil `hairline({...})`
 * (wwwroot/hairline/laci.js). Tanpa slider dan tanpa tombol play: figur diam
 * pada pose istirahatnya sampai disentuh kursor.
 */
(() => {
  window.hairline = (figure) => {
    const stage = document.getElementById("hero-figure");
    if (!stage || stage.hasAttribute("data-hairline")) return;
    const readEl = document.getElementById("hero-figure-read");
    const idle = readEl ? readEl.textContent : "";

    HL.inject(document);
    stage.setAttribute("data-hairline", figure.name);
    stage.setAttribute("role", "img");
    stage.setAttribute("aria-label", figure.means);
    const svg = HL.mk("svg", { viewBox: "0 0 400 320", "aria-hidden": "true" }, stage);

    // Read-out figur: "rest" saat diam (ditampilkan sebagai petunjuk), nama kartu saat disentuh.
    let text = null;
    const read = {
      get textContent() { return text; },
      set textContent(value) {
        text = value == null ? "" : String(value);
        if (readEl) readEl.textContent = text === "rest" ? idle : text;
      },
    };

    figure.mount({ stage, svg, read }, figure.range[1]);
  };
})();
