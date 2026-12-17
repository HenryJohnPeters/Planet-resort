// Candyfloss IV — local specialities. Pink hills, mint forests and a lilac sea: candyfloss trees, lollistalks,
// gumdrops and enough sugar to keep a dentist in yachts.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('candyfloss');
const GINGER = '#C47A3C', GINGER2 = '#AE6630', ICING = '#FFFFFF', CANE = '#E8384F', PINK = '#FF8FC8', FLOSS = '#FFB3D9';
const MINT = '#8FE3CF', CANEMINT = '#3FC79A', LEMON = '#FFD166', WAFER = '#E8B46A', WAFER2 = '#D29A4E', CHOC = '#6B3A22';
const GUMS = ['#FF6F91', '#7BE0D2', '#FFD166', '#C39BFF', '#FF9F43', '#6FB7FF'];

/**
 * A candy-cane crook: three straight pieces round a half circle of radius R, from the top of a pole at (x, h, z)
 * over toward yaw a (degrees) and down to the tip. Pieces overlap a little so the elbows stay closed.
 */
const crook = (x, z, h, a, th, R, cols) => {
  const s = Math.sin(a * Math.PI / 180), c = Math.cos(a * Math.PI / 180);
  const P = (u, v) => [x + s * u, v, z + c * u];
  const pts = [[0, h - th * 0.3], [R * (1 - Math.cos(1.1)), h + R * Math.sin(1.1)], [R * (1 + Math.cos(0.75)), h + R * Math.sin(0.75)], [2 * R, h - 0.55 * R]];
  return [0, 1, 2].map(i => {
    const [u0, v0] = pts[i], [u1, v1] = pts[i + 1];
    const e = th * 0.3 / Math.hypot(u1 - u0, v1 - v0), b = i ? e : 0;
    return beam('cyl', P(u0 - (u1 - u0) * b, v0 - (v1 - v0) * b), P(u1 + (u1 - u0) * e, v1 + (v1 - v0) * e), th, th, cols[i], { n: 6 });
  });
};
/** A whole cane: pole, tilted stripe bands at the given heights (fractions of h) and the crook. */
const cane = (x, z, h, a, th, R, c = CANE, bands = [0.5]) => [
  cyl(x, 0, z, th, h, th, ICING, { n: 6 }),
  bands.map(f => cyl(x, h * f, z, th * 1.16, th * 1.1, th * 1.16, c, { n: 6, r: [20, a, 0] })),
  crook(x, z, h, a, th, R, [c, ICING, c]),
];

