// Planet Resort — local specials: buildings and decorations sold on one planet only. Which planet sells what is
// decided in planets.mjs (each planet's `local` list); this file only holds the models and their numbers.
// Same conventions as buildings.mjs (facilities) and decorations.mjs (≤ 12 parts / 350 triangles, tint: false).
import { box, cyl, cone, sphere, dome, torus, roof, ring, lvl, grp, flat, mirror, shift, win, door, lamp, parasol } from './lib.mjs';

const list = [];
function B(id, name, cat, icon, desc, stats, ...parts) {
  list.push({ id, name, cat, icon, desc, ...stats, parts: flat(parts) });
}
function D(id, name, icon, desc, stats, ...parts) {
  list.push({ id, name, cat: 'deco', icon, desc, tint: false, ...stats, parts: flat(parts) });
}
const STEAM = '#FFFFFF', TRUNK = '#9A6B43', SNOW = '#F4F9FC', SNOW2 = '#DCEAF3', ICE = '#BFE6F7';
/** Three bars crossing at (cx, cy): a six-pointed snowflake facing +Z. Bars rotate about their base, so offset each base. */
const star = (cx, cy, z, L, c) => [0, 60, 120].map(a => { const r = a * Math.PI / 180; return box(cx + Math.sin(r) * L / 2, cy - Math.cos(r) * L / 2, z, 0.05, L, 0.03, c, { e: 1, r: [0, 0, a] }); });
const puff = (x, y, z, s, g, sp = 0.35, amp = 0.08, c = STEAM) => sphere(x, y, z, s, s * 0.8, s, c, { n: 6, g, anim: 'bob', sp, amp, pv: [x, y, z] });

// =============================================================================================== PARADISO PRIME
B('coconut_shy', 'Coconut Shy', 'ride', 'sports_baseball',
  'Three balls, one coconut, zero chance. The coconuts are glued on. We are not legally obliged to tell you that.',
  { cost: 1000, upkeep: 26, unlock: 2, w: 2.2, d: 1.8, capacity: 8, visit: 12, price: 10, need: 'fun', satisfy: 55, activity: 'ride', staff: 1, outdoor: true, appeal: 0.5 },
  box(0, 0, -0.24, 2.1, 0.08, 1.1, 'wood'),
  box(0, 0.08, -0.72, 1.9, 0.98, 0.1, 'primary'),
  mirror(box(0.9, 0.08, -0.42, 0.08, 0.98, 0.6, 'primary')),
  // a shallow striped canopy along the back, so the coconuts stay in view
  box(0, 1.0, -0.62, 2.04, 0.05, 0.46, 'roof', { r: [18, 0, 0] }),
  [-0.68, 0, 0.68].map(x => box(x, 1.015, -0.62, 0.34, 0.05, 0.46, 'white', { r: [18, 0, 0] })),
  box(0, 1.06, -0.74, 1.0, 0.28, 0.06, 'accent'),
  sphere(0, 1.1, -0.71, 0.16, 0.15, 0.1, '#7A5232', { n: 6 }),
  // coconuts on posts
  [-0.55, 0, 0.55].map(x => [cyl(x, 0.08, -0.26, 0.06, 0.5, 0.06, 'wood', { n: 5 }), sphere(x, 0.57, -0.26, 0.2, 0.19, 0.2, '#7A5232', { n: 7 })]),
  // counter with a bucket of balls
  box(0, 0.08, 0.16, 1.8, 0.34, 0.16, 'secondary'),
  box(0, 0.42, 0.16, 1.9, 0.05, 0.24, 'trim'),
  cyl(0.62, 0.47, 0.16, 0.2, 0.12, 0.2, 'red', { n: 7 }),
  sphere(0.58, 0.56, 0.16, 0.08, 0.08, 0.08, 'white', { n: 5 }), sphere(0.66, 0.57, 0.18, 0.08, 0.08, 0.08, 'white', { n: 5 }),
  // throwing line
  mirror(cyl(0.9, 0, 0.7, 0.05, 0.26, 0.05, 'wood', { n: 4 })), box(0, 0.24, 0.7, 1.8, 0.025, 0.025, 'red'),
  lvl(2, [-0.66, -0.22, 0.22, 0.66].map(x => sphere(x, 0.86, -0.4, 0.08, 0.08, 0.08, 'light', { n: 4, e: 1 })),
    sphere(-0.8, 0.5, -0.5, 0.14, 0.18, 0.12, 'pink', { n: 6 }), sphere(-0.8, 0.66, -0.5, 0.11, 0.1, 0.09, 'pink', { n: 6 }),
    sphere(0.8, 0.5, -0.5, 0.14, 0.18, 0.12, 'teal', { n: 6 }), sphere(0.8, 0.66, -0.5, 0.11, 0.1, 0.09, 'teal', { n: 6 })),
  lvl(3, grp(1, [0, 1.46, -0.7], { anim: 'spin', sp: 40 }, sphere(0, 1.34, -0.7, 0.26, 0.25, 0.26, '#7A5232', { n: 8, e: 0.2 }),
    torus(0, 1.43, -0.7, 0.34, 0.04, 0.34, 'light', { n: 10, e: 1 }))),
);

D('surfboard_rack', 'Surfboard Rack', 'surfing', 'Somewhere to park your board while you tell everyone about the wave you nearly caught.',
  { cost: 60, unlock: 1, w: 0.9, d: 0.4, appeal: 1.2 },
  mirror(box(0.38, 0, -0.06, 0.05, 0.5, 0.05, TRUNK)),
  box(0, 0.44, -0.06, 0.82, 0.05, 0.06, TRUNK), box(0, 0.12, -0.06, 0.82, 0.04, 0.05, TRUNK),
  [['red', -0.26], ['#FFD35C', 0], ['teal', 0.26]].map(([c, x]) => [
    sphere(x, 0, 0.1, 0.19, 0.66, 0.05, c, { n: 8, r: [-14, 0, 0] }),
    box(x, 0.06, 0.128, 0.035, 0.5, 0.01, 'white', { r: [-14, 0, 0] }),
  ]),
);

