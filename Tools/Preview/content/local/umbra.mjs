// Umbra Atoll — local specialities. A permanent violet sunset over an electric-blue sea: teal and purple land,
// twisting duskwood, glow reeds and glowcaps. Everything glows; dark bodies, bright hearts.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('umbra');
const DUSK = '#4A3F63', DUSK2 = '#3A3150', PAVE = '#5E5385', REED = '#3E7F8C', STEM = '#E9DDF7';
const ROCK = '#7A7499', ROCK2 = '#625C82', SAND = '#DCCBE6', MOSS = '#3E8F86';
const VIOLET = '#8D6BE0', LILAC = '#C59BFF', CYAN = '#7DF9FF', MINT = '#9BFFD0', PINK = '#FF8FD0', ELEC = '#2FA8FF';
const AMBER = '#FFC46B', FIREFLY = '#E6FF7A', SUNSET = '#FF7A6B', SUNCORE = '#FFD27A', DEEP = '#2A2F86';
const rad = a => a * Math.PI / 180;
/** An ellipsoid centred at (cx, cy, cz), tipped by rz degrees about Z (parts pivot on their base, so offset it). */
const ell = (cx, cy, cz, w, h, d, c, rz, o) =>
  sphere(cx + h / 2 * Math.sin(rad(rz)), cy - h / 2 * Math.cos(rad(rz)), cz, w, h, d, c, { ...o, r: [0, 0, rz] });
/** A clump of glow reeds: two stems leaning apart, each with a glowing seed head. */
const reeds = (x, z, h = 0.6, s = 1) => [
  cyl(x - 0.05 * s, 0, z, 0.05 * s, h, 0.05 * s, REED, { n: 4, r: [0, 0, 8], sway: 0.6 }),
  cyl(x + 0.05 * s, 0, z + 0.04 * s, 0.05 * s, h * 0.78, 0.05 * s, REED, { n: 4, r: [0, 0, -7], sway: 0.6 }),
  sphere(x - 0.05 * s - h * Math.sin(rad(8)), h * 0.97 - 0.04, z, 0.11 * s, 0.17 * s, 0.11 * s, CYAN, { n: 4, e: 1, sway: 0.7 }),
  sphere(x + 0.05 * s + h * 0.78 * Math.sin(rad(7)), h * 0.76 - 0.04, z + 0.04 * s, 0.1 * s, 0.15 * s, 0.1 * s, MINT, { n: 4, e: 1, sway: 0.7 }),
];
/** A glowcap: pale stem, glowing cap and a bright gill ring underneath. */
const glowcap = (x, y, z, h, w, c, rim = CYAN, n = 7) => [
  cyl(x, y, z, w * 0.24, h, w * 0.24, STEM, { n: 5, taper: 0.3 }),
  dome(x, y + h - w * 0.06, z, w, w * 0.46, w, c, { n, e: 0.7 }),
  cyl(x, y + h - w * 0.08, z, w * 0.84, 0.03, w * 0.84, rim, { n, e: 1 }),
];

// ------------------------------------------------------------------------------------------- facilities

