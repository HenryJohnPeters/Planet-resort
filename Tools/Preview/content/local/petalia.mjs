// Petalia — local specialities. Eternal spring under a lemon sky: lime meadows, pink and white blossom,
// tulips in every colour, bamboo, and a pollen count best described as heroic.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('petalia');
const BLOSSOM = '#F4A9C8', BLOSSOM2 = '#FFCFE2', PETAL = '#FFF1F6', BARK = '#5A4038';
const T_RED = '#F0453A', T_YEL = '#FFD23F', T_PINK = '#FF7FB0', T_WHITE = '#FFFFFF', STEM = '#5FA544', LEAF = '#7FBF5A', LIME = '#A6D45A';
const LILAC = '#B48AE0', WIST = '#9B6DDE', WIST2 = '#D3B8F2', SHOJI = '#FFF4DC';
const rad = a => a * Math.PI / 180;

// ------------------------------------------------------------------------------------------- Petal Market
{
  // A market stall: counter, two posts and a striped awning sloping to the front, flowers piled on top.
  const stall = (x, z, c, f1, f2) => [
    box(x, 0.06, z, 0.86, 0.36, 0.46, 'wood'),
    cyl(x - 0.4, 0.06, z + 0.2, 0.04, 0.78, 0.04, 'trim', { n: 4 }), cyl(x + 0.4, 0.06, z + 0.2, 0.04, 0.78, 0.04, 'trim', { n: 4 }),
    [0, 1, 2].map(i => box(x - 0.3 + i * 0.3, 0.86, z, 0.3, 0.04, 0.66, i % 2 ? 'white' : c, { r: [14, 0, 0] })),
    sphere(x - 0.2, 0.38, z + 0.04, 0.32, 0.22, 0.3, f1, { n: 5 }), sphere(x + 0.18, 0.38, z - 0.02, 0.34, 0.24, 0.3, f2, { n: 5 }),
  ];
  F('petalia_flower_market', 'Petal Market', 'shop', 'local_florist', 'Tulips by the bucket and blossom by the armful. The florist can say it with flowers in nine languages, most of them quite rude.',
    { cost: 4200, upkeep: 105, unlock: 7, w: 2.6, d: 2.2, capacity: 12, visit: 12, price: 24, need: 'shop', satisfy: 82, activity: 'shop', staff: 1, appeal: 1.5 },
    box(0, 0, 0, 2.5, 0.06, 2.1, 'stone'),
    // the florist's kiosk, with a tulip the size of a guest on the roof
    box(0, 0.06, -0.64, 1.16, 0.78, 0.64, 'primary'),
    roof(0, 0.84, -0.64, 1.32, 0.42, 0.8, 'roof'),
    box(0, 0.26, -0.31, 0.74, 0.36, 0.04, 'glass', { e: 0.85 }),
    cyl(0, 1.1, -0.64, 0.06, 0.5, 0.06, STEM, { n: 4 }),
    box(0, 1.12, -0.64, 0.12, 0.34, 0.03, LEAF, { taper: 0.7, r: [0, 0, 38] }), box(0, 1.12, -0.64, 0.12, 0.3, 0.03, LEAF, { taper: 0.7, r: [0, 0, -38] }),
    ring(3, 0.07, (x, z, a) => sphere(x, 1.38, z - 0.64, 0.28, 0.52, 0.22, T_RED, { n: 6, r: [14, a, 0], e: 0.45 }), 60),
    // two striped stalls
    stall(-0.78, 0.06, 'secondary', T_PINK, T_YEL),
    stall(0.78, 0.06, 'accent', PETAL, T_RED),
    // buckets of tulips
    [[-1.0, 0.72, T_RED], [-0.7, 0.86, T_YEL], [-0.42, 0.7, T_PINK]].map(([x, z, c]) => [
      cyl(x, 0.06, z, 0.2, 0.18, 0.2, 'metal', { n: 6 }), sphere(x, 0.2, z, 0.26, 0.22, 0.26, c, { n: 5 })]),
    // the flower barrow
    box(0.72, 0.16, 0.76, 0.62, 0.2, 0.34, 'secondary'),
    cyl(0.6, 0.16, 0.93, 0.32, 0.04, 0.32, 'wood', { n: 8, r: [90, 0, 0] }),
    beam('box', [1.0, 0.3, 0.76], [1.2, 0.06, 0.76], 0.26, 0.04, 'wood'),
    sphere(0.6, 0.3, 0.76, 0.34, 0.24, 0.3, T_PINK, { n: 5 }), sphere(0.86, 0.3, 0.76, 0.3, 0.22, 0.28, T_WHITE, { n: 5 }),
    lvl(2, mirror(sphere(0.5, 0.62, -0.26, 0.2, 0.16, 0.2, T_PINK, { n: 5, e: 0.5 })),
      cyl(-0.14, 0.06, 0.95, 0.2, 0.18, 0.2, 'metal', { n: 6 }), sphere(-0.14, 0.2, 0.95, 0.26, 0.22, 0.26, T_WHITE, { n: 5 })),
    lvl(3, lamp(-1.12, 0.06, -0.82, 0.9), sphere(-1.12, 0.6, -0.82, 0.26, 0.18, 0.26, T_PINK, { n: 5 })),
  );
}

