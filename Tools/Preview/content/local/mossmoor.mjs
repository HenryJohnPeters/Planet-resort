// Mossmoor — local specialities. Mint sky, warm swamp-green water, olive moss and purple fungal glades:
// giant puffcaps, weeping willows, bulrushes and a great many frogs.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('mossmoor');
const MOSS = '#7E9A45', MOSS2 = '#93AD55', MOSSDK = '#5E7E3A', STONE = '#8C9486';
const STEM = '#EDE3C8', SPOT = '#FFF3D6', GILL = '#D6F08A', PUFF = '#C8743E', CAPRED = '#D8503E', CAPPURP = '#9B5BC4', GLOWCAP = '#A35CD0';
const SWAMP = '#7FCB98', LILY = '#5E9A48', LILY2 = '#78B356', RUSH = '#7A9A50', RUSH2 = '#8FB060', RUSHHEAD = '#7A4B2E', LOTUS = '#F6A8CC';
const FROG = '#6DBA4A', FROG2 = '#58A03C', BELLY = '#D9E89A', WISP = '#D6FFB0', WISP2 = '#9BFFD0', WISP3 = '#F2FFC8', WILLOW = '#6E9A4E', WILLOW2 = '#8DB05E';

const rad = d => d * Math.PI / 180;
/** A round thing (door, window, porthole) standing upright, centred at height yc, facing bearing a (0 = front). */
const disc = (x, yc, z, w, h, c, a = 0, o) => cyl(x, yc, z, w, 0.04, h, c, { n: 8, r: [90, a, 0], ...o });
/** A flattened spot lying on a dome or sphere cap (centre cx, cy, cz; radii rw across, rh up) at bearing a, elevation th. */
const spot = (cx, cy, cz, rw, rh, a, th, s, c = SPOT, o) => {
  const ct = Math.cos(rad(th)), st = Math.sin(rad(th)), sa = Math.sin(rad(a)), ca = Math.cos(rad(a)), h = s * 0.4;
  const k = h * 0.75;  // sink it so the faceted cap doesn't leave it hovering
  return sphere(cx + (rw * ct - k * ct) * sa, cy + rh * st - k * st, cz + (rw * ct - k * ct) * ca, s, h, s, c, { n: 5, r: [90 - th, a, 0], ...o });
};
/** A toadstool: stem plus domed cap, base at y. */
const shroom = (x, y, z, sw, sh, cw, ch, cap, o = {}) => [
  cyl(x, y, z, sw, sh, sw, STEM, { n: 5, taper: 0.2 }),
  dome(x, y + sh - 0.02, z, cw, ch, cw, cap, { n: 7, ...o })];
/** One bulrush: a leaning stem with its brown head. */
const rush = (x, y, z, h, lean) => {
  const dx = Math.sin(rad(-lean)) * h * 0.78, dy = Math.cos(rad(lean)) * h * 0.78;
  return [cyl(x, y, z, 0.045, h, 0.045, RUSH, { n: 4, r: [0, 0, lean], sway: 0.6 }),
    cyl(x + dx, y + dy, z, 0.08, h * 0.24, 0.08, RUSHHEAD, { n: 5, r: [0, 0, lean], sway: 0.6 })];
};
const puff = (x, y, z, s, g, sp = 0.3, amp = 0.08) => sphere(x, y, z, s, s * 0.8, s, '#FFFFFF', { n: 6, g, anim: 'bob', sp, amp, pv: [x, y, z] });

// ============================================================================================= facilities