// =============================================================================================== FACILITIES
// Gingerbread Inn: two storeys of gingerbread with an iced roof, gumdrops on the ridge, iced window frames, a
// chimney puffing candyfloss and candy-cane posts at the gate.
F('candyfloss_gingerbread_inn', 'Gingerbread Inn', 'stay', 'bakery_dining',
  'Fifty-two rooms of baked luxury, iced by hand. Guests are asked not to eat the walls, and the walls are asked not to go stale.',
  { cost: 44000, upkeep: 1040, unlock: 14, w: 3.8, d: 3.2, capacity: 52, price: 430, need: 'rest', satisfy: 100, activity: 'sleep', staff: 4, appeal: 4 },
  box(0, 0, 0, 3.7, 0.08, 3.1, 'stone'),
  // main house
  box(0, 0.08, -0.45, 2.0, 1.3, 1.5, GINGER),
  box(0, 0.72, -0.45, 2.06, 0.08, 1.56, ICING),
  roof(0, 1.34, -0.45, 1.94, 0.98, 2.36, ICING, { r: [0, 90, 0] }),
  box(0, 2.22, -0.45, 2.3, 0.1, 0.16, 'roof'),
  [[-0.58, 0.2], [0.58, 0.2], [-0.5, 0.86], [0.5, 0.86]].map(([x, y]) => [box(x, y - 0.05, 0.3, 0.4, 0.4, 0.04, ICING), win(x, y, 0.31, 0.28, 0.3)]),
  door(0, 0.08, 0.31, 0.34, 0.48, 'secondary'),
  // gabled wings
  mirror(box(1.4, 0.08, -0.25, 0.8, 0.85, 1.3, GINGER2), roof(1.4, 0.93, -0.25, 0.96, 0.55, 1.44, 'roof'),
    win(1.4, 0.3, 0.41, 0.28, 0.3)),
  // chimney puffing candyfloss
  box(-0.62, 1.6, -0.75, 0.28, 0.82, 0.28, GINGER2),
  sphere(-0.62, 2.36, -0.75, 0.44, 0.34, 0.44, FLOSS, { n: 6, anim: 'bob', sp: 0.35, amp: 0.06 }),
  // sweets on the roof: gumdrops on the ridge, candy buttons on the front slope
  [[-0.05, 0], [0.42, 1], [0.88, 2]].map(([x, i]) => dome(x, 2.28, -0.45, 0.32, 0.3, 0.32, GUMS[i], { n: 6 })),
  [[-0.7, 3], [0, 5], [0.7, 1]].map(([x, i]) => cyl(x, 1.82, 0.0, 0.38, 0.06, 0.38, GUMS[i], { n: 8, r: [46, 0, 0] })),
  // candy-cane gateposts, crooks turned outward
  cane(-0.6, 0.95, 1.15, -90, 0.13, 0.17), cane(0.6, 0.95, 1.15, 90, 0.13, 0.17),
  lvl(2, box(0, 0.62, 0.34, 0.66, 0.16, 0.05, 'accent', { e: 0.7 }),
    dome(-1.5, 0.08, 1.15, 0.44, 0.36, 0.44, MINT, { n: 6 }), dome(1.5, 0.08, 1.15, 0.44, 0.36, 0.44, '#FF6F91', { n: 6 })),
  lvl(3, box(0, 1.27, 0.55, 2.3, 0.06, 0.06, 'light', { e: 1 }),
    mirror(box(1.4, 0.88, 0.42, 0.9, 0.05, 0.05, 'light', { e: 1 }))),
);

