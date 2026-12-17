// Planet Resort — placeable decorations (≤ 12 parts / 350 triangles each) and purchasable plants.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, beam, ring, grp, flat, mirror, scaled } from './lib.mjs';

const list = [];
/** stats.k (optional) shrinks an item authored at "hero" size down to miniature scale. */
function D(id, name, cat, icon, desc, stats, ...parts) {
  const { k = 1, ...rest } = stats;
  const r2 = v => Math.round(v * 100) / 100;
  if (rest.w) rest.w = r2(rest.w * k);
  if (rest.d) rest.d = r2(rest.d * k);
  list.push({ id, name, cat, icon, desc, tint: false, ...rest, parts: k === 1 ? flat(parts) : scaled(k, parts) });
}
const TRUNK = '#9A6B43', TRUNK2 = '#B98A5A', ROCK = '#9C9690', ROCK2 = '#8A847E', SOIL = '#8A5A3C';
const GOLD = '#EDBE4F', GOLD2 = '#D49F33', MARBLE = '#F4F1EA', MARBLE2 = '#E2DCCF', CRY = '#BFF4FF', SPRAY = '#DFF6FF';

// ------------------------------------------------------------------------------------------- lighting
D('street_lamp', 'Glow Lamp', 'deco', 'light', 'Keeps the night-time shin-barking to a minimum.',
  { cost: 30, unlock: 1, shape: 'circle', w: 0.4, appeal: 0.8 },
  cyl(0, 0, 0, 0.16, 0.06, 0.16, 'dark', { n: 6 }), cyl(0, 0.06, 0, 0.05, 0.6, 0.05, 'dark', { n: 5 }),
  cyl(0, 0.64, 0, 0.14, 0.03, 0.14, 'dark', { n: 6 }),
  sphere(0, 0.66, 0, 0.2, 0.2, 0.2, 'glow', { e: 1, n: 8 }), cone(0, 0.83, 0, 0.16, 0.08, 0.16, 'dark', { n: 6 }));

D('tiki_torch', 'Tiki Torch', 'deco', 'local_fire_department', 'Ambient lighting with a small but exciting chance of singed eyebrows.',
  { cost: 45, unlock: 2, shape: 'circle', w: 0.36, appeal: 1 },
  cyl(0, 0, 0, 0.06, 0.62, 0.06, TRUNK, { n: 5 }), cyl(0, 0.36, 0, 0.08, 0.05, 0.08, 'red', { n: 5 }),
  cone(0, 0.78, 0, 0.18, 0.2, 0.18, '#C9A66B', { n: 6, r: [180, 0, 0] }),
  cone(0, 0.76, 0, 0.14, 0.26, 0.14, 'orange', { n: 5, e: 1, anim: 'pulse', sp: 2, amp: 0.2 }),
  cone(0, 0.77, 0, 0.07, 0.16, 0.07, 'yellow', { n: 4, e: 1 }));

D('ufo_lamp', 'Hover Lamp', 'deco', 'flare', 'A tiny flying saucer on a stick. The stick is to stop it leaving.',
  { cost: 220, unlock: 13, shape: 'circle', w: 0.5, appeal: 2 },
  cyl(0, 0, 0, 0.18, 0.05, 0.18, 'metal', { n: 6 }), cyl(0, 0.05, 0, 0.03, 0.6, 0.03, 'metal', { n: 4 }),
  grp(1, [0, 0.7, 0], { anim: 'bob', sp: 0.5, amp: 0.04 },
    sphere(0, 0.66, 0, 0.46, 0.12, 0.46, 'grey', { n: 8 }), dome(0, 0.74, 0, 0.22, 0.12, 0.22, 'teal', { n: 6, e: 0.9 }),
    cone(0, 0.66, 0, 0.3, 0.3, 0.3, 'glow', { n: 6, e: 0.9, r: [180, 0, 0] })));

// ------------------------------------------------------------------------------------------- furniture
D('bench', 'Park Bench', 'deco', 'chair', "For sitting, resting and loudly reviewing other people's ice creams.",
  { cost: 35, unlock: 1, w: 0.8, d: 0.4, appeal: 0.6, k: 0.8 },
  mirror(box(0.3, 0, 0, 0.06, 0.16, 0.3, 'dark')),
  box(0, 0.16, 0.03, 0.74, 0.05, 0.28, TRUNK2), box(0, 0.2, -0.13, 0.74, 0.24, 0.05, TRUNK2, { r: [-10, 0, 0] }));

D('picnic_table', 'Picnic Table', 'deco', 'table_restaurant', 'Seats six, or one family and their sandwiches.',
  { cost: 70, unlock: 3, w: 0.9, d: 0.9, appeal: 0.8, k: 0.78 },
  box(0, 0.26, 0, 0.84, 0.05, 0.42, TRUNK2), mirror(box(0.3, 0, 0, 0.06, 0.26, 0.5, TRUNK)),
  box(0, 0.13, 0.36, 0.84, 0.04, 0.16, TRUNK2), box(0, 0.13, -0.36, 0.84, 0.04, 0.16, TRUNK2),
  box(-0.1, 0.31, 0, 0.3, 0.012, 0.3, 'red', { r: [0, 20, 0] }), cyl(0.2, 0.31, 0.05, 0.1, 0.08, 0.1, 'white', { n: 6 }));

D('parasol_set', 'Parasol & Loungers', 'deco', 'beach_access', 'A patch of shade and two places to do nothing in it.',
  { cost: 90, unlock: 2, w: 1.0, d: 0.9, appeal: 1.2, tint: true },
  cyl(0, 0, 0, 0.05, 0.7, 0.05, 'wood', { n: 5 }), cone(0, 0.6, 0, 0.92, 0.24, 0.92, 'roof', { n: 8 }), sphere(0, 0.82, 0, 0.07, 0.07, 0.07, 'accent', { n: 5 }),
  mirror(box(0.3, 0, 0.06, 0.24, 0.1, 0.6, 'trim'), box(0.3, 0.1, -0.18, 0.24, 0.16, 0.05, 'trim', { r: [-25, 0, 0] }), box(0.3, 0.1, 0.1, 0.2, 0.02, 0.4, 'accent')));

D('hammock', 'Hammock', 'deco', 'airline_seat_flat', "Easy to get into. Getting out is tomorrow's problem.",
  { cost: 80, unlock: 3, w: 1.1, d: 0.4, appeal: 1 },
  mirror(cyl(0.48, 0, 0, 0.06, 0.5, 0.06, TRUNK, { n: 5, r: [0, 0, 8] })),
  grp(1, [0, 0.45, 0], { anim: 'swing', ax: [1, 0, 0], sp: 0.3, amp: 6 },
    sphere(0, 0.14, 0, 0.84, 0.14, 0.3, 'white', { n: 8 }), box(0, 0.2, 0, 0.6, 0.02, 0.24, 'red')));

D('bin', 'Hungry Bin', 'deco', 'delete', 'Shaped like a frog so that people feed it. It works on children and most adults.',
  { cost: 25, unlock: 1, shape: 'circle', w: 0.36, appeal: 0.3, k: 0.66 },
  cyl(0, 0, 0, 0.28, 0.26, 0.28, 'leaf', { n: 8 }), dome(0, 0.3, 0, 0.3, 0.14, 0.3, 'leaf', { n: 8 }),
  cyl(0, 0.25, 0, 0.3, 0.05, 0.3, 'black', { n: 8 }),
  mirror(sphere(0.08, 0.38, 0.06, 0.1, 0.1, 0.1, 'white', { n: 5 }), sphere(0.08, 0.41, 0.1, 0.05, 0.05, 0.05, 'black', { n: 4 })));

D('signpost', 'Signpost', 'deco', 'signpost', 'Points to the beach, the bar and "more beach". Accuracy not guaranteed.',
  { cost: 40, unlock: 2, shape: 'circle', w: 0.6, appeal: 0.6 },
  cyl(0, 0, 0, 0.06, 0.8, 0.06, TRUNK, { n: 5 }),
  box(0.1, 0.6, 0, 0.36, 0.1, 0.03, 'teal', { r: [0, 12, 0] }), box(-0.1, 0.46, 0, 0.36, 0.1, 0.03, 'pink', { r: [0, -20, 0] }),
  box(0.08, 0.32, 0, 0.34, 0.1, 0.03, 'yellow', { r: [0, 40, 0] }), sphere(0, 0.78, 0, 0.1, 0.1, 0.1, 'red', { n: 5 }));

D('telescope', 'Coin Telescope', 'deco', 'travel_explore', 'One coin for two minutes of looking at a slightly closer bit of sea.',
  { cost: 160, unlock: 7, shape: 'circle', w: 0.54, appeal: 1.5, k: 0.8 },
  cyl(0, 0, 0, 0.3, 0.05, 0.3, 'dark', { n: 8 }), cyl(0, 0.05, 0, 0.07, 0.38, 0.07, 'metal', { n: 6 }),
  grp(1, [0, 0.46, 0], { anim: 'swing', ax: [0, 1, 0], sp: 0.2, amp: 40 },
    cyl(0, 0.46, -0.16, 0.14, 0.36, 0.14, 'red', { n: 6, r: [72, 0, 0] }), cyl(0, 0.57, 0.18, 0.17, 0.05, 0.17, 'metal', { n: 6, r: [72, 0, 0] })),
  box(0, 0.2, 0.06, 0.1, 0.1, 0.06, 'yellow'));

// ------------------------------------------------------------------------------------------- water + fire
D('fire_pit', 'Fire Pit', 'deco', 'outdoor_grill', 'For toasting marshmallows and telling stories about the one that got away.',
  { cost: 120, unlock: 4, shape: 'circle', w: 0.8, appeal: 2, k: 0.8 },
  ring(6, 0.28, (x, z, a, i) => sphere(x, -0.04, z, 0.2, 0.16, 0.18, i % 2 ? ROCK : ROCK2, { n: 5, r: [0, a, 0] })),
  box(0, 0.02, 0, 0.34, 0.06, 0.07, TRUNK, { r: [0, 30, 0] }), box(0, 0.02, 0, 0.34, 0.06, 0.07, TRUNK, { r: [0, -40, 0] }),
  cone(0, 0.06, 0, 0.26, 0.4, 0.26, 'orange', { n: 5, e: 1, anim: 'pulse', sp: 2.2, amp: 0.18 }),
  cone(0.03, 0.07, 0.02, 0.14, 0.26, 0.14, 'yellow', { n: 4, e: 1 }));

D('fountain_small', 'Splash Fountain', 'deco', 'water_drop', 'Soothing to listen to, unless you have just had a large drink.',
  { cost: 260, unlock: 3, shape: 'circle', w: 1.0, appeal: 2.5 },
  cyl(0, 0, 0, 0.96, 0.16, 0.96, 'stone', { n: 10 }), cyl(0, 0.12, 0, 0.8, 0.07, 0.8, 'water', { n: 10, e: 0.35 }),
  cyl(0, 0.16, 0, 0.14, 0.34, 0.14, 'stone', { n: 6 }), cyl(0, 0.5, 0, 0.44, 0.06, 0.44, 'stone', { n: 8, taper: 0.3, r: [180, 0, 0] }),
  dome(0, 0.5, 0, 0.36, 0.1, 0.36, 'water', { n: 8, e: 0.4 }),
  cone(0, 0.52, 0, 0.1, 0.34, 0.1, '#DFF6FF', { n: 5, e: 0.5, anim: 'pulse', sp: 1.2, amp: 0.25 }));

