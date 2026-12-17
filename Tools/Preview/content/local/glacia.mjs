// Glacia Minor — local specialities. Pale ice sky, icy cyan water, snow and sage: frosted pines, ice spikes,
// frostberries, and an economy that runs entirely on hot chocolate.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('glacia');
const SNOW = '#F4FAFF', SNOW2 = '#E2EEF6', IGLOO = '#F2F8FC', IGLOO2 = '#E3EEF6';
const ICE = '#BFE9FF', ICE2 = '#DFF6FF', ICE3 = '#A6D8F5', RINK = '#CDEFFC';
const PINE = '#4F8F86', PINE2 = '#6FA8A0', BARK = '#7A5B46', ROCK = '#8E97A6', SAGE = '#9CCFB4';
const COCOA = '#6B3E26', MALLOW = '#FFFFFF', MALLOW2 = '#FFD3E2', WARM = '#FFC766', FIRE = '#FF9F43', FIRE2 = '#FFE066';
const BERRY = '#5FD3FF', BERRY2 = '#9BF6FF', AUR1 = '#6CFFB0', AUR2 = '#B98BFF', AUR3 = '#7DF9FF', PENG = '#2A3140', BEAK = '#FF9F43';

const rad = d => d * Math.PI / 180;
/** A round thing (door, porthole) standing upright, centred at height yc, facing bearing a (0 = front). */
const disc = (x, yc, z, w, h, c, a = 0, o) => cyl(x, yc, z, w, 0.04, h, c, { n: 8, r: [90, a, 0], ...o });
/** A frosted pine: trunk, green tier, snowy top. */
const pine = (x, y, z, s = 1) => [
  cyl(x, y, z, 0.1 * s, 0.24 * s, 0.1 * s, BARK, { n: 5 }),
  cone(x, y + 0.16 * s, z, 0.6 * s, 0.62 * s, 0.6 * s, PINE, { n: 6, sway: 0.3 }),
  cone(x, y + 0.56 * s, z, 0.4 * s, 0.46 * s, 0.4 * s, SNOW, { n: 6, sway: 0.5 })];
const puff = (x, y, z, s, g, sp = 0.3, amp = 0.08) => sphere(x, y, z, s, s * 0.8, s, '#FFFFFF', { n: 6, g, anim: 'bob', sp, amp, pv: [x, y, z] });
/** A small igloo facing front: dome, entrance tunnel and a warm glowing doorway. */
const igloo = (x, z, s = 1) => [
  dome(x, 0.03, z, 0.92 * s, 0.6 * s, 0.92 * s, IGLOO, { n: 10 }),
  dome(x, 0.03, z + 0.44 * s, 0.36 * s, 0.32 * s, 0.42 * s, IGLOO2, { n: 6 }),
  disc(x, 0.03 + 0.12 * s, z + 0.6 * s, 0.18 * s, 0.2 * s, WARM, 0, { n: 6, e: 1 })];

// ============================================================================================= facilities