// =============================================================================================== GLACIA MINOR
B('igloo_inn', 'Igloo Inn', 'stay', 'cottage',
  'Snow walls, fur rugs and the warmest welcome on the planet, which admittedly is not saying much.',
  { cost: 800, upkeep: 20, unlock: 1, shape: 'circle', w: 2.0, capacity: 6, price: 40, need: 'rest', satisfy: 100, activity: 'sleep', staff: 1 },
  cyl(0, 0, 0, 1.94, 0.06, 1.94, 'trim', { n: 16 }),
  dome(0, 0.06, -0.15, 1.5, 1.0, 1.5, SNOW, { n: 14 }),
  torus(0, 0.34, -0.15, 1.45, 0.035, 1.45, SNOW2, { n: 14 }),
  torus(0, 0.64, -0.15, 1.2, 0.035, 1.2, SNOW2, { n: 12 }),
  torus(0, 0.88, -0.15, 0.74, 0.035, 0.74, SNOW2, { n: 10 }),
  // tunnel entrance with a warm doorway
  box(0, 0.06, 0.4, 0.62, 0.3, 0.56, SNOW),
  cyl(0, 0.36, 0.12, 0.62, 0.56, 0.62, SNOW, { n: 10, r: [90, 0, 0] }),
  box(0, 0.06, 0.682, 0.28, 0.32, 0.02, 'secondary'),
  cyl(0, 0.36, 0.672, 0.28, 0.02, 0.28, 'glass', { n: 8, r: [90, 0, 0], e: 0.9 }),
  mirror(sphere(0.47, 0.3, 0.39, 0.2, 0.2, 0.08, 'glass', { n: 6, e: 0.9, r: [0, 40, 0] })),
  // stove pipe, flag and lantern
  cyl(0.3, 0.78, -0.4, 0.1, 0.42, 0.1, 'metal', { n: 5 }), puff(0.3, 1.28, -0.4, 0.16, 1), puff(0.36, 1.52, -0.44, 0.11, 2, 0.3),
  cyl(-0.38, 0.86, -0.3, 0.03, 0.5, 0.03, 'wood', { n: 4 }), box(-0.3, 1.18, -0.3, 0.16, 0.12, 0.02, 'roof', { anim: 'sway', sp: 0.7, amp: 8, pv: [-0.38, 1.24, -0.3] }),
  lamp(0.42, 0.06, 0.72, 0.42),
  lvl(2, box(-0.62, 0.1, 0.4, 0.22, 0.04, 0.4, 'wood'), box(-0.71, 0.06, 0.4, 0.02, 0.04, 0.44, 'metal'), box(-0.53, 0.06, 0.4, 0.02, 0.04, 0.44, 'metal'),
    lamp(-0.42, 0.06, 0.72, 0.42)),
  lvl(3, dome(-0.55, 0.06, -0.4, 0.5, 0.4, 0.5, SNOW, { n: 10 }), sphere(-0.62, 0.14, -0.2, 0.12, 0.12, 0.05, 'glass', { n: 6, e: 0.9, r: [0, -20, 0] }),
    torus(0, 0.1, -0.15, 1.6, 0.04, 1.6, 'light', { n: 14, e: 1 })),
);

B('cocoa_cabin', 'Cocoa Cabin', 'food', 'local_cafe',
  'Hot chocolate thick enough to stand a spoon in. The marshmallows are the size of your head, on purpose.',
  { cost: 700, upkeep: 20, unlock: 2, w: 1.7, d: 1.7, capacity: 6, visit: 10, price: 9, need: 'food', satisfy: 50, activity: 'eat', staff: 1 },
  box(0, 0, 0, 1.64, 0.08, 1.64, 'stone'),
  box(0, 0.08, -0.22, 1.24, 0.62, 0.92, 'wood'),
  [0.2, 0.4, 0.6].map(y => cyl(0.64, y, 0.25, 0.09, 1.28, 0.09, '#8C5A36', { n: 6, r: [0, 0, 90] })),
  roof(0, 0.7, -0.22, 1.24, 0.46, 1.56, 'roof', { r: [0, 90, 0] }),
  roof(0, 0.745, -0.22, 1.08, 0.43, 1.5, SNOW, { r: [0, 90, 0] }),
  // serving hatch
  box(0, 0.26, 0.262, 0.62, 0.3, 0.03, 'glass', { e: 0.85 }),
  box(0, 0.24, 0.32, 0.84, 0.05, 0.18, 'trim'),
  box(0, 0.6, 0.3, 0.8, 0.05, 0.22, 'accent', { r: [14, 0, 0] }),
  // the giant mug on the ridge
  cyl(0, 1.06, -0.22, 0.5, 0.46, 0.5, 'secondary', { n: 10 }),
  cyl(0, 1.16, -0.22, 0.52, 0.08, 0.52, 'white', { n: 10 }),
  cyl(0, 1.5, -0.22, 0.42, 0.03, 0.42, '#6B3E26', { n: 10 }),
  torus(0.3, 1.2, -0.26, 0.26, 0.07, 0.26, 'secondary', { n: 8, r: [90, 0, 0] }),
  box(-0.08, 1.5, -0.26, 0.16, 0.12, 0.16, 'white', { r: [10, 25, 0] }), box(0.1, 1.5, -0.16, 0.13, 0.1, 0.13, '#FFE3EC', { r: [0, 50, 12] }),
  puff(0, 1.72, -0.22, 0.2, 1), puff(0.06, 1.98, -0.26, 0.14, 2, 0.3),
  // firewood and a snow drift
  [0.12, 0.24].map(y => cyl(-0.72, y - 0.04, -0.62, 0.12, 0.46, 0.12, '#8C5A36', { n: 6, r: [90, 0, 0] })),
  sphere(0.6, 0.04, 0.55, 0.42, 0.16, 0.3, SNOW, { n: 8 }),
  lvl(2, mirror(lamp(0.7, 0.08, 0.7, 0.44)), box(-0.48, 0.08, 0.62, 0.4, 0.14, 0.16, 'wood')),
  lvl(3, torus(0, 0.7, -0.22, 1.5, 0.04, 1.2, 'light', { n: 12, e: 1 }), cyl(0.3, 1.52, -0.26, 0.04, 0.32, 0.04, '#E8E4E0', { n: 4, r: [0, 0, -20] })),
);

D('ice_swan', 'Ice Swan', 'ac_unit', "Carved from a single block of glacier. Melts very slightly every time somebody says 'warm'.",
  { cost: 180, unlock: 3, shape: 'circle', w: 0.8, appeal: 2 },
  cyl(0, 0, 0, 0.5, 0.1, 0.5, '#C8D8E4', { n: 8 }),
  cyl(0, 0.1, 0, 0.44, 0.03, 0.44, ICE, { n: 8, e: 0.2 }),
  sphere(0, 0.1, -0.04, 0.38, 0.26, 0.56, ICE, { n: 8, e: 0.25 }),
  mirror(sphere(0.13, 0.2, -0.1, 0.14, 0.26, 0.4, '#DDF3FF', { n: 6, e: 0.25, r: [-20, 0, -30] })),
  cyl(0, 0.26, 0.16, 0.08, 0.34, 0.08, ICE, { n: 6, e: 0.25, r: [-8, 0, 0] }),
  sphere(0, 0.56, 0.12, 0.12, 0.11, 0.17, ICE, { n: 6, e: 0.25 }),
  cone(0, 0.61, 0.2, 0.05, 0.12, 0.05, '#8FCBEA', { n: 4, r: [110, 0, 0] }),
  cone(0, 0.2, -0.24, 0.16, 0.16, 0.08, '#DDF3FF', { n: 5, r: [-50, 0, 0] }),
);

