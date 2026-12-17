// Aurum Vale — local specialities. Permanent autumn under a cornflower sky: gold fields, crimson maples,
// amberleaf woods, pumpkins, apples and cider.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('aurum');
const TRUNK = '#6B4A3A', TRUNK2 = '#5A3B32';
const CRIMSON = '#B8336A', CRIMSON2 = '#E0527A', CRIMSON3 = '#962A55', SCARLET = '#D8452F', RUBY = '#C8304A';
const AMBER = '#E0762B', AMBER2 = '#F2A93B';
const PUMPKIN = '#E8822A', PUMPKIN2 = '#F29A3A', PUMPKIN3 = '#D96A22', GHOST = '#F4E3C2', STALK = '#6B7A3A';
const APPLE = '#D2352B', HAY = '#E6C25A', HAY2 = '#D4AA45', HONEY = '#F0A928', GOLD = '#EDBE4F', GOLD2 = '#D49F33';
const GRASS = '#D9B04A', STEAM = '#F4EEE6';
const r3 = v => Math.round(v * 1000) / 1000;

/** Turns parts about the vertical through (cx, cz) by yaw degrees (+Z toward +X) and moves them there. */
const place = (cx, cz, yaw, ...parts) => {
  const a = yaw * Math.PI / 180, c = Math.cos(a), s = Math.sin(a);
  const at = ([x, y, z]) => [r3(cx + x * c + z * s), r3(y), r3(cz - x * s + z * c)];
  return parts.flat(Infinity).map(p => ({ ...p, p: at(p.p), r: [p.r ? p.r[0] : 0, r3((p.r ? p.r[1] : 0) + yaw), p.r ? p.r[2] : 0], ...(p.pv ? { pv: at(p.pv) } : {}) }));
};
/** A smoke puff that bobs on its own. */
const puff = (x, y, z, s, g, sp = 0.35, amp = 0.08) => sphere(x, y, z, s, s * 0.8, s, STEAM, { n: 6, g, anim: 'bob', sp, amp, pv: [x, y, z] });
/** A slab between two points [x, y] of a gable cross-section centred on (cx, cy), pushed outward by half its thickness. */
function slab(cx, cy, z0, z1, a, b, t, c, over = 0) {
  const dx = b[0] - a[0], dy = b[1] - a[1], L = Math.hypot(dx, dy), ux = dx / L, uy = dy / L;
  let nx = uy, ny = -ux;
  if (nx * (a[0] + b[0]) + ny * (a[1] + b[1]) < 0) { nx = -nx; ny = -ny; }
  const z = (z0 + z1) / 2;
  return beam('box', [cx + a[0] - ux * over + nx * t / 2, cy + a[1] - uy * over + ny * t / 2, z],
    [cx + b[0] + ux * 0.02 + nx * t / 2, cy + b[1] + uy * 0.02 + ny * t / 2, z], z1 - z0, t, c);
}
/** A round pumpkin: a fat body and a short stalk. */
const pumpkin = (x, y, z, s, c = PUMPKIN) => [
  sphere(x, y, z, s, s * 0.78, s, c, { n: 8 }),
  cyl(x, y + s * 0.72, z, s * 0.12, s * 0.22, s * 0.12, STALK, { n: 4, r: [0, 0, 12] }),
];
/** An autumn tree: trunk and two layers of canopy. */
const tree = (x, z, s, c1, c2, sw = 0.35) => [
  cyl(x, 0.05, z, 0.14 * s, 0.6 * s, 0.14 * s, TRUNK, { n: 5, taper: 0.3 }),
  sphere(x, 0.05 + 0.42 * s, z, 0.72 * s, 0.56 * s, 0.72 * s, c1, { n: 7, sway: sw }),
  sphere(x + 0.06 * s, 0.05 + 0.74 * s, z + 0.04 * s, 0.46 * s, 0.38 * s, 0.46 * s, c2, { n: 6, sway: sw + 0.2 }),
];

// ============================================================================================ facilities