// ------------------------------------------------------------------------------------------- Blossom Teahouse
{
  const X = 0.3, Z = -0.4;
  const corner = (sx, sz) => cone(X + sx * 0.92, 0.78, Z + sz * 0.8, 0.09, 0.22, 0.09, 'roof', { n: 4, r: [32, Math.atan2(sx, sz) * 180 / Math.PI, 0] });
  F('petalia_teahouse', 'Blossom Teahouse', 'food', 'emoji_food_beverage', 'Tea beneath the blossom, poured slowly and drunk slower. A petal in your cup means good luck, or that the window is open again.',
    { cost: 5800, upkeep: 145, unlock: 8, w: 2.8, d: 2.6, capacity: 18, visit: 18, price: 26, need: 'food', satisfy: 82, activity: 'eat', staff: 2, appeal: 2 },
    box(0, 0, 0, 2.7, 0.06, 2.5, 'stone'),
    box(X, 0.06, Z + 0.1, 1.8, 0.1, 1.6, 'wood'),
    // two storeys under curling roofs
    box(X, 0.16, Z, 1.24, 0.56, 1.0, 'primary'),
    box(X - 0.33, 0.24, Z + 0.51, 0.36, 0.38, 0.03, SHOJI, { e: 0.8 }), box(X + 0.33, 0.24, Z + 0.51, 0.36, 0.38, 0.03, SHOJI, { e: 0.8 }),
    door(X, 0.16, Z + 0.5, 0.24, 0.42, 'secondary'),
    box(X, 0.72, Z, 1.95, 0.16, 1.72, 'roof', { taper: 0.3 }),
    corner(1, 1), corner(-1, 1), corner(1, -1), corner(-1, -1),
    box(X, 0.84, Z, 0.84, 0.42, 0.7, 'primary'),
    box(X, 0.96, Z + 0.36, 0.5, 0.2, 0.03, SHOJI, { e: 0.8 }),
    box(X, 1.24, Z, 1.36, 0.14, 1.18, 'roof', { taper: 0.3 }),
    box(X, 1.36, Z, 0.9, 0.34, 0.78, 'roof', { taper: 0.8 }),
    cyl(X, 1.62, Z, 0.05, 0.3, 0.05, 'accent', { n: 4 }), sphere(X, 1.86, Z, 0.12, 0.12, 0.12, 'accent', { n: 5 }),
    // paper lanterns at the eaves
    sphere(X - 0.86, 0.42, Z + 0.78, 0.16, 0.22, 0.16, T_RED, { n: 6, e: 1 }), sphere(X + 0.86, 0.42, Z + 0.78, 0.16, 0.22, 0.16, T_RED, { n: 6, e: 1 }),
    // the blossom tree leaning over the roof
    cyl(-1.08, 0.06, -0.05, 0.16, 0.92, 0.16, BARK, { n: 5, taper: 0.3, r: [0, 0, -14] }),
    cyl(-0.98, 0.7, -0.05, 0.08, 0.42, 0.08, BARK, { n: 4, r: [0, 0, 42] }),
    sphere(-0.82, 0.8, -0.1, 1.08, 0.64, 1.0, BLOSSOM, { n: 7, sway: 0.4 }),
    sphere(-0.6, 1.12, -0.18, 0.72, 0.48, 0.68, BLOSSOM2, { n: 6, sway: 0.5 }),
    sphere(-1.02, 1.02, 0.12, 0.54, 0.4, 0.5, PETAL, { n: 6, sway: 0.5 }),
    // pond and moon bridge
    cyl(-0.72, 0.06, 0.74, 1.12, 0.03, 0.8, '#5C82F0', { n: 10, e: 0.2 }),
    dome(-0.72, 0.06, 0.74, 0.98, 0.18, 0.28, 'wood', { n: 8 }),
    dome(-0.72, 0.06, 0.6, 1.02, 0.3, 0.03, T_RED, { n: 10 }), dome(-0.72, 0.06, 0.88, 1.02, 0.3, 0.03, T_RED, { n: 10 }),
    // stone lantern and a tea table on the veranda
    box(1.12, 0.06, 0.92, 0.14, 0.3, 0.14, 'stone'), box(1.12, 0.36, 0.92, 0.2, 0.14, 0.2, 'light', { e: 1 }), pyr(1.12, 0.5, 0.92, 0.32, 0.14, 0.32, 'stone'),
    box(0.9, 0.16, 0.38, 0.34, 0.1, 0.26, 'wood'), sphere(0.9, 0.26, 0.38, 0.1, 0.09, 0.1, 'white', { n: 5 }),
    lvl(2, [-0.25, 0.3, 0.85].map(x => sphere(x, 0.56, Z + 0.86, 0.12, 0.15, 0.12, T_PINK, { n: 5, e: 1 }))),
    // a bamboo grove grows up behind
    lvl(3, [[1.1, -1.02, 1.7, 4], [1.2, -0.86, 1.4, 6], [0.96, -1.12, 1.2, -3]].map(([x, z, h, a]) => cyl(x, 0.06, z, 0.08, h, 0.08, '#7FBF5A', { n: 4, r: [0, 0, a], sway: 0.3 })),
      sphere(1.1, 1.3, -1.0, 0.4, 0.4, 0.36, '#6AAE4C', { n: 5, sway: 0.6 })),
  );
}