// Three mushroom houses: a big red-capped one at the back, a purple one to the right, a little one at the front.
const BX = -0.35, BZ = -0.42, MX = 0.88, MZ = 0.12, SX = -1.0, SZ = 0.78;
F('mossmoor_toadstool_cottages', 'Toadstool Cottages', 'stay', 'cottage',
  'Three mushroom houses with round doors and spotty roofs. Perfectly safe to sleep in, provided nobody eats the ceiling.',
  { cost: 2400, upkeep: 62, unlock: 4, w: 3.0, d: 2.6, capacity: 12, price: 58, need: 'rest', satisfy: 100, activity: 'sleep', staff: 1, appeal: 1.5 },
  box(0, 0, 0, 2.94, 0.06, 2.54, MOSS),
  // the big cottage
  cyl(BX, 0.06, BZ, 1.0, 0.92, 1.0, 'primary', { n: 10, taper: 0.12 }),
  cyl(BX, 0.9, BZ, 1.44, 0.05, 1.44, GILL, { n: 10, e: 0.3 }),
  dome(BX, 0.93, BZ, 1.66, 0.8, 1.66, 'roof', { n: 10 }),
  spot(BX, 0.93, BZ, 0.83, 0.8, 15, 28, 0.3), spot(BX, 0.93, BZ, 0.83, 0.8, 75, 45, 0.26), spot(BX, 0.93, BZ, 0.83, 0.8, -50, 52, 0.24),
  disc(BX, 0.28, BZ + 0.45, 0.34, 0.44, 'secondary'),
  [-1, 1].map(s => disc(BX + s * 0.29, 0.62, BZ + 0.32, 0.2, 0.2, 'glass', s * 42, { n: 6, e: 0.85 })),
  cyl(BX - 0.37, 1.15, BZ - 0.2, 0.15, 0.7, 0.15, 'stone', { n: 6 }),
  puff(BX - 0.37, 1.95, BZ - 0.2, 0.2, 1),
  // the purple cottage
  cyl(MX, 0.06, MZ, 0.72, 0.62, 0.72, 'primary', { n: 10, taper: 0.12 }),
  dome(MX, 0.66, MZ, 1.12, 0.6, 1.12, CAPPURP, { n: 9 }),
  spot(MX, 0.66, MZ, 0.56, 0.6, 20, 35, 0.2), spot(MX, 0.66, MZ, 0.56, 0.6, 95, 40, 0.18),
  disc(MX, 0.24, MZ + 0.32, 0.26, 0.34, 'secondary'),
  disc(MX + 0.26, 0.46, MZ + 0.18, 0.16, 0.16, 'glass', 55, { n: 6, e: 0.85 }),
  // the little one
  cyl(SX, 0.06, SZ, 0.52, 0.44, 0.52, 'primary', { n: 10, taper: 0.1 }),
  dome(SX, 0.47, SZ, 0.88, 0.46, 0.88, 'roof', { n: 9 }),
  spot(SX, 0.47, SZ, 0.44, 0.46, 25, 35, 0.16), spot(SX, 0.47, SZ, 0.44, 0.46, 110, 40, 0.14),
  disc(SX, 0.21, SZ + 0.23, 0.2, 0.28, 'secondary'),
  // stepping stones, a mushroom lamp, a toadstool and some bulrushes
  [[-0.32, 0.3], [-0.1, 0.7], [0.18, 1.06]].map(([x, z]) => cyl(x, 0.04, z, 0.26, 0.04, 0.22, STONE, { n: 6 })),
  cyl(0.42, 0.06, 0.98, 0.06, 0.46, 0.06, STEM, { n: 5 }), dome(0.42, 0.5, 0.98, 0.24, 0.14, 0.24, GILL, { n: 7, e: 1 }),
  shroom(1.22, 0.06, 0.98, 0.08, 0.2, 0.3, 0.15, CAPRED),
  rush(-1.34, 0.06, 0.05, 0.7, 6), rush(-1.22, 0.06, -0.08, 0.56, -7),
  lvl(2, cyl(1.02, 0.06, -0.86, 0.4, 0.34, 0.4, 'primary', { n: 8 }), dome(1.02, 0.38, -0.86, 0.7, 0.38, 0.7, 'roof', { n: 8 }),
    disc(1.02, 0.22, -0.68, 0.14, 0.14, 'glass', 0, { n: 6, e: 0.85 }),
    cyl(-0.66, 0.06, 0.32, 0.06, 0.46, 0.06, STEM, { n: 5 }), dome(-0.66, 0.5, 0.32, 0.24, 0.14, 0.24, GILL, { n: 7, e: 1 })),
  lvl(3, cyl(BX, 1.66, BZ, 0.03, 0.45, 0.03, 'dark', { n: 4 }), box(BX + 0.09, 1.96, BZ, 0.16, 0.12, 0.02, 'accent', { anim: 'sway', sp: 0.8, amp: 0.05 }),
    sphere(BX + 0.55, 0.7, BZ + 0.5, 0.12, 0.16, 0.12, 'light', { n: 5, e: 1 }), sphere(BX - 0.55, 0.7, BZ + 0.5, 0.12, 0.16, 0.12, 'light', { n: 5, e: 1 })),
);

