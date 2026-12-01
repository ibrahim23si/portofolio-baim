/*
 * Host figur Hairline di Hero: menyiapkan stage dan svg seperti bench paket Hairline, lalu memasang
 * figur yang memanggil `hairline({...})` (wwwroot/hairline/laci.js). Tanpa slider dan tombol play.
 *
 * Stage membawa data dari server: data-cards (jumlah kartu, dibaca figur) dan data-projects
 * ([{slug, title}], kartu depan = proyek pertama). Read-out figur "proyek 03" diterjemahkan jadi
 * judul proyek di caption, dan klik/tap kartu membuka /projects/{slug}.
 */
(() => {
  window.hairline = (figure) => {
    const stage = document.getElementById("hero-figure");
    if (!stage || stage.hasAttribute("data-hairline")) return;
    const readEl = document.getElementById("hero-figure-read");
    const idle = readEl ? readEl.textContent : "";
    let projects = [];
    try { projects = JSON.parse(stage.dataset.projects || "[]"); } catch { projects = []; }

    HL.inject(document);
    stage.setAttribute("data-hairline", figure.name);
    stage.setAttribute("role", "img");
    stage.setAttribute("aria-label", figure.means);
    const svg = HL.mk("svg", { viewBox: "0 0 400 320", "aria-hidden": "true" }, stage);

    // "proyek 03" → indeks 2 di daftar proyek; "rest" → -1.
    const indexOf = (t) => { const m = /^proyek (\d+)$/.exec(t); return m ? Number(m[1]) - 1 : -1; };
    let current = -1, last = { i: -1, at: 0 }, pointerType = "mouse";

    let text = null;
    const read = {
      get textContent() { return text; },
      set textContent(value) {
        text = value == null ? "" : String(value);
        const i = indexOf(text), project = projects[i];
        current = project ? i : -1;
        if (project) last = { i, at: performance.now() };
        if (readEl) readEl.textContent = project ? project.title : idle;
        stage.style.cursor = project ? "pointer" : "";
      },
    };

    figure.mount({ stage, svg, read }, figure.range[1]);

    // Di layar sentuh, kartu "dilepas" (pointerleave) sebelum event click datang,
    // jadi tap memakai kartu yang baru saja dipilih (≤ 700 ms) bila tidak ada yang aktif.
    stage.addEventListener("pointerdown", (e) => { pointerType = e.pointerType; });
    stage.addEventListener("click", () => {
      const recent = pointerType !== "mouse" && performance.now() - last.at < 700 ? last.i : -1;
      const project = projects[current >= 0 ? current : recent];
      if (project) location.assign("/projects/" + encodeURIComponent(project.slug));
    });
  };
})();
