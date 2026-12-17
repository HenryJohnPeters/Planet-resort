// Tiny authoring kit for Planet Resort's procedural models. Every helper returns PartDef objects exactly as
// Assets/PlanetResort/Core/Data/Defs.cs describes them: p = centre of the part's BASE, sc = full size,
// r = Euler degrees (Unity order), front of a building = +Z.
const r3 = v => Math.round(v * 1000) / 1000;

function part(s, x, y, z, w, h, d, c, o) {
  const q = { s, p: [r3(x), r3(y), r3(z)], sc: [r3(w), r3(h), r3(d)], c };
  if (o) for (const k of Object.keys(o)) if (o[k] !== undefined) q[k] = o[k];
  return q;
}
export const box = (x, y, z, w, h, d, c, o) => part('box', x, y, z, w, h, d, c, o);
export const cyl = (x, y, z, w, h, d, c, o) => part('cyl', x, y, z, w, h, d, c, o);
export const cone = (x, y, z, w, h, d, c, o) => part('cone', x, y, z, w, h, d, c, o);
export const sphere = (x, y, z, w, h, d, c, o) => part('sphere', x, y, z, w, h, d, c, o);
export const dome = (x, y, z, w, h, d, c, o) => part('dome', x, y, z, w, h, d, c, o);
export const torus = (x, y, z, w, h, d, c, o) => part('torus', x, y, z, w, h, d, c, o);
export const roof = (x, y, z, w, h, d, c, o) => part('roof', x, y, z, w, h, d, c, o);
export const pyr = (x, y, z, w, h, d, c, o) => part('pyramid', x, y, z, w, h, d, c, o);

/**
 * A part stretched from point a to point b ([x, y, z] each): its base sits at a and its height runs to b, so
 * slides, struts, limbs and chutes need no hand-worked angles. w and d are the cross-section; for a box the d side
 * faces "up" off a sloping run (a chute's floor), the w side stays level.
 */
export function beam(shape, a, b, w, d, c, o) {
  const dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2];
  const len = Math.hypot(dx, dy, dz);
  const rx = Math.acos(Math.max(-1, Math.min(1, dy / len))) * 180 / Math.PI;
  const ry = Math.atan2(dx, dz) * 180 / Math.PI;
  return part(shape, a[0], a[1], a[2], w, len, d, c, { r: [r3(rx), r3(ry), 0], ...o });
}

/** n items on a circle; angle 0 is the front (+Z), increasing toward +X. f(x, z, angleDeg, i) → part(s). */
export function ring(n, radius, f, startDeg = 0, sweepDeg = 360) {
  const out = [];
  for (let i = 0; i < n; i++) {
    const a = startDeg + (sweepDeg === 360 ? i * 360 / n : (n === 1 ? 0 : i * sweepDeg / (n - 1)));
    const rad = a * Math.PI / 180;
    out.push(f(radius * Math.sin(rad), radius * Math.cos(rad), a, i));
  }
  return out.flat();
}
/** Marks parts as appearing from an upgrade level. */
export const lvl = (n, ...parts) => parts.flat(Infinity).map(p => ({ ...p, lvl: n }));
/** Puts parts in one animation group rotating/bobbing about pv. */
export const grp = (g, pv, anim, ...parts) => parts.flat(Infinity).map((p, i) => ({ ...p, g, pv: pv.map(r3), ...(i === 0 ? anim : {}) }));
export const flat = (...parts) => parts.flat(Infinity);
/** Mirrors parts across the YZ plane (x → -x), returning originals + copies. Animated copies get their own group. */
export const mirror = (...parts) => parts.flat(Infinity).flatMap(p => [p, {
  ...p, p: [-p.p[0], p.p[1], p.p[2]],
  ...(p.r ? { r: [p.r[0], -p.r[1], -p.r[2]] } : {}),
  ...(p.pv ? { pv: [-p.pv[0], p.pv[1], p.pv[2]] } : {}),
  ...(p.g ? { g: p.g + 50 } : {}),
  ...(p.ax ? { ax: [p.ax[0], -p.ax[1], -p.ax[2]] } : {}),
}]);

/** Moves parts (and their pivots) by an offset. */
export const shift = (dx, dy, dz, ...parts) => parts.flat(Infinity).map(p => ({ ...p, p: [r3(p.p[0] + dx), r3(p.p[1] + dy), r3(p.p[2] + dz)], ...(p.pv ? { pv: [r3(p.pv[0] + dx), r3(p.pv[1] + dy), r3(p.pv[2] + dz)] } : {}) }));
/** Uniformly rescales parts about the origin (positions, sizes and pivots). */
export const scaled = (k, ...parts) => parts.flat(Infinity).map(p => ({ ...p, p: p.p.map(v => r3(v * k)), sc: p.sc.map(v => r3(v * k)), ...(p.pv ? { pv: p.pv.map(v => r3(v * k)) } : {}), ...(p.anim === 'bob' && p.amp ? { amp: r3(p.amp * k) } : {}) }));

