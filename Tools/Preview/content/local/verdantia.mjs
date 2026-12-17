// Verdantia — local specialities. Steaming emerald jungle: red clay, mossy cliffs, kapok giants, banana plants,
// monstera and magenta orchids, under a deep blue sky that rains every afternoon.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('verdantia');
const KAPOK = '#B6AD9D', ROOTS = '#9C9284', CAN = '#2C8445', CAN2 = '#45A457', CAN3 = '#216E3A';
const BAN = '#78C442', BAN2 = '#5FAE38', BAN3 = '#8FD458', BSTEM = '#80A346', FRUIT = '#E6D64A', BUD = '#8A2E62';
const ORCHID = '#D6339A', ORCHID2 = '#F59AD0', CLAY = '#B4532F', CLAY2 = '#C8683E', MOSS = '#55704E', MOSS2 = '#6E9A4A';
const ROCK = '#7E8A78', ROCK2 = '#6C7A66', LAGOON = '#22B3A8', VINE = '#3E8A3A', MON = '#2A8A4C', MON2 = '#1E7342', MON3 = '#35A058';
const STEAM = '#FFFFFF', BARK = '#8A7660', LEAF1 = '#5DAE3A', LEAF2 = '#4A9A32', LEAF3 = '#72BE44';
const puff = (x, y, z, s, g, sp = 0.35, amp = 0.08) => sphere(x, y, z, s, s * 0.8, s, STEAM, { n: 6, g, anim: 'bob', sp, amp, pv: [x, y, z] });

// ------------------------------------------------------------------------------------------- Banana Leaf Kitchen
{
  const RY = 1.56, RZ = -0.05, SL = 18;   // ridge of the leaf roof, slope in degrees
  // A giant banana leaf laid on the roof, from just over the ridge down past the eave; the front ones show a midrib.
  const leaf = (x, side, c, yaw = 0) => {
    const y = RY - 0.25, z = RZ + side * 0.52, r = [side * SL, yaw, 0];
    return [sphere(x, y, z, 0.8, 0.05, 1.3, c, { n: 8, r, sway: 0.15 }),
      side > 0 ? box(x, y + 0.035, z, 0.05, 0.02, 1.16, '#BFDD6A', { r, sway: 0.15 }) : []];
  };
  F('verdantia_leaf_kitchen', 'Banana Leaf Kitchen', 'food', 'outdoor_grill', 'Lunch from a clay oven under a roof of banana leaves. When it rains, the roof drips straight into the soup, which saves on stock.',
    { cost: 6000, upkeep: 150, unlock: 8, w: 2.8, d: 2.4, capacity: 18, visit: 18, price: 26, need: 'food', satisfy: 82, activity: 'eat', staff: 2, appeal: 1.5 },
    box(0, 0, 0, 2.7, 0.06, 2.3, 'stone'),
    // bamboo frame and the leaf roof
    [[-1.0, -0.8], [1.0, -0.8], [-1.0, 0.6], [1.0, 0.6]].map(([x, z]) => cyl(x, 0.06, z, 0.08, 1.19, 0.08, 'wood', { n: 5 })),
    beam('cyl', [-1.22, RY - 0.06, RZ], [1.22, RY - 0.06, RZ], 0.09, 0.09, 'wood', { n: 5 }),
    leaf(-0.96, 1, LEAF1, 7), leaf(-0.32, 1, LEAF2, -3), leaf(0.32, 1, LEAF1, 4), leaf(0.96, 1, LEAF3, -7),
    leaf(-0.96, -1, LEAF2, -6), leaf(-0.32, -1, LEAF3, 3), leaf(0.32, -1, LEAF2, -4), leaf(0.96, -1, LEAF1, 6),
    // the kitchen counter and the clay oven
    box(-0.2, 0.06, -0.6, 1.4, 0.42, 0.4, 'primary'), box(-0.2, 0.48, -0.6, 1.5, 0.05, 0.46, 'wood'),
    dome(0.92, 0.06, -0.62, 0.7, 0.66, 0.7, CLAY, { n: 8 }),
    box(0.92, 0.12, -0.3, 0.26, 0.24, 0.06, '#FF8A3C', { e: 1 }),
    cyl(1.06, 0.6, -0.78, 0.12, 0.36, 0.12, CLAY2, { n: 5 }),
    puff(1.06, 1.02, -0.78, 0.18, 1, 0.3, 0.08),
    // bunches of bananas hanging from the eaves
    [-1, 1].map(k => [
      sphere(k * 1.0, 0.74, 0.7, 0.24, 0.4, 0.22, FRUIT, { n: 6 }),
      cone(k * 1.0, 0.76, 0.7, 0.12, 0.22, 0.12, BUD, { n: 5, r: [180, 0, 0] })]),
    // a long table with stools
    box(0, 0.32, 0.12, 1.3, 0.06, 0.38, 'secondary'), mirror(box(0.52, 0.06, 0.12, 0.08, 0.26, 0.3, 'wood')),
    [-0.42, 0, 0.42].map(x => cyl(x, 0.06, 0.48, 0.18, 0.18, 0.18, 'accent', { n: 6 })),
    // a banana plant by the door
    cyl(-1.0, 0.06, 0.8, 0.12, 0.5, 0.12, BSTEM, { n: 5, taper: 0.2 }),
    [[20, BAN], [150, BAN2], [270, BAN3]].map(([a, c]) => box(-1.0, 0.48, 0.8, 0.24, 0.46, 0.03, c, { taper: 0.35, r: [58, a, 0], sway: 0.6 })),
    lvl(2, mirror(sphere(0.5, 1.02, 0.3, 0.14, 0.18, 0.14, 'light', { n: 5, e: 1 })),
      box(0.5, 0.06, 0.98, 0.26, 0.32, 0.03, 'accent', { e: 0.4, r: [-14, -20, 0] })),
    lvl(3, cyl(1.0, 0.06, 0.8, 0.12, 0.46, 0.12, BSTEM, { n: 5, taper: 0.2 }),
      [[60, BAN2], [200, BAN]].map(([a, c]) => box(1.0, 0.44, 0.8, 0.24, 0.44, 0.03, c, { taper: 0.35, r: [58, a, 0], sway: 0.6 })),
      sphere(0.12, 0.38, 0.12, 0.3, 0.1, 0.18, BAN3, { n: 5 })),
  );
}