// Fizzy Soda Pool: a round pool of pink fizz with rising bubbles, two giant bendy straws, ice cubes, a lemon
// slice, a cocktail umbrella and a wafer diving board.
{
  const SODA = '#FF8CC6', FIZZ = '#FFE6F3';
  /** A bendy straw: a long run from the soda at (x, z) leaning toward yaw lean, a white concertina, a short end. */
  const straw = (x, z, h, lean, b, c) => {
    const s = Math.sin(lean * Math.PI / 180), cc = Math.cos(lean * Math.PI / 180);
    const sb = Math.sin(b * Math.PI / 180), cb = Math.cos(b * Math.PI / 180);
    const bend = [x + s * h * 0.28, h, z + cc * h * 0.28];
    const kink = [bend[0] + sb * 0.2, h + 0.2, bend[2] + cb * 0.2];
    const end = [kink[0] + sb * 0.42, h + 0.2, kink[2] + cb * 0.42];
    return [beam('cyl', [x, 0.05, z], bend, 0.22, 0.22, c, { n: 6 }),
      beam('cyl', [bend[0], bend[1] - 0.06, bend[2]], kink, 0.22, 0.22, ICING, { n: 6 }),
      beam('cyl', [kink[0] - sb * 0.05, kink[1], kink[2] - cb * 0.05], end, 0.22, 0.22, c, { n: 6 })];
  };
  F('candyfloss_soda_pool', 'Fizzy Soda Pool', 'pool', 'bubble_chart',
    'A swimming pool of pink fizz with straws the size of lamp posts. Guests come out giddy, sticky and faintly raspberry.',
    { cost: 50000, upkeep: 1180, unlock: 15, shape: 'circle', w: 4.2, capacity: 48, visit: 22, price: 46, need: 'relax', satisfy: 100, activity: 'swim', show: true, outdoor: true, staff: 3, appeal: 4.5, stand: [0.35, 1.3] },
    cyl(0, 0, 0, 4.1, 0.08, 4.1, 'trim', { n: 18 }),
    cyl(0, 0.03, 0, 3.3, 0.1, 3.3, 'primary', { n: 18 }),
    cyl(0, 0.05, 0, 3.06, 0.085, 3.06, SODA, { n: 18, e: 0.3 }),
    // fizz rising
    [[0.45, 0.25, 0.26, 0.7], [-0.55, -0.3, 0.2, 0.9], [0.05, -0.85, 0.28, 0.6], [-0.25, 0.9, 0.2, 1.1], [1.0, -0.3, 0.22, 0.8], [-1.05, 0.55, 0.18, 1.0]]
      .map(([x, z, s, sp]) => sphere(x, 0.1, z, s, s, s, FIZZ, { n: 5, e: 0.5, anim: 'bob', sp, amp: 0.07 })),
    // two bendy straws leaning out of the glass
    straw(0.75, -0.55, 1.9, 205, 240, PINK), straw(-0.35, -0.75, 1.5, 150, 110, CANEMINT),
    // ice cubes and a lemon slice
    box(-0.75, 0.08, 0.3, 0.34, 0.28, 0.34, '#E3F1FF', { r: [8, 30, 12], e: 0.3, anim: 'bob', sp: 0.4, amp: 0.03 }),
    box(0.15, 0.08, 0.7, 0.3, 0.24, 0.3, '#E3F1FF', { r: [-10, 65, 6], e: 0.3, anim: 'bob', sp: 0.45, amp: 0.03 }),
    grp(1, [0.75, 0.12, 0.45], { anim: 'bob', sp: 0.35, amp: 0.025 },
      cyl(0.75, 0.11, 0.45, 0.72, 0.05, 0.72, '#FFD43B', { n: 10, r: [6, 0, 4] }), cyl(0.75, 0.13, 0.45, 0.6, 0.05, 0.6, '#FFF3B0', { n: 10, r: [6, 0, 4] })),
    // cocktail umbrella stuck in the rim
    beam('cyl', [-1.45, 0.08, -0.6], [-1.05, 1.25, -0.45], 0.05, 0.05, 'wood', { n: 4 }),
    cone(-1.05, 1.08, -0.45, 1.0, 0.3, 1.0, 'roof', { n: 8, r: [0, 0, -18] }),
    // wafer diving board
    box(-1.22, 0.08, -1.22, 0.4, 0.36, 0.4, WAFER2, { r: [0, 45, 0] }),
    box(-0.9, 0.44, -0.9, 0.3, 0.08, 1.05, WAFER, { r: [0, 45, 0] }),
    // loungers round the deck
    lounger(1.65, 0.08, 0.95, 'white', 120), lounger(0.95, 0.08, 1.65, 'white', 150),
    lvl(2, lounger(-1.65, 0.08, 0.95, 'white', 60), parasol(1.35, 0.08, -1.2, 'accent', 0.6, 0.56)),
    lvl(3, torus(0, 0.08, 0, 3.4, 0.08, 3.4, 'light', { n: 18, e: 1 }),
      cone(0, 0.1, 0, 0.4, 0.8, 0.4, FIZZ, { n: 6, e: 0.6, anim: 'pulse', sp: 1.2, amp: 0.25 })),
  );
}

