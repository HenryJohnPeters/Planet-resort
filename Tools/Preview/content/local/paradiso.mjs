// Paradiso Prime — local specialities. Azure sky, bright cyan sea, golden sand and lush green; palms, puffball and
// umbrella trees. Surf, coconuts, luau nights, shipwrecks and buried treasure.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush, palm } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('paradiso');
const SAND = '#F2DFA6', SAND2 = '#E6CF95', TRUNK = '#B98A5A', TRUNK2 = '#9A6B43';
const LEAF = '#5DBB63', LEAF2 = '#3A9454', LEAF3 = '#93D56E', LEAF4 = '#C3EC93', BLOSSOM = '#E48BC8';
const ROCK = '#A69C94', ROCK2 = '#8F877F', MOSS = '#5FB86C', LAGOON = '#3FD9D0', FALLS = '#A8E8FF', FOAM = '#F2FCFF';
const THATCH = '#D9B26A', THATCH2 = '#C49A52', GOLD = '#EDBE4F', GOLD2 = '#D49F33', BANANA = '#FFD84A';
const D2R = Math.PI / 180, r3 = v => Math.round(v * 1000) / 1000;

/** Rotation matrix for Unity Euler degrees (Z, then X, then Y). */
function eul([x, y, z]) {
  const [cx, sx, cy, sy, cz, sz] = [x, x, y, y, z, z].map((v, i) => (i % 2 ? Math.sin : Math.cos)(v * D2R));
  return [[cy * cz + sy * sx * sz, -cy * sz + sy * sx * cz, sy * cx], [cx * sz, cx * cz, -sx], [-sy * cz + cy * sx * sz, sy * sz + cy * sx * cz, cy * cx]];
}
/** Rolls parts about the X axis through (y0, z0): a ship listing on its side. Any part rotation is composed. */
function heel(deg, y0, z0, ...parts) {
  const c = Math.cos(deg * D2R), s = Math.sin(deg * D2R);
  const rot = ([x, y, z]) => [x, y0 + c * (y - y0) - s * (z - z0), z0 + s * (y - y0) + c * (z - z0)].map(r3);
  return parts.flat(Infinity).map(p => {
    const m = eul(p.r || [0, 0, 0]);
    const k = [m[0], [0, 1, 2].map(j => c * m[1][j] - s * m[2][j]), [0, 1, 2].map(j => s * m[1][j] + c * m[2][j])];
    const r = [Math.asin(Math.max(-1, Math.min(1, -k[1][2]))), Math.atan2(k[0][2], k[2][2]), Math.atan2(k[1][0], k[1][1])].map(v => r3(v / D2R));
    return { ...p, p: rot(p.p), r, ...(p.pv ? { pv: rot(p.pv) } : {}) };
  });
}
/** Turns parts about the vertical axis through the origin (degrees, +Z toward +X). */
const turn = (deg, ...parts) => parts.flat(Infinity).map(p => {
  const c = Math.cos(deg * D2R), s = Math.sin(deg * D2R), [x, y, z] = p.p, r = p.r || [0, 0, 0];
  return { ...p, p: [r3(c * x + s * z), y, r3(-s * x + c * z)], r: [r[0], r3(r[1] + deg), r[2]], ...(p.pv ? { pv: [r3(c * p.pv[0] + s * p.pv[2]), p.pv[1], r3(-s * p.pv[0] + c * p.pv[2])] } : {}) };
});
/** A tiki torch standing on the luau's sand. */
const torch = (x, z, h = 0.66) => [
  cyl(x, 0.04, z, 0.05, h, 0.05, 'wood', { n: 4 }),
  cone(x, 0.02 + h, z, 0.15, 0.26, 0.15, 'orange', { n: 5, e: 1, anim: 'pulse', sp: 2, amp: 0.2 }),
];

