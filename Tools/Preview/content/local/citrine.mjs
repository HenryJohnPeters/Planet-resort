// Citrine Coast — local specialities. Mediterranean siesta under a marigold sky: cream limestone, terracotta,
// blue shutters, sage and lavender, cypress spires, olive and lemon trees beside a wine-dark plum sea.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('citrine');
const LIME = '#F3EAD3', LIME2 = '#E4D6B4', TERRA = '#C9663E', TERRA2 = '#AE5232', ROCK = '#C27A52', ROCK2 = '#AD6A46';
const LEMON = '#FFE04A', LEMON2 = '#FFD23A', PITH = '#FFF6C8', LEAF = '#3F8A3A', LEAF2 = '#57A046', BARK = '#6B5038';
const CYP = '#2E5A3C', CYP2 = '#3D6E49', OLIVE = '#8FA07A', SAGE = '#8E9F88', LAV = '#8E6BD8', LAV2 = '#A585E6';
const BLUE = '#2F6DB5', PLUM = '#6E2763', PLUM2 = '#8E3D84', VINE = '#5E8A3A', VINE2 = '#73A04A', GRAPE = '#5B2D6E';
const BOUGAIN = '#D6338A', POOL = '#5FD0E0', STEAM = '#FFFFFF';

// ---- rotate a set of parts rigidly about a pivot (Unity Euler order: R = Ry * Rx * Rz)
const D2R = Math.PI / 180, r3 = v => Math.round(v * 1000) / 1000;
const mx = a => { const c = Math.cos(a * D2R), s = Math.sin(a * D2R); return [[1, 0, 0], [0, c, -s], [0, s, c]]; };
const my = a => { const c = Math.cos(a * D2R), s = Math.sin(a * D2R); return [[c, 0, s], [0, 1, 0], [-s, 0, c]]; };
const mz = a => { const c = Math.cos(a * D2R), s = Math.sin(a * D2R); return [[c, -s, 0], [s, c, 0], [0, 0, 1]]; };
const mm = (A, B) => A.map(row => [0, 1, 2].map(j => row[0] * B[0][j] + row[1] * B[1][j] + row[2] * B[2][j]));
const mv = (A, v) => A.map(row => row[0] * v[0] + row[1] * v[1] + row[2] * v[2]);
const eul = ([x, y, z]) => mm(my(y), mm(mx(x), mz(z)));
const toEul = M => {
  const x = Math.asin(Math.max(-1, Math.min(1, -M[1][2])));
  const [y, z] = Math.abs(Math.cos(x)) > 1e-6 ? [Math.atan2(M[0][2], M[2][2]), Math.atan2(M[1][0], M[1][1])] : [Math.atan2(-M[2][0], M[0][0]), 0];
  return [x, y, z].map(v => Math.round(v / D2R * 100) / 100);
};
const xf = (pv, r, ...parts) => {
  const R = eul(r);
  const at = q => { const d = mv(R, [q[0] - pv[0], q[1] - pv[1], q[2] - pv[2]]); return [r3(pv[0] + d[0]), r3(pv[1] + d[1]), r3(pv[2] + d[2])]; };
  return parts.flat(Infinity).map(p => ({ ...p, p: at(p.p), r: toEul(mm(R, eul(p.r || [0, 0, 0]))), ...(p.pv ? { pv: at(p.pv) } : {}) }));
};

const puff = (x, y, z, s, g, sp = 0.3, amp = 0.08) => sphere(x, y, z, s, s * 0.8, s, STEAM, { n: 6, g, anim: 'bob', sp, amp, pv: [x, y, z] });
/** A terracotta pot that widens towards its rim. */
const pot = (x, y, z, w, h, c = TERRA) => cyl(x, y + h, z, w, h, w, c, { n: 7, taper: 0.25, r: [180, 0, 0] });
/** A lemon tree: trunk, round glossy canopy, a few lemons (s scales it). */
const lemonTree = (x, y, z, s = 1, fruit = 2) => [
  cyl(x, y, z, 0.07 * s, 0.4 * s, 0.07 * s, BARK, { n: 4 }),
  sphere(x, y + 0.28 * s, z, 0.62 * s, 0.56 * s, 0.62 * s, LEAF, { n: 7, sway: 0.4 }),
  [[0.22, 0.5, 0.18], [-0.2, 0.62, 0.16], [0.08, 0.72, -0.2]].slice(0, fruit)
    .map(([dx, dy, dz]) => sphere(x + dx * s, y + dy * s, z + dz * s, 0.12 * s, 0.14 * s, 0.12 * s, LEMON, { n: 4, sway: 0.4 })),
];
/** A cypress spire. */
const cypress = (x, y, z, h = 1.3, w = 0.36) => [
  sphere(x, y, z, w, h, w, CYP, { n: 6, sway: 0.25 }),
  sphere(x + w * 0.12, y + h * 0.14, z + w * 0.12, w * 0.66, h * 0.62, w * 0.66, CYP2, { n: 5, sway: 0.3 }),
];