// ------------------------------------------------------------------------------------------- Canopy Walkway
{
  const T = [[-1.15, 0.22, 1.3], [0.0, -0.78, 1.65], [1.15, 0.18, 1.35]];   // trees: x, z, platform height
  const tree = ([x, z, ph], i) => [
    pyr(x, 0.04, z, 0.62, 0.46, 0.62, ROOTS, { r: [0, 45, 0] }),
    cyl(x, 0.04, z, 0.3, ph + 1.1, 0.3, KAPOK, { n: 6, taper: 0.3 }),
    sphere(x, ph + 0.88, z, 1.56, 0.5, 1.4, [CAN, CAN3, CAN][i], { n: 8, sway: 0.25 }),
    sphere(x + 0.12, ph + 1.2, z + 0.06, 1.0, 0.42, 0.92, CAN2, { n: 7, sway: 0.35 }),
    sphere(x - (i - 1) * 0.36 - 0.1, ph + 0.72, z - 0.18, 0.76, 0.34, 0.66, [CAN3, CAN, CAN3][i], { n: 6, sway: 0.3 }),
    cyl(x, ph, z, 0.9, 0.06, 0.9, 'wood', { n: 8 }),
    torus(x, ph + 0.06, z, 0.9, 0.05, 0.9, 'trim', { n: 8 }),
  ];
  // A rope bridge that sags in the middle: two plank runs and a rope rail on each side.
  const bridge = (a, b) => {
    const A = [T[a][0], T[a][2] + 0.04, T[a][1]], B = [T[b][0], T[b][2] + 0.04, T[b][1]];
    const M = [(A[0] + B[0]) / 2, Math.min(A[1], B[1]) - 0.18, (A[2] + B[2]) / 2];
    const rail = p => [p[0], p[1] + 0.22, p[2]];
    return [beam('box', A, M, 0.28, 0.04, 'wood'), beam('box', M, B, 0.28, 0.04, 'wood'),
      beam('cyl', rail(A), rail(M), 0.04, 0.04, '#D8C49A', { n: 3 }), beam('cyl', rail(M), rail(B), 0.04, 0.04, '#D8C49A', { n: 3 })];
  };
  F('verdantia_canopy_walk', 'Canopy Walkway', 'landmark', 'nature_people', 'Rope bridges strung between kapok giants, high above the jungle floor. The view is breathtaking. So, according to most guests, is the wobble.',
    { cost: 10000, upkeep: 230, unlock: 9, w: 4.0, d: 3.2, capacity: 30, visit: 12, price: 9, need: 'fun', satisfy: 74, activity: 'watch', show: true, outdoor: true, staff: 1, appeal: 6, stand: [0, 0.75, 0.8, 0.45], look: [0, -0.78] },
    box(0, 0, 0, 3.9, 0.07, 3.1, MOSS2),
    T.map(tree),
    bridge(0, 1), bridge(1, 2),
    // ladder up the left-hand giant
    beam('box', [-1.15, 0.07, 0.9], [-1.15, T[0][2], 0.46], 0.22, 0.04, 'wood'),
    // jungle floor
    sphere(-1.62, 0.0, 1.08, 0.62, 0.3, 0.46, MON, { n: 6, sway: 0.4 }), sphere(1.62, 0.0, -0.95, 0.6, 0.34, 0.5, MON2, { n: 6, sway: 0.4 }),
    // vines hanging from the platforms
    cyl(0.36, T[1][2] - 0.9, -0.5, 0.03, 0.9, 0.03, VINE, { n: 3, sway: 0.5 }), cyl(-0.72, T[0][2] - 0.7, 0.0, 0.03, 0.7, 0.03, VINE, { n: 3, sway: 0.5 }),
    // a welcome board
    cyl(1.5, 0.07, 1.2, 0.05, 0.6, 0.05, 'wood', { n: 4 }), box(1.5, 0.5, 1.22, 0.5, 0.24, 0.05, 'accent', { e: 0.4 }),
    sphere(T[2][0] + 0.36, T[2][2] + 0.1, T[2][1] + 0.2, 0.14, 0.18, 0.14, 'light', { n: 5, e: 1 }),
    lvl(2, [T[0], T[1]].map(([x, z, ph]) => sphere(x + 0.36, ph + 0.1, z + 0.2, 0.14, 0.18, 0.14, 'light', { n: 5, e: 1 }))),
    lvl(3, beam('cyl', [T[1][0], T[1][2] + 0.5, T[1][1]], [1.75, 0.37, 1.35], 0.025, 0.025, 'dark', { n: 3 }),
      cyl(1.75, 0.07, 1.35, 0.06, 0.3, 0.06, 'wood', { n: 4 }),
      sphere(0.36, T[1][2] - 0.98, -0.5, 0.14, 0.12, 0.14, ORCHID, { n: 4 }), sphere(-0.72, T[0][2] - 0.78, 0.0, 0.14, 0.12, 0.14, ORCHID2, { n: 4 })),
  );
}

