// Scorchio — local specialities. Black sand, red rock and orange haze: basalt columns, glowing lava, jade hot
// pools, cacti and dragon trees, with a volcano on every other horizon.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('scorchio');
const BASALT = '#3B3540', BASALT2 = '#4A424F', BASALT3 = '#2E2A33', BLACKSAND = '#4E4850';
const LAVA = '#FF7A2E', LAVA2 = '#FFB03A', LAVA3 = '#FF5A1F';
const REDROCK = '#6B4A44', REDROCK2 = '#8A5A4A', DUNE = '#E0A25C', DUNE2 = '#C9703F', DIRT = '#9A5236';
const JADE = '#2BBFA0', CACTUS = '#5FAE6B', CACTUS2 = '#6CBF78';
const DTRUNK = '#8A7A6A', DLEAF = '#2F5E48', DLEAF2 = '#4C7F5E', DLEAF3 = '#3E7A58';
const STEAM = '#F4EEE6', SMOKE = '#9A8E94', SKIN = '#232026';
const r3 = v => Math.round(v * 1000) / 1000;

/** Turns parts about the vertical through (cx, cz) by yaw degrees (+Z toward +X) and moves them there. */
const place = (cx, cz, yaw, ...parts) => {
  const a = yaw * Math.PI / 180, c = Math.cos(a), s = Math.sin(a);
  const at = ([x, y, z]) => [r3(cx + x * c + z * s), r3(y), r3(cz - x * s + z * c)];
  return parts.flat(Infinity).map(p => ({ ...p, p: at(p.p), r: [p.r ? p.r[0] : 0, r3((p.r ? p.r[1] : 0) + yaw), p.r ? p.r[2] : 0], ...(p.pv ? { pv: at(p.pv) } : {}) }));
};
/** Pitches parts about the X axis through the origin (negative = nose up); parts must not carry their own yaw. */
const pitch = (deg, ...parts) => {
  const a = deg * Math.PI / 180, c = Math.cos(a), s = Math.sin(a);
  return parts.flat(Infinity).map(p => ({ ...p, p: [p.p[0], r3(p.p[1] * c - p.p[2] * s), r3(p.p[1] * s + p.p[2] * c)], r: [r3((p.r ? p.r[0] : 0) + deg), 0, p.r ? p.r[2] : 0] }));
};
/** A steam or smoke puff that bobs on its own. */
const puff = (x, y, z, s, g, c = STEAM, sp = 0.35, amp = 0.08) => sphere(x, y, z, s, s * 0.8, s, c, { n: 6, g, anim: 'bob', sp, amp, pv: [x, y, z] });
/** A hexagonal basalt column; a lit top makes it a lava vent. */
const column = (x, z, h, d, c = BASALT, top) => [
  cyl(x, 0.04, z, d, h, d, c, { n: 6 }),
  top ? cyl(x, 0.04 + h, z, d * 0.8, 0.02, d * 0.8, top, { n: 6, e: 1 }) : [],
];
/** A cactus with one arm. */
const cactus = (x, z, h, s = 1) => [
  cyl(x, 0.04, z, 0.18 * s, h, 0.18 * s, CACTUS, { n: 6 }),
  beam('cyl', [x, 0.04 + h * 0.45, z], [x + 0.2 * s, 0.04 + h * 0.75, z + 0.04], 0.12 * s, 0.12 * s, CACTUS2, { n: 5 }),
];
/** A giant lava lamp: metal base, glowing glass, cap, and two blobs that rise and sink. */
const lavaLamp = (x, z, y0, s, glass, blob, sp = 0.22) => [
  cyl(x, y0, z, 0.38 * s, 0.3 * s, 0.38 * s, 'metal', { n: 8, taper: 0.4 }),
  cyl(x, y0 + 0.3 * s, z, 0.3 * s, 0.8 * s, 0.3 * s, glass, { n: 8, taper: 0.42, e: 0.5 }),
  cyl(x, y0 + 1.1 * s, z, 0.19 * s, 0.16 * s, 0.19 * s, 'metal', { n: 8, taper: 0.4 }),
  sphere(x + 0.06 * s, y0 + 0.44 * s, z + 0.04 * s, 0.27 * s, 0.27 * s, 0.27 * s, blob, { n: 7, e: 1, anim: 'bob', sp, amp: 0.12 * s }),
  sphere(x - 0.05 * s, y0 + 0.78 * s, z + 0.04 * s, 0.21 * s, 0.21 * s, 0.21 * s, blob, { n: 6, e: 1, anim: 'bob', sp: sp * 1.4, amp: 0.08 * s }),
];