// ------------------------------------------------------------------------------------------- Bumblebee Carousel
{
  const R = 1.0, Y = 0.34;
  // A seat at angle a, nose pointing the way the carousel turns.
  const bee = (a) => {
    const s = Math.sin(rad(a)), c = Math.cos(rad(a)), x = R * s, z = R * c, fx = c, fz = -s, yaw = a + 90;
    return [
      sphere(x - fx * 0.04, Y, z - fz * 0.04, 0.38, 0.36, 0.58, '#FFC93C', { n: 6, r: [0, yaw, 0] }),
      cyl(x - fx * 0.1, Y + 0.18, z - fz * 0.1, 0.4, 0.1, 0.4, 'black', { n: 6, r: [90, yaw, 0] }),
      sphere(x + fx * 0.3, Y + 0.07, z + fz * 0.3, 0.24, 0.24, 0.24, 'black', { n: 5 }),
      sphere(x - fx * 0.04, Y + 0.32, z - fz * 0.04, 0.64, 0.05, 0.22, '#EAF6FF', { n: 5, r: [0, yaw + 90, 0] }),
      cyl(x, 0.16, z, 0.04, 1.4, 0.04, 'accent', { n: 4 }),
    ];
  };
  const ladybird = (a) => {
    const s = Math.sin(rad(a)), c = Math.cos(rad(a)), x = R * s, z = R * c, fx = c, fz = -s, yaw = a + 90;
    return [
      dome(x, Y - 0.02, z, 0.48, 0.3, 0.6, '#E83A3A', { n: 8, r: [0, yaw, 0] }),
      box(x, Y + 0.22, z, 0.03, 0.08, 0.56, 'black', { r: [0, yaw, 0] }),
      sphere(x + fx * 0.32, Y + 0.0, z + fz * 0.32, 0.24, 0.2, 0.24, 'black', { n: 5 }),
      cyl(x, 0.16, z, 0.04, 1.4, 0.04, 'accent', { n: 4 }),
    ];
  };
  F('petalia_bee_carousel', 'Bumblebee Carousel', 'ride', 'emoji_nature', 'Round and round on a giant bumblebee or a ladybird, under a canopy of petals. The bees do not sting. The ticket prices might.',
    { cost: 7200, upkeep: 180, unlock: 9, shape: 'circle', w: 3.0, capacity: 18, visit: 14, price: 26, need: 'fun', satisfy: 86, activity: 'ride', outdoor: true, staff: 2, appeal: 2 },
    cyl(0, 0, 0, 2.9, 0.1, 2.9, 'secondary', { n: 16 }),
    grp(1, [0, 0.1, 0], { anim: 'spin', sp: 24 },
      cyl(0, 0.1, 0, 2.5, 0.06, 2.5, 'trim', { n: 16 }),
      cyl(0, 0.16, 0, 0.36, 1.46, 0.36, 'primary', { n: 8 }),
      ring(6, 0.78, (x, z, a, i) => sphere(x, 1.56, z, 0.84, 0.14, 1.26, i % 2 ? 'white' : 'roof', { n: 6, r: [10, a, 0] })),
      dome(0, 1.6, 0, 0.9, 0.3, 0.9, 'accent', { n: 8, e: 0.4 }),
      sphere(0, 1.84, 0, 0.22, 0.22, 0.22, 'roof', { n: 5 }),
      bee(45), ladybird(135), bee(225), ladybird(315)),
    // entrance gate
    mirror(cyl(0.36, 0.1, 1.3, 0.06, 0.5, 0.06, 'trim', { n: 5 })), box(0, 0.52, 1.3, 0.84, 0.14, 0.05, 'accent', { e: 0.6 }),
    lvl(2, torus(0, 1.52, 0, 1.6, 0.05, 1.6, 'light', { n: 12, e: 1, g: 1, pv: [0, 0.1, 0] }),
      mirror(sphere(0.62, 0.06, 1.12, 0.3, 0.22, 0.26, T_YEL, { n: 5 }))),
    lvl(3, torus(0, 0.08, 0, 2.86, 0.06, 2.86, 'light', { n: 16, e: 1 }),
      mirror(sphere(1.12, 0.06, 0.62, 0.28, 0.2, 0.26, T_PINK, { n: 5 }))),
  );
}