F('umbra_lagoon', 'Bioluminescent Lagoon', 'pool', 'waves',
  'A warm lagoon full of plankton that light up when you splash. Guests splash a great deal. The plankton have stopped asking them to calm down.',
  { cost: 72000, upkeep: 1650, unlock: 18, shape: 'circle', w: 4.4, capacity: 56, visit: 24, price: 56, need: 'relax', satisfy: 100, activity: 'swim', show: true, outdoor: true, staff: 4, appeal: 6, stand: [0.55, 1.2] },
  cyl(0, 0, 0, 4.34, 0.05, 4.34, SAND, { n: 16 }),
  cyl(0, 0, -0.05, 3.36, 0.12, 3.26, ELEC, { n: 14, e: 0.7 }),
  cyl(0.05, 0.003, 0.05, 2.5, 0.12, 2.34, '#56CCFF', { n: 14, e: 0.8 }),
  cyl(0.12, 0.006, 0.12, 1.4, 0.12, 1.26, CYAN, { n: 12, e: 0.9, anim: 'pulse', sp: 0.2, amp: 0.08 }),
  torus(0, 0, -0.05, 3.66, 0.26, 3.56, ROCK, { n: 14 }),
  // the crystal grotto at the back with its glowing falls
  sphere(-0.7, -0.07, -1.45, 1.1, 1.2, 0.85, ROCK2, { n: 6 }),
  sphere(0.25, -0.07, -1.55, 0.9, 0.85, 0.7, ROCK, { n: 6 }),
  pyr(-0.85, 0.95, -1.5, 0.26, 0.62, 0.26, LILAC, { e: 0.9, r: [0, 25, 8] }),
  pyr(0.32, 0.72, -1.55, 0.22, 0.46, 0.22, CYAN, { e: 0.9, r: [0, 10, -12] }),
  box(-0.22, 0.08, -1.22, 0.3, 0.82, 0.06, CYAN, { e: 1, r: [-12, 0, 0] }),
  sphere(-0.22, 0.04, -1.04, 0.46, 0.16, 0.3, '#DDF0FF', { n: 6, e: 0.9, anim: 'pulse', sp: 0.9, amp: 0.15 }),
  sphere(1.62, -0.07, -0.7, 0.55, 0.42, 0.5, ROCK2, { n: 5 }),
  // a duskwood leaning over the water
  beam('cyl', [-1.6, 0.02, -0.55], [-1.42, 0.62, -0.5], 0.22, 0.22, DUSK, { n: 5, taper: 0.2 }),
  beam('cyl', [-1.42, 0.58, -0.5], [-1.2, 1.05, -0.42], 0.16, 0.16, DUSK, { n: 5, taper: 0.3 }),
  sphere(-1.28, 0.86, -0.46, 0.86, 0.48, 0.74, VIOLET, { n: 7, e: 0.5, sway: 0.4 }),
  sphere(-1.18, 1.16, -0.42, 0.5, 0.34, 0.48, LILAC, { n: 6, e: 0.6, sway: 0.5 }),
  // glow reeds and glowcaps round the rim
  reeds(1.85, 0.3, 0.75, 1), reeds(-1.35, 1.3, 0.62, 0.9),
  glowcap(1.15, 0, -1.4, 0.4, 0.44, VIOLET), glowcap(1.5, 0, -1.12, 0.24, 0.28, PINK, MINT, 6),
  // floating jellies
  dome(-0.55, 0.1, 0.45, 0.36, 0.17, 0.36, PINK, { n: 7, e: 1, anim: 'bob', sp: 0.4, amp: 0.025 }),
  dome(0.75, 0.1, -0.4, 0.3, 0.14, 0.3, LILAC, { n: 7, e: 1, anim: 'bob', sp: 0.5, amp: 0.025 }),
  // sun deck and steps
  box(0.88, 0.02, 1.32, 1.0, 0.06, 0.5, 'primary', { r: [0, -30, 0] }),
  lounger(0.68, 0.08, 1.44, 'accent', -30), lounger(1.08, 0.08, 1.21, 'accent', -30),
  box(-0.2, 0.02, 1.78, 0.7, 0.12, 0.26, 'trim'),
  lvl(2, parasol(1.48, 0.05, 1.12, 'roof', 0.6, 0.62), lamp(0.42, 0.05, 1.86, 0.5, LILAC)),
  lvl(3, lamp(-0.42, 0.05, 1.86, 0.5, LILAC), cyl(0.1, 0.1, 0.1, 0.12, 0.5, 0.12, STEM, { n: 5 }),
    dome(0.1, 0.56, 0.1, 0.66, 0.32, 0.66, PINK, { n: 8, e: 1, anim: 'pulse', sp: 0.5, amp: 0.06 })),
);