// =============================================================================================== FACILITIES

F('citrine_lemon_terrace', 'Lemon Grove Terrace', 'food', 'brunch_dining', 'Long lunches under the vines with lemons in arm\'s reach and a kitchen that has never heard of a set menu. Siesta is served at four.',
  { cost: 21000, upkeep: 520, unlock: 12, w: 3.4, d: 3.0, capacity: 34, visit: 24, price: 58, need: 'food', satisfy: 100, activity: 'eat', staff: 3, appeal: 3.5 },
  box(0, 0, 0, 3.34, 0.08, 2.94, 'stone'),
  // limestone kitchen, back-left: blue door, shuttered window, a lemon awning and a smoking chimney
  box(-0.92, 0.08, -0.9, 1.36, 0.82, 0.96, 'primary'),
  roof(-0.92, 0.9, -0.9, 1.1, 0.36, 1.5, 'roof', { r: [0, 90, 0] }),
  door(-0.6, 0.08, -0.41, 0.28, 0.42, BLUE),
  box(-1.22, 0.36, -0.43, 0.46, 0.3, 0.04, BLUE), win(-1.22, 0.38, -0.41, 0.2, 0.26),
  box(-0.92, 0.74, -0.3, 1.3, 0.04, 0.3, LEMON, { r: [16, 0, 0] }),
  box(-1.32, 0.95, -1.14, 0.18, 0.55, 0.18, 'primary'), puff(-1.32, 1.56, -1.14, 0.18, 1),
  // the vine pergola over the long table
  [[-0.1, -1.2], [1.5, -1.2], [-0.1, 0.95], [1.5, 0.95]].map(([x, z]) => cyl(x, 0.08, z, 0.08, 1.02, 0.08, 'wood', { n: 5 })),
  [-0.1, 1.5].map(x => box(x, 1.1, -0.12, 0.08, 0.08, 2.44, 'wood')),
  [-0.85, 0.55].map(z => box(0.7, 1.18, z, 1.9, 0.05, 0.07, 'wood')),
  sphere(0.3, 1.08, -0.72, 0.98, 0.3, 0.84, VINE, { n: 7, sway: 0.3 }),
  sphere(1.15, 1.1, 0.06, 0.82, 0.28, 0.94, VINE2, { n: 7, sway: 0.3 }),
  sphere(0.36, 1.09, 0.8, 0.74, 0.26, 0.52, VINE, { n: 7, sway: 0.3 }),
  cone(0.22, 1.16, -0.5, 0.13, 0.22, 0.13, GRAPE, { n: 5, r: [180, 0, 0], sway: 0.3 }),
  cone(1.25, 1.16, 0.34, 0.13, 0.22, 0.13, GRAPE, { n: 5, r: [180, 0, 0], sway: 0.3 }),
  // the long table: white cloth, benches, a bowl of lemons and a carafe of something plum
  box(0.7, 0.08, -0.12, 0.5, 0.27, 1.9, 'white'),
  [0.36, 1.04].map(x => box(x, 0.08, -0.12, 0.14, 0.14, 1.7, 'wood')),
  sphere(0.7, 0.35, -0.6, 0.18, 0.12, 0.18, LEMON, { n: 5 }),
  cyl(0.7, 0.35, 0.3, 0.1, 0.14, 0.1, 'light', { n: 5, e: 1 }),
  // lemon trees in terracotta pots
  pot(-1.2, 0.08, 0.95, 0.46, 0.34), lemonTree(-1.2, 0.42, 0.95, 1.05, 3),
  pot(1.38, 0.08, 1.25, 0.32, 0.24), lemonTree(1.38, 0.32, 1.25, 0.66, 1),
  lvl(2, [0.05, 0.7, 1.35].map(x => sphere(x, 0.98, 1.0, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }))),
  lvl(3, parasol(-0.55, 0.08, 0.35, 'accent', 0.62, 0.7), cyl(-0.55, 0.08, 0.35, 0.36, 0.24, 0.36, 'white', { n: 7 })),
);

