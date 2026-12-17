// Selenia — local specialities. Grey regolith under a steel sky, an ink-dark sea, gold stardust that glows after
// sunset; moonflowers, silverbark and stardust crystals, and the whole galaxy overhead.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('selenia');
const REG = '#A2A2A8', REG2 = '#8F8E97', DUST = '#D6D3CB', ROCK = '#6E6C78', INK = '#1C2240';
const GOLD = '#F2CF6E', GOLD2 = '#E0B24E', GOLD3 = '#FFE9A8', SILVER = '#E4E6EC', MOON = '#F4F5FA';
const rad = a => a * Math.PI / 180;

/** A small cluster of glowing stardust crystals. */
const stardust = (x, z, s = 1, yaw = 0) => [
  pyr(x, -0.02, z, 0.16 * s, 0.42 * s, 0.16 * s, GOLD, { e: 0.9, r: [0, 15 + yaw, 6] }),
  pyr(x + 0.11 * s, -0.02, z + 0.05 * s, 0.12 * s, 0.26 * s, 0.12 * s, GOLD3, { e: 0.9, r: [0, 45 + yaw, -20] }),
];

// =============================================================================================== FACILITIES
// Star Observatory: a white dome (turning slowly) with an open slit and a big telescope, star charts out front
// and a glowing gold ring orbiting the whole thing.
{
  const cz = -0.1, cy = 0.98, R = 1.02, H = 1.05;
  /** A point on the dome's front meridian at elevation a (degrees), pushed out by o. */
  const on = (a, o = 0) => [0, cy + (H + o) * Math.sin(rad(a)), cz + (R + o) * Math.cos(rad(a))];
  const t0 = [0, 1.3, -0.25], dir = [0, 1.0, 0.85];
  const at = t => [t0[0] + dir[0] * t, t0[1] + dir[1] * t, t0[2] + dir[2] * t];
  F('selenia_observatory', 'Star Observatory', 'landmark', 'travel_explore',
    'A white dome, a very large telescope and a galaxy that fills the whole sky. Astronomers weep openly; everyone else queues for the eyepiece.',
    { cost: 36000, upkeep: 820, unlock: 16, shape: 'circle', w: 3.4, capacity: 50, visit: 16, price: 24, need: 'fun', satisfy: 95, activity: 'watch', staff: 2, appeal: 8 },
    cyl(0, 0, 0, 3.3, 0.08, 3.3, 'stone', { n: 18 }),
    cyl(0, 0.08, cz, 2.0, 0.85, 2.0, 'primary', { n: 12 }),
    cyl(0, 0.88, cz, 2.12, 0.1, 2.12, 'secondary', { n: 12 }),
    ring(4, 1.0, (x, z, a) => box(x, 0.42, cz + z, 0.22, 0.28, 0.05, 'glass', { e: 0.85, r: [0, a, 0] }), 50),
    door(0, 0.08, 0.89, 0.36, 0.5, 'accent'),
    // the dome, its slit and the telescope turn together
    grp(1, [0, cy, cz], { anim: 'spin', sp: 5 },
      dome(0, cy, cz, 2.04, H * 2 * 0.5, 2.04, '#EEF0F5', { n: 12 }),
      [[6, 46], [46, 86], [86, 118]].map(([a, b]) => beam('box', on(a, 0.07), on(b, 0.07), 0.36, 0.06, INK)),
      beam('cyl', t0, at(1.35), 0.36, 0.36, 'metal', { n: 8 }),
      beam('cyl', at(1.0), at(1.12), 0.42, 0.42, GOLD, { n: 8, e: 0.5 }),
      beam('cyl', at(1.33), at(1.45), 0.44, 0.44, INK, { n: 8 }),
      sphere(0, cy + H - 0.04, cz - 0.45, 0.16, 0.16, 0.16, GOLD, { n: 5, e: 1 })),
    // the gold ring in orbit
    torus(0, 1.3, 0, 2.9, 0.09, 2.9, GOLD, { n: 18, e: 1, r: [16, 0, 6], anim: 'spin', sp: -14, pv: [0, 1.3, 0] }),
    // star charts on stands
    mirror(box(0.94, 0.08, 0.98, 0.58, 0.5, 0.04, 'trim', { r: [-14, -28, 0] }), box(0.95, 0.12, 1.01, 0.48, 0.4, 0.05, INK, { r: [-14, -28, 0], e: 0.2 }),
      pyr(0.93, 0.28, 1.04, 0.08, 0.08, 0.02, GOLD3, { r: [90, -28, 45], e: 1 }), pyr(1.04, 0.36, 0.99, 0.06, 0.06, 0.02, GOLD3, { r: [90, -28, 45], e: 1 })),
    // coin telescopes for the queue
    mirror(cyl(0.45, 0.08, 1.35, 0.06, 0.34, 0.06, 'metal', { n: 4 }), beam('cyl', [0.45, 0.4, 1.28], [0.45, 0.6, 1.48], 0.1, 0.1, 'accent', { n: 6 })),
    // stardust round the plaza
    stardust(-1.2, -0.75, 1, 0), stardust(1.25, -0.65, 0.9, 30),
    lvl(2, stardust(0.0, -1.38, 0.9, 60), box(0, 0.72, 0.93, 0.8, 0.14, 0.05, 'accent', { e: 0.9 })),
    lvl(3, torus(0, 1.6, 0, 2.5, 0.06, 2.5, SILVER, { n: 16, e: 0.8, r: [-22, 0, -10], anim: 'spin', sp: 22, pv: [0, 1.6, 0] }),
      torus(0, 0.06, 0, 3.2, 0.06, 3.2, 'light', { n: 18, e: 1 })),
  );
}