// =============================================================================================== SCORCHIO
B('chill_dome', 'The Chill Dome', 'spa', 'ac_unit',
  'An air-conditioned bubble kept at a crisp nineteen degrees. Guests go in red and come out merely pink.',
  { cost: 1300, upkeep: 34, unlock: 3, shape: 'circle', w: 2.0, capacity: 6, visit: 18, price: 13, need: 'relax', satisfy: 65, activity: 'relax', staff: 1 },
  cyl(0, 0, 0, 1.94, 0.08, 1.94, 'stone', { n: 16 }),
  dome(0, 0.08, -0.08, 1.5, 0.96, 1.5, 'primary', { n: 14 }),
  cyl(0, 0.24, -0.08, 1.5, 0.16, 1.5, 'glass', { n: 14, e: 0.6 }),
  torus(0, 0.42, -0.08, 1.46, 0.05, 1.46, 'secondary', { n: 14 }),
  torus(0, 0.74, -0.08, 1.06, 0.05, 1.06, 'secondary', { n: 12 }),
  sphere(0, 0.98, -0.08, 0.2, 0.14, 0.2, 'glass', { n: 6, e: 0.8 }),
  // entrance porch and the snowflake sign
  box(0, 0.08, 0.6, 0.56, 0.48, 0.3, 'primary'),
  box(0, 0.08, 0.752, 0.3, 0.36, 0.02, 'glass', { e: 0.9 }),
  box(0, 0.56, 0.6, 0.66, 0.06, 0.38, 'roof'),
  star(0, 0.82, 0.79, 0.34, '#8FE3FF'),
  // air-conditioning units with spinning fans
  mirror(box(0.7, 0.08, -0.32, 0.22, 0.28, 0.34, 'metal'),
    grp(1, [0.7, 0.37, -0.32], { anim: 'spin', sp: 240 }, cyl(0.7, 0.36, -0.32, 0.18, 0.02, 0.18, 'dark', { n: 8 }), box(0.7, 0.375, -0.32, 0.17, 0.012, 0.04, 'grey'))),
  // a thermometer that is very pleased with itself
  cyl(-0.6, 0.08, 0.5, 0.08, 0.64, 0.08, 'white', { n: 6 }), sphere(-0.6, 0.06, 0.5, 0.15, 0.15, 0.15, 'blue', { n: 6, e: 0.4 }),
  cyl(-0.6, 0.16, 0.54, 0.04, 0.12, 0.04, 'blue', { n: 4 }),
  puff(0.32, 0.12, 0.76, 0.12, 2, 0.4, 0.05, '#E6F7FF'), puff(-0.28, 0.1, 0.74, 0.1, 3, 0.45, 0.05, '#E6F7FF'),
  lvl(2, mirror(lamp(0.42, 0.08, 0.76, 0.42))),
  lvl(3, torus(0, 0.1, 0, 1.84, 0.04, 1.84, '#8FE3FF', { n: 16, e: 1 }), torus(0, 0.9, -0.08, 0.5, 0.04, 0.5, 'light', { n: 10, e: 1 })),
);

B('magma_grill', 'Magma Grill', 'food', 'outdoor_grill',
  'Steaks seared on a real lava vent. Well done takes four seconds. Rare is just a rumour.',
  { cost: 1900, upkeep: 50, unlock: 4, shape: 'circle', w: 2.2, capacity: 10, visit: 16, price: 16, need: 'food', satisfy: 75, activity: 'eat', staff: 1, outdoor: true, appeal: 1 },
  cyl(0, 0, 0, 2.14, 0.08, 2.14, 'stone', { n: 16 }),
  // the vent: an open lava pool out front, ringed with rock
  cyl(0, 0.08, 0.2, 1.0, 0.14, 1.0, '#3A2C30', { n: 9 }),
  cyl(0, 0.21, 0.2, 0.8, 0.04, 0.8, '#FF6A1F', { n: 9, e: 1, anim: 'pulse', sp: 0.7, amp: 0.08 }),
  sphere(0.06, 0.2, 0.36, 0.2, 0.1, 0.16, '#FFC23D', { n: 5, e: 1, anim: 'bob', sp: 0.5, amp: 0.03 }),
  ring(5, 0.5, (x, z) => sphere(x, 0.12, z + 0.2, 0.2, 0.14, 0.18, '#4A3A3E', { n: 5 }), 18),
  // grill grate over the back half, steaks sizzling
  mirror(cyl(0.3, 0.08, -0.02, 0.04, 0.28, 0.04, 'dark', { n: 4 })),
  box(0, 0.34, 0.02, 0.72, 0.03, 0.36, 'dark'),
  box(-0.16, 0.37, -0.02, 0.2, 0.04, 0.14, '#8A3A2A', { r: [0, 20, 0] }), box(0.16, 0.37, 0.06, 0.2, 0.04, 0.14, '#8A3A2A', { r: [0, -15, 0] }),
  puff(-0.1, 0.5, 0.02, 0.12, 3, 0.4, 0.07, '#B8B2BC'),
  // chef station under a canopy at the back
  [[-0.36, -0.88], [0.36, -0.88], [-0.36, -0.22], [0.36, -0.22]].map(([x, z]) => cyl(x, 0.08, z, 0.07, 0.94, 0.07, 'wood', { n: 5 })),
  box(0, 0.08, -0.62, 0.86, 0.34, 0.36, 'primary'),
  box(0, 0.42, -0.62, 0.94, 0.04, 0.42, 'trim'),
  cone(0, 0.98, -0.52, 1.08, 0.36, 1.08, 'roof', { n: 8 }),
  torus(0, 0.95, -0.52, 1.08, 0.06, 1.08, 'trim', { n: 8 }),
  cyl(0, 1.2, -0.52, 0.1, 0.34, 0.1, 'metal', { n: 5 }),
  puff(0, 1.62, -0.52, 0.18, 1, 0.3, 0.08, '#8A8590'), puff(0.06, 1.86, -0.56, 0.12, 2, 0.26, 0.08, '#A39EA8'),
  box(0, 0.84, -0.06, 0.6, 0.18, 0.04, 'secondary', { r: [-20, 0, 0] }),
  // stools round the front of the pool
  [[-0.58, 0.56], [-0.24, 0.84], [0.24, 0.84], [0.58, 0.56]].map(([x, z]) => cyl(x, 0.08, z, 0.16, 0.2, 0.16, 'accent', { n: 6 })),
  lvl(2, [[-0.86, -0.1], [0.86, -0.1]].map(([x, z]) => [cyl(x, 0.08, z, 0.05, 0.58, 0.05, TRUNK, { n: 4 }), cone(x, 0.6, z, 0.12, 0.2, 0.12, 'orange', { n: 5, e: 1, anim: 'pulse', sp: 2, amp: 0.2 })])),
  lvl(3, torus(0, 0.06, 0, 2.0, 0.05, 2.0, 'orange', { n: 16, e: 1 }), sphere(0, 1.3, -0.04, 0.12, 0.12, 0.12, 'light', { n: 5, e: 1 })),
);