// An alpine chalet with a snowy roof, and a giant mug of cocoa (marshmallows included) as its kiosk and sign.
const CX = -0.46, CZ = -0.36, MX = 0.7, MZ = 0.52;
F('glacia_cocoa_chalet', 'Cocoa Chalet', 'food', 'coffee',
  'Hot chocolate in every size from cup to bath, served under a mug you can see from orbit. Marshmallows are not optional.',
  { cost: 3800, upkeep: 95, unlock: 6, w: 2.6, d: 2.2, capacity: 14, visit: 16, price: 18, need: 'food', satisfy: 76, activity: 'eat', staff: 1, appeal: 1.5 },
  box(0, 0, 0, 2.54, 0.06, 2.14, SNOW),
  // the chalet
  box(CX, 0.06, CZ, 1.3, 0.16, 1.16, 'stone'),
  box(CX, 0.06, CZ, 1.24, 0.82, 1.1, 'primary'),
  box(CX, 0.5, CZ, 1.28, 0.06, 1.14, 'wood'),
  roof(CX, 0.88, CZ, 1.56, 0.6, 1.44, 'roof'),
  roof(CX, 1.06, CZ, 1.12, 0.44, 1.42, SNOW),
  door(CX + 0.22, 0.06, CZ + 0.55, 0.28, 0.4),
  win(CX - 0.3, 0.26, CZ + 0.55, 0.24, 0.2),
  win(CX, 0.98, CZ + 0.72, 0.2, 0.2),
  box(CX, 0.84, CZ + 0.66, 0.8, 0.05, 0.22, 'wood'), box(CX, 0.89, CZ + 0.76, 0.8, 0.1, 0.03, 'wood'),
  box(CX - 0.42, 1.0, CZ - 0.3, 0.18, 0.7, 0.18, 'stone'), puff(CX - 0.42, 1.8, CZ - 0.3, 0.18, 1),
  [-1, 1].map(sx => cone(CX + sx * 0.66, 0.9, CZ + 0.68, 0.08, 0.22, 0.08, ICE, { n: 4, r: [180, 0, 0], e: 0.2 })),
  // the giant mug
  cyl(MX, 0.06, MZ, 0.78, 0.84, 0.78, 'accent', { n: 12 }),
  cyl(MX, 0.34, MZ, 0.8, 0.13, 0.8, 'white', { n: 12, e: 0.4 }),
  cyl(MX, 0.84, MZ, 0.68, 0.05, 0.68, COCOA, { n: 12 }),
  box(MX - 0.12, 0.85, MZ - 0.02, 0.17, 0.14, 0.17, MALLOW, { r: [10, 20, 8] }),
  box(MX + 0.13, 0.86, MZ + 0.1, 0.15, 0.13, 0.15, MALLOW2, { r: [-8, 50, 12] }),
  box(MX + 0.04, 0.86, MZ - 0.2, 0.14, 0.12, 0.14, MALLOW, { r: [5, 70, -10] }),
  torus(MX + 0.39 * Math.sin(rad(55)), 0.46, MZ + 0.39 * Math.cos(rad(55)), 0.34, 0.08, 0.42, 'accent', { n: 10, r: [90, 55 - 90, 0] }),
  puff(MX - 0.05, 1.1, MZ, 0.24, 2, 0.25, 0.1), puff(MX + 0.1, 1.36, MZ - 0.05, 0.17, 3, 0.32, 0.1),
  // a table in the snow, a pine and a lamp
  cyl(-0.5, 0.06, 0.74, 0.08, 0.32, 0.08, 'dark', { n: 5 }), cyl(-0.5, 0.38, 0.74, 0.42, 0.04, 0.42, 'wood', { n: 8 }),
  cyl(-0.84, 0.06, 0.74, 0.16, 0.2, 0.16, 'secondary', { n: 6 }), cyl(-0.16, 0.06, 0.74, 0.16, 0.2, 0.16, 'secondary', { n: 6 }),
  pine(0.98, 0.06, -0.72, 1.05),
  lamp(0.12, 0.06, 0.92, 0.56),
  lvl(2, parasol(-0.5, 0.42, 0.74, 'roof', 0.5, 0.66), sphere(-1.08, -0.04, 0.2, 0.36, 0.24, 0.42, SNOW2, { n: 6 })),
  lvl(3, [-0.28, 0, 0.28].map((dx, i) => sphere(CX + dx, 0.95, CZ + 0.77, 0.08, 0.08, 0.08, ['red', 'yellow', 'blue'][i], { n: 4, e: 1 })),
    sphere(1.0, 0.03, -0.05, 0.3, 0.28, 0.3, SNOW, { n: 6 }), sphere(1.0, 0.27, -0.05, 0.2, 0.2, 0.2, SNOW, { n: 6 }),
    cone(1.0, 0.37, 0.04, 0.04, 0.12, 0.04, 'orange', { n: 4, r: [90, 0, 0] })),
);

