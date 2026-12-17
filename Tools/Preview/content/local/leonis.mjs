// Leonis Plains — local specialities. Golden-hour savanna: straw grass, red earth, flamingo-pink soda lakes,
// flat-top acacias and fat baobabs.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush, scaled } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('leonis');
const BARK = '#A8907E', BARK2 = '#94796A', CANOPY = '#6F8A38', CANOPY2 = '#8DA548';
const STRAW = '#E2C27E', STRAW2 = '#D8B86E', EARTH = '#B9623C', EARTH2 = '#A55634', SALT = '#FAF1E2', SALTPAN = '#EFE2CC';
const SODA = '#EC8AA4', SODA2 = '#F6B3C4', FLAMINGO = '#FF6F9E', THORN = '#C9AE6A', ACACIA = '#7C8E38', ACACIA2 = '#97A94A';
const GIRAFFE = '#E8B55A', SPOT = '#9A5A2A', HORN = '#5B4636', ZEBRA = '#F4F1EA', ELE = '#A39FAA', ELE2 = '#8F8A98', SPRAY = '#FFD6E1';
const D2R = Math.PI / 180, r3 = v => Math.round(v * 1000) / 1000;

/** Turns parts about the vertical axis through the origin (degrees, +Z toward +X). */
const turn = (deg, ...parts) => parts.flat(Infinity).map(p => {
  const c = Math.cos(deg * D2R), s = Math.sin(deg * D2R), [x, y, z] = p.p, r = p.r || [0, 0, 0];
  return { ...p, p: [r3(c * x + s * z), y, r3(-s * x + c * z)], r: [r[0], r3(r[1] + deg), r[2]], ...(p.pv ? { pv: [r3(c * p.pv[0] + s * p.pv[2]), p.pv[1], r3(-s * p.pv[0] + c * p.pv[2])] } : {}) };
});
/** A flat-top acacia, s = scale. */
const acacia = (x, y, z, s = 1) => [
  cyl(x, y, z, 0.1 * s, 0.86 * s, 0.1 * s, THORN, { n: 5, taper: 0.35, r: [0, 0, -6] }),
  cyl(x + 0.02 * s, y + 0.46 * s, z, 0.06 * s, 0.42 * s, 0.06 * s, THORN, { n: 4, taper: 0.5, r: [0, 0, 38] }),
  sphere(x - 0.04 * s, y + 0.8 * s, z, 1.0 * s, 0.15 * s, 0.84 * s, ACACIA, { n: 7, sway: 0.3 }),
  sphere(x + 0.12 * s, y + 0.9 * s, z + 0.04 * s, 0.58 * s, 0.12 * s, 0.5 * s, ACACIA2, { n: 6, sway: 0.4 }),
];
/** A giraffe facing +X with its spotted flank to +Z, standing at y0 (about 1.45 tall). */
const giraffe = (y0 = 0) => [
  [[0.16, 0.07], [0.16, -0.07], [-0.15, 0.07], [-0.15, -0.07]].map(([x, z]) => cyl(x, y0, z, 0.06, 0.62, 0.06, GIRAFFE, { n: 4, taper: 0.25 })),
  sphere(0, y0 + 0.52, 0, 0.54, 0.3, 0.28, GIRAFFE, { n: 7, r: [0, 0, 10] }),
  beam('cyl', [0.17, y0 + 0.7, 0], [0.36, y0 + 1.3, 0], 0.13, 0.13, GIRAFFE, { n: 5, taper: 0.45 }),
  sphere(0.33, y0 + 1.22, 0, 0.3, 0.14, 0.13, GIRAFFE, { n: 6, r: [0, 0, -18] }),
  cyl(0.29, y0 + 1.32, 0.035, 0.035, 0.12, 0.035, HORN, { n: 4 }), cyl(0.29, y0 + 1.32, -0.035, 0.035, 0.12, 0.035, HORN, { n: 4 }),
  sphere(-0.02, y0 + 0.62, 0.115, 0.17, 0.13, 0.06, SPOT, { n: 5 }), sphere(0.27, y0 + 0.97, 0.045, 0.08, 0.1, 0.05, SPOT, { n: 4 }),
];