D('lava_lamp', 'Lava Lamp', 'emoji_objects', 'A lava lamp the size of a wardrobe, filled with actual lava. Very groovy. Also very hot.',
  { cost: 70, unlock: 2, shape: 'circle', w: 0.45, appeal: 1.2 },
  cyl(0, 0, 0, 0.4, 0.22, 0.4, '#B8BFCB', { n: 8, taper: 0.45 }),
  cyl(0, 0.2, 0, 0.24, 0.04, 0.24, '#8E96A4', { n: 8 }),
  cyl(0, 0.46, 0, 0.26, 0.24, 0.26, '#A66BEA', { n: 8, e: 0.5, taper: 0.3, r: [180, 0, 0] }),
  cyl(0, 0.46, 0, 0.26, 0.26, 0.26, '#A66BEA', { n: 8, e: 0.5, taper: 0.4 }),
  grp(1, [0, 0.3, 0], { anim: 'bob', sp: 0.18, amp: 0.1 }, sphere(0.06, 0.22, 0.04, 0.2, 0.2, 0.2, '#FF6A2A', { n: 6, e: 1 })),
  grp(2, [0, 0.45, 0], { anim: 'bob', sp: 0.13, amp: 0.08 }, sphere(-0.06, 0.38, -0.03, 0.18, 0.16, 0.18, '#FF9F3F', { n: 6, e: 1 })),
  grp(3, [0, 0.6, 0], { anim: 'bob', sp: 0.22, amp: 0.05 }, sphere(0.03, 0.56, 0.05, 0.13, 0.12, 0.13, '#FF6A2A', { n: 6, e: 1 })),
  cyl(0, 0.72, 0, 0.17, 0.14, 0.17, '#B8BFCB', { n: 8, taper: 0.45 }),
  sphere(0, 0.84, 0, 0.06, 0.06, 0.06, '#B8BFCB', { n: 5 }),
);

// =============================================================================================== CANDYFLOSS IV
const PINK = '#FF9EC8', PINK2 = '#FFC6DF', PINK3 = '#FF7DB4';
B('bouncy_castle', 'Bouncy Castle', 'ride', 'castle',
  'Pink, inflatable and structurally optimistic. Shoes off, dignity optional.',
  { cost: 1200, upkeep: 30, unlock: 2, w: 2.4, d: 2.4, capacity: 10, visit: 14, price: 12, need: 'fun', satisfy: 60, activity: 'ride', staff: 1, outdoor: true },
  box(0, 0, 0, 2.2, 0.16, 2.2, PINK3),
  box(0, 0.16, -0.9, 1.9, 0.62, 0.22, PINK),
  mirror(box(0.9, 0.16, -0.05, 0.22, 0.62, 1.7, PINK)),
  cyl(0.95, 0.78, -0.9, 0.24, 1.9, 0.24, PINK2, { n: 8, r: [0, 0, 90] }),
  mirror(cyl(0.9, 0.78, -0.95, 0.24, 1.8, 0.24, PINK2, { n: 8, r: [90, 0, 0] })),
  // turrets
  [[-0.92, -0.92], [0.92, -0.92], [-0.92, 0.92], [0.92, 0.92]].map(([x, z], i) => [
    cyl(x, 0.16, z, 0.44, 1.02, 0.44, PINK, { n: 10 }),
    torus(x, 1.14, z, 0.5, 0.12, 0.5, PINK2, { n: 10 }),
    cone(x, 1.2, z, 0.44, 0.38, 0.44, 'roof', { n: 10, anim: 'pulse', sp: 0.5 + i * 0.07, amp: 0.06 }),
  ]),
  mirror(cyl(0.92, 1.56, -0.92, 0.03, 0.26, 0.03, 'dark', { n: 4 }), box(1.0, 1.7, -0.92, 0.16, 0.1, 0.02, 'accent', { anim: 'sway', sp: 0.8, amp: 8, pv: [0.92, 1.74, -0.92] })),
  // a front bumper
  cyl(0.7, 0.26, 0.98, 0.22, 1.4, 0.22, PINK2, { n: 8, r: [0, 0, 90] }),
  // bouncing balls
  sphere(-0.35, 0.18, -0.2, 0.26, 0.26, 0.26, 'yellow', { n: 7, anim: 'bob', sp: 0.9, amp: 0.22 }),
  sphere(0.32, 0.18, 0.1, 0.22, 0.22, 0.22, 'teal', { n: 7, anim: 'bob', sp: 1.1, amp: 0.26 }),
  sphere(0.1, 0.18, -0.5, 0.2, 0.2, 0.2, 'secondary', { n: 7, anim: 'bob', sp: 0.75, amp: 0.3 }),
  box(0, 0.9, -0.9, 0.56, 0.3, 0.08, 'white'), box(0, 0.94, -0.855, 0.42, 0.22, 0.02, 'accent'),
  lvl(2, mirror(box(0.45, 0.16, 1.02, 0.4, 0.04, 0.3, 'secondary', { r: [-12, 0, 0] }))),
  lvl(3, mirror([0.4, 0.8].map(z => sphere(0.92, 1.06, z - 0.95, 0.09, 0.09, 0.09, 'light', { n: 4, e: 1 }))),
    [-0.5, 0, 0.5].map(x => sphere(x, 0.96, -0.9, 0.09, 0.09, 0.09, 'light', { n: 4, e: 1 }))),
);

const GUMMY = '#F2394E', GUMMY2 = '#FF6B7E';
D('gummy_bear', 'Gummy Bear', 'cruelty_free', 'A gummy bear the size of a guest. Please do not lick the gummy bear. Everybody licks the gummy bear.',
  { cost: 160, unlock: 3, shape: 'circle', w: 0.6, appeal: 2 },
  sphere(0, 0.04, 0, 0.4, 0.38, 0.32, GUMMY, { n: 6, e: 0.25 }),
  sphere(0, 0.12, 0.06, 0.22, 0.24, 0.18, GUMMY2, { n: 5, e: 0.25 }),
  sphere(0, 0.38, 0, 0.28, 0.25, 0.25, GUMMY, { n: 6, e: 0.25 }),
  mirror(sphere(0.1, 0.57, -0.01, 0.1, 0.1, 0.07, GUMMY, { n: 4, e: 0.25 })),
  mirror(sphere(0.16, 0.14, 0.05, 0.1, 0.18, 0.1, GUMMY, { n: 5, e: 0.25, r: [-20, 0, 12] })),
  mirror(sphere(0.09, 0, 0.1, 0.14, 0.12, 0.18, GUMMY, { n: 5, e: 0.25 })),
  sphere(0, 0.42, 0.1, 0.12, 0.09, 0.07, GUMMY2, { n: 5, e: 0.25 }),
  mirror(sphere(0.055, 0.5, 0.11, 0.035, 0.035, 0.02, 'black', { n: 4 })),
);