// ---- shared motifs (kept tiny so buildings stay inside their part budgets) ----
/** Lit window on the front (+Z) face. */
export const win = (x, y, z, w = 0.24, h = 0.24, o) => box(x, y, z, w, h, 0.05, 'glass', { e: 0.85, ...o });
/** Lit window on a side (±X) face. */
export const winX = (x, y, z, w = 0.24, h = 0.24, o) => box(x, y, z, 0.05, h, w, 'glass', { e: 0.85, ...o });
export const door = (x, y, z, w = 0.3, h = 0.4, c = 'secondary') => [box(x, y, z, w + 0.1, h + 0.05, 0.04, 'trim'), box(x, y, z + 0.02, w, h, 0.04, c)];
export const lamp = (x, y, z, h = 0.62, c = 'light') => [cyl(x, y, z, 0.05, h, 0.05, 'dark', { n: 5 }), sphere(x, y + h - 0.04, z, 0.16, 0.16, 0.16, c, { e: 1, n: 6 })];
export const parasol = (x, y, z, c = 'accent', h = 0.56, d = 0.72) => [cyl(x, y, z, 0.04, h, 0.04, 'wood', { n: 5 }), cone(x, y + h - 0.08, z, d, 0.22, d, c, { n: 8 })];
export const lounger = (x, y, z, c = 'white', ry = 0) => [box(x, y, z, 0.2, 0.07, 0.44, c, { r: [0, ry, 0] })];
export const bush = (x, y, z, s = 0.3, c = 'leaf') => sphere(x, y - s * 0.12, z, s, s * 0.8, s, c, { n: 6, sway: 0.3 });
export const palm = (x, y, z, h = 0.9, s = 1) => [
  cyl(x, y, z, 0.1 * s, h, 0.1 * s, '#B98A5A', { n: 5, taper: 0.35, r: [0, 0, 5] }),
  sphere(x - h * 0.085, y + h * 0.9, z, 0.66 * s, 0.2 * s, 0.66 * s, 'leaf', { n: 7, sway: 0.6 }),
  sphere(x - h * 0.085, y + h * 0.9 + 0.1 * s, z, 0.36 * s, 0.17 * s, 0.36 * s, 'leafdark', { n: 6, sway: 0.8 }),
];

// ---- JSON output: one part per line, like the hand-written seeds ----
const num = v => (Number.isInteger(v) ? String(v) : String(r3(v)));
const val = v => Array.isArray(v) ? '[' + v.map(val).join(', ') + ']' : typeof v === 'number' ? num(v) : JSON.stringify(v);
const inline = o => '{ ' + Object.keys(o).filter(k => o[k] !== undefined).map(k => JSON.stringify(k) + ': ' + (o[k] && typeof o[k] === 'object' && !Array.isArray(o[k]) ? inline(o[k]) : val(o[k]))).join(', ') + ' }';

/** Serialises { rootKey: [defs] }; arrays of objects named in `blockKeys` are written one object per line. */
export function toJson(rootObj, blockKeys = ['parts', 'ornaments', 'vegetation']) {
  const lines = ['{'];
  const roots = Object.keys(rootObj);
  roots.forEach((rk, ri) => {
    lines.push(`  ${JSON.stringify(rk)}: [`);
    const defs = rootObj[rk];
    defs.forEach((d, di) => {
      const keys = Object.keys(d).filter(k => d[k] !== undefined);
      const simple = keys.filter(k => !blockKeys.includes(k));
      const blocks = keys.filter(k => blockKeys.includes(k) && Array.isArray(d[k]));
      // Wrap the scalar header at ~150 columns.
      const head = []; let cur = '';
      for (const k of simple) {
        const piece = `${JSON.stringify(k)}: ${val(d[k])}`;
        if (cur && cur.length + piece.length > 150) { head.push(cur); cur = ''; }
        cur += (cur ? ', ' : '') + piece;
      }
      if (cur) head.push(cur);
      lines.push('    {');
      head.forEach((h, i) => lines.push('      ' + h + (i < head.length - 1 || blocks.length ? ',' : '')));
      blocks.forEach((bk, bi) => {
        lines.push(`      ${JSON.stringify(bk)}: [`);
        d[bk].forEach((p, pi) => lines.push('        ' + inline(p) + (pi < d[bk].length - 1 ? ',' : '')));
        lines.push('      ]' + (bi < blocks.length - 1 ? ',' : ''));
      });
      lines.push('    }' + (di < defs.length - 1 ? ',' : ''));
    });
    lines.push('  ]' + (ri < roots.length - 1 ? ',' : ''));
  });
  lines.push('}');
  return lines.join('\n') + '\n';
}