// ============================================================================================ facilities
F('paradiso_luau', 'Luau Feast Pit', 'food', 'outdoor_grill', 'A whole roast turning over the embers, long tables under the thatch and tiki torches. Grass skirts optional; second helpings compulsory.',
  { cost: 2200, upkeep: 55, unlock: 4, w: 2.8, d: 2.4, capacity: 12, visit: 18, price: 16, need: 'food', satisfy: 72, activity: 'eat', outdoor: true, staff: 1, appeal: 1.5 },
  box(0, 0, 0, 2.76, 0.06, 2.36, SAND),
  // the pavilion: four posts and a deep thatched hip roof
  box(0, 0.04, -0.42, 2.3, 0.05, 1.36, 'wood'),
  mirror(cyl(1.02, 0.04, -0.98, 0.09, 0.84, 0.09, 'wood', { n: 5 }), cyl(1.02, 0.04, 0.16, 0.09, 0.84, 0.09, 'wood', { n: 5 })),
  box(0, 0.82, -0.42, 2.64, 0.1, 1.54, THATCH),
  box(0, 0.92, -0.42, 2.48, 0.54, 1.4, 'roof', { taper: 0.62 }),
  cone(0, 1.44, -0.42, 0.28, 0.26, 0.28, THATCH2, { n: 5 }),
  // two long low tables, laid with cloths, and the spread: pineapple, papaya, coconut
  [-0.78, -0.18].map(z => [box(0, 0.09, z, 1.8, 0.14, 0.34, 'wood'), box(0, 0.23, z, 1.86, 0.03, 0.26, 'secondary')]),
  sphere(-0.45, 0.25, -0.78, 0.13, 0.17, 0.13, '#F2B233', { n: 6 }), sphere(0.42, 0.25, -0.78, 0.16, 0.1, 0.16, 'red', { n: 6 }),
  sphere(0.1, 0.25, -0.18, 0.18, 0.12, 0.18, '#8B5A2B', { n: 6 }),
  // the roasting pit, out front: a whole roast turning on the spit
  cyl(0, 0.04, 0.78, 0.9, 0.1, 0.52, ROCK, { n: 8 }),
  cyl(0, 0.06, 0.78, 0.72, 0.1, 0.38, '#FF7A2E', { n: 8, e: 1, anim: 'pulse', sp: 1.3, amp: 0.08 }),
  mirror(cyl(0.42, 0.04, 0.78, 0.05, 0.46, 0.05, 'wood', { n: 4 })),
  beam('cyl', [-0.48, 0.47, 0.78], [0.48, 0.47, 0.78], 0.03, 0.03, 'metal', { n: 4 }),
  grp(1, [0, 0.47, 0.78], { anim: 'spin', ax: [1, 0, 0], sp: 30 },
    sphere(-0.05, 0.33, 0.78, 0.46, 0.28, 0.28, '#A8582C', { n: 7 }),
    sphere(0.2, 0.37, 0.78, 0.18, 0.2, 0.2, '#A8582C', { n: 6 }),
    sphere(0.3, 0.42, 0.78, 0.09, 0.09, 0.09, 'red', { n: 5 })),
  // tiki torches lining the way in
  mirror(torch(1.25, 1.05), torch(1.25, 0.45)),
  lvl(2, cyl(-0.82, 0.04, 0.72, 0.24, 0.6, 0.22, '#8A5A3C', { n: 6 }), box(-0.82, 0.44, 0.83, 0.17, 0.06, 0.03, 'yellow'),
    box(-0.82, 0.26, 0.83, 0.14, 0.05, 0.03, 'white'), cone(-0.82, 0.64, 0.72, 0.34, 0.18, 0.3, 'leaf', { n: 6 })),
  lvl(3, [-0.9, -0.45, 0, 0.45, 0.9].map((x, i) => sphere(x, 0.72, 0.36, 0.11, 0.11, 0.11, ['pink', 'yellow', 'orange', 'pink', 'yellow'][i], { n: 4, e: 1 })),
    cyl(0.82, 0.04, 0.82, 0.22, 0.3, 0.22, 'accent', { n: 6 })),
);