D('fountain_grand', 'Triple-Tier Fountain', 'deco', 'water', 'Three tiers of cascading water. The planning committee wanted four. Budget said two.',
  { cost: 900, unlock: 7, shape: 'circle', w: 1.8, appeal: 5 },
  cyl(0, 0, 0, 1.76, 0.2, 1.76, 'stone', { n: 10 }), cyl(0, 0.15, 0, 1.54, 0.08, 1.54, 'water', { n: 10, e: 0.35 }),
  cyl(0, 0.2, 0, 0.26, 0.4, 0.26, 'stone', { n: 6 }),
  cyl(0, 0.66, 0, 0.96, 0.1, 0.96, 'stone', { n: 8, taper: 0.4, r: [180, 0, 0] }), cyl(0, 0.64, 0, 0.84, 0.04, 0.84, 'water', { n: 8, e: 0.35 }),
  cyl(0, 0.66, 0, 0.16, 0.3, 0.16, 'stone', { n: 6 }),
  cyl(0, 1.02, 0, 0.5, 0.08, 0.5, 'stone', { n: 8, taper: 0.4, r: [180, 0, 0] }), dome(0, 1.0, 0, 0.4, 0.1, 0.4, 'water', { n: 8, e: 0.4 }),
  cone(0, 1.04, 0, 0.12, 0.44, 0.12, '#DFF6FF', { n: 5, e: 0.5, anim: 'pulse', sp: 1.1, amp: 0.25 }),
  ring(3, 0.56, (x, z) => cone(x, 0.2, z, 0.08, 0.3, 0.08, '#DFF6FF', { n: 4, e: 0.5 }), 30));

D('bird_bath', 'Bird Bath', 'deco', 'emoji_nature', 'A spa for birds. They do not tip.',
  { cost: 90, unlock: 3, shape: 'circle', w: 0.5, appeal: 1.2, k: 0.78 },
  cyl(0, 0, 0, 0.26, 0.05, 0.26, 'stone', { n: 6 }), cyl(0, 0.05, 0, 0.1, 0.36, 0.1, 'stone', { n: 6 }),
  cyl(0, 0.5, 0, 0.46, 0.1, 0.46, 'stone', { n: 8, taper: 0.4, r: [180, 0, 0] }), cyl(0, 0.48, 0, 0.38, 0.03, 0.38, 'water', { n: 8, e: 0.3 }),
  grp(1, [0.12, 0.5, 0.02], { anim: 'bob', sp: 1.2, amp: 0.015 },
    sphere(0.12, 0.5, 0.02, 0.13, 0.11, 0.1, 'blue', { n: 5 }), sphere(0.17, 0.58, 0.02, 0.07, 0.07, 0.07, 'blue', { n: 5 }),
    cone(0.2, 0.61, 0.02, 0.03, 0.06, 0.03, 'orange', { n: 4, r: [0, 0, -90] })));

D('koi_pond', 'Koi Pond', 'deco', 'set_meal', 'The fish are purely ornamental. Please inform the chef.',
  { cost: 340, unlock: 5, shape: 'circle', w: 1.4, appeal: 3 },
  cyl(0, 0, 0, 1.36, 0.06, 1.2, 'stone', { n: 12 }), cyl(0, 0.03, 0, 1.16, 0.045, 1.0, 'water', { n: 12, e: 0.35 }),
  sphere(-0.46, -0.03, -0.3, 0.3, 0.24, 0.26, ROCK, { n: 5 }), sphere(0.46, -0.03, 0.3, 0.24, 0.2, 0.24, ROCK2, { n: 5 }),
  cyl(-0.2, 0.076, 0.24, 0.24, 0.012, 0.24, 'leaf', { n: 6 }), cyl(0.3, 0.076, -0.2, 0.18, 0.012, 0.18, 'leafdark', { n: 6 }),
  sphere(-0.2, 0.08, 0.24, 0.1, 0.09, 0.1, 'pink', { n: 5 }),
  grp(1, [0, 0.08, 0], { anim: 'spin', sp: 22 },
    sphere(0.3, 0.062, 0.1, 0.08, 0.03, 0.22, 'orange', { n: 5 }), sphere(-0.28, 0.062, -0.08, 0.07, 0.03, 0.2, 'white', { n: 5 }), sphere(0.02, 0.062, -0.34, 0.2, 0.03, 0.07, 'red', { n: 5 })));

// ------------------------------------------------------------------------------------------- statues
D('statue_flamingo', 'Flamingo of Unusual Size', 'deco', 'cruelty_free', 'Nine feet of pink plastic dignity.',
  { cost: 240, unlock: 4, shape: 'circle', w: 0.9, appeal: 2.5 },
  cyl(0, 0, 0, 0.5, 0.05, 0.5, 'stone', { n: 8 }),
  cyl(0.03, 0.05, 0, 0.035, 0.56, 0.035, 'pink', { n: 4 }), cyl(-0.05, 0.3, 0, 0.035, 0.3, 0.035, 'pink', { n: 4, r: [0, 0, -50] }),
  sphere(0, 0.56, 0, 0.3, 0.3, 0.44, 'pink', { n: 6 }), cone(0, 0.74, -0.22, 0.14, 0.2, 0.1, '#FF6FA0', { n: 4, r: [-60, 0, 0] }),
  cyl(0, 0.76, 0.14, 0.07, 0.42, 0.07, 'pink', { n: 5, r: [12, 0, 0] }),
  sphere(0, 1.12, 0.22, 0.16, 0.16, 0.18, 'pink', { n: 6 }), cone(0, 1.2, 0.3, 0.07, 0.16, 0.07, 'black', { n: 4, r: [120, 0, 0] }));

D('statue_gnome', 'Colossal Gnome', 'deco', 'emoji_events', 'He watches the resort. He judges the resort. He says nothing.',
  { cost: 420, unlock: 6, shape: 'circle', w: 0.9, appeal: 3.5 },
  cyl(0, 0, 0, 0.8, 0.08, 0.8, 'stone', { n: 8 }),
  mirror(sphere(0.14, 0.06, 0.1, 0.22, 0.14, 0.3, '#5B4636', { n: 5 })),
  cyl(0, 0.14, 0, 0.56, 0.44, 0.48, 'blue', { n: 8, taper: 0.15 }), cyl(0, 0.3, 0, 0.6, 0.07, 0.52, '#5B4636', { n: 8 }),
  sphere(0, 0.56, 0, 0.44, 0.4, 0.42, '#F2C9A0', { n: 7 }),
  cone(0, 0.74, 0.14, 0.36, 0.4, 0.2, 'white', { n: 5, r: [180, 0, 0] }), sphere(0, 0.72, 0.21, 0.1, 0.1, 0.1, '#E8A58A', { n: 5 }),
  cone(0, 0.86, 0, 0.46, 0.6, 0.46, 'red', { n: 7, r: [0, 0, 6] }));

D('statue_duck', 'Golden Duck', 'deco', 'military_tech', 'Awarded to ourselves, by ourselves, for outstanding services to ducks.',
  { cost: 800, unlock: 9, shape: 'circle', w: 1.0, appeal: 4.5 },
  cyl(0, 0, 0, 0.9, 0.12, 0.9, 'stone', { n: 8 }), cyl(0, 0.12, 0, 0.66, 0.16, 0.66, 'white', { n: 8, taper: 0.1 }),
  box(0, 0.16, 0.335, 0.3, 0.08, 0.02, '#EDBE4F'),
  sphere(0, 0.26, -0.04, 0.52, 0.42, 0.66, '#EDBE4F', { n: 8 }), cone(0, 0.48, -0.34, 0.24, 0.22, 0.12, '#EDBE4F', { n: 4, r: [-50, 0, 0] }),
  sphere(0, 0.56, 0.16, 0.36, 0.34, 0.36, '#EDBE4F', { n: 7 }), sphere(0, 0.64, 0.34, 0.2, 0.08, 0.16, '#E88B2E', { n: 5 }),
  mirror(sphere(0.1, 0.76, 0.28, 0.06, 0.06, 0.06, 'black', { n: 4 })));

D('sculpture_modern', 'Untitled No. 7', 'deco', 'category', 'Modern art. Nobody knows what it is, but it was very expensive, so it must be good.',
  { cost: 650, unlock: 8, shape: 'circle', w: 0.9, appeal: 4 },
  cyl(0, 0, 0, 0.8, 0.1, 0.8, 'dark', { n: 8 }),
  box(-0.08, 0.1, 0, 0.14, 0.9, 0.14, 'red', { r: [0, 20, 14] }),
  grp(1, [0, 0.9, 0], { anim: 'spin', sp: 24 },
    torus(0.05, 0.8, 0, 0.6, 0.1, 0.6, 'yellow', { n: 10, r: [62, 0, 20] }),
    sphere(0.1, 1.08, 0.05, 0.28, 0.28, 0.28, 'blue', { n: 6 })),
  pyr(0.22, 0.1, 0.16, 0.24, 0.34, 0.24, 'teal'));

D('snowman', 'Eternal Snowman', 'deco', 'ac_unit', 'Refrigerated from the inside. Do not ask about the electricity bill.',
  { cost: 300, unlock: 9, shape: 'circle', w: 1.0, appeal: 2.5, k: 0.85 },
  sphere(0, -0.03, 0, 0.56, 0.5, 0.56, 'white', { n: 7 }), sphere(0, 0.38, 0, 0.42, 0.38, 0.42, 'white', { n: 7 }), sphere(0, 0.68, 0, 0.3, 0.28, 0.3, 'white', { n: 7 }),
  cone(0, 0.82, 0.12, 0.06, 0.16, 0.06, 'orange', { n: 4, r: [90, 0, 0] }),
  cyl(0, 0.93, 0, 0.3, 0.03, 0.3, 'black', { n: 6 }), cyl(0, 0.95, 0, 0.2, 0.16, 0.2, 'black', { n: 6 }),
  torus(0, 0.63, 0, 0.36, 0.08, 0.36, 'red', { n: 7 }),
  cyl(0.18, 0.52, 0, 0.03, 0.34, 0.03, '#5B4636', { n: 4, r: [0, 0, -60] }), cyl(-0.18, 0.52, 0, 0.03, 0.34, 0.03, '#5B4636', { n: 4, r: [0, 0, 60] }));

D('sandcastle', 'Sandcastle', 'deco', 'castle', 'Structurally unsound, emotionally essential.',
  { cost: 50, unlock: 2, shape: 'circle', w: 0.7, appeal: 1.2, k: 0.72 },
  cyl(0, 0, 0, 0.64, 0.1, 0.64, 'sand', { n: 8, taper: 0.15 }), box(0, 0.1, 0, 0.3, 0.22, 0.3, '#E6CF95'),
  ring(4, 0.2, (x, z) => [cyl(x, 0.08, z, 0.16, 0.26, 0.16, 'sand', { n: 6 }), cone(x, 0.34, z, 0.18, 0.12, 0.18, '#E6CF95', { n: 6 })], 45),
  cyl(0, 0.32, 0, 0.015, 0.22, 0.015, 'dark', { n: 4 }), box(0.05, 0.47, 0, 0.1, 0.06, 0.01, 'red', { anim: 'sway', sp: 0.8, amp: 0.05 }));

