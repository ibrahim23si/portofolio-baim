/**
 * Laci: a card-catalogue drawer, one card per project (stage data-cards, 1–12; 7 without it). The card
 * under the pointer is drawn up; the ones behind lean back, the ones in front lean forward, staggered out
 * from it. Numbers are punched on the tabs in dots. The camera scales so any drawer fits; the slider is the lift.
 */
const {
  Cam, circ, clamp, facing, fillet, fit, hull, open, poly, prism, proj, rad, ringAt, rings, rrect, run, seg,
  tdone, tset, tval, tween, disposer, mk, place, pointer, put, reflect, register, solid,
} = HL;

const W = 76, H = 50, G = 12, TW = 20, TH = 7, TABS = [4, 28, 52], TK = 1.3, NMAX = 12;
const BACK = -24, FWD = 18, FEAT_Z = 6, STAG = 45, LMAX = 34;
const X0 = -6, X1 = W + 6, Y0 = -8, WH = 18, WR = 5, WT = 2.2;
const PX0 = X0 - 3, PX1 = X1 + 3, PT = 5, PH = 32, HX = W / 2;

/** The drawer for n cards: how many, its depth, the featured card, and each card's resting lean. */
function layout(n) {
  const N = clamp(Math.round(n) || 7, 1, NMAX);
  const lean = (i) => -(6 + 12 * Math.pow(N > 1 ? i / (N - 1) : 0.5, 1.3));
  // At least three slots deep: one or two cards stand at the back of a drawer with room to grow.
  return { N, Y1: (Math.max(N, 3) - 1) * G + 8, FEAT: clamp(N - 3, 0, N - 1), lean };
}
/** The points the camera must keep in frame: the drawer, a card at full lift, the front card leaning out. */
const extremes = (Y1) => [[PX0, Y0, 0], [PX1, Y1 + PT, -8], [PX1, Y0, 0], [PX0, Y1 + PT, 0],
  [X0, Y0, H + TH + LMAX], [X1, Y0, H + TH + LMAX], [X0, Y1 + 8, H + TH]];
/** Width and height of those points on screen at scale 1. */
function span(Y1) {
  const P = proj(Cam(45, 0.5, 1)), s = extremes(Y1).map((q) => P(...q)), xs = s.map((q) => q[0]), ys = s.map((q) => q[1]);
  return [Math.max(...xs) - Math.min(...xs), Math.max(...ys) - Math.min(...ys)];
}
/** A run of points ordered left to right on screen. */
const LR = (pts) => (pts[0][0] <= pts[pts.length - 1][0] ? pts : pts.slice().reverse());

/** The drawer box, which never moves: `far` is painted before the cards, `near` after them. */
function drawer(P, front, outer, Y1) {
  const inner = rrect(X0 + WT, Y0 + WT, X1 - WT, Y1 - WT, WR - WT, 6);
  const far = [
    [poly(hull(ringAt(P, outer, 0).concat(ringAt(P, outer, WH)))), "sil"],
    [poly(ringAt(P, inner, WH)), "nf"],
    [open(ringAt(P, run(inner, (q) => !front(q)), 2)), "nf lo"],
  ];
  const iF = LR(ringAt(P, run(inner, front), WH)), oT = LR(ringAt(P, run(outer, front), WH)), oB = LR(ringAt(P, run(outer, front), 0));
  const near = [
    [poly([...iF, oT[oT.length - 1], ...oB.slice().reverse(), oT[0]]), "fo"],
    [open(iF), "nf"],
    [open([oT[0], ...oB, oT[oT.length - 1]]), "nf sil"],
  ];
  return { far, near };
}

/** What sits on the front panel's face: a label holder with its slip, a cup pull, and the rod's knob. */
function fittings(P, Y1) {
  const F = (u, v) => P(u, Y1 + PT, v), on = (ring, du = 0, dv = 0) => ring.map((q) => F(q.u + du, q.v + dv));
  const cup = (w, d, v0) => Array.from({ length: 11 }, (_, k) => F(HX + w * Math.cos(Math.PI * k / 10), v0 - d * Math.sin(Math.PI * k / 10)));
  return [
    [poly(on(rrect(HX - 15, 17, HX + 15, 27, 2.2, 4))), "nf"],
    [poly(on(rrect(HX - 12.5, 18.6, HX + 12.5, 25.4, 1, 4))), "nf lo"],
    [poly(cup(9, 5, 12.5)), "nf"],
    [open(cup(6.5, 3, 12.5)), "nf lo"],
    [poly(on(circ(1.8, 10), HX, 4.4)), "nf lo"],
  ];
}