{
  const DECK = 0.22;
  // (x, z, size, deck height)
  const pods = [[-1.35, -0.8, 1.15, 0.42], [1.35, -0.8, 1.15, 0.42], [-1.55, 0.7, 0.92, 0.34], [1.55, 0.7, 0.92, 0.34]];
  // A teardrop pod on three splayed stilts: it glows softly all over, brightly round its window band.
  const pod = ([x, z, s, y], i) => [
    [30, 150, 270].map(a => beam('cyl', [x + 0.44 * s * Math.sin(rad(a)), -0.35, z + 0.44 * s * Math.cos(rad(a))],
      [x + 0.2 * s * Math.sin(rad(a)), y + 0.12, z + 0.2 * s * Math.cos(rad(a))], 0.08, 0.08, 'wood', { n: 4 })),
    sphere(x, y, z, 0.88 * s, 1.0 * s, 0.88 * s, 'primary', { n: 8, e: 0.5 }),
    cone(x, y + 0.85 * s, z, 0.6 * s, 0.32 * s, 0.6 * s, 'roof', { n: 8, e: 0.3 }),
    cyl(x, y + 0.4 * s, z, 0.92 * s, 0.13 * s, 0.92 * s, [CYAN, LILAC, MINT, PINK][i], { n: 8, e: 1 }),
    sphere(x, y + 1.14 * s, z, 0.15 * s, 0.17 * s, 0.15 * s, AMBER, { n: 5, e: 1, anim: 'bob', sp: 0.3 + i * 0.05, amp: 0.03 }),
    torus(x, 0.08, z, 1.3 * s, 0.06, 1.3 * s, CYAN, { n: 10, e: 1, anim: 'pulse', sp: 0.25 + i * 0.04, amp: 0.08 }),
  ];
  F('umbra_glowpod_villas', 'Glowpod Villas', 'stay', 'houseboat',
    'Seed-shaped villas on stilts over a sea that glows. The pods hum softly at night, which guests find soothing and the fish find frankly unnecessary.',
    { cost: 130000, upkeep: 2900, unlock: 18, w: 4.4, d: 3.4, capacity: 90, price: 600, need: 'rest', satisfy: 100, activity: 'sleep', water: true, staff: 7, appeal: 7 },
    box(0, 0.06, 0, 4.36, 0.04, 3.36, ELEC, { e: 0.45 }),
    box(0, 0.1, 0.75, 0.42, DECK - 0.1, 1.9, 'secondary'),
    box(0, 0.1, -0.02, 3.2, DECK - 0.1, 0.38, 'secondary'),
    pods.map(pod),
    mirror(lamp(0.28, DECK, 1.5, 0.55, LILAC)),
    lvl(2, cyl(0, -0.35, -1.08, 0.14, 0.85, 0.14, 'wood', { n: 5 }),
      sphere(0, 0.46, -1.08, 0.64, 0.72, 0.64, 'roof', { n: 8, e: 0.3 }), cone(0, 1.06, -1.08, 0.44, 0.24, 0.44, 'primary', { n: 8, e: 0.3 }),
      cyl(0, 0.74, -1.08, 0.68, 0.09, 0.68, AMBER, { n: 8, e: 1 })),
    lvl(3, dome(-0.6, 0.08, 0.85, 0.34, 0.2, 0.34, PINK, { n: 7, e: 1, anim: 'bob', sp: 0.3, amp: 0.03 }),
      dome(0.7, 0.08, 0.55, 0.28, 0.17, 0.28, LILAC, { n: 7, e: 1, anim: 'bob', sp: 0.35, amp: 0.03 })),
  );
}