// ------------------------------------------------------------------------------------------- gardens
D('flower_bed', 'Flower Bed', 'deco', 'local_florist', 'Smells terrific. Do not ask what the fertiliser is.',
  { cost: 25, unlock: 1, shape: 'circle', w: 0.8, appeal: 1.5 },
  cyl(0, 0, 0, 0.76, 0.07, 0.76, SOIL, { n: 10 }), sphere(0, 0.02, 0, 0.6, 0.14, 0.6, 'leaf', { n: 7 }),
  sphere(0.18, 0.06, 0.12, 0.2, 0.15, 0.2, 'pink', { n: 5, sway: 0.3 }), sphere(-0.18, 0.06, 0.12, 0.19, 0.15, 0.19, 'yellow', { n: 5, sway: 0.3 }),
  sphere(0, 0.06, -0.2, 0.2, 0.16, 0.2, 'purple', { n: 5, sway: 0.3 }), sphere(0, 0.1, 0.02, 0.16, 0.14, 0.16, 'white', { n: 5, sway: 0.3 }),
  sphere(0.2, 0.05, -0.12, 0.15, 0.12, 0.15, 'orange', { n: 5, sway: 0.3 }), sphere(-0.2, 0.05, -0.12, 0.15, 0.12, 0.15, 'red', { n: 5, sway: 0.3 }));

D('tulip_row', 'Tulip Row', 'deco', 'filter_vintage', 'A regimented line of tulips. They were told to grow in formation and they did.',
  { cost: 45, unlock: 3, w: 1.0, d: 0.36, appeal: 1.6 },
  box(0, 0, 0, 0.98, 0.07, 0.32, SOIL), box(0, 0.06, 0, 0.9, 0.08, 0.2, 'leaf'),
  [-0.36, -0.18, 0, 0.18, 0.36].map((x, i) => sphere(x, 0.14, (i % 2) * 0.05 - 0.025, 0.12, 0.17, 0.12, ['red', 'yellow', 'pink', 'white', 'orange'][i], { n: 5, sway: 0.4 })));

D('planter', 'Stone Planter', 'deco', 'yard', 'A plant in a pot. Revolutionary.',
  { cost: 40, unlock: 2, shape: 'circle', w: 0.52, appeal: 1, k: 0.8 },
  cyl(0, 0.26, 0, 0.46, 0.26, 0.46, 'stone', { n: 8, taper: 0.28, r: [180, 0, 0] }),
  cyl(0, 0.24, 0, 0.5, 0.05, 0.5, 'white', { n: 8 }),
  sphere(0, 0.22, 0, 0.42, 0.36, 0.42, 'leaf', { n: 6, sway: 0.3 }), sphere(0.1, 0.44, 0.05, 0.14, 0.12, 0.14, 'pink', { n: 5, sway: 0.4 }), sphere(-0.1, 0.42, -0.06, 0.12, 0.1, 0.12, 'white', { n: 5, sway: 0.4 }));

D('hedge', 'Hedge', 'nature', 'grass', 'Neat, green and excellent for hiding the bins.',
  { cost: 30, unlock: 2, w: 1.0, d: 0.4, appeal: 0.8 },
  box(0, 0, 0, 0.98, 0.36, 0.34, 'leafdark', { taper: 0.12 }), box(0, 0.34, 0, 0.88, 0.07, 0.26, 'leaf'));

D('topiary_ball', 'Topiary Lollipops', 'nature', 'park', 'Three perfect spheres. The gardener measures them. With callipers.',
  { cost: 110, unlock: 3, shape: 'circle', w: 0.6, appeal: 1.8 },
  cyl(0, 0, 0, 0.4, 0.14, 0.4, 'stone', { n: 6 }), cyl(0, 0.14, 0, 0.06, 0.9, 0.06, TRUNK, { n: 5 }),
  sphere(0, 0.2, 0, 0.5, 0.42, 0.5, 'leafdark', { n: 7 }), sphere(0, 0.62, 0, 0.36, 0.3, 0.36, 'leaf', { n: 7 }), sphere(0, 0.92, 0, 0.24, 0.22, 0.24, 'leafdark', { n: 6 }));

D('topiary_dino', 'Topiary T-Rex', 'nature', 'pets', 'Clipped from a single hedge by a gardener with a vision and no supervision.',
  { cost: 480, unlock: 7, w: 1.3, d: 0.6, appeal: 4 },
  cyl(0.05, 0, 0.14, 0.16, 0.34, 0.2, 'leafdark', { n: 5 }), cyl(0.05, 0, -0.14, 0.16, 0.34, 0.2, 'leafdark', { n: 5 }),
  sphere(0, 0.26, 0, 0.7, 0.46, 0.44, 'leaf', { n: 7, r: [0, 0, 20] }),
  cone(-0.22, 0.5, 0, 0.3, 0.44, 0.26, 'leaf', { n: 5, r: [0, 0, 105] }),
  sphere(0.36, 0.66, 0, 0.44, 0.3, 0.3, 'leaf', { n: 6 }), box(0.5, 0.66, 0, 0.2, 0.04, 0.24, 'leafdark'),
  sphere(0.4, 0.86, 0.11, 0.07, 0.07, 0.07, 'white', { n: 4 }), sphere(0.4, 0.86, -0.11, 0.07, 0.07, 0.07, 'white', { n: 4 }),
  box(0.3, 0.5, 0.2, 0.14, 0.05, 0.05, 'leafdark', { r: [0, 0, -30] }), box(0.3, 0.5, -0.2, 0.14, 0.05, 0.05, 'leafdark', { r: [0, 0, -30] }));

D('flower_arch', 'Flower Arch', 'deco', 'local_florist', 'Walk through it and feel briefly like you are in a perfume advert.',
  { cost: 280, unlock: 5, w: 1.1, d: 0.4, appeal: 3 },
  mirror(cyl(0.44, 0, 0, 0.09, 0.7, 0.09, 'white', { n: 5 })),
  torus(0, 0.7, -0.05, 0.98, 0.1, 0.98, 'leaf', { n: 8, r: [90, 0, 0] }),
  [[-0.44, 0.74, 'pink'], [-0.3, 1.04, 'white'], [0, 1.17, 'pink'], [0.3, 1.04, 'yellow'], [0.44, 0.74, 'pink']].map(([x, y, c]) => sphere(x, y - 0.07, 0.04, 0.16, 0.16, 0.16, c, { n: 5 })),
  mirror(sphere(0.44, -0.03, 0, 0.26, 0.22, 0.26, 'leafdark', { n: 5 })));

// ------------------------------------------------------------------------------------------- signs + fun
D('flag_pole', 'Resort Flag', 'deco', 'flag', 'Flutters proudly, even when there is no wind. Especially then. We have a fan.',
  { cost: 60, unlock: 2, shape: 'circle', w: 0.7, appeal: 1, tint: true },
  cyl(0, 0, 0, 0.2, 0.06, 0.2, 'stone', { n: 6 }), cyl(0, 0.06, 0, 0.04, 1.3, 0.04, 'metal', { n: 5 }), sphere(0, 1.34, 0, 0.08, 0.08, 0.08, 'accent', { n: 5 }),
  grp(1, [0.02, 1.04, 0], { anim: 'sway', sp: 0.7, amp: 0.06 },
    box(0.17, 1.04, 0, 0.3, 0.26, 0.02, 'roof'), box(0.17, 1.13, 0, 0.3, 0.08, 0.03, 'accent')));

D('welcome_arch', 'Welcome Arch', 'deco', 'festival', 'Says WELCOME on one side and COME BACK SOON on the other. Subtle.',
  { cost: 380, unlock: 6, w: 1.6, d: 0.4, appeal: 3, tint: true },
  mirror(box(0.66, 0, 0, 0.2, 0.2, 0.3, 'stone'), cyl(0.66, 0.2, 0, 0.14, 0.9, 0.14, 'primary', { n: 6 }), sphere(0.66, 1.3, 0, 0.16, 0.16, 0.16, 'light', { n: 6, e: 1 })),
  box(0, 1.06, 0, 1.56, 0.26, 0.12, 'roof'), box(0, 1.1, 0.065, 1.2, 0.16, 0.02, 'accent', { e: 0.7 }), box(0, 1.1, -0.065, 1.2, 0.16, 0.02, 'accent', { e: 0.7 }),
  box(0, 1.32, 0, 0.5, 0.14, 0.1, 'secondary', { taper: 0.4 }));

D('selfie_frame', 'Selfie Frame', 'deco', 'photo_camera', 'A big frame to stand in. Responsible for 40% of all photographs taken here.',
  { cost: 200, unlock: 5, w: 1.3, d: 0.4, appeal: 2.5, tint: true },
  mirror(box(0.5, 0, 0, 0.12, 1.0, 0.1, 'accent')), box(0, 0.9, 0, 1.12, 0.12, 0.1, 'accent'), box(0, 0.0, 0, 1.12, 0.1, 0.1, 'accent'),
  box(0, 1.02, 0, 0.6, 0.2, 0.06, 'secondary'), sphere(-0.16, 1.07, 0.03, 0.1, 0.1, 0.04, 'red', { n: 5, e: 0.5 }), sphere(0.02, 1.07, 0.03, 0.1, 0.1, 0.04, 'white', { n: 5 }), sphere(0.2, 1.07, 0.03, 0.1, 0.1, 0.04, 'white', { n: 5 }),
  mirror(box(0.5, 0, 0, 0.24, 0.05, 0.36, 'stone')));

D('balloon_arch', 'Balloon Arch', 'deco', 'celebration', 'Instant party. Slowly deflating reminder of party thereafter.',
  { cost: 230, unlock: 6, w: 1.5, d: 0.4, appeal: 2.8 },
  ring(9, 0.62, (x, y, a, i) => sphere(x, y + 0.02, 0, 0.3, 0.3, 0.3, ['pink', 'yellow', 'teal', 'purple', 'orange'][i % 5], { n: 5 }), -90, 180),
  mirror(box(0.62, 0, 0, 0.16, 0.1, 0.16, 'dark')));

D('wind_spinner', 'Pinwheel', 'deco', 'toys', 'Spins in the breeze. Mesmerising for children, cats and the occasional accountant.',
  { cost: 55, unlock: 4, shape: 'circle', w: 0.54, appeal: 1.2 },
  cyl(0, 0, 0, 0.04, 0.8, 0.04, 'white', { n: 4 }),
  grp(1, [0, 0.8, 0.05], { anim: 'spin', ax: [0, 0, 1], sp: 160 },
    [0, 90, 180, 270].map((a, i) => box(0.11 * Math.sin(a * Math.PI / 180) * 0, 0.8, 0.05, 0.14, 0.24, 0.02, ['pink', 'yellow', 'teal', 'purple'][i], { taper: 0.8, r: [0, 0, a] })),
    sphere(0, 0.77, 0.06, 0.07, 0.07, 0.05, 'red', { n: 5 })));