// ============================================================================================ facilities

F('scorchio_lava_lounge', 'Lava Lamp Lounge', 'night', 'nightlife', 'A hexagonal basalt club lit entirely by lava lamps the size of wardrobes. The blobs dance slower than the guests, but with more conviction.',
  { cost: 12500, upkeep: 310, unlock: 10, w: 3.2, d: 2.8, capacity: 30, visit: 22, price: 38, need: 'fun', satisfy: 92, activity: 'dance', night: true, staff: 2, appeal: 2 },
  box(0, 0, 0, 3.14, 0.05, 2.74, BASALT2),
  box(0.7, 0.05, 0.95, 1.1, 0.012, 0.06, LAVA, { e: 1, r: [0, 28, 0] }), box(-0.85, 0.05, 1.0, 0.8, 0.012, 0.06, LAVA, { e: 1, r: [0, -40, 0] }),
  // the club: one fat hexagonal basalt column with a neon band and a lit doorway
  cyl(0, 0.05, -0.5, 2.2, 1.0, 1.56, BASALT, { n: 6 }),
  cyl(0, 0.84, -0.5, 2.24, 0.07, 1.6, 'accent', { n: 6, e: 1 }),
  cyl(0, 1.05, -0.5, 2.3, 0.08, 1.64, BASALT3, { n: 6 }),
  box(0, 0.05, 0.17, 0.62, 0.6, 0.06, 'secondary'), box(0, 0.05, 0.19, 0.46, 0.5, 0.04, '#FF8A3D', { e: 1 }),
  box(0, 0.62, 0.3, 0.86, 0.08, 0.34, 'roof'),
  box(0, 0.7, 0.18, 0.9, 0.12, 0.04, 'accent', { e: 1 }),
  // basalt columns round the back
  column(-1.22, -0.95, 1.3, 0.46, BASALT3), column(-1.32, -0.4, 0.78, 0.4, BASALT2, LAVA),
  column(1.2, -1.0, 1.16, 0.44, BASALT3), column(1.34, -0.45, 0.66, 0.38, BASALT2, LAVA2), column(0.55, -1.1, 1.42, 0.4, BASALT2),
  // lava lamps: two at the door, one on the roof
  lavaLamp(-0.98, 0.7, 0.05, 1.15, '#B0204A', LAVA2, 0.2),
  lavaLamp(0.98, 0.7, 0.05, 1.15, '#6A2C9A', LAVA, 0.26),
  lavaLamp(-0.2, -0.6, 1.13, 0.85, '#C8301E', '#FFD36B', 0.24),
  // velvet rope
  mirror(cyl(0.38, 0.05, 0.86, 0.05, 0.28, 0.05, 'metal', { n: 4 })), box(0, 0.24, 0.86, 0.76, 0.04, 0.04, 'red'),
  lvl(2, column(0.62, 1.1, 0.22, 0.34, BASALT2, LAVA), column(-0.55, 1.12, 0.26, 0.34, BASALT2, LAVA2)),
  lvl(3, lavaLamp(0.55, -0.85, 1.13, 0.6, '#B0204A', '#7DF9FF', 0.3).slice(0, 4),
    torus(-0.2, 1.13, -0.6, 0.6, 0.05, 0.6, 'accent', { n: 10, e: 1, anim: 'pulse', sp: 0.9, amp: 0.1 })),
);