// ============================================================================================ facilities
F('leonis_safari_lodge', 'Safari Lodge', 'stay', 'cabin', 'Thatched round huts on a deck above the long grass, with lanterns, an acacia and a dawn chorus. The dawn chorus is mostly zebras.',
  { cost: 2600, upkeep: 66, unlock: 4, w: 3.0, d: 2.6, capacity: 12, price: 62, need: 'rest', satisfy: 100, activity: 'sleep', staff: 1, appeal: 1.5 },
  box(0, 0, 0, 2.96, 0.06, 2.56, STRAW),
  // the raised deck on stilts, steps up from the grass
  box(0, 0.24, -0.2, 2.8, 0.08, 1.86, 'wood'),
  mirror(cyl(1.3, 0.04, 0.64, 0.09, 0.22, 0.09, 'wood', { n: 5 }), cyl(1.3, 0.04, -1.04, 0.09, 0.22, 0.09, 'wood', { n: 5 })),
  beam('box', [0.25, 0.04, 1.14], [0.25, 0.3, 0.74], 0.46, 0.06, 'wood'),
  // the big hut and two little ones, thatched
  cyl(0.25, 0.32, -0.55, 1.0, 0.6, 1.0, 'primary', { n: 9 }),
  cone(0.25, 0.86, -0.55, 1.36, 0.78, 1.36, 'roof', { n: 9 }),
  cone(0.25, 1.5, -0.55, 0.24, 0.3, 0.24, STRAW2, { n: 5 }),
  door(0.25, 0.32, -0.06, 0.26, 0.4),
  [[0.95, 0.22], [-0.72, 0.22]].map(([x, z]) => [
    cyl(x, 0.32, z, 0.72, 0.5, 0.72, 'primary', { n: 8 }),
    cone(x, 0.76, z, 0.98, 0.62, 0.98, 'roof', { n: 8 }),
    cone(x, 1.28, z, 0.18, 0.22, 0.18, STRAW2, { n: 5 }),
    win(x, 0.46, z + 0.35, 0.2, 0.22),
  ]),
  // lanterns on the corners, and an acacia growing up through the deck
  mirror(cyl(1.3, 0.32, 0.66, 0.05, 0.46, 0.05, 'wood', { n: 4 }), sphere(1.3, 0.74, 0.66, 0.13, 0.16, 0.13, 'orange', { n: 5, e: 1 })),
  acacia(-1.0, 0.32, -0.86, 0.84),
  lvl(2, cyl(0.95, 0.04, 1.0, 0.44, 0.06, 0.44, '#8A847E', { n: 7 }),
    cone(0.95, 0.08, 1.0, 0.22, 0.3, 0.22, 'orange', { n: 5, e: 1, anim: 'pulse', sp: 2, amp: 0.2 }),
    box(1.32, 0.04, 1.0, 0.12, 0.1, 0.42, 'wood')),
  lvl(3, cyl(0.25, 1.7, -0.55, 0.03, 0.42, 0.03, 'wood', { n: 4 }), box(0.37, 1.96, -0.55, 0.22, 0.13, 0.015, 'accent', { anim: 'sway', sp: 0.8, amp: 0.05 }),
    beam('cyl', [0.62, 0.86, 0.5], [-0.4, 0.86, 0.5], 0.012, 0.012, 'dark', { n: 3 }),
    [0.38, 0.12, -0.14].map(x => sphere(x, 0.76, 0.5, 0.08, 0.1, 0.08, 'light', { n: 4, e: 1 }))),
);