/** Card i, back to front: its number (01 at the front), its tab's place, and its filleted outline. */
function card(i, N) {
  const n = N - i, t0 = TABS[i % 3];
  const shape = fillet(
    [[0, 0], [W, 0], [W, H], [t0 + TW, H], [t0 + TW, H + TH], [t0, H + TH], [t0, H], [0, H]],
    [1, 1, 3, 1.6, 2.4, 2.4, 1.6, 3],
  );
  return { n, t0, shape };
}

/** Card i leaning th degrees (negative leans back), lifted by `lift`: its paths, and where its punches sit. */
function pose(P, i, cd, th, lift) {
  const yb = i * G, s = Math.sin(rad(th)), c = Math.cos(rad(th));
  const w = (u, v) => P(u, yb + v * s, v * c + lift);
  const wb = (u, v) => P(u, yb + v * s - TK * c, v * c + TK * s + lift);
  const punch = [], rows = Math.ceil(cd.n / 6);
  for (let k = 0; k < cd.n; k++) {
    const row = Math.floor(k / 6), inRow = Math.min(6, cd.n - row * 6);
    punch.push(w(cd.t0 + TW / 2 + ((k % 6) - (inRow - 1) / 2) * 2.5, H + TH / 2 + (rows > 1 ? (row ? -1.4 : 1.4) : 0)));
  }
  return { back: poly(cd.shape.map((p) => wb(p[0], p[1]))), face: poly(cd.shape.map((p) => w(p[0], p[1]))), punch,
    head: seg(w(5, H - 9), w(W - 5, H - 9)), rules: [H - 15, H - 21].map((v) => seg(w(5, v), w(W - 22, v))).join("") };
}