{
  // A gambrel-roofed barn at the back left: an octagonal prism makes the gable, tin slabs make the roof.
  const BX = -0.5, BZ = -0.45, BW = 1.6, BD = 1.5, EY = 0.91, HW = 0.79, VR = 0.62;
  const E = [HW, 0], U = [HW * 0.707, VR * 0.707], T = [0, VR];
  const z0 = BZ - BD / 2 - 0.06, z1 = BZ + BD / 2 + 0.06;
  F('aurum_cider_barn', 'The Cider Barn', 'food', 'liquor', 'Pressed on the premises from apples that fell off the trees by themselves. The barn cat is in charge of quality control.',
    { cost: 7600, upkeep: 190, unlock: 9, w: 3.0, d: 2.6, capacity: 20, visit: 20, price: 30, need: 'food', satisfy: 85, activity: 'eat', staff: 2, appeal: 1.5 },
    box(0, 0, 0, 2.94, 0.05, 2.54, GRASS),
    box(0.55, 0.05, 0.8, 1.7, 0.03, 0.9, 'wood'),
    // the barn
    box(BX, 0.05, BZ, BW, EY - 0.05, BD, 'roof'),
    cyl(BX, EY, BZ - BD / 2, HW * 2, BD + 0.02, VR * 2, 'roof', { n: 8, r: [90, 0, 0] }),
    shift(BX, 0, 0, mirror(slab(0, EY, z0, z1, E, U, 0.06, 'metal', 0.1), slab(0, EY, z0, z1, U, T, 0.06, 'metal'))),
    box(BX, 0.05, BZ + BD / 2 + 0.005, 0.74, 0.64, 0.03, 'trim'), box(BX, 0.05, BZ + BD / 2 + 0.02, 0.64, 0.58, 0.03, 'wood'),
    beam('box', [BX - 0.28, 0.08, BZ + BD / 2 + 0.04], [BX + 0.28, 0.6, BZ + BD / 2 + 0.04], 0.02, 0.05, 'trim'),
    beam('box', [BX + 0.28, 0.08, BZ + BD / 2 + 0.04], [BX - 0.28, 0.6, BZ + BD / 2 + 0.04], 0.02, 0.05, 'trim'),
    box(BX, 0.98, BZ + BD / 2 + 0.01, 0.4, 0.38, 0.03, 'trim'), win(BX, 1.01, BZ + BD / 2 + 0.025, 0.3, 0.3),
    winX(BX + BW / 2 + 0.01, 0.42, BZ - 0.2, 0.3, 0.26),
    // hanging apple sign on a bracket at the front corner
    box(BX + BW / 2 + 0.12, 0.78, BZ + BD / 2 - 0.04, 0.3, 0.04, 0.04, 'dark'),
    grp(1, [BX + BW / 2 + 0.2, 0.78, BZ + BD / 2 - 0.04], { anim: 'swing', ax: [0, 0, 1], sp: 0.5, amp: 6 },
      box(BX + BW / 2 + 0.2, 0.44, BZ + BD / 2 - 0.04, 0.3, 0.32, 0.04, 'accent'),
      sphere(BX + BW / 2 + 0.2, 0.5, BZ + BD / 2 - 0.01, 0.2, 0.19, 0.06, APPLE, { n: 6 })),
    // cider press and its turning handle
    cyl(0.85, 0.05, -0.62, 0.5, 0.26, 0.5, 'wood', { n: 8 }),
    shift(0.85, 0, -0.62, mirror(box(0.28, 0.05, 0, 0.08, 0.76, 0.08, 'wood'))),
    box(0.85, 0.78, -0.62, 0.66, 0.1, 0.12, 'wood'),
    cyl(0.85, 0.36, -0.62, 0.07, 0.6, 0.07, 'metal', { n: 5 }),
    grp(2, [0.85, 0.92, -0.62], { anim: 'spin', sp: 40 }, box(0.85, 0.9, -0.62, 0.56, 0.04, 0.04, 'metal')),
    // barrels: one on its side, two full of apples
    cyl(1.42, 0.23, -1.05, 0.36, 0.52, 0.36, 'wood', { n: 8, r: [0, 0, 90] }),
    cyl(1.22, 0.05, -0.08, 0.34, 0.36, 0.34, 'wood', { n: 8 }), dome(1.22, 0.4, -0.08, 0.3, 0.1, 0.3, APPLE, { n: 6 }),
    // one long trestle table with hay-bale benches
    box(0.62, 0.08, 0.8, 1.16, 0.3, 0.2, 'wood'), box(0.62, 0.38, 0.8, 1.3, 0.04, 0.42, '#B98A5A'),
    box(0.62, 0.08, 1.17, 1.22, 0.16, 0.2, HAY), box(0.62, 0.08, 0.43, 1.22, 0.16, 0.2, HAY2),
    pumpkin(-1.18, 0.05, 0.62, 0.3), sphere(-0.96, 0.05, 0.94, 0.22, 0.17, 0.22, PUMPKIN3, { n: 7 }),
    lvl(2, box(-1.22, 0.05, 1.04, 0.36, 0.2, 0.26, HAY), sphere(-1.22, 0.25, 1.04, 0.2, 0.16, 0.2, GHOST, { n: 7 }),
      parasol(0.62, 0.42, 0.8, 'secondary', 0.62, 0.92)),
    lvl(3, lamp(-0.42, 0.05, 1.1, 0.6),
      grp(3, [BX, EY + VR + 0.06, BZ], { anim: 'swing', ax: [0, 1, 0], sp: 0.3, amp: 40 },
        cyl(BX, EY + VR, BZ, 0.03, 0.3, 0.03, 'dark', { n: 4 }), cone(BX, EY + VR + 0.22, BZ, 0.1, 0.18, 0.26, 'accent', { n: 4 }))),
  );
}

