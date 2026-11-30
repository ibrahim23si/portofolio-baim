/**
 * Laci: a card-catalogue drawer holding seven project cards. Its front panel
 * stands taller than its walls and carries a label holder, a cup pull and the
 * rod's knob. At rest the cards fan back, steeper towards the front, and one
 * featured card sits a little proud. The card under the pointer is drawn up
 * out of the drawer; the cards behind it lean back and the ones in front lean
 * forward, staggered outwards from it. Each card's number is punched on its
 * tab as a row of dots. The slider is how far the card is drawn up.
 */
const {
  Cam, circ, clamp, facing, fillet, fit, hull, open, poly, prism, proj, rad, ringAt, rings, rrect, run, seg,
  tdone, tset, tval, tween, disposer, mk, place, pointer, put, reflect, register, solid,
} = HL;

const N = 7, W = 76, H = 50, G = 12, TW = 20, TH = 7, TABS = [4, 28, 52], TK = 1.3;
const BACK = -24, FWD = 18, FEAT = 4, FEAT_Z = 6, STAG = 45, LMAX = 34;
const X0 = -6, X1 = W + 6, Y0 = -8, Y1 = (N - 1) * G + 8, WH = 18, WR = 5, WT = 2.2;
const PX0 = X0 - 3, PX1 = X1 + 3, PT = 5, PH = 32, HX = W / 2;

/** The resting lean of card i: upright at the back, steeper towards the front. */
const lean = (i) => -(6 + 12 * Math.pow(i / (N - 1), 1.3));
/** A run of points ordered left to right on screen. */
const LR = (pts) => (pts[0][0] <= pts[pts.length - 1][0] ? pts : pts.slice().reverse());

/** The drawer box, which never moves: `far` is painted before the cards, `near` after them. */
function drawer(P, front, outer) {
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
function fittings(P) {
  const F = (u, v) => P(u, Y1 + PT, v), on = (ring, du = 0, dv = 0) => ring.map((q) => F(q.u + du, q.v + dv));
  const cup = (w, d, v0) => {
    const pts = [];
    for (let k = 0; k <= 10; k++) { const t = Math.PI * k / 10; pts.push(F(HX + w * Math.cos(t), v0 - d * Math.sin(t))); }
    return pts;
  };
  return [
    [poly(on(rrect(HX - 15, 17, HX + 15, 27, 2.2, 4))), "nf"],
    [poly(on(rrect(HX - 12.5, 18.6, HX + 12.5, 25.4, 1, 4))), "nf lo"],
    [poly(cup(9, 5, 12.5)), "nf"],
    [open(cup(6.5, 3, 12.5)), "nf lo"],
    [poly(on(circ(1.8, 10), HX, 4.4)), "nf lo"],
  ];
}

/** Card i, back to front: its number (01 at the front), its tab's place, and its filleted outline. */
function card(i) {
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
  const punch = [];
  for (let k = 0; k < cd.n; k++) punch.push(w(cd.t0 + TW / 2 + (k - (cd.n - 1) / 2) * 2.5, H + TH / 2));
  return {
    back: poly(cd.shape.map((p) => wb(p[0], p[1]))),
    face: poly(cd.shape.map((p) => w(p[0], p[1]))),
    head: seg(w(5, H - 9), w(W - 5, H - 9)),
    rules: [H - 15, H - 21].map((v) => seg(w(5, v), w(W - 22, v))).join(""),
    punch,
  };
}

function mount({ stage, svg, read }, value) {
  const bag = disposer();
  let lift = clamp(value, 0, LMAX);

  // Fitted to the drawer with a card at the slider's highest lift and the front card leaning out.
  const C = Cam(45, 0.5, 1.6);
  fit(C, [[PX0, Y0, 0], [PX1, Y1 + PT, -8], [PX1, Y0, 0], [PX0, Y1 + PT, 0], [X0, Y0, H + TH + LMAX], [X1, Y0, H + TH + LMAX], [X0, Y1 + 8, H + TH]], 200, 166);
  const P = proj(C), front = facing(C);
  const outer = rrect(X0, Y0, X1, Y1, WR, 6), box = drawer(P, front, outer);

  const g = mk("g", {}, svg);
  reflect(svg, g, P, front, rrect(PX0, Y0, PX1, Y1 + PT, WR, 6), 0, 14);
  for (const [d, cls] of box.far) mk("path", { d, class: cls }, g);

  const cards = [];
  for (let i = 0; i < N; i++) {
    const cd = card(i), grp = mk("g", {}, g);
    cd.back = mk("path", { class: "lo" }, grp);
    cd.face = mk("path", { class: "sil" }, grp);
    cd.head = mk("path", { class: "nf" }, grp);
    cd.rules = mk("path", { class: "nf lo" }, grp);
    cd.punch = [];
    for (let k = 0; k < cd.n; k++) cd.punch.push(mk("circle", { r: 0.95, class: "dot off" }, grp));
    cd.a = tween(lean(i)); cd.z = tween(i === FEAT ? FEAT_Z : 0); cd.last = "";
    cards.push(cd);
  }

  for (const [d, cls] of box.near) mk("path", { d, class: cls }, g);
  const [pr, pin] = rings(PX0, Y1, PX1, Y1 + PT, 2, 1);
  put(solid(g), prism(P, front, pr, pin, 0, PH));
  for (const [d, cls] of fittings(P)) mk("path", { d, class: cls }, g);

  // Hit test on the RESTING top edges: each card owns the stretch of the line through them nearest its own top.
  const top = (i) => P(HX, i * G + H * Math.sin(rad(lean(i))), H * Math.cos(rad(lean(i))));
  const o = top(0), e = top(N - 1), d = [e[0] - o[0], e[1] - o[1]];
  const px0 = P(0, 0, 0), px1 = P(1, 0, 0), ex = [px1[0] - px0[0], px1[1] - px0[1]];
  const det = d[0] * ex[1] - d[1] * ex[0], HALF = W / 2 + 6;
  const coord = ([x, y]) => { const qx = x - o[0], qy = y - o[1]; return [(qx * ex[1] - qy * ex[0]) / det, (d[0] * qy - d[1] * qx) / det]; };
  const at = cards.map((_, i) => coord(top(i))[0]), gap = at[1] - at[0];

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
    cd.back.setAttribute("d", q.back);
    cd.face.setAttribute("d", q.face);
    cd.head.setAttribute("d", q.head);
    cd.rules.setAttribute("d", q.rules);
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

  light(FEAT);
  read.textContent = "rest";
  B.wake();
  bag.add(pointer(stage, { move: (p) => setActive(hit(p)), leave: () => setActive(-1) }));
  bag.add(() => svg.replaceChildren());

  return {
    set: (v) => {
      lift = clamp(v, 0, LMAX);
      if (act >= 0) { tset(cards[act].z, lift, performance.now(), 0); B.wake(); }
    },
    destroy: bag.dispose,
  };
}

hairline({
  name: "laci",
  means: "Laci katalog berisi tujuh kartu proyek: kartu di bawah kursor terangkat, tetangganya menyibak bergantian.",
  rules: [1, 2, 5, 10],
  range: [14, 24, 34],
  tour: [[137, 145], [202, 154], [237, 135], null],
  mount,
});