{
  // A dirt oval round a red dune: three buggies race (spin), a fourth leaps the dune (bob); pit hut and flags.
  const TX = -0.55, R = 1.17;
  const buggy = (c) => [
    box(0, 0.1, 0, 0.26, 0.1, 0.44, c),
    torus(0, 0.24, -0.06, 0.26, 0.04, 0.26, 'dark', { n: 6, r: [90, 0, 0] }),
    cyl(0.17, 0.09, 0.13, 0.18, 0.34, 0.18, 'dark', { n: 6, r: [0, 0, 90] }),
    cyl(0.17, 0.09, -0.14, 0.2, 0.34, 0.2, 'dark', { n: 6, r: [0, 0, 90] }),
  ];
  F('scorchio_dune_buggies', 'Dune Buggy Dash', 'ride', 'sports_motorsports', 'Round the red dunes as fast as a buggy will go, then once more over the big one. The sand gets everywhere, including places the sand has no business being.',
    { cost: 15000, upkeep: 370, unlock: 11, w: 4.4, d: 3.2, capacity: 22, visit: 16, price: 40, need: 'fun', satisfy: 96, activity: 'ride', outdoor: true, staff: 2, appeal: 2 },
    box(0, 0, 0, 4.34, 0.05, 3.14, DUNE),
    cyl(TX, 0.05, 0, 3.0, 0.03, 3.0, DIRT, { n: 20 }),
    cyl(TX, 0.05, 0, 1.66, 0.06, 1.66, DUNE, { n: 14 }),
    dome(TX - 0.1, 0.1, -0.12, 1.3, 0.46, 1.06, DUNE2, { n: 8 }),
    beam('box', [TX + 0.42, 0.1, 0.3], [TX + 0.16, 0.42, 0.06], 0.34, 0.05, 'wood'),
    grp(1, [TX, 0.08, 0], { anim: 'spin', sp: 55 },
      ring(3, R, (x, z, a, i) => place(TX + x, z, a + 90, buggy(['accent', 'secondary', 'roof'][i])), 20)),
    grp(2, [TX - 0.15, 0.82, -0.18], { anim: 'bob', sp: 0.45, amp: 0.16 },
      place(TX - 0.15, -0.18, -40, shift(0, 0.72, 0, pitch(-16, buggy('#FFD23F'))))),
    // start gantry over the track with a chequered banner
    shift(TX, 0, R, mirror(cyl(0.52, 0.08, 0, 0.07, 0.72, 0.07, 'metal', { n: 5 }))),
    box(TX, 0.72, R, 1.14, 0.18, 0.06, 'white'), box(TX - 0.2, 0.72, R + 0.02, 0.18, 0.09, 0.04, 'black'), box(TX + 0.18, 0.81, R + 0.02, 0.18, 0.09, 0.04, 'black'),
    // pit hut, tyre stack and fuel drum on the right
    box(1.62, 0.05, -0.55, 0.8, 0.52, 0.6, 'primary'), box(1.62, 0.57, -0.55, 0.92, 0.07, 0.72, 'roof'),
    box(1.62, 0.12, -0.24, 0.5, 0.3, 0.03, 'glass', { e: 0.8 }),
    [0, 1].map(i => torus(1.4, 0.05 + i * 0.1, 0.35, 0.3, 0.1, 0.3, 'black', { n: 8 })),
    cyl(1.85, 0.05, 0.22, 0.2, 0.3, 0.2, 'red', { n: 7 }),
    // flags
    [[1.15, -1.25, LAVA], [1.95, 1.2, '#FFD23F']].map(([x, z, c]) => [cyl(x, 0.05, z, 0.04, 0.9, 0.04, 'metal', { n: 4 }),
      box(x - 0.02, 0.7, z, 0.26, 0.3, 0.02, c, { taper: 0.75, r: [0, 0, 90], anim: 'sway', sp: 0.8, amp: 0.08 })]),
    cactus(1.82, -1.2, 0.5),
    lvl(2, place(1.55, 0.95, -20, box(0, 0.05, 0, 0.9, 0.14, 0.3, 'secondary'), box(0, 0.05, -0.2, 0.9, 0.28, 0.2, 'secondary'), box(0, 0.33, -0.3, 0.9, 0.04, 0.04, 'accent'))),
    lvl(3, lamp(0.95, 0.05, 1.3, 0.85), lamp(0.95, 0.05, -1.3, 0.85)),
  );
}