// Crater Pool: silvery water inside a crater rim, a moon-dust beach at the back, glowing stardust stones and a
// ringed-planet float.
F('selenia_crater_pool', 'Crater Pool', 'pool', 'pool',
  'Something enormous landed here a billion years ago. We added water, a beach of moon dust and a strict no-bombing rule.',
  { cost: 62000, upkeep: 1450, unlock: 17, shape: 'circle', w: 4.4, capacity: 52, visit: 22, price: 52, need: 'relax', satisfy: 100, activity: 'swim', show: true, outdoor: true, staff: 4, appeal: 5.5, stand: [0, 0.28, 0.78, 0.72] },
  cyl(0, 0, 0, 4.3, 0.06, 4.3, REG2, { n: 18 }),
  cyl(0, 0.02, 0, 3.5, 0.1, 3.5, DUST, { n: 16, taper: 0.1 }),
  torus(0, 0, 0, 4.2, 0.46, 4.2, '#B4B2BA', { n: 16 }),
  cyl(0, 0.05, 0.28, 2.5, 0.09, 2.5, '#BFCBEA', { n: 16, e: 0.35 }),
  // lumps on the rim
  [[40, 0.5], [140, 0.44], [215, 0.52], [320, 0.42]].map(([a, s]) => sphere(1.88 * Math.sin(rad(a)), 0.12, 1.88 * Math.cos(rad(a)), s, s * 0.7, s * 0.9, '#9E9CA6', { n: 5, r: [0, a, 0] })),
  // glowing stardust stones on the rim
  [[95, 0], [180, 40], [265, 80]].map(([a, y]) => stardust(1.82 * Math.sin(rad(a)), 1.82 * Math.cos(rad(a)), 1.1, y).map(p => ({ ...p, p: [p.p[0], p.p[1] + 0.32, p.p[2]] }))),
  // a tall stardust spire on the back rim
  pyr(-1.3, 0.1, -1.3, 0.34, 1.15, 0.34, GOLD, { e: 0.9, r: [6, 20, -8] }), pyr(-1.02, 0.12, -1.42, 0.22, 0.6, 0.22, GOLD3, { e: 0.9, r: [-10, 50, 18] }),
  // steps over the rim at the front
  box(0, 0, 1.98, 0.6, 0.26, 0.3, 'trim'), box(0, 0, 1.75, 0.6, 0.48, 0.28, 'trim'),
  // loungers on the moon-dust beach
  lounger(-0.5, 0.12, -1.25, 'white', 0), lounger(0.5, 0.12, -1.25, 'white', 0),
  // a ringed-planet float
  grp(1, [-0.55, 0.12, 0.45], { anim: 'bob', sp: 0.4, amp: 0.03 },
    sphere(-0.55, 0.06, 0.45, 0.34, 0.34, 0.34, 'accent', { n: 7 }), torus(-0.55, 0.2, 0.45, 0.6, 0.05, 0.6, GOLD3, { n: 10, r: [18, 0, 10] })),
  lvl(2, parasol(0, 0.12, -1.3, 'roof', 0.62, 0.66), lounger(-1.05, 0.12, -0.85, 'white', -40)),
  lvl(3, torus(0, 0.11, 0.28, 2.6, 0.06, 2.6, 'light', { n: 16, e: 1 }),
    sphere(0.6, 0.55, 0.9, 0.16, 0.16, 0.16, GOLD3, { n: 5, e: 1, anim: 'bob', sp: 0.3, amp: 0.08 }),
    sphere(0.75, 0.75, -0.3, 0.14, 0.14, 0.14, GOLD3, { n: 5, e: 1, anim: 'bob', sp: 0.25, amp: 0.1 })),
);