F('citrine_clifftop_villa', 'Clifftop Villa', 'stay', 'villa', 'Whitewashed walls, blue shutters and a pool that looks out over a plum-coloured sea. Guests book a week and try to stay a decade.',
  { cost: 34000, upkeep: 840, unlock: 13, w: 3.8, d: 3.2, capacity: 42, price: 400, need: 'rest', satisfy: 100, activity: 'sleep', staff: 3, appeal: 3.5 },
  // the cliff: warm rock, a few fallen boulders, steps cut into the front
  box(0, 0, -0.12, 3.76, 0.38, 2.9, ROCK, { taper: 0.03 }),
  box(0, 0.38, -0.12, 3.58, 0.04, 2.72, 'stone'),
  box(-1.3, 0, 1.43, 0.6, 0.13, 0.26, 'stone'), box(-1.3, 0, 1.36, 0.6, 0.26, 0.12, 'stone'),
  sphere(1.55, -0.06, 1.3, 0.56, 0.44, 0.48, ROCK2, { n: 5, r: [0, 20, 0] }),
  // the villa: two storeys and a low wing with a roof terrace
  box(-0.35, 0.42, -0.85, 2.0, 1.3, 1.3, 'primary'),
  box(-0.35, 1.72, -0.85, 2.2, 0.42, 1.46, 'roof', { taper: 0.62 }),
  box(1.15, 0.42, -0.78, 1.0, 0.72, 1.12, 'primary'),
  box(1.15, 1.14, -0.78, 1.06, 0.08, 1.18, 'trim'),
  box(-0.95, 1.8, -1.12, 0.16, 0.42, 0.16, 'primary'),
  // blue shutters, lit windows, an arched blue door
  [[-1.0, 1.12], [0.3, 1.12], [-1.0, 0.56], [1.15, 0.6]].map(([x, y]) => [box(x, y, -0.2, 0.42, 0.34, 0.04, BLUE), win(x, y + 0.02, -0.18, 0.18, 0.3)]),
  door(-0.35, 0.42, -0.19, 0.3, 0.48, BLUE),
  box(-0.35, 1.06, -0.12, 0.6, 0.06, 0.24, 'trim'),
  box(-0.35, 1.12, -0.02, 0.6, 0.14, 0.03, 'metal'),
  sphere(-1.26, 0.7, -0.15, 0.6, 0.62, 0.3, BOUGAIN, { n: 7, sway: 0.3 }), sphere(-0.95, 1.0, -0.15, 0.3, 0.28, 0.2, '#E8559E', { n: 5, sway: 0.3 }),
  // the little pool, loungers and a parasol
  box(0.82, 0.42, 0.62, 1.66, 0.03, 1.06, 'trim'), box(0.82, 0.43, 0.62, 1.46, 0.03, 0.86, POOL, { e: 0.35 }),
  lounger(-0.72, 0.42, 0.66, 'white'), lounger(-0.36, 0.42, 0.66, 'white'),
  parasol(-0.54, 0.42, 0.26, 'accent', 0.62, 0.7),
  // cypresses standing guard
  cypress(-1.62, 0.42, -1.3, 1.5, 0.38), cypress(1.75, 0.42, -1.4, 1.25, 0.32), cypress(1.72, 0.42, 0.95, 1.0, 0.3),
  lvl(2, parasol(1.3, 1.22, -0.78, 'secondary', 0.5, 0.56), lounger(0.92, 1.22, -0.7, 'white', 90), pot(-0.95, 0.42, 0.1, 0.24, 0.18), sphere(-0.95, 0.56, 0.1, 0.3, 0.26, 0.3, LAV, { n: 5, sway: 0.4 })),
  lvl(3, [0.75, 1.15, 1.55].map(x => sphere(x, 1.22, -0.24, 0.1, 0.12, 0.1, 'light', { n: 4, e: 1 })), box(-0.35, 0.96, -0.08, 0.5, 0.04, 0.22, LEMON, { r: [20, 0, 0] })),
);