// Gumball Drop: a gumball-machine tower; the seat ring rides up the column and drops.
F('candyfloss_gumball_drop', 'Gumball Drop', 'ride', 'attractions',
  'Up the inside of a giant gumball machine, then straight back down. Each rider gets one gumball, colour non-negotiable.',
  { cost: 34000, upkeep: 820, unlock: 16, shape: 'circle', w: 2.8, capacity: 20, visit: 14, price: 62, need: 'fun', satisfy: 100, activity: 'ride', outdoor: true, staff: 2, appeal: 3 },
  cyl(0, 0, 0, 2.7, 0.12, 2.7, 'secondary', { n: 14 }),
  cyl(0, 0.12, 0, 1.25, 0.72, 1.25, 'roof', { n: 8, taper: 0.22 }),
  box(0, 0.3, 0.48, 0.38, 0.34, 0.14, 'metal', { r: [-11, 0, 0] }),
  cyl(0, 0.5, 0.56, 0.22, 0.06, 0.22, 'accent', { n: 8, r: [79, 0, 0] }),
  box(0, 0.12, 0.6, 0.26, 0.12, 0.2, 'dark'), sphere(0, 0.2, 0.66, 0.2, 0.2, 0.2, GUMS[0], { n: 6 }),
  cyl(0, 0.84, 0, 0.34, 2.1, 0.34, 'trim', { n: 8 }),
  cyl(0, 2.86, 0, 0.84, 0.12, 0.84, 'roof', { n: 10 }),
  sphere(0, 2.9, 0, 1.3, 1.24, 1.3, '#EAF6FF', { n: 10, e: 0.15 }),
  ring(5, 0.56, (x, z, a, i) => sphere(x, 3.12, z, 0.32, 0.32, 0.32, GUMS[i], { n: 5 }), 15),
  ring(4, 0.44, (x, z, a, i) => sphere(x, 3.6, z, 0.3, 0.3, 0.3, GUMS[(i + 3) % 6], { n: 5 }), 60),
  dome(0, 4.0, 0, 0.66, 0.24, 0.66, 'roof', { n: 8 }), sphere(0, 4.18, 0, 0.18, 0.18, 0.18, 'accent', { n: 6 }),
  grp(1, [0, 1.8, 0], { anim: 'bob', sp: 0.2, amp: 0.82 },
    torus(0, 1.76, 0, 1.95, 0.24, 1.95, 'accent', { n: 12, e: 0.5 }),
    cyl(0, 1.8, 0, 1.3, 0.12, 1.3, 'dark', { n: 10 }),
    ring(6, 0.8, (x, z, a, i) => box(x, 1.9, z, 0.26, 0.3, 0.14, GUMS[i], { r: [0, a, 0] }))),
  mirror(cyl(0.42, 0.12, 1.15, 0.07, 0.5, 0.07, 'trim', { n: 5 })), box(0, 0.62, 1.15, 0.96, 0.16, 0.06, 'accent', { e: 0.8 }),
  lvl(2, torus(0, 2.95, 0, 0.98, 0.07, 0.98, 'light', { n: 10, e: 1 })),
  lvl(3, sphere(-0.9, 0.12, 0.55, 0.3, 0.3, 0.3, GUMS[1], { n: 6 }), sphere(0.95, 0.12, -0.45, 0.28, 0.28, 0.28, GUMS[2], { n: 6 }),
    torus(0, 0.1, 0, 2.6, 0.06, 2.6, 'light', { n: 14, e: 1 })),
);