{
  // Two log cabins (front wall of stacked logs whose ends poke past the corners), a smoking chimney each,
  // crimson maples and a campfire.
  const cabin = (s, side) => {
    const W = 1.0 * s, Dp = 0.78 * s, H = 0.5 * s, y0 = 0.05, zf = Dp / 2, lr = H / 6;
    return [
      box(0, y0, 0, W, H, Dp, 'wood'),
      [0, 1, 2].map(i => cyl(W / 2 + 0.09, y0 + lr + i * 2 * lr, zf - lr * 0.4, lr * 2, W + 0.18, lr * 2, i % 2 ? '#7E5234' : '#A8774A', { n: 6, r: [0, 0, 90] })),
      roof(0, y0 + H, 0.08 * s, Dp + 0.5 * s, 0.44 * s, W + 0.2, 'roof', { r: [0, 90, 0] }),
      box(0, y0, zf + 0.2 * s, W * 0.92, 0.05, 0.36 * s, '#7A5238'),
      mirror(cyl(W * 0.4, y0, zf + 0.3 * s, 0.06, H, 0.06, '#7A5238', { n: 4 })),
      box(0.16 * s, y0 + 0.05, zf + lr * 0.6 + 0.005, 0.22 * s, 0.34 * s, 0.04, 'secondary'),
      win(-0.24 * s, y0 + 0.16 * s, zf + lr * 0.6, 0.26 * s, 0.22 * s),
      box(side * (W / 2 + 0.05), y0, -0.08 * s, 0.2 * s, H + 0.62 * s, 0.22 * s, 'stone'),
      puff(side * (W / 2 + 0.05), y0 + H + 0.72 * s, -0.08 * s, 0.2 * s, side > 0 ? 1 : 3, 0.3, 0.07),
      puff(side * (W / 2 + 0.02), y0 + H + 0.96 * s, -0.12 * s, 0.14 * s, side > 0 ? 2 : 4, 0.38, 0.09),
    ];
  };
  F('aurum_log_cabins', 'Maple Log Cabins', 'stay', 'cabin', 'Real log cabins with real log fires, in a wood where the leaves are always falling and never quite finish. Slippers provided.',
    { cost: 13000, upkeep: 320, unlock: 10, w: 3.4, d: 3.0, capacity: 20, price: 200, need: 'rest', satisfy: 100, activity: 'sleep', staff: 2, appeal: 2.5 },
    box(0, 0, 0, 3.34, 0.05, 2.94, GRASS),
    place(-0.72, -0.62, 10, cabin(1.1, -1)),
    place(0.95, -0.38, -14, cabin(0.92, 1)),
    tree(-1.3, 0.72, 1.05, CRIMSON, CRIMSON2), tree(1.42, 0.92, 0.85, AMBER, AMBER2),
    tree(0.15, -1.15, 0.9, CRIMSON3, SCARLET),
    // campfire with log seats
    torus(0.45, 0.05, 0.66, 0.46, 0.1, 0.46, '#8C7B75', { n: 8 }),
    cone(0.45, 0.06, 0.66, 0.24, 0.36, 0.24, 'orange', { n: 5, e: 1, anim: 'pulse', sp: 2.2, amp: 0.18 }),
    lvl(2, box(0.45, 0.05, 1.08, 0.56, 0.13, 0.16, '#8A5C3A'), box(-0.02, 0.05, 0.62, 0.16, 0.13, 0.5, '#8A5C3A', { r: [0, 10, 0] }),
      box(-1.0, 0.05, 0.12, 0.56, 0.22, 0.24, '#9A6A44', { r: [0, 10, 0] })),
    lvl(3, lamp(0.98, 0.05, 0.42, 0.55),
      cyl(0.12, 0.05, 0.08, 0.5, 0.2, 0.5, 'wood', { n: 8 }), cyl(0.12, 0.2, 0.08, 0.42, 0.06, 0.42, 'water', { n: 8, e: 0.4 })),
  );
}