// A big igloo and three small ones round a campfire, every tunnel glowing warm.
F('glacia_igloo_village', 'Igloo Village', 'stay', 'holiday_village',
  'Hand-carved igloos with fur rugs, glowing tunnels and a campfire in the middle. Surprisingly cosy. Please do not lick the walls.',
  { cost: 8000, upkeep: 200, unlock: 7, w: 3.6, d: 3.0, capacity: 22, price: 115, need: 'rest', satisfy: 100, activity: 'sleep', staff: 2, appeal: 2 },
  box(0, 0, 0, 3.54, 0.06, 2.94, SNOW),
  // the big igloo
  dome(0, 0.03, -0.5, 1.64, 1.0, 1.64, IGLOO, { n: 12 }),
  torus(0, 0.28, -0.5, 1.6, 0.04, 1.6, IGLOO2, { n: 12 }),
  torus(0, 0.6, -0.5, 1.34, 0.04, 1.34, IGLOO2, { n: 12 }),
  dome(0, 0.03, 0.32, 0.64, 0.52, 0.74, IGLOO2, { n: 8 }),
  disc(0, 0.22, 0.62, 0.3, 0.32, WARM, 0, { e: 1 }),
  box(0, 0.03, 0.86, 0.5, 0.02, 0.36, 'secondary'),
  // three small ones
  igloo(-1.3, -0.45), igloo(1.3, -0.45), igloo(-1.26, 0.78),
  // campfire with log benches
  torus(0.46, 0.03, 1.0, 0.44, 0.08, 0.44, ROCK, { n: 8 }),
  box(0.46, 0.05, 1.0, 0.32, 0.06, 0.07, BARK, { r: [0, 40, 0] }), box(0.46, 0.05, 1.0, 0.32, 0.06, 0.07, BARK, { r: [0, -40, 0] }),
  cone(0.46, 0.06, 1.0, 0.22, 0.36, 0.22, FIRE, { n: 5, e: 1, anim: 'pulse', sp: 1.4, amp: 0.15 }),
  cone(0.46, 0.06, 1.0, 0.12, 0.24, 0.12, FIRE2, { n: 4, e: 1 }),
  cyl(0.04, 0.11, 0.76, 0.14, 0.48, 0.14, 'wood', { n: 6, r: [90, 0, 0] }), cyl(0.92, 0.11, 0.76, 0.14, 0.48, 0.14, 'wood', { n: 6, r: [90, 0, 0] }),
  // pines, lamps and ice spikes
  pine(-1.48, 0.04, -1.2, 0.9), pine(1.5, 0.04, -1.18, 0.95),
  lamp(-0.66, 0.04, 0.42, 0.6), lamp(0.72, 0.04, 0.34, 0.6),
  pyr(1.42, -0.02, 1.08, 0.22, 0.6, 0.22, ICE, { e: 0.3, r: [0, 15, 5] }), pyr(1.6, -0.02, 1.2, 0.16, 0.38, 0.16, ICE2, { e: 0.3, r: [0, 40, -14] }),
  lvl(2, igloo(1.3, 0.62, 0.85), box(-0.78, 0.04, 1.2, 0.5, 0.06, 0.24, 'accent', { r: [0, 20, 0] })),
  lvl(3, cyl(0, 0.98, -0.5, 0.03, 0.5, 0.03, 'dark', { n: 4 }), box(0.12, 1.32, -0.5, 0.22, 0.14, 0.02, 'accent', { anim: 'sway', sp: 0.8, amp: 0.05 }),
    ring(3, 0.36, (x, z) => sphere(0.46 + x, 0.04, 1.0 + z, 0.08, 0.08, 0.08, 'light', { n: 4, e: 1 }), 150, 120)),
);