// A warm pond ringed by moss banks, a willow and a puffcap; guests lounge on the lily pads round a giant lotus.
F('mossmoor_lily_springs', 'Lily Pad Springs', 'spa', 'spa',
  'A warm green pond with lily pads big enough to lie on. The frogs were here first and have lodged a formal complaint.',
  { cost: 4800, upkeep: 120, unlock: 6, shape: 'circle', w: 3.2, capacity: 16, visit: 22, price: 22, need: 'relax', satisfy: 80, activity: 'relax', show: true, outdoor: true, staff: 1, appeal: 2.5, stand: [0.5, 1.05] },
  cyl(0, 0, 0, 3.12, 0.1, 3.12, 'stone', { n: 16 }),
  cyl(0, 0.05, 0, 2.7, 0.07, 2.7, SWAMP, { n: 16, e: 0.35 }),
  ring(4, 1.38, (x, z, a, i) => sphere(x, -0.06, z, 0.62 + (i % 2) * 0.12, 0.26 + (i % 2) * 0.06, 0.36, i % 2 ? MOSS : MOSS2, { n: 5, r: [0, a, 0] }), 120, 120),
  // lily pads to lie on, and the lotus in the middle
  ring(5, 0.86, (x, z, a, i) => cyl(x, 0.1, z, 0.74, 0.04, 0.68, i % 2 ? LILY : LILY2, { n: 9, r: [0, a * 1.7, 0] }), 18),
  cyl(0, 0.1, 0, 0.6, 0.04, 0.6, LILY2, { n: 9 }),
  ring(5, 0.07, (x, z, a) => sphere(x, 0.12, z, 0.22, 0.44, 0.11, LOTUS, { n: 5, r: [40, a, 0], e: 0.25 })),
  sphere(0, 0.13, 0, 0.16, 0.16, 0.16, '#FFE066', { n: 5, e: 0.8 }),
  // the willow (back left) and a puffcap (back right)
  beam('cyl', [-0.9, 0, -1.16], [-0.56, 1.02, -0.8], 0.16, 0.16, '#6B5A44', { n: 5, taper: 0.3 }),
  cyl(-0.52, 0.56, -0.76, 1.04, 0.54, 1.04, WILLOW, { n: 8, taper: 0.36, sway: 0.4 }),
  dome(-0.52, 1.06, -0.76, 0.86, 0.4, 0.86, WILLOW2, { n: 8, sway: 0.4 }),
  cyl(0.8, 0, -0.88, 0.16, 0.74, 0.16, STEM, { n: 6, taper: 0.2 }),
  cyl(0.8, 0.7, -0.88, 0.62, 0.03, 0.62, GILL, { n: 8, e: 0.6 }),
  dome(0.8, 0.72, -0.88, 0.74, 0.32, 0.74, PUFF, { n: 8 }),
  rush(1.18, 0, -0.32, 0.72, -6), rush(1.3, 0, 0.3, 0.5, 7), rush(-1.24, 0, 0.18, 0.62, 6),
  puff(0.42, 0.3, 0.2, 0.24, 1, 0.25, 0.1), puff(-0.4, 0.46, 0.4, 0.17, 2, 0.32, 0.1),
  // boardwalk between two mushroom lamps
  box(0, 0.1, 1.32, 0.6, 0.04, 0.5, 'wood'),
  [-1, 1].map(s => [cyl(s * 0.5, 0.1, 1.3, 0.07, 0.5, 0.07, STEM, { n: 5 }), dome(s * 0.5, 0.58, 1.3, 0.28, 0.16, 0.28, GILL, { n: 7, e: 1 })]),
  lvl(2, [[62, 1.12, 'pink'], [-70, 1.1, 'white']].map(([a, r, c]) => [
    cyl(r * Math.sin(rad(a)), 0.1, r * Math.cos(rad(a)), 0.34, 0.03, 0.34, LILY2, { n: 7 }),
    sphere(r * Math.sin(rad(a)), 0.11, r * Math.cos(rad(a)), 0.14, 0.12, 0.14, c, { n: 5, e: 0.3 })])),
  lvl(3, [[0.5, 0.62, -0.45, WISP], [-0.42, 0.7, 0.42, WISP2], [0.15, 0.82, -0.05, WISP3]].map(([x, y, z, c], i) =>
    sphere(x, y, z, 0.17, 0.17, 0.17, c, { n: 5, e: 1, anim: 'bob', sp: 0.4 + i * 0.13, amp: 0.08 }))),
);

