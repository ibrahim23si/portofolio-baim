// Peta lokasi (Leaflet + tile OpenStreetMap).
// - Situs: tombol [data-show-map] di "Kontak". Leaflet dan tile baru dimuat setelah diklik, jadi sebelum itu
//   tidak ada request ke penyedia peta. Lokasi tampil sebagai area (lingkaran), bukan titik tepat.
// - Admin: [data-location-picker] di /admin/profil. Klik peta atau geser penanda → input tersembunyi
//   Input.Latitude/Longitude (dibulatkan 2 desimal, sama dengan server). Tombol "Cari di peta" memakai Nominatim.
(() => {
  const LEAFLET = "/lib/leaflet/";
  const TILES = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";
  const ATTRIBUTION = '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>';
  const DECIMALS = 2;
  const AREA_RADIUS_M = 2000;

  const accent = () =>
    getComputedStyle(document.documentElement).getPropertyValue("--color-accent").trim() || "#e5484d";

  const parse = (v) => {
    const n = Number.parseFloat(v);
    return Number.isFinite(n) ? n : null;
  };

  let loading = null;
  function loadLeaflet() {
    if (window.L) return Promise.resolve(window.L);
    loading ??= new Promise((resolve, reject) => {
      const css = document.createElement("link");
      css.rel = "stylesheet";
      css.href = LEAFLET + "leaflet.css";
      document.head.append(css);
      const js = document.createElement("script");
      js.src = LEAFLET + "leaflet.js";
      js.onload = () => resolve(window.L);
      js.onerror = () => { loading = null; reject(new Error("Leaflet gagal dimuat")); };
      document.head.append(js);
    });
    return loading;
  }

  const tiles = (L) => L.tileLayer(TILES, { maxZoom: 19, attribution: ATTRIBUTION });

  // --- Situs: tombol "Lihat peta" ---
  document.querySelectorAll("[data-show-map]").forEach((button) => {
    const box = document.getElementById(button.getAttribute("aria-controls"));
    const lat = parse(button.dataset.lat);
    const lng = parse(button.dataset.lng);
    if (!box || lat === null || lng === null) return;
    let map = null;

    button.addEventListener("click", async () => {
      const open = box.hidden;
      box.hidden = !open;
      button.setAttribute("aria-expanded", String(open));
      button.textContent = open ? "Sembunyikan peta" : "Lihat peta";
      if (!open) return;
      if (map) { map.invalidateSize(); return; }
      try {
        button.disabled = true;
        const L = await loadLeaflet();
        // Zoom dibatasi di tingkat kota: tidak bisa diperbesar sampai jalan.
        map = L.map(box, { center: [lat, lng], zoom: 11, minZoom: 3, maxZoom: 13, scrollWheelZoom: false });
        tiles(L).addTo(map);
        L.circle([lat, lng], { radius: AREA_RADIUS_M, color: accent(), weight: 2, fillOpacity: 0.15 }).addTo(map);
      } catch {
        box.textContent = "Peta gagal dimuat. Coba lagi nanti.";
        box.classList.add("p-4", "text-sm", "text-muted");
      } finally {
        button.disabled = false;
      }
    });
  });

  // --- Admin: pemilih titik ---
  const picker = document.querySelector("[data-location-picker]");
  if (picker && window.L) {
    const L = window.L;
    const form = picker.closest("form");
    const latInput = form.querySelector("[data-map-lat]");
    const lngInput = form.querySelector("[data-map-lng]");
    const query = form.querySelector("[data-map-query]");
    const search = form.querySelector("[data-map-search]");
    const status = form.querySelector("[data-map-status]");
    const lat = parse(picker.dataset.lat);
    const lng = parse(picker.dataset.lng);
    const has = lat !== null && lng !== null;

    picker.replaceChildren();
    const map = L.map(picker, { center: has ? [lat, lng] : [-2.5, 118], zoom: has ? 11 : 4 });
    tiles(L).addTo(map);
    let marker = null;

    const place = (latlng, zoom) => {
      const p = L.latLng(+latlng.lat.toFixed(DECIMALS), +L.Util.wrapNum(latlng.lng, [-180, 180], true).toFixed(DECIMALS));
      if (!marker) {
        marker = L.marker(p, { draggable: true, keyboard: true, title: "Titik lokasi" }).addTo(map);
        marker.on("dragend", () => place(marker.getLatLng()));
      } else {
        marker.setLatLng(p);
      }
      latInput.value = String(p.lat);
      lngInput.value = String(p.lng);
      if (zoom) map.setView(p, zoom);
    };

    if (has) place({ lat, lng });
    map.on("click", (e) => place(e.latlng));

    if (search && query && status) {
      search.hidden = false;
      search.addEventListener("click", async () => {
        const q = query.value.trim();
        if (!q) { status.textContent = "Isi kota dulu."; return; }
        search.disabled = true;
        status.textContent = "Mencari…";
        try {
          const url = "https://nominatim.openstreetmap.org/search?format=json&limit=1&accept-language=id&q=" + encodeURIComponent(q);
          const res = await fetch(url, { headers: { Accept: "application/json" } });
          const [hit] = res.ok ? await res.json() : [];
          if (hit) {
            place({ lat: +hit.lat, lng: +hit.lon }, 11);
            status.textContent = "Ditemukan: " + hit.display_name + ". Geser penanda jika kurang pas.";
          } else {
            status.textContent = "Tidak ditemukan. Klik langsung di peta.";
          }
        } catch {
          status.textContent = "Pencarian gagal. Klik langsung di peta.";
        } finally {
          search.disabled = false;
        }
      });
    }
  }
})();