// ------------------------------------------------------------------------------------------- Glasshouse Suites
{
  const HZ = -0.62, GL = '#BFE9DE';
  F('petalia_glasshouse', 'Glasshouse Suites', 'stay', 'yard', 'A grand Victorian glasshouse with the beds among the palms. Always warm, always green, and you will always wake up with a fern in your ear.',
    { cost: 19000, upkeep: 470, unlock: 11, w: 3.6, d: 3.0, capacity: 26, price: 250, need: 'rest', satisfy: 100, activity: 'sleep', staff: 3, appeal: 3 },
    box(0, 0, -0.05, 3.5, 0.1, 2.8, 'stone'),
    // the long hall with its barrel roof
    box(0, 0.1, HZ, 3.1, 0.12, 1.4, 'white'),
    box(0, 0.22, HZ, 3.0, 0.52, 1.3, GL, { e: 0.55 }),
    box(0, 0.74, HZ, 3.1, 0.06, 1.4, 'white'),
    beam('cyl', [-1.5, 0.8, HZ], [1.5, 0.8, HZ], 1.3, 0.96, 'glass', { n: 10, e: 0.45 }),
    [-1.48, -0.95, 0.95, 1.48].map(x => torus(x, 0.8, HZ, 1.04, 0.06, 1.42, 'white', { n: 10, r: [0, 0, 90] })),
    mirror([1.3, 0.95, 0.65].map(x => box(x, 0.22, HZ + 0.66, 0.04, 0.52, 0.03, 'white'))),
    // the central pavilion and dome
    box(0, 0.1, -0.3, 1.24, 0.12, 1.5, 'white'),
    box(0, 0.22, -0.3, 1.14, 0.84, 1.4, GL, { e: 0.55 }),
    box(0, 1.06, -0.3, 1.24, 0.06, 1.5, 'white'),
    dome(0, 1.12, -0.3, 1.14, 0.78, 1.4, 'glass', { n: 10, e: 0.45 }),
    torus(0, 1.12, -0.3, 1.22, 0.06, 1.64, 'white', { n: 10, r: [90, 0, 0] }),
    cyl(0, 1.82, -0.3, 0.3, 0.2, 0.3, 'white', { n: 6 }), dome(0, 2.02, -0.3, 0.32, 0.2, 0.32, 'roof', { n: 6 }),
    sphere(0, 2.18, -0.3, 0.1, 0.12, 0.1, 'accent', { n: 4 }),
    mirror(box(0.32, 0.22, 0.41, 0.04, 0.84, 0.03, 'white')),
    door(0, 0.1, 0.42, 0.34, 0.5, 'primary'),
    box(0, 0.1, 0.62, 0.7, 0.04, 0.36, 'white'),
    // gardens in front
    mirror(box(1.05, 0.1, 0.55, 1.0, 0.16, 0.36, 'stone')),
    mirror(sphere(1.05, 0.2, 0.55, 0.9, 0.3, 0.3, BLOSSOM, { n: 6, sway: 0.3 })),
    mirror(cyl(0.62, 0.1, 1.02, 0.2, 0.16, 0.2, 'stone', { n: 6 }), sphere(0.62, 0.22, 1.02, 0.34, 0.5, 0.34, 'leafdark', { n: 6, sway: 0.3 })),
    lvl(2, mirror(lamp(1.6, 0.1, 1.15, 0.7))),
    lvl(3, torus(0, 1.12, -0.3, 1.3, 0.05, 1.56, 'light', { n: 12, e: 1 }), box(0, 2.28, -0.3, 0.03, 0.4, 0.03, 'dark'),
      box(0.12, 2.52, -0.3, 0.22, 0.14, 0.02, BLOSSOM, { anim: 'sway', sp: 0.7, amp: 0.05 })),
  );
}

