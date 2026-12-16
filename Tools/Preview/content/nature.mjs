// Planet Resort — wild scatter. Thousands are GPU-instanced, so: ≤ 5 parts and ≤ 140 triangles each.
// Triangle costs: box 12, pyramid 6, cyl n → 4n (cone 3n), sphere n → n × max(3, n/2) × 2.
import { box, cyl, cone, sphere, dome, pyr, flat } from './lib.mjs';

const list = [];
function W(id, name, appeal, ...parts) {
  list.push({ id, name, cat: 'nature', wild: true, tint: false, shape: 'circle', w: 0.5, appeal, parts: flat(parts) });
}
const TRUNK = '#9A6B43', TRUNK2 = '#B98A5A', ROCK = '#9C9690', ROCK2 = '#8A847E';
const frond = (x, y, a, c, len = 0.46, droop = 112) => box(x, y, 0, 0.16, len, 0.05, c, { taper: 0.75, r: [droop, a, 0], sway: 0.7 });

// ---- tropical
W('wild_palm', 'Wild Palm', 0.3,
  cyl(0.04, 0, 0, 0.11, 0.86, 0.11, TRUNK2, { n: 5, taper: 0.3, r: [0, 0, 6] }),
  frond(-0.05, 0.84, 20, 'leaf'), frond(-0.05, 0.84, 110, 'leafdark'), frond(-0.05, 0.84, 200, 'leaf'), frond(-0.05, 0.84, 290, 'leafdark'));
W('wild_palm_short', 'Dwarf Palm', 0.3,
  cyl(0, 0, 0, 0.13, 0.4, 0.13, TRUNK2, { n: 5, taper: 0.3 }),
  frond(0, 0.38, 0, 'leaf', 0.4, 104), frond(0, 0.38, 120, 'leafdark', 0.4, 104), frond(0, 0.38, 240, 'leaf', 0.4, 104),
  sphere(0, 0.3, 0, 0.2, 0.18, 0.2, 'leafdark', { n: 5, sway: 0.5 }));
W('wild_tree', 'Puffball Tree', 0.3,
  cyl(0, 0, 0, 0.12, 0.42, 0.12, TRUNK, { n: 5 }),
  sphere(0, 0.3, 0, 0.6, 0.55, 0.6, 'leafdark', { n: 7, sway: 0.4 }),
  sphere(0.1, 0.56, 0.05, 0.4, 0.38, 0.4, 'leaf', { n: 6, sway: 0.6 }));
W('wild_broadleaf', 'Umbrella Tree', 0.3,
  cyl(0, 0, 0, 0.14, 0.6, 0.14, TRUNK, { n: 5, taper: 0.3 }),
  sphere(0, 0.5, 0, 0.9, 0.36, 0.9, '#4FA35C', { n: 7, sway: 0.4 }),
  sphere(-0.08, 0.7, 0.06, 0.56, 0.28, 0.56, '#6FC46E', { n: 6, sway: 0.6 }));
W('wild_bush', 'Bush', 0.15,
  sphere(0, -0.05, 0, 0.42, 0.32, 0.42, 'leafdark', { n: 6, sway: 0.3 }),
  sphere(0.1, 0.08, 0.05, 0.28, 0.24, 0.28, 'leaf', { n: 5, sway: 0.4 }));
W('wild_fern', 'Fern', 0.15,
  [0, 72, 144, 216, 288].map((a, i) => box(0, 0.02, 0, 0.13, 0.34, 0.03, i % 2 ? 'leaf' : 'leafdark', { taper: 0.8, r: [62, a, 0], sway: 0.6 })));
W('wild_flowers', 'Wildflowers', 0.35,
  sphere(0, -0.02, 0, 0.36, 0.1, 0.36, 'leaf', { n: 5 }),
  sphere(0.1, 0.04, 0.06, 0.13, 0.11, 0.13, 'pink', { n: 5, sway: 0.4 }), sphere(-0.1, 0.04, 0.05, 0.12, 0.1, 0.12, 'yellow', { n: 5, sway: 0.4 }),
  sphere(0, 0.05, -0.1, 0.13, 0.11, 0.13, 'white', { n: 5, sway: 0.4 }));