// Sundae Best: the restaurant is a sundae glass on a pedestal, the dining room glowing through the glass,
// four scoops, chocolate sauce, cream, a wafer and a cherry on top.
{
  const STRAWB = '#FF9EBB', VAN = '#FFF2D6', CREAM = '#FFFAF0', CHERRY = '#E0283C';
  F('candyfloss_sundae_parlour', 'Sundae Best', 'food', 'icecream',
    'A restaurant inside an ice-cream sundae, cherry and all. The sprinkles are load-bearing. Please do not lick the building.',
    { cost: 64000, upkeep: 1480, unlock: 18, shape: 'circle', w: 3.6, capacity: 56, visit: 24, price: 100, need: 'food', satisfy: 100, activity: 'eat', staff: 4, appeal: 5 },
    cyl(0, 0, 0, 3.5, 0.07, 3.5, 'trim', { n: 18 }),
    cyl(0, 0.07, -0.15, 1.9, 0.16, 1.9, 'secondary', { n: 12 }),
    cyl(0, 0.23, -0.15, 1.3, 0.55, 1.3, 'primary', { n: 12 }),
    door(0, 0.23, 0.5, 0.3, 0.4, 'accent'),
    // the glass: the dining room glows through it
    cyl(0, 1.55, -0.15, 2.7, 0.8, 2.7, 'glass', { n: 12, taper: 0.35, r: [180, 0, 0], e: 0.35 }),
    torus(0, 1.5, -0.15, 2.76, 0.1, 2.76, ICING, { n: 14 }),
    // scoops: strawberry, mint, chocolate, vanilla on top
    sphere(-0.42, 1.2, 0.12, 1.15, 1.0, 1.15, STRAWB, { n: 10 }),
    sphere(0.5, 1.2, 0.0, 1.1, 0.96, 1.1, MINT, { n: 10 }),
    sphere(0.0, 1.3, -0.62, 1.1, 0.96, 1.1, CHOC, { n: 10 }),
    sphere(0.0, 1.95, -0.2, 1.05, 0.92, 1.05, VAN, { n: 10 }),
    dome(0.0, 2.36, -0.2, 1.0, 0.56, 1.0, CHOC, { n: 10 }),
    [[-0.42, -0.1], [0.36, 0.05], [0.05, 0.28]].map(([x, z]) => sphere(x, 2.06, -0.2 + z, 0.12, 0.34, 0.12, CHOC, { n: 5 })),
    // cream, cherry, wafer
    sphere(0, 2.8, -0.2, 0.6, 0.36, 0.6, CREAM, { n: 8 }), cone(0, 3.02, -0.2, 0.44, 0.36, 0.44, CREAM, { n: 8 }),
    sphere(0.02, 3.3, -0.2, 0.3, 0.3, 0.3, CHERRY, { n: 6, e: 0.3 }), beam('cyl', [0.04, 3.56, -0.2], [0.14, 3.8, -0.26], 0.03, 0.03, '#5C7A2E', { n: 3 }),
    box(0.78, 1.85, -0.35, 0.1, 0.8, 0.5, WAFER, { r: [0, 20, -24] }),
    // sprinkles
    [[-0.7, 1.95, 0.45, 30, GUMS[2]], [-0.2, 2.15, 0.55, -40, GUMS[1]], [0.8, 1.9, 0.3, 70, GUMS[3]], [0.35, 2.5, 0.25, 10, GUMS[5]]]
      .map(([x, y, z, a, c]) => box(x, y, z, 0.14, 0.05, 0.05, c, { r: [0, a, 25] })),
    // tables under ice-cream-cone parasols
    [-1.05, 1.05].map(x => [cyl(x, 0.07, 0.95, 0.4, 0.26, 0.4, 'white', { n: 8 }), cyl(x, 0.07, 0.95, 0.05, 0.75, 0.05, 'metal', { n: 4 }),
      cone(x, 0.72, 0.95, 0.64, 0.24, 0.64, 'roof', { n: 8 })]),
    lvl(2, box(0, 0.68, 0.48, 0.8, 0.16, 0.06, 'accent', { e: 0.9 }),
      [-0.55, 0.55].map(x => cyl(x, 0.07, 1.35, 0.3, 0.22, 0.3, 'white', { n: 8 }))),
    lvl(3, cone(0.3, 3.0, -0.4, 0.08, 0.5, 0.08, LEMON, { n: 4, e: 1, anim: 'pulse', sp: 2, amp: 0.3 }),
      torus(0, 0.05, 0, 3.45, 0.06, 3.45, 'light', { n: 18, e: 1 })),
  );
}

// =============================================================================================== DECORATIONS
D('candyfloss_tree', 'Candyfloss Tree', 'nature', 'park',
  'Spun sugar on a striped trunk. It melts a little in the rain and regrows by morning, which is more than can be said for the guests.',
  { cost: 200, unlock: 14, shape: 'circle', w: 1.0, appeal: 2.6 },
  cyl(0, 0, 0, 0.13, 0.75, 0.13, '#FFF4F8', { n: 6, taper: 0.2 }),
  [0.1, 0.28, 0.46].map(y => cyl(0, y, 0, 0.14, 0.05, 0.14, '#FF5A9E', { n: 6 })),
  sphere(0, 0.62, 0, 0.6, 0.48, 0.6, '#FF9EC8', { n: 6, sway: 0.4 }),
  ring(3, 0.24, (x, z, a, i) => sphere(x, 0.66 + (i % 2) * 0.06, z, 0.44, 0.38, 0.44, ['#FFB8D8', '#FF8CC0', '#FFC9E2'][i], { n: 6, sway: 0.5 }), 40),
  sphere(-0.05, 0.92, 0.02, 0.44, 0.38, 0.44, '#FFD3E8', { n: 6, sway: 0.6 }),
  sphere(0.16, 1.1, -0.06, 0.26, 0.22, 0.26, '#FFE3F0', { n: 5, sway: 0.7 }),
);