// ------------------------------------------------------------------------------------------- Vine Swing
{
  const LY = 1.86;   // height of the big limb the vines hang from
  const vine = (g, x, z, len, sp, amp, seat) => grp(g, [x, LY, z], { anim: 'swing', ax: [1, 0, 0], sp, amp },
    cyl(x, LY - len, z, 0.04, len, 0.04, VINE, { n: 4 }), seat(x, LY - len, z));
  F('verdantia_vine_swing', 'Vine Swing', 'ride', 'attractions', 'Grab a vine, yell like you mean it and let go over the pool. Letting go is optional. Landing in the pool is not.',
    { cost: 9000, upkeep: 220, unlock: 10, shape: 'circle', w: 3.0, capacity: 14, visit: 14, price: 30, need: 'fun', satisfy: 90, activity: 'ride', outdoor: true, staff: 2, appeal: 2 },
    cyl(0, 0, 0, 2.9, 0.06, 2.9, 'stone', { n: 16 }),
    cyl(0, 0.06, 0.42, 2.1, 0.04, 1.5, LAGOON, { n: 12, e: 0.3 }),
    ring(5, 1.12, (x, z, a, i) => sphere(x, -0.04, z * 0.75 + 0.3, 0.44 + (i % 2) * 0.12, 0.3, 0.36, i % 2 ? ROCK : ROCK2, { n: 5, r: [0, a, 0] }), 70, 220),
    // the giant
    cyl(0, 0.06, -0.92, 0.62, 2.0, 0.62, BARK, { n: 7, taper: 0.35 }),
    ring(3, 0.3, (x, z, a) => cone(x, 0.06, z - 0.92, 0.4, 0.6, 0.4, '#7A6650', { n: 4, r: [-26, a, 0] }), 60),
    beam('cyl', [0, 1.5, -0.86], [-1.06, LY + 0.1, 0.12], 0.22, 0.22, BARK, { n: 5, taper: 0.45 }),
    beam('cyl', [0, 1.5, -0.86], [1.06, LY + 0.1, 0.12], 0.22, 0.22, BARK, { n: 5, taper: 0.45 }),
    beam('cyl', [0, 1.6, -0.7], [0, LY + 0.16, 0.32], 0.2, 0.2, BARK, { n: 5, taper: 0.45 }),
    sphere(0, 1.88, -0.66, 1.9, 0.66, 1.3, CAN, { n: 8, sway: 0.2 }),
    sphere(-0.5, 2.2, -0.55, 1.1, 0.5, 0.94, CAN2, { n: 7, sway: 0.3 }), sphere(0.62, 2.14, -0.62, 0.96, 0.46, 0.84, CAN3, { n: 7, sway: 0.3 }),
    sphere(0.2, 1.2, -0.62, 0.16, 0.14, 0.16, ORCHID, { n: 4 }),
    // the launch deck and ladder
    cyl(0, 0.62, -0.92, 1.16, 0.07, 1.16, 'wood', { n: 8 }), torus(0, 0.69, -0.92, 1.16, 0.05, 1.16, 'trim', { n: 8 }),
    beam('box', [0.42, 0.06, -0.02], [0.3, 0.69, -0.44], 0.2, 0.03, 'wood'),
    // three vines: a tyre, a plank and a seat made of a leaf
    vine(1, -0.72, -0.18, 1.2, 0.42, 26, (x, y, z) => torus(x, y - 0.3, z, 0.34, 0.11, 0.34, 'dark', { n: 8, r: [0, 0, 90] })),
    vine(2, 0.0, 0.12, 1.3, 0.36, 30, (x, y, z) => box(x, y - 0.03, z, 0.36, 0.05, 0.16, 'accent')),
    vine(3, 0.72, -0.18, 1.16, 0.48, 24, (x, y, z) => sphere(x, y - 0.06, z, 0.38, 0.06, 0.28, BAN2, { n: 5 })),
    torus(0.05, 0.08, 0.78, 0.5, 0.04, 0.42, '#E8FFFA', { n: 8 }),
    // entrance
    mirror(cyl(0.36, 0.06, 1.3, 0.07, 0.5, 0.07, 'wood', { n: 5 })), box(0, 0.5, 1.3, 0.84, 0.14, 0.05, 'accent', { e: 0.6 }),
    lvl(2, mirror(sphere(1.0, LY - 0.2, 0.2, 0.14, 0.18, 0.14, 'light', { n: 5, e: 1 })),
      sphere(-1.08, 0.24, 0.82, 0.18, 0.16, 0.18, ORCHID, { n: 5 })),
    lvl(3, box(-1.02, 0.1, 0.0, 0.3, 0.6, 0.03, 'water', { e: 0.4, r: [0, 50, 0] }), sphere(-1.12, 0.36, -0.08, 0.5, 0.6, 0.42, ROCK2, { n: 5 }),
      torus(0, 0.06, 0, 2.86, 0.06, 2.86, 'light', { n: 16, e: 1 })),
  );
}