// =============================================================================================== UMBRA ATOLL
const NEON = '#7CF3FF', ZAP = '#B98CFF', COPPER = '#D98236';
B('lightning_lounge', 'Lightning Lounge', 'night', 'bolt',
  'A storm-proof dance hall under a giant lightning rod. Every strike powers the disco. The DJ has excellent insurance.',
  { cost: 3800, upkeep: 95, unlock: 5, shape: 'circle', w: 3.0, capacity: 20, visit: 20, price: 17, need: 'fun', satisfy: 78, activity: 'dance', staff: 1, appeal: 1, night: true },
  cyl(0, 0, 0, 2.94, 0.1, 2.94, 'stone', { n: 18 }),
  torus(0, 0.08, 0, 2.8, 0.06, 2.8, NEON, { n: 18, e: 1 }),
  cyl(0, 0.1, 0, 2.2, 0.82, 2.2, 'primary', { n: 14 }),
  cyl(0, 0.38, 0, 2.24, 0.22, 2.24, 'glass', { n: 14, e: 0.9 }),
  torus(0, 0.88, 0, 2.34, 0.08, 2.34, 'trim', { n: 14 }),
  dome(0, 0.92, 0, 2.2, 0.5, 2.2, 'roof', { n: 14 }),
  // entrance and neon bolt sign
  box(0, 0.1, 1.06, 0.66, 0.58, 0.32, 'secondary'),
  box(0, 0.1, 1.23, 0.34, 0.42, 0.02, 'glass', { e: 0.9 }),
  box(0, 0.68, 1.12, 0.84, 0.3, 0.06, 'dark'),
  box(0.1, 0.7, 1.16, 0.08, 0.2, 0.03, 'yellow', { e: 1, r: [0, 0, 32] }), box(0.0, 0.81, 1.16, 0.07, 0.2, 0.03, 'yellow', { e: 1, r: [0, 0, -72] }),
  box(0.02, 0.8, 1.16, 0.08, 0.17, 0.03, 'yellow', { e: 1, r: [0, 0, 32] }),
  // the lightning rod
  cyl(0, 1.3, 0, 0.5, 0.16, 0.5, 'metal', { n: 8 }),
  cyl(0, 1.42, 0, 0.14, 1.3, 0.14, 'metal', { n: 6, taper: 0.4 }),
  [[1.62, 0.6], [1.86, 0.48], [2.08, 0.36]].map(([y, s]) => torus(0, y, 0, s, 0.08, s, COPPER, { n: 9, e: 0.4 })),
  cone(0, 2.7, 0, 0.08, 0.24, 0.08, 'metal', { n: 5 }),
  sphere(0, 2.86, 0, 0.28, 0.28, 0.28, NEON, { n: 7, e: 1, anim: 'pulse', sp: 1.6, amp: 0.3 }),
  grp(1, [0, 2.0, 0], { anim: 'spin', sp: 140 }, sphere(0.4, 1.94, 0, 0.12, 0.12, 0.12, ZAP, { n: 5, e: 1 }), sphere(-0.4, 1.94, 0, 0.12, 0.12, 0.12, NEON, { n: 5, e: 1 })),
  // speakers by the door
  mirror(box(0.52, 0.1, 1.1, 0.22, 0.4, 0.2, 'dark'), cyl(0.52, 0.32, 1.2, 0.14, 0.02, 0.14, 'grey', { n: 8, r: [90, 0, 0], anim: 'pulse', sp: 2, amp: 0.12 })),
  lvl(2, mirror(cyl(1.0, 0.1, 0.6, 0.12, 0.3, 0.12, 'dark', { n: 6 }), cyl(1.0, 0.4, 0.6, 0.1, 0.8, 0.1, ZAP, { n: 6, e: 1, r: [0, 0, 14] }))),
  lvl(3, mirror(cyl(1.0, 0.1, -0.7, 0.16, 0.5, 0.16, 'metal', { n: 6, taper: 0.3 }), sphere(1.0, 0.6, -0.7, 0.24, 0.24, 0.24, NEON, { n: 7, e: 1, anim: 'pulse', sp: 2.2, amp: 0.25 }))),
);

D('lightning_rod', 'Lightning Rod', 'bolt', 'Catches lightning so your guests do not have to. Hums faintly. Do not lick it either.',
  { cost: 80, unlock: 2, shape: 'circle', w: 0.4, appeal: 1.2 },
  cyl(0, 0, 0, 0.32, 0.06, 0.32, '#6E7480', { n: 6 }),
  cyl(0, 0.06, 0, 0.05, 0.92, 0.05, '#AEB8C6', { n: 5 }),
  cyl(0, 0.3, 0, 0.14, 0.04, 0.14, 'white', { n: 6 }),
  [0.52, 0.66].map(y => torus(0, y, 0, 0.17, 0.04, 0.17, COPPER, { n: 7, e: 0.3 })),
  cone(0, 0.98, 0, 0.06, 0.16, 0.06, '#AEB8C6', { n: 4 }),
  sphere(0, 1.08, 0, 0.12, 0.12, 0.12, NEON, { n: 6, e: 1, anim: 'pulse', sp: 2.2, amp: 0.35 }),
);

// =============================================================================================== MOSSMOOR
const STALK = '#F2E6CC', GILLS = '#E7D3AE', MOSS = '#86A95A';
const spot = (a, d, y, s, z0) => sphere(d * Math.sin(a * Math.PI / 180), y, z0 + d * Math.cos(a * Math.PI / 180), s, s * 0.34, s, 'white', { n: 6, r: [31, a, 0] });
B('toadstool_cottage', 'Toadstool Cottage', 'stay', 'cottage',
  'A giant mushroom with a front door. Damp, cosy and almost certainly not poisonous.',
  { cost: 2400, upkeep: 65, unlock: 3, shape: 'circle', w: 2.4, capacity: 10, price: 55, need: 'rest', satisfy: 100, activity: 'sleep', staff: 1, appeal: 1 },
  cyl(0, 0, 0, 2.34, 0.06, 2.34, MOSS, { n: 16 }),
  cyl(0, 0.06, -0.1, 1.12, 1.0, 1.12, 'primary', { n: 12, taper: 0.12 }),
  cyl(0, 0.98, -0.1, 2.06, 0.05, 2.06, GILLS, { n: 16 }),
  dome(0, 0.98, -0.1, 2.16, 0.84, 2.16, 'roof', { n: 16 }),
  sphere(0, 1.76, -0.1, 0.4, 0.12, 0.4, 'white', { n: 7 }),
  [0, 72, 144, 216, 288].map(a => spot(a + 36, 0.66, 1.6, 0.3, -0.1)),
  door(0, 0.06, 0.43, 0.32, 0.44),
  sphere(0, 0.5, 0.45, 0.07, 0.07, 0.07, 'accent', { n: 4 }),
  mirror(cyl(0.34, 0.6, 0.31, 0.2, 0.03, 0.2, 'glass', { n: 8, e: 0.9, r: [90, 40, 0] })),
  cyl(-0.5, 0.06, 0.44, 0.24, 0.05, 0.24, 'stone', { n: 6 }), cyl(-0.25, 0.06, 0.74, 0.22, 0.05, 0.22, 'stone', { n: 6 }), cyl(0.08, 0.06, 0.86, 0.22, 0.05, 0.22, 'stone', { n: 6 }),
  // chimney through the cap
  cyl(0.52, 1.4, -0.46, 0.14, 0.5, 0.14, 'stone', { n: 6 }), puff(0.52, 1.96, -0.46, 0.16, 1), puff(0.58, 2.2, -0.5, 0.11, 2, 0.3),
  // little mushrooms in the garden
  [[0.78, 0.52, 0.2], [0.94, 0.16, 0.15], [-0.86, -0.44, 0.18]].map(([x, z, s]) => [cyl(x, 0.06, z, s * 0.4, s * 0.9, s * 0.4, STALK, { n: 5 }), dome(x, 0.06 + s * 0.8, z, s * 1.4, s * 0.7, s * 1.4, 'red', { n: 7 })]),
  lvl(2, lamp(0.52, 0.06, 0.72, 0.5), [[-0.7, 0.62], [-0.54, 0.76]].map(([x, z]) => sphere(x, 0.06, z, 0.18, 0.14, 0.18, 'pink', { n: 5 }))),
  lvl(3, torus(0, 0.92, -0.1, 2.02, 0.05, 2.02, 'light', { n: 16, e: 1 })),
);