// ------------------------------------------------------------------------------------------- Wisteria Tree
D('petalia_wisteria', 'Wisteria Tree', 'nature', 'filter_vintage', 'Drapes itself in purple like a retired opera singer. Smells divine, and knows it.',
  { cost: 200, unlock: 7, shape: 'circle', w: 1.1, appeal: 2.6 },
  cyl(0, 0, 0, 0.17, 0.66, 0.17, '#6E5A4E', { n: 5, taper: 0.3, r: [0, 0, 8] }),
  cyl(-0.06, 0.5, 0, 0.09, 0.36, 0.09, '#6E5A4E', { n: 4, taper: 0.3, r: [0, 0, -44] }),
  sphere(0, 0.62, 0, 1.0, 0.46, 0.96, '#76A84A', { n: 6, sway: 0.3 }),
  sphere(0.04, 0.8, 0.04, 0.8, 0.42, 0.76, LILAC, { n: 7, sway: 0.45 }),
  ring(7, 0.37, (x, z, a, i) => dome(x, 0.84 - (i % 2) * 0.04, z, 0.28, 0.5 - (i % 3) * 0.05, 0.28, [WIST, WIST2, LILAC][i % 3], { n: 6, r: [180, 0, 0], sway: 0.5 }), 10));

// ------------------------------------------------------------------------------------------- Bee Garden
D('petalia_beehive', 'Bee Garden', 'deco', 'hive', 'A straw skep, a busy hive and a strict no-swatting policy. The bees work harder than your staff and ask only for flowers.',
  { cost: 220, unlock: 7, shape: 'circle', w: 0.8, appeal: 2.5 },
  cyl(0, 0, 0, 0.1, 0.34, 0.1, '#8A6A4A', { n: 5 }), box(0, 0.34, 0, 0.44, 0.05, 0.44, '#A8845A'),
  cyl(0, 0.39, 0, 0.4, 0.13, 0.4, '#E8BE5C', { n: 8, taper: 0.06 }),
  cyl(0, 0.52, 0, 0.37, 0.12, 0.37, '#C4923A', { n: 8, taper: 0.1 }),
  cyl(0, 0.64, 0, 0.33, 0.11, 0.33, '#E8BE5C', { n: 8, taper: 0.2 }),
  dome(0, 0.75, 0, 0.27, 0.16, 0.27, '#C4923A', { n: 8 }),
  box(0, 0.4, 0.19, 0.1, 0.07, 0.03, '#3A2A1A'),
  sphere(-0.22, -0.02, 0.16, 0.22, 0.18, 0.22, T_PINK, { n: 5, sway: 0.3 }), sphere(0.22, -0.02, 0.18, 0.2, 0.16, 0.2, T_YEL, { n: 5, sway: 0.3 }),
  sphere(0.1, -0.02, -0.22, 0.24, 0.16, 0.22, '#FFFFFF', { n: 5, sway: 0.3 }),
  grp(1, [0, 0.9, 0], { anim: 'bob', sp: 0.9, amp: 0.05 },
    sphere(0.2, 0.86, 0.12, 0.08, 0.07, 0.11, '#FFC93C', { n: 4 }), sphere(-0.18, 0.98, -0.04, 0.08, 0.07, 0.11, '#FFC93C', { n: 4 })));

