/*
 * Membuat wwwroot/og.png (1200×630) dari situs yang sedang berjalan: nama, role,
 * dan tagline dari beranda (Data/Profile.cs) + figur laci dalam pose diamnya.
 * Jalankan ulang setiap kali profil berubah:
 *
 *   dotnet run            (terminal lain, http://localhost:3000)
 *   node tools/og-image.mjs
 *
 * Butuh playwright-core; dipakai dari cache hairline-look (dipasang oleh look.mjs)
 * atau dari node_modules biasa.
 */
import { createRequire } from "module";
const require = createRequire(import.meta.url);
let playwright;
try { playwright = require("playwright-core"); }
catch { playwright = createRequire(process.env.HOME + "/Library/Caches/hairline-look/node_modules/")("playwright-core"); }
const { chromium } = playwright;
const base = process.env.SITE ?? "http://localhost:3000";
const b = await chromium.launch();
const p = await b.newPage({ viewport: { width: 1200, height: 630 }, deviceScaleFactor: 1 });
await p.goto(base + "/", { waitUntil: "networkidle" });
await p.waitForTimeout(1500);
await p.evaluate(async () => {
  const fig = document.getElementById("hero-figure");
  const svg = fig.querySelector("svg").outerHTML;
  const name = document.querySelector("h1").innerText.trim();
  const role = document.querySelector("h1 + p").innerText.trim();
  const tagline = document.querySelector("h1 + p + p").innerText.trim();
  const style = getComputedStyle(fig);
  const vars = ["--hairline-plate", "--hairline-hi", "--hairline-edge", "--hairline-mid"].map((v) => `${v}:${style.getPropertyValue(v)}`).join(";");
  document.body.className = "";
  document.body.innerHTML = `
    <div style="width:1200px;height:630px;box-sizing:border-box;padding:72px 64px 64px 80px;display:flex;align-items:center;gap:24px;background:#0b0d10;color:#e8eaed;font-family:Inter,sans-serif;border-bottom:6px solid #e5484d">
      <div style="flex:1 1 0;min-width:0">
        <div style="font-size:20px;font-weight:600;letter-spacing:.18em;text-transform:uppercase;color:#e5484d">Portofolio</div>
        <div style="margin-top:20px;font-size:76px;font-weight:700;letter-spacing:-.02em;line-height:1.02">${name.replace(/\((.*)\)/, '<span style="color:#9aa0a6">($1)</span>')}</div>
        <div style="margin-top:24px;font-size:26px;line-height:1.35;color:#e5484d">${role}</div>
        <div style="margin-top:22px;font-size:24px;line-height:1.45;color:#9aa0a6">${tagline}</div>
      </div>
      <div data-hairline="laci" data-hairline-theme="dark" style="flex:0 0 470px;width:470px;${vars}">${svg}</div>
    </div>`;
  await document.fonts.ready;
});
await p.waitForTimeout(400);
await p.screenshot({ path: "wwwroot/og.png", clip: { x: 0, y: 0, width: 1200, height: 630 } });
await b.close();