D('frog_fountain', 'Frog Fountain', 'emoji_nature', 'A stone frog on a lily pad, spitting water with tremendous dignity. Coins thrown at it are kept by the frog.',
  { cost: 240, unlock: 3, shape: 'circle', w: 0.9, appeal: 2.5 },
  cyl(0, 0, 0, 0.86, 0.14, 0.86, '#9C9690', { n: 10 }),
  cyl(0, 0.1, 0, 0.72, 0.05, 0.72, 'water', { n: 8, e: 0.3 }),
  cyl(-0.04, 0.14, -0.06, 0.42, 0.03, 0.42, '#4E9E4A', { n: 7 }),
  sphere(-0.04, 0.16, -0.08, 0.26, 0.2, 0.26, '#6CC24A', { n: 6 }),
  sphere(-0.04, 0.27, -0.01, 0.2, 0.15, 0.17, '#6CC24A', { n: 6 }),
  mirror(sphere(0.06, 0.36, 0, 0.08, 0.08, 0.08, 'white', { n: 4 })),
  mirror(sphere(0.12, 0.15, 0.04, 0.09, 0.06, 0.12, '#5AAE3C', { n: 4 })),
  cyl(-0.04, 0.3, 0.07, 0.035, 0.24, 0.035, '#A8E8FF', { n: 4, e: 0.6, r: [34, 0, 0], taper: 0.3 }),
  sphere(-0.04, 0.42, 0.24, 0.07, 0.1, 0.07, '#A8E8FF', { n: 4, e: 0.6, anim: 'bob', sp: 1.2, amp: 0.03 }),
  sphere(0.2, 0.13, 0.22, 0.12, 0.06, 0.12, 'pink', { n: 5 }),
);

// =============================================================================================== AURUM VALE
const SAIL = '#F4ECDC';
const blade = (a) => [box(0.6, 1.46, -0.2, 0.15, 0.48, 0.02, SAIL, { r: [0, 0, a] }), box(0.6, 1.46, -0.19, 0.035, 0.5, 0.025, 'wood', { r: [0, 0, a] })];
B('cider_mill', 'Cider Mill', 'food', 'local_drink',
  'Apples go in the top, cider comes out the bottom and the windmill does all the hard work. Fresh from the orchard.',
  { cost: 2100, upkeep: 55, unlock: 4, w: 2.2, d: 2.2, capacity: 10, visit: 16, price: 15, need: 'food', satisfy: 70, activity: 'eat', staff: 1, appeal: 1 },
  box(0, 0, 0, 2.14, 0.08, 2.14, 'stone'),
  // the barn shop
  box(-0.38, 0.08, -0.1, 1.16, 0.7, 1.36, 'primary'),
  roof(-0.38, 0.78, -0.1, 1.36, 0.56, 1.5, 'roof'),
  box(-0.38, 0.08, 0.582, 1.18, 0.08, 0.02, 'wood'), box(-0.38, 0.7, 0.582, 1.18, 0.08, 0.02, 'wood'),
  door(-0.38, 0.08, 0.6, 0.38, 0.46, 'secondary'),
  box(-0.38, 0.86, 0.62, 0.34, 0.16, 0.03, 'accent'),
  win(-0.78, 0.34, 0.6, 0.2, 0.22), win(0.02, 0.34, 0.6, 0.2, 0.22),
  // smock mill tower and its sails
  cyl(0.6, 0.08, -0.5, 0.66, 1.46, 0.66, 'wood', { n: 8, taper: 0.36 }),
  cone(0.6, 1.52, -0.5, 0.5, 0.34, 0.5, 'roof', { n: 8 }),
  box(0.6, 0.08, -0.16, 0.2, 0.34, 0.04, 'secondary'),
  grp(1, [0.6, 1.46, -0.2], { anim: 'spin', ax: [0, 0, 1], sp: 36 }, sphere(0.6, 1.4, -0.22, 0.12, 0.12, 0.1, 'dark', { n: 5 }), blade(0), blade(90), blade(180), blade(270)),
  // barrels and a crate of apples
  [[0.26, 0.74], [0.52, 0.78]].map(([x, z]) => [cyl(x, 0.08, z, 0.26, 0.32, 0.26, 'wood', { n: 8 }), torus(x, 0.26, z, 0.27, 0.03, 0.27, 'metal', { n: 8 })]),
  cyl(0.82, 0.24, 0.32, 0.26, 0.34, 0.26, 'wood', { n: 8, r: [0, 0, 90] }),
  box(-0.84, 0.08, 0.84, 0.36, 0.16, 0.26, 'wood'),
  [[-0.92, 0.8], [-0.84, 0.88], [-0.76, 0.8], [-0.86, 0.78]].map(([x, z], i) => sphere(x, 0.22, z, 0.1, 0.1, 0.1, i % 2 ? 'red' : '#9CCB4A', { n: 5 })),
  lvl(2, cyl(0.78, 0.08, 0.04, 0.08, 0.44, 0.08, TRUNK, { n: 5 }), sphere(0.78, 0.4, 0.04, 0.5, 0.42, 0.5, '#D8662E', { n: 7, sway: 0.4 }),
    sphere(0.66, 0.5, 0.24, 0.08, 0.08, 0.08, 'red', { n: 4 }), sphere(0.92, 0.62, 0.16, 0.08, 0.08, 0.08, 'red', { n: 4 })),
  lvl(3, torus(0.6, 0.1, -0.5, 0.82, 0.04, 0.82, 'light', { n: 10, e: 1 }), mirror(lamp(0.98, 0.08, 0.98, 0.46))),
);

D('scarecrow', 'Scarecrow', 'agriculture', 'Scares crows. Also scares some guests, mostly at dusk. The crows have stopped taking it seriously.',
  { cost: 50, unlock: 2, shape: 'circle', w: 0.6, appeal: 1.2 },
  cyl(0, 0, 0, 0.05, 0.62, 0.05, TRUNK, { n: 4 }),
  sphere(0, 0.19, 0, 0.26, 0.1, 0.18, '#E2B640', { n: 6 }),
  box(0, 0.24, 0, 0.24, 0.28, 0.14, '#4F75A8', { taper: 0.2 }),
  box(0, 0.44, 0, 0.48, 0.09, 0.09, '#4F75A8'),
  box(0.05, 0.3, 0.07, 0.08, 0.08, 0.01, '#E28E3C'),
  mirror(sphere(0.23, 0.44, 0, 0.08, 0.1, 0.08, '#E2B640', { n: 5 })),
  sphere(0, 0.52, 0, 0.19, 0.19, 0.18, '#E3C27E', { n: 7 }),
  cyl(0, 0.68, 0, 0.3, 0.02, 0.3, '#6B4A2A', { n: 8 }),
  cyl(0, 0.69, 0, 0.15, 0.14, 0.15, '#6B4A2A', { n: 7, taper: 0.2 }),
  sphere(0.19, 0.47, 0.01, 0.08, 0.08, 0.1, 'black', { n: 5 }),
  cone(0.19, 0.52, 0.06, 0.03, 0.05, 0.03, 'orange', { n: 4, r: [90, 0, 0] }),
);