F('scorchio_obsidian_baths', 'Obsidian Hot Stones', 'spa', 'hot_tub', 'Black glass pools ringed with glowing rock and heated from below by the planet itself. The hot stones are free; the cold flannel costs extra.',
  { cost: 18000, upkeep: 450, unlock: 12, shape: 'circle', w: 3.4, capacity: 24, visit: 24, price: 50, need: 'relax', satisfy: 100, activity: 'relax', show: true, outdoor: true, staff: 2, appeal: 3.5,
    stand: [0, 0.3, 0.62, 0.42] },
  cyl(0, 0, 0, 3.32, 0.06, 3.32, BLACKSAND, { n: 16 }),
  // the big jade pool, rimmed with obsidian and a ring of lava glow
  cyl(0, 0.04, 0.3, 2.0, 0.07, 1.6, BASALT3, { n: 12 }),
  cyl(0, 0.04, 0.3, 1.74, 0.09, 1.34, JADE, { n: 12, e: 0.35 }),
  torus(0, 0.08, 0.3, 1.92, 0.06, 1.52, LAVA, { n: 12, e: 1 }),
  // two small fire pools either side at the back
  mirror(cyl(1.0, 0.04, -0.65, 0.8, 0.14, 0.74, BASALT2, { n: 8 }), cyl(1.0, 0.04, -0.65, 0.62, 0.16, 0.56, '#FF8A3D', { n: 8, e: 0.6 })),
  // a tight cluster of basalt columns, stepping up at the back
  [[-0.2, -0.98, 0.32], [0.2, -0.98, 0.46], [-0.4, -1.3, 0.72], [0, -1.36, 1.0], [0.4, -1.3, 0.62]].map(([x, z, h], i) =>
    column(x, z, h, 0.46, ['#5A5060', BASALT2, BASALT, '#5A5060', BASALT2][i], i === 3 || i === 0 ? LAVA : null)),
  puff(0.3, 0.3, 0.4, 0.26, 1, STEAM, 0.25, 0.1), puff(-0.4, 0.42, 0.1, 0.2, 2, STEAM, 0.3, 0.1),
  puff(-1.0, 0.36, -0.65, 0.2, 3, STEAM, 0.35, 0.1),
  // the hot stones: smooth black pebbles stacked on a glowing plinth
  cyl(1.2, 0.04, 0.75, 0.32, 0.2, 0.32, BASALT2, { n: 6 }), cyl(1.2, 0.24, 0.75, 0.28, 0.02, 0.28, LAVA, { n: 6, e: 1 }),
  sphere(1.2, 0.25, 0.75, 0.28, 0.1, 0.24, BASALT3, { n: 6 }), sphere(1.2, 0.34, 0.75, 0.2, 0.08, 0.17, BASALT, { n: 6 }), sphere(1.2, 0.41, 0.75, 0.12, 0.06, 0.11, BASALT3, { n: 5 }),
  // loungers and an emberthorn
  place(-1.25, 0.5, 70, lounger(0, 0.06, 0, 'secondary')), place(-1.0, 0.98, 55, lounger(0, 0.06, 0, 'secondary')),
  cyl(1.36, 0.04, 0.08, 0.05, 0.2, 0.05, BASALT, { n: 4 }), sphere(1.36, 0.14, 0.08, 0.34, 0.28, 0.34, '#C8452E', { n: 6, sway: 0.4 }),
  sphere(1.4, 0.32, 0.1, 0.18, 0.16, 0.18, '#FF9A3D', { n: 5, sway: 0.5, e: 0.5 }),
  lvl(2, puff(1.0, 0.36, -0.65, 0.18, 4, STEAM, 0.3, 0.1), place(-0.62, 1.22, 35, lounger(0, 0.06, 0, 'secondary')), sphere(-0.62, 0.13, 1.22, 0.14, 0.04, 0.3, 'white', { n: 4, r: [0, 35, 0] })),
  lvl(3, lamp(0.62, 0.04, 1.3, 0.55, LAVA2), lamp(-1.38, 0.04, -0.05, 0.55, LAVA2)),
);