// Lunar Lander Lodge: three retired landers on splayed legs, gold-foil descent stages, white cabins with lit
// hatches, linked by tube walkways.
{
  const FOIL = '#E3B341';
  /** A lander pod of scale s at (x, z): four splayed legs, a gold-foil body, a cabin, a lit hatch and window. */
  const pod = (x, z, s, pads) => {
    const y0 = 0.55 * s, bw = 1.15 * s, bh = 0.46 * s, cw = 0.9 * s, ch = 0.62 * s;
    return [
      [45, 135, 225, 315].map(a => {
        const sx = Math.sin(rad(a)), sz = Math.cos(rad(a));
        return beam('cyl', [x + sx * 0.82 * s, 0.02, z + sz * 0.82 * s], [x + sx * 0.38 * s, y0 + bh * 0.6, z + sz * 0.38 * s], 0.08 * s, 0.08 * s, 'metal', { n: 4 });
      }),
      pads ? [45, 135, 225, 315].map(a => cyl(x + Math.sin(rad(a)) * 0.84 * s, 0, z + Math.cos(rad(a)) * 0.84 * s, 0.26 * s, 0.05, 0.26 * s, 'metal', { n: 6 })) : [],
      cyl(x, y0, z, bw, bh, bw, FOIL, { n: 8, r: [0, 22.5, 0] }),
      cyl(x, y0 + bh, z, cw, ch, cw, 'primary', { n: 6, taper: 0.18 }),
      box(x, y0 + bh + ch * 0.25, z + cw * 0.41, 0.26 * s, 0.26 * s, 0.05, 'glass', { e: 0.9 }),
      box(x, y0 + 0.08 * s, z + bw * 0.47, 0.3 * s, 0.3 * s, 0.05, 'roof', { e: 0.6 }),
    ];
  };
  F('selenia_lander_lodge', 'Lunar Lander Lodge', 'stay', 'rocket_launch',
    'Retired moon landers turned into suites, gold foil and all. Check-out is at eleven. Lift-off is strictly not included.',
    { cost: 120000, upkeep: 2700, unlock: 18, w: 4.4, d: 3.6, capacity: 80, price: 580, need: 'rest', satisfy: 100, activity: 'sleep', staff: 6, appeal: 6 },
    box(0, 0, 0, 4.3, 0.06, 3.5, 'stone'),
    pod(0, -0.45, 1.3, true),
    pod(-1.45, 0.6, 0.85, false), pod(1.45, 0.6, 0.85, false),
    // tube walkways from the big lander to the small ones
    mirror(beam('cyl', [0.55, 0.95, -0.2], [1.2, 0.62, 0.45], 0.26, 0.26, 'secondary', { n: 6, e: 0.3 })),
    // boarding ramp up to the big lander
    beam('box', [0, 0.06, 0.85], [0, 0.72, 0.2], 0.42, 0.05, 'metal'),
    // dish on the big lander
    cyl(0.25, 2.11, -0.45, 0.05, 0.3, 0.05, 'metal', { n: 4 }), dome(0.25, 2.48, -0.45, 0.4, 0.12, 0.4, MOON, { n: 8, r: [200, 0, 20] }),
    stardust(-1.8, -1.35, 1, 0), stardust(1.85, -1.3, 0.9, 40),
    lvl(2, box(0, 0.06, 1.3, 1.2, 0.02, 0.5, GOLD2, { e: 0.4 }), cyl(-1.85, 0.06, 1.45, 0.04, 0.9, 0.04, 'metal', { n: 4 }),
      box(-1.69, 0.72, 1.45, 0.28, 0.18, 0.02, 'accent')),
    lvl(3, [[-2.0, 1.6], [2.0, 1.6], [-2.0, -1.6], [2.0, -1.6]].map(([x, z]) => sphere(x, 0.06, z, 0.14, 0.14, 0.14, 'light', { n: 4, e: 1, anim: 'pulse', sp: 1, amp: 0.3 }))),
  );
}