{
  // The boat leads, the banana follows: both ride one spin group round the palm island.
  const R = 1.1, BOAT = 75, NANA = 5, NANA2 = -62;
  const at = (a, f = 0, r = R) => [r3(r * Math.sin(a * D2R) + f * Math.cos(a * D2R)), r3(r * Math.cos(a * D2R) - f * Math.sin(a * D2R))];
  const pt = (a, f, y) => { const [x, z] = at(a, f); return [x, y, z]; };
  const yaw = a => [0, a + 90, 0];
  const banana = (a, riders) => [
    sphere(...pt(a, 0, -0.04), 0.3, 0.28, 1.08, BANANA, { n: 8, r: yaw(a) }),
    cone(...pt(a, 0.5, 0.1), 0.09, 0.14, 0.09, '#7A9A2E', { n: 4, r: [90, a + 90, 0] }),
    riders.map((c, i) => sphere(...pt(a, 0.28 - i * 0.28, 0.17), 0.15, 0.19, 0.15, c, { n: 5 })),
  ];
  F('paradiso_banana_boat', 'Banana Boat Bonanza', 'ride', 'directions_boat', 'A speedboat, a rope and a giant inflatable banana. Everyone falls off at the corner, and everyone gets straight back on.',
    { cost: 3400, upkeep: 85, unlock: 5, shape: 'circle', w: 3.2, capacity: 14, visit: 14, price: 18, need: 'fun', satisfy: 78, activity: 'ride', outdoor: true, water: true, staff: 1, appeal: 1.5 },
    // a roped-off lagoon (it also hides the dark float the game puts under water rides), the wake ring on top
    cyl(0, 0, 0, 3.18, 0.08, 3.18, '#62D8EE', { n: 18, e: 0.15 }),
    torus(0, 0.04, 0, 2 * R + 0.06, 0.08, 2 * R + 0.06, FOAM, { n: 18 }),
    // palm island in the middle of the course
    sphere(0, -0.2, 0, 1.0, 0.4, 1.0, SAND, { n: 8 }),
    palm(0.05, 0.12, -0.06, 0.95, 0.85),
    box(-0.24, 0.1, 0.16, 0.13, 0.48, 0.04, 'accent', { r: [0, 20, 12] }),
    // the jetty and its buoys
    box(0, 0.04, 1.45, 0.4, 0.12, 0.26, 'wood'), mirror(cyl(0.16, 0.04, 1.36, 0.07, 0.24, 0.07, 'wood', { n: 4 })),
    cyl(-0.14, 0.16, 1.5, 0.03, 0.62, 0.03, 'wood', { n: 4 }), box(-0.04, 0.6, 1.5, 0.2, 0.12, 0.015, 'yellow', { anim: 'sway', sp: 0.8, amp: 0.05 }),
    ring(6, 1.47, (x, z, a, i) => sphere(x, 0.02, z, 0.14, 0.17, 0.14, i % 2 ? 'white' : 'red', { n: 5, anim: 'bob', sp: 0.6, amp: 0.02 }), 30),
    grp(1, [0, 0, 0], { anim: 'spin', sp: 42 },
      sphere(...pt(BOAT, 0, -0.06), 0.4, 0.32, 0.92, 'white', { n: 8, r: yaw(BOAT) }),
      box(...pt(BOAT, -0.12, 0.2), 0.3, 0.06, 0.44, 'secondary', { r: yaw(BOAT) }),
      box(...pt(BOAT, 0.12, 0.22), 0.3, 0.14, 0.03, 'glass', { r: [-25, BOAT + 90, 0] }),
      sphere(...pt(BOAT, -0.1, 0.22), 0.15, 0.19, 0.15, 'orange', { n: 5 }),
      box(...pt(BOAT, -0.44, -0.02), 0.12, 0.22, 0.1, 'dark', { r: yaw(BOAT) }),
      sphere(...pt(BOAT, -0.6, -0.05), 0.34, 0.12, 0.24, FOAM, { n: 5, r: yaw(BOAT) }),
      beam('cyl', pt(BOAT, -0.46, 0.18), pt(NANA, 0.56, 0.12), 0.018, 0.018, 'white', { n: 3 }),
      banana(NANA, ['pink', 'teal', 'orange'])),
    lvl(2, [beam('cyl', pt(NANA, -0.54, 0.12), pt(NANA2, 0.56, 0.12), 0.018, 0.018, 'white', { n: 3 }), banana(NANA2, ['purple', 'yellow', 'pink'])]
      .flat(Infinity).map(p => ({ ...p, g: 1, pv: [0, 0, 0] }))),
    lvl(3, parasol(-0.3, 0.12, -0.2, 'roof', 0.42, 0.46), mirror(sphere(0.16, 0.28, 1.36, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }))),
  );
}