// ------------------------------------------------------------------------------------------- Rainforest Spa
{
  const DY = 0.5, PX = -0.45, PZ = -0.55;   // deck height and pavilion centre
  F('verdantia_rain_spa', 'Rainforest Spa', 'spa', 'spa', 'A spa on stilts with a waterfall shower and orchids in every corner. It rains every afternoon, so the steam room is mostly outside.',
    { cost: 17000, upkeep: 420, unlock: 12, w: 3.4, d: 3.0, capacity: 24, visit: 24, price: 48, need: 'relax', satisfy: 100, activity: 'relax', staff: 3, appeal: 3.5 },
    box(0, 0, 0, 3.3, 0.06, 2.9, 'stone'),
    // the stilted pavilion, with a veranda out front
    box(PX, DY, PZ + 0.25, 2.1, 0.08, 1.8, 'wood'),
    [[-1.42, -1.14], [0.52, -1.14], [-1.42, 0.56], [0.52, 0.56]].map(([x, z]) => cyl(x, 0.06, z, 0.09, DY, 0.09, 'wood', { n: 4 })),
    box(PX, DY + 0.08, PZ - 0.12, 1.5, 0.62, 0.96, 'primary'),
    win(PX - 0.42, DY + 0.28, PZ + 0.37, 0.32, 0.28), win(PX + 0.42, DY + 0.28, PZ + 0.37, 0.32, 0.28),
    door(PX, DY + 0.08, PZ + 0.37, 0.26, 0.42, 'secondary'),
    roof(PX, DY + 0.7, PZ - 0.12, 1.3, 0.56, 1.86, 'roof', { r: [0, 90, 0] }),
    // giant leaves laid over the roof
    [[-0.46, 10, MON], [0.46, -10, MON3]].map(([dx, yaw, c]) => [
      sphere(PX + dx, DY + 1.0, PZ + 0.22, 0.9, 0.05, 1.26, c, { n: 8, r: [42, yaw, 0], sway: 0.15 }),
      box(PX + dx, DY + 1.03, PZ + 0.23, 0.05, 0.02, 1.12, '#8FD06A', { r: [42, yaw, 0], sway: 0.15 })]),
    sphere(PX, DY + 0.96, PZ - 0.52, 1.1, 0.05, 1.3, MON2, { n: 7, r: [-42, 0, 0], sway: 0.15 }),
    beam('box', [0.05, 0.06, 1.22], [0.05, DY + 0.08, 0.62], 0.36, 0.04, 'wood'),
    lounger(-0.26, DY + 0.08, PZ + 0.82, 'white', 90), lounger(0.2, DY + 0.08, PZ + 0.86, 'white', 90),
    // waterfall shower over a plunge pool
    sphere(1.2, -0.04, -0.95, 0.9, 1.5, 0.8, ROCK, { n: 6 }), sphere(0.72, -0.04, -1.1, 0.6, 1.0, 0.6, ROCK2, { n: 5 }),
    dome(1.25, 1.36, -0.98, 0.7, 0.2, 0.6, MOSS2, { n: 6 }),
    box(1.12, 0.12, -0.52, 0.3, 1.18, 0.04, 'water', { e: 0.45, r: [-6, 0, 0] }),
    cyl(1.0, 0.06, 0.02, 1.3, 0.06, 1.2, 'stone', { n: 10 }), cyl(1.0, 0.1, 0.02, 1.12, 0.04, 1.02, LAGOON, { n: 10, e: 0.35 }),
    sphere(1.12, 0.1, -0.42, 0.34, 0.12, 0.24, STEAM, { n: 5 }),
    puff(0.85, 0.3, 0.2, 0.26, 1, 0.3, 0.1), puff(1.25, 0.5, 0.1, 0.2, 2, 0.35, 0.1),
    // orchids and big jungle leaves
    [[-1.5, 1.2, ORCHID], [1.52, 0.9, ORCHID2]].map(([x, z, c]) => [
      cyl(x, 0.06, z, 0.03, 0.34, 0.03, VINE, { n: 3, r: [0, 0, 10], sway: 0.4 }), sphere(x - 0.04, 0.34, z, 0.2, 0.14, 0.16, c, { n: 5, sway: 0.5 })]),
    [[0, BAN], [130, BAN2], [250, BAN3]].map(([a, c]) => box(-1.2, 0.06, 0.95, 0.24, 0.5, 0.03, c, { taper: 0.35, r: [50, a, 0], sway: 0.6 })),
    lvl(2, mirror(sphere(1.0, DY + 0.36, 0.86, 0.14, 0.18, 0.14, 'light', { n: 5, e: 1 })),
      cyl(-1.12, DY + 0.08, 0.26, 0.5, 0.16, 0.5, 'wood', { n: 8 }), cyl(-1.12, DY + 0.18, 0.26, 0.42, 0.08, 0.42, LAGOON, { n: 8, e: 0.4 })),
    lvl(3, puff(-1.12, DY + 0.34, 0.26, 0.18, 3, 0.4, 0.08), torus(1.0, 0.1, 0.02, 1.36, 0.05, 1.26, 'light', { n: 12, e: 1 }),
      sphere(0.55, 1.22, -1.2, 0.14, 0.14, 0.14, ORCHID, { n: 4 })),
  );
}