// ------------------------------------------------------------------------------------------- Maypole
D('petalia_maypole', 'Maypole', 'deco', 'celebration', 'Ribbons, a pole and absolutely no instructions. Nobody has ever untangled it, but everyone has a lovely time trying.',
  { cost: 520, unlock: 9, shape: 'circle', w: 1.0, appeal: 3.5 },
  cyl(0, 0, 0, 0.5, 0.06, 0.5, '#9CCB5A', { n: 8 }),
  cyl(0, 0.06, 0, 0.08, 1.46, 0.08, '#FFF6EA', { n: 6 }),
  grp(1, [0, 0, 0], { anim: 'spin', sp: 30 },
    torus(0, 1.22, 0, 0.34, 0.09, 0.34, LEAF, { n: 6 }),
    sphere(0.14, 1.22, 0.06, 0.14, 0.12, 0.14, T_PINK, { n: 4 }), sphere(-0.12, 1.22, -0.09, 0.14, 0.12, 0.14, T_YEL, { n: 4 }),
    ring(6, 0.44, (x, z, a, i) => beam('box', [0, 1.3, 0], [x, 0.14, z], 0.06, 0.012, [T_PINK, T_YEL, '#5C82F0', LIME, T_RED, LILAC][i])),
  ),
  sphere(0, 1.5, 0, 0.13, 0.13, 0.13, '#EDBE4F', { n: 5 }));

// ------------------------------------------------------------------------------------------- Flower Clock
{
  // A 45-degree grass bank (a gable roof laid on one side) with the clock face planted on its slope.
  const S = 1.24, C = [0, S * 0.354, 0.0], NY = 0.7071, NZ = 0.7071;
  const on = (u, v, lift = 0.02) => [C[0] + u, C[1] - v * NY + lift * NY, C[2] + v * NZ + lift * NZ];   // point on the face: u right, v down-slope
  const hand = (len, w, sp, c, across) => {
    const p = across ? on(len / 2, 0, 0.05) : on(0, len / 2, 0.06);
    return box(p[0], p[1], p[2], across ? len : w, 0.02, across ? w : len, c, { r: [45, 0, 0], anim: 'spin', ax: [0, NY, NZ], sp, pv: on(0, 0, 0.05) });
  };
  D('petalia_flower_clock', 'Flower Clock', 'deco', 'schedule', 'Ten thousand flowers and two very patient hands. Keeps perfect time, give or take the odd bee sitting on the minute hand.',
    { cost: 2400, unlock: 12, shape: 'circle', w: 1.6, appeal: 6 },
    roof(0, C[1], 0, S, S / 2, 1.2, '#6AA544', { r: [0, -90, 135] }),
    cyl(...on(0, 0, 0.005), 1.1, 0.03, 1.1, '#CDEB78', { n: 12, r: [45, 0, 0] }),
    torus(...on(0, 0, 0.0), 1.12, 0.07, 1.12, T_PINK, { n: 8, r: [45, 0, 0] }),
    [[0, -0.42, T_RED], [0.42, 0, T_YEL], [0, 0.42, T_RED], [-0.42, 0, T_YEL]].map(([u, v, c]) => box(...on(u, v, 0.0), 0.12, 0.06, 0.12, c, { r: [45, 0, 0] })),
    hand(0.44, 0.06, 6, '#2E2A3A'), hand(0.3, 0.08, 0.5, '#2E2A3A', true),
    sphere(...on(0, 0, 0.04), 0.1, 0.06, 0.1, '#EDBE4F', { n: 4, r: [45, 0, 0] }),
    sphere(-0.36, -0.03, 0.5, 0.3, 0.2, 0.24, T_RED, { n: 5, sway: 0.3 }), sphere(0.36, -0.03, 0.5, 0.3, 0.2, 0.24, T_YEL, { n: 5, sway: 0.3 }));
}

export default list;