{
  // A stall, built facing +Z then turned ry degrees about its own centre (x, z).
  const stall = (x, z, ry, awn, goods) => {
    const at = (lx, lz) => [x + lx * Math.cos(rad(ry)) + lz * Math.sin(rad(ry)), z - lx * Math.sin(rad(ry)) + lz * Math.cos(rad(ry))];
    const [bx, bz] = at(0, -0.2), [cx, cz] = at(0, 0.08), [ax, az] = at(0, 0.0), [gx, gz] = at(0, 0.1);
    return [
      box(bx, 0.04, bz, 0.9, 0.86, 0.1, 'primary', { r: [0, ry, 0] }),
      box(cx, 0.04, cz, 0.86, 0.34, 0.34, 'wood', { r: [0, ry, 0] }),
      box(ax, 0.84, az, 0.98, 0.05, 0.62, awn, { r: [16, ry, 0], e: 0.3 }),
      dome(gx, 0.38, gz, 0.62, 0.16, 0.24, goods, { n: 6, e: 0.9, r: [0, ry, 0] }),
    ];
  };
  const TOP = [0, 1.95, 0.05], POLE = 1.22, corners = [[-1.82, -1.32], [1.82, -1.32], [-1.82, 1.32], [1.82, 1.32]];
  const LANT = [PINK, AMBER, CYAN, LILAC, MINT];
  const along = (c, t, drop = 0.13) => [TOP[0] + (c[0] - TOP[0]) * t, TOP[1] + (POLE - TOP[1]) * t - drop, TOP[2] + (c[1] - TOP[2]) * t];
  const lantern = (c, t, i) => { const [x, y, z] = along(c, t); return sphere(x, y - 0.14, z, 0.25, 0.31, 0.25, LANT[i % LANT.length], { n: 6, e: 1 }); };
  F('umbra_night_market', 'Lantern Night Market', 'shop', 'storefront',
    'Stalls of glowing fruit, jarred moonlight and lanterns that light themselves. Opens at dusk, which on Umbra is always, so it never actually shuts.',
    { cost: 66000, upkeep: 1520, unlock: 19, w: 4.0, d: 3.0, capacity: 44, visit: 18, price: 120, need: 'shop', satisfy: 100, activity: 'shop', night: true, staff: 4, appeal: 4.5 },
    box(0, 0, 0, 3.95, 0.05, 2.95, PAVE),
    cyl(TOP[0], 0.02, TOP[2], 1.3, 0.04, 1.3, LILAC, { n: 12, e: 0.45 }),
    stall(-1.05, -1.0, 0, 'roof', AMBER), stall(1.05, -1.0, 0, 'accent', PINK),
    stall(-1.5, 0.3, 90, 'secondary', CYAN), stall(1.5, 0.3, -90, 'roof', MINT),
    cyl(TOP[0], 0.05, TOP[2], 0.12, 1.9, 0.12, DUSK, { n: 5 }),
    sphere(TOP[0], 1.58, TOP[2], 0.56, 0.66, 0.56, AMBER, { n: 8, e: 1, anim: 'pulse', sp: 0.4, amp: 0.05 }),
    cone(TOP[0], 2.16, TOP[2], 0.3, 0.2, 0.3, DUSK, { n: 6 }),
    corners.map(([x, z]) => cyl(x, 0.05, z, 0.07, POLE - 0.05, 0.07, DUSK, { n: 4 })),
    corners.map(([x, z]) => beam('cyl', [TOP[0], TOP[1] - 0.12, TOP[2]], [x, POLE, z], 0.03, 0.03, AMBER, { n: 3, e: 0.6 })),
    corners.map((c, k) => [lantern(c, 0.35, k), lantern(c, 0.72, k + 2)]),
    lvl(2, corners.map((c, k) => lantern(c, 0.54, k + 1))),
    lvl(3, stall(0, -1.0, 0, 'secondary', LILAC)),
  );
}

