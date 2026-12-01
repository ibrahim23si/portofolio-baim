/*
 * Bantuan kecil untuk form admin. Semua form tetap berfungsi tanpa JS; ini hanya menambah kenyamanan:
 * - baris link: tombol ↑/↓ dan "+ Tambah link" (urutan baris di DOM = urutan yang disimpan, lewat Links.Index);
 * - input file [data-max-bytes]: peringatan langsung jika file terlalu besar, sebelum diupload.
 */
(() => {
  for (const el of document.querySelectorAll(".js-only")) el.hidden = false;

  const rows = document.getElementById("link-rows");
  const template = document.getElementById("link-row-template");
  let added = 0;

  document.addEventListener("click", (e) => {
    const target = e.target instanceof Element ? e.target : null;
    const move = target?.closest("[data-move]");
    if (move && rows) {
      const row = move.closest(".link-row");
      const sibling = move.dataset.move === "up" ? row?.previousElementSibling : row?.nextElementSibling;
      if (row && sibling) {
        if (move.dataset.move === "up") sibling.before(row); else sibling.after(row);
        move.focus();
      }
      return;
    }
    if (target?.closest("[data-add-link]") && rows && template) {
      const html = template.innerHTML.replaceAll("__i__", `n${Date.now()}${added++}`);
      rows.insertAdjacentHTML("beforeend", html);
      rows.lastElementChild?.querySelector("input:not([type=hidden])")?.focus();
    }
  });

  document.addEventListener("change", (e) => {
    const input = e.target;
    if (!(input instanceof HTMLInputElement) || input.type !== "file" || !input.dataset.maxBytes) return;
    const max = Number(input.dataset.maxBytes);
    const file = input.files?.[0];
    const msg = input.parentElement?.querySelector("[data-file-error]");
    if (file && file.size > max) {
      if (msg) msg.textContent = `File terlalu besar (${(file.size / 1048576).toFixed(1)} MB). Maksimal ${(max / 1048576).toFixed(0)} MB.`;
      input.value = "";
    } else if (msg) {
      msg.textContent = "";
    }
  });
})();