{
  // A small volcano at the back: glowing crater that pulses, lava running down three facets, smoke puffs;
  // a deck and a fence at the front for the guests.
  const VZ = -0.65, H = 1.7, RX = 1.15, RZ = 0.95, TOP = 0.28;
  const flow = a => {
    const c = Math.cos(a * Math.PI / 180), s = Math.sin(a * Math.PI / 180);
    return beam('box', [RX * TOP * c * 0.9, 0.06 + H - 0.04, VZ + RZ * TOP * s * 0.9], [RX * 0.98 * c, 0.1, VZ + RZ * 0.98 * s], 0.12, 0.05, LAVA, { e: 1 });
  };
  F('scorchio_volcano', 'Volcano Viewpoint', 'landmark', 'volcano', 'A real, live, grumbling volcano with a viewing deck and a sturdy fence. Marshmallows are toasted at your own risk and from a very long stick.',
    { cost: 26000, upkeep: 600, unlock: 15, shape: 'circle', w: 3.8, capacity: 40, visit: 12, price: 18, need: 'fun', satisfy: 90, activity: 'watch', show: true, outdoor: true, staff: 1, appeal: 8,
      stand: [0, 1.12, 0.9, 0.4], look: [0, VZ] },
    cyl(0, 0, 0, 3.72, 0.06, 3.72, BLACKSAND, { n: 18 }),
    cyl(0, 0.06, VZ, RX * 2.3, 0.42, RZ * 2.15, REDROCK2, { n: 9, taper: 0.3 }),
    cyl(0, 0.06, VZ, RX * 2, H, RZ * 2, REDROCK, { n: 9, taper: 1 - TOP }),
    torus(0, 0.06 + H - 0.06, VZ, RX * 2 * TOP + 0.1, 0.12, RZ * 2 * TOP + 0.1, BASALT, { n: 9 }),
    cyl(0, 0.06 + H - 0.04, VZ, RX * 2 * TOP - 0.06, 0.05, RZ * 2 * TOP - 0.06, LAVA, { n: 9, e: 1, anim: 'pulse', sp: 0.8, amp: 0.12 }),
    [40, 80, 120].map(flow),
    puff(0.05, 1.95, VZ, 0.42, 1, SMOKE, 0.25, 0.14), puff(-0.15, 2.32, VZ - 0.1, 0.32, 2, '#B8AEB0', 0.3, 0.16), puff(0.12, 2.62, VZ - 0.05, 0.22, 3, '#CFC6C8', 0.35, 0.16),
    // the viewing deck and its fence
    cyl(0, 0.06, 1.08, 2.6, 0.03, 1.36, 'stone', { n: 12 }),
    [-0.9, 0, 0.9].map(x => cyl(x, 0.06, 0.52 + Math.abs(x) * 0.12, 0.06, 0.42, 0.06, 'metal', { n: 4 })),
    mirror(beam('box', [0, 0.4, 0.52], [0.92, 0.4, 0.63], 0.05, 0.05, 'accent'), beam('box', [0, 0.22, 0.52], [0.92, 0.22, 0.63], 0.04, 0.04, 'metal')),
    // coin binoculars and an information board
    cyl(0.5, 0.06, 0.62, 0.05, 0.36, 0.05, 'metal', { n: 4 }), box(0.5, 0.42, 0.62, 0.16, 0.1, 0.2, 'secondary', { r: [-15, 0, 0] }),
    cyl(-1.32, 0.06, 0.9, 0.05, 0.5, 0.05, 'wood', { n: 4 }), box(-1.32, 0.42, 0.9, 0.44, 0.3, 0.04, 'primary', { r: [-20, 30, 0] }),
    // lava rocks and a cactus
    sphere(1.25, -0.04, 0.05, 0.4, 0.3, 0.34, BASALT, { n: 5 }), box(1.25, 0.12, 0.2, 0.2, 0.03, 0.03, LAVA, { e: 1, r: [0, 20, 15] }),
    sphere(-1.3, -0.04, 0.0, 0.34, 0.26, 0.3, BASALT2, { n: 5 }),
    cactus(1.42, 0.62, 0.48),
    lvl(2, lamp(1.15, 0.06, 1.05, 0.55, LAVA2), lamp(-1.15, 0.06, 1.05, 0.55, LAVA2)),
    lvl(3, [[0.25, 2.2, 0.5], [-0.3, 2.0, 0.62], [0.05, 2.5, 0.4]].map(([x, y, sp], i) => sphere(x, y, VZ + 0.1, 0.14, 0.14, 0.14, LAVA2, { n: 5, e: 1, anim: 'bob', sp, amp: 0.3 })),
      cone(0, 0.06 + H - 0.02, VZ, 0.36, 0.5, 0.32, LAVA, { n: 7, e: 1, anim: 'pulse', sp: 1.6, amp: 0.25 })),
  );
}