// ------------------------------------------------------------------------------------------- Monstera Clump
{
  // A split leaf held out on its stalk: two broad lobes either side of the midrib, the slit opening towards the tip.
  const leaf = (a, tilt, h, s, c) => {
    const sa = Math.sin(a * Math.PI / 180), ca = Math.cos(a * Math.PI / 180), d = 0.19 * s, x0 = sa * d, z0 = ca * d;
    return [-1, 1].map(k => sphere(x0 + ca * k * 0.085 * s, h, z0 - sa * k * 0.085 * s, 0.3 * s, 0.03, 0.42 * s, c, { n: 6, r: [tilt, a + k * 9, 0], sway: 0.5 }));
  };
  D('verdantia_monstera', 'Monstera Clump', 'nature', 'eco', 'Big glossy leaves full of holes. Botanists have several theories about why. The monstera is not saying.',
    { cost: 80, unlock: 8, shape: 'circle', w: 0.8, appeal: 1.7 },
    sphere(0, -0.04, 0, 0.22, 0.12, 0.22, '#4F7A36', { n: 5 }),
    beam('cyl', [0, 0, 0], [0.03, 0.58, 0.04], 0.045, 0.045, '#4F8A3A', { n: 3 }), beam('cyl', [0, 0, 0], [-0.08, 0.36, -0.06], 0.045, 0.045, '#4F8A3A', { n: 3 }),
    leaf(25, 22, 0.42, 1.0, MON3), leaf(145, 6, 0.3, 0.95, MON), leaf(250, 14, 0.34, 0.92, MON2), leaf(325, -20, 0.6, 0.82, MON));
}