W('wild_flowers_blue', 'Bluebells', 0.35,
  sphere(0, -0.02, 0, 0.34, 0.1, 0.34, 'leafdark', { n: 5 }),
  sphere(0.09, 0.04, 0.05, 0.12, 0.12, 0.12, '#7C9CF5', { n: 5, sway: 0.4 }), sphere(-0.09, 0.04, 0.06, 0.12, 0.11, 0.12, '#B79CF2', { n: 5, sway: 0.4 }),
  sphere(0.01, 0.05, -0.1, 0.12, 0.12, 0.12, '#7C9CF5', { n: 5, sway: 0.4 }));
W('wild_shell', 'Seashell', 0.2,
  sphere(0, -0.03, 0, 0.2, 0.12, 0.16, '#FFD9C7', { n: 5 }), cone(0.06, 0.0, 0, 0.1, 0.14, 0.1, '#FFB8A8', { n: 5, r: [0, 0, -70] }));
W('wild_starfish', 'Starfish', 0.2,
  [0, 72, 144, 216, 288].map(a => box(0, 0.0, 0, 0.07, 0.16, 0.035, '#FF8A66', { taper: 0.8, r: [90, a, 0] })));

// ---- rock
W('wild_rock', 'Rock', 0,
  sphere(0, -0.08, 0, 0.5, 0.36, 0.42, ROCK, { n: 5 }), sphere(0.2, -0.05, 0.1, 0.26, 0.2, 0.24, ROCK2, { n: 5 }));
W('wild_boulder', 'Boulder', 0,
  sphere(0, -0.12, 0, 0.8, 0.66, 0.7, ROCK2, { n: 6, r: [0, 30, 8] }), sphere(0.28, -0.08, 0.2, 0.4, 0.34, 0.36, ROCK, { n: 5 }), sphere(-0.3, -0.06, 0.12, 0.3, 0.22, 0.3, ROCK, { n: 5 }));
W('wild_pebbles', 'Pebbles', 0,
  sphere(0, -0.04, 0, 0.24, 0.14, 0.2, ROCK, { n: 5 }), sphere(0.2, -0.03, 0.08, 0.16, 0.1, 0.14, ROCK2, { n: 5 }), sphere(-0.12, -0.03, 0.16, 0.14, 0.09, 0.14, '#B5AEA6', { n: 5 }));

// ---- temperate + cold
W('wild_pine', 'Pine', 0.3,
  cyl(0, 0, 0, 0.11, 0.26, 0.11, TRUNK, { n: 5 }),
  cone(0, 0.18, 0, 0.62, 0.46, 0.62, '#3E8E6A', { n: 6, sway: 0.3 }), cone(0, 0.46, 0, 0.46, 0.42, 0.46, '#49A078', { n: 6, sway: 0.5 }), cone(0, 0.72, 0, 0.3, 0.4, 0.3, '#5BB58A', { n: 5, sway: 0.7 }));
W('wild_pine_snowy', 'Frosted Pine', 0.3,
  cyl(0, 0, 0, 0.11, 0.26, 0.11, '#7A5B46', { n: 5 }),
  cone(0, 0.18, 0, 0.62, 0.46, 0.62, '#4F8F86', { n: 6, sway: 0.3 }), cone(0, 0.46, 0, 0.46, 0.42, 0.46, '#7DB8AE', { n: 6, sway: 0.5 }), cone(0, 0.72, 0, 0.32, 0.4, 0.32, '#F4FAFF', { n: 5, sway: 0.7 }));
W('wild_dead_tree', 'Bare Tree', 0.1,
  cyl(0, 0, 0, 0.1, 0.56, 0.1, '#6B5B53', { n: 5, taper: 0.4 }),
  cyl(0, 0.34, 0, 0.05, 0.34, 0.05, '#6B5B53', { n: 4, taper: 0.6, r: [0, 0, 42] }), cyl(0, 0.26, 0, 0.05, 0.3, 0.05, '#6B5B53', { n: 4, taper: 0.6, r: [0, 0, -50] }),
  cyl(0, 0.4, 0, 0.04, 0.26, 0.04, '#6B5B53', { n: 4, taper: 0.6, r: [44, 0, 0] }));
W('wild_ice_spike', 'Ice Spike', 0.3,
  pyr(0, -0.04, 0, 0.3, 0.9, 0.3, '#BFE9FF', { e: 0.25, r: [0, 15, 5] }), pyr(0.16, -0.04, 0.08, 0.2, 0.5, 0.2, '#DFF6FF', { e: 0.25, r: [0, 40, -16] }),
  pyr(-0.14, -0.04, -0.04, 0.18, 0.38, 0.18, '#A6D8F5', { e: 0.25, r: [8, 0, 18] }));