{
  // Pumpkin carriages ride a turntable round a giant lobed pumpkin with a grin; its leafy crown turns the other way.
  const cols = [PUMPKIN, AMBER2, GHOST, PUMPKIN3, '#C8A23C'];
  F('aurum_pumpkin_spin', 'Pumpkin Spin', 'ride', 'cyclone', 'Round and round in a hollowed-out pumpkin until you go the same colour. The big one in the middle has seen it all, and finds it hilarious.',
    { cost: 11500, upkeep: 285, unlock: 11, shape: 'circle', w: 3.2, capacity: 18, visit: 14, price: 32, need: 'fun', satisfy: 92, activity: 'ride', outdoor: true, staff: 2, appeal: 2 },
    cyl(0, 0, 0, 3.1, 0.1, 3.1, 'secondary', { n: 16 }),
    grp(1, [0, 0.1, 0], { anim: 'spin', sp: 24 },
      cyl(0, 0.1, 0, 2.62, 0.06, 2.62, 'trim', { n: 16 }),
      torus(0, 0.1, 0, 2.62, 0.08, 2.62, 'accent', { n: 16 }),
      ring(5, 0.98, (x, z, a, i) => [
        sphere(x, 0.12, z, 0.62, 0.5, 0.62, cols[i], { n: 8 }),
        cyl(x, 0.56, z, 0.42, 0.04, 0.42, '#5A3B32', { n: 8 }),
        beam('cyl', [x, 0.56, z], [x * 1.12, 0.78, z * 1.12], 0.06, 0.06, STALK, { n: 4 }),
      ], 36)),
    // the big pumpkin: three crossed ellipsoids make the lobes
    [0, 60, 120].map((a, i) => sphere(0, 0.12, 0, 1.08, 0.92, 0.74, i === 1 ? PUMPKIN2 : PUMPKIN, { n: 9, r: [0, a, 0] })),
    mirror(pyr(0.18, 0.62, 0.47, 0.16, 0.16, 0.05, '#FFD36B', { e: 1, r: [-14, 0, 0] })),
    box(0, 0.38, 0.5, 0.36, 0.1, 0.05, '#FFD36B', { e: 1, r: [-10, 0, 0] }),
    grp(2, [0, 0.98, 0], { anim: 'spin', sp: -30 },
      cyl(0, 0.96, 0, 0.14, 0.26, 0.14, STALK, { n: 5, taper: 0.3 }),
      ring(3, 0.2, (x, z, a) => sphere(x, 0.98, z, 0.34, 0.06, 0.2, '#6E8A3A', { n: 5, r: [0, a + 90, 12] }), 20)),
    // entrance gate off to one side, so the grin stays in view
    place(-1.2, 0.69, -60, mirror(cyl(0.38, 0.1, 0, 0.08, 0.66, 0.08, 'wood', { n: 5 })), box(0, 0.62, 0, 0.9, 0.16, 0.08, 'accent', { e: 0.4 })),
    lvl(2, place(1.05, 0.95, 48, box(0, 0.1, 0, 0.4, 0.2, 0.24, HAY), pumpkin(0, 0.3, 0, 0.2, PUMPKIN3))),
    lvl(3, torus(0, 0.08, 0, 3.0, 0.07, 3.0, 'light', { n: 16, e: 1 }), place(-1.2, 0.69, -60, mirror(sphere(0.38, 0.76, 0, 0.13, 0.13, 0.13, 'light', { n: 5, e: 1 })))),
  );
}