// A round frozen lake inside a snowbank: lamp posts, a skate-hire hut, a tree in the middle and a penguin who skates.
F('glacia_skating_lake', 'Skating Lake', 'ride', 'ice_skating',
  'A frozen lake with lamps, a skate-hire hut and a resident penguin who has never once fallen over and will not let you forget it.',
  { cost: 7600, upkeep: 190, unlock: 9, shape: 'circle', w: 3.6, capacity: 26, visit: 20, price: 22, need: 'fun', satisfy: 84, activity: 'watch', show: true, outdoor: true, staff: 1, appeal: 2.5, stand: [0.5, 1.15] },
  cyl(0, 0, 0, 3.56, 0.06, 3.56, SNOW, { n: 18 }),
  torus(0, 0, 0, 3.0, 0.2, 3.0, SNOW2, { n: 18 }),
  cyl(0, 0.04, 0, 2.66, 0.05, 2.66, RINK, { n: 18, e: 0.15 }),
  torus(0, 0.085, 0, 1.9, 0.02, 1.7, '#F4FBFF', { n: 12 }),
  // the island and its tree
  sphere(0, -0.05, 0, 0.6, 0.26, 0.6, SNOW, { n: 7 }),
  cyl(0, 0.12, 0, 0.1, 0.24, 0.1, BARK, { n: 5 }),
  cone(0, 0.26, 0, 0.56, 0.5, 0.56, PINE, { n: 6, sway: 0.3 }), cone(0, 0.6, 0, 0.38, 0.44, 0.38, PINE2, { n: 6, sway: 0.4 }),
  sphere(0, 1.0, 0, 0.14, 0.14, 0.14, 'accent', { n: 5, e: 1 }),
  // the skate-hire hut at the back
  box(0, 0.06, -1.45, 0.78, 0.5, 0.4, 'primary'),
  roof(0, 0.56, -1.45, 0.54, 0.3, 0.88, 'roof', { r: [0, 90, 0] }),
  roof(0, 0.66, -1.45, 0.36, 0.22, 0.84, SNOW, { r: [0, 90, 0] }),
  win(0, 0.24, -1.25, 0.42, 0.2), box(0, 0.22, -1.2, 0.52, 0.04, 0.1, 'wood'),
  box(0, 0.88, -1.44, 0.5, 0.16, 0.04, 'accent', { e: 0.5 }),
  // lamps round the rim, benches at the front
  ring(4, 1.62, (x, z) => lamp(x, 0.06, z, 0.7), 45),
  ring(2, 1.6, (x, z, a) => box(x, 0.06, z, 0.56, 0.14, 0.18, 'wood', { r: [0, a, 0] }), -22, 44),
  pine(-1.32, 0.04, -0.82, 0.8), pine(1.3, 0.04, -0.86, 0.85),
  // the penguin who skates round and round
  grp(1, [0, 0.1, 0], { anim: 'spin', sp: 18 },
    sphere(0, 0.09, 0.95, 0.2, 0.34, 0.2, PENG, { n: 7 }), sphere(0.05, 0.1, 0.95, 0.13, 0.26, 0.15, 'white', { n: 6 }),
    cone(0.1, 0.33, 0.95, 0.05, 0.1, 0.05, BEAK, { n: 4, r: [0, 0, -90] }), torus(0, 0.29, 0.95, 0.2, 0.05, 0.2, 'red', { n: 8 })),
  lvl(2, torus(0, 0.17, 0, 2.98, 0.04, 2.98, 'light', { n: 14, e: 1 })),
  lvl(3, [[0.18, 0.38, 0.12, 'red'], [-0.14, 0.52, 0.12, 'yellow'], [0.04, 0.7, 0.12, 'blue']].map(([x, y, z, c]) => sphere(x, y, z, 0.07, 0.07, 0.07, c, { n: 4, e: 1 })),
    grp(2, [0, 0.1, 0], { anim: 'spin', sp: 18 },
      sphere(0, 0.09, -0.95, 0.16, 0.26, 0.16, PENG, { n: 7 }), sphere(-0.04, 0.1, -0.95, 0.1, 0.2, 0.12, 'white', { n: 6 }),
      cone(-0.08, 0.27, -0.95, 0.04, 0.08, 0.04, BEAK, { n: 4, r: [0, 0, 90] }))),
);