W('wild_snow_rock', 'Snowy Rock', 0,
  sphere(0, -0.08, 0, 0.52, 0.38, 0.44, '#8E97A6', { n: 5 }), sphere(0, 0.08, 0, 0.42, 0.2, 0.36, '#F4FAFF', { n: 5 }));
W('wild_snow_bush', 'Frostberry', 0.2,
  sphere(0, -0.05, 0, 0.4, 0.3, 0.4, '#6FA8A0', { n: 6, sway: 0.3 }), sphere(0.02, 0.1, 0, 0.3, 0.16, 0.3, '#F4FAFF', { n: 5 }),
  sphere(0.14, 0.08, 0.1, 0.09, 0.09, 0.09, 'red', { n: 4 }), sphere(-0.12, 0.06, 0.12, 0.09, 0.09, 0.09, 'red', { n: 4 }));

W('wild_autumn_tree', 'Amberleaf', 0.35,
  cyl(0, 0, 0, 0.12, 0.42, 0.12, '#6B4A3A', { n: 5 }),
  sphere(0, 0.3, 0, 0.62, 0.56, 0.62, '#E0762B', { n: 7, sway: 0.4 }),
  sphere(0.1, 0.56, 0.05, 0.4, 0.38, 0.4, '#F2A93B', { n: 6, sway: 0.6 }));
W('wild_maple', 'Crimson Maple', 0.4,
  cyl(0, 0, 0, 0.13, 0.5, 0.13, '#5A3B32', { n: 5, taper: 0.3 }),
  sphere(0, 0.4, 0, 0.8, 0.44, 0.8, '#B8336A', { n: 7, sway: 0.4 }),
  sphere(-0.06, 0.64, 0.04, 0.5, 0.34, 0.5, '#E0527A', { n: 6, sway: 0.6 }));
W('wild_golden_grass', 'Golden Grass', 0.15,
  [0, 120, 240].map((a, i) => box(0, 0.0, 0, 0.1, 0.36, 0.03, i % 2 ? '#E9C04A' : '#D9A83A', { taper: 0.85, r: [28, a, 0], sway: 0.7 })),
  box(0, 0, 0, 0.09, 0.42, 0.03, '#F2D36B', { taper: 0.85, sway: 0.7 }));

// ---- spring (Petalia)
W('wild_blossom', 'Blossom Tree', 0.45,
  cyl(0, 0, 0, 0.12, 0.48, 0.12, '#5A4038', { n: 5, taper: 0.3, r: [0, 0, 4] }),
  sphere(0, 0.34, 0, 0.66, 0.5, 0.66, '#F4A9C8', { n: 7, sway: 0.4 }),
  sphere(0.12, 0.58, 0.04, 0.42, 0.34, 0.42, '#FFCFE2', { n: 6, sway: 0.6 }),
  sphere(-0.16, 0.5, 0.12, 0.28, 0.24, 0.28, '#FFF1F6', { n: 5, sway: 0.5 }));
W('wild_bamboo', 'Bamboo', 0.3,
  [[-0.08, 0.02, 0.86, 4, '#7FBF5A'], [0.07, -0.05, 1.04, -3, '#6AAE4C'], [0.01, 0.09, 0.7, -7, '#8ED06A']]
    .map(([x, z, h, a, c]) => cyl(x, 0, z, 0.07, h, 0.07, c, { n: 4, r: [0, 0, a], sway: 0.3 })),
  box(0.05, 0.78, -0.05, 0.12, 0.3, 0.03, 'leaf', { taper: 0.8, r: [60, 40, 0], sway: 0.7 }),
  box(-0.06, 0.62, 0.04, 0.12, 0.28, 0.03, 'leafdark', { taper: 0.8, r: [60, 220, 0], sway: 0.7 }));