// Moon Bounce: trampolines round a glowing moon on a pillar, under a cage of ribs with a glass ring; balls float
// about in the low gravity.
F('selenia_moon_bounce', 'Moon Bounce', 'future', 'sports_volleyball',
  'Trampolines in one-sixth gravity. Guests go up a long way and come down eventually. The record is four minutes and one shoe.',
  { cost: 70000, upkeep: 1600, unlock: 19, shape: 'circle', w: 3.6, capacity: 40, visit: 18, price: 80, need: 'fun', satisfy: 100, activity: 'dance', show: true, staff: 3, appeal: 4, stand: [0.55, 1.4] },
  cyl(0, 0, 0, 3.5, 0.05, 3.5, 'secondary', { n: 18 }),
  cyl(0, 0.03, 0, 3.2, 0.03, 3.2, 'primary', { n: 18 }),
  ring(6, 1.05, (x, z) => [cyl(x, 0.03, z, 0.76, 0.03, 0.76, 'accent', { n: 8, e: 0.85 }), cyl(x, 0.04, z, 0.6, 0.035, 0.6, INK, { n: 8 })], 30),
  torus(0, 0.02, 0, 3.44, 0.22, 3.44, 'glass', { n: 14, e: 0.4 }),
  // the moon on its pillar
  cyl(0, 0.05, 0, 0.4, 1.9, 0.4, 'trim', { n: 8, taper: 0.35 }),
  sphere(0, 1.85, 0, 0.8, 0.8, 0.8, '#E4E4EA', { n: 10, e: 0.4 }),
  dome(0.2, 2.25, 0.3, 0.22, 0.05, 0.22, '#BDBCC6', { n: 6, r: [-45, 0, -25] }), dome(-0.24, 2.05, 0.28, 0.16, 0.04, 0.16, '#BDBCC6', { n: 6, r: [-55, 0, 35] }),
  // ribs of the dome frame and the glass ring
  ring(4, 1, (x, z, a) => {
    const P = (r, y) => [r * Math.sin(rad(a)), y, r * Math.cos(rad(a))];
    return [beam('cyl', P(1.62, 0.02), P(1.42, 1.3), 0.08, 0.08, 'metal', { n: 4 }), beam('cyl', P(1.43, 1.26), P(0.42, 2.5), 0.08, 0.08, 'metal', { n: 4 })];
  }, 45),
  torus(0, 1.2, 0, 2.94, 0.12, 2.94, 'glass', { n: 14, e: 0.6 }),
  // floating balls in low gravity
  [[0.95, 0.6, 0.9, 'pink', 0.3], [-1.0, 0.95, -0.5, 'teal', 0.22], [0.25, 1.35, -1.05, 'yellow', 0.27]]
    .map(([x, y, z, c, sp]) => sphere(x, y, z, 0.26, 0.26, 0.26, c, { n: 6, e: 0.3, anim: 'bob', sp, amp: 0.3 })),
  // airlock gate
  mirror(cyl(0.42, 0.05, 1.6, 0.1, 0.8, 0.1, 'trim', { n: 6 })), box(0, 0.85, 1.6, 0.96, 0.14, 0.1, 'accent', { e: 0.9 }),
  lvl(2, torus(0, 0.06, 0, 3.52, 0.05, 3.52, 'light', { n: 18, e: 1 }),
    sphere(-0.5, 1.6, 0.85, 0.22, 0.22, 0.22, 'purple', { n: 6, e: 0.3, anim: 'bob', sp: 0.26, amp: 0.35 })),
  lvl(3, torus(0, 2.0, 0, 1.6, 0.06, 1.6, GOLD, { n: 12, e: 1, r: [20, 0, 0], anim: 'spin', sp: 30, pv: [0, 2.25, 0] }),
    stardust(0, -1.55, 0.8, 0)),
);