{
  // Two zebra jeeps on one spin group, driving the way the group turns; the island holds a baobab and a giraffe.
  const R = 1.2, BX = -0.28, BZ = -0.26;
  const jeep = (a, c) => shift(R * Math.sin(a * D2R), 0, R * Math.cos(a * D2R), turn(a + 90,
    cyl(-0.19, 0.13, 0.18, 0.15, 0.38, 0.15, 'dark', { n: 6, r: [0, 0, -90] }),
    cyl(-0.19, 0.13, -0.18, 0.15, 0.38, 0.15, 'dark', { n: 6, r: [0, 0, -90] }),
    box(0, 0.12, 0, 0.32, 0.17, 0.64, ZEBRA),
    box(0, 0.11, 0.15, 0.33, 0.19, 0.06, 'black', { r: [18, 0, 0] }), box(0, 0.11, -0.12, 0.33, 0.19, 0.06, 'black', { r: [18, 0, 0] }),
    box(0, 0.29, 0.15, 0.3, 0.16, 0.03, 'glass', { r: [-12, 0, 0] }),
    box(0, 0.45, -0.07, 0.36, 0.03, 0.46, c),
    sphere(0.06, 0.29, -0.08, 0.15, 0.12, 0.15, THORN, { n: 5 })));
  F('leonis_jeep_safari', 'Jeep Safari', 'ride', 'directions_car', 'Zebra-striped jeeps loop the old baobab while the guide points out a giraffe. The giraffe is a statue. Nobody has told the guide.',
    { cost: 3600, upkeep: 90, unlock: 5, shape: 'circle', w: 3.4, capacity: 16, visit: 18, price: 20, need: 'fun', satisfy: 78, activity: 'ride', outdoor: true, staff: 2, appeal: 1.5 },
    cyl(0, 0, 0, 3.36, 0.06, 3.36, STRAW, { n: 18 }),
    cyl(0, 0.02, 0, 3.04, 0.04, 3.04, EARTH, { n: 18 }),
    cyl(0, 0.03, 0, 1.76, 0.06, 1.76, STRAW2, { n: 14 }),
    // the island: a baobab and a giraffe
    cyl(BX, 0.09, BZ, 0.56, 0.62, 0.56, BARK, { n: 7, taper: 0.28 }),
    cyl(BX, 0.6, BZ, 0.08, 0.36, 0.08, BARK, { n: 4, taper: 0.45, r: [0, 0, 50] }),
    cyl(BX, 0.6, BZ, 0.08, 0.34, 0.08, BARK, { n: 4, taper: 0.45, r: [0, 0, -46] }),
    cyl(BX, 0.62, BZ, 0.07, 0.32, 0.07, BARK, { n: 4, taper: 0.45, r: [-48, 0, 0] }),
    sphere(BX - 0.28, 0.8, BZ, 0.36, 0.13, 0.32, CANOPY, { n: 6, sway: 0.35 }),
    sphere(BX + 0.26, 0.8, BZ, 0.34, 0.12, 0.3, CANOPY2, { n: 6, sway: 0.35 }),
    sphere(BX, 0.82, BZ - 0.25, 0.32, 0.12, 0.3, CANOPY2, { n: 6, sway: 0.35 }),
    shift(0.26, 0, 0.3, scaled(0.72, giraffe(0.12))),
    // the entrance arch, on the front corner
    turn(40, mirror(cyl(0.42, 0.04, 1.56, 0.07, 0.66, 0.07, 'wood', { n: 4 })), box(0, 0.56, 1.56, 0.96, 0.18, 0.05, 'roof', { e: 0.5 })),
    grp(1, [0, 0, 0], { anim: 'spin', sp: 28 }, jeep(0, 'accent'), jeep(180, 'secondary')),
    lvl(2, cone(0.42, 0.06, -0.3, 0.3, 0.5, 0.3, EARTH, { n: 6 }), cone(0.52, 0.06, -0.24, 0.16, 0.32, 0.16, EARTH2, { n: 5 })),
    lvl(3, grp(2, [-0.7, 1.6, -0.75], { anim: 'bob', sp: 0.25, amp: 0.1 },
      sphere(-0.7, 1.72, -0.75, 0.6, 0.76, 0.6, 'roof', { n: 8 }), box(-0.7, 1.52, -0.75, 0.18, 0.14, 0.18, 'wood'),
      beam('cyl', [-0.7, 1.52, -0.75], [-0.5, 0.09, -0.5], 0.015, 0.015, 'dark', { n: 3 }))),
  );
}