// ---- reef (Coralline Reach)
W('wild_coral', 'Branch Coral', 0.4,
  sphere(0, -0.06, 0, 0.36, 0.24, 0.32, '#E8806E', { n: 5 }),
  cyl(0, 0.08, 0, 0.1, 0.56, 0.1, '#FF8A70', { n: 4, taper: 0.5, r: [0, 0, 14], sway: 0.2 }),
  cyl(0, 0.06, 0, 0.09, 0.44, 0.09, '#FFA38A', { n: 4, taper: 0.5, r: [0, 0, -26], sway: 0.2 }),
  cyl(0, 0.06, 0, 0.08, 0.38, 0.08, '#FF7A66', { n: 4, taper: 0.5, r: [30, 0, 0], sway: 0.2 }),
  sphere(-0.13, 0.57, 0, 0.12, 0.12, 0.12, '#FFD3C4', { n: 4, e: 0.5 }));
W('wild_sea_fan', 'Sea Fan', 0.4,
  cyl(0, 0, 0, 0.07, 0.4, 0.07, '#8A4BA8', { n: 4, taper: 0.3 }),
  cyl(-0.05, 0.66, -0.03, 0.6, 0.05, 0.54, '#B865D8', { n: 8, r: [90, 0, 0], sway: 0.4 }),
  cyl(0.16, 0.48, 0.03, 0.34, 0.05, 0.32, '#E58AD6', { n: 6, r: [90, 0, 0], sway: 0.5 }));
W('wild_anemone', 'Sea Anemone', 0.35,
  sphere(0, -0.05, 0, 0.32, 0.22, 0.32, '#D9609E', { n: 5 }),
  [0, 90, 180, 270].map(a => cyl(0, 0.08, 0, 0.06, 0.26, 0.06, '#FF9CCB', { n: 4, taper: 0.5, r: [28, a, 0], sway: 0.8, e: 0.25 })));

// ---- lunar (Selenia)
W('wild_moon_rock', 'Moonstone', 0.1,
  sphere(0, -0.08, 0, 0.54, 0.38, 0.46, '#C3C7D8', { n: 5, r: [0, 20, 0] }),
  sphere(0.22, -0.05, 0.1, 0.26, 0.2, 0.24, '#A7ACC2', { n: 5 }),
  pyr(-0.12, 0.12, 0.08, 0.1, 0.18, 0.1, '#BFD4FF', { e: 0.6, r: [8, 25, 14] }));
W('wild_moonflower', 'Moonflower', 0.5,
  cyl(0, 0, 0, 0.05, 0.4, 0.05, '#5E6E9E', { n: 4, r: [0, 0, -6], sway: 0.4 }),
  cone(0.04, 0.56, 0, 0.36, 0.2, 0.36, '#E9ECFF', { n: 6, r: [180, 0, 0], e: 0.55, sway: 0.5 }),
  sphere(0.04, 0.53, 0, 0.12, 0.1, 0.12, '#FFF3A8', { n: 4, e: 1, sway: 0.5 }),
  box(0, 0.03, 0, 0.13, 0.26, 0.03, '#7F95C8', { taper: 0.8, r: [72, 30, 0], sway: 0.4 }),
  box(0, 0.03, 0, 0.13, 0.26, 0.03, '#7F95C8', { taper: 0.8, r: [72, 210, 0], sway: 0.4 }));
W('wild_silver_tree', 'Silverbark', 0.45,
  cyl(0, 0, 0, 0.11, 0.52, 0.11, '#D8DCEA', { n: 5, taper: 0.3 }),
  sphere(0, 0.38, 0, 0.62, 0.46, 0.62, '#9FB4E8', { n: 6, sway: 0.4 }),
  sphere(0.08, 0.62, 0.04, 0.4, 0.32, 0.4, '#D2DDFF', { n: 5, sway: 0.6 }),
  sphere(-0.22, 0.5, 0.2, 0.1, 0.1, 0.1, '#9BF6FF', { n: 4, e: 1 }), sphere(0.26, 0.44, -0.14, 0.1, 0.1, 0.1, '#C9B8FF', { n: 4, e: 1 }));

// ---- dry + volcanic
W('wild_cactus', 'Cactus', 0.25,
  cyl(0, 0, 0, 0.18, 0.6, 0.18, '#5FAE6B', { n: 6, taper: 0.2 }),
  cyl(0.07, 0.3, 0, 0.1, 0.2, 0.1, '#6CBF78', { n: 5, r: [0, 0, -90] }), cyl(0.22, 0.28, 0, 0.1, 0.26, 0.1, '#6CBF78', { n: 5, taper: 0.3 }),
  cyl(-0.07, 0.2, 0, 0.09, 0.16, 0.09, '#6CBF78', { n: 5, r: [0, 0, 90] }), cyl(-0.19, 0.18, 0, 0.09, 0.2, 0.09, '#6CBF78', { n: 5, taper: 0.3 }));