{
  const R = 1.4, HY = 1.92;
  const PODS = [AMBER, MINT, PINK, CYAN];
  const tree = x => [
    beam('cyl', [x, 0.06, -0.7], [x - 0.2, 1.0, -0.68], 0.26, 0.26, DUSK, { n: 5, taper: 0.2 }),
    beam('cyl', [x - 0.2, 0.94, -0.68], [x + 0.04, 1.8, -0.72], 0.18, 0.18, DUSK, { n: 5, taper: 0.35 }),
    sphere(x - 0.06, 1.42, -0.7, 0.8, 0.5, 0.6, VIOLET, { n: 7, e: 0.55, sway: 0.4 }),
    sphere(x + 0.02, 1.86, -0.7, 0.56, 0.38, 0.48, LILAC, { n: 7, e: 0.6, sway: 0.5 }),
  ];
  F('umbra_firefly_wheel', 'Firefly Wheel', 'ride', 'attractions',
    'A big wheel of lantern pods, lit by fireflies on a very generous contract. The view from the top is all sunset, in every direction, forever.',
    { cost: 115000, upkeep: 2500, unlock: 20, w: 4.4, d: 2.4, capacity: 60, visit: 22, price: 76, need: 'fun', satisfy: 100, activity: 'ride', outdoor: true, staff: 4, appeal: 7 },
    box(0, 0, 0, 4.3, 0.06, 2.3, PAVE),
    [0.42, -0.42].map(z => mirror(beam('box', [1.15, 0.06, z], [0.05, HY + 0.05, z], 0.13, 0.13, 'primary'))),
    cyl(0, HY, -0.5, 0.18, 1.0, 0.18, 'metal', { n: 6, r: [90, 0, 0] }),
    grp(1, [0, HY, 0], { anim: 'spin', ax: [0, 0, 1], sp: 10 },
      torus(0, HY, 0.12, 2 * R + 0.1, 0.08, 2 * R + 0.1, 'secondary', { n: 16, r: [90, 0, 0], e: 0.5 }),
      torus(0, HY, -0.2, 2 * R + 0.1, 0.08, 2 * R + 0.1, 'secondary', { n: 16, r: [90, 0, 0], e: 0.5 }),
      [0, 45, 90, 135].map(a => box(R * Math.sin(rad(a)), HY - R * Math.cos(rad(a)), -0.04, 0.05, 2 * R, 0.05, 'trim', { r: [0, 0, a] })),
      ring(8, R, (x, y, a, i) => sphere(x, HY + y - 0.24, -0.04, 0.42, 0.48, 0.42, PODS[i % 4], { n: 6, e: 1 })),
      cyl(0, HY, 0.2, 0.5, 0.08, 0.5, FIREFLY, { n: 8, r: [90, 0, 0], e: 1 })),
    mirror(tree(1.76)),
    mirror(sphere(1.6, 1.0, -0.3, 0.12, 0.12, 0.12, FIREFLY, { n: 4, e: 1, anim: 'bob', sp: 0.6, amp: 0.12 }),
      sphere(1.98, 0.6, -0.4, 0.11, 0.11, 0.11, FIREFLY, { n: 4, e: 1, anim: 'bob', sp: 0.45, amp: 0.1 })),
    // glowcap ticket kiosk + queue rail
    cyl(1.5, 0.06, 0.72, 0.42, 0.52, 0.42, 'primary', { n: 6 }),
    dome(1.5, 0.54, 0.72, 0.8, 0.36, 0.8, 'roof', { n: 8, e: 0.3 }),
    box(1.5, 0.24, 0.93, 0.22, 0.16, 0.04, 'glass', { e: 0.9 }),
    box(-0.8, 0.06, 0.85, 1.5, 0.2, 0.04, 'accent'),
    lvl(2, ring(4, R + 0.08, (x, y) => sphere(x, HY + y - 0.06, 0.2, 0.12, 0.12, 0.12, FIREFLY, { n: 4, e: 1, g: 1, pv: [0, HY, 0] }), 45)),
    lvl(3, mirror(lamp(-0.6, 0.06, 1.0, 0.62, PINK))),
  );
}

// ------------------------------------------------------------------------------------------- plants and decorations