{
  // The reamer and its lemon-half cars spin together; the dish of juice stays put.
  const ARM = 1.1, HUB = 0.95, CAR = 0.62;
  F('citrine_lemon_squeezer', 'The Lemon Squeezer', 'ride', 'cyclone', 'A giant citrus press that spins with riders whirling round it in lemon halves. Guests come off zesty, slightly pulped and asking to go again.',
    { cost: 23000, upkeep: 570, unlock: 14, shape: 'circle', w: 3.2, capacity: 24, visit: 14, price: 48, need: 'fun', satisfy: 98, activity: 'ride', outdoor: true, staff: 2, appeal: 2.5 },
    cyl(0, 0, 0, 3.12, 0.1, 3.12, 'secondary', { n: 16 }),
    cyl(0, 0.1, 0, 1.4, 0.22, 1.4, 'primary', { n: 12 }),
    torus(0, 0.26, 0, 1.46, 0.1, 1.46, 'accent', { n: 12 }),
    cyl(0, 0.28, 0, 1.3, 0.04, 1.3, '#FFE98C', { n: 12, e: 0.25 }),
    grp(1, [0, 0.3, 0], { anim: 'spin', sp: 45 },
      cyl(0, 0.3, 0, 1.12, 1.0, 1.12, PITH, { n: 6, taper: 0.8 }),
      sphere(0, 1.22, 0, 0.26, 0.24, 0.26, PITH, { n: 6 }),
      ring(6, 0.5, (x, z) => beam('box', [x, 0.32, z], [x * 0.2, 1.3, z * 0.2], 0.1, 0.06, LEMON2), 30),
      ring(5, ARM, (x, z, a) => [
        beam('cyl', [x * 0.2, HUB, z * 0.2], [x, CAR + 0.1, z], 0.07, 0.07, 'metal', { n: 4 }),
        dome(x, CAR, z, 0.56, 0.3, 0.48, LEMON, { n: 8, r: [180, a, 0] }),
        cyl(x, CAR, z, 0.5, 0.03, 0.42, '#FFF3A6', { n: 8, r: [0, a, 0], e: 0.35 }),
      ])),
    // entrance arch with a glowing lemon-slice sign
    mirror(cyl(0.44, 0.1, 1.44, 0.08, 0.9, 0.08, 'trim', { n: 5 })), box(0, 0.88, 1.44, 1.06, 0.14, 0.08, 'accent'),
    cyl(0, 1.08, 1.4, 0.46, 0.05, 0.46, LEMON, { n: 10, r: [90, 0, 0] }), cyl(0, 1.08, 1.44, 0.36, 0.02, 0.36, '#FFF3A6', { n: 10, r: [90, 0, 0], e: 0.6 }),
    // potted lemon trees at the back
    [-40, 40].map(a => { const x = 1.36 * Math.sin((180 + a) * D2R), z = 1.36 * Math.cos((180 + a) * D2R); return [pot(x, 0.1, z, 0.34, 0.24), lemonTree(x, 0.34, z, 0.62, 1)]; }),
    lvl(2, ring(3, 1.5, (x, z) => sphere(x, 0.1, z, 0.14, 0.14, 0.14, 'light', { n: 4, e: 1 }), 90, 270)),
    lvl(3, torus(0, 0.08, 0, 3.0, 0.06, 3.0, 'light', { n: 16, e: 1 }), puff(0.5, 0.36, 0.2, 0.14, 2, 0.5, 0.05)),
  );
}