function mount({ stage, svg, read }, value) {
  const bag = disposer();
  let lift = clamp(value, 0, LMAX);
  const { N, Y1, FEAT, lean } = layout(Number(stage.dataset.cards));

  // Scaled against the seven-card drawer (S 1.6), so a deeper drawer shrinks to fit and a shallow one grows a little.
  const [w7, h7] = span(layout(7).Y1), [wN, hN] = span(Y1);
  const C = Cam(45, 0.5, 1.6 * Math.min(w7 / wN, h7 / hN, 1.15));
  fit(C, extremes(Y1), 200, 166);
  const P = proj(C), front = facing(C);
  const outer = rrect(X0, Y0, X1, Y1, WR, 6), box = drawer(P, front, outer, Y1);

  const g = mk("g", {}, svg);
  reflect(svg, g, P, front, rrect(PX0, Y0, PX1, Y1 + PT, WR, 6), 0, 14);
  for (const [d, cls] of box.far) mk("path", { d, class: cls }, g);

  const cards = [];
  for (let i = 0; i < N; i++) {
    const cd = card(i, N), grp = mk("g", {}, g);
    cd.back = mk("path", { class: "lo" }, grp); cd.face = mk("path", { class: "sil" }, grp);
    cd.head = mk("path", { class: "nf" }, grp); cd.rules = mk("path", { class: "nf lo" }, grp);
    cd.punch = [];
    for (let k = 0; k < cd.n; k++) cd.punch.push(mk("circle", { r: 0.95, class: "dot off" }, grp));
    cd.a = tween(lean(i)); cd.z = tween(i === FEAT ? FEAT_Z : 0); cd.last = "";
    cards.push(cd);
  }

  for (const [d, cls] of box.near) mk("path", { d, class: cls }, g);
  const [pr, pin] = rings(PX0, Y1, PX1, Y1 + PT, 2, 1);
  put(solid(g), prism(P, front, pr, pin, 0, PH));
  for (const [d, cls] of fittings(P, Y1)) mk("path", { d, class: cls }, g);

  // Hit test on the RESTING top edges, in (s along the drawer's depth, r across it): each card owns the stretch nearest its top.
  const top = (i) => P(HX, i * G + H * Math.sin(rad(lean(i))), H * Math.cos(rad(lean(i))));
  const o = top(0), e = P(HX, Math.max(N - 1, 1) * G, 0), b = P(HX, 0, 0), d = [e[0] - b[0], e[1] - b[1]];
  const px0 = P(0, 0, 0), px1 = P(1, 0, 0), ex = [px1[0] - px0[0], px1[1] - px0[1]];
  const det = d[0] * ex[1] - d[1] * ex[0], HALF = W / 2 + 6;
  const coord = ([x, y]) => { const qx = x - o[0], qy = y - o[1]; return [(qx * ex[1] - qy * ex[0]) / det, (d[0] * qy - d[1] * qx) / det]; };
  const at = cards.map((_, i) => coord(top(i))[0]), gap = N > 1 ? at[1] - at[0] : 1;

  /** The card whose stretch holds the point; -1 outside the drawer's cards. */
  function hit(p) {
    const [s, r] = coord(p);
    if (Math.abs(r) > HALF || s < at[0] - gap * 0.6 || s > at[N - 1] + gap * 2.2) return -1;
    let best = 0;
    at.forEach((v, i) => { if (Math.abs(v - s) < Math.abs(at[best] - s)) best = i; });
    return best;
  }

  function draw(i, th, z) {
    const cd = cards[i], key = th.toFixed(2) + "/" + z.toFixed(2);
    if (key === cd.last) return;
    cd.last = key;
    const q = pose(P, i, cd, th, z);
    cd.back.setAttribute("d", q.back); cd.face.setAttribute("d", q.face);
    cd.head.setAttribute("d", q.head); cd.rules.setAttribute("d", q.rules);
    cd.punch.forEach((el, k) => place(el, q.punch[k]));
  }

  const B = register(stage, (_dt, now) => {
    let moving = false;
    cards.forEach((cd, i) => { draw(i, tval(cd.a, now), tval(cd.z, now)); if (!tdone(cd.a, now) || !tdone(cd.z, now)) moving = true; });
    return moving;
  });
  bag.add(B.unregister);

  /** One bright place: the chosen card, or the featured one at rest. */
  function light(k) {
    cards.forEach((cd, i) => {
      cd.face.classList.toggle("hi", i === k); cd.head.classList.toggle("hi", i === k);
      cd.punch.forEach((el) => el.setAttribute("class", i === k ? "dot" : "dot off"));
    });
  }

  let act = -1;
  /** Draws card a up (-1 settles them back); the stagger spreads from the card drawn, or the one let go. */
  function setActive(a) {
    if (a === act) return;
    const now = performance.now(), from = a >= 0 ? a : act;
    act = a;
    cards.forEach((cd, i) => {
      const delay = Math.abs(i - from) * STAG;
      tset(cd.a, a < 0 ? lean(i) : i < a ? BACK : i > a ? FWD : 0, now, delay);
      tset(cd.z, a < 0 ? (i === FEAT ? FEAT_Z : 0) : i === a ? lift : 0, now, delay);
    });
    light(a < 0 ? FEAT : a);
    read.textContent = a < 0 ? "rest" : "proyek " + String(N - a).padStart(2, "0");
    B.wake();
  }

  light(FEAT); read.textContent = "rest"; B.wake();
  const pick = (p) => setActive(hit(p));
  bag.add(pointer(stage, { move: pick, down: pick, leave: () => setActive(-1) }));
  bag.add(() => svg.replaceChildren());

  return {
    set: (v) => { lift = clamp(v, 0, LMAX); if (act >= 0) { tset(cards[act].z, lift, performance.now(), 0); B.wake(); } },
    destroy: bag.dispose,
  };
}

hairline({
  name: "laci",
  means: "Laci katalog berisi kartu-kartu proyek: kartu di bawah kursor terangkat, tetangganya menyibak bergantian.",
  rules: [1, 2, 5, 10],
  range: [14, 24, 34],
  tour: [[137, 145], [202, 154], [237, 135], null],
  mount,
});