D('clock_tower', 'Clock Tower', 'deco', 'schedule', 'Always right twice a day, which is twice more than the ferry timetable.',
  { cost: 1500, unlock: 9, w: 1.0, d: 1.0, appeal: 6, tint: true },
  box(0, 0, 0, 0.96, 0.2, 0.96, 'stone'), box(0, 0.2, 0, 0.7, 1.5, 0.7, 'primary', { taper: 0.12 }),
  box(0, 1.7, 0, 0.8, 0.6, 0.8, 'secondary'),
  cyl(0, 2.0, 0.4, 0.46, 0.03, 0.46, 'white', { n: 10, r: [90, 0, 0], e: 0.8 }), cyl(0.4, 2.0, 0, 0.46, 0.03, 0.46, 'white', { n: 10, r: [0, 0, -90], e: 0.8 }),
  box(0, 2.0, 0.44, 0.03, 0.19, 0.01, 'black', { anim: 'spin', ax: [0, 0, 1], sp: -20 }), box(0, 2.0, 0.44, 0.03, 0.14, 0.01, 'black', { r: [0, 0, -70] }),
  pyr(0, 2.3, 0, 0.92, 0.6, 0.92, 'roof'), sphere(0, 2.86, 0, 0.12, 0.12, 0.12, 'accent', { n: 5, e: 0.6 }),
  box(0, 0.2, 0.345, 0.24, 0.36, 0.03, 'accent'), box(0, 0.9, 0.31, 0.16, 0.26, 0.03, 'glass', { e: 0.85 }));

D('neon_palm', 'Neon Palm', 'deco', 'wb_incandescent', 'All the charm of a palm tree with none of the coconuts-on-heads paperwork.',
  { cost: 260, unlock: 6, shape: 'circle', w: 0.96, appeal: 2.5 },
  cyl(0, 0, 0, 0.3, 0.05, 0.3, 'dark', { n: 6 }), cyl(0, 0.05, 0, 0.07, 0.9, 0.07, 'pink', { n: 5, e: 1, r: [0, 0, 6] }),
  [-64, -32, 0, 32, 64].map(a => box(-0.095, 0.94, 0, 0.07, 0.4, 0.04, 'teal', { e: 1, taper: 0.6, r: [0, 0, a] })),
  sphere(-0.03, 0.9, 0.05, 0.1, 0.1, 0.1, 'yellow', { n: 5, e: 1 }));

D('neon_heart', 'Neon Heart', 'deco', 'auto_awesome', 'We love this planet. It says so, in six hundred watts.',
  { cost: 320, unlock: 8, w: 0.9, d: 0.36, appeal: 3 },
  box(0, 0, 0, 0.8, 0.06, 0.3, 'dark'), mirror(cyl(0.3, 0.06, 0, 0.04, 0.3, 0.04, 'dark', { n: 4 })),
  box(0, 0.36, -0.03, 0.86, 0.9, 0.04, 'black'),
  box(0.127, 0.46, 0, 0.36, 0.36, 0.05, 'pink', { e: 1, r: [0, 0, 45] }),
  mirror(cyl(0.127, 0.714, 0.025, 0.36, 0.05, 0.36, 'pink', { n: 8, e: 1, r: [-90, 0, 0] })),
  pulseDot(0.3, 1.1), pulseDot(-0.32, 0.5));
function pulseDot(x, y) { return sphere(x, y, 0, 0.07, 0.07, 0.05, 'white', { n: 4, e: 1 }); }

D('crystal_cluster', 'Glow Crystals', 'deco', 'diamond', 'Hums faintly at night. The geologists say that is fine. They say it very quickly.',
  { cost: 420, unlock: 10, shape: 'circle', w: 0.7, appeal: 3.5 },
  sphere(0, -0.06, 0, 0.6, 0.2, 0.56, ROCK2, { n: 6 }),
  pyr(0, 0.02, 0, 0.22, 0.8, 0.22, '#B5A1FF', { e: 0.8, r: [0, 20, 4] }), pyr(0.16, 0.02, 0.06, 0.18, 0.52, 0.18, '#9BF6FF', { e: 0.8, r: [0, 50, -18] }),
  pyr(-0.16, 0.02, -0.04, 0.16, 0.44, 0.16, '#D4A5FF', { e: 0.8, r: [6, 10, 20] }), pyr(0.02, 0.02, 0.18, 0.13, 0.3, 0.13, '#9BF6FF', { e: 0.8, r: [24, 0, 0] }),
  pyr(-0.04, 0.02, -0.18, 0.13, 0.34, 0.13, '#B5A1FF', { e: 0.8, r: [-22, 30, 0] }));

D('holo_tree', 'Hologram Tree', 'deco', 'hub', 'A tree made of light. Needs no water, drops no leaves, occasionally reboots.',
  { cost: 700, unlock: 15, shape: 'circle', w: 0.8, appeal: 4.5 },
  cyl(0, 0, 0, 0.44, 0.08, 0.44, 'dark', { n: 8 }), cyl(0, 0.08, 0, 0.3, 0.03, 0.3, 'teal', { n: 8, e: 1 }),
  cyl(0, 0.11, 0, 0.06, 0.5, 0.06, '#7DF9FF', { n: 4, e: 0.8 }),
  grp(1, [0, 0.9, 0], { anim: 'spin', sp: 30 },
    cone(0, 0.5, 0, 0.7, 0.4, 0.7, '#7DF9FF', { n: 6, e: 0.9 }), cone(0, 0.78, 0, 0.52, 0.36, 0.52, '#9BFFD0', { n: 6, e: 0.9 }), cone(0, 1.04, 0, 0.34, 0.32, 0.34, '#7DF9FF', { n: 6, e: 0.9 })),
  sphere(0, 1.36, 0, 0.12, 0.12, 0.12, 'yellow', { n: 5, e: 1, anim: 'pulse', sp: 1, amp: 0.3 }));

D('pocket_moon', 'Pocket Moon', 'deco', 'nights_stay', 'A small moon of your very own. Tides not included, werewolves not our responsibility.',
  { cost: 850, unlock: 15, shape: 'circle', w: 0.9, appeal: 5 },
  cyl(0, 0, 0, 0.7, 0.1, 0.7, 'dark', { n: 8 }), cyl(0, 0.1, 0, 0.4, 0.04, 0.4, 'teal', { n: 8, e: 1 }),
  grp(1, [0, 0.9, 0], { anim: 'spin', sp: 14 },
    sphere(0, 0.56, 0, 0.7, 0.7, 0.7, '#E9E4D8', { n: 8, e: 0.5 }),
    sphere(0.2, 0.92, 0.2, 0.2, 0.1, 0.2, '#C9C2B2', { n: 5, r: [30, 0, -35] }), sphere(-0.24, 0.8, 0.14, 0.16, 0.08, 0.16, '#C9C2B2', { n: 5, r: [20, 0, 50] }),
    sphere(0.06, 0.66, -0.28, 0.2, 0.1, 0.2, '#C9C2B2', { n: 5, r: [-60, 0, 0] })),
  torus(0, 0.86, 0, 0.86, 0.04, 0.86, '#7DF9FF', { n: 10, e: 1, r: [16, 0, 8], anim: 'spin', sp: -30, pv: [0, 0.88, 0] }));

D('gravity_fountain', 'Anti-Gravity Fountain', 'deco', 'bubble_chart', 'The water goes up and simply stays there. Plumbers come from three systems away just to frown at it.',
  { cost: 1400, unlock: 17, shape: 'circle', w: 1.4, appeal: 6 },
  cyl(0, 0, 0, 1.36, 0.16, 1.36, 'stone', { n: 8 }), cyl(0, 0.12, 0, 1.16, 0.07, 1.16, 'water', { n: 8, e: 0.4 }),
  cyl(0, 0.16, 0, 0.3, 0.14, 0.3, 'dark', { n: 6 }), cyl(0, 0.3, 0, 0.22, 0.03, 0.22, '#7DF9FF', { n: 6, e: 1 }),
  sphere(0, 0.5, 0, 0.44, 0.4, 0.44, 'water', { n: 6, e: 0.5, anim: 'bob', sp: 0.4, amp: 0.05 }),
  sphere(0.14, 0.96, 0.05, 0.3, 0.28, 0.3, 'water', { n: 6, e: 0.5, anim: 'bob', sp: 0.5, amp: 0.06 }),
  sphere(-0.1, 1.3, -0.04, 0.2, 0.2, 0.2, 'water', { n: 6, e: 0.5, anim: 'bob', sp: 0.6, amp: 0.07 }),
  sphere(0.04, 1.54, 0.02, 0.12, 0.12, 0.12, '#DFF6FF', { n: 5, e: 0.6, anim: 'bob', sp: 0.7, amp: 0.08 }),
  torus(0, 0.14, 0, 1.3, 0.05, 1.3, '#7DF9FF', { n: 8, e: 1 }));

D('golden_palm', 'Solid Gold Palm', 'deco', 'star', 'Tasteful? No. Expensive? Enormously. Guests cannot stop photographing it.',
  { cost: 1500, unlock: 17, shape: 'circle', w: 1.0, appeal: 6 },
  cyl(0, 0, 0, 0.6, 0.12, 0.6, 'white', { n: 8 }),
  cyl(0.06, 0.12, 0, 0.13, 0.5, 0.13, '#D49F33', { n: 6, r: [0, 0, 8] }), cyl(0, 0.6, 0, 0.11, 0.5, 0.11, '#D49F33', { n: 6, taper: 0.2, r: [0, 0, -4] }),
  [0, 72, 144, 216, 288].map(a => box(0.03, 1.06, 0, 0.16, 0.5, 0.05, a % 144 ? '#EDBE4F' : '#F6D777', { taper: 0.75, r: [112, a, 0], e: 0.3 })),
  sphere(0.03, 1.02, 0, 0.22, 0.16, 0.22, '#D49F33', { n: 5 }),
  sphere(0.08, 0.96, 0.05, 0.1, 0.1, 0.1, '#F6D777', { n: 5, e: 0.6 }));


// ------------------------------------------------------------------------------------------- more to decorate
// From cheap seaside clutter to trophy pieces that cost more than most buildings.
D('deck_chairs', 'Deckchair Duo', 'deco', 'deck', 'Two stripy deckchairs. Putting one up takes a minute; folding it back down takes a qualification.',
  { cost: 40, unlock: 1, w: 0.9, d: 0.5, appeal: 0.8 },
  [[-0.24, 'red'], [0.24, 'teal']].map(([x, c]) => [
    box(x, 0.1, 0.04, 0.28, 0.44, 0.02, c, { r: [-38, 0, 0] }), box(x, 0.1, 0.052, 0.08, 0.44, 0.022, 'white', { r: [-38, 0, 0] }),
    box(x, 0.1, 0.12, 0.28, 0.02, 0.2, c, { r: [-8, 0, 0] }),
    box(x - 0.15, 0, 0.21, 0.025, 0.46, 0.025, TRUNK2, { r: [-38, 0, 0] }), box(x + 0.15, 0, 0.21, 0.025, 0.46, 0.025, TRUNK2, { r: [-38, 0, 0] })]),
  cyl(0, 0, -0.04, 0.12, 0.2, 0.12, 'white', { n: 6 }), cyl(0, 0.2, -0.04, 0.05, 0.08, 0.05, 'orange', { n: 5 }));

D('bunting', 'Party Bunting', 'deco', 'celebration', 'Triangular flags on a string. Instantly says fete, carnival or "we had some fabric left over".',
  { cost: 35, unlock: 2, w: 1.4, d: 0.3, appeal: 0.9 },
  mirror(cyl(0.62, 0, 0, 0.05, 0.92, 0.05, TRUNK2, { n: 5 }), sphere(0.62, 0.9, 0, 0.08, 0.08, 0.08, 'white', { n: 5 })),
  box(0, 0.83, 0, 1.22, 0.012, 0.012, 'white'),
  [-0.45, -0.27, -0.09, 0.09, 0.27, 0.45].map((x, i) => cone(x, 0.83, 0, 0.17, 0.2, 0.02, ['red', 'yellow', 'teal', 'pink', 'blue', 'orange'][i], { n: 3, r: [180, 0, 0], anim: 'sway', sp: 0.7 + i * 0.07, amp: 0.05 })));