{
  const T = [0, 1.6, -0.3];
  const tips = [[0.78, 2.04, -0.32], [-0.76, 2.0, -0.4], [0.06, 2.1, -1.0], [0.48, 2.12, 0.18], [-0.44, 2.16, 0.16]];
  // a point round the trunk: angle a from the front, radius r, height y
  const at = (a, r, y = 0) => [r3(r * Math.sin(a * D2R)), y, r3(-0.3 + r * Math.cos(a * D2R))];
  F('leonis_baobab_bar', 'The Baobab Bar', 'night', 'local_bar', 'A bar inside a thousand-year-old baobab, lanterns in its branches. The tree has seen empires fall and is not impressed by your dancing.',
    { cost: 5200, upkeep: 130, unlock: 7, shape: 'circle', w: 3.0, capacity: 18, visit: 18, price: 20, need: 'fun', satisfy: 76, activity: 'eat', night: true, staff: 1, appeal: 2 },
    cyl(0, 0, 0, 2.96, 0.1, 2.96, 'wood', { n: 16 }),
    cyl(0, 0.1, -0.3, 1.5, 0.22, 1.5, BARK2, { n: 9, taper: 0.15 }),
    cyl(0, 0.1, -0.3, 1.34, 1.54, 1.34, BARK, { n: 9, taper: 0.2 }),
    // the doorway into the trunk and the sign over it
    box(0, 0.1, 0.33, 0.38, 0.46, 0.1, '#FFB347', { e: 0.9 }),
    cyl(0, 0.56, 0.29, 0.38, 0.1, 0.38, '#FFB347', { n: 8, e: 0.9, r: [90, 0, 0] }),
    box(0, 0.84, 0.28, 0.56, 0.18, 0.06, 'roof', { e: 0.5 }),
    // branches, flat canopies and a lantern under each
    tips.map(t => beam('cyl', T, t, 0.17, 0.17, BARK, { n: 5, taper: 0.5 })),
    tips.map(([x, y, z], i) => sphere(x, y - 0.05, z, 0.64, 0.16, 0.56, i % 2 ? CANOPY2 : CANOPY, { n: 6, sway: 0.35 })),
    tips.map(([x, y, z], i) => sphere(r3(x * 0.86), y - 0.44, z, 0.15, 0.18, 0.15, i % 2 ? 'orange' : 'yellow', { n: 5, e: 1 })),
    // the counter round the side, a serving hatch in the trunk, bottles and stools
    box(...at(50, 0.95, 0.1), 0.82, 0.36, 0.24, 'primary', { r: [0, 50, 0] }),
    box(...at(50, 0.97, 0.46), 0.88, 0.04, 0.32, 'accent', { r: [0, 50, 0] }),
    box(...at(50, 0.6, 0.46), 0.38, 0.26, 0.08, 'glass', { e: 0.9, r: [0, 50, 0] }),
    [40, 58].map((a, i) => cyl(...at(a, 0.92, 0.5), 0.06, 0.16, 0.06, i ? 'teal' : 'pink', { n: 5, e: 0.7 })),
    [32, 50, 68].map(a => cyl(...at(a, 1.3, 0.1), 0.16, 0.24, 0.16, 'accent', { n: 6 })),
    lvl(2, [[-0.9, 0.55], [-0.35, 0.95]].map(([x, z]) => [cyl(x, 0.1, z, 0.36, 0.2, 0.36, 'wood', { n: 7 }),
      cyl(x, 0.3, z, 0.07, 0.08, 0.07, 'light', { n: 5, e: 1, anim: 'pulse', sp: 1.5, amp: 0.15 })])),
    lvl(3, beam('cyl', [0.44, 1.66, 0.17], [-0.4, 1.7, 0.15], 0.012, 0.012, 'dark', { n: 3 }),
      [0.22, 0.02, -0.18].map((x, i) => sphere(x, 1.6, 0.16, 0.08, 0.1, 0.08, ['pink', 'yellow', 'teal'][i], { n: 4, e: 1 }))),
  );
}