// =============================================================================================== DECORATIONS
/** A moonflower: a stem from (x, z) leaning toward yaw, ending in a wide, shallow white trumpet with a gold heart. */
const moonflower = (x, z, h, lean, yaw, s) => {
  const ux = Math.sin(rad(lean)) * Math.sin(rad(yaw)), uy = Math.cos(rad(lean)), uz = Math.sin(rad(lean)) * Math.cos(rad(yaw));
  const tip = [x + ux * h, 0.03 + uy * h, z + uz * h], face = [tip[0] + ux * s * 0.36, tip[1] + uy * s * 0.36, tip[2] + uz * s * 0.36];
  return [beam('cyl', [x, 0.03, z], tip, 0.045, 0.045, '#76839A', { n: 4, sway: 0.4 }),
    beam('cone', face, tip, s, s, MOON, { n: 5, e: 0.65, sway: 0.5 }),
    sphere(face[0], face[1] - 0.04, face[2], 0.1, 0.07, 0.1, '#FFD66B', { n: 4, e: 1, sway: 0.5 })];
};
D('selenia_moonflowers', 'Moonflower Bed', 'nature', 'local_florist',
  'White trumpets that open at dusk and glow all night. They close again at sunrise, which on Selenia can take a fortnight.',
  { cost: 220, unlock: 16, shape: 'circle', w: 0.8, appeal: 2.8 },
  moonflower(0.0, -0.04, 0.42, 12, 200, 0.36), moonflower(0.04, -0.02, 0.32, 20, 100, 0.32), moonflower(-0.06, 0.08, 0.2, 30, 340, 0.32),
  // pointed silver-green leaves round the base
  [[40, '#9AA8B6'], [160, '#B2BECB'], [275, '#9AA8B6']].map(([a, c]) =>
    box(0, 0.03, 0, 0.2, 0.36, 0.03, c, { taper: 0.8, r: [74, a, 0], sway: 0.4 })),
);

D('selenia_moon_rabbit', 'Moon Rabbit', 'deco', 'cruelty_free',
  'The rabbit in the moon, pounding the elixir of life in a golden bowl. It has been at it for three thousand years and says it is nearly done.',
  { cost: 900, unlock: 16, shape: 'circle', w: 0.9, appeal: 4.5 },
  cyl(0, 0, 0, 0.84, 0.1, 0.84, REG2, { n: 8 }),
  sphere(0, 0.1, 0, 0.28, 0.12, 0.34, MOON, { n: 5 }),
  sphere(0, 0.12, -0.1, 0.36, 0.48, 0.32, MOON, { n: 7 }),
  sphere(0, 0.52, -0.06, 0.28, 0.26, 0.26, MOON, { n: 7 }),
  mirror(sphere(0.06, 0.7, -0.1, 0.09, 0.36, 0.05, MOON, { n: 5, r: [-8, 0, -12] })),
  sphere(0, 0.62, 0.06, 0.05, 0.04, 0.04, '#F2A7B8', { n: 4 }),
  cyl(0, 0.32, 0.22, 0.3, 0.22, 0.3, ROCK, { n: 8, taper: 0.3, r: [180, 0, 0] }),
  cyl(0, 0.29, 0.22, 0.24, 0.03, 0.24, GOLD, { n: 8, e: 1 }),
  grp(1, [0, 0.42, -0.02], { anim: 'swing', ax: [1, 0, 0], sp: 0.8, amp: 12 },
    sphere(0, 0.36, 0.04, 0.26, 0.1, 0.18, MOON, { n: 5 }),
    beam('cyl', [0, 0.3, 0.2], [0, 0.62, 0.1], 0.06, 0.06, GOLD2, { n: 5 })),
);