D('surfboard_rack', 'Surfboard Rack', 'deco', 'surfing', 'Four boards nobody is allowed to borrow. They are only here to make the beach look sporty.',
  { cost: 60, unlock: 2, w: 0.9, d: 0.4, appeal: 1 },
  mirror(box(0.41, 0, -0.1, 0.05, 0.5, 0.05, TRUNK2)), box(0, 0.44, -0.1, 0.88, 0.05, 0.06, TRUNK2), box(0, 0.06, -0.02, 0.88, 0.04, 0.22, TRUNK2),
  [[-0.3, 'red'], [-0.1, 'yellow'], [0.1, 'teal'], [0.3, 'white']].map(([x, c], i) => sphere(x, 0.02, 0.04, 0.17, 0.86, 0.04, c, { n: 6, r: [-14, 0, (i - 1.5) * 3] })),
  box(-0.3, 0.12, 0.05, 0.03, 0.62, 0.045, 'white', { r: [-14, 0, -4.5] }), box(0.1, 0.12, 0.05, 0.03, 0.62, 0.045, 'yellow', { r: [-14, 0, 1.5] }));

D('lifeguard_tower', 'Lifeguard Tower', 'deco', 'pool', 'Keeps a watchful eye on the water. The binoculars are mostly pointed at the ice-cream queue.',
  { cost: 140, unlock: 3, w: 0.7, d: 0.7, appeal: 1.6 },
  [[-1, -1], [1, -1], [-1, 1], [1, 1]].map(([sx, sz]) => beam('box', [sx * 0.3, 0, sz * 0.3], [sx * 0.19, 0.72, sz * 0.19], 0.05, 0.05, 'white')),
  box(0, 0.7, 0, 0.46, 0.05, 0.46, TRUNK2), box(0, 0.75, -0.2, 0.46, 0.5, 0.05, 'red'), box(0, 0.75, 0.21, 0.46, 0.14, 0.03, 'white'),
  mirror(cyl(0.2, 0.75, 0.2, 0.03, 0.5, 0.03, 'white', { n: 4 })), box(0, 1.25, -0.01, 0.54, 0.04, 0.5, 'white', { r: [-6, 0, 0] }),
  torus(0, 0.82, 0.24, 0.2, 0.05, 0.2, 'red', { n: 8, r: [90, 0, 0] }));

D('lantern_gate', 'Lantern Gate', 'deco', 'nightlife', 'Three paper lanterns on a painted frame. They glow beautifully and have set off no alarms whatsoever.',
  { cost: 90, unlock: 3, w: 1.2, d: 0.3, appeal: 1.5 },
  mirror(cyl(0.46, 0, 0, 0.08, 1.0, 0.08, 'red', { n: 6 })),
  box(0, 0.98, 0, 1.18, 0.07, 0.12, 'black'), box(0, 0.84, 0, 1.0, 0.05, 0.08, 'red'),
  [[-0.27, 'red'], [0, 'orange'], [0.27, 'red']].map(([x, c], i) => grp(i + 1, [x, 0.84, 0], { anim: 'swing', ax: [1, 0, 0], sp: 0.4 + i * 0.12, amp: 6 },
    cyl(x, 0.76, 0, 0.1, 0.08, 0.1, 'black', { n: 6 }), sphere(x, 0.46, 0, 0.22, 0.3, 0.22, c, { n: 7, e: 0.8 }))));

D('garden_swing', 'Garden Swing Seat', 'deco', 'weekend', 'A gently rocking seat for two. Proposals here have a ninety per cent success rate and a ten per cent splinter rate.',
  { cost: 160, unlock: 4, w: 1.0, d: 0.6, appeal: 1.8 },
  mirror(beam('box', [0.44, 0, 0.24], [0.42, 1.0, 0], 0.05, 0.05, TRUNK2), beam('box', [0.44, 0, -0.24], [0.42, 1.0, 0], 0.05, 0.05, TRUNK2)),
  box(0, 0.98, 0, 0.92, 0.05, 0.05, TRUNK2), roof(0, 1.02, 0, 0.56, 0.18, 1.0, 'red', { r: [0, 90, 0] }),
  grp(1, [0, 0.98, 0], { anim: 'swing', ax: [1, 0, 0], sp: 0.35, amp: 8 },
    mirror(cyl(0.3, 0.3, 0, 0.02, 0.68, 0.02, 'dark', { n: 4 })),
    box(0, 0.26, 0.02, 0.66, 0.05, 0.24, 'white'), box(0, 0.3, -0.1, 0.66, 0.24, 0.04, 'white', { r: [-12, 0, 0] })));

D('gazebo', 'Garden Gazebo', 'deco', 'cottage', 'Six posts, a pointy roof and a fairy-light budget nobody has dared to question.',
  { cost: 650, unlock: 6, shape: 'circle', w: 1.4, appeal: 3.5 },
  cyl(0, 0, 0, 1.3, 0.1, 1.3, TRUNK2, { n: 6 }),
  ring(6, 0.56, (x, z) => cyl(x, 0.1, z, 0.06, 0.72, 0.06, 'white', { n: 5 }), 30),
  cyl(0, 0.8, 0, 1.3, 0.06, 1.3, 'white', { n: 6 }), cone(0, 0.86, 0, 1.38, 0.5, 1.38, 'red', { n: 6 }),
  sphere(0, 1.32, 0, 0.1, 0.1, 0.1, 'yellow', { n: 5 }), torus(0, 0.77, 0, 1.2, 0.03, 1.2, 'glow', { n: 6, e: 1 }),
  sphere(0, 0.5, 0, 0.22, 0.18, 0.22, 'pink', { n: 6 }));

D('hot_air_balloon', 'Tethered Balloon', 'deco', 'air', 'A hot-air balloon tied firmly to the ground. All the romance of ballooning, none of the landing.',
  { cost: 850, unlock: 7, shape: 'circle', w: 0.9, appeal: 4 },
  cyl(0, 0, 0, 0.84, 0.05, 0.84, 'stone', { n: 8 }),
  mirror(beam('cyl', [0.32, 0.05, 0.12], [0.12, 0.3, 0.06], 0.015, 0.015, 'dark', { n: 3 })),
  grp(1, [0, 0.4, 0], { anim: 'bob', sp: 0.3, amp: 0.05 },
    box(0, 0.3, 0, 0.26, 0.2, 0.26, '#B98A5A'), mirror(cyl(0.1, 0.5, 0, 0.015, 0.2, 0.015, 'dark', { n: 3 })),
    cone(0, 1.04, 0, 0.62, 0.36, 0.62, 'red', { n: 8, r: [180, 0, 0] }),
    sphere(0, 0.9, 0, 0.78, 0.82, 0.78, 'red', { n: 8 }), sphere(0, 0.89, 0, 0.26, 0.84, 0.8, 'yellow', { n: 8 }), sphere(0, 0.89, 0, 0.8, 0.84, 0.26, 'yellow', { n: 8 })));

D('windmill', 'Windmill', 'deco', 'wind_power', 'Grinds no flour and powers nothing, but turns so nicely that nobody has the heart to tell it.',
  { cost: 1100, unlock: 8, shape: 'circle', w: 1.2, appeal: 4.5 },
  cyl(0, 0, 0, 1.0, 0.06, 1.0, 'stone', { n: 8 }), cyl(0, 0.06, 0, 0.66, 1.1, 0.66, 'white', { n: 8, taper: 0.35 }),
  dome(0, 1.14, 0, 0.5, 0.3, 0.5, 'red', { n: 8 }),
  box(0, 0.06, 0.31, 0.16, 0.26, 0.04, TRUNK), box(0, 0.56, 0.27, 0.12, 0.12, 0.04, '#9EE7FF', { e: 0.6 }),
  box(0, 0.06, 0.4, 0.4, 0.1, 0.12, TRUNK), box(0, 0.16, 0.4, 0.34, 0.06, 0.08, 'pink'),
  grp(1, [0, 1.0, 0.3], { anim: 'spin', ax: [0, 0, 1], sp: 30 },
    cyl(0, 1.0, 0.26, 0.12, 0.1, 0.12, 'dark', { n: 6, r: [90, 0, 0] }),
    [0, 90, 180, 270].map((a, i) => box(0, 1.0, 0.34, 0.13, 0.44, 0.02, i % 2 ? '#E8DCC0' : 'white', { r: [0, 0, a + 8] }))));

D('bandstand', 'Bandstand', 'deco', 'music_note', 'Sunday concerts, brass bands and one man with a tuba who simply will not go home.',
  { cost: 1800, unlock: 9, shape: 'circle', w: 1.6, appeal: 5.5 },
  cyl(0, 0, 0, 1.5, 0.26, 1.5, 'white', { n: 8 }),
  ring(6, 0.6, (x, z) => cyl(x, 0.26, z, 0.06, 0.72, 0.06, 'white', { n: 5 })),
  cyl(0, 0.96, 0, 1.56, 0.08, 1.56, 'white', { n: 8 }),
  dome(0, 1.04, 0, 1.5, 0.36, 1.5, 'teal', { n: 8 }), cone(0, 1.36, 0, 0.5, 0.32, 0.5, 'teal', { n: 8 }),
  sphere(0, 1.66, 0, 0.12, 0.12, 0.12, GOLD, { n: 5 }));

D('hedge_maze', 'Hedge Maze', 'deco', 'grid_view', 'Small enough to see over, big enough to lose a child in. There is a golden prize at the middle for those who make it.',
  { cost: 2600, unlock: 10, w: 2.0, d: 2.0, appeal: 6.5 },
  box(0, 0, 0, 1.92, 0.02, 1.92, 'leaf'),
  box(0, 0, -0.9, 1.86, 0.4, 0.14, 'leafdark'), box(-0.9, 0, 0, 0.14, 0.4, 1.66, 'leafdark'), box(0.9, 0, 0, 0.14, 0.4, 1.66, 'leafdark'),
  box(-0.52, 0, 0.9, 0.9, 0.4, 0.14, 'leafdark'), box(0.62, 0, 0.9, 0.7, 0.4, 0.14, 'leafdark'),
  box(-0.2, 0, 0.5, 1.1, 0.36, 0.12, 'leaf'), box(0.55, 0, 0.1, 0.12, 0.36, 0.8, 'leaf'),
  box(-0.55, 0, -0.1, 0.12, 0.36, 0.9, 'leaf'), box(0.1, 0, -0.5, 0.9, 0.36, 0.12, 'leaf'),
  cyl(0, 0, 0, 0.26, 0.24, 0.26, 'stone', { n: 6 }), sphere(0, 0.24, 0, 0.22, 0.22, 0.22, GOLD, { n: 6, e: 0.4 }));