// A giant frog with seats on its back hops up and down a bulrush in the middle of a lily-pad pond.
const Y0 = 0.56;
F('mossmoor_frog_hopper', 'Frog Hopper', 'ride', 'attractions',
  'Sit on the back of a giant frog while it hops up and down a bulrush. It has never once caught a fly, but it lives in hope.',
  { cost: 5400, upkeep: 135, unlock: 7, shape: 'circle', w: 2.6, capacity: 14, visit: 14, price: 24, need: 'fun', satisfy: 84, activity: 'ride', outdoor: true, staff: 2, appeal: 1.5 },
  cyl(0, 0, 0, 2.56, 0.06, 2.56, SWAMP, { n: 14, e: 0.25 }),
  cyl(0, 0.03, 0, 1.92, 0.07, 1.92, LILY, { n: 12 }),
  box(0.37, 0.096, -0.37, 0.14, 0.012, 0.9, SWAMP, { r: [0, 135, 0] }),
  // the bulrush tower
  cyl(0, 0.1, 0, 0.22, 1.86, 0.22, RUSH, { n: 8 }),
  sphere(0, 1.72, 0, 0.38, 0.68, 0.38, RUSHHEAD, { n: 8 }),
  cyl(0, 2.36, 0, 0.06, 0.3, 0.06, RUSH, { n: 4, taper: 0.6 }),
  box(0.05, 0.1, 0.05, 0.14, 0.9, 0.04, RUSH2, { taper: 0.8, r: [14, 50, 0], sway: 0.5 }),
  box(-0.05, 0.1, -0.05, 0.14, 0.76, 0.04, RUSH2, { taper: 0.8, r: [16, 230, 0], sway: 0.5 }),
  // the frog, seats on its back, hopping
  grp(1, [0, Y0, 0], { anim: 'bob', sp: 0.45, amp: 0.32 },
    sphere(0, Y0, 0.05, 1.3, 0.7, 1.2, FROG, { n: 10 }),
    sphere(0, Y0 + 0.02, 0.3, 0.86, 0.36, 0.62, BELLY, { n: 8 }),
    mirror(sphere(0.3, Y0 + 0.5, 0.35, 0.32, 0.3, 0.3, FROG, { n: 7 }),
      sphere(0.32, Y0 + 0.6, 0.46, 0.2, 0.2, 0.12, 'white', { n: 6 }),
      sphere(0.33, Y0 + 0.65, 0.52, 0.1, 0.1, 0.05, 'black', { n: 5 }),
      sphere(0.56, Y0 - 0.04, -0.16, 0.42, 0.36, 0.7, FROG2, { n: 7, r: [0, -15, 0] }),
      sphere(0.34, Y0 - 0.06, 0.6, 0.26, 0.1, 0.3, FROG2, { n: 6 })),
    cyl(0, Y0 + 0.6, -0.12, 0.92, 0.07, 0.82, 'secondary', { n: 10 }),
    ring(4, 0.3, (x, z) => cyl(x, Y0 + 0.64, z - 0.12, 0.24, 0.12, 0.24, 'accent', { n: 6 }), 45),
    torus(0, Y0 + 0.8, -0.12, 0.84, 0.05, 0.76, 'metal', { n: 10 })),
  // stepping stones over the pond, a toadstool and two flowering pads
  [[0.06, 1.05], [-0.1, 1.2]].map(([x, z]) => cyl(x, 0, z, 0.22, 0.08, 0.18, STONE, { n: 6 })),
  [[60, 1.12, 'pink'], [250, 1.12, 'white']].map(([a, r, c]) => [
    cyl(r * Math.sin(rad(a)), 0.03, r * Math.cos(rad(a)), 0.3, 0.03, 0.3, LILY2, { n: 6 }),
    sphere(r * Math.sin(rad(a)), 0.05, r * Math.cos(rad(a)), 0.12, 0.1, 0.12, c, { n: 5 })]),
  shroom(-0.62, 0.1, -0.5, 0.08, 0.22, 0.3, 0.16, CAPRED),
  lvl(2, ring(6, 0.88, (x, z) => sphere(x, 0.1, z, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }), 30)),
  lvl(3, [-1, 1].map(s => [cyl(s * 0.6, 0.1, 0.62, 0.06, 0.46, 0.06, STEM, { n: 5 }), dome(s * 0.6, 0.54, 0.62, 0.24, 0.14, 0.24, GILL, { n: 7, e: 1 })]),
    sphere(0, 2.04, 0.17, 0.16, 0.12, 0.16, FROG, { n: 6, anim: 'bob', sp: 0.9, amp: 0.03 })),
);