// =============================================================================================== PETALIA
const BLOSSOM = '#F7B6CF', BLOSSOM2 = '#FFD9E6';
B('tea_house', 'Blossom Tea House', 'food', 'emoji_food_beverage',
  'Delicate tea, delicate cakes and a view of the blossom. Slurping is frowned upon, very politely.',
  { cost: 2600, upkeep: 62, unlock: 5, w: 2.4, d: 2.2, capacity: 12, visit: 16, price: 14, need: 'food', satisfy: 60, activity: 'eat', staff: 1, appeal: 1.5 },
  box(0, 0, 0, 2.34, 0.12, 2.14, 'wood'),
  box(-0.28, 0.12, -0.32, 1.46, 0.62, 1.06, 'primary'),
  // sliding paper doors
  box(-0.28, 0.14, 0.212, 1.2, 0.5, 0.02, 'glass', { e: 0.8 }),
  [-0.68, -0.28, 0.12].map(x => box(x, 0.14, 0.226, 0.04, 0.5, 0.02, 'wood')),
  box(-0.28, 0.4, 0.226, 1.2, 0.03, 0.02, 'wood'),
  // two-tier pagoda roof with upturned corners
  box(-0.28, 0.74, -0.32, 1.84, 0.34, 1.5, 'roof', { taper: 0.55 }),
  [[-1.12, 0.36], [0.56, 0.36], [-1.12, -1.0], [0.56, -1.0]].map(([x, z]) => cone(x, 0.7, z, 0.12, 0.18, 0.12, 'roof', { n: 4 })),
  box(-0.28, 1.06, -0.32, 0.72, 0.18, 0.56, 'primary'),
  box(-0.28, 1.22, -0.32, 1.04, 0.3, 0.84, 'roof', { taper: 0.62 }),
  cyl(-0.28, 1.5, -0.32, 0.06, 0.24, 0.06, 'accent', { n: 5 }), sphere(-0.28, 1.72, -0.32, 0.1, 0.1, 0.1, 'accent', { n: 5 }),
  // paper lanterns hanging from the eaves
  [-0.9, 0.34].map(x => sphere(x, 0.48, 0.32, 0.14, 0.18, 0.14, 'red', { n: 6, e: 1, anim: 'swing', ax: [1, 0, 0], sp: 0.4, amp: 6, pv: [x, 0.74, 0.32] })),
  // low table on the deck
  box(-0.6, 0.12, 0.72, 0.5, 0.1, 0.3, 'wood'),
  shift(-0.6, 0, 0, mirror(box(0.38, 0.12, 0.72, 0.16, 0.05, 0.16, 'secondary'))),
  cyl(-0.6, 0.22, 0.72, 0.08, 0.07, 0.08, 'white', { n: 6 }),
  // the blossom tree
  cyl(0.82, 0.12, 0.58, 0.12, 0.7, 0.12, TRUNK, { n: 5, r: [0, 0, 8] }),
  sphere(0.76, 0.66, 0.56, 0.76, 0.52, 0.7, BLOSSOM, { n: 8, sway: 0.4 }),
  sphere(0.94, 0.94, 0.62, 0.4, 0.32, 0.4, BLOSSOM2, { n: 6, sway: 0.5 }),
  sphere(0.6, 0.98, 0.5, 0.34, 0.28, 0.34, BLOSSOM2, { n: 6, sway: 0.5 }),
  lvl(2, cyl(0.2, 0.12, 0.86, 0.16, 0.08, 0.16, 'stone', { n: 4 }), cyl(0.2, 0.2, 0.86, 0.06, 0.22, 0.06, 'stone', { n: 4 }),
    box(0.2, 0.42, 0.86, 0.14, 0.1, 0.14, 'light', { e: 1 }), cone(0.2, 0.52, 0.86, 0.26, 0.12, 0.26, 'stone', { n: 4 })),
  lvl(3, [-1.08, 0.52].map(x => sphere(x, 0.48, -0.32, 0.12, 0.16, 0.12, 'red', { n: 6, e: 1 })), torus(-0.28, 0.76, -0.32, 1.8, 0.04, 1.42, 'light', { n: 12, e: 1 })),
);

const RIBBON = ['red', 'yellow', 'blue', 'pink', 'teal', 'purple'];
D('maypole', 'Maypole', 'celebration', 'Six ribbons, one pole and a dance nobody remembers the steps to. It goes round anyway.',
  { cost: 120, unlock: 3, shape: 'circle', w: 0.9, appeal: 2 },
  cyl(0, 0, 0, 0.56, 0.05, 0.56, '#8DC86A', { n: 10 }),
  cyl(0, 0.05, 0, 0.06, 1.22, 0.06, 'white', { n: 6 }),
  grp(1, [0, 1.2, 0], { anim: 'spin', sp: 24 },
    torus(0, 1.1, 0, 0.32, 0.06, 0.32, '#6CB85C', { n: 10 }),
    RIBBON.map((c, i) => {
      const b = i * 60, rad = b * Math.PI / 180;
      return box(0.4 * Math.cos(rad), 0.08, -0.4 * Math.sin(rad), 0.1, 1.12, 0.01, c, { r: [0, b, 19.4] });
    })),
  sphere(0, 1.25, 0, 0.12, 0.12, 0.12, 'accent', { n: 6 }),
  cone(0, 1.33, 0, 0.05, 0.12, 0.05, 'accent', { n: 4 }),
);

// =============================================================================================== CORALLINE REACH
const SHELL = '#F9D9D2', SHELL2 = '#F2A9B8', CORAL = '#FF7A6E', PEARL = '#FFF4F8';
B('clam_spa', 'Clamshell Spa', 'spa', 'spa',
  'Relax inside a giant clam. It has promised not to close. It is mostly telling the truth.',
  { cost: 3400, upkeep: 85, unlock: 5, shape: 'circle', w: 2.4, capacity: 10, visit: 20, price: 18, need: 'relax', satisfy: 72, activity: 'relax', staff: 1, appeal: 1.5 },
  cyl(0, 0, 0, 2.34, 0.08, 2.34, 'sand', { n: 16 }),
  // lower shell: a bowl of warm water
  cyl(0, 0.52, -0.2, 1.74, 0.44, 1.54, 'primary', { n: 14, taper: 0.45, r: [180, 0, 0] }),
  torus(0, 0.46, -0.2, 1.78, 0.1, 1.58, SHELL2, { n: 14 }),
  cyl(0, 0.5, -0.2, 1.56, 0.04, 1.36, 'water', { n: 14, e: 0.35 }),
  // upper shell, propped open
  dome(0, 1.15, -0.575, 1.72, 0.56, 1.5, 'primary', { n: 14, r: [-60, 0, 0] }),
  torus(0, 1.15, -0.575, 1.78, 0.1, 1.54, SHELL2, { n: 14, r: [-60, 0, 0] }),
  // the pearl
  sphere(0, 0.42, -0.52, 0.44, 0.42, 0.44, PEARL, { n: 10, e: 0.8, anim: 'pulse', sp: 0.4, amp: 0.05 }),
  // bubbles
  puff(-0.34, 0.54, -0.04, 0.1, 1, 0.5, 0.1, '#E6FBFF'), puff(0.3, 0.54, 0.06, 0.08, 2, 0.6, 0.12, '#E6FBFF'),
  // coral clumps and a deck
  [[-0.86, 0.42, 1], [0.88, 0.34, -1]].map(([x, z, s]) => [
    cyl(x, 0.08, z, 0.08, 0.4, 0.08, CORAL, { n: 5 }),
    cyl(x + 0.04 * s, 0.24, z, 0.06, 0.28, 0.06, CORAL, { n: 5, r: [0, 0, -30 * s] }),
    cyl(x - 0.04 * s, 0.2, z + 0.04, 0.06, 0.24, 0.06, '#FF9E7A', { n: 5, r: [24, 0, 26 * s] }),
  ]),
  box(0, 0.08, 0.78, 0.84, 0.08, 0.34, 'wood'),
  box(0, 0.16, 0.78, 0.6, 0.02, 0.2, 'secondary'),
  lvl(2, mirror(lamp(0.6, 0.08, 0.86, 0.46, 'glow'))),
  lvl(3, torus(0, 0.5, -0.2, 1.84, 0.05, 1.64, 'light', { n: 14, e: 1 })),
);