// ------------------------------------------------------------------------------------------- Giant Orchid
D('verdantia_orchid', 'Giant Orchid', 'nature', 'local_florist', 'An orchid taller than most guests and considerably better dressed. It waters itself every afternoon, right on schedule.',
  { cost: 180, unlock: 8, shape: 'circle', w: 0.7, appeal: 2.4 },
  sphere(0, -0.04, 0, 0.4, 0.14, 0.36, MOSS2, { n: 5 }),
  [[20, '#3E9A4A'], [150, '#358A40'], [270, '#4AA854']].map(([a, c]) => box(0, 0.02, 0, 0.14, 0.34, 0.03, c, { taper: 0.5, r: [64, a, 0], sway: 0.3 })),
  beam('cyl', [0.0, 0.04, 0.0], [0.08, 0.62, -0.04], 0.035, 0.035, '#5A8A3A', { n: 3 }),
  beam('cyl', [0.08, 0.62, -0.04], [-0.06, 0.84, 0.05], 0.03, 0.03, '#5A8A3A', { n: 3 }),
  // the bloom: sepals, petals, a dark lip and a golden column, facing the front
  sphere(-0.08, 0.58, 0.1, 0.2, 0.48, 0.06, ORCHID, { n: 5, sway: 0.4 }),
  sphere(-0.08, 0.72, 0.09, 0.48, 0.24, 0.06, ORCHID, { n: 6, sway: 0.4 }),
  sphere(-0.08, 0.68, 0.13, 0.16, 0.16, 0.1, '#9A1E68', { n: 5, sway: 0.4 }),
  sphere(-0.08, 0.8, 0.13, 0.07, 0.07, 0.06, '#FFE27A', { n: 4, sway: 0.4 }),
  sphere(0.12, 0.42, 0.06, 0.24, 0.18, 0.06, ORCHID2, { n: 5, r: [0, -30, 0], sway: 0.5 }),
  sphere(0.18, 0.62, -0.02, 0.1, 0.12, 0.1, ORCHID2, { n: 4, sway: 0.5 }));