D('umbra_glowcaps', 'Glowcap Cluster', 'nature', 'emoji_nature',
  'A family of mushrooms that glow in the dark, and in the light, and when nobody is looking. Mostly then.',
  { cost: 320, unlock: 18, shape: 'circle', w: 0.8, appeal: 3 },
  sphere(0, -0.06, 0, 0.72, 0.16, 0.66, MOSS, { n: 6 }),
  cyl(-0.08, 0, -0.06, 0.13, 0.55, 0.13, STEM, { n: 5, taper: 0.25, r: [0, 0, -5] }),
  dome(-0.04, 0.5, -0.06, 0.56, 0.26, 0.56, VIOLET, { n: 7, e: 0.7, r: [0, 0, -5], sway: 0.3 }),
  cyl(-0.04, 0.485, -0.06, 0.6, 0.035, 0.6, CYAN, { n: 7, e: 1, r: [0, 0, -5], sway: 0.3 }),
  sphere(-0.1, 0.68, 0.02, 0.09, 0.07, 0.09, MINT, { n: 4, e: 1, sway: 0.3 }),
  cyl(0.16, 0, 0.1, 0.09, 0.34, 0.09, STEM, { n: 5, r: [0, 0, -12] }),
  dome(0.23, 0.31, 0.1, 0.34, 0.16, 0.34, PINK, { n: 7, e: 0.8, r: [0, 0, -12], sway: 0.3 }),
  cyl(-0.2, 0, 0.16, 0.07, 0.2, 0.07, STEM, { n: 4, r: [0, 0, 14] }),
  dome(-0.25, 0.18, 0.16, 0.22, 0.11, 0.22, CYAN, { n: 6, e: 0.9, r: [0, 0, 14], sway: 0.3 }),
  sphere(0.05, -0.01, 0.25, 0.1, 0.09, 0.1, LILAC, { n: 5, e: 1 }),
  sphere(0.26, -0.01, -0.14, 0.12, 0.1, 0.12, MINT, { n: 5, e: 1 }),
  sphere(0.14, 0.62, -0.18, 0.06, 0.06, 0.06, MINT, { n: 4, e: 1, anim: 'bob', sp: 0.3, amp: 0.06 }));

D('umbra_duskwood', 'Duskwood Tree', 'nature', 'forest',
  'Grows in a corkscrew to keep an eye on the sunset from every side. Its leaves glow violet; its fruit glows cyan; its bark keeps itself to itself.',
  { cost: 750, unlock: 18, shape: 'circle', w: 1.1, appeal: 4 },
  cyl(0, 0, 0, 0.38, 0.16, 0.38, DUSK2, { n: 5, taper: 0.5 }),
  beam('cyl', [0, 0, 0], [0.18, 0.42, 0.04], 0.21, 0.21, DUSK, { n: 5, taper: 0.15 }),
  beam('cyl', [0.18, 0.39, 0.04], [-0.1, 0.82, -0.03], 0.16, 0.16, DUSK, { n: 5, taper: 0.2 }),
  beam('cyl', [-0.09, 0.79, -0.03], [0.07, 1.12, 0.0], 0.12, 0.12, DUSK, { n: 4, taper: 0.3 }),
  beam('cyl', [-0.03, 0.68, -0.01], [-0.32, 0.8, 0.08], 0.08, 0.08, DUSK, { n: 4, taper: 0.4 }),
  beam('cyl', [0.15, 0.45, 0.04], [0.34, 0.6, -0.06], 0.08, 0.08, DUSK, { n: 4, taper: 0.4 }),
  sphere(-0.31, 0.74, 0.08, 0.48, 0.24, 0.44, VIOLET, { n: 7, e: 0.55, sway: 0.4 }),
  sphere(0.33, 0.55, -0.06, 0.42, 0.22, 0.4, '#7A55D6', { n: 7, e: 0.55, sway: 0.45 }),
  sphere(0.06, 1.02, 0.0, 0.66, 0.34, 0.62, LILAC, { n: 8, e: 0.55, sway: 0.4 }),
  sphere(-0.3, 0.56, 0.12, 0.1, 0.15, 0.1, CYAN, { n: 4, e: 1, sway: 0.7 }),
  sphere(0.36, 0.38, -0.02, 0.1, 0.15, 0.1, MINT, { n: 4, e: 1, sway: 0.7 }),
  sphere(0.12, 0.86, 0.22, 0.1, 0.15, 0.1, CYAN, { n: 4, e: 1, sway: 0.7 }));