// A cosy tavern in the stem of one enormous purple mushroom whose cap and gills glow after dark.
const TZ = -0.06;
F('mossmoor_mushroom_tavern', 'The Glowing Mushroom', 'food', 'restaurant',
  'A tavern in the stem of one enormous mushroom that glows after dark. The soup of the day is mushroom. So is the pudding.',
  { cost: 10000, upkeep: 250, unlock: 10, shape: 'circle', w: 3.2, capacity: 22, visit: 20, price: 32, need: 'food', satisfy: 88, activity: 'eat', staff: 2, appeal: 2.5 },
  cyl(0, 0, 0, 3.12, 0.08, 3.12, 'stone', { n: 16 }),
  cyl(0, 0.08, TZ, 1.4, 1.5, 1.4, 'primary', { n: 10, taper: 0.12 }),
  cyl(0, 1.5, TZ, 2.62, 0.07, 2.62, GILL, { n: 14, e: 0.9 }),
  dome(0, 1.54, TZ, 2.9, 1.0, 2.9, GLOWCAP, { n: 14, e: 0.35 }),
  [[15, 32, 0.4], [70, 50, 0.34], [-45, 44, 0.34], [125, 30, 0.32], [-110, 30, 0.3]].map(([a, th, s]) =>
    spot(0, 1.54, TZ, 1.45, 1.0, a, th, s, '#E8FFB0', { e: 1 })),
  cyl(0.55, 2.0, TZ - 0.45, 0.2, 0.75, 0.2, 'stone', { n: 6 }), puff(0.55, 2.85, TZ - 0.45, 0.22, 1),
  disc(0, 0.38, TZ + 0.62, 0.42, 0.6, 'secondary', 0, { n: 10 }),
  [-1, 1].map(s => disc(s * 0.47, 0.72, TZ + 0.4, 0.26, 0.3, 'glass', s * 50, { n: 8, e: 0.85 })),
  [-1, 1].map(s => disc(s * 0.26, 1.2, TZ + 0.53, 0.22, 0.24, 'glass', s * 25, { n: 8, e: 0.85 })),
  box(0, 0.8, TZ + 0.62, 0.5, 0.16, 0.05, 'accent', { e: 0.5 }),
  // little mushrooms under the big one
  shroom(-1.12, 0.08, 0.42, 0.12, 0.34, 0.5, 0.24, CAPRED, { e: 0.2 }),
  shroom(1.15, 0.08, 0.3, 0.1, 0.26, 0.4, 0.2, CAPPURP, { e: 0.3 }),
  shroom(-0.82, 0.08, -1.0, 0.12, 0.4, 0.46, 0.22, CAPPURP, { e: 0.3 }),
  // mushroom tables and stools out front
  [-1, 1].map(s => [
    cyl(s * 0.72, 0.08, 1.0, 0.1, 0.3, 0.1, STEM, { n: 5 }), cyl(s * 0.72, 0.38, 1.0, 0.52, 0.06, 0.52, 'roof', { n: 8 }),
    cyl(s * 0.72 - 0.3, 0.08, 1.0, 0.16, 0.18, 0.16, 'wood', { n: 6 }), cyl(s * 0.72 + 0.3, 0.08, 1.0, 0.16, 0.18, 0.16, 'wood', { n: 6 })]),
  torus(0, 1.5, TZ, 2.92, 0.08, 2.92, GILL, { n: 14, e: 1 }),
  [-1, 1].map(s => lamp(s * 0.22, 0.08, 1.32, 0.52)),
  lvl(2, cyl(1.12, 0.08, -0.72, 0.1, 0.3, 0.1, STEM, { n: 5 }), cyl(1.12, 0.38, -0.72, 0.48, 0.06, 0.48, 'roof', { n: 8 }),
    cyl(1.1, 0.08, -0.32, 0.16, 0.18, 0.16, 'wood', { n: 6 })),
  lvl(3, ring(5, 1.42, (x, z) => dome(x, 0.06, z, 0.16, 0.12, 0.16, GILL, { n: 5, e: 1 }), 150, 60)),
);