D('pearl_lamp', 'Pearl Lamp', 'lightbulb', 'An oyster on a coral stalk, holding up a glowing pearl. The oyster did not volunteer.',
  { cost: 40, unlock: 1, shape: 'circle', w: 0.4, appeal: 0.9 },
  sphere(0, 0, 0, 0.32, 0.12, 0.3, '#C47F72', { n: 6 }),
  cyl(0, 0.08, 0, 0.06, 0.56, 0.06, CORAL, { n: 5 }),
  cyl(0.02, 0.24, 0, 0.04, 0.2, 0.04, CORAL, { n: 4, r: [0, 0, -36] }),
  cyl(-0.02, 0.3, 0.02, 0.04, 0.16, 0.04, '#FF9E7A', { n: 4, r: [20, 0, 34] }),
  cyl(0, 0.76, 0, 0.3, 0.12, 0.26, '#EADCD4', { n: 8, taper: 0.5, r: [180, 0, 0] }),
  sphere(0, 0.68, 0.02, 0.16, 0.16, 0.16, PEARL, { n: 7, e: 1 }),
  dome(0, 0.82, -0.09, 0.3, 0.1, 0.24, '#EADCD4', { n: 8, r: [-58, 0, 0] }),
);

// =============================================================================================== SELENIA
B('observatory', 'Star Observatory', 'night', 'nightlight',
  'A telescope the size of a bus, pointed at the best night sky in the sector. Closed when cloudy, which is never.',
  { cost: 4200, upkeep: 100, unlock: 5, shape: 'circle', w: 2.6, capacity: 14, visit: 22, price: 18, need: 'fun', satisfy: 80, activity: 'watch', staff: 1, appeal: 1.5, night: true },
  cyl(0, 0, 0, 2.54, 0.1, 2.54, 'stone', { n: 18 }),
  cyl(0, 0.1, 0, 1.7, 0.9, 1.7, 'primary', { n: 16 }),
  torus(0, 0.96, 0, 1.76, 0.07, 1.76, 'trim', { n: 16 }),
  ring(6, 0.86, (x, z, a) => box(x, 0.56, z, 0.16, 0.22, 0.04, 'glass', { e: 0.85, r: [0, a, 0] }), 30),
  // the turning dome, its slit and the telescope
  grp(1, [0, 1.0, 0], { anim: 'spin', sp: 5 },
    dome(0, 1.0, 0, 1.8, 0.9, 1.8, 'metal', { n: 16 }),
    box(0, 1.03, 0.97, 0.34, 0.69, 0.1, 'dark', { r: [-22.5, 0, 0] }),
    box(0, 1.705, 0.665, 0.34, 0.69, 0.1, 'dark', { r: [-67.5, 0, 0] }),
    cyl(0, 1.32, 0.18, 0.3, 1.1, 0.3, 'white', { n: 8, r: [45, 0, 0] }),
    torus(0, 1.32, 0.18, 0.36, 0.06, 0.36, 'secondary', { n: 8, r: [45, 0, 0] }),
    cyl(0, 2.08, 0.96, 0.24, 0.03, 0.24, 'glass', { n: 8, e: 0.9, r: [45, 0, 0] })),
  // entrance with a star sign
  box(0, 0.1, 0.82, 0.5, 0.5, 0.24, 'secondary'),
  box(0, 0.1, 0.942, 0.26, 0.38, 0.02, 'glass', { e: 0.9 }),
  sphere(0, 0.66, 0.92, 0.16, 0.16, 0.06, 'accent', { n: 5, e: 1 }),
  // a little viewing telescope on a tripod
  [0, 120, 240].map(a => cyl(-0.84 + 0.08 * Math.sin(a * Math.PI / 180), 0.1, 0.64 + 0.08 * Math.cos(a * Math.PI / 180), 0.03, 0.34, 0.03, 'dark', { n: 4, r: [-12, a, 0] })),
  cyl(-0.84, 0.42, 0.64, 0.08, 0.32, 0.08, 'accent', { n: 6, r: [60, 30, 0] }),
  lvl(2, mirror(lamp(0.62, 0.1, 0.92, 0.5)), [[0.9, 0.5], [-0.3, -1.1], [0.7, -0.9]].map(([x, z]) => sphere(x, 0.1, z, 0.1, 0.1, 0.1, 'glow', { n: 4, e: 1 }))),
  lvl(3, torus(0, 1.02, 0, 1.92, 0.05, 1.92, 'light', { n: 16, e: 1 }), cyl(0.95, 0.1, -0.2, 0.05, 1.3, 0.05, 'metal', { n: 4 }),
    sphere(0.95, 1.4, -0.2, 0.16, 0.16, 0.16, 'glow', { n: 6, e: 1, anim: 'pulse', sp: 0.6, amp: 0.2 })),
);

const ROVER = '#DADDE3', TYRE = '#5A5E68';
D('moon_rover', 'Retired Rover', 'rocket', 'It drove four hundred miles looking for water. Now it sits here and gets its photo taken.',
  { cost: 200, unlock: 3, w: 0.9, d: 0.6, appeal: 2 },
  [-0.3, 0, 0.3].flatMap(x => [cyl(x, 0.09, 0.17, 0.18, 0.1, 0.18, TYRE, { n: 8, r: [90, 0, 0] }), cyl(x, 0.09, -0.27, 0.18, 0.1, 0.18, TYRE, { n: 8, r: [90, 0, 0] })]),
  box(0, 0.06, 0, 0.56, 0.08, 0.28, '#E0B040'),
  box(0, 0.12, 0, 0.66, 0.13, 0.32, ROVER),
  box(-0.08, 0.27, 0, 0.56, 0.02, 0.52, '#2D4C8F', { e: 0.15 }),
  cyl(0.26, 0.25, 0.04, 0.04, 0.26, 0.04, ROVER, { n: 4 }),
  box(0.26, 0.5, 0.04, 0.1, 0.08, 0.14, 'white'),
  dome(-0.24, 0.3, -0.02, 0.22, 0.08, 0.22, 'white', { n: 8, r: [0, 0, 30] }),
);

export default { buildings: list };