{
  const WING = '#B9FFD8', TAIL = '#A9F2EC', BODY = '#F3EEFF', MY = 1.28;
  D('umbra_moth_lantern', 'Luna Moth Lantern', 'deco', 'flare',
    'A moth the size of a deckchair, drawn here by the sunset and too polite to leave. Its wings light the path; it would like you to stop pointing torches at it.',
    { cost: 3200, unlock: 19, shape: 'circle', w: 1.0, appeal: 6 },
    cyl(0, 0, 0, 0.42, 0.08, 0.42, DUSK2, { n: 6 }),
    cyl(0, 0.08, 0, 0.08, 1.02, 0.08, DUSK, { n: 5, taper: 0.2 }),
    ell(0, MY, 0.02, 0.17, 0.5, 0.16, BODY, 0, { n: 6, e: 0.5 }),
    sphere(0, MY + 0.2, 0.03, 0.14, 0.13, 0.14, BODY, { n: 5, e: 0.4 }),
    mirror(grp(1, [0, MY, 0.02], { anim: 'swing', ax: [0, 1, 0], sp: 0.45, amp: 22 },
      ell(0.24, MY + 0.12, 0.02, 0.48, 0.34, 0.04, WING, 22, { n: 7, e: 0.8 }),
      beam('box', [0.1, MY - 0.06, 0.02], [0.36, MY - 0.62, 0.02], 0.26, 0.03, TAIL, { taper: 0.8, e: 0.7 }),
      cyl(0.27, MY + 0.12, 0.04, 0.12, 0.03, 0.12, AMBER, { n: 6, r: [90, 0, 0], e: 1 })),
      beam('box', [0.03, MY + 0.3, 0.05], [0.17, MY + 0.52, 0.1], 0.07, 0.02, BODY, { taper: 0.5, e: 0.3 })));
}

{
  // Inside a tall oval moongate: a glowing sun sinking behind dark bars of sea.
  const YC = 1.32, SUN = 1.3, SY = 1.25;
  const chord = y => 2 * Math.sqrt(Math.max(0, (SUN / 2) ** 2 - (y - SY) ** 2));
  D('umbra_twilight_arch', 'Twilight Arch', 'deco', 'wb_twilight',
    'A gate with the sunset kept inside it. On Umbra the sun never quite sets, so we built somewhere for it to practise.',
    { cost: 22000, unlock: 20, w: 2.0, d: 0.6, appeal: 11 },
    box(0, 0, 0, 1.96, 0.12, 0.56, DUSK2),
    box(0, 0.12, 0.17, 1.5, 0.03, 0.14, ELEC, { e: 0.9 }),
    torus(0, YC, -0.13, 1.86, 0.26, 2.42, '#5E4A9A', { n: 14, r: [90, 0, 0], e: 0.35 }),
    cyl(0, SY, -0.08, SUN, 0.05, SUN, SUNSET, { n: 12, r: [90, 0, 0], e: 1 }),
    cyl(0, SY + 0.08, -0.04, 0.74, 0.04, 0.74, SUNCORE, { n: 10, r: [90, 0, 0], e: 1, anim: 'pulse', sp: 0.3, amp: 0.04 }),
    [0.66, 0.84, 1.0].map((y, i) => box(0, y, 0.0, chord(y + 0.035) + 0.02, 0.07 - i * 0.015, 0.04, DEEP)),
    mirror(pyr(0.78, 0.1, 0.06, 0.18, 0.66, 0.18, LILAC, { e: 0.8, r: [0, 30, -10] })),
    pyr(0, YC + 1.3, -0.04, 0.16, 0.22, 0.16, SUNCORE, { e: 1, r: [0, 45, 0], anim: 'bob', sp: 0.3, amp: 0.05 }));
}

export default list;