// ============================================================================================= decorations

D('mossmoor_giant_puffcap', 'Giant Puffcap', 'nature', 'nature',
  "Mossmoor's pride: a mushroom taller than the guests, with a frilly skirt and gills that glow at night. Do not lick it. People do.",
  { cost: 150, unlock: 4, shape: 'circle', w: 1.0, appeal: 2.2 },
  sphere(0, -0.07, 0, 0.74, 0.2, 0.68, MOSS, { n: 5 }),
  cyl(0, 0, 0, 0.22, 0.98, 0.22, STEM, { n: 7, taper: 0.25, r: [0, 0, 3] }),
  cyl(-0.01, 0.58, 0, 0.38, 0.12, 0.38, STEM, { n: 7, taper: 0.5 }),
  cyl(-0.03, 0.92, 0, 0.82, 0.04, 0.82, GILL, { n: 9, e: 0.6 }),
  dome(-0.03, 0.94, 0, 0.92, 0.44, 0.92, PUFF, { n: 9 }),
  spot(-0.03, 0.94, 0, 0.46, 0.44, 20, 35, 0.16, SPOT, { e: 0.5 }), spot(-0.03, 0.94, 0, 0.46, 0.44, 100, 45, 0.13, SPOT, { e: 0.5 }), spot(-0.03, 0.94, 0, 0.46, 0.44, -60, 50, 0.12, SPOT, { e: 0.5 }),
  cyl(0.28, 0, 0.22, 0.08, 0.26, 0.08, STEM, { n: 5, taper: 0.2 }), dome(0.28, 0.24, 0.22, 0.26, 0.14, 0.26, '#D98A4E', { n: 6 }),
  box(-0.2, 0, 0.18, 0.1, 0.4, 0.03, WILLOW, { taper: 0.85, r: [24, -30, 0], sway: 0.6 }),
  box(0.18, 0, -0.2, 0.1, 0.36, 0.03, WILLOW2, { taper: 0.85, r: [24, 150, 0], sway: 0.6 }));