{
  // The galleon is built upright, then rolled 9 degrees onto its back side as if the tide left it there.
  const DK = 0.78, HL = 1.55, HD = 0.625, LIST = -9;
  const hullZ = (x, y) => HD * Math.sqrt(Math.max(0, 1 - (x / HL) ** 2 - ((DK - y) / DK) ** 2));
  const ship = heel(LIST, 0, 0,
    dome(0, DK, 0, HL * 2, DK, HD * 2, 'secondary', { n: 10, r: [180, 0, 0] }),
    torus(0, DK - 0.04, 0, 3.12, 0.1, 1.28, 'accent', { n: 12 }),
    cyl(0, DK - 0.02, 0, 2.96, 0.05, 1.16, 'wood', { n: 10 }),
    // the rooms: the old captain's quarters on deck, portholes down the hull and a patch where the reef found her
    box(-0.95, DK, 0, 0.92, 0.56, 0.84, 'primary'), box(-0.95, DK + 0.56, 0, 1.04, 0.07, 0.96, 'roof'),
    win(-1.16, DK + 0.18, 0.43, 0.2, 0.24), win(-0.74, DK + 0.18, 0.43, 0.2, 0.24),
    sphere(-1.38, DK + 0.62, 0, 0.13, 0.17, 0.13, 'light', { n: 5, e: 1 }),
    [-0.62, -0.12, 0.38, 0.86].map(x => cyl(x, DK - 0.3, hullZ(x, DK - 0.3) - 0.03, 0.13, 0.06, 0.13, 'glass', { n: 6, e: 0.9, r: [90, 0, 0] })),
    box(0.62, DK - 0.45, hullZ(0.62, DK - 0.35) - 0.04, 0.3, 0.2, 0.05, 'wood', { r: [-25, 0, 8] }),
    // bowsprit, mast, yard, tattered sail and the crow's-nest suite
    beam('cyl', [1.38, DK + 0.06, 0], [1.74, DK + 0.4, 0], 0.07, 0.07, 'wood', { n: 4 }),
    cyl(0.22, DK, 0, 0.1, 2.15, 0.1, 'wood', { n: 5 }),
    cyl(0.22, DK + 1.12, -0.56, 0.05, 1.12, 0.05, 'wood', { n: 4, r: [90, 0, 0] }),
    box(0.27, DK + 0.42, -0.2, 0.03, 0.68, 0.62, 'white', { r: [3, 0, 3] }),
    box(0.27, DK + 0.66, 0.33, 0.03, 0.44, 0.3, 'white', { r: [-6, 0, 2] }),
    cyl(0.22, DK + 1.38, 0, 0.5, 0.32, 0.5, 'primary', { n: 8 }),
    box(0.22, DK + 1.46, 0.24, 0.17, 0.15, 0.04, 'glass', { e: 0.9 }),
    cone(0.22, DK + 1.7, 0, 0.62, 0.3, 0.62, 'roof', { n: 8 }),
    box(0.33, DK + 2.0, 0, 0.22, 0.13, 0.015, 'red', { anim: 'sway', sp: 0.8, amp: 0.06 }),
    lvl(2, beam('cyl', [1.72, DK + 0.4, 0], [0.24, DK + 1.36, 0], 0.012, 0.012, 'dark', { n: 3 }),
      [0.25, 0.5, 0.75].map(t => sphere(1.72 - t * 1.48, DK + 0.32 + t * 0.96, 0, 0.09, 0.11, 0.09, 'light', { n: 4, e: 1 }))),
    lvl(3, cyl(-1.32, DK + 0.62, -0.3, 0.04, 0.62, 0.04, 'wood', { n: 4 }), box(-1.18, DK + 1.04, -0.3, 0.26, 0.18, 0.015, 'black', { anim: 'sway', sp: 0.7, amp: 0.06 })),
  );
  // the rope ladder hangs from the gunwale to the sand (worked out after the roll, so it reaches the ground)
  const top = heel(LIST, 0, 0, box(0, DK + 0.06, HD, 0.1, 0.1, 0.1, 'wood'))[0].p;
  const lad = (x, t) => [x, r3(top[1] * (1 - t)), r3(top[2] + t * 0.42)];
  F('paradiso_shipwreck_inn', 'The Shipwreck Inn', 'stay', 'sailing', 'A galleon that ran aground two hundred years ago and never left. Sea-view portholes, a crow\'s-nest suite and absolutely no pirates. Officially.',
    { cost: 9000, upkeep: 220, unlock: 7, w: 3.6, d: 2.6, capacity: 20, price: 140, need: 'rest', satisfy: 100, activity: 'sleep', staff: 2, appeal: 2.5 },
    box(0, 0, 0, 3.56, 0.06, 2.56, SAND),
    sphere(0.1, -0.06, 0.2, 3.1, 0.3, 0.9, SAND2, { n: 8 }),
    ship,
    [0.5, 0.76].map(x => beam('cyl', lad(x, 0), lad(x, 1), 0.025, 0.025, '#D9C08A', { n: 3 })),
    [0.3, 0.6].map(t => beam('box', lad(0.5, t), lad(0.76, t), 0.04, 0.03, 'wood')),
    lvl(2, parasol(-1.3, 0.04, 0.92, 'accent', 0.5, 0.6), lounger(-0.95, 0.04, 0.95, 'white', 90)),
    lvl(3, cyl(1.3, 0.0, 0.95, 0.06, 0.34, 0.06, 'dark', { n: 4, r: [0, 0, -18] }), torus(1.4, 0.3, 0.95, 0.14, 0.04, 0.14, 'dark', { n: 6, r: [90, 0, 0] }),
      cone(1.26, 0.12, 0.95, 0.3, 0.12, 0.08, 'dark', { n: 4, r: [180, 0, 0] })),
  );
}