W('wild_cactus_ball', 'Barrel Cactus', 0.25,
  sphere(0, -0.04, 0, 0.36, 0.34, 0.36, '#6CBF78', { n: 7 }), sphere(0, 0.26, 0, 0.12, 0.08, 0.12, 'pink', { n: 5 }));
W('wild_tumbleweed', 'Dry Scrub', 0.05,
  sphere(0, -0.02, 0, 0.36, 0.26, 0.36, '#C9A86A', { n: 5, sway: 0.5 }), sphere(0.12, 0.02, 0.1, 0.22, 0.18, 0.22, '#B8934F', { n: 5, sway: 0.5 }));
W('wild_mesa_rock', 'Sandstone Stack', 0,
  cyl(0, -0.04, 0, 0.5, 0.3, 0.44, '#C98A5A', { n: 6, taper: 0.15 }), cyl(0.03, 0.26, 0, 0.4, 0.22, 0.36, '#DFA06A', { n: 6, taper: 0.15 }), cyl(-0.02, 0.48, 0.02, 0.3, 0.16, 0.26, '#C98A5A', { n: 5, taper: 0.2 }));
W('wild_lava_rock', 'Lava Rock', 0.1,
  sphere(0, -0.08, 0, 0.56, 0.42, 0.48, '#3B3540', { n: 5 }), sphere(0.2, -0.05, 0.12, 0.28, 0.22, 0.26, '#4A424F', { n: 5 }),
  box(-0.02, 0.1, 0.16, 0.3, 0.05, 0.05, '#FF7A2E', { e: 1, r: [0, 25, 20] }), box(0.02, 0.26, 0, 0.05, 0.05, 0.26, '#FFB03A', { e: 1, r: [10, 20, 0] }));
W('wild_ember_bush', 'Emberthorn', 0.3,
  cyl(0, 0, 0, 0.06, 0.26, 0.06, '#3B3540', { n: 4 }),
  sphere(0, 0.14, 0, 0.36, 0.3, 0.36, '#C8452E', { n: 6, sway: 0.4 }), sphere(0.08, 0.3, 0.04, 0.2, 0.18, 0.2, '#FF9A3D', { n: 5, sway: 0.5, e: 0.4 }));

// ---- alien
W('wild_mushroom', 'Toadstool', 0.3,
  cyl(0, 0, 0, 0.12, 0.26, 0.12, '#FFF3D6', { n: 5, taper: 0.2 }), dome(0, 0.22, 0, 0.44, 0.22, 0.44, 'red', { n: 7 }),
  sphere(0.1, 0.34, 0.06, 0.09, 0.05, 0.09, 'white', { n: 4 }), sphere(-0.1, 0.32, -0.04, 0.08, 0.05, 0.08, 'white', { n: 4 }));
W('wild_glowshroom', 'Glowcap', 0.5,
  cyl(0, 0, 0, 0.16, 0.6, 0.16, '#E9DDF7', { n: 5, taper: 0.35 }), dome(0, 0.52, 0, 0.74, 0.3, 0.74, '#9B6DDE', { n: 7, e: 0.5 }),
  cyl(0, 0.5, 0, 0.6, 0.03, 0.6, '#7DF9FF', { n: 7, e: 1 }),
  cyl(0.22, 0, 0.1, 0.08, 0.26, 0.08, '#E9DDF7', { n: 4 }), dome(0.22, 0.22, 0.1, 0.3, 0.14, 0.3, '#C59BFF', { n: 5, e: 0.5 }));
W('wild_crystal', 'Crystal Outcrop', 0.5,
  pyr(0, -0.03, 0, 0.2, 0.62, 0.2, '#B5A1FF', { e: 0.7, r: [0, 20, 4] }), pyr(0.14, -0.03, 0.05, 0.16, 0.4, 0.16, '#9BF6FF', { e: 0.7, r: [0, 50, -18] }),
  pyr(-0.13, -0.03, -0.03, 0.14, 0.32, 0.14, '#D4A5FF', { e: 0.7, r: [6, 10, 20] }), sphere(0, -0.08, 0, 0.44, 0.2, 0.4, ROCK2, { n: 5 }));