D('mossmoor_fairy_ring', 'Fairy Ring', 'deco', 'auto_awesome',
  'A ring of toadstools round a mossy stone. Step inside and you may lose a hundred years, or at least the afternoon.',
  { cost: 130, unlock: 4, shape: 'circle', w: 1.0, appeal: 2 },
  cyl(0, 0, 0, 0.96, 0.03, 0.96, MOSSDK, { n: 10 }),
  cyl(0, -0.02, 0, 0.26, 0.42, 0.22, STONE, { n: 5, taper: 0.35, r: [0, 0, 5] }),
  sphere(0.01, 0.26, 0, 0.22, 0.12, 0.2, MOSS2, { n: 5 }),
  ring(3, 0.36, (x, z, a, i) => shroom(x, 0, z, 0.06, 0.16 + (i % 2) * 0.06, 0.2 + (i % 2) * 0.06, 0.11, i % 2 ? CAPPURP : CAPRED, { e: 0.4 }), 0),
  ring(3, 0.37, (x, z, a, i) => sphere(x, -0.02, z, 0.13 + i * 0.02, 0.11, 0.13 + i * 0.02, i === 1 ? '#F2E6D0' : SPOT, { n: 5, e: 0.3 }), 60));

D('mossmoor_frog_fountain', 'Frog Fountain', 'deco', 'water_drop',
  'A stone frog on a mossy basin, spitting water with impressive range and no remorse whatsoever.',
  { cost: 340, unlock: 5, shape: 'circle', w: 1.0, appeal: 3 },
  cyl(0, 0, 0, 0.96, 0.17, 0.96, '#7F8C76', { n: 8 }),
  cyl(0, 0.12, 0, 0.8, 0.06, 0.8, SWAMP, { n: 8, e: 0.3 }),
  sphere(0, 0.06, -0.18, 0.5, 0.26, 0.42, MOSS, { n: 4, r: [0, 45, 0] }),
  sphere(0, 0.25, -0.17, 0.44, 0.3, 0.4, FROG, { n: 8 }),
  mirror(sphere(0.11, 0.43, -0.07, 0.14, 0.14, 0.14, '#F4F1C8', { n: 5 }), sphere(0.12, 0.48, -0.01, 0.065, 0.065, 0.04, 'black', { n: 4 }),
    sphere(0.19, 0.21, -0.23, 0.13, 0.15, 0.28, FROG2, { n: 4 })),
  beam('cyl', [0, 0.34, 0.02], [0, 0.17, 0.33], 0.06, 0.06, '#DFF6FF', { n: 4, e: 0.5, anim: 'pulse', sp: 1.2, amp: 0.15 }),
  dome(0, 0.16, 0.33, 0.2, 0.07, 0.2, '#F4FBFF', { n: 5, e: 0.5, anim: 'pulse', sp: 1.4, amp: 0.3 }));

D('mossmoor_wisp_lanterns', "Will-o'-Wisps", 'deco', 'flare',
  'Three little lights that bob over the reeds and lead nobody anywhere. Mossmoor insists they are only being friendly.',
  { cost: 260, unlock: 6, shape: 'circle', w: 0.8, appeal: 2.6 },
  cyl(0, 0, 0, 0.74, 0.04, 0.7, '#5FA884', { n: 8, e: 0.25 }),
  sphere(-0.06, -0.06, -0.06, 0.4, 0.18, 0.36, MOSS, { n: 5 }),
  rush(-0.1, 0, -0.05, 0.62, 5), rush(0.08, 0, -0.1, 0.5, -7),
  cyl(-0.02, 0, 0.06, 0.04, 0.44, 0.04, RUSH, { n: 4, r: [8, 0, -4], sway: 0.6 }),
  box(0, 0, 0, 0.08, 0.42, 0.03, RUSH2, { taper: 0.85, r: [18, 40, 0], sway: 0.7 }),
  sphere(-0.2, 0.7, 0.1, 0.2, 0.2, 0.2, WISP, { n: 6, e: 1, anim: 'bob', sp: 0.45, amp: 0.06 }),
  sphere(0.18, 0.84, -0.02, 0.17, 0.17, 0.17, WISP2, { n: 6, e: 1, anim: 'bob', sp: 0.6, amp: 0.07 }),
  sphere(0.02, 1.0, 0.16, 0.14, 0.14, 0.14, WISP3, { n: 6, e: 1, anim: 'bob', sp: 0.35, amp: 0.05 }));

export default list;