// A snowy hill with a start hut on top and a winding chute down to a snowbank; one sled is always on its way down.
{
  const A = [-1.0, 1.52, 0.04], B = [0.15, 1.0, 0.45], C = [-0.55, 0.55, 1.05], E = [1.82, 0.08, 0.82];
  const seg = (a, b) => {
    const hx = b[0] - a[0], hz = b[2] - a[2], hl = Math.hypot(hx, hz), sx = -hz / hl * 0.17, sz = hx / hl * 0.17;
    return [beam('box', a, b, 0.38, 0.06, 'secondary'),
      beam('box', [a[0] + sx, a[1] + 0.05, a[2] + sz], [b[0] + sx, b[1] + 0.05, b[2] + sz], 0.05, 0.12, 'primary'),
      beam('box', [a[0] - sx, a[1] + 0.05, a[2] - sz], [b[0] - sx, b[1] + 0.05, b[2] - sz], 0.05, 0.12, 'primary')];
  };
  const L = Math.hypot(E[0] - C[0], E[1] - C[1], E[2] - C[2]);
  const at = (t, lift = 0) => [C[0] + t * (E[0] - C[0]), C[1] + t * (E[1] - C[1]) + lift, C[2] + t * (E[2] - C[2])];
  const dir = [(E[0] - C[0]) / L, (E[1] - C[1]) / L, (E[2] - C[2]) / L].map(v => Math.round(v * 1000) / 1000);
  F('glacia_toboggan_run', 'Toboggan Run', 'ride', 'sledding',
    'A snowy hill, a winding chute and a sled with no brakes whatsoever. The snowbank at the bottom has seen things.',
    { cost: 15000, upkeep: 370, unlock: 11, w: 4.4, d: 3.0, capacity: 24, visit: 16, price: 38, need: 'fun', satisfy: 96, activity: 'ride', outdoor: true, staff: 2, appeal: 2.5 },
    box(0, 0, 0, 4.34, 0.05, 2.94, SNOW),
    cyl(-1.05, 0, -0.3, 2.2, 1.15, 2.3, SNOW2, { n: 9, taper: 0.55 }),
    dome(-1.05, 1.13, -0.3, 1.04, 0.45, 1.08, SNOW, { n: 9 }),
    dome(0.3, 0.0, -0.95, 1.4, 0.42, 1.0, SNOW, { n: 8 }),
    // the start hut and its flag
    box(-1.12, 1.48, -0.4, 0.52, 0.42, 0.44, 'primary'),
    roof(-1.12, 1.9, -0.4, 0.64, 0.3, 0.54, 'roof'), roof(-1.12, 1.98, -0.4, 0.44, 0.24, 0.52, SNOW),
    win(-1.12, 1.58, -0.18, 0.22, 0.2),
    cyl(-1.42, 1.4, -0.6, 0.03, 0.9, 0.03, 'dark', { n: 4 }), box(-1.3, 2.12, -0.6, 0.22, 0.14, 0.02, 'accent', { anim: 'sway', sp: 0.8, amp: 0.05 }),
    // the chute: three runs, two banked turns on stilts
    seg(A, B), seg(B, C), seg(C, E),
    cyl(B[0], B[1] - 0.06, B[2], 0.56, 0.08, 0.56, 'secondary', { n: 10 }), cyl(C[0], C[1] - 0.06, C[2], 0.56, 0.08, 0.56, 'secondary', { n: 10 }),
    cyl(B[0], 0.04, B[2], 0.1, B[1] - 0.1, 0.1, 'wood', { n: 5 }), cyl(C[0], 0.04, C[2], 0.1, C[1] - 0.1, 0.1, 'wood', { n: 5 }),
    cyl(-0.42, 0.04, 0.24, 0.08, 1.22, 0.08, 'wood', { n: 4 }), cyl(at(0.4)[0], 0.04, at(0.4)[2], 0.08, at(0.4)[1] - 0.08, 0.08, 'wood', { n: 4 }),
    // the sled on its way down, one waiting at the top, and the snowbank that stops them
    grp(1, at(0.5, 0.08), { anim: 'bob', ax: dir, sp: 0.2, amp: 0.9 },
      beam('box', at(0.45, 0.08), at(0.57, 0.08), 0.24, 0.07, 'accent'),
      sphere(...at(0.5, 0.1), 0.17, 0.22, 0.17, 'red', { n: 5 })),
    box(-0.8, 1.5, -0.2, 0.32, 0.06, 0.18, 'accent', { r: [0, 20, 0] }),
    sphere(1.92, -0.08, 0.8, 0.46, 0.34, 0.86, SNOW, { n: 7 }),
    // rope tow back up and some pines
    cyl(0.62, 0.04, -0.4, 0.05, 0.6, 0.05, 'dark', { n: 4 }), beam('cyl', [0.62, 0.6, -0.4], [-0.86, 1.72, -0.62], 0.025, 0.025, 'dark', { n: 3 }),
    pine(1.35, 0.04, -0.95, 0.95), pine(1.85, 0.04, -0.6, 0.8),
    lvl(2, [[1.55, 1.25], [1.25, 0.32]].map(([x, z], i) => [cyl(x, 0.04, z, 0.03, 0.62, 0.03, 'dark', { n: 4 }),
      box(x + 0.1, 0.5, z, 0.2, 0.12, 0.02, i ? 'roof' : 'accent', { anim: 'sway', sp: 0.9, amp: 0.05 })])),
    lvl(3, [0.25, 0.55, 0.85].map(t => { const [x, y, z] = at(t, 0.2); return sphere(x, y, z, 0.09, 0.09, 0.09, 'light', { n: 4, e: 1 }); })),
  );
}