// ============================================================================================ decorations

D('scorchio_dragon_tree', 'Dragon Tree', 'nature', 'park', 'A thousand-year-old umbrella with a spiky haircut. Its sap is red, which the gift shop sells as dragon blood and the gardeners call a mess.',
  { cost: 200, unlock: 10, shape: 'circle', w: 1.0, appeal: 2.6 },
  cyl(0, 0, 0, 0.28, 0.4, 0.28, DTRUNK, { n: 6, taper: 0.3 }),
  [30, 150, 270].map(a => beam('cyl', [0, 0.32, 0], [0.32 * Math.sin(a * Math.PI / 180), 0.72, 0.32 * Math.cos(a * Math.PI / 180)], 0.11, 0.11, DTRUNK, { n: 4 })),
  cyl(0, 0.7, 0, 0.78, 0.06, 0.78, '#24493A', { n: 8 }),
  dome(0, 0.74, 0, 0.76, 0.22, 0.76, DLEAF, { n: 8, sway: 0.3 }),
  pyr(0, 0.66, 0, 0.68, 0.16, 0.68, DLEAF3, { sway: 0.35 }), pyr(0, 0.66, 0, 0.68, 0.16, 0.68, DLEAF2, { r: [0, 45, 0], sway: 0.35 }),
  ring(3, 0.2, (x, z) => cone(x, 0.86, z, 0.14, 0.2, 0.14, DLEAF2, { n: 4, sway: 0.45 }), 60),
  box(0.07, 0.14, 0.11, 0.05, 0.16, 0.02, '#B01E28', { r: [0, 30, 0] }));

D('scorchio_lava_brazier', 'Lava Brazier', 'deco', 'local_fire_department', 'A basalt bowl of genuine molten rock. Gives off a lovely glow and an even lovelier warning to anyone carrying a marshmallow.',
  { cost: 260, unlock: 10, shape: 'circle', w: 0.6, appeal: 2.6 },
  cyl(0, 0, 0, 0.5, 0.06, 0.5, BASALT, { n: 6 }),
  cyl(0, 0.06, 0, 0.24, 0.32, 0.24, BASALT2, { n: 6, taper: 0.1 }),
  cyl(0, 0.64, 0, 0.56, 0.28, 0.56, BASALT, { n: 8, taper: 0.45, r: [180, 0, 0] }),
  cyl(0, 0.56, 0, 0.5, 0.06, 0.5, LAVA, { n: 8, e: 1 }),
  dome(0, 0.6, 0, 0.36, 0.08, 0.36, LAVA2, { n: 7, e: 1, anim: 'pulse', sp: 0.9, amp: 0.12 }),
  sphere(0.12, 0.6, 0.06, 0.1, 0.05, 0.08, BASALT3, { n: 4, anim: 'bob', sp: 0.3, amp: 0.012 }),
  sphere(-0.1, 0.6, -0.08, 0.08, 0.04, 0.1, BASALT3, { n: 4, anim: 'bob', sp: 0.4, amp: 0.012 }),
  cone(0, 0.62, 0, 0.18, 0.22, 0.18, LAVA2, { n: 5, e: 1, anim: 'pulse', sp: 2.0, amp: 0.25 }),
  sphere(0.05, 0.92, 0.02, 0.04, 0.04, 0.04, LAVA2, { n: 4, e: 1, anim: 'bob', sp: 0.7, amp: 0.08 }),
  sphere(-0.06, 1.02, -0.03, 0.03, 0.03, 0.03, LAVA, { n: 4, e: 1, anim: 'bob', sp: 0.55, amp: 0.1 }),
  box(0.2, 0.44, 0.06, 0.02, 0.14, 0.04, LAVA, { e: 1, r: [0, 0, -20] }));