{
  // Three produce stalls round a little square, golden bunting between them and a prize pumpkin out front.
  const stall = (c, goods) => [
    box(0, 0.05, 0.08, 0.92, 0.34, 0.32, 'wood'),
    box(0, 0.05, -0.12, 0.98, 0.98, 0.05, 'primary'),
    mirror(cyl(0.44, 0.05, 0.26, 0.05, 0.8, 0.05, 'wood', { n: 4 })),
    beam('box', [0, 1.02, -0.14], [0, 0.82, 0.32], 1.04, 0.04, c),
    goods,
  ];
  const S1 = [-0.1, -0.88, 0], S2 = [-1.06, 0.12, 66], S3 = [1.1, -0.28, -35];
  const at = ([cx, cz, yaw], [x, y, z]) => {
    const r = yaw * Math.PI / 180;
    return [cx + x * Math.cos(r) + z * Math.sin(r), y, cz - x * Math.sin(r) + z * Math.cos(r)];
  };
  /** A string of pennants hung evenly from a to b. */
  const bunting = (a, b, cols) => [
    beam('cyl', a, b, 0.02, 0.02, 'dark', { n: 3 }),
    cols.map((c, i) => {
      const t = (i + 1) / (cols.length + 1);
      return cone(a[0] + t * (b[0] - a[0]), a[1] + t * (b[1] - a[1]), a[2] + t * (b[2] - a[2]), 0.17, 0.2, 0.17, c, { n: 3, r: [180, 0, 0], sway: 0.6 });
    }),
  ];
  F('aurum_harvest_market', 'Harvest Market', 'shop', 'shopping_basket', 'Pumpkins by the barrow, apples by the bushel and honey by the very sticky jar. Everything is in season, because the season never ends.',
    { cost: 16000, upkeep: 400, unlock: 13, w: 3.2, d: 2.6, capacity: 26, visit: 14, price: 46, need: 'shop', satisfy: 95, activity: 'shop', staff: 2, appeal: 2.5 },
    box(0, 0, 0, 3.14, 0.05, 2.54, 'stone'),
    // back stall: pumpkins on the counter and a whopper on the ground
    place(...S1, stall('roof', [pumpkin(-0.2, 0.39, 0.08, 0.28), sphere(0.2, 0.39, 0.06, 0.26, 0.2, 0.26, AMBER2, { n: 7 }),
      sphere(0.64, 0.05, 0.36, 0.36, 0.28, 0.36, PUMPKIN3, { n: 8 })])),
    // left stall: apples, red and green, and a crate out front
    place(...S2, stall('secondary', [dome(-0.2, 0.39, 0.08, 0.34, 0.12, 0.26, APPLE, { n: 6 }), dome(0.2, 0.39, 0.08, 0.34, 0.12, 0.26, '#9CC04A', { n: 6 }),
      box(0.1, 0.05, 0.52, 0.34, 0.2, 0.26, '#B98A5A'), dome(0.1, 0.25, 0.52, 0.3, 0.1, 0.22, APPLE, { n: 6 })])),
    // right stall: honey jars that glow like lamps after dark, and a honeycomb sign
    place(...S3, stall('roof', [[-0.26, 0, 0.26].map((x, i) => cyl(x, 0.39, 0.1, 0.16, 0.2 - (i % 2) * 0.04, 0.16, HONEY, { n: 6, e: 0.5 })),
      cyl(0, 0.64, -0.09, 0.32, 0.04, 0.32, GOLD, { n: 6, r: [90, 0, 0] })])),
    // the prize pumpkin on its bale, with a first-prize rosette
    box(0.1, 0.05, 0.6, 0.6, 0.22, 0.4, HAY),
    [0, 70].map(a => sphere(0.1, 0.25, 0.6, 0.62, 0.48, 0.5, a ? PUMPKIN2 : PUMPKIN, { n: 8, r: [0, a, 0] })),
    cyl(0.1, 0.42, 0.86, 0.18, 0.03, 0.18, '#3F6FD8', { n: 8, r: [90, 0, 0] }),
    // golden bunting strung across the square between the side stalls
    bunting(at(S2, [-0.44, 0.84, 0.26]), at(S3, [0.44, 0.84, 0.26]), [GOLD, CRIMSON, AMBER2, GOLD, CRIMSON]),
    lvl(2, place(-0.72, 0.95, 20, box(0, 0.14, 0, 0.5, 0.18, 0.3, '#B98A5A'), dome(0, 0.32, 0, 0.44, 0.14, 0.26, APPLE, { n: 6 }),
      cyl(0.27, 0.15, 0, 0.3, 0.06, 0.3, 'dark', { n: 8, r: [0, 0, 90] }))),
    lvl(3, lamp(0.95, 0.05, 1.0, 0.62), lamp(-1.35, 0.05, -0.9, 0.62)),
  );
}