// ============================================================================================= decorations

D('glacia_frostberry', 'Frostberry Bush', 'nature', 'eco',
  'A snowy little bush whose berries glow blue all night. Delicious in cocoa, alarming in the dark.',
  { cost: 90, unlock: 6, shape: 'circle', w: 0.7, appeal: 1.8 },
  sphere(-0.08, -0.05, 0.04, 0.42, 0.4, 0.42, '#5E9F7E', { n: 7, sway: 0.3 }),
  sphere(0.12, -0.05, -0.06, 0.4, 0.36, 0.4, '#6DAF8C', { n: 7, sway: 0.35 }),
  sphere(0.0, 0.12, -0.02, 0.38, 0.32, 0.36, '#7FBF9C', { n: 7, sway: 0.4 }),
  sphere(0.0, 0.36, -0.02, 0.28, 0.09, 0.26, SNOW, { n: 5, sway: 0.4 }),
  sphere(-0.15, 0.26, 0.08, 0.2, 0.07, 0.18, SNOW, { n: 5, sway: 0.35 }),
  [[0.18, 0.18, 0.15], [-0.17, 0.14, 0.2], [0.02, 0.06, 0.25], [0.27, 0.06, -0.04], [-0.26, 0.08, -0.06], [0.1, 0.3, 0.12]].map(([x, y, z], i) =>
    sphere(x, y, z, 0.1, 0.1, 0.1, i % 2 ? BERRY2 : BERRY, { n: 4, e: 1, sway: 0.4, r: [0, 45, 0] })));