D('scorchio_geyser', 'Steam Geyser', 'deco', 'air', 'A crusty little vent that clears its throat every few seconds. Guests set their watches by it, then their hair.',
  { cost: 750, unlock: 12, shape: 'circle', w: 0.9, appeal: 4 },
  cyl(0, 0, 0, 0.86, 0.04, 0.86, JADE, { n: 8, e: 0.3 }),
  cyl(0.06, 0, 0.04, 0.72, 0.1, 0.66, '#D9A86A', { n: 8, taper: 0.12 }),
  cyl(0, 0.06, 0, 0.56, 0.24, 0.56, '#EDE3CC', { n: 8, taper: 0.55 }),
  cyl(0, 0.28, 0, 0.28, 0.04, 0.28, '#E8C84A', { n: 8, taper: 0.2 }),
  cyl(0, 0.3, 0, 0.14, 0.02, 0.14, BASALT, { n: 6 }),
  grp(1, [0, 0.3, 0], { anim: 'pulse', sp: 0.8, amp: 0.3 }, cyl(0, 0.92, 0, 0.3, 0.62, 0.3, STEAM, { n: 6, taper: 0.72, r: [180, 0, 0] })),
  puff(0, 0.84, 0, 0.3, 0, STEAM, 0.5, 0.1), puff(0.06, 1.08, 0.02, 0.24, 0, STEAM, 0.65, 0.12), puff(-0.04, 1.3, 0, 0.18, 0, STEAM, 0.8, 0.12),
  sphere(-0.3, -0.03, 0.18, 0.2, 0.16, 0.18, BASALT, { n: 5 }), sphere(0.3, -0.03, -0.2, 0.18, 0.14, 0.16, BASALT2, { n: 5 }),
  pyr(0.16, 0.06, 0.24, 0.08, 0.14, 0.08, '#F2D23A', { r: [0, 30, -15] }));

D('scorchio_salamander', 'Fire Salamander', 'deco', 'whatshot', 'A salamander curled up on a bed of embers, which is exactly how it likes it. Its spots glow brighter when it is pleased, so mostly they glow.',
  { cost: 2200, unlock: 14, shape: 'circle', w: 1.2, appeal: 6 },
  cyl(0, 0, 0, 1.06, 0.18, 1.06, REDROCK, { n: 6 }),
  cyl(0, 0.18, 0, 0.88, 0.03, 0.88, LAVA3, { n: 6, e: 0.7 }),
  torus(0, 0.21, -0.06, 0.72, 0.17, 0.72, SKIN, { n: 8 }),
  sphere(0, 0.34, 0.27, 0.36, 0.25, 0.42, SKIN, { n: 7, r: [-18, 0, 0] }),
  cyl(-0.2, 0.51, 0.29, 0.07, 0.4, 0.07, '#FFD36B', { n: 3, e: 1, r: [0, 0, -90] }),
  beam('cone', [0.2, 0.27, 0.12], [0.44, 0.24, 0.3], 0.14, 0.12, SKIN, { n: 5 }),
  mirror(beam('cyl', [0.1, 0.38, 0.3], [0.26, 0.21, 0.44], 0.07, 0.07, SKIN, { n: 4 })),
  ring(3, 0.26, (x, z, a, i) => sphere(x, 0.34, z - 0.06, 0.16, 0.05, 0.16, i % 2 ? LAVA2 : '#FFD23F', { n: 4, e: 1, anim: 'pulse', sp: 0.6 + i * 0.15, amp: 0.15 }), 120, 240),
  sphere(0, 0.55, 0.19, 0.16, 0.04, 0.12, '#FFD23F', { n: 4, e: 1, r: [-18, 0, 0] }));

export default list;
