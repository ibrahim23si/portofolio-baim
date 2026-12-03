/*
 * Editor gambar admin (Task 19), untuk partial Pages/Admin/_ImageField.cshtml. Tanpa JS form tetap berfungsi
 * (upload biasa, titik fokus tersimpan dipakai, tanpa hapus latar).
 * - Titik fokus: klik/geser di pratinjau atau tombol panah. Bingkai = potongan yang sama dengan
 *   ImagePipeline.CropRectangle di server. Untuk gambar tersimpan, pratinjau memakai master (gambar utuh).
 * - Hapus latar: model ormbg (Apache-2.0) lewat Transformers.js (Apache-2.0) dari CDN, dimuat hanya saat dicentang
 *   (lihat "Hasil Task 17" di tasks/plan.md). Hasilnya menggantikan file di input, jadi server menerimanya sebagai
 *   upload biasa dan memprosesnya seperti gambar lain.
 */
(() => {
  const TRANSFORMERS = "https://cdn.jsdelivr.net/npm/@huggingface/transformers@4.3.2";
  const MODEL = "onnx-community/ormbg-ONNX";
  // Sama dengan ImagePipeline.MasterMaxSide / MasterMinShortSide: gambar dikecilkan dulu agar cepat dan tidak melebihi batas upload.
  const MAX_SIDE = 2560;
  const MIN_SHORT_SIDE = 1080;

  const clamp01 = (v) => Math.min(1, Math.max(0, v));
  const fmt = (v) => String(Math.round(v * 1000) / 1000);
  const mb = (bytes) => (bytes / 1048576).toFixed(1).replace(".", ",");

  /** Sama dengan ImagePipeline.CropRectangle (piksel gambar). */
  function cropRect(w, h, ratio, fx, fy) {
    let cw, ch;
    if (w / h > ratio) { ch = h; cw = Math.min(w, Math.round(h * ratio)); }
    else { cw = w; ch = Math.min(h, Math.round(w / ratio)); }
    const x = Math.round(Math.min(Math.max(fx * w - cw / 2, 0), w - cw));
    const y = Math.round(Math.min(Math.max(fy * h - ch / 2, 0), h - ch));
    return { x, y, cw, ch };
  }

  // Model dimuat sekali per halaman, dipakai bersama semua field gambar.
  let segmenter = null;
  let onProgress = null;
  function loadSegmenter() {
    segmenter ??= import(TRANSFORMERS).then(async ({ pipeline, env, RawImage }) => {
      env.allowLocalModels = false;
      const seg = await pipeline("background-removal", MODEL, {
        dtype: "uint8", device: "wasm", progress_callback: (p) => onProgress?.(p),
      });
      return { seg, RawImage };
    });
    segmenter.catch(() => { segmenter = null; }); // gagal (mis. offline): boleh dicoba lagi
    return segmenter;
  }

  /** Gambar (File atau URL) → canvas, sudah diputar sesuai EXIF oleh browser dan dikecilkan seperti master di server. */
  async function toCanvas(src) {
    const img = new Image();
    const url = typeof src === "string" ? src : URL.createObjectURL(src);
    try {
      img.src = url;
      await img.decode();
    } finally {
      if (typeof src !== "string") URL.revokeObjectURL(url);
    }
    const w = img.naturalWidth, h = img.naturalHeight;
    let scale = Math.min(1, MAX_SIDE / Math.max(w, h));
    if (Math.min(w, h) * scale < MIN_SHORT_SIDE) scale = Math.min(1, MIN_SHORT_SIDE / Math.min(w, h));
    const canvas = document.createElement("canvas");
    canvas.width = Math.round(w * scale);
    canvas.height = Math.round(h * scale);
    canvas.getContext("2d").drawImage(img, 0, 0, canvas.width, canvas.height);
    return canvas;
  }

  /** Canvas → WebP (transparansi tetap); browser tanpa encoder WebP (Safari) → PNG. */
  const encode = (canvas) => new Promise((resolve, reject) => {
    canvas.toBlob((webp) => {
      if (webp?.type === "image/webp") return resolve(webp);
      canvas.toBlob((png) => (png ? resolve(png) : reject(new Error("gambar tidak bisa disimpan"))), "image/png");
    }, "image/webp", 0.92);
  });

  function setup(root) {
    const ratio = Number(root.dataset.ratio);
    const master = root.dataset.master || null;
    const $ = (sel) => root.querySelector(sel);
    const input = $("input[type=file]");
    const focusX = $("[data-focus-x]"), focusY = $("[data-focus-y]");
    const editor = $("[data-editor]"), stage = $("[data-stage]"), preview = $("[data-preview]");
    const frame = $("[data-frame]"), dot = $("[data-dot]");
    const removeBg = $("[data-remove-bg]"), status = $("[data-status]");
    const currentImg = $("[data-current] img"), removeCurrent = $("[data-remove-current]");
    const submits = root.closest("form")?.querySelectorAll("[type=submit]") ?? [];
    const maxBytes = Number(input.dataset.maxBytes) || Infinity;

    const parse = (v) => (v !== "" && Number.isFinite(Number(v)) ? clamp01(Number(v)) : 0.5);
    const saved = { x: parse(focusX.value), y: parse(focusY.value) };
    let focus = { ...saved };
    let original = null; // file pilihan admin, sebelum hapus latar
    let objectUrl = null;

    function draw() {
      const w = preview.naturalWidth, h = preview.naturalHeight;
      if (!w || !h) return;
      const r = cropRect(w, h, ratio, focus.x, focus.y);
      Object.assign(frame.style, {
        left: `${(100 * r.x) / w}%`, top: `${(100 * r.y) / h}%`, width: `${(100 * r.cw) / w}%`, height: `${(100 * r.ch) / h}%`,
      });
      Object.assign(dot.style, { left: `${focus.x * 100}%`, top: `${focus.y * 100}%` });
      stage.setAttribute("aria-label",
        `Titik fokus ${Math.round(focus.x * 100)}% dari kiri, ${Math.round(focus.y * 100)}% dari atas. Tombol panah untuk memindah.`);
    }

    function setFocus(x, y) {
      focus = { x: clamp01(x), y: clamp01(y) };
      focusX.value = fmt(focus.x);
      focusY.value = fmt(focus.y);
      draw();
    }

    /** Tampilkan editor dengan gambar src, atau sembunyikan (src null). */
    function show(src) {
      editor.hidden = !src;
      if (currentImg) currentImg.hidden = !!src;
      if (src && preview.getAttribute("src") !== src) preview.src = src;
      else if (src) draw();
    }

    function showBlob(blob) {
      if (objectUrl) URL.revokeObjectURL(objectUrl);
      objectUrl = URL.createObjectURL(blob);
      show(objectUrl);
    }

    /** Tanpa file baru: editor untuk gambar tersimpan (jika ada master dan tidak dicentang "hapus"). */
    function showSaved() {
      setFocus(saved.x, saved.y);
      show(master && !removeCurrent?.checked ? master : null);
    }

    function setInputFile(file) {
      if (!file) { input.value = ""; return; }
      const dt = new DataTransfer();
      dt.items.add(file);
      input.files = dt.files;
    }

    function setBusy(busy) {
      removeBg.disabled = busy;
      input.disabled = busy;
      for (const b of submits) b.disabled = busy;
    }

    /** Kembali ke gambar asli (file pilihan admin, atau gambar tersimpan). */
    function restore() {
      setInputFile(original);
      if (original) showBlob(original); else showSaved();
    }

    preview.addEventListener("load", draw);
    window.addEventListener("resize", draw);

    // Klik atau geser (mouse, sentuh, pena) di pratinjau.
    let dragging = false;
    const pointTo = (e) => {
      const b = preview.getBoundingClientRect();
      setFocus((e.clientX - b.left) / b.width, (e.clientY - b.top) / b.height);
    };
    stage.addEventListener("pointerdown", (e) => { dragging = true; stage.setPointerCapture(e.pointerId); pointTo(e); });
    stage.addEventListener("pointermove", (e) => { if (dragging) pointTo(e); });
    stage.addEventListener("pointerup", () => { dragging = false; });
    stage.addEventListener("pointercancel", () => { dragging = false; });
    stage.addEventListener("keydown", (e) => {
      const step = e.shiftKey ? 0.1 : 0.02;
      const d = { ArrowLeft: [-step, 0], ArrowRight: [step, 0], ArrowUp: [0, -step], ArrowDown: [0, step] }[e.key];
      if (!d) return;
      e.preventDefault();
      setFocus(focus.x + d[0], focus.y + d[1]);
    });

    input.addEventListener("change", () => {
      const file = input.files?.[0] ?? null;
      // File terlalu besar dikosongkan oleh admin.js (pesan di [data-file-error]); di sini dianggap tidak ada.
      original = file && file.size <= maxBytes ? file : null;
      removeBg.checked = false;
      status.textContent = "";
      if (original) { setFocus(0.5, 0.5); showBlob(original); } else showSaved();
    });

    removeCurrent?.addEventListener("change", () => { if (!original) showSaved(); });

    removeBg.addEventListener("change", async () => {
      if (!removeBg.checked) {
        restore();
        status.textContent = "Memakai gambar asli.";
        return;
      }
      const source = original ?? (removeCurrent?.checked ? null : master);
      if (!source) {
        removeBg.checked = false;
        return;
      }

      setBusy(true);
      try {
        status.textContent = "Menyiapkan gambar…";
        const canvas = await toCanvas(source);
        onProgress = (p) => {
          // File model (~44 MB) yang menentukan lamanya; file konfigurasi kecil tidak perlu dilaporkan.
          if (p.status === "progress" && p.total > 1_000_000) {
            status.textContent = `Mengunduh model hapus latar… ${Math.round(p.progress)}% dari ${mb(p.total)} MB (sekali saja).`;
          }
        };
        status.textContent = "Memuat model hapus latar…";
        const { seg, RawImage } = await loadSegmenter();
        status.textContent = "Menghapus latar… (±5–10 detik; halaman bisa tersendat sebentar)";
        // Model berjalan di thread utama: beri browser satu frame untuk menampilkan status di atas lebih dulu.
        await new Promise((r) => requestAnimationFrame(() => setTimeout(r, 0)));
        const t0 = performance.now();
        const out = await seg(RawImage.fromCanvas(canvas));
        // toCanvas() memberi OffscreenCanvas (tanpa toBlob); salin ke canvas biasa.
        const off = (Array.isArray(out) ? out[0] : out).toCanvas();
        const result = document.createElement("canvas");
        result.width = off.width;
        result.height = off.height;
        result.getContext("2d").drawImage(off, 0, 0);
        const blob = await encode(result);
        if (blob.size > maxBytes) throw new Error(`hasilnya ${mb(blob.size)} MB, melebihi batas upload`);

        const stem = (original?.name ?? "gambar").replace(/\.[^.]+$/, "");
        const file = new File([blob], `${stem}-tanpa-latar.${blob.type === "image/webp" ? "webp" : "png"}`, { type: blob.type });
        setInputFile(file);
        showBlob(file);
        const secs = ((performance.now() - t0) / 1000).toFixed(1).replace(".", ",");
        status.textContent = `Latar dihapus (${secs} detik). Periksa hasilnya di atas; hapus centang untuk memakai gambar asli. Belum tersimpan sampai form disimpan.`;
      } catch (err) {
        removeBg.checked = false;
        restore();
        status.textContent = `Gagal menghapus latar (${err?.message ?? err}). Gambar asli tetap dipakai.`;
      } finally {
        onProgress = null;
        setBusy(false);
      }
    });

    showSaved();
  }

  for (const root of document.querySelectorAll("[data-image-editor]")) setup(root);
})();