D('selenia_silverbark', 'Silverbark Tree', 'nature', 'park',
  'Bark like polished cutlery and leaves that shimmer in starlight. Woodpeckers try it exactly once.',
  { cost: 650, unlock: 17, shape: 'circle', w: 1.1, appeal: 4 },
  cyl(0, 0, 0, 0.2, 0.12, 0.2, '#C9CCD6', { n: 6, taper: 0.4 }),
  beam('cyl', [0, 0, 0], [0.03, 1.25, 0], 0.17, 0.17, SILVER, { n: 6, taper: 0.55 }),
  beam('cyl', [0.02, 0.34, 0], [-0.24, 0.66, 0.08], 0.08, 0.08, SILVER, { n: 5, taper: 0.4 }),
  beam('cyl', [0.03, 0.6, 0], [0.24, 0.92, -0.06], 0.07, 0.07, SILVER, { n: 5, taper: 0.4 }),
  // cloud-pruned pads of silver leaves
  sphere(-0.24, 0.58, 0.08, 0.6, 0.34, 0.56, '#C8CEDC', { n: 7, sway: 0.4, e: 0.12 }),
  sphere(0.24, 0.84, -0.06, 0.58, 0.34, 0.54, '#D7DCE7', { n: 7, sway: 0.5, e: 0.12 }),
  sphere(0.02, 1.14, 0.0, 0.7, 0.4, 0.64, '#ECEFF6', { n: 7, sway: 0.6, e: 0.12 }),
  [[-0.42, 0.75, 0.24], [0.42, 1.0, 0.12], [-0.16, 1.4, 0.18], [0.12, 0.72, 0.28]].map(([x, y, z], i) =>
    sphere(x, y, z, 0.08, 0.08, 0.08, i % 2 ? GOLD3 : '#FFD66B', { n: 4, e: 1, sway: 0.5, anim: 'pulse', sp: 0.6 + i * 0.15, amp: 0.3 })),
  dome(0, -0.02, 0, 0.6, 0.06, 0.6, '#B8B5AE', { n: 7 }),
);

D('selenia_stardust_obelisk', 'Stardust Obelisk', 'deco', 'diamond',
  'A dark obelisk with a golden crystal hovering above it, humming in a key nobody can name. Scientists are baffled. Guests just like the glow.',
  { cost: 5500, unlock: 18, shape: 'circle', w: 1.0, appeal: 8 },
  box(0, 0, 0, 0.62, 0.1, 0.62, '#55545E'),
  box(0, 0.1, 0, 0.46, 0.1, 0.46, '#3A3B48'),
  box(0, 0.2, 0, 0.26, 1.2, 0.26, '#262838', { taper: 0.3 }),
  pyr(0, 1.4, 0, 0.182, 0.16, 0.182, GOLD2, { e: 0.6 }),
  [0.5, 0.8, 1.08].map((y, i) => box(0, y, 0.124 - i * 0.008, 0.07, 0.07, 0.02, GOLD, { e: 1, r: [0, 0, 45] })),
  grp(1, [0, 1.9, 0], { anim: 'bob', sp: 0.4, amp: 0.07 },
    pyr(0, 1.9, 0, 0.26, 0.24, 0.26, GOLD, { e: 1, r: [0, 45, 0] }), pyr(0, 1.9, 0, 0.26, 0.22, 0.26, GOLD3, { e: 1, r: [180, 45, 0] })),
  torus(0, 1.86, 0, 0.6, 0.04, 0.6, GOLD3, { n: 10, e: 0.8, r: [18, 0, 0], anim: 'spin', sp: 30, pv: [0, 1.9, 0] }),
  pyr(0.3, 0.0, 0.22, 0.12, 0.3, 0.12, GOLD, { e: 0.9, r: [0, 20, -12] }),
);

export default list;