// ------------------------------------------------------------------------------------------- Toucan Perch
{
  const toucan = (x, z, yaw, beak, s = 1) => {
    const fx = Math.sin(yaw * Math.PI / 180), fz = Math.cos(yaw * Math.PI / 180), y = 0.6;
    return [
      sphere(x, y, z, 0.2 * s, 0.32 * s, 0.22 * s, '#23252E', { n: 7, r: [-10, yaw, 0] }),
      sphere(x + fx * 0.07 * s, y + 0.13 * s, z + fz * 0.07 * s, 0.14 * s, 0.14 * s, 0.1 * s, '#FFE27A', { n: 5, r: [0, yaw, 0] }),
      cone(x + fx * 0.06 * s, y + 0.25 * s, z + fz * 0.06 * s, 0.13 * s, 0.3 * s, 0.11 * s, beak, { n: 5, r: [98, yaw, 0] }),
      box(x - fx * 0.1 * s, y - 0.12 * s, z - fz * 0.1 * s, 0.08 * s, 0.22 * s, 0.03, '#23252E', { r: [-24, yaw, 0] }),
    ];
  };
  D('verdantia_toucans', 'Toucan Perch', 'deco', 'flutter_dash', 'Two carved toucans with beaks bigger than their opinions. Feeding them is pointless, but the bill is still enormous.',
    { cost: 400, unlock: 10, shape: 'circle', w: 0.7, appeal: 3 },
    sphere(0, -0.04, 0, 0.5, 0.18, 0.44, MOSS2, { n: 6 }),
    cyl(0, 0.04, -0.06, 0.08, 0.56, 0.08, BARK, { n: 5, r: [0, 0, 4] }),
    beam('cyl', [-0.27, 0.56, -0.06], [0.27, 0.6, -0.1], 0.06, 0.06, BARK, { n: 4 }),
    box(-0.04, 0.4, -0.02, 0.1, 0.22, 0.03, CAN2, { taper: 0.6, r: [70, 150, 0], sway: 0.6 }),
    toucan(-0.13, -0.08, 25, '#FF9F1C'),
    grp(1, [0.13, 0.6, -0.08], { anim: 'swing', ax: [1, 0, 0], sp: 0.3, amp: 10 }, toucan(0.13, -0.08, -25, '#7CCF3A', 0.9)));
}

// ------------------------------------------------------------------------------------------- Overgrown Ruin
{
  const ST = '#9A9C8C', ST2 = '#86897A';
  D('verdantia_ruin', 'Overgrown Ruin', 'deco', 'temple_hindu', 'An ancient archway the jungle is slowly eating. Historians say it was a temple gate. The vines say it is lunch.',
    { cost: 950, unlock: 11, w: 1.4, d: 0.5, appeal: 4.5 },
    box(-0.44, 0, 0, 0.34, 1.02, 0.42, ST), box(0.44, 0, 0, 0.34, 0.9, 0.42, ST2),
    box(-0.27, 1.02, 0, 0.4, 0.2, 0.4, ST2), box(0.29, 0.9, 0, 0.36, 0.22, 0.4, ST, { r: [0, 0, -6] }),
    box(0.0, 1.16, 0, 0.56, 0.2, 0.38, ST, { r: [0, 0, -9] }),
    box(0.3, 0, 0.04, 0.26, 0.16, 0.2, ST2, { r: [0, 28, 10] }),
    sphere(-0.16, 1.2, 0, 0.76, 0.28, 0.46, MOSS2, { n: 6, sway: 0.3 }),
    sphere(0.48, 0.96, 0.02, 0.42, 0.24, 0.42, MOSS, { n: 6, sway: 0.3 }),
    cyl(-0.12, 0.42, 0.17, 0.045, 0.82, 0.045, VINE, { n: 3, sway: 0.5 }), cyl(0.18, 0.54, 0.16, 0.045, 0.66, 0.045, VINE, { n: 3, sway: 0.5 }),
    cyl(-0.52, 0.2, 0.22, 0.045, 0.96, 0.045, VINE, { n: 3, sway: 0.4 }),
    sphere(-0.12, 0.38, 0.18, 0.16, 0.12, 0.1, ORCHID, { n: 4, sway: 0.5 }));
}

export default list;