D('dancing_fountain', 'Dancing Fountain', 'deco', 'water', 'Jets of water that leap in time to music only the fountain can hear.',
  { cost: 4800, unlock: 11, shape: 'circle', w: 2.0, appeal: 7.5 },
  cyl(0, 0, 0, 1.96, 0.16, 1.96, 'stone', { n: 12 }), cyl(0, 0.12, 0, 1.76, 0.07, 1.76, 'water', { n: 12, e: 0.35 }),
  cone(0, 0.19, 0, 0.16, 1.1, 0.16, SPRAY, { n: 5, e: 0.6, anim: 'pulse', sp: 0.7, amp: 0.4 }),
  ring(6, 0.5, (x, z, a, i) => cone(x, 0.19, z, 0.1, i % 2 ? 0.7 : 0.5, 0.1, i % 2 ? SPRAY : ['#7DF9FF', '#FF8FD0', '#FFE066'][i >> 1], { n: 4, e: 0.8, r: [20, a, 0], anim: 'pulse', sp: 0.9 + i * 0.15, amp: 0.5 })),
  ring(3, 0.78, (x, z, a, i) => sphere(x, 0.16, z, 0.12, 0.05, 0.12, ['#7DF9FF', '#FF8FD0', '#FFE066'][i], { n: 5, e: 1 }), 60));

D('marble_colonnade', 'Marble Colonnade', 'deco', 'account_balance', 'Four columns holding up nothing in particular. Classical, timeless and definitely not a ruin.',
  { cost: 7500, unlock: 12, w: 2.0, d: 0.8, appeal: 8.5 },
  box(0, 0, 0, 1.96, 0.1, 0.76, MARBLE2), box(0, 0.1, 0, 1.8, 0.08, 0.6, MARBLE),
  [-0.66, -0.22, 0.22, 0.66].map(x => [cyl(x, 0.18, 0, 0.2, 1.1, 0.2, MARBLE, { n: 8, taper: 0.1 }), box(x, 1.28, 0, 0.28, 0.06, 0.28, GOLD)]),
  box(0, 1.34, 0, 1.86, 0.16, 0.42, MARBLE), roof(0, 1.5, 0, 0.42, 0.24, 1.86, MARBLE2, { r: [0, 90, 0] }));

D('diamond_dolphins', 'Diamond Dolphins', 'deco', 'diamond', 'Two dolphins cut from one enormous crystal, leaping for joy, or possibly for the exit.',
  { cost: 14000, unlock: 14, shape: 'circle', w: 1.4, appeal: 10 },
  cyl(0, 0, 0, 1.36, 0.16, 1.36, MARBLE, { n: 10 }), cyl(0, 0.12, 0, 1.16, 0.07, 1.16, 'water', { n: 10, e: 0.35 }),
  cone(0, 0.19, 0, 0.12, 0.5, 0.12, SPRAY, { n: 5, e: 0.6, anim: 'pulse', sp: 0.8, amp: 0.3 }),
  grp(1, [0, 0.2, 0], { anim: 'bob', sp: 0.4, amp: 0.05 },
    mirror(sphere(-0.4, 0.2, 0, 0.16, 0.56, 0.18, CRY, { n: 6, e: 0.6, r: [0, 0, -40] }),
      cone(-0.4, 0.24, 0, 0.06, 0.16, 0.24, CRY, { n: 4, e: 0.6, r: [0, 0, 140] }),
      cone(-0.28, 0.46, 0, 0.12, 0.12, 0.03, CRY, { n: 4, e: 0.6, r: [0, 0, 50] }))),
  box(0, 0.04, 0.66, 0.3, 0.1, 0.02, GOLD));

D('golden_gates', 'The Golden Gates', 'deco', 'fence', 'Gilded gates to nowhere in particular. Walk through them and you feel, briefly, incredibly rich.',
  { cost: 22000, unlock: 15, w: 2.0, d: 0.5, appeal: 11 },
  mirror(box(0.8, 0, 0, 0.3, 1.2, 0.3, MARBLE), box(0.8, 1.2, 0, 0.36, 0.08, 0.36, GOLD2), sphere(0.8, 1.28, 0, 0.24, 0.24, 0.24, GOLD, { n: 7, e: 0.3 }),
    box(0.38, 0.04, 0.1, 0.56, 0.92, 0.03, GOLD, { r: [0, 20, 0] }), cyl(0.38, 0.5, 0.12, 0.22, 0.03, 0.22, GOLD2, { n: 8, r: [90, 20, 0] })),
  box(0, 1.1, 0, 1.3, 0.08, 0.08, GOLD2));

D('floating_isle', 'Floating Isle', 'deco', 'cloud', 'A tiny island hovering over its own pond. The waterfall runs on a loop; it is the same water every time.',
  { cost: 38000, unlock: 16, shape: 'circle', w: 1.6, appeal: 13 },
  cyl(0, 0, 0, 1.5, 0.1, 1.5, ROCK2, { n: 10 }), cyl(0, 0.06, 0, 1.3, 0.06, 1.3, 'water', { n: 10, e: 0.4 }),
  cone(0.42, 0.12, 0.1, 0.3, 0.24, 0.3, SPRAY, { n: 5, e: 0.5, anim: 'pulse', sp: 0.9, amp: 0.2 }),
  grp(1, [0, 1.2, 0], { anim: 'bob', sp: 0.25, amp: 0.06 },
    cone(0, 1.2, 0, 1.0, 0.72, 1.0, ROCK, { n: 7, r: [180, 0, 0] }), cyl(0, 1.2, 0, 1.06, 0.08, 1.06, 'leaf', { n: 7 }),
    cyl(0.15, 1.28, -0.12, 0.08, 0.34, 0.08, TRUNK, { n: 5 }), sphere(0.15, 1.48, -0.12, 0.46, 0.4, 0.46, 'leafdark', { n: 7 }),
    sphere(0.2, 1.68, -0.08, 0.28, 0.24, 0.28, 'leaf', { n: 6 }),
    box(-0.22, 1.28, 0.12, 0.24, 0.18, 0.2, 'white'), roof(-0.22, 1.46, 0.12, 0.28, 0.14, 0.24, 'red'),
    box(0.46, 0.14, 0.1, 0.16, 1.08, 0.04, 'water', { e: 0.5, r: [0, 90, 0] })));

D('crown_jewel', 'The Crown Jewel', 'deco', 'workspace_premium', 'A crown fit for an emperor, on a cushion fit for a crown. The guards are wax; the diamonds are very real.',
  { cost: 60000, unlock: 18, shape: 'circle', w: 1.4, appeal: 14 },
  cyl(0, 0, 0, 1.3, 0.14, 1.3, MARBLE2, { n: 8 }), cyl(0, 0.14, 0, 0.9, 0.36, 0.9, MARBLE, { n: 8, taper: 0.15 }),
  sphere(0, 0.46, 0, 0.84, 0.22, 0.84, 'red', { n: 8 }),
  cyl(0, 0.58, 0, 0.56, 0.24, 0.56, GOLD, { n: 10, e: 0.2 }), dome(0, 0.82, 0, 0.44, 0.22, 0.44, 'purple', { n: 8 }),
  ring(5, 0.25, (x, z) => cone(x, 0.82, z, 0.14, 0.24, 0.14, GOLD, { n: 4, e: 0.2 })),
  grp(1, [0, 1.3, 0], { anim: 'spin', sp: 40 }, pyr(0, 1.22, 0, 0.28, 0.2, 0.28, CRY, { e: 0.8 }), pyr(0, 1.22, 0, 0.28, 0.26, 0.28, CRY, { e: 0.8, r: [180, 0, 0] })));

D('founder_statue', 'Statue of You', 'deco', 'emoji_people', 'Commissioned by you, in honour of you, at enormous expense to you. The sunglasses are solid onyx.',
  { cost: 100000, unlock: 20, shape: 'circle', w: 1.6, appeal: 16 },
  cyl(0, 0, 0, 1.5, 0.12, 1.5, MARBLE2, { n: 10 }), cyl(0, 0.12, 0, 0.9, 0.7, 0.9, MARBLE, { n: 8 }), box(0, 0.3, 0.42, 0.4, 0.2, 0.04, GOLD),
  mirror(cyl(0.1, 0.82, 0, 0.14, 0.56, 0.14, GOLD, { n: 6 })),
  cyl(0, 1.36, 0, 0.42, 0.52, 0.3, GOLD, { n: 8, taper: 0.1 }), box(0, 1.16, -0.16, 0.44, 0.7, 0.04, 'red', { r: [-8, 0, 0] }),
  sphere(0, 1.86, 0, 0.26, 0.28, 0.26, GOLD, { n: 7 }), box(0, 2.0, 0.12, 0.22, 0.05, 0.04, 'black'),
  beam('cyl', [0.2, 1.8, 0], [0.42, 2.4, 0.12], 0.1, 0.1, GOLD, { n: 5 }), beam('cyl', [-0.2, 1.8, 0], [-0.32, 1.5, 0.04], 0.1, 0.1, GOLD, { n: 5 }),
  sphere(0.42, 2.4, 0.12, 0.16, 0.16, 0.16, 'glow', { n: 5, e: 1, anim: 'pulse', sp: 0.8, amp: 0.3 }));

// ------------------------------------------------------------------------------------------- district totems
D('totem_tiki', 'Tiki Totem', 'deco', 'temple_buddhist', 'Marks the heart of a Tiki district. Nearby tiki-themed buildings gain appeal. It also frowns at litterers.',
  { cost: 900, unlock: 4, shape: 'circle', w: 0.9, appeal: 3, district: 14, districtTheme: 'tiki' },
  cyl(0, 0, 0, 0.8, 0.1, 0.8, '#B9A27A', { n: 8 }),
  cyl(0, 0.1, 0, 0.5, 0.5, 0.5, '#8B5A2B', { n: 7 }), cyl(0, 0.6, 0, 0.56, 0.5, 0.56, '#A66B35', { n: 7 }), cyl(0, 1.1, 0, 0.5, 0.44, 0.5, '#8B5A2B', { n: 7 }),
  mirror(box(0.12, 0.76, 0.26, 0.12, 0.1, 0.05, 'glow', { e: 1 }), box(0.11, 1.26, 0.23, 0.1, 0.08, 0.05, 'teal', { e: 1 })),
  box(0, 0.24, 0.24, 0.3, 0.14, 0.05, 'white'), box(0, 0.64, 0.275, 0.12, 0.1, 0.06, '#6B4226'),
  box(0, 0.86, 0, 0.84, 0.1, 0.08, 'red'),
  cone(0, 1.54, 0, 0.3, 0.3, 0.3, 'orange', { n: 5, e: 1, anim: 'pulse', sp: 2, amp: 0.2 }));

D('totem_neon', 'Neon Obelisk', 'deco', 'bolt', 'Marks the heart of a Neon district. Nearby neon-themed buildings gain appeal. Visible from orbit, apparently.',
  { cost: 1100, unlock: 7, shape: 'circle', w: 0.9, appeal: 3, district: 14, districtTheme: 'neon' },
  cyl(0, 0, 0, 0.8, 0.1, 0.8, '#34384F', { n: 8 }), box(0, 0.1, 0, 0.34, 1.5, 0.34, '#2B2D42', { taper: 0.3 }),
  [0.3, 0.62, 0.94, 1.26].map((y, i) => box(0, y, 0, 0.38 - i * 0.03, 0.06, 0.38 - i * 0.03, i % 2 ? '#7DF9FF' : '#FF4FD8', { e: 1 })),
  torus(0, 1.74, 0, 0.6, 0.06, 0.6, '#FF4FD8', { n: 10, e: 1, r: [20, 0, 0], anim: 'spin', sp: 50, pv: [0, 1.77, 0] }),
  sphere(0, 1.64, 0, 0.26, 0.26, 0.26, '#7DF9FF', { n: 6, e: 1, anim: 'pulse', sp: 1, amp: 0.2 }),
  torus(0, 0.08, 0, 0.7, 0.05, 0.7, '#FF4FD8', { n: 8, e: 1 }));