{
  const flamingo = (x, y, z, deg) => shift(x, y, z, turn(deg,
    cyl(0.02, 0, 0, 0.03, 0.42, 0.03, FLAMINGO, { n: 4 }),
    sphere(-0.02, 0.36, 0, 0.28, 0.17, 0.15, FLAMINGO, { n: 6, r: [0, 0, 8] }),
    beam('cyl', [0.08, 0.46, 0], [0.13, 0.76, 0], 0.045, 0.045, FLAMINGO, { n: 4 }),
    sphere(0.08, 0.72, 0, 0.12, 0.09, 0.09, FLAMINGO, { n: 5 }),
    cone(0.13, 0.77, 0, 0.05, 0.11, 0.05, 'black', { n: 4, r: [0, 0, -115] })));
  F('leonis_soda_springs', 'Flamingo Soda Springs', 'spa', 'hot_tub', 'Terraced pink soda pools in crusts of white salt. Guests soak until they match the flamingos, which is roughly what the flamingos intended.',
    { cost: 8800, upkeep: 215, unlock: 9, shape: 'circle', w: 3.2, capacity: 22, visit: 22, price: 30, need: 'relax', satisfy: 88, activity: 'relax', show: true, outdoor: true, staff: 2, appeal: 3, stand: [-0.15, 0.55, 0.6, 0.32] },
    cyl(0, 0, 0, 3.16, 0.05, 3.16, SALTPAN, { n: 16 }),
    // three terraced pools, each with a lip of white salt; guests soak in the big one at the front
    cyl(-0.3, 0.05, -0.82, 1.42, 0.45, 1.0, SALT, { n: 10, taper: 0.06 }), cyl(-0.3, 0.05, -0.82, 1.24, 0.48, 0.84, SODA, { n: 10, e: 0.25 }),
    torus(-0.3, 0.49, -0.82, 1.3, 0.07, 0.9, SALT, { n: 10 }),
    cyl(0.62, 0.05, -0.28, 1.3, 0.25, 1.0, SALT, { n: 10, taper: 0.06 }), cyl(0.62, 0.05, -0.28, 1.12, 0.28, 0.84, SODA, { n: 10, e: 0.25 }),
    torus(0.62, 0.29, -0.28, 1.18, 0.07, 0.9, SALT, { n: 10 }),
    cyl(-0.15, 0.03, 0.55, 2.02, 0.07, 1.26, SODA, { n: 12, e: 0.25 }),
    torus(-0.15, 0.05, 0.55, 2.12, 0.07, 1.36, SALT, { n: 12 }),
    // overflow streaks down the salt walls, terrace to terrace
    beam('box', [0.21, 0.54, -0.53], [0.253, 0.32, -0.505], 0.26, 0.03, SODA2, { e: 0.3 }),
    beam('box', [0.26, 0.34, 0.12], [0.226, 0.1, 0.157], 0.28, 0.03, SODA2, { e: 0.3 }),
    sphere(-0.45, 0.08, 0.42, 0.1, 0.08, 0.1, 'white', { n: 4, anim: 'bob', sp: 0.9, amp: 0.02 }),
    sphere(0.2, 0.08, 0.75, 0.08, 0.07, 0.08, 'white', { n: 4, anim: 'bob', sp: 1.1, amp: 0.02 }),
    // flamingos, loungers and a parasol on the salt flat
    flamingo(0.78, 0.33, -0.32, -30), flamingo(-1.05, 0.05, -0.05, 200),
    lounger(1.3, 0.05, 0.3, 'accent', -20), lounger(1.12, 0.05, 0.78, 'accent', -35),
    parasol(1.05, 0.05, 0.52, 'roof', 0.56, 0.62),
    lvl(2, flamingo(-0.6, 0.53, -0.9, 150)),
    lvl(3, lamp(-1.05, 0.05, 1.05, 0.55), lamp(0.62, 0.05, 1.3, 0.55)),
  );
}

// ============================================================================================ decorations
D('leonis_baobab', 'Baobab Tree', 'nature', 'park', 'A thousand years old, fat as a water tower and upside down, according to legend. It stores water in its trunk and gossip in its branches.',
  { cost: 140, unlock: 4, shape: 'circle', w: 1.0, appeal: 2.2 },
  cyl(0, 0, 0, 0.62, 0.78, 0.62, BARK, { n: 8, taper: 0.28 }),
  cyl(0, 0, 0, 0.7, 0.16, 0.7, BARK2, { n: 8, taper: 0.1 }),
  cyl(0, 0.7, 0, 0.11, 0.42, 0.11, BARK, { n: 5, taper: 0.45, r: [0, 0, 52] }),
  cyl(0, 0.7, 0, 0.11, 0.38, 0.11, BARK, { n: 5, taper: 0.45, r: [0, 0, -48] }),
  cyl(0, 0.72, 0, 0.1, 0.4, 0.1, BARK, { n: 5, taper: 0.45, r: [50, 0, 0] }),
  cyl(0, 0.72, 0, 0.1, 0.34, 0.1, BARK, { n: 5, taper: 0.45, r: [-46, 0, 0] }),
  sphere(-0.34, 0.92, 0, 0.36, 0.14, 0.3, CANOPY, { n: 6, sway: 0.35 }),
  sphere(0.31, 0.92, 0, 0.32, 0.13, 0.3, CANOPY2, { n: 6, sway: 0.35 }),
  sphere(0, 0.95, 0.3, 0.3, 0.12, 0.28, CANOPY2, { n: 6, sway: 0.35 }),
  sphere(0, 0.92, -0.26, 0.3, 0.13, 0.28, CANOPY, { n: 6, sway: 0.35 }));