// ============================================================================================ decorations

D('aurum_crimson_maple', 'Crimson Maple', 'nature', 'park', 'The pride of Aurum Vale: red all year, dropping exactly one leaf at a time so the groundskeeper never gets bored.',
  { cost: 220, unlock: 9, shape: 'circle', w: 1.1, appeal: 2.8 },
  cyl(0, 0, 0, 0.2, 0.6, 0.2, TRUNK2, { n: 6, taper: 0.35 }),
  beam('cyl', [0, 0.44, 0], [-0.26, 0.74, 0.05], 0.09, 0.09, TRUNK2, { n: 5 }),
  beam('cyl', [0, 0.5, 0], [0.24, 0.8, -0.06], 0.09, 0.09, TRUNK2, { n: 5 }),
  sphere(0, 0.54, 0, 1.04, 0.64, 1.0, CRIMSON, { n: 8, sway: 0.35 }),
  sphere(-0.3, 0.74, 0.12, 0.44, 0.38, 0.42, CRIMSON3, { n: 6, sway: 0.45 }),
  sphere(0.3, 0.8, -0.1, 0.44, 0.38, 0.4, SCARLET, { n: 6, sway: 0.45 }),
  sphere(0.08, 0.7, 0.3, 0.4, 0.34, 0.36, RUBY, { n: 6, sway: 0.45 }),
  sphere(0, 0.92, 0, 0.72, 0.46, 0.68, RUBY, { n: 7, sway: 0.55 }),
  sphere(-0.05, 1.18, 0.02, 0.38, 0.26, 0.36, '#D23C50', { n: 6, sway: 0.65 }),
  grp(1, [0, 0.4, 0], { anim: 'spin', sp: 30 },
    box(0.42, 0.36, 0.12, 0.1, 0.012, 0.09, SCARLET, { r: [20, 30, 15] }),
    box(-0.3, 0.2, -0.3, 0.09, 0.012, 0.08, AMBER2, { r: [-25, 60, 10] })));

D('aurum_pumpkins', 'Pumpkin Pile', 'deco', 'nightlight', 'A heap of prize pumpkins and one that has been given a face. It is very pleased with the face.',
  { cost: 140, unlock: 9, shape: 'circle', w: 0.8, appeal: 2.2 },
  box(-0.06, 0, -0.1, 0.52, 0.2, 0.3, HAY, { r: [0, 12, 0] }),
  sphere(0.13, -0.02, 0.14, 0.4, 0.3, 0.3, PUMPKIN, { n: 8 }), sphere(0.13, -0.02, 0.14, 0.3, 0.31, 0.4, PUMPKIN2, { n: 8 }),
  cyl(0.13, 0.26, 0.14, 0.04, 0.08, 0.04, STALK, { n: 4, r: [0, 0, 15] }),
  sphere(-0.07, 0.19, -0.1, 0.34, 0.28, 0.3, PUMPKIN3, { n: 8 }),
  cyl(-0.07, 0.45, -0.1, 0.05, 0.08, 0.05, STALK, { n: 4, r: [0, 0, -12] }),
  mirror(pyr(0.06, 0.32, 0.04, 0.07, 0.07, 0.03, '#FFD36B', { e: 1, r: [-15, 0, 0] })),
  box(-0.07, 0.25, 0.05, 0.13, 0.035, 0.03, '#FFD36B', { e: 1, r: [-15, 0, 0] }),
  sphere(-0.23, -0.01, 0.18, 0.2, 0.16, 0.2, GHOST, { n: 6 }),
  sphere(0.22, -0.01, -0.18, 0.18, 0.15, 0.18, '#C8A23C', { n: 6 }));