D('totem_crystal', 'Crystal Spire', 'deco', 'diamond', 'Marks the heart of a Crystal district. Nearby crystal-themed buildings gain appeal. Do not lick it.',
  { cost: 1300, unlock: 10, shape: 'circle', w: 0.9, appeal: 3, district: 14, districtTheme: 'crystal' },
  cyl(0, 0, 0, 0.8, 0.1, 0.8, '#C9D6EA', { n: 8 }), sphere(0, 0.0, 0, 0.66, 0.3, 0.6, '#9FB4D9', { n: 6 }),
  grp(1, [0, 1.0, 0], { anim: 'bob', sp: 0.3, amp: 0.05 },
    pyr(0, 1.0, 0, 0.4, 0.9, 0.4, '#B5A1FF', { e: 0.9 }), pyr(0, 1.0, 0, 0.4, 0.6, 0.4, '#9D8BEB', { e: 0.9, r: [180, 0, 0] })),
  pyr(0.24, 0.12, 0.1, 0.16, 0.5, 0.16, '#9BF6FF', { e: 0.8, r: [0, 30, -20] }), pyr(-0.24, 0.12, -0.06, 0.16, 0.44, 0.16, '#9BF6FF', { e: 0.8, r: [0, 10, 22] }),
  pyr(0, 0.12, -0.24, 0.14, 0.36, 0.14, '#D4A5FF', { e: 0.8, r: [-24, 0, 0] }),
  torus(0, 0.9, 0, 0.7, 0.04, 0.7, '#9BF6FF', { n: 10, e: 1, anim: 'spin', sp: 30, r: [12, 0, 0], pv: [0, 0.92, 0] }));

D('totem_rocket', 'Rocket Monument', 'deco', 'rocket', 'Marks the heart of a Retro-Rocket district. Nearby rocket-themed buildings gain appeal. Not a real rocket. Probably.',
  { cost: 1500, unlock: 13, shape: 'circle', w: 0.9, appeal: 3, district: 14, districtTheme: 'rocket' },
  cyl(0, 0, 0, 0.8, 0.1, 0.8, '#D8D3C4', { n: 8 }),
  cyl(0, 0.34, 0, 0.44, 1.0, 0.44, '#F5F0E1', { n: 8, taper: 0.25 }), cone(0, 1.34, 0, 0.34, 0.4, 0.34, '#D9534F', { n: 8 }),
  cyl(0, 0.7, 0, 0.45, 0.12, 0.45, '#D9534F', { n: 8 }),
  cyl(0, 1.0, 0.16, 0.16, 0.04, 0.16, '#9EE7FF', { n: 6, r: [90, 0, 0], e: 0.9 }),
  ring(3, 0.24, (x, z, a) => box(x, 0.1, z, 0.06, 0.5, 0.26, '#D9534F', { taper: 0.5, r: [0, a, 0] })),
  cone(0, 0.36, 0, 0.3, 0.26, 0.3, 'orange', { n: 5, e: 1, r: [180, 0, 0], anim: 'pulse', sp: 2.4, amp: 0.2 }),
  sphere(0, 1.74, 0, 0.1, 0.1, 0.1, '#FFD23F', { n: 5, e: 1 }));

// ------------------------------------------------------------------------------------------- purchasable plants
D('palm_tree', 'Palm Tree', 'nature', 'park', 'Instant holiday. Just add sunshine.',
  { cost: 40, unlock: 1, shape: 'circle', w: 1.0, appeal: 1.2 },
  cyl(0.06, 0, 0, 0.13, 0.5, 0.13, TRUNK2, { n: 6, r: [0, 0, 8] }), cyl(0, 0.48, 0, 0.11, 0.5, 0.11, TRUNK2, { n: 6, taper: 0.2, r: [0, 0, -4] }),
  [0, 72, 144, 216, 288].map(a => box(0.03, 0.94, 0, 0.16, 0.5, 0.05, a % 144 ? 'leaf' : 'leafdark', { taper: 0.75, r: [112, a, 0], sway: 0.7 })),
  sphere(0.03, 0.9, 0, 0.22, 0.16, 0.22, 'leafdark', { n: 5, sway: 0.5 }),
  sphere(0.08, 0.84, 0.05, 0.1, 0.1, 0.1, '#7A4A2A', { n: 5 }), sphere(-0.02, 0.84, -0.05, 0.1, 0.1, 0.1, '#7A4A2A', { n: 5 }));

D('lollipop_tree', 'Lollipop Tree', 'nature', 'park', 'Round, green and cheerful. Does not actually taste of lollipop. We checked.',
  { cost: 35, unlock: 1, shape: 'circle', w: 0.7, appeal: 1.2 },
  cyl(0, 0, 0, 0.14, 0.5, 0.14, TRUNK, { n: 6, taper: 0.2 }),
  sphere(0, 0.36, 0, 0.66, 0.62, 0.66, 'leafdark', { n: 8, sway: 0.4 }), sphere(0.1, 0.62, 0.06, 0.44, 0.42, 0.44, 'leaf', { n: 7, sway: 0.6 }),
  sphere(-0.16, 0.5, 0.14, 0.3, 0.28, 0.3, 'leaf', { n: 6, sway: 0.5 }));

D('pine_tree', 'Pointy Pine', 'nature', 'forest', 'Smells of forests and expensive candles.',
  { cost: 50, unlock: 4, shape: 'circle', w: 0.7, appeal: 1.3 },
  cyl(0, 0, 0, 0.12, 0.3, 0.12, TRUNK, { n: 5 }),
  cone(0, 0.2, 0, 0.68, 0.5, 0.68, '#3E8E6A', { n: 7, sway: 0.3 }), cone(0, 0.5, 0, 0.52, 0.46, 0.52, '#49A078', { n: 7, sway: 0.5 }), cone(0, 0.8, 0, 0.34, 0.42, 0.34, '#5BB58A', { n: 6, sway: 0.7 }));

D('blossom_tree', 'Blossom Tree', 'nature', 'filter_vintage', 'Sheds petals romantically. Sheds them on the pool filter less romantically.',
  { cost: 120, unlock: 6, shape: 'circle', w: 0.8, appeal: 2.2 },
  cyl(0, 0, 0, 0.14, 0.46, 0.14, '#6B4A3A', { n: 6, taper: 0.2, r: [0, 0, -6] }), cyl(0.04, 0.4, 0, 0.08, 0.34, 0.08, '#6B4A3A', { n: 5, r: [0, 0, 32] }),
  sphere(0.02, 0.5, 0, 0.6, 0.46, 0.6, '#FFB7D0', { n: 7, sway: 0.5 }), sphere(-0.2, 0.62, 0.06, 0.42, 0.36, 0.42, '#FFD1E0', { n: 6, sway: 0.6 }),
  sphere(0.2, 0.7, -0.08, 0.38, 0.32, 0.38, '#FF9EC0', { n: 6, sway: 0.6 }), sphere(0, 0.84, 0.04, 0.3, 0.26, 0.3, '#FFD1E0', { n: 6, sway: 0.7 }));

D('cactus', 'Friendly Cactus', 'nature', 'eco', 'Looks huggable. Is not huggable. The first-aid hut has a dedicated tweezers drawer.',
  { cost: 45, unlock: 5, shape: 'circle', w: 0.6, appeal: 1.2 },
  cyl(0, 0, 0, 0.2, 0.66, 0.2, '#5FAE6B', { n: 6 }), dome(0, 0.66, 0, 0.2, 0.1, 0.2, '#5FAE6B', { n: 6 }),
  cyl(0.1, 0.32, 0, 0.11, 0.2, 0.11, '#6CBF78', { n: 5, r: [0, 0, -90] }), cyl(0.25, 0.3, 0, 0.11, 0.28, 0.11, '#6CBF78', { n: 5 }), dome(0.25, 0.58, 0, 0.11, 0.06, 0.11, '#6CBF78', { n: 5 }),
  cyl(-0.1, 0.22, 0, 0.1, 0.16, 0.1, '#6CBF78', { n: 5, r: [0, 0, 90] }), cyl(-0.22, 0.2, 0, 0.1, 0.2, 0.1, '#6CBF78', { n: 5 }), dome(-0.22, 0.4, 0, 0.1, 0.06, 0.1, '#6CBF78', { n: 5 }),
  sphere(0.04, 0.72, 0.02, 0.1, 0.08, 0.1, 'pink', { n: 5 }));

D('alien_tree', 'Glowbulb Tree', 'nature', 'bubble_chart', 'Imported from somewhere with fewer safety regulations. Glows at night; purrs if stroked.',
  { cost: 240, unlock: 11, shape: 'circle', w: 0.96, appeal: 3 },
  cyl(0, 0, 0, 0.16, 0.6, 0.16, '#6C5B9E', { n: 6, taper: 0.4, r: [0, 0, 6] }),
  cyl(-0.05, 0.52, 0, 0.07, 0.4, 0.07, '#6C5B9E', { n: 5, r: [0, 0, 40] }), cyl(-0.05, 0.52, 0, 0.07, 0.36, 0.07, '#6C5B9E', { n: 5, r: [0, 0, -46] }), cyl(-0.05, 0.52, 0, 0.07, 0.3, 0.07, '#6C5B9E', { n: 5, r: [44, 0, 0] }),
  sphere(-0.33, 0.74, 0, 0.3, 0.3, 0.3, '#FF8FD0', { n: 6, e: 0.8, sway: 0.5 }), sphere(0.22, 0.68, 0, 0.26, 0.26, 0.26, '#7DF9FF', { n: 6, e: 0.8, sway: 0.5 }),
  sphere(-0.05, 0.66, 0.22, 0.22, 0.22, 0.22, '#FFE066', { n: 6, e: 0.8, sway: 0.5 }), sphere(-0.03, 0.82, 0, 0.34, 0.34, 0.34, '#C59BFF', { n: 6, e: 0.8, sway: 0.6 }));

D('shrub', 'Shrub', 'nature', 'grass', 'A bush with ambitions. It has none. It is a bush.',
  { cost: 15, unlock: 1, shape: 'circle', w: 0.5, appeal: 0.6 },
  sphere(0, -0.04, 0, 0.44, 0.34, 0.44, 'leafdark', { n: 6, sway: 0.3 }), sphere(0.1, 0.1, 0.06, 0.3, 0.26, 0.3, 'leaf', { n: 6, sway: 0.4 }), sphere(-0.12, 0.04, -0.06, 0.26, 0.24, 0.26, 'leaf', { n: 5, sway: 0.4 }));

D('fern', 'Tropical Fern', 'nature', 'eco', 'Prehistoric, leafy and thoroughly unbothered.',
  { cost: 20, unlock: 2, shape: 'circle', w: 0.7, appeal: 0.8 },
  [0, 60, 120, 180, 240, 300].map((a, i) => box(0, 0.02, 0, 0.14, 0.38, 0.03, i % 2 ? 'leaf' : 'leafdark', { taper: 0.8, r: [62, a, 0], sway: 0.6 })),
  box(0, 0, 0, 0.1, 0.3, 0.03, 'leaf', { taper: 0.8, sway: 0.6 }));