D('glacia_ice_swan', 'Ice Swan', 'deco', 'flutter_dash',
  'A swan carved from a single block of ice by a sculptor with very cold hands and very strong opinions about necks.',
  { cost: 400, unlock: 6, shape: 'circle', w: 1.0, appeal: 3.2 },
  cyl(0, 0, 0, 0.84, 0.16, 0.84, SNOW, { n: 8 }),
  cyl(0, 0.16, 0, 0.66, 0.06, 0.66, ICE3, { n: 8, e: 0.3 }),
  sphere(0, 0.2, -0.06, 0.38, 0.3, 0.56, ICE, { n: 7, e: 0.35 }),
  cone(0, 0.3, -0.3, 0.2, 0.24, 0.12, ICE2, { n: 4, r: [-50, 0, 0], e: 0.35 }),
  mirror(sphere(0.12, 0.3, -0.1, 0.12, 0.3, 0.44, ICE2, { n: 5, r: [-20, 0, -28], e: 0.35 })),
  beam('cyl', [0, 0.34, 0.12], [0, 0.58, 0.24], 0.09, 0.09, ICE, { n: 5, e: 0.35 }),
  beam('cyl', [0, 0.58, 0.24], [0, 0.8, 0.14], 0.08, 0.08, ICE, { n: 5, e: 0.35 }),
  sphere(0, 0.74, 0.12, 0.13, 0.12, 0.15, ICE2, { n: 5, e: 0.35 }),
  cone(0, 0.79, 0.18, 0.05, 0.13, 0.05, ICE3, { n: 4, r: [105, 0, 0], e: 0.35 }));

D('glacia_penguins', 'Penguin Parade', 'deco', 'emoji_nature',
  'Three penguins in order of height, waddling nowhere in particular. The little one is late again.',
  { cost: 380, unlock: 8, w: 1.2, d: 0.5, appeal: 3.2 },
  box(0, 0, 0, 1.16, 0.05, 0.46, SNOW),
  [[0.34, 0.62, 'red', 8], [-0.05, 0.48, null, 7], [-0.36, 0.34, null, 7]].map(([x, H, scarf, n], i) => {
    const F = 40, fx = Math.sin(rad(F)), fz = Math.cos(rad(F));  // all three face front-right, as if marching
    return grp(i + 1, [x, 0.05, 0], { anim: 'swing', ax: [0, 0, 1], sp: 0.9 + i * 0.2, amp: 6 },
      sphere(x, 0.05, 0, 0.5 * H, H, 0.46 * H, PENG, { n, r: [0, F, 0] }),
      sphere(x + fx * 0.08 * H, 0.06, fz * 0.08 * H, 0.38 * H, 0.78 * H, 0.36 * H, 'white', { n: 5, r: [0, F, 0] }),
      cone(x + fx * 0.2 * H, 0.05 + 0.76 * H, fz * 0.2 * H, 0.12 * H, 0.2 * H, 0.1 * H, BEAK, { n: 4, r: [90, F, 0] }),
      scarf ? cyl(x, 0.05 + 0.6 * H, 0, 0.52 * H, 0.07, 0.48 * H, scarf, { n: 6, r: [0, F, 0] }) : []);
  }),
  sphere(-0.3, 0.05 + 0.27, 0.06, 0.05, 0.04, 0.13, '#9FB4C4', { n: 4, r: [0, 40, 0] }));

D('glacia_aurora_arch', 'Aurora Arch', 'deco', 'auto_awesome',
  'An ice arch hung with a captured scrap of the northern lights. It ripples in the breeze and hums very faintly in G.',
  { cost: 1600, unlock: 10, w: 1.6, d: 0.5, appeal: 5.5 },
  box(0, 0, 0, 1.56, 0.06, 0.46, SNOW),
  mirror(box(0.6, 0.06, 0, 0.22, 0.8, 0.22, ICE, { e: 0.3, taper: 0.08 }),
    beam('box', [0.58, 0.84, 0], [0.22, 1.36, 0], 0.2, 0.2, ICE2, { e: 0.3 })),
  box(0, 1.3, 0, 0.5, 0.2, 0.24, ICE, { e: 0.3 }),
  box(0, 1.5, 0, 0.42, 0.06, 0.2, SNOW),
  [[-0.36, 0.98, 0.52, AUR1], [-0.18, 1.28, 0.7, AUR2], [0, 1.3, 0.8, AUR1], [0.18, 1.28, 0.66, AUR3], [0.36, 0.98, 0.5, AUR2]].map(([x, y, h, c], i) =>
    box(x, y, 0, 0.12, h, 0.02, c, { e: 1, taper: 0.4, r: [180, 0, 0], anim: 'swing', ax: [1, 0, 0], sp: 0.3 + i * 0.07, amp: 10 })));

export default list;