F('citrine_bathhouse', 'Lavender Bathhouse', 'spa', 'hot_tub', 'Warm baths, cool columns and enough lavender to sedate a small moon. Togas are optional; so, increasingly, is staying awake.',
  { cost: 44000, upkeep: 1030, unlock: 16, w: 3.8, d: 3.2, capacity: 38, visit: 26, price: 72, need: 'relax', satisfy: 100, activity: 'relax', staff: 3, appeal: 4.5 },
  box(0, 0, -0.35, 3.0, 0.1, 2.4, 'stone'), box(0, 0.1, -0.45, 2.7, 0.1, 2.1, 'stone'),
  box(0, 0.2, -0.8, 2.3, 1.0, 1.3, 'primary'),
  box(0, 1.2, -0.45, 2.6, 0.14, 2.0, 'trim'),
  roof(0, 1.34, -0.45, 2.76, 0.56, 2.1, 'roof'),
  roof(0, 1.37, 0.58, 2.2, 0.42, 0.04, 'trim'),
  [-1.1, -0.66, -0.22, 0.22, 0.66, 1.1].map(x => cyl(x, 0.2, 0.4, 0.17, 1.0, 0.17, 'trim', { n: 6 })),
  box(0, 0.2, -0.13, 0.5, 0.72, 0.04, 'light', { e: 0.8 }),
  mirror(win(0.72, 0.5, -0.13, 0.26, 0.36)),
  // reflecting pool on the axis, steaming gently
  box(0, 0, 1.08, 0.9, 0.09, 0.96, 'stone'), box(0, 0.02, 1.08, 0.74, 0.08, 0.8, POOL, { e: 0.35 }),
  puff(-0.12, 0.2, 1.0, 0.22, 1, 0.25, 0.1), puff(0.16, 0.32, 1.22, 0.16, 2, 0.32, 0.1),
  // rows of lavender either side
  mirror([0.85, 1.25, 1.65].map((x, i) => [
    sphere(x, -0.05, 1.02 - i * 0.12, 0.34, 0.2, 1.04 + i * 0.12, '#7E9A6A', { n: 6 }),
    sphere(x, 0.03, 1.02 - i * 0.12, 0.28, 0.28, 0.92 + i * 0.12, i % 2 ? LAV2 : '#9A72E0', { n: 5, sway: 0.5 }),
  ])),
  mirror(cypress(1.7, 0, -1.2, 1.4, 0.34)),
  lvl(2, mirror(lamp(0.62, 0, 1.45, 0.55))),
  lvl(3, sphere(0, 1.9, 0.5, 0.2, 0.22, 0.2, LEMON, { n: 5 }), puff(0.5, 1.7, -0.7, 0.2, 3, 0.25, 0.12), puff(-0.6, 1.8, -0.9, 0.16, 4, 0.3, 0.12)),
);

// =============================================================================================== DECORATIONS

D('citrine_lemon_tree', 'Potted Lemon Tree', 'nature', 'park', 'When life gives you lemons, put it in a nice pot. Fruits all year round and, unlike the cypresses, never looks down on anybody.',
  { cost: 240, unlock: 12, shape: 'circle', w: 0.7, appeal: 2.8 },
  cyl(0, 0.36, 0, 0.5, 0.36, 0.5, TERRA, { n: 8, taper: 0.28, r: [180, 0, 0] }),
  cyl(0, 0.3, 0, 0.56, 0.07, 0.56, TERRA2, { n: 8 }),
  cyl(0, 0.34, 0, 0.44, 0.03, 0.44, '#5A3E2A', { n: 8 }),
  cyl(0, 0.34, 0, 0.06, 0.36, 0.06, BARK, { n: 4, r: [0, 0, 4] }),
  sphere(0, 0.56, 0, 0.62, 0.52, 0.62, LEAF, { n: 7, sway: 0.4 }),
  sphere(0.08, 0.86, -0.04, 0.38, 0.3, 0.38, LEAF2, { n: 6, sway: 0.5 }),
  [[0.24, 0.8, 0.12], [-0.22, 0.72, 0.16], [0.04, 0.98, 0.2], [-0.12, 0.92, -0.22], [0.2, 0.66, -0.18]]
    .map(([x, y, z]) => sphere(x, y, z, 0.11, 0.13, 0.11, LEMON, { n: 4, sway: 0.4 })));

{
  // One amphora at the origin: pointed foot, belly, neck, and a ring through the neck that reads as two handles.
  const amph = (s, c, foot = true) => [
    foot && cone(0, 0.14 * s, 0, 0.13 * s, 0.14 * s, 0.13 * s, c, { n: 4, r: [180, 0, 0] }),
    sphere(0, 0.08 * s, 0, 0.34 * s, 0.5 * s, 0.34 * s, c, { n: 6 }),
    box(0, 0.5 * s, 0, 0.1 * s, 0.22 * s, 0.1 * s, c),
    torus(0, 0.6 * s, -0.02 * s, 0.3 * s, 0.04 * s, 0.2 * s, c, { n: 5, r: [90, 0, 0] }),
  ].filter(Boolean);
  // The fallen one: tipped about its belly so it rests on the ground, neck towards the front-left.
  const S = 0.72, belly = 0.33 * S;
  D('citrine_amphorae', 'Amphora Trio', 'deco', 'wine_bar', 'Three ancient jars for oil, wine and secrets. One has already fallen over; the locals say it is just having a lie-down.',
    { cost: 280, unlock: 12, shape: 'circle', w: 0.8, appeal: 2.8 },
    shift(-0.13, 0, -0.1, amph(1.0, TERRA)),
    shift(0.19, 0, -0.18, amph(0.78, '#D9805A', false)),
    shift(0.2, 0.125 - belly, 0.08, xf([0, belly, 0], [0, 30, 84], amph(S, TERRA2, false))),
    box(-0.1, 0, 0.26, 0.16, 0.01, 0.12, PLUM, { r: [0, 30, 0] }));
}