D('boulder', 'Scenic Boulder', 'nature', 'landscape', 'A rock. Placed with enormous care to look as though nobody placed it.',
  { cost: 20, unlock: 1, shape: 'circle', w: 0.76, appeal: 0.6 },
  sphere(0, -0.08, 0, 0.6, 0.46, 0.5, ROCK, { n: 6, r: [0, 20, 0] }), sphere(0.2, -0.06, 0.14, 0.32, 0.26, 0.3, ROCK2, { n: 5 }), sphere(-0.16, 0.2, -0.04, 0.2, 0.08, 0.2, 'leaf', { n: 5 }));


D('sunflowers', 'Sunflower Patch', 'nature', 'wb_sunny', 'Taller than most guests and twice as cheerful. They follow the sun round, which is more than the staff do.',
  { cost: 40, unlock: 2, shape: 'circle', w: 0.7, appeal: 1.1 },
  [[-0.12, 0.06, 0.9], [0.14, -0.02, 1.05], [0.0, -0.16, 0.8]].map(([x, z, h]) => [
    cyl(x, 0, z, 0.04, h, 0.04, '#5FAE6B', { n: 4, sway: 0.4 }),
    cyl(x, h - 0.04, z, 0.3, 0.05, 0.3, 'yellow', { n: 8, r: [70, 0, 0], sway: 0.5 }),
    cyl(x, h - 0.04, z + 0.02, 0.14, 0.05, 0.14, '#7A4A2A', { n: 6, r: [70, 0, 0], sway: 0.5 })]),
  box(-0.06, 0.34, 0.06, 0.16, 0.03, 0.08, 'leaf', { r: [0, 0, -25] }), box(0.2, 0.46, -0.02, 0.16, 0.03, 0.08, 'leaf', { r: [0, 0, 25] }));

D('bamboo', 'Bamboo Grove', 'nature', 'grass', 'Grows thirty centimetres a day, so the gardeners measure it before lunch and again after, for fun.',
  { cost: 70, unlock: 3, shape: 'circle', w: 0.7, appeal: 1.4 },
  sphere(0, -0.04, 0, 0.5, 0.14, 0.5, 'leafdark', { n: 6 }),
  [[0, 0, 1.3], [0.14, 0.1, 1.05], [-0.13, 0.08, 1.15], [0.06, -0.14, 0.95], [-0.12, -0.12, 0.85]].map(([x, z, h], i) => cyl(x, 0, z, 0.06, h, 0.06, i % 2 ? '#8CC46A' : '#7AB55C', { n: 5, sway: 0.5 })),
  [[0.02, 1.1, 0.02, 30], [-0.1, 0.92, 0.06, -60], [0.1, 0.86, 0.06, 120], [0.02, 0.74, -0.1, 210]].map(([x, y, z, a], i) => box(x, y, z, 0.12, 0.26, 0.03, i % 2 ? 'leaf' : 'leafdark', { taper: 0.8, r: [50, a, 0], sway: 0.7 })));

D('weeping_willow', 'Weeping Willow', 'nature', 'park', 'Graceful, drooping and a little melancholy. Lovely beside water, or beside the accounts department.',
  { cost: 180, unlock: 6, shape: 'circle', w: 1.1, appeal: 2.6 },
  cyl(0, 0, 0, 0.18, 1.0, 0.18, TRUNK, { n: 6, taper: 0.3 }), cyl(0.02, 0.6, 0, 0.07, 0.4, 0.07, TRUNK, { n: 5, r: [0, 0, -35] }),
  dome(0, 0.92, 0, 0.92, 0.36, 0.92, '#7DB36A', { n: 8, sway: 0.4 }), dome(0.06, 1.14, 0.04, 0.5, 0.2, 0.5, '#8CC46A', { n: 7, sway: 0.5 }),
  ring(7, 0.4, (x, z, a, i) => box(x, 0.98, z, 0.17, 0.66, 0.05, i % 2 ? '#8CC46A' : '#6AA65C', { taper: 0.65, r: [174, a, 0], sway: 0.6 }), 10));

D('giant_bonsai', 'Giant Bonsai', 'nature', 'spa', 'Three hundred years old and trimmed daily with nail scissors. It has outlived four head gardeners.',
  { cost: 900, unlock: 9, shape: 'circle', w: 1.0, appeal: 4.5 },
  box(0, 0, 0, 0.8, 0.06, 0.5, TRUNK), box(0, 0.22, 0, 0.72, 0.16, 0.44, '#3F6E9E', { taper: 0.12, r: [180, 0, 0] }),
  box(0, 0.2, 0, 0.66, 0.03, 0.38, SOIL),
  beam('cyl', [0.05, 0.2, 0], [-0.12, 0.5, 0.02], 0.12, 0.12, '#6B4A3A', { n: 5 }), beam('cyl', [-0.12, 0.5, 0.02], [0.1, 0.78, -0.02], 0.1, 0.1, '#6B4A3A', { n: 5 }),
  beam('cyl', [-0.08, 0.55, 0.02], [-0.3, 0.64, 0.04], 0.06, 0.06, '#6B4A3A', { n: 4 }),
  sphere(-0.3, 0.6, 0.04, 0.34, 0.14, 0.28, 'leafdark', { n: 7, sway: 0.2 }), sphere(0.08, 0.74, -0.02, 0.46, 0.18, 0.36, 'leaf', { n: 7, sway: 0.2 }),
  sphere(0.26, 0.54, 0.06, 0.26, 0.12, 0.24, 'leafdark', { n: 6, sway: 0.2 }), sphere(0.0, 0.88, 0.0, 0.28, 0.12, 0.24, 'leaf', { n: 6, sway: 0.3 }),
  sphere(0.2, 0.2, 0.1, 0.14, 0.08, 0.12, ROCK, { n: 5 }));

D('money_tree', 'Money Tree', 'nature', 'savings', 'It really does grow on trees. Each coin is worth exactly what it costs to polish it.',
  { cost: 9000, unlock: 14, shape: 'circle', w: 1.0, appeal: 9 },
  cyl(0, 0.24, 0, 0.6, 0.24, 0.6, GOLD2, { n: 8, taper: 0.2, r: [180, 0, 0] }), cyl(0, 0.22, 0, 0.54, 0.03, 0.54, SOIL, { n: 8 }),
  cyl(0, 0.24, 0, 0.14, 0.5, 0.14, '#7A5A3A', { n: 6, taper: 0.3 }),
  sphere(0, 0.62, 0, 0.84, 0.6, 0.84, 'leafdark', { n: 7, sway: 0.3 }), sphere(0.12, 0.88, 0.08, 0.5, 0.4, 0.5, 'leaf', { n: 7, sway: 0.4 }),
  ring(5, 0.36, (x, z, a, i) => cyl(x, 0.66 + (i % 2) * 0.2, z, 0.2, 0.03, 0.2, GOLD, { n: 6, e: 0.4, r: [90, a, 0], anim: 'spin', sp: 60 + i * 12, pv: [x, 0.74 + (i % 2) * 0.2, z] }), 20),
  cyl(0.3, 0, 0.3, 0.12, 0.06, 0.12, GOLD, { n: 6, e: 0.3 }));

D('tree_of_light', 'Tree of Light', 'nature', 'auto_awesome', 'Silver bark, crystal leaves and a soft glow that hums a different tune to every guest.',
  { cost: 30000, unlock: 17, shape: 'circle', w: 1.4, appeal: 12 },
  cyl(0, 0, 0, 1.2, 0.06, 1.2, MARBLE, { n: 10 }), cyl(0, 0.06, 0, 1.0, 0.012, 1.0, '#9BF6FF', { n: 10, e: 1 }),
  cyl(0, 0.06, 0, 0.24, 0.9, 0.24, '#E8EEF5', { n: 7, taper: 0.4 }),
  beam('cyl', [0, 0.66, 0], [-0.32, 1.0, 0.06], 0.08, 0.08, '#E8EEF5', { n: 5 }), beam('cyl', [0, 0.76, 0], [0.3, 1.06, -0.08], 0.08, 0.08, '#E8EEF5', { n: 5 }),
  sphere(-0.34, 0.86, 0.06, 0.5, 0.42, 0.5, '#9BF6FF', { n: 6, e: 0.8, sway: 0.3 }), sphere(0.3, 0.94, -0.08, 0.46, 0.4, 0.46, '#D4A5FF', { n: 6, e: 0.8, sway: 0.3 }),
  sphere(0, 1.1, 0, 0.58, 0.5, 0.58, '#FFF3B0', { n: 6, e: 0.8, sway: 0.4 }),
  grp(1, [0, 1.0, 0], { anim: 'spin', sp: 20 }, sphere(0.52, 0.7, 0.2, 0.08, 0.08, 0.08, 'white', { n: 4, e: 1 }),
    sphere(-0.42, 1.44, -0.3, 0.08, 0.08, 0.08, 'white', { n: 4, e: 1 }), sphere(0.16, 0.4, -0.5, 0.07, 0.07, 0.07, 'white', { n: 4, e: 1 })));

// Unlock levels in one place so the progression curve is easy to read (2–3 new toys most levels).
const UNLOCK = {
  1: ['street_lamp', 'bench', 'bin', 'flower_bed', 'palm_tree', 'lollipop_tree', 'shrub', 'boulder', 'deck_chairs'],
  2: ['tiki_torch', 'parasol_set', 'signpost', 'sandcastle', 'planter', 'hedge', 'flag_pole', 'fern', 'bunting', 'surfboard_rack', 'sunflowers'],
  3: ['picnic_table', 'hammock', 'fountain_small', 'bird_bath', 'tulip_row', 'topiary_ball', 'lifeguard_tower', 'lantern_gate', 'bamboo'],
  4: ['fire_pit', 'statue_flamingo', 'wind_spinner', 'pine_tree', 'totem_tiki', 'garden_swing'],
  5: ['koi_pond', 'flower_arch', 'selfie_frame', 'cactus'],
  6: ['statue_gnome', 'welcome_arch', 'balloon_arch', 'blossom_tree', 'gazebo', 'weeping_willow'],
  7: ['telescope', 'fountain_grand', 'topiary_dino', 'totem_neon', 'neon_palm', 'hot_air_balloon'],
  8: ['sculpture_modern', 'neon_heart', 'windmill'],
  9: ['clock_tower', 'bandstand', 'giant_bonsai'],
  10: ['crystal_cluster', 'totem_crystal', 'hedge_maze'],
  11: ['alien_tree', 'dancing_fountain'],
  12: ['statue_duck', 'marble_colonnade'],
  13: ['totem_rocket'],
  14: ['ufo_lamp', 'diamond_dolphins', 'money_tree'],
  15: ['snowman', 'pocket_moon', 'golden_gates'],
  16: ['holo_tree', 'floating_isle'],
  17: ['gravity_fountain', 'golden_palm', 'tree_of_light'],
  18: ['crown_jewel'],
  20: ['founder_statue'],
};
for (const [level, ids] of Object.entries(UNLOCK)) for (const id of ids) {
  const d = list.find(x => x.id === id);
  if (!d) throw new Error(`UNLOCK table names unknown decoration '${id}'`);
  d.unlock = +level;
}
const unlisted = list.filter(d => !Object.values(UNLOCK).flat().includes(d.id)).map(d => d.id);
if (unlisted.length) throw new Error('decorations missing from the UNLOCK table: ' + unlisted.join(', '));

export default { buildings: list };