D('leonis_giraffe', 'Giraffe Statue', 'deco', 'pets', 'Tall, spotted and looking down on everyone, which is only fair given the view. Hats left on the horns are returned to reception.',
  { cost: 280, unlock: 4, shape: 'circle', w: 0.9, appeal: 2.6 },
  cyl(0, 0, 0, 0.62, 0.08, 0.62, '#D9C3A0', { n: 8 }),
  shift(-0.1, 0, 0, giraffe(0.08)));

{
  const zebra = () => [
    [[0.13, 0.06], [0.13, -0.06], [-0.13, 0.06], [-0.13, -0.06]].map(([x, z]) => cyl(x, 0, z, 0.055, 0.32, 0.055, ZEBRA, { n: 4 })),
    sphere(0, 0.24, 0, 0.44, 0.24, 0.22, ZEBRA, { n: 7 }),
    cyl(0.08, 0.36, 0, 0.27, 0.05, 0.25, 'black', { n: 7, r: [0, 0, 90] }),
    cyl(-0.06, 0.36, 0, 0.26, 0.05, 0.24, 'black', { n: 7, r: [0, 0, 90] }),
    beam('cyl', [0.14, 0.44, 0], [0.36, 0.04, 0], 0.13, 0.13, ZEBRA, { n: 5, taper: 0.45 }),
  ];
  D('leonis_watering_hole', 'Watering Hole', 'deco', 'water_drop', 'A little pink pond, some reeds and a zebra statue having a drink. It has been bending down for years and still has not finished.',
    { cost: 450, unlock: 6, shape: 'circle', w: 1.4, appeal: 3.5 },
    cyl(0.08, 0, -0.06, 1.22, 0.05, 1.06, EARTH, { n: 10 }),
    cyl(0.12, 0.02, -0.08, 0.92, 0.045, 0.78, SODA, { n: 10, e: 0.2 }),
    cone(0.42, 0.02, -0.36, 0.12, 0.56, 0.12, '#8E9A3C', { n: 4, sway: 0.6, r: [0, 0, -8] }),
    cone(0.5, 0.02, -0.24, 0.1, 0.44, 0.1, '#A9B04A', { n: 4, sway: 0.7, r: [10, 0, 6] }),
    shift(-0.34, 0.02, 0.26, turn(32, zebra())));
}

{
  const elephant = () => [
    sphere(-0.12, 0.06, 0, 0.66, 0.56, 0.56, ELE, { n: 7 }),
    sphere(0.2, 0.32, 0, 0.42, 0.42, 0.4, ELE, { n: 7 }),
    sphere(0.06, 0.32, 0.27, 0.3, 0.44, 0.06, ELE2, { n: 6, r: [0, 62, 0] }),
    sphere(0.06, 0.32, -0.27, 0.3, 0.44, 0.06, ELE2, { n: 6, r: [0, -62, 0] }),
    // the trunk rises and the spray arcs off to the elephant's right, into the basin
    beam('cyl', [0.38, 0.44, 0], [0.5, 0.66, -0.02], 0.13, 0.13, ELE, { n: 5, taper: 0.15 }),
    beam('cyl', [0.5, 0.66, -0.02], [0.5, 0.94, -0.05], 0.11, 0.11, ELE, { n: 5, taper: 0.35 }),
    beam('box', [0.5, 0.95, -0.05], [0.51, 1.04, -0.17], 0.04, 0.08, SPRAY, { e: 0.5 }),
    beam('box', [0.51, 1.04, -0.17], [0.52, 0.88, -0.32], 0.04, 0.08, SPRAY, { e: 0.5 }),
    beam('box', [0.52, 0.88, -0.32], [0.53, 0.12, -0.44], 0.04, 0.08, SPRAY, { e: 0.5 }),
    cone(0.53, 0.1, -0.44, 0.2, 0.12, 0.2, SPRAY, { n: 6, e: 0.4, anim: 'pulse', sp: 1.6, amp: 0.2 }),
  ];
  D('leonis_elephant_fountain', 'Elephant Fountain', 'deco', 'water', 'An elephant spraying a perfect arc of pink water into a basin. Stand well back: it never forgets, and it never misses.',
    { cost: 1200, unlock: 8, shape: 'circle', w: 1.4, appeal: 5 },
    cyl(0, 0, 0, 1.36, 0.14, 1.36, '#D9C3A0', { n: 10 }),
    cyl(0, 0.1, 0, 1.18, 0.05, 1.18, SODA, { n: 10, e: 0.25 }),
    shift(-0.2, 0, -0.18, turn(-45, elephant())));
}

export default list;