D('citrine_scooter', 'Scooter for Two', 'deco', 'moped', 'Pastel, nippy and parked exactly where it should not be. Seats two, carries lemons, and has never once been in a hurry.',
  { cost: 650, unlock: 13, w: 0.9, d: 0.45, appeal: 3 },
  [-0.29, 0.27].map(x => cyl(x, 0.11, -0.04, 0.22, 0.08, 0.22, '#2E2E36', { n: 8, r: [90, 0, 0] })),
  sphere(0.2, 0.1, 0, 0.44, 0.32, 0.3, '#93CBEA', { n: 8 }),
  box(-0.04, 0.12, 0, 0.36, 0.05, 0.22, '#93CBEA'),
  box(-0.24, 0.12, 0, 0.07, 0.42, 0.26, '#93CBEA', { r: [0, 0, -10] }),
  dome(-0.29, 0.18, 0, 0.26, 0.12, 0.14, '#93CBEA', { n: 6 }),
  cyl(-0.27, 0.5, 0, 0.09, 0.2, 0.09, '#93CBEA', { n: 5, r: [0, 0, 12] }),
  cyl(-0.31, 0.69, -0.15, 0.03, 0.3, 0.03, '#3A3A44', { n: 4, r: [90, 0, 0] }),
  sphere(-0.36, 0.6, 0, 0.09, 0.09, 0.09, '#FFF2C0', { n: 5, e: 0.9 }),
  box(0.18, 0.4, 0, 0.42, 0.07, 0.2, '#7A4A2A'),
  box(0.37, 0.36, 0, 0.14, 0.12, 0.2, '#C99A5E'),
  sphere(0.37, 0.45, 0, 0.1, 0.09, 0.1, LEMON, { n: 4 }));

{
  // Two octagons a half-step apart: their corners poke through each other's faces as alternating mosaic tiles.
  const tiled = (y, w, h, a, b, o = {}) => [cyl(0, y, 0, w, h, w, a, { n: 8, ...o }), cyl(0, y, 0, w, h * 0.96, w, b, { n: 8, r: [0, 22.5, 0], ...o })];
  D('citrine_mosaic_fountain', 'Mosaic Fountain', 'deco', 'water_drop', 'Ten thousand hand-laid tiles in lemon and plum, set by one extremely patient grandmother. Coins thrown in go towards her grout.',
    { cost: 5200, unlock: 15, shape: 'circle', w: 1.6, appeal: 7.5 },
    tiled(0, 1.54, 0.34, PLUM, LEMON2),
    cyl(0, 0.3, 0, 1.34, 0.06, 1.34, POOL, { n: 8, e: 0.35, r: [0, 11.25, 0] }),
    tiled(0.34, 0.3, 0.46, LEMON2, PLUM),
    cyl(0, 0.96, 0, 0.82, 0.18, 0.82, PLUM2, { n: 8, taper: 0.4, r: [180, 0, 0] }),
    dome(0, 0.92, 0, 0.66, 0.08, 0.66, POOL, { n: 8, e: 0.4 }),
    sphere(0, 0.96, 0, 0.2, 0.3, 0.2, LEMON, { n: 6, r: [0, 0, 14] }),
    cone(0, 1.2, 0, 0.1, 0.36, 0.1, '#DFF6FF', { n: 5, e: 0.5, anim: 'pulse', sp: 1.1, amp: 0.25 }),
    ring(3, 0.5, (x, z, a, i) => cone(x, 0.34, z, 0.07, 0.32, 0.07, '#DFF6FF', { n: 4, e: 0.5, r: [-12, a, 0], anim: 'pulse', sp: 0.9 + i * 0.2, amp: 0.3 }), 60));
}

export default list;