F('paradiso_falls', 'Paradise Falls', 'landmark', 'landscape', 'A palm-crowned crag pours a waterfall into a turquoise plunge pool. Guests gather on the deck to gasp, photograph it and get gently misted.',
  { cost: 14000, upkeep: 320, unlock: 10, w: 3.6, d: 3.2, capacity: 30, visit: 12, price: 10, need: 'fun', satisfy: 80, activity: 'watch', show: true, outdoor: true, staff: 1, appeal: 7, stand: [0, 1.2, 1.25, 0.2], look: [0, -0.5] },
  box(0, 0, 0, 3.56, 0.06, 3.16, LEAF3),
  // the crag and its mossy shoulders, palms on top
  cyl(0, 0.02, -0.95, 2.7, 1.8, 1.3, ROCK, { n: 7, taper: 0.38 }),
  cyl(-1.15, 0.02, -0.72, 1.2, 1.2, 1.2, ROCK2, { n: 6, taper: 0.45 }),
  cyl(1.15, 0.02, -0.85, 1.2, 0.9, 1.2, ROCK2, { n: 6, taper: 0.45 }),
  sphere(0, 1.66, -0.97, 1.8, 0.42, 0.88, MOSS, { n: 7 }),
  sphere(-1.15, 1.1, -0.72, 0.74, 0.3, 0.74, MOSS, { n: 6 }),
  sphere(1.15, 0.82, -0.85, 0.74, 0.28, 0.74, LEAF2, { n: 6 }),
  palm(-0.5, 1.95, -1.12, 1.05, 1.1), palm(0.5, 1.95, -1.02, 0.8, 0.95), palm(-1.2, 1.3, -0.8, 0.6, 0.75),
  // the falls and the plunge pool
  beam('box', [0, 1.84, -0.5], [0, 0.1, -0.16], 0.56, 0.06, FALLS, { e: 0.45 }),
  beam('box', [0, 1.84, -0.47], [0, 0.1, -0.12], 0.26, 0.04, '#FFFFFF', { e: 0.5 }),
  cyl(0, 0.02, 0.15, 2.6, 0.08, 1.4, ROCK2, { n: 12 }),
  cyl(0, 0.04, 0.15, 2.32, 0.08, 1.16, LAGOON, { n: 12, e: 0.3 }),
  sphere(-0.05, 0.04, -0.1, 0.62, 0.2, 0.34, FOAM, { n: 6, anim: 'bob', sp: 0.8, amp: 0.03 }),
  sphere(0.22, 0.05, 0.12, 0.3, 0.14, 0.24, FOAM, { n: 5, anim: 'bob', sp: 1.1, amp: 0.03 }),
  sphere(-1.15, -0.04, 0.28, 0.46, 0.3, 0.4, ROCK, { n: 5 }), sphere(1.2, -0.04, 0.2, 0.4, 0.26, 0.36, ROCK, { n: 5 }),
  // the viewing deck
  box(0, 0, 1.2, 3.1, 0.07, 0.74, 'wood'),
  box(0, 0.32, 0.86, 2.9, 0.05, 0.05, 'accent'), [-1.42, -0.48, 0.48, 1.42].map(x => cyl(x, 0.07, 0.86, 0.05, 0.28, 0.05, 'wood', { n: 4 })),
  mirror(bush(1.55, 0.04, 0.05, 0.36), sphere(1.5, 0.22, 0.16, 0.12, 0.1, 0.12, BLOSSOM, { n: 5 })),
  lvl(2, mirror(lamp(1.62, 0.07, 1.36, 0.6))),
  lvl(3, beam('box', [1.05, 0.92, -0.42], [1.0, 0.1, -0.18], 0.22, 0.04, FALLS, { e: 0.45 }), sphere(0.95, 0.03, -0.18, 0.3, 0.12, 0.2, FOAM, { n: 5, anim: 'bob', sp: 0.9, amp: 0.03 }),
    box(-1.3, 0.07, 1.48, 0.06, 0.5, 0.06, 'wood'), box(-1.3, 0.44, 1.5, 0.5, 0.2, 0.04, 'secondary', { r: [0, 0, 4] })),
);