D('candyfloss_candy_canes', 'Candy Cane Grove', 'deco', 'forest',
  'Peppermint canes, grown rather than made. The little one will have its crook by spring. Harvest season is very popular with the local dentist.',
  { cost: 220, unlock: 14, shape: 'circle', w: 0.8, appeal: 2.6 },
  cane(0.0, -0.1, 0.8, 110, 0.1, 0.12),
  cane(-0.12, 0.06, 0.56, -100, 0.09, 0.1, CANEMINT),
  cyl(0.14, 0, 0.2, 0.08, 0.24, 0.08, ICING, { n: 6 }), beam('cyl', [0.14, 0.22, 0.2], [0.18, 0.34, 0.24], 0.08, 0.08, CANE, { n: 6 }),
);

D('candyfloss_gummy_bear', 'Gummy Bear', 'deco', 'cruelty_free',
  'A tonne of raspberry jelly in a sitting position. It has never moved, though visitors swear it wobbles when nobody is looking.',
  { cost: 800, unlock: 15, shape: 'circle', w: 0.9, appeal: 4 },
  cyl(0, 0, 0, 0.84, 0.1, 0.84, '#BFF0E2', { n: 6 }),
  sphere(0, 0.1, 0, 0.5, 0.56, 0.42, '#FF4D6D', { n: 7, e: 0.3 }),
  sphere(0, 0.58, 0.02, 0.42, 0.38, 0.38, '#FF4D6D', { n: 7, e: 0.3 }),
  mirror(sphere(0.15, 0.86, 0, 0.15, 0.15, 0.11, '#FF4D6D', { n: 5, e: 0.3 }),
    sphere(0.25, 0.3, 0.06, 0.16, 0.26, 0.16, '#FF4D6D', { n: 5, r: [0, 0, 20], e: 0.3 }),
    sphere(0.15, 0.1, 0.18, 0.2, 0.16, 0.26, '#FF4D6D', { n: 5, e: 0.3 })),
  sphere(0, 0.66, 0.17, 0.18, 0.13, 0.14, '#FF8FA3', { n: 5, e: 0.4 }),
  mirror(pyr(0.08, 0.78, 0.19, 0.05, 0.05, 0.03, '#7A1F33', { r: [90, 0, 0] })),
);

D('candyfloss_donut_arch', 'Doughnut Arch', 'deco', 'donut_large',
  'A ring doughnut the size of a door, stood on its edge for photographs. The hole is the only part with no calories.',
  { cost: 1800, unlock: 17, w: 1.5, d: 0.5, appeal: 5.8 },
  box(0, 0, -0.02, 0.9, 0.1, 0.46, '#FFE3EF'),
  torus(0, 0.77, -0.24, 1.42, 0.44, 1.42, '#D99A55', { n: 10, r: [90, 0, 0] }),
  torus(0, 0.77, -0.12, 1.34, 0.36, 1.34, '#FF7EB6', { n: 10, r: [90, 0, 0] }),
  [[0, 0.04, GUMS[2]], [55, -0.03, GUMS[1]], [110, 0.03, '#FFFFFF'], [165, -0.04, GUMS[3]], [215, 0.04, GUMS[5]], [270, -0.02, GUMS[2]], [320, 0.03, GUMS[1]]]
    .map(([a, dr, c], i) => { const r = 0.49 + dr, t = a * Math.PI / 180; return box(r * Math.sin(t), 0.77 + r * Math.cos(t), 0.225, 0.12, 0.036, 0.03, c, { r: [0, 0, a * 1.7 + i * 40] }); }),
);

export default list;