W('wild_bulb', 'Lantern Bulb', 0.5,
  cyl(0, 0, 0, 0.07, 0.52, 0.07, '#6C5B9E', { n: 4, taper: 0.3, r: [0, 0, 8] }),
  sphere(-0.07, 0.46, 0, 0.3, 0.34, 0.3, '#FF8FD0', { n: 6, e: 0.8, sway: 0.6 }),
  box(0, 0.02, 0, 0.12, 0.26, 0.03, '#58B8A6', { taper: 0.8, r: [55, 40, 0], sway: 0.5 }), box(0, 0.02, 0, 0.12, 0.26, 0.03, '#58B8A6', { taper: 0.8, r: [55, 220, 0], sway: 0.5 }));
W('wild_candy_tree', 'Candyfloss Tree', 0.4,
  cyl(0, 0, 0, 0.11, 0.5, 0.11, '#F7EDE2', { n: 5, taper: 0.2 }),
  sphere(0, 0.38, 0, 0.62, 0.5, 0.62, '#FF9EC8', { n: 7, sway: 0.4 }), sphere(0.12, 0.62, 0.04, 0.4, 0.36, 0.4, '#FFC6DE', { n: 6, sway: 0.6 }),
  sphere(-0.16, 0.52, 0.12, 0.3, 0.26, 0.3, '#B8F0E6', { n: 5, sway: 0.5 }));
W('wild_swirl_tree', 'Lollistalk', 0.4,
  cyl(0, 0, 0, 0.07, 0.6, 0.07, '#FFFFFF', { n: 4 }),
  cyl(0, 0.76, -0.05, 0.5, 0.1, 0.5, '#7BE0D2', { n: 8, r: [90, 0, 0], sway: 0.4 }),
  cyl(0, 0.76, -0.06, 0.32, 0.12, 0.32, '#FFE066', { n: 6, r: [90, 0, 0], sway: 0.4 }),
  cyl(0, 0.76, -0.07, 0.14, 0.14, 0.14, '#FF8FB8', { n: 5, r: [90, 0, 0], sway: 0.4 }));
W('wild_tentacle', 'Wiggleweed', 0.3,
  cyl(0, 0, 0, 0.14, 0.34, 0.14, '#58B8A6', { n: 5, taper: 0.2, r: [0, 0, 10] }), cyl(-0.06, 0.32, 0, 0.11, 0.3, 0.11, '#6CCDB9', { n: 5, taper: 0.3, r: [0, 0, -18], sway: 0.5 }),
  cyl(0.03, 0.6, 0, 0.08, 0.26, 0.08, '#8CE0CF', { n: 5, taper: 0.6, r: [0, 0, 26], sway: 0.8 }), sphere(-0.08, 0.8, 0, 0.12, 0.12, 0.12, '#FFE066', { n: 5, e: 0.8, sway: 0.8 }));
W('wild_glow_reed', 'Glow Reeds', 0.4,
  [[-0.08, 0, 0.5, 6], [0.06, 0.05, 0.64, -5], [0.02, -0.08, 0.4, 2]].map(([x, z, h, a]) => cyl(x, 0, z, 0.05, h, 0.05, '#3E7F8C', { n: 4, r: [0, 0, a], sway: 0.6 })),
  sphere(-0.13, 0.48, 0, 0.1, 0.14, 0.1, '#7DF9FF', { n: 4, e: 1, sway: 0.7 }), sphere(0.11, 0.62, 0.05, 0.1, 0.14, 0.1, '#9BFFD0', { n: 4, e: 1, sway: 0.7 }));
W('wild_night_tree', 'Duskwood', 0.4,
  cyl(0, 0, 0, 0.13, 0.5, 0.13, '#4A3F63', { n: 5, taper: 0.3 }),
  sphere(0, 0.36, 0, 0.7, 0.5, 0.7, '#2F7F86', { n: 6, sway: 0.4 }), sphere(0.1, 0.6, 0.05, 0.44, 0.36, 0.44, '#3FA39A', { n: 6, sway: 0.6 }),
  sphere(-0.2, 0.52, 0.2, 0.1, 0.1, 0.1, '#9BFFD0', { n: 4, e: 1 }), sphere(0.22, 0.44, -0.16, 0.1, 0.1, 0.1, '#7DF9FF', { n: 4, e: 1 }));

export default { buildings: list };