// ============================================================================================ decorations
D('paradiso_puffball_tree', 'Puffball Tree', 'nature', 'park', 'Paradiso\'s favourite tree: a slender trunk wearing a stack of green pom-poms. It sways in the breeze like it heard a good song.',
  { cost: 90, unlock: 3, shape: 'circle', w: 0.9, appeal: 1.8 },
  cyl(0, 0, 0, 0.24, 0.12, 0.24, TRUNK2, { n: 6, taper: 0.5 }),
  cyl(0, 0, 0, 0.1, 1.5, 0.1, TRUNK, { n: 5, taper: 0.4, r: [0, 0, -2] }),
  sphere(0, 0.4, 0, 0.82, 0.46, 0.82, LEAF2, { n: 8, sway: 0.35 }),
  sphere(0.06, 0.8, 0.02, 0.7, 0.42, 0.7, LEAF, { n: 8, sway: 0.45 }),
  sphere(-0.04, 1.16, 0, 0.54, 0.36, 0.54, LEAF3, { n: 7, sway: 0.55 }),
  sphere(0.02, 1.46, 0, 0.3, 0.22, 0.3, LEAF4, { n: 6, sway: 0.65 }),
  sphere(0.26, 0.62, 0.22, 0.11, 0.1, 0.11, BLOSSOM, { n: 4, sway: 0.35 }), sphere(-0.2, 1.0, 0.22, 0.1, 0.09, 0.1, BLOSSOM, { n: 4, sway: 0.45 }),
  sphere(0.16, 1.3, 0.16, 0.09, 0.08, 0.09, BLOSSOM, { n: 4, sway: 0.55 }));

{
  const GLASS = '#7FD9B6', GLASS2 = '#5FC79F', A = [-0.42, 0.15, 0], B = [0.1, 0.2, 0], C = [0.24, 0.22, 0], E = [0.38, 0.24, 0];
  D('paradiso_bottle', 'Message in a Bottle', 'deco', 'mail', 'Washed up with a note inside. It says "Wish you were here", which, to be fair, you now are.',
    { cost: 80, unlock: 3, w: 1.0, d: 0.5, appeal: 1.5 },
    sphere(-0.04, -0.07, 0, 0.9, 0.3, 0.48, SAND, { n: 8 }),
    beam('cyl', A, B, 0.32, 0.32, GLASS, { n: 8, e: 0.15 }),
    beam('cyl', B, C, 0.32, 0.32, GLASS, { n: 8, taper: 0.55, e: 0.15 }),
    beam('cyl', C, E, 0.13, 0.13, GLASS, { n: 7, e: 0.15 }),
    beam('cyl', [0.35, 0.235, 0], [0.4, 0.242, 0], 0.17, 0.17, GLASS2, { n: 7, e: 0.15 }),
    beam('cyl', [0.3, 0.24, 0], [0.46, 0.33, 0.02], 0.09, 0.09, '#F4E6C0', { n: 6 }),
    beam('cyl', [0.41, 0.29, 0.015], [0.43, 0.3, 0.016], 0.1, 0.1, 'red', { n: 6 }),
    cyl(0.44, 0.05, 0.14, 0.1, 0.12, 0.1, '#C8955A', { n: 6, taper: 0.15, r: [0, 0, 90] }),
    beam('box', [-0.34, 0.31, 0.05], [0.04, 0.35, 0.05], 0.05, 0.015, '#E8FFF6', { e: 0.3 }),
    sphere(-0.38, -0.02, 0.15, 0.14, 0.09, 0.12, '#FFD9C7', { n: 5 }), cone(-0.33, 0.0, 0.15, 0.07, 0.1, 0.07, '#FFB8A8', { n: 5, r: [0, 0, -70] }));
}