D('aurum_scarecrow', 'Friendly Scarecrow', 'deco', 'emoji_people', 'Employed to scare crows. Has instead made friends with one. They are very happy together and the apples are doomed.',
  { cost: 220, unlock: 10, shape: 'circle', w: 0.8, appeal: 2.6 },
  cyl(0, 0, 0, 0.06, 0.9, 0.06, '#7A5A3A', { n: 5 }),
  box(0, 0.3, 0, 0.36, 0.38, 0.22, '#4F7A4A', { taper: 0.2 }),
  box(0, 0.6, 0, 0.64, 0.1, 0.1, '#4F7A4A'),
  cyl(0.38, 0.65, 0, 0.12, 0.76, 0.12, HAY, { n: 5, r: [0, 0, 90] }),
  box(0.08, 0.38, 0.106, 0.1, 0.1, 0.02, CRIMSON),
  sphere(0, 0.66, 0, 0.26, 0.26, 0.24, '#E6D2A0', { n: 7 }),
  mirror(sphere(0.05, 0.78, 0.1, 0.045, 0.045, 0.03, 'black', { n: 4 })),
  cyl(0, 0.86, 0, 0.44, 0.03, 0.44, '#D9B455', { n: 8, r: [0, 0, -8] }),
  cyl(0.01, 0.87, 0, 0.22, 0.15, 0.22, '#C9A040', { n: 7, taper: 0.2, r: [0, 0, -8] }),
  grp(1, [0.26, 0.66, 0], { anim: 'bob', sp: 0.7, amp: 0.015 },
    sphere(0.26, 0.65, 0, 0.12, 0.12, 0.2, 'black', { n: 5 }),
    cone(0.26, 0.73, 0.08, 0.04, 0.07, 0.04, 'orange', { n: 4, r: [90, 0, 0] })));

D('aurum_golden_leaf', 'Golden Leaf', 'deco', 'eco', 'A maple leaf in solid gilt, twice the height of a gardener. It is the only leaf in the Vale that nobody has to sweep up.',
  { cost: 3600, unlock: 14, shape: 'circle', w: 1.2, appeal: 7 },
  cyl(0, 0, 0, 1.0, 0.12, 1.0, '#EDE4D0', { n: 8 }),
  cyl(0, 0.12, 0, 0.5, 0.32, 0.5, CRIMSON, { n: 8, taper: 0.12 }),
  grp(1, [0, 0.44, 0], { anim: 'swing', ax: [0, 1, 0], sp: 0.25, amp: 25 },
    cyl(0, 0.42, 0, 0.06, 0.36, 0.06, GOLD2, { n: 5 }),
    cyl(0, 0.86, -0.03, 0.52, 0.06, 0.52, GOLD, { n: 6, r: [90, 0, 0], e: 0.25 }),
    pyr(0, 0.76, 0, 0.56, 0.8, 0.06, GOLD, { e: 0.25 }),
    mirror(pyr(0, 0.8, 0, 0.5, 0.62, 0.06, GOLD, { r: [0, 0, 50], e: 0.25 }), pyr(0, 0.72, 0, 0.34, 0.44, 0.06, GOLD2, { r: [0, 0, 106], e: 0.2 }),
      pyr(0.16, 1.04, 0, 0.14, 0.2, 0.05, GOLD, { r: [0, 0, -38], e: 0.25 })),
    box(0, 0.7, 0.035, 0.03, 0.78, 0.02, '#FFF1B0', { e: 0.6 })));

export default list;