D('paradiso_turtle', 'Sea Turtle Sculpture', 'deco', 'pets', 'A hundred and fifty years old and still smiling. The starfish has been riding along for the last forty of them.',
  { cost: 320, unlock: 5, shape: 'circle', w: 1.0, appeal: 3 },
  sphere(0, -0.06, 0, 0.98, 0.18, 0.98, SAND, { n: 8 }),
  turn(25,
    dome(0, 0.08, -0.06, 0.62, 0.34, 0.72, '#2E8B6E', { n: 7 }),
    mirror(sphere(0.28, 0.08, 0.14, 0.4, 0.06, 0.16, '#7FC9A0', { n: 5, r: [0, -35, 12] })),
    sphere(0, 0.16, 0.26, 0.26, 0.24, 0.26, '#7FC9A0', { n: 6 }),
    mirror(sphere(0.075, 0.3, 0.37, 0.06, 0.07, 0.05, 'black', { n: 4 })),
    heel(14, 0.41, -0.02, [0, 72, 144, 216, 288].map(a => box(0.05, 0.41, -0.02, 0.06, 0.13, 0.03, '#FF8A66', { taper: 0.75, r: [90, a + 15, 0] })))));

D('paradiso_treasure', 'Pirate Treasure', 'deco', 'diamond', 'X marked the spot, the spot has been dug and the gold is going nowhere. Not ours, technically, but finders keepers.',
  { cost: 650, unlock: 7, shape: 'circle', w: 0.9, appeal: 3.5 },
  cyl(0, 0, 0, 0.88, 0.04, 0.88, SAND, { n: 10 }),
  box(-0.17, 0.04, 0.2, 0.3, 0.012, 0.065, 'red', { r: [0, 45, 0] }), box(-0.17, 0.04, 0.2, 0.3, 0.012, 0.065, 'red', { r: [0, -45, 0] }),
  box(0.02, 0.04, -0.08, 0.44, 0.24, 0.3, '#8A5A3C', { r: [0, 15, 0] }),
  box(0.02, 0.2, -0.08, 0.46, 0.05, 0.32, GOLD2, { r: [0, 15, 0] }),
  box(-0.02, 0.27, -0.23, 0.44, 0.28, 0.06, '#7A4E34', { r: [-25, 15, 0] }),
  dome(0.02, 0.27, -0.06, 0.38, 0.14, 0.24, GOLD, { n: 8, e: 0.3, r: [0, 15, 0] }),
  dome(0.1, 0.04, 0.16, 0.3, 0.06, 0.2, GOLD, { n: 7, e: 0.3 }),
  sphere(-0.06, 0.36, -0.04, 0.08, 0.08, 0.08, 'red', { n: 5, e: 0.4 }), pyr(0.12, 0.34, -0.08, 0.08, 0.1, 0.08, '#3FD98A', { e: 0.4, r: [0, 30, 0] }),
  beam('cyl', [0.3, 0.06, 0.04], [0.24, 0.6, -0.06], 0.04, 0.04, '#9A6B43', { n: 4 }),
  beam('box', [0.31, -0.02, 0.05], [0.3, 0.12, 0.035], 0.14, 0.02, 'grey'));

export default list;
