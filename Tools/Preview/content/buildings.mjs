// Planet Resort — facilities. Front of every building is +Z. Scale: a tourist is 0.22 tall, a door ~0.4.
// Colour slots: primary/secondary/roof/accent follow the colour scheme; trim/wood/stone/metal/glass/light
// follow the architectural theme; hex and named colours never change.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, flat, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush, palm } from './lib.mjs';

const list = [];
function B(id, name, cat, icon, desc, stats, ...parts) {
  list.push({ id, name, cat, icon, desc, ...stats, parts: flat(parts) });
}
const BUN = '#DFA050', BUN2 = '#EDB663', PATTY = '#7A4A2A', CREAM = '#FFF3D6', MINT = '#A8E6CF', WAFFLE = '#E0A860', STEAM = '#FFFFFF';
const puff = (x, y, z, s, g, sp = 0.35, amp = 0.08) => sphere(x, y, z, s, s * 0.8, s, STEAM, { n: 6, g, anim: 'bob', sp, amp, pv: [x, y, z] });

// =============================================================================================== PORTS
B('landing_pad', 'Landing Pad', 'port', 'flight_land', "A big friendly circle that says 'land here, bring wallets'.",
  { cost: 1500, upkeep: 40, unlock: 1, shape: 'circle', w: 4.2, capacity: 8, staff: 1 },
  cyl(0, 0, 0, 4.1, 0.1, 4.1, 'stone', { n: 20 }),
  cyl(0, 0.1, 0, 3.6, 0.03, 3.6, 'dark', { n: 20 }),
  torus(0, 0.085, 0, 3.1, 0.09, 3.1, 'accent', { n: 18, e: 0.6 }),
  cyl(0, 0.13, 0, 1.3, 0.012, 1.3, 'white', { n: 12 }),
  cyl(0, 0.142, 0, 0.98, 0.012, 0.98, 'dark', { n: 12 }),
  cyl(0, 0.154, 0, 0.42, 0.012, 0.42, 'accent', { n: 8, e: 0.7 }),
  ring(6, 1.92, (x, z) => sphere(x, 0.06, z, 0.14, 0.14, 0.14, 'light', { e: 1, n: 5 }), 30),
  // control kiosk, back-left
  cyl(-1.2, 0.1, -1.2, 0.52, 0.85, 0.52, 'primary', { n: 8, taper: 0.12 }),
  cyl(-1.2, 0.9, -1.2, 0.64, 0.22, 0.64, 'glass', { n: 8, e: 0.85 }),
  dome(-1.2, 1.12, -1.2, 0.74, 0.26, 0.74, 'roof', { n: 8 }),
  cyl(-1.2, 1.34, -1.2, 0.035, 0.4, 0.035, 'metal', { n: 4 }),
  sphere(-1.2, 1.72, -1.2, 0.12, 0.12, 0.12, 'red', { e: 1, n: 6, anim: 'pulse', sp: 1.2, amp: 0.3 }),
  // arrivals gate, front
  mirror(cyl(0.56, 0.1, 1.8, 0.1, 0.6, 0.1, 'trim', { n: 6 })),
  box(0, 0.64, 1.8, 1.32, 0.22, 0.1, 'secondary'),
  box(0, 0.69, 1.846, 0.92, 0.12, 0.03, 'accent', { e: 0.7 }),
  // windsock, back-right
  cyl(1.2, 0.1, -1.25, 0.04, 0.95, 0.04, 'metal', { n: 4 }),
  cone(1.2, 0.98, -1.25, 0.16, 0.42, 0.16, 'orange', { n: 6, r: [0, 0, -78], anim: 'sway', sp: 0.6, amp: 0.06 }),
  // luggage trolley
  box(1.5, 0.1, 0.72, 0.3, 0.06, 0.52, 'metal'),
  box(1.5, 0.16, 0.6, 0.22, 0.16, 0.15, 'red'), box(1.5, 0.16, 0.82, 0.2, 0.2, 0.15, 'blue'), box(1.5, 0.32, 0.62, 0.16, 0.1, 0.12, 'yellow'),
  lvl(2, cyl(-1.8, 0.1, 0.4, 0.05, 0.55, 0.05, 'metal', { n: 4 }),
    dome(-1.8, 0.82, 0.4, 0.42, 0.16, 0.42, 'white', { n: 8, r: [150, 0, 0], anim: 'spin', sp: 60 }),
    [0.95, 1.2, 1.45].map(z => box(0, 0.132, z, 0.5, 0.012, 0.12, 'accent', { e: 0.8 }))),
  lvl(3, torus(0, 0.1, 0, 3.75, 0.07, 3.75, 'light', { n: 20, e: 1 }),
    box(1.58, 0.1, -0.45, 0.44, 0.5, 0.62, 'primary', { r: [0, -16, 0] }), box(1.58, 0.6, -0.45, 0.5, 0.08, 0.68, 'roof', { r: [0, -16, 0] }),
    box(1.36, 0.22, -0.39, 0.04, 0.24, 0.4, 'glass', { r: [0, -16, 0], e: 0.85 })),
);

B('star_port', 'Grand Spaceport', 'port', 'rocket_launch', 'Handles the really big ships. Duty-free the size of a moon. Lost luggage sent to an actual moon.',
  { cost: 26000, upkeep: 620, unlock: 9, shape: 'circle', w: 6.0, capacity: 64, staff: 4, appeal: 1 },
  cyl(0, 0, 0, 5.9, 0.1, 5.9, 'stone', { n: 24 }),
  cyl(0, 0.1, 0, 5.1, 0.03, 5.1, 'dark', { n: 24 }),
  torus(0, 0.085, 0, 4.3, 0.1, 4.3, 'accent', { n: 22, e: 0.6 }),
  cyl(0, 0.13, 0, 1.9, 0.012, 1.9, 'white', { n: 14 }),
  cyl(0, 0.142, 0, 1.5, 0.012, 1.5, 'secondary', { n: 14 }),
  cyl(0, 0.154, 0, 0.6, 0.012, 0.6, 'white', { n: 8, e: 0.5 }),
  ring(6, 2.8, (x, z) => sphere(x, 0.06, z, 0.16, 0.16, 0.16, 'light', { e: 1, n: 5 }), 60),
  // terminal arc along the back
  ring(3, 2.42, (x, z, a) => [
    box(x, 0.1, z, 1.3, 0.76, 0.74, 'primary', { r: [0, a, 0] }),
    box(x, 0.86, z, 1.4, 0.1, 0.84, 'roof', { r: [0, a, 0] }),
    box(x * 0.84, 0.3, z * 0.84, 1.1, 0.36, 0.05, 'glass', { r: [0, a, 0], e: 0.85 }),
  ], 143, 74),
  dome(0, 0.94, -2.42, 0.9, 0.4, 0.62, 'glass', { n: 10, e: 0.7 }),
  // control tower, left
  cyl(-2.4, 0.1, 0, 0.62, 1.9, 0.62, 'primary', { n: 8, taper: 0.22 }), cyl(-2.4, 1.0, 0, 0.62, 0.16, 0.62, 'accent', { n: 8 }),
  cyl(-2.4, 2.0, 0, 1.0, 0.14, 1.0, 'secondary', { n: 10 }),
  cyl(-2.4, 2.14, 0, 0.9, 0.28, 0.9, 'glass', { n: 10, e: 0.9 }),
  dome(-2.4, 2.42, 0, 1.06, 0.32, 1.06, 'roof', { n: 10 }),
  cyl(-2.4, 2.7, 0, 0.04, 0.5, 0.04, 'metal', { n: 4 }),
  sphere(-2.4, 3.16, 0, 0.15, 0.15, 0.15, 'red', { e: 1, n: 6, anim: 'pulse', sp: 1.2, amp: 0.3 }),
  // departures gate, front
  mirror(cyl(0.86, 0.1, 2.6, 0.2, 0.86, 0.2, 'trim', { n: 6 })),
  box(0, 0.92, 2.6, 2.0, 0.28, 0.16, 'secondary'),
  box(0, 0.98, 2.676, 1.4, 0.16, 0.03, 'accent', { e: 0.8 }),
  // fuel tanks + radar, right
  sphere(2.38, 0.08, -0.4, 0.62, 0.62, 0.62, 'white', { n: 8 }), sphere(2.38, 0.08, 0.32, 0.5, 0.5, 0.5, 'white', { n: 8 }),
  cyl(1.85, 0.1, 1.55, 0.07, 1.1, 0.07, 'metal', { n: 5 }),
  dome(1.85, 1.42, 1.55, 0.6, 0.22, 0.6, 'white', { n: 8, r: [150, 0, 0], anim: 'spin', sp: 50 }),
  lvl(2, cyl(-1.85, 0.1, 1.55, 0.07, 1.5, 0.07, 'metal', { n: 5 }), box(-1.85, 1.56, 1.55, 0.5, 0.12, 0.14, 'dark', { r: [0, 50, 0] }),
    box(-1.78, 1.54, 1.49, 0.44, 0.1, 0.04, 'light', { r: [0, 50, 0], e: 1 })),
  lvl(3, torus(-2.4, 2.86, 0, 1.12, 0.07, 1.12, 'light', { n: 12, e: 1, anim: 'pulse', sp: 0.6, amp: 0.12 })),
);

// =============================================================================================== STAY
B('beach_bungalow', 'Beach Bungalow', 'stay', 'cottage', "Four walls, one roof and a hammock. Guests call it 'rustic'. You call it 'cheap'.",
  { cost: 800, upkeep: 20, unlock: 1, w: 2.0, d: 2.0, capacity: 6, price: 40, need: 'rest', satisfy: 100, activity: 'sleep', staff: 1 },
  box(0, 0, 0, 1.9, 0.12, 1.9, 'wood'),
  box(0, 0.12, -0.26, 1.3, 0.64, 1.1, 'primary', { taper: 0.05 }),
  roof(0, 0.76, -0.26, 1.64, 0.56, 1.36, 'roof'),
  box(0, 1.27, -0.26, 0.14, 0.08, 1.42, 'secondary'),
  door(0, 0.12, 0.27, 0.28, 0.4),
  win(-0.4, 0.34, 0.27, 0.22, 0.24), win(0.4, 0.34, 0.27, 0.22, 0.24),
  cyl(0, 0.9, 0.4, 0.26, 0.04, 0.26, 'glass', { n: 8, r: [90, 0, 0], e: 0.8 }),
  box(0, 0.6, 0.4, 0.56, 0.05, 0.3, 'accent', { r: [12, 0, 0] }),
  sphere(0.24, 0.5, 0.32, 0.1, 0.1, 0.1, 'light', { e: 1, n: 5 }),
  // hammock + lounger on the deck
  cyl(0.3, 0.12, 0.74, 0.06, 0.44, 0.06, 'wood', { n: 5 }), cyl(0.86, 0.12, 0.74, 0.06, 0.44, 0.06, 'wood', { n: 5 }),
  sphere(0.58, 0.24, 0.74, 0.56, 0.12, 0.24, 'accent', { n: 6, anim: 'swing', ax: [1, 0, 0], sp: 0.3, amp: 6, pv: [0.58, 0.5, 0.74] }),
  lounger(-0.6, 0.12, 0.66, 'white', 18),
  lvl(2, sphere(-0.78, 0.1, 0.1, 0.07, 0.78, 0.2, 'pink', { n: 6, r: [0, 0, -9] }), box(-0.4, 0.27, 0.32, 0.28, 0.07, 0.08, 'wood'),
    sphere(-0.46, 0.31, 0.32, 0.1, 0.1, 0.1, 'pink', { n: 5 }), sphere(-0.34, 0.31, 0.32, 0.1, 0.1, 0.1, 'yellow', { n: 5 }),
    mirror(lamp(0.86, 0.12, -0.84, 0.5))),
  lvl(3, box(0.36, 0.9, -0.6, 0.22, 0.46, 0.22, 'stone'), box(0.36, 1.36, -0.6, 0.28, 0.06, 0.28, 'dark'),
    parasol(-0.62, 0.12, 0.62, 'secondary', 0.56, 0.7), puff(0.36, 1.52, -0.6, 0.14, 2, 0.3)),
);

B('pod_hotel', 'Snooze Pods', 'stay', 'single_bed', 'Cosy sleeping capsules. Marketing insists the word is "snug", not "drawer".',
  { cost: 2600, upkeep: 70, unlock: 3, w: 2.6, d: 2.0, capacity: 12, price: 60, need: 'rest', satisfy: 100, activity: 'sleep', staff: 1 },
  box(0, 0, -0.1, 2.5, 0.1, 1.6, 'trim'),
  box(0, 0.1, -0.75, 2.4, 1.36, 0.3, 'primary'),
  box(0, 0.74, -0.1, 2.4, 0.06, 1.3, 'trim'),
  box(0, 1.42, -0.1, 2.5, 0.1, 1.5, 'roof'),
  mirror(box(1.17, 0.1, -0.1, 0.07, 1.32, 1.3, 'metal')),
  [0.42, 1.08].map(y => [-0.75, 0, 0.75].map(x => [
    cyl(x, y, -0.62, 0.6, 1.12, 0.6, 'secondary', { n: 8, r: [90, 0, 0] }),
    cyl(x, y, 0.5, 0.44, 0.03, 0.44, 'glass', { n: 8, r: [90, 0, 0], e: 0.85 }),
  ])),
  // ladder + the obligatory giant Z
  box(1.0, 0.1, 0.66, 0.2, 1.36, 0.04, 'metal', { r: [-6, 0, 0] }),
  grp(1, [-0.7, 1.75, 0.2], { anim: 'bob', sp: 0.3, amp: 0.06 },
    box(-0.7, 2.02, 0.2, 0.4, 0.09, 0.08, 'accent', { e: 0.8 }), box(-0.7, 1.75, 0.2, 0.4, 0.09, 0.08, 'accent', { e: 0.8 }),
    box(-0.86, 1.78, 0.2, 0.09, 0.42, 0.08, 'accent', { e: 0.8, r: [0, 0, -50] })),
  cyl(-0.7, 1.52, 0.2, 0.05, 0.24, 0.05, 'metal', { n: 4 }),
  lvl(2, [0.1, 0.85].map(x => [cyl(x, 1.82, -0.62, 0.6, 1.12, 0.6, 'secondary', { n: 8, r: [90, 0, 0] }),
    cyl(x, 1.82, 0.5, 0.44, 0.03, 0.44, 'glass', { n: 8, r: [90, 0, 0], e: 0.85 })])),
  lvl(3, box(0.475, 2.12, -0.1, 1.5, 0.08, 1.4, 'roof'), cyl(0.475, 2.2, -0.3, 0.04, 0.4, 0.04, 'metal', { n: 4 }),
    sphere(0.475, 2.58, -0.3, 0.12, 0.12, 0.12, 'light', { e: 1, n: 6 })),
);

B('resort_hotel', 'Sunset Resort Hotel', 'stay', 'hotel', 'Sea views from every room, if you lean out far enough. Please do not lean out that far.',
  { cost: 7500, upkeep: 190, unlock: 6, w: 3.6, d: 2.8, capacity: 24, price: 110, need: 'rest', satisfy: 100, activity: 'sleep', staff: 2, appeal: 1 },
  box(0, 0, -0.35, 2.5, 1.5, 1.6, 'primary'),
  box(0, 0.74, -0.35, 2.56, 0.07, 1.66, 'trim'),
  box(0, 1.5, -0.35, 2.7, 0.12, 1.8, 'roof'),
  mirror(box(1.48, 0, -0.35, 0.5, 0.8, 1.3, 'primary'), box(1.48, 0.8, -0.35, 0.56, 0.08, 1.36, 'secondary')),
  door(0, 0, 0.45, 0.4, 0.46),
  mirror(win(0.5, 0.2, 0.45, 0.26, 0.3), win(0.95, 0.2, 0.45, 0.26, 0.3)),
  [-0.95, -0.475, 0, 0.475, 0.95].map(x => win(x, 0.95, 0.45, 0.26, 0.32)),
  box(0, 0.86, 0.56, 2.4, 0.05, 0.22, 'secondary'), box(0, 0.91, 0.66, 2.4, 0.1, 0.03, 'trim'),
  // entrance canopy + sign
  box(0, 0.56, 0.72, 0.9, 0.07, 0.6, 'accent'), mirror(cyl(0.38, 0, 0.95, 0.06, 0.56, 0.06, 'trim', { n: 5 })),
  box(0, 1.62, 0.42, 1.3, 0.26, 0.06, 'accent', { e: 0.8 }),
  mirror(parasol(1.48, 0.88, -0.2, 'accent', 0.42, 0.5)),
  mirror(bush(1.3, 0, 0.75, 0.36)),
  lvl(2, box(0, 1.62, -0.42, 2.0, 0.66, 1.36, 'primary'), box(0, 2.28, -0.42, 2.16, 0.1, 1.5, 'roof'),
    [-0.66, -0.22, 0.22, 0.66].map(x => win(x, 1.8, 0.26, 0.24, 0.3))),
  lvl(3, dome(0, 2.38, -0.42, 0.9, 0.4, 0.9, 'secondary', { n: 10 }), cyl(0, 2.74, -0.42, 0.04, 0.5, 0.04, 'metal', { n: 4 }),
    box(0.13, 3.06, -0.42, 0.26, 0.16, 0.02, 'accent', { anim: 'sway', sp: 0.7, amp: 0.05 })),
);

B('overwater_villas', 'Overwater Villas', 'stay', 'houseboat', 'Floating luxury for guests who find the beach too close to other people.',
  { cost: 14000, upkeep: 340, unlock: 9, w: 3.6, d: 3.0, capacity: 18, price: 220, need: 'rest', satisfy: 100, activity: 'sleep', staff: 2, water: true, appeal: 2 },
  box(0, 0.04, 0, 3.6, 0.1, 3.0, 'wood'),
  box(0, 0.14, 0.55, 0.7, 0.02, 1.9, 'trim'),
  // three thatched huts
  [[-1.12, -0.5, 1], [1.12, -0.5, 1], [0, -0.74, 1.1]].map(([x, z, s]) => [
    cyl(x, 0.14, z, 0.95 * s, 0.56, 0.95 * s, 'primary', { n: 8 }),
    cone(x, 0.66, z, 1.3 * s, 0.62 * s, 1.3 * s, 'roof', { n: 8 }),
    box(x, 0.14, z + 0.46 * s, 0.24, 0.36, 0.06, 'glass', { e: 0.85 }),
  ]),
  sphere(0, 1.3, -0.74, 0.12, 0.12, 0.12, 'accent', { n: 5 }),
  // plunge pool, loungers, lanterns
  box(-1.1, 0.14, 0.85, 1.0, 0.03, 0.8, 'trim'), box(-1.1, 0.15, 0.85, 0.84, 0.03, 0.64, 'water', { e: 0.35 }),
  lounger(0.85, 0.14, 0.75, 'white', -15), lounger(1.2, 0.14, 0.8, 'white', -15),
  parasol(1.45, 0.14, 0.35, 'accent', 0.5, 0.6),
  mirror(lamp(0.5, 0.14, 1.36, 0.5)),
  mirror(box(1.74, 0.14, -0.1, 0.05, 0.2, 2.6, 'trim')),
  torus(-0.35, 0.3, 1.38, 0.26, 0.07, 0.26, 'red', { n: 8, r: [90, 0, 0] }),
  lvl(2, box(-1.1, 0.19, 0.85, 0.3, 0.05, 0.2, 'accent', { anim: 'bob', sp: 0.4, amp: 0.015 }), palm(1.5, 0.14, -1.15, 0.8, 0.8)),
  lvl(3, cyl(1.0, 0.14, -1.25, 0.04, 1.1, 0.04, 'wood', { n: 4 }), box(1.12, 1.06, -1.25, 0.24, 0.15, 0.02, 'accent', { anim: 'sway', sp: 0.7, amp: 0.05 }),
    sphere(-1.12, 1.26, -0.5, 0.1, 0.1, 0.1, 'light', { e: 1, n: 5 }), sphere(1.12, 1.26, -0.5, 0.1, 0.1, 0.1, 'light', { e: 1, n: 5 })),
);

B('luxury_tower', 'Stardust Tower', 'stay', 'apartment', 'Forty floors of five-star indulgence. The lift music has its own conductor.',
  { cost: 34000, upkeep: 850, unlock: 13, shape: 'circle', w: 3.2, capacity: 48, price: 400, need: 'rest', satisfy: 100, activity: 'sleep', staff: 4, appeal: 3 },
  cyl(0, 0, 0, 2.8, 0.46, 2.8, 'primary', { n: 12 }),
  cyl(0, 0.14, 0, 2.84, 0.2, 2.84, 'glass', { n: 12, e: 0.8 }),
  cyl(0, 0.46, 0, 2.94, 0.08, 2.94, 'secondary', { n: 12 }),
  door(0, 0, 1.36, 0.44, 0.4), box(0, 0.44, 1.4, 0.7, 0.06, 0.24, 'accent'),
  // three tiers, each a little slimmer, with balcony rings between
  [[0.54, 2.1, 1.3], [1.92, 1.76, 1.2], [3.2, 1.42, 1.1]].map(([y, d, h], i) => [
    cyl(0, y, 0, d, h, d, 'primary', { n: 12 }),
    cyl(0, y + h * 0.2, 0, d + 0.04, h * 0.22, d + 0.04, 'glass', { n: 12, e: 0.85 }),
    cyl(0, y + h * 0.6, 0, d + 0.04, h * 0.22, d + 0.04, 'glass', { n: 12, e: 0.85 }),
    cyl(0, y + h, 0, d + 0.24, 0.08, d + 0.24, i === 2 ? 'roof' : 'secondary', { n: 12 }),
  ]),
  // sky lounge
  cyl(0, 4.74, 0, 2.3, 0.36, 2.3, 'secondary', { n: 14, taper: 0.4, r: [180, 0, 0] }),
  cyl(0, 4.74, 0, 2.18, 0.26, 2.18, 'glass', { n: 14, e: 0.9 }),
  dome(0, 5.0, 0, 2.4, 0.4, 2.4, 'roof', { n: 14 }),
  cyl(0, 5.36, 0, 0.07, 0.66, 0.07, 'metal', { n: 5 }),
  sphere(0, 5.98, 0, 0.18, 0.18, 0.18, 'light', { e: 1, n: 6, anim: 'pulse', sp: 0.8, amp: 0.3 }),
  ring(4, 1.2, (x, z) => bush(x, 0.52, z, 0.3), 45),
  lvl(2, ring(4, 0.98, (x, z) => bush(x, 1.92, z, 0.24), 0), ring(4, 0.82, (x, z) => sphere(x, 3.2, z, 0.14, 0.14, 0.14, 'light', { n: 5, e: 1 }), 45)),
  lvl(3, torus(0, 5.6, 0, 1.5, 0.07, 1.5, 'accent', { n: 14, e: 1, r: [14, 0, 0], anim: 'spin', sp: 30, pv: [0, 5.6, 0] }),
    torus(0, 4.72, 0, 2.5, 0.06, 2.5, 'light', { n: 14, e: 1 })),
);

// =============================================================================================== FOOD
B('burger_shack', 'Sizzle Shack', 'food', 'fastfood', 'Burgers of uncertain origin, flipped with confidence.',
  { cost: 600, upkeep: 18, unlock: 1, w: 1.8, d: 1.8, capacity: 8, visit: 14, price: 12, need: 'food', satisfy: 65, activity: 'eat', staff: 1 },
  box(0, 0, -0.2, 1.4, 0.78, 1.2, 'primary', { taper: 0.05 }),
  box(0, 0.78, -0.2, 1.62, 0.1, 1.42, 'roof'),
  box(0, 0.36, 0.385, 0.96, 0.3, 0.04, 'glass', { e: 0.8 }),
  box(0, 0.3, 0.48, 1.12, 0.06, 0.24, 'wood'),
  box(0, 0.0, 0.42, 1.0, 0.3, 0.06, 'secondary'),
  box(0, 0.7, 0.62, 1.5, 0.05, 0.5, 'secondary', { r: [14, 0, 0], anim: 'sway', sp: 0.4, amp: 0.03 }),
  // the burger
  cyl(0, 0.88, -0.2, 0.84, 0.14, 0.84, BUN, { n: 10 }),
  cyl(0, 1.02, -0.2, 0.9, 0.1, 0.9, PATTY, { n: 10 }),
  box(0, 1.12, -0.2, 0.74, 0.03, 0.74, 'yellow', { r: [0, 45, 0] }),
  cyl(0, 1.15, -0.2, 0.94, 0.04, 0.94, 'leaf', { n: 10 }),
  dome(0, 1.19, -0.2, 0.84, 0.36, 0.84, BUN2, { n: 10, e: 0.3 }),
  cyl(0, 1.5, -0.2, 0.03, 0.3, 0.03, 'wood', { n: 4 }), box(0.08, 1.68, -0.2, 0.16, 0.1, 0.02, 'red'),
  // menu board + stool
  box(-0.78, 0, 0.6, 0.06, 0.5, 0.3, 'dark', { r: [0, 20, 0] }), box(-0.75, 0.36, 0.61, 0.06, 0.1, 0.26, 'accent', { r: [0, 20, 0], e: 0.5 }),
  cyl(0.62, 0, 0.72, 0.16, 0.2, 0.16, 'accent', { n: 6 }),
  lvl(2, box(0.62, 0.88, 0.2, 0.26, 0.3, 0.2, 'red'), box(0.56, 1.18, 0.2, 0.05, 0.16, 0.05, 'yellow'), box(0.64, 1.18, 0.22, 0.05, 0.2, 0.05, 'yellow'), box(0.7, 1.18, 0.18, 0.05, 0.14, 0.05, 'yellow')),
  lvl(3, torus(0, 1.0, -0.2, 1.06, 0.06, 1.06, 'light', { n: 12, e: 1 })),
);

B('ice_cream', 'Brain Freeze', 'food', 'icecream', 'Forty flavours, thirty-nine of which are technically vanilla.',
  { cost: 700, upkeep: 20, unlock: 2, shape: 'circle', w: 1.7, capacity: 6, visit: 9, price: 9, need: 'food', satisfy: 45, activity: 'eat', staff: 1 },
  cyl(0, 0, 0, 1.2, 0.72, 1.2, 'primary', { n: 10 }),
  cyl(0, 0.0, 0, 1.24, 0.2, 1.24, 'secondary', { n: 10 }),
  box(0, 0.34, 0.54, 0.6, 0.26, 0.1, 'glass', { e: 0.8 }),
  box(0, 0.28, 0.62, 0.74, 0.05, 0.16, 'wood'),
  cone(0, 0.72, 0, 1.6, 0.26, 1.6, 'roof', { n: 10 }),
  cyl(0, 0.7, 0, 1.62, 0.05, 1.62, 'trim', { n: 10 }),
  grp(1, [0, 0.9, 0], { anim: 'spin', sp: 18 },
    cone(0, 1.52, 0, 0.6, 0.64, 0.6, WAFFLE, { n: 8, r: [180, 0, 0] }),
    sphere(0, 1.4, 0, 0.7, 0.56, 0.7, 'pink', { n: 8, e: 0.35 }),
    sphere(0, 1.8, 0, 0.54, 0.46, 0.54, CREAM, { n: 8, e: 0.35 }),
    sphere(0.02, 2.2, 0, 0.16, 0.16, 0.16, 'red', { n: 6, e: 0.4 }),
    box(0.2, 1.62, 0.2, 0.07, 0.3, 0.07, '#7A4A2A', { r: [20, 0, -25] })),
  lvl(2, sphere(-0.5, 0.86, 0.45, 0.22, 0.22, 0.22, MINT, { n: 6 }), sphere(0.5, 0.86, 0.45, 0.22, 0.22, 0.22, 'yellow', { n: 6 })),
  lvl(3, torus(0, 0.76, 0, 1.5, 0.06, 1.5, 'light', { n: 12, e: 1 })),
);

B('noodle_bar', 'Wok This Way', 'food', 'ramen_dining', 'Slurping is not merely permitted, it is scored.',
  { cost: 1900, upkeep: 50, unlock: 4, w: 2.2, d: 2.0, capacity: 10, visit: 16, price: 16, need: 'food', satisfy: 75, activity: 'eat', staff: 1 },
  box(0, 0, -0.13, 1.7, 0.7, 1.3, 'primary', { taper: 0.04 }),
  box(0, 0.7, -0.13, 2.1, 0.3, 1.66, 'roof', { taper: 0.4 }),
  box(0, 0.7, -0.13, 2.14, 0.05, 1.7, 'trim'),
  box(0, 0.34, 0.455, 1.1, 0.26, 0.04, 'glass', { e: 0.8 }),
  box(0, 0.28, 0.56, 1.3, 0.06, 0.24, 'wood'),
  [-0.4, 0, 0.4].map(x => box(x, 0.5, 0.5, 0.3, 0.16, 0.03, 'secondary')),
  [-0.42, 0, 0.42].map(x => cyl(x, 0, 0.84, 0.16, 0.2, 0.16, 'accent', { n: 6 })),
  mirror(sphere(0.92, 0.36, 0.62, 0.2, 0.24, 0.2, 'red', { n: 6, e: 0.9 }), cyl(0.92, 0.58, 0.62, 0.02, 0.14, 0.02, 'dark', { n: 4 })),
  // giant bowl
  cyl(0, 1.0, -0.13, 0.44, 0.1, 0.44, 'white', { n: 8 }),
  dome(0, 1.56, -0.13, 1.1, 0.48, 1.1, 'white', { n: 10, r: [180, 0, 0], e: 0.25 }),
  cyl(0, 1.5, -0.13, 1.12, 0.07, 1.12, 'red', { n: 10 }),
  dome(0, 1.56, -0.13, 0.96, 0.16, 0.96, '#F3D98B', { n: 8 }),
  sphere(-0.22, 1.62, -0.05, 0.26, 0.14, 0.26, 'white', { n: 6 }), sphere(-0.22, 1.69, -0.05, 0.12, 0.08, 0.12, 'orange', { n: 5 }),
  cyl(0.2, 1.6, -0.3, 0.035, 0.85, 0.035, 'wood', { n: 4, r: [0, 0, -38] }), cyl(0.3, 1.6, -0.12, 0.035, 0.85, 0.035, 'wood', { n: 4, r: [0, 0, -38] }),
  puff(0.05, 1.95, -0.2, 0.2, 1), puff(-0.15, 2.2, -0.3, 0.14, 2, 0.3),
  lvl(2, box(-0.95, 0, -0.1, 0.1, 0.9, 0.1, 'wood'), box(-0.95, 0.5, -0.1, 0.04, 0.36, 0.3, 'accent', { e: 0.6 })),
  lvl(3, mirror(sphere(0.5, 0.36, 0.72, 0.16, 0.2, 0.16, 'red', { n: 6, e: 0.9 }))),
);

B('bean_cafe', 'Bean There Cafe', 'food', 'local_cafe', 'Artisan coffee served with a small biscuit and a large opinion.',
  { cost: 2400, upkeep: 60, unlock: 5, w: 2.4, d: 2.0, capacity: 10, visit: 14, price: 14, need: 'food', satisfy: 55, activity: 'eat', staff: 1, appeal: 0.5 },
  box(-0.3, 0, -0.2, 1.6, 0.8, 1.3, 'primary'),
  box(-0.3, 0.8, -0.2, 1.74, 0.1, 1.44, 'roof'),
  door(-0.75, 0, 0.45, 0.3, 0.42),
  box(-0.05, 0.22, 0.45, 0.86, 0.36, 0.05, 'glass', { e: 0.85 }),
  box(-0.3, 0.66, 0.66, 1.66, 0.05, 0.44, 'secondary', { r: [14, 0, 0], anim: 'sway', sp: 0.4, amp: 0.03 }),
  // giant cup
  cyl(-0.3, 0.9, -0.2, 1.0, 0.05, 1.0, 'secondary', { n: 10 }),
  cyl(-0.3, 1.5, -0.2, 0.78, 0.55, 0.78, 'white', { n: 10, taper: 0.25, r: [180, 0, 0], e: 0.25 }),
  cyl(-0.3, 1.47, -0.2, 0.66, 0.04, 0.66, '#6B4226', { n: 10 }),
  torus(0.14, 1.24, -0.24, 0.34, 0.08, 0.34, 'white', { n: 8, r: [90, 0, 0] }),
  puff(-0.36, 1.66, -0.2, 0.2, 1), puff(-0.2, 1.92, -0.25, 0.15, 2, 0.3),
  // terrace
  cyl(0.8, 0, 0.35, 0.34, 0.24, 0.34, 'trim', { n: 8 }), parasol(0.8, 0.2, 0.35, 'accent', 0.5, 0.74),
  box(0.85, 0, 0.78, 0.16, 0.16, 0.16, 'wood'), box(0.85, 0, -0.1, 0.16, 0.16, 0.16, 'wood'),
  box(0.84, 0, -0.7, 0.5, 0.26, 0.26, 'wood'), bush(0.84, 0.24, -0.7, 0.42),
  lvl(2, box(-1.0, 0.86, 0.3, 0.06, 0.36, 0.5, 'accent', { e: 0.6 })),
  lvl(3, lamp(1.08, 0, 0.9, 0.5), sphere(0.2, 0.9, 0.3, 0.3, 0.16, 0.2, '#D9963B', { n: 6 })),
);

B('prawn_broker', 'The Prawn Broker', 'food', 'set_meal', 'Fresh seafood at prices that will make your eyes water. So will the wasabi.',
  { cost: 6200, upkeep: 160, unlock: 8, w: 3.2, d: 2.6, capacity: 20, visit: 20, price: 30, need: 'food', satisfy: 85, activity: 'eat', staff: 2, appeal: 1 },
  box(-0.35, 0, -0.35, 2.2, 0.86, 1.5, 'primary'),
  roof(-0.35, 0.86, -0.35, 1.8, 0.5, 2.44, 'roof', { r: [0, 90, 0] }),
  door(-0.35, 0, 0.4, 0.36, 0.44),
  win(-1.0, 0.26, 0.4, 0.34, 0.3), win(0.3, 0.26, 0.4, 0.34, 0.3),
  box(-0.35, 0.6, 0.47, 0.8, 0.14, 0.05, 'accent', { e: 0.7 }),
  torus(-1.05, 0.66, 0.41, 0.26, 0.07, 0.26, 'red', { n: 8, r: [90, 0, 0] }),
  // the catch of the day
  grp(1, [-0.35, 1.36, -0.35], { anim: 'swing', ax: [0, 1, 0], sp: 0.15, amp: 20 },
    sphere(-0.3, 1.36, -0.35, 1.1, 0.56, 0.4, 'orange', { n: 8, e: 0.4 }),
    cone(-1.2, 1.64, -0.35, 0.56, 0.42, 0.14, 'orange', { n: 6, r: [0, 0, -90] }),
    box(-0.3, 1.86, -0.35, 0.36, 0.2, 0.06, '#E8843A', { taper: 0.7 }),
    sphere(0.02, 1.68, -0.18, 0.14, 0.14, 0.08, 'white', { n: 6 }), sphere(0.02, 1.68, -0.52, 0.14, 0.14, 0.08, 'white', { n: 6 })),
  // terrace
  box(1.0, 0, 0.1, 1.1, 0.1, 2.2, 'wood'),
  [[1.0, 0.7], [1.0, -0.4]].map(([x, z]) => [cyl(x, 0.1, z, 0.34, 0.22, 0.34, 'trim', { n: 8 }), parasol(x, 0.3, z, 'secondary', 0.48, 0.74)]),
  box(1.5, 0.1, 0.1, 0.04, 0.2, 2.1, 'trim'),
  lamp(-1.5, 0, 1.14, 0.55),
  box(-1.2, 0.86, -0.8, 0.24, 0.5, 0.24, 'stone'), puff(-1.2, 1.5, -0.8, 0.2, 2),
  lvl(2, lamp(0.52, 0.1, 1.1, 0.5), lamp(0.52, 0.1, -0.9, 0.5)),
  lvl(3, box(1.0, 0.1, -0.95, 0.5, 0.24, 0.2, 'wood'), bush(1.0, 0.32, -0.95, 0.34)),
);

B('cloud_nine', 'Cloud Nine Dining', 'food', 'dinner_dining', 'A revolving restaurant. One rotation per course; hold on to your soup.',
  { cost: 21000, upkeep: 520, unlock: 12, shape: 'circle', w: 3.4, capacity: 36, visit: 24, price: 60, need: 'food', satisfy: 100, activity: 'eat', staff: 3, appeal: 3 },
  cyl(0, 0, 0, 1.9, 0.46, 1.9, 'secondary', { n: 12 }),
  cyl(0, 0.14, 0, 1.94, 0.2, 1.94, 'glass', { n: 12, e: 0.8 }),
  door(0, 0, 0.93, 0.36, 0.4),
  cyl(0, 0.46, 0, 1.1, 1.6, 1.1, 'primary', { n: 10, taper: 0.35 }),
  cyl(0, 2.36, 0, 3.1, 0.42, 3.1, 'primary', { n: 16, taper: 0.55, r: [180, 0, 0] }),
  grp(1, [0, 2.36, 0], { anim: 'spin', sp: 8 },
    cyl(0, 2.36, 0, 3.0, 0.32, 3.0, 'glass', { n: 16, e: 0.9 }),
    ring(8, 1.5, (x, z, a) => box(x, 2.36, z, 0.1, 0.32, 0.06, 'trim', { r: [0, a, 0] }))),
  dome(0, 2.68, 0, 3.2, 0.5, 3.2, 'roof', { n: 16 }),
  cyl(0, 3.12, 0, 0.06, 0.5, 0.06, 'metal', { n: 4 }),
  sphere(0, 3.58, 0, 0.16, 0.16, 0.16, 'light', { e: 1, n: 6, anim: 'pulse', sp: 0.8, amp: 0.3 }),
  // cloud nine
  sphere(0.75, 1.3, 0.3, 0.6, 0.36, 0.5, STEAM, { n: 7, g: 2, anim: 'bob', sp: 0.2, amp: 0.06, pv: [0.75, 1.3, 0.3] }), sphere(1.0, 1.36, 0.1, 0.4, 0.3, 0.36, STEAM, { n: 6, g: 2, pv: [0.75, 1.3, 0.3] }),
  sphere(-0.8, 1.0, -0.3, 0.56, 0.32, 0.46, STEAM, { n: 7, g: 3, anim: 'bob', sp: 0.17, amp: 0.06, pv: [-0.8, 1.0, -0.3] }), sphere(-0.55, 1.08, -0.5, 0.36, 0.28, 0.34, STEAM, { n: 6, g: 3, pv: [-0.8, 1.0, -0.3] }),
  lvl(2, ring(8, 1.56, (x, z) => sphere(x, 2.62, z, 0.12, 0.12, 0.12, 'light', { e: 1, n: 5 }), 22.5)),
  lvl(3, torus(0, 3.3, 0, 1.3, 0.07, 1.3, 'accent', { n: 14, e: 1, anim: 'pulse', sp: 0.5, amp: 0.1 })),
);

// =============================================================================================== POOLS
B('lagoon_pool', 'Lagoon Pool', 'pool', 'pool', 'Like the sea, but with fewer things that bite.',
  { cost: 1100, upkeep: 25, unlock: 1, shape: 'circle', w: 3.2, capacity: 14, visit: 20, price: 9, need: 'relax', satisfy: 55, activity: 'swim', show: true, outdoor: true, staff: 1, appeal: 2, stand: [-0.12, 0.12, 0.75, 0.75] },
  cyl(0, 0, 0, 3.1, 0.09, 3.1, 'trim', { n: 18 }),
  cyl(-0.12, 0.03, 0.12, 2.62, 0.1, 2.62, 'primary', { n: 16 }),
  cyl(-0.12, 0.06, 0.12, 2.36, 0.08, 2.36, 'water', { n: 16, e: 0.35 }),
  // sun deck, back-right
  parasol(0.9, 0.09, -0.86, 'roof', 0.6, 0.66),
  lounger(0.62, 0.09, -1.22, 'accent', 62), lounger(1.25, 0.09, -0.5, 'accent', 28),
  // diving board + ladder
  box(-1.25, 0.09, -0.62, 0.2, 0.2, 0.2, 'secondary', { r: [0, -28, 0] }), box(-1.0, 0.27, -0.5, 0.16, 0.04, 0.72, 'white', { r: [0, 116, 0] }),
  mirror(cyl(0.12, 0.09, 1.34, 0.035, 0.26, 0.035, 'metal', { n: 4 })),
  // floats
  torus(-0.5, 0.13, 0.35, 0.42, 0.11, 0.42, 'accent', { n: 10, anim: 'bob', sp: 0.5, amp: 0.02 }),
  sphere(0.3, 0.1, -0.1, 0.24, 0.24, 0.24, 'red', { n: 6, anim: 'bob', sp: 0.6, amp: 0.02 }),
  lvl(2, cyl(-0.35, 0.09, -1.28, 0.3, 0.7, 0.3, 'secondary', { n: 6 }), box(-0.35, 0.79, -1.28, 0.38, 0.04, 0.38, 'trim'),
    box(-0.35, 0.14, -0.38, 0.28, 1.12, 0.05, 'accent', { r: [-54, 0, 0] })),
  lvl(3, cyl(-0.3, 0.1, 0.3, 0.1, 0.3, 0.1, 'trim', { n: 6 }), dome(-0.3, 0.4, 0.3, 0.5, 0.14, 0.5, 'water', { n: 8, e: 0.5, anim: 'pulse', sp: 0.8, amp: 0.08 })),
);

B('wave_pool', 'Tsunami-Lite Wave Pool', 'pool', 'waves', 'All the thrill of being swept out to sea, with a lifeguard and a snack bar.',
  { cost: 4200, upkeep: 105, unlock: 5, w: 4.0, d: 3.2, capacity: 26, visit: 22, price: 14, need: 'relax', satisfy: 65, activity: 'swim', show: true, outdoor: true, staff: 2, appeal: 2, stand: [0, 0.2, 1.45, 0.85] },
  box(0, 0, 0, 3.9, 0.09, 3.1, 'trim'),
  box(0, 0.03, 0.2, 3.5, 0.1, 2.3, 'primary'),
  box(0, 0.06, 0.2, 3.26, 0.08, 2.06, 'water', { e: 0.35 }),
  box(0, 0.1, 1.12, 3.26, 0.045, 0.3, 'sand'),
  // wave machine
  box(0, 0.09, -1.22, 3.5, 0.6, 0.5, 'secondary'), box(0, 0.69, -1.22, 3.6, 0.08, 0.6, 'roof'),
  [-1.1, 0, 1.1].map(x => cyl(x, 0.38, -0.98, 0.3, 0.04, 0.3, 'glass', { n: 8, r: [90, 0, 0], e: 0.8 })),
  [[-0.45, 0.5, 1], [0.1, 0.55, 2], [0.62, 0.6, 3]].map(([z, sp, g]) => box(0, 0.125, z, 3.1, 0.05, 0.13, '#E4F8FF', { g, anim: 'bob', sp, amp: 0.035, pv: [0, 0.125, z] })),
  // lifeguard chair
  box(1.56, 0.09, 0.9, 0.05, 0.7, 0.05, 'wood'), box(1.82, 0.09, 0.9, 0.05, 0.7, 0.05, 'wood'),
  box(1.69, 0.74, 0.9, 0.34, 0.06, 0.3, 'white'), box(1.69, 0.8, 0.78, 0.34, 0.3, 0.05, 'red'),
  cone(1.69, 1.2, 0.9, 0.56, 0.18, 0.56, 'accent', { n: 6 }), cyl(1.69, 0.8, 0.9, 0.03, 0.44, 0.03, 'wood', { n: 4 }),
  torus(-0.9, 0.13, 0.4, 0.42, 0.11, 0.42, 'accent', { n: 10, anim: 'bob', sp: 0.5, amp: 0.03 }),
  sphere(0.9, 0.1, -0.2, 0.26, 0.26, 0.26, 'pink', { n: 6, anim: 'bob', sp: 0.55, amp: 0.03 }),
  lvl(2, cyl(-1.74, 0.09, -0.5, 0.3, 0.9, 0.3, 'accent', { n: 6 }), box(-1.74, 0.99, -0.5, 0.4, 0.04, 0.4, 'trim'),
    box(-1.0, 0.15, -0.5, 0.05, 1.04, 0.3, 'roof', { r: [0, 0, 36] })),
  lvl(3, cyl(1.8, 0.09, -0.6, 0.05, 0.8, 0.05, 'metal', { n: 4 }), box(1.8, 0.7, -0.6, 0.3, 0.22, 0.04, 'yellow'),
    sphere(1.8, 0.9, -0.6, 0.12, 0.12, 0.12, 'red', { n: 5, e: 1, anim: 'pulse', sp: 1.5, amp: 0.3 })),
);

B('lazy_river', 'Lazy River Lagoon', 'pool', 'kayaking', 'Go round and round at no speed whatsoever. Our most popular ride for people who hate rides.',
  { cost: 15000, upkeep: 370, unlock: 10, shape: 'circle', w: 4.8, capacity: 44, visit: 26, price: 26, need: 'relax', satisfy: 85, activity: 'swim', show: true, outdoor: true, staff: 3, appeal: 4, stand: [1.3, 1.9] },
  cyl(0, 0, 0, 4.7, 0.09, 4.7, 'trim', { n: 24 }),
  cyl(0, 0.03, 0, 4.36, 0.1, 4.36, 'primary', { n: 22 }),
  cyl(0, 0.06, 0, 4.1, 0.08, 4.1, 'water', { n: 22, e: 0.35 }),
  cyl(0, 0.06, 0, 2.3, 0.14, 2.3, 'sand', { n: 14 }),
  // island bar + palms
  cyl(0.1, 0.2, -0.25, 0.8, 0.42, 0.8, 'secondary', { n: 8 }), cyl(0.1, 0.62, -0.25, 0.9, 0.05, 0.9, 'wood', { n: 8 }),
  cyl(0.1, 0.67, -0.25, 0.07, 0.4, 0.07, 'wood', { n: 5 }), cone(0.1, 0.98, -0.25, 1.3, 0.5, 1.3, 'roof', { n: 8 }),
  palm(-0.72, 0.2, 0.2, 1.05, 1), palm(0.75, 0.2, 0.5, 0.8, 0.85),
  lounger(-0.35, 0.2, 0.78, 'white', 12), lounger(-0.02, 0.2, 0.82, 'white', -6),
  // bridge
  box(0, 0.24, 1.62, 0.6, 0.06, 1.2, 'wood'), mirror(box(0.28, 0.3, 1.62, 0.04, 0.14, 1.2, 'trim')),
  // the traffic
  grp(1, [0, 0, 0], { anim: 'spin', sp: 9 },
    ring(5, 1.6, (x, z, a, i) => torus(x, 0.11, z, 0.5, 0.13, 0.5, ['accent', 'pink', 'roof', 'yellow', 'purple'][i], { n: 8 }), 40),
    sphere(1.6 * Math.sin(1.0), 0.1, 1.6 * Math.cos(1.0), 0.3, 0.24, 0.3, 'yellow', { n: 6 }),
    sphere(1.6 * Math.sin(1.0) + 0.08, 0.27, 1.6 * Math.cos(1.0) - 0.1, 0.17, 0.17, 0.17, 'yellow', { n: 6 }),
    cone(1.6 * Math.sin(1.0) + 0.13, 0.33, 1.6 * Math.cos(1.0) - 0.16, 0.07, 0.12, 0.07, 'orange', { n: 4, r: [-90, -35, 0] })),
  lvl(2, sphere(-0.15, 0.1, -0.85, 0.6, 0.7, 0.5, '#9C9690', { n: 6 }), box(-0.15, 0.3, -1.0, 0.24, 0.42, 0.06, 'water', { e: 0.4, r: [-22, 0, 0] })),
  lvl(3, box(0, 0.24, -1.62, 0.6, 0.06, 1.2, 'wood'), mirror(lamp(0.36, 0.09, 2.2, 0.5))),
);

// =============================================================================================== SPAS
B('sauna_barrel', 'The Sweat Lodge', 'spa', 'hot_tub', 'A big barrel you sit in on purpose. Guests emerge pink, relaxed and faintly smoked.',
  { cost: 1300, upkeep: 34, unlock: 3, w: 1.9, d: 1.9, capacity: 6, visit: 18, price: 13, need: 'relax', satisfy: 65, activity: 'relax', staff: 1 },
  shift(-0.25, 0, 0, mirror(box(0.24, 0, -0.62, 0.26, 0.22, 0.16, 'stone'), box(0.24, 0, 0.32, 0.26, 0.22, 0.16, 'stone'))),
  cyl(-0.25, 0.62, -0.85, 1.2, 1.36, 1.2, 'wood', { n: 10, r: [90, 0, 0] }),
  cyl(-0.25, 0.62, -0.6, 1.24, 0.07, 1.24, 'metal', { n: 10, r: [90, 0, 0] }), cyl(-0.25, 0.62, 0.2, 1.24, 0.07, 1.24, 'metal', { n: 10, r: [90, 0, 0] }),
  box(-0.25, 0.14, 0.5, 0.36, 0.62, 0.04, 'secondary'), cyl(-0.25, 0.86, 0.51, 0.2, 0.03, 0.2, 'glass', { n: 8, r: [90, 0, 0], e: 0.9 }),
  box(-0.25, 0.0, 0.72, 0.6, 0.1, 0.36, 'wood'),
  cyl(-0.45, 1.14, -0.4, 0.14, 0.34, 0.14, 'dark', { n: 6 }), puff(-0.45, 1.6, -0.4, 0.22, 1), puff(-0.38, 1.9, -0.46, 0.15, 2, 0.3),
  // plunge tub + towels
  cyl(0.62, 0, 0.45, 0.56, 0.36, 0.56, 'wood', { n: 8 }), cyl(0.62, 0.3, 0.45, 0.46, 0.08, 0.46, 'water', { n: 8, e: 0.35 }),
  shift(0.66, 0, -0.5, mirror(cyl(0.2, 0, 0, 0.04, 0.5, 0.04, 'wood', { n: 4 }))),
  box(0.66, 0.46, -0.5, 0.48, 0.04, 0.04, 'wood'), box(0.56, 0.24, -0.5, 0.16, 0.24, 0.06, 'white'), box(0.78, 0.2, -0.5, 0.16, 0.28, 0.06, 'accent'),
  lvl(2, cyl(0.2, 0, 0.82, 0.16, 0.16, 0.16, 'wood', { n: 6 }), lamp(-0.82, 0, 0.82, 0.46)),
  lvl(3, box(0.66, 0.56, -0.5, 0.54, 0.05, 0.4, 'roof', { r: [0, 0, 8] })),
);

B('hot_springs', 'Bubbling Springs', 'spa', 'spa', 'Naturally heated mineral water. The bubbles are natural too. Mostly.',
  { cost: 5200, upkeep: 130, unlock: 6, shape: 'circle', w: 3.0, capacity: 16, visit: 22, price: 22, need: 'relax', satisfy: 80, activity: 'relax', show: true, outdoor: true, staff: 1, appeal: 3, stand: [0.05, 0.25, 0.75, 0.65] },
  cyl(0, 0, 0, 2.9, 0.08, 2.9, 'stone', { n: 16 }),
  cyl(0, 0.05, 0.05, 2.3, 0.07, 2.3, '#8FE3D9', { n: 14, e: 0.4 }),
  ring(9, 1.2, (x, z, a, i) => sphere(x, -0.06, z + 0.05, 0.36 + (i % 3) * 0.1, 0.3 + (i % 2) * 0.12, 0.4, i % 2 ? '#9C9690' : '#8A847E', { n: 5, r: [0, a, 0] }), 38),
  // source rock with bamboo spout
  sphere(-0.15, -0.06, -1.05, 0.8, 0.8, 0.6, '#A09A94', { n: 6 }),
  cyl(-0.1, 0.58, -0.95, 0.07, 0.5, 0.07, '#9CCB6B', { n: 5, r: [70, 10, 0] }),
  box(-0.02, 0.3, -0.5, 0.06, 0.34, 0.03, 'water', { e: 0.4 }),
  [[0.9, -0.95, 0.9], [1.05, -0.8, 0.65], [0.75, -1.1, 0.7]].map(([x, z, h]) => cyl(x, 0, z, 0.07, h, 0.07, '#7DBB5E', { n: 5, sway: 0.4 })),
  puff(0.3, 0.3, 0.3, 0.26, 1, 0.25, 0.1), puff(-0.5, 0.4, -0.1, 0.2, 2, 0.3, 0.1), puff(0, 0.55, 0.6, 0.16, 3, 0.35, 0.1),
  // gate
  mirror(cyl(0.46, 0, 1.28, 0.09, 0.8, 0.09, 'wood', { n: 6 })), box(0, 0.74, 1.28, 1.2, 0.08, 0.14, 'roof'), box(0, 0.6, 1.28, 0.98, 0.05, 0.08, 'wood'),
  lvl(2, mirror(box(0.9, 0, 0.84, 0.16, 0.26, 0.16, 'stone'), box(0.9, 0.26, 0.84, 0.2, 0.16, 0.2, 'light', { e: 1 }), pyr(0.9, 0.42, 0.84, 0.28, 0.12, 0.28, 'stone'))),
  lvl(3, cyl(-1.05, 0, -0.75, 0.3, 0.26, 0.3, 'wood', { n: 6 }), box(-1.05, 0.26, -0.75, 0.2, 0.08, 0.14, 'white')),
);

B('zen_spa', 'Serenity Now Spa', 'spa', 'self_improvement', 'Inner peace, outer exfoliation. Whale song included; whales not consulted.',
  { cost: 13000, upkeep: 320, unlock: 10, w: 3.2, d: 2.8, capacity: 22, visit: 26, price: 44, need: 'relax', satisfy: 100, activity: 'relax', staff: 3, appeal: 3 },
  box(0, 0, 0, 3.1, 0.14, 2.7, 'trim'),
  box(0, 0.14, -0.4, 2.1, 0.76, 1.4, 'primary'),
  box(0, 0.94, -0.2, 3.0, 0.1, 2.2, 'secondary'),
  box(0, 1.04, -0.2, 2.8, 0.44, 2.0, 'roof', { taper: 0.55 }),
  [-1.3, -0.45, 0.45, 1.3].map(x => cyl(x, 0.14, 0.72, 0.12, 0.8, 0.12, 'trim', { n: 6 })),
  door(0, 0.14, 0.31, 0.36, 0.46),
  mirror(cyl(0.62, 0.56, 0.31, 0.32, 0.04, 0.32, 'glass', { n: 8, r: [90, 0, 0], e: 0.85 })),
  // rooftop lotus
  grp(1, [0, 1.48, -0.2], { anim: 'pulse', sp: 0.3, amp: 0.06 },
    ring(6, 0.26, (x, z, a) => cone(x, 1.48, z - 0.2, 0.3, 0.5, 0.16, 'pink', { n: 4, r: [38, a, 0] })),
    sphere(0, 1.5, -0.2, 0.26, 0.26, 0.26, 'yellow', { n: 6, e: 0.8 })),
  // lily pond + massage bed
  cyl(-1.02, 0.14, 0.98, 0.9, 0.04, 0.6, 'stone', { n: 10 }), cyl(-1.02, 0.15, 0.98, 0.76, 0.045, 0.48, 'water', { n: 10, e: 0.35 }),
  cyl(-1.14, 0.19, 1.02, 0.2, 0.015, 0.2, 'leaf', { n: 6 }), sphere(-0.88, 0.18, 0.94, 0.11, 0.1, 0.11, 'pink', { n: 5 }),
  box(1.02, 0.14, 1.0, 0.36, 0.2, 0.74, 'wood', { r: [0, 90, 0] }), box(1.02, 0.34, 1.0, 0.34, 0.05, 0.7, 'white', { r: [0, 90, 0] }),
  cyl(0.74, 0.39, 1.0, 0.1, 0.24, 0.1, 'accent', { n: 6, r: [90, 0, 0] }),
  mirror(box(1.42, 0.14, -1.2, 0.16, 0.3, 0.16, 'stone'), box(1.42, 0.44, -1.2, 0.2, 0.16, 0.2, 'light', { e: 1 })),
  lvl(2, [[1.3, -0.5, 1.0], [1.42, -0.2, 0.7], [-1.36, -0.4, 0.9]].map(([x, z, h]) => cyl(x, 0.14, z, 0.07, h, 0.07, '#7DBB5E', { n: 5, sway: 0.4 }))),
  lvl(3, puff(0.3, 1.9, -0.2, 0.16, 2, 0.3), torus(0, 1.46, -0.2, 0.9, 0.05, 0.9, 'light', { n: 10, e: 1 })),
);

// =============================================================================================== SHOPS
B('souvenir_stand', 'Souvenir Stand', 'shop', 'shopping_bag', "'I visited a planet and all I got was this snow globe of the planet.'",
  { cost: 500, upkeep: 12, unlock: 1, w: 1.6, d: 1.4, capacity: 5, visit: 9, price: 14, need: 'shop', satisfy: 70, activity: 'shop', staff: 1 },
  box(0, 0, 0, 1.2, 0.46, 0.8, 'primary'), box(0, 0.46, 0, 1.3, 0.05, 0.9, 'wood'),
  box(0, 0.1, 0.405, 1.0, 0.22, 0.02, 'secondary'),
  mirror(cyl(0.54, 0.5, 0.36, 0.05, 0.52, 0.05, 'trim', { n: 5 }), cyl(0.54, 0.5, -0.36, 0.05, 0.52, 0.05, 'trim', { n: 5 })),
  box(0, 1.02, 0, 1.46, 0.26, 1.12, 'roof', { taper: 0.4 }), box(0, 0.98, 0, 1.5, 0.06, 1.16, 'secondary'),
  box(0, 1.12, 0.5, 0.66, 0.2, 0.04, 'accent', { e: 0.6 }),
  // stock
  cyl(-0.36, 0.51, 0.14, 0.16, 0.04, 0.16, 'dark', { n: 6 }), sphere(-0.36, 0.53, 0.14, 0.22, 0.22, 0.22, 'glass', { n: 6, e: 0.6 }),
  sphere(0.0, 0.5, 0.16, 0.2, 0.2, 0.2, 'leaf', { n: 6 }), sphere(0.0, 0.66, 0.16, 0.14, 0.14, 0.14, 'leaf', { n: 6 }),
  box(0.36, 0.51, 0.14, 0.16, 0.18, 0.14, 'pink'), box(0.36, 0.69, 0.14, 0.22, 0.03, 0.2, 'yellow'),
  box(0, 0.51, -0.25, 0.9, 0.3, 0.1, 'wood'),
  // balloon
  cyl(0.64, 0, 0.55, 0.02, 0.9, 0.02, 'white', { n: 4 }),
  sphere(0.64, 0.86, 0.55, 0.26, 0.3, 0.26, 'red', { n: 6, anim: 'bob', sp: 0.4, amp: 0.03 }),
  lvl(2, cyl(-0.7, 0, 0.5, 0.04, 0.6, 0.04, 'metal', { n: 4 }),
    grp(2, [-0.7, 0.4, 0.5], { anim: 'spin', sp: 30 }, box(-0.7, 0.4, 0.5, 0.22, 0.34, 0.04, 'white'), box(-0.7, 0.4, 0.5, 0.04, 0.34, 0.22, 'accent'))),
  lvl(3, cyl(-0.64, 0, -0.5, 0.02, 1.1, 0.02, 'white', { n: 4 }), sphere(-0.64, 1.06, -0.5, 0.26, 0.3, 0.26, 'teal', { n: 6, anim: 'bob', sp: 0.35, amp: 0.03 })),
);

B('surf_shop', 'Hang Eleven', 'shop', 'surfing', 'Surfboards, swimwear and wax. Nobody knows what the wax is for but everybody buys it.',
  { cost: 1500, upkeep: 38, unlock: 3, w: 2.2, d: 1.9, capacity: 8, visit: 11, price: 18, need: 'shop', satisfy: 75, activity: 'shop', staff: 1 },
  box(-0.25, 0, -0.2, 1.5, 0.76, 1.2, 'primary', { taper: 0.04 }),
  roof(-0.25, 0.76, -0.2, 1.5, 0.42, 1.68, 'roof', { r: [0, 90, 0] }),
  door(-0.6, 0, 0.385, 0.3, 0.42),
  box(0, 0.24, 0.385, 0.6, 0.3, 0.05, 'glass', { e: 0.85 }), box(0, 0.2, 0.42, 0.7, 0.04, 0.1, 'wood'),
  box(-0.25, 0.6, 0.6, 1.6, 0.05, 0.4, 'secondary', { r: [14, 0, 0], anim: 'sway', sp: 0.4, amp: 0.03 }),
  // boards for hire
  box(0.8, 0.5, -0.2, 0.06, 0.06, 1.0, 'wood'), cyl(0.8, 0, 0.26, 0.05, 0.52, 0.05, 'wood', { n: 4 }), cyl(0.8, 0, -0.66, 0.05, 0.52, 0.05, 'wood', { n: 4 }),
  [[-0.56, 'pink'], [-0.2, 'teal'], [0.16, 'yellow']].map(([z, c]) => sphere(0.86, 0.0, z, 0.07, 0.92, 0.26, c, { n: 6, r: [0, 0, 9] })),
  // the famous flip-flop
  grp(1, [-0.25, 1.2, -0.2], { anim: 'bob', sp: 0.3, amp: 0.04 },
    sphere(-0.25, 1.2, -0.2, 1.0, 0.12, 0.5, 'accent', { n: 8, r: [0, 0, 12], e: 0.3 }),
    box(-0.02, 1.34, -0.2, 0.05, 0.05, 0.4, 'secondary', { r: [0, 35, 12] }), box(-0.02, 1.34, -0.2, 0.05, 0.05, 0.4, 'secondary', { r: [0, -35, 12] })),
  shift(-0.25, 0, 0, mirror(cyl(0.3, 0.96, -0.2, 0.05, 0.3, 0.05, 'metal', { n: 4 }))),
  sphere(-0.9, 0, 0.7, 0.28, 0.28, 0.28, 'white', { n: 6 }), sphere(-0.9, 0.12, 0.7, 0.3, 0.06, 0.3, 'red', { n: 6 }),
  lvl(2, box(0.3, 0, 0.76, 0.5, 0.36, 0.04, 'dark', { r: [-14, 0, 0] }), box(0.3, 0.2, 0.74, 0.4, 0.1, 0.04, 'accent', { r: [-14, 0, 0], e: 0.5 })),
  lvl(3, lamp(-1.0, 0, -0.8, 0.6), sphere(0.86, 0.0, 0.5, 0.07, 0.8, 0.24, 'purple', { n: 6, r: [0, 0, 9] })),
);

B('gift_emporium', 'Gift Horse Emporium', 'shop', 'redeem', 'Two floors of things nobody needs at prices nobody checks. Do not look it in the mouth.',
  { cost: 5600, upkeep: 140, unlock: 7, w: 2.6, d: 2.3, capacity: 14, visit: 13, price: 30, need: 'shop', satisfy: 85, activity: 'shop', staff: 2, appeal: 0.5 },
  box(0, 0, -0.2, 2.2, 0.78, 1.6, 'primary'),
  box(0, 0.78, -0.2, 2.3, 0.07, 1.7, 'trim'),
  box(0, 0.85, -0.25, 1.8, 0.6, 1.36, 'primary'),
  box(0, 1.45, -0.25, 1.96, 0.1, 1.5, 'roof'),
  door(0, 0, 0.585, 0.34, 0.44),
  mirror(box(0.66, 0.16, 0.585, 0.62, 0.42, 0.05, 'glass', { e: 0.9 })),
  box(0, 0.64, 0.82, 2.3, 0.05, 0.44, 'secondary', { r: [14, 0, 0], anim: 'sway', sp: 0.4, amp: 0.03 }),
  [-0.56, 0, 0.56].map(x => win(x, 1.0, 0.41, 0.28, 0.3)),
  // window displays
  box(0.6, 0.18, 0.64, 0.14, 0.14, 0.04, 'pink'), box(0.82, 0.18, 0.64, 0.12, 0.22, 0.04, 'yellow'), sphere(-0.66, 0.18, 0.6, 0.18, 0.18, 0.1, 'purple', { n: 6 }),
  // the present
  grp(1, [0, 1.55, -0.25], { anim: 'spin', sp: 14 },
    box(0, 1.55, -0.25, 0.84, 0.62, 0.84, 'accent', { e: 0.3 }),
    box(0, 1.55, -0.25, 0.2, 0.635, 0.86, 'secondary'), box(0, 1.55, -0.25, 0.86, 0.635, 0.2, 'secondary'),
    sphere(-0.16, 2.14, -0.25, 0.34, 0.24, 0.2, 'secondary', { n: 6, r: [0, 0, 25] }), sphere(0.16, 2.14, -0.25, 0.34, 0.24, 0.2, 'secondary', { n: 6, r: [0, 0, -25] })),
  mirror(box(1.14, 0, 0.9, 0.22, 0.22, 0.22, 'wood'), bush(1.14, 0.22, 0.9, 0.3)),
  lvl(2, cyl(-0.86, 1.55, 0.3, 0.02, 0.7, 0.02, 'white', { n: 4 }), sphere(-0.86, 2.2, 0.3, 0.26, 0.3, 0.26, 'pink', { n: 6, anim: 'bob', sp: 0.4, amp: 0.03 }),
    cyl(0.86, 1.55, 0.3, 0.02, 0.6, 0.02, 'white', { n: 4 }), sphere(0.86, 2.1, 0.3, 0.26, 0.3, 0.26, 'teal', { n: 6, anim: 'bob', sp: 0.33, amp: 0.03 })),
  lvl(3, box(0, 0.8, 0.6, 2.24, 0.05, 0.05, 'light', { e: 1 }), box(0, 1.5, 0.48, 1.9, 0.05, 0.05, 'light', { e: 1 })),
);

B('galleria', 'Galactic Galleria', 'shop', 'local_mall', 'Three hundred shops under one roof. Two hundred and ninety sell phone cases.',
  { cost: 18000, upkeep: 450, unlock: 11, w: 4.2, d: 3.2, capacity: 40, visit: 18, price: 52, need: 'shop', satisfy: 100, activity: 'shop', staff: 4, appeal: 1 },
  box(0, 0, -0.2, 3.8, 1.0, 2.4, 'primary'),
  mirror(box(1.3, 1.0, -0.2, 1.24, 0.1, 2.5, 'roof')),
  cyl(0, 1.0, -1.4, 1.5, 2.4, 1.5, 'glass', { n: 12, r: [90, 0, 0], e: 0.7 }),
  [-0.9, -0.1, 0.7].map(z => cyl(0, 1.0, z, 1.56, 0.07, 1.56, 'trim', { n: 12, r: [90, 0, 0] })),
  // entrance
  box(0, 0, 1.02, 1.3, 1.02, 0.14, 'secondary'), box(0, 0, 1.08, 0.9, 0.7, 0.1, 'glass', { e: 0.9 }),
  box(0, 0.76, 1.1, 1.0, 0.16, 0.05, 'accent', { e: 0.8 }),
  box(0, 0, 1.3, 1.5, 0.06, 0.5, 'trim'),
  mirror(box(1.25, 0.18, 1.0, 0.9, 0.4, 0.05, 'glass', { e: 0.9 }), box(1.25, 0.7, 1.16, 1.1, 0.05, 0.36, 'accent', { r: [14, 0, 0] }),
    winX(1.9, 0.5, -0.2, 1.4, 0.3)),
  mirror(box(0.78, 0.2, 1.1, 0.06, 0.6, 0.02, 'roof', { anim: 'sway', sp: 0.5, amp: 0.03 })),
  // rotating bag
  cyl(1.72, 1.1, 0.6, 0.06, 0.5, 0.06, 'metal', { n: 5 }),
  grp(1, [1.72, 1.6, 0.6], { anim: 'spin', sp: 30 },
    box(1.72, 1.6, 0.6, 0.5, 0.56, 0.22, 'pink', { e: 0.4 }), torus(1.72, 2.14, 0.56, 0.3, 0.05, 0.3, 'white', { n: 8, r: [90, 0, 0] })),
  mirror(box(0.95, 0, 1.38, 0.3, 0.24, 0.3, 'stone'), bush(0.95, 0.24, 1.38, 0.36)),
  lvl(2, box(-1.3, 1.1, 0.7, 1.1, 0.5, 0.06, 'dark'), box(-1.3, 1.14, 0.735, 1.0, 0.42, 0.02, 'secondary', { e: 0.9 })),
  lvl(3, mirror(lamp(1.95, 0, 1.4, 0.7)), cyl(0, 1.75, -0.2, 0.06, 0.5, 0.06, 'metal', { n: 4 }), sphere(0, 2.2, -0.2, 0.16, 0.16, 0.16, 'light', { n: 6, e: 1 })),
);

// =============================================================================================== NIGHTLIFE
const torch = (x, y, z, h = 0.6) => [cyl(x, y, z, 0.05, h, 0.05, 'wood', { n: 5 }), cone(x, y + h, z, 0.13, 0.2, 0.13, 'orange', { n: 5, e: 1, anim: 'pulse', sp: 2, amp: 0.2 })];
B('beach_bar', 'The Tipsy Coconut', 'night', 'local_bar', 'Cocktails with tiny umbrellas, and tiny cocktails with enormous umbrellas.',
  { cost: 950, upkeep: 26, unlock: 2, w: 2.6, d: 2.4, capacity: 10, visit: 16, price: 13, need: 'fun', satisfy: 55, activity: 'eat', show: true, outdoor: true, night: true, staff: 1, appeal: 0.5, stand: [0, 0.4, 0.95, 0.55], look: [0, -0.78] },
  box(0, 0, 0, 2.5, 0.06, 2.3, 'sand'),
  box(0, 0.06, -0.78, 1.6, 0.42, 0.44, 'wood'), box(0, 0.48, -0.78, 1.74, 0.05, 0.56, 'trim'),
  mirror(cyl(0.78, 0.06, -0.56, 0.07, 0.95, 0.07, 'wood', { n: 5 }), cyl(0.78, 0.06, -1.0, 0.07, 0.95, 0.07, 'wood', { n: 5 })),
  box(0, 1.0, -0.78, 2.0, 0.4, 0.74, 'roof', { taper: 0.5 }), box(0, 0.97, -0.78, 2.04, 0.05, 0.78, 'secondary'),
  [[-0.4, 'pink'], [-0.14, 'teal'], [0.12, 'yellow'], [0.4, 'purple']].map(([x, c]) => cyl(x, 0.53, -0.9, 0.08, 0.2, 0.08, c, { n: 5, e: 0.7 })),
  // cocktail sign
  cyl(0, 1.38, -0.78, 0.2, 0.04, 0.2, 'white', { n: 6 }), cyl(0, 1.4, -0.78, 0.035, 0.26, 0.035, 'white', { n: 4 }),
  cone(0, 2.0, -0.78, 0.6, 0.36, 0.6, 'pink', { n: 8, r: [180, 0, 0], e: 0.8 }),
  sphere(0.16, 1.98, -0.78, 0.12, 0.12, 0.12, 'leaf', { n: 5 }),
  // lounge
  [[-0.95, 0.5, 'accent'], [0.95, 0.4, 'secondary'], [-0.8, -0.1, 'roof']].map(([x, z, c]) => sphere(x, 0.0, z, 0.36, 0.26, 0.36, c, { n: 6 })),
  cyl(0.9, 0.06, -0.1, 0.3, 0.2, 0.3, 'wood', { n: 6 }),
  mirror(torch(1.12, 0.06, 1.02, 0.62)),
  [-0.9, -0.45, 0, 0.45, 0.9].map(x => sphere(x, 0.9, -0.4, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 })),
  lvl(2, mirror(cyl(0.5, 0.06, -0.38, 0.14, 0.26, 0.14, 'accent', { n: 6 }))),
  lvl(3, palm(-1.02, 0.06, -0.9, 1.0, 0.8)),
);

B('dance_floor', 'Disco Asteroid', 'night', 'nightlife', 'Dance like nobody is watching. Everybody is watching.',
  { cost: 3600, upkeep: 90, unlock: 5, shape: 'circle', w: 3.2, capacity: 22, visit: 20, price: 16, need: 'fun', satisfy: 75, activity: 'dance', show: true, outdoor: true, night: true, staff: 1, appeal: 1, stand: [0, 0.25, 0.85, 0.75], look: [0, -1.2] },
  cyl(0, 0, 0, 3.1, 0.07, 3.1, 'dark', { n: 18 }),
  torus(0, 0.03, 0, 3.0, 0.08, 3.0, 'accent', { n: 18, e: 0.8 }),
  [-1, 0, 1].map(i => [-1, 0, 1].map(j => box(i * 0.56, 0.07, j * 0.56 + 0.1, 0.52, 0.02, 0.52, ['pink', 'teal', 'yellow', 'purple'][(i + 1 + (j + 1) * 3) % 4], { e: 0.9 }))),
  // DJ booth + speakers
  box(0, 0.07, -1.2, 0.9, 0.44, 0.3, 'secondary'), box(0, 0.51, -1.2, 1.0, 0.04, 0.36, 'dark'),
  mirror(cyl(0.22, 0.55, -1.2, 0.22, 0.02, 0.22, 'black', { n: 8 })), box(0, 0.24, -1.045, 0.7, 0.1, 0.02, 'accent', { e: 1 }),
  mirror(box(0.95, 0.07, -0.98, 0.36, 0.7, 0.3, 'dark', { r: [0, -35, 0] }), cyl(0.87, 0.5, -0.86, 0.22, 0.03, 0.22, 'grey', { n: 8, r: [90, -35, 0] })),
  // mirror ball gantry
  mirror(cyl(1.44, 0.07, 0.1, 0.08, 1.7, 0.08, 'metal', { n: 5 })), box(0, 1.72, 0.1, 2.96, 0.07, 0.07, 'metal'),
  cyl(0, 1.5, 0.1, 0.02, 0.24, 0.02, 'metal', { n: 4 }),
  sphere(0, 1.14, 0.1, 0.4, 0.4, 0.4, 'white', { n: 8, e: 0.6, anim: 'spin', sp: 90 }),
  mirror(cyl(0.8, 1.72, 0.1, 0.2, 0.26, 0.2, 'black', { n: 6, r: [0, 0, 150] }), cyl(0.687, 1.525, 0.1, 0.17, 0.03, 0.17, 'pink', { n: 6, e: 1, r: [0, 0, 150] })),
  lvl(2, mirror(sphere(1.0, 0.04, 1.0, 0.16, 0.16, 0.16, 'light', { n: 5, e: 1 }), sphere(0.55, 0.04, 1.33, 0.16, 0.16, 0.16, 'pink', { n: 5, e: 1 }))),
  lvl(3, torus(0, 1.08, 0.1, 0.8, 0.05, 0.8, 'pink', { n: 12, e: 1, anim: 'pulse', sp: 1, amp: 0.15 })),
);

B('moon_cinema', 'Moonbeam Movies', 'night', 'movie', 'Classic films under the stars. The stars have complained about the noise.',
  { cost: 6800, upkeep: 170, unlock: 8, w: 3.6, d: 3.0, capacity: 28, visit: 26, price: 24, need: 'fun', satisfy: 85, activity: 'watch', show: true, outdoor: true, night: true, staff: 2, appeal: 1, stand: [0, 0.4, 1.3, 0.75], look: [0, -1.3] },
  box(0, 0, 0, 3.5, 0.05, 2.9, 'sand'),
  // screen
  mirror(box(1.3, 0, -1.3, 0.12, 0.5, 0.12, 'metal')),
  box(0, 0.44, -1.3, 3.1, 1.5, 0.12, 'dark'), box(0, 0.52, -1.235, 2.9, 1.34, 0.02, '#DCEBFF', { e: 0.9 }),
  cyl(0.5, 1.3, -1.22, 0.7, 0.02, 0.7, 'orange', { n: 10, r: [90, 0, 0], e: 1 }),
  cyl(0.5, 1.3, -1.21, 1.2, 0.02, 0.16, 'yellow', { n: 8, r: [90, 0, 14], e: 1 }),
  box(-0.8, 0.6, -1.22, 0.5, 0.5, 0.02, '#6A7FDB', { e: 1, taper: 1 }), sphere(-0.8, 1.15, -1.22, 0.24, 0.24, 0.04, '#6A7FDB', { n: 6, e: 1 }),
  // deckchairs
  [0.0, 0.62].map((z, r) => [-1.0, -0.33, 0.33, 1.0].map((x, i) => box(x + r * 0.16, 0.05, z, 0.34, 0.07, 0.44, (i + r) % 2 ? 'accent' : 'secondary', { r: [-24, 0, 0] }))),
  // projector booth + popcorn cart
  box(-1.36, 0.05, 1.08, 0.6, 0.56, 0.5, 'primary'), box(-1.36, 0.61, 1.08, 0.7, 0.08, 0.6, 'roof'),
  cyl(-1.26, 0.38, 0.84, 0.14, 0.06, 0.14, 'light', { n: 6, r: [-90, 0, 0], e: 1 }),
  box(1.36, 0.14, 1.1, 0.5, 0.4, 0.4, 'red'), box(1.36, 0.54, 1.1, 0.44, 0.3, 0.34, 'glass', { e: 0.7 }), sphere(1.36, 0.54, 1.1, 0.34, 0.24, 0.26, '#FFF1B8', { n: 6 }),
  box(1.36, 0.84, 1.1, 0.56, 0.06, 0.46, 'white'), cyl(1.65, 0.13, 1.1, 0.16, 0.05, 0.16, 'dark', { n: 6, r: [0, 0, 90] }), cyl(1.07, 0.13, 1.1, 0.16, 0.05, 0.16, 'dark', { n: 6, r: [0, 0, -90] }),
  mirror(lamp(1.64, 0.05, 0.2, 0.7)),
  lvl(2, mirror(box(1.56, 0.5, -1.28, 0.2, 0.5, 0.2, 'dark'))),
  lvl(3, [0, 1, 2, 3, 4].map(i => sphere(-1.2 + i * 0.6, 1.98, -1.3, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }))),
);

B('nightclub', 'Club Supernova', 'night', 'celebration', 'Open until the last guest collapses. The bouncer is a retired asteroid.',
  { cost: 19000, upkeep: 480, unlock: 12, w: 3.4, d: 3.0, capacity: 40, visit: 24, price: 48, need: 'fun', satisfy: 100, activity: 'dance', night: true, staff: 3, appeal: 1 },
  box(0, 0, -0.25, 3.0, 1.3, 2.3, 'dark'),
  box(0, 0.3, -0.25, 3.04, 0.06, 2.34, 'accent', { e: 1 }), box(0, 0.66, -0.25, 3.04, 0.06, 2.34, 'secondary', { e: 1 }), box(0, 1.02, -0.25, 3.04, 0.06, 2.34, 'accent', { e: 1 }),
  box(0, 1.3, -0.25, 3.12, 0.1, 2.42, 'roof'),
  // entrance, rope and bouncer
  box(0, 0, 0.9, 1.0, 0.86, 0.14, 'roof'), box(0, 0, 0.95, 0.6, 0.62, 0.1, 'pink', { e: 1 }),
  mirror(cyl(0.5, 0, 1.36, 0.06, 0.3, 0.06, 'metal', { n: 5 })), box(0, 0.24, 1.36, 0.96, 0.04, 0.04, 'red'),
  cyl(0.82, 0, 1.2, 0.28, 0.34, 0.28, 'black', { n: 6, taper: 0.2 }), sphere(0.82, 0.3, 1.2, 0.2, 0.2, 0.2, '#9C9690', { n: 6 }),
  box(0.82, 0.39, 1.29, 0.16, 0.04, 0.03, 'black'),
  // supernova sign
  grp(1, [0, 2.05, 0.2], { anim: 'pulse', sp: 0.9, amp: 0.1 },
    box(0, 1.55, 0.2, 1.0, 1.0, 0.1, 'accent', { e: 1 }), box(0.354, 1.696, 0.2, 1.0, 1.0, 0.1, 'accent', { e: 1, r: [0, 0, 45] }),
    cyl(0, 2.05, 0.26, 0.5, 0.04, 0.5, 'white', { n: 8, r: [90, 0, 0], e: 1 })),
  box(0, 1.4, 0.2, 0.1, 0.2, 0.1, 'metal'),
  // searchlights
  mirror(cyl(1.15, 1.4, -1.0, 0.3, 0.2, 0.3, 'metal', { n: 6 }),
    cyl(1.15, 1.6, -1.0, 0.36, 0.4, 0.36, 'black', { n: 8, r: [0, 0, -20], g: 3, anim: 'swing', ax: [0, 0, 1], sp: 0.3, amp: 25, pv: [1.15, 1.6, -1.0] }),
    cyl(1.288, 1.976, -1.0, 0.3, 0.03, 0.3, 'light', { n: 8, e: 1, r: [0, 0, -20], g: 3, pv: [1.15, 1.6, -1.0] })),
  mirror(box(1.2, 0.36, 0.905, 0.5, 0.56, 0.02, 'purple', { e: 0.8 })),
  mirror(box(1.36, 0, 1.2, 0.3, 0.44, 0.3, 'black'), cyl(1.36, 0.14, 1.36, 0.2, 0.02, 0.2, 'grey', { n: 8, r: [90, 0, 0] })),
  lvl(2, mirror(sphere(1.4, 1.4, 0.8, 0.2, 0.2, 0.2, 'pink', { n: 6, e: 1 }), sphere(1.4, 1.4, -0.2, 0.2, 0.2, 0.2, 'secondary', { n: 6, e: 1 }))),
  lvl(3, torus(0, 1.9, 0.14, 1.5, 0.06, 1.5, 'secondary', { n: 14, e: 1, r: [90, 0, 0], anim: 'pulse', sp: 0.9, amp: 0.08 })),
);

// =============================================================================================== RIDES
B('spin_o_tron', 'Spin-O-Tron', 'ride', 'attractions', 'Goes round. Goes round faster. Comes with a complimentary bucket.',
  { cost: 1400, upkeep: 35, unlock: 2, shape: 'circle', w: 3.0, capacity: 12, visit: 16, price: 16, need: 'fun', satisfy: 60, activity: 'ride', outdoor: true, staff: 2 },
  cyl(0, 0, 0, 2.9, 0.12, 2.9, 'secondary', { n: 16 }),
  cyl(0, 0.12, 0, 1.0, 0.1, 1.0, 'trim', { n: 10 }),
  cyl(0, 0.22, 0, 0.44, 1.4, 0.44, 'primary', { n: 8 }),
  cyl(0, 0.6, 0, 0.48, 0.14, 0.48, 'accent', { n: 8 }), cyl(0, 1.1, 0, 0.48, 0.14, 0.48, 'accent', { n: 8 }),
  grp(1, [0, 1.6, 0], { anim: 'spin', sp: 50 },
    cone(0, 1.66, 0, 2.5, 0.56, 2.5, 'roof', { n: 12 }),
    cyl(0, 1.56, 0, 2.54, 0.12, 2.54, 'accent', { n: 12, e: 0.6 }),
    sphere(0, 2.16, 0, 0.22, 0.22, 0.22, 'light', { n: 6, e: 1 }),
    ring(6, 1.0, (x, z, a, i) => [
      cyl(x, 0.66, z, 0.03, 0.94, 0.03, 'metal', { n: 4 }),
      box(x, 0.5, z, 0.28, 0.2, 0.24, ['pink', 'yellow', 'teal', 'orange', 'purple', 'white'][i], { r: [0, a, 0] }),
    ])),
  mirror(cyl(0.4, 0.12, 1.36, 0.07, 0.46, 0.07, 'trim', { n: 5 })), box(0, 0.54, 1.36, 0.94, 0.14, 0.06, 'accent', { e: 0.6 }),
  lvl(2, ring(6, 1.2, (x, z) => sphere(x, 1.5, z, 0.11, 0.11, 0.11, 'light', { n: 4, e: 1, g: 1, pv: [0, 1.6, 0] }), 30)),
  lvl(3, torus(0, 0.1, 0, 2.86, 0.07, 2.86, 'light', { n: 16, e: 1 })),
);

B('pirate_ship', 'The Queasy Galleon', 'ride', 'sailing', 'Swings back and forth like a real ship in a storm, minus the scurvy.',
  { cost: 2800, upkeep: 72, unlock: 4, w: 3.8, d: 2.0, capacity: 16, visit: 16, price: 18, need: 'fun', satisfy: 70, activity: 'ride', outdoor: true, staff: 2 },
  box(0, 0, 0, 3.7, 0.1, 1.9, 'wood'),
  [0.72, -0.72].map(z => [box(-1.15, 0.1, z, 0.13, 2.5, 0.13, 'primary', { r: [0, 0, -27] }), box(1.15, 0.1, z, 0.13, 2.5, 0.13, 'primary', { r: [0, 0, 27] })]),
  cyl(0, 2.3, -0.84, 0.14, 1.68, 0.14, 'metal', { n: 6, r: [90, 0, 0] }),
  sphere(0, 2.17, 0.78, 0.26, 0.26, 0.2, 'accent', { n: 6, e: 0.5 }),
  grp(1, [0, 2.3, 0], { anim: 'swing', ax: [0, 0, 1], sp: 0.28, amp: 24 },
    dome(0, 0.78, 0, 2.2, 0.46, 0.92, 'secondary', { n: 10, r: [180, 0, 0] }),
    cyl(0, 0.76, 0, 2.26, 0.1, 0.98, 'accent', { n: 10, e: 0.45 }),
    box(-0.78, 0.86, 0, 0.5, 0.26, 0.72, 'roof'),
    cone(1.0, 0.84, 0, 0.16, 0.5, 0.16, 'accent', { n: 5, r: [0, 0, -65] }),
    box(0, 0.86, 0, 0.1, 1.46, 0.1, 'wood'),
    box(0.07, 1.2, 0, 0.04, 0.66, 0.8, 'white'),
    box(-0.78, 1.12, 0, 0.05, 0.7, 0.05, 'wood'), box(-0.9, 1.62, 0, 0.26, 0.18, 0.02, 'black'),
    box(-0.62, 0.86, 0, 0.07, 1.6, 0.07, 'metal', { r: [0, 0, -23] }), box(0.62, 0.86, 0, 0.07, 1.6, 0.07, 'metal', { r: [0, 0, 23] })),
  // ticket hut + barrels
  box(1.5, 0.1, 0.62, 0.5, 0.56, 0.44, 'primary'), box(1.5, 0.66, 0.62, 0.6, 0.16, 0.54, 'roof', { taper: 0.4 }), box(1.5, 0.34, 0.845, 0.3, 0.2, 0.02, 'glass', { e: 0.8 }),
  cyl(-1.55, 0.1, 0.66, 0.24, 0.3, 0.24, 'wood', { n: 6 }), cyl(-1.3, 0.1, 0.72, 0.2, 0.24, 0.2, 'wood', { n: 6 }),
  lamp(-1.7, 0.1, -0.8, 0.6), lamp(1.7, 0.1, -0.8, 0.6),
  lvl(2, [-0.6, -0.2, 0.2, 0.6].map(x => sphere(x, 2.2, 0.8, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }))),
  lvl(3, box(0, 2.42, 0.0, 0.05, 0.5, 0.05, 'wood'), box(0.14, 2.76, 0, 0.28, 0.18, 0.02, 'red', { anim: 'sway', sp: 0.7, amp: 0.05 })),
);

{
  const R = 1.68, HY = 2.05;
  B('ferris_wheel', 'Big Wheel of Regret', 'ride', 'attractions', 'Magnificent views of everything you could have built instead.',
    { cost: 5000, upkeep: 125, unlock: 6, w: 4.0, d: 2.0, capacity: 24, visit: 22, price: 22, need: 'fun', satisfy: 85, activity: 'ride', outdoor: true, staff: 2, appeal: 2 },
    box(0, 0, 0, 3.9, 0.1, 1.9, 'trim'),
    [0.44, -0.44].map(z => [box(-1.0, 0.1, z, 0.14, 2.2, 0.14, 'primary', { r: [0, 0, -27.5] }), box(1.0, 0.1, z, 0.14, 2.2, 0.14, 'primary', { r: [0, 0, 27.5] })]),
    cyl(0, HY, -0.52, 0.2, 1.04, 0.2, 'metal', { n: 6, r: [90, 0, 0] }),
    grp(1, [0, HY, 0], { anim: 'spin', ax: [0, 0, 1], sp: 12 },
      torus(0, HY, 0.14, 3.4, 0.08, 3.4, 'secondary', { n: 18, r: [90, 0, 0] }),
      torus(0, HY, -0.22, 3.4, 0.08, 3.4, 'secondary', { n: 18, r: [90, 0, 0] }),
      [0, 45, 90, 135].map(a => box(R * Math.sin(a * Math.PI / 180), HY - R * Math.cos(a * Math.PI / 180), 0, 0.05, 2 * R, 0.05, 'trim', { r: [0, 0, a] })),
      ring(8, R, (x, y, a, i) => sphere(x, HY + y - 0.19, 0, 0.38, 0.38, 0.34, ['roof', 'accent', 'secondary', 'pink'][i % 4], { n: 6, e: 0.45 })),
      cyl(0, HY, 0.22, 0.56, 0.08, 0.56, 'accent', { n: 8, r: [90, 0, 0], e: 0.7 })),
    // ticket booth + queue rail
    box(1.5, 0.1, 0.62, 0.5, 0.56, 0.44, 'primary'), box(1.5, 0.66, 0.62, 0.6, 0.16, 0.54, 'roof', { taper: 0.4 }), box(1.5, 0.34, 0.845, 0.3, 0.2, 0.02, 'glass', { e: 0.8 }),
    box(-0.9, 0.1, 0.8, 1.5, 0.22, 0.04, 'accent'),
    lvl(2, ring(8, R, (x, y) => sphere(x, HY + y - 0.05, 0.2, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1, g: 1, pv: [0, HY, 0] }), 22.5)),
    lvl(3, mirror(lamp(-1.75, 0.1, -0.8, 0.7))),
  );
}

B('drop_tower', 'The Plummet', 'ride', 'paragliding', 'Up slowly, down immediately. Loose change is collected at the bottom and kept.',
  { cost: 6000, upkeep: 150, unlock: 7, shape: 'circle', w: 2.4, capacity: 12, visit: 14, price: 26, need: 'fun', satisfy: 90, activity: 'ride', outdoor: true, staff: 2, appeal: 1 },
  cyl(0, 0, 0, 2.3, 0.14, 2.3, 'secondary', { n: 12 }),
  cyl(0, 0.14, 0, 0.9, 0.2, 0.9, 'trim', { n: 8 }),
  cyl(0, 0.34, 0, 0.5, 4.0, 0.5, 'primary', { n: 8, taper: 0.25 }),
  [1.2, 2.2, 3.2].map(y => cyl(0, y, 0, 0.5 - (y - 0.34) * 0.03, 0.14, 0.5 - (y - 0.34) * 0.03, 'accent', { n: 8 })),
  cyl(0, 4.34, 0, 0.8, 0.14, 0.8, 'roof', { n: 8 }), dome(0, 4.48, 0, 0.6, 0.26, 0.6, 'roof', { n: 8 }),
  sphere(0, 4.7, 0, 0.2, 0.2, 0.2, 'red', { n: 6, e: 1, anim: 'pulse', sp: 1.2, amp: 0.3 }),
  grp(1, [0, 2.2, 0], { anim: 'bob', sp: 0.18, amp: 1.45 },
    torus(0, 2.1, 0, 1.6, 0.26, 1.6, 'accent', { n: 12, e: 0.5 }),
    cyl(0, 2.14, 0, 1.1, 0.16, 1.1, 'dark', { n: 8 }),
    ring(6, 0.68, (x, z, a, i) => box(x, 2.3, z, 0.24, 0.3, 0.1, ['pink', 'teal'][i % 2], { r: [0, a, 0] }))),
  mirror(cyl(0.4, 0.14, 1.02, 0.07, 0.46, 0.07, 'trim', { n: 5 })), box(0, 0.56, 1.02, 0.94, 0.14, 0.06, 'accent', { e: 0.6 }),
  lvl(2, ring(4, 0.3, (x, z) => sphere(x, 3.9, z, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }), 45)),
  lvl(3, torus(0, 0.12, 0, 2.2, 0.07, 2.2, 'light', { n: 12, e: 1 })),
);

{
  const cx = 0.55, cy = 1.25, cz = -0.1, R = 1.4, T = 14 * Math.PI / 180, sT = Math.sin(T), cT = Math.cos(T);
  const on = (a, lift = 0) => { const lx = R * Math.sin(a * Math.PI / 180), lz = R * Math.cos(a * Math.PI / 180); return [cx + lx, cy - lz * sT + lift, cz + lz * cT]; };
  B('comet_coaster', 'The Vomit Comet', 'ride', 'attractions', 'Three loops, two corkscrews and one very busy cleaner.',
    { cost: 11000, upkeep: 280, unlock: 9, w: 4.6, d: 3.2, capacity: 28, visit: 18, price: 36, need: 'fun', satisfy: 100, activity: 'ride', outdoor: true, staff: 3, appeal: 2 },
    box(0, 0, 0, 4.5, 0.08, 3.1, 'stone'),
    torus(cx, cy, cz, 2 * R + 0.1, 0.11, 2 * R + 0.1, 'accent', { n: 20, r: [14, 0, 0], e: 0.4 }),
    [20, 90, 160, 230, 300].map(a => { const [x, y, z] = on(a); return cyl(x, 0.08, z, 0.09, y - 0.06, 0.09, 'metal', { n: 5 }); }),
    // the loop
    torus(-1.3, 1.2, 0.9, 1.9, 0.11, 1.9, 'accent', { n: 18, r: [90, 0, 0], e: 0.4 }),
    box(-1.3, 0.08, 0.95, 1.2, 0.2, 0.14, 'metal'),
    mirror(box(0.6, 0.08, 0, 0.1, 0.9, 0.1, 'metal', { r: [0, 0, 14] })).map((p, i) => ({ ...p, p: [-1.3 + (i ? -0.6 : 0.6), 0.08, 0.95], r: [0, 0, i ? -14 : 14] })),
    // train
    grp(1, [cx, cy + 0.05, cz], { anim: 'spin', ax: [0, cT, sT], sp: 55 },
      [-0.42, 0, 0.42].map((k, i) => box(cx + R, cy + 0.1 - k * sT, cz + k * cT, 0.34, 0.22, 0.38, i === 2 ? 'roof' : 'secondary', { r: [14, 0, 0] })),
      box(cx + R, cy + 0.3 - 0.42 * sT, cz + 0.42 * cT, 0.2, 0.14, 0.2, 'glass', { r: [14, 0, 0], e: 0.6 })),
    // station
    box(1.55, 0.08, 1.15, 1.1, 0.46, 0.6, 'primary'), roof(1.55, 0.54, 1.15, 0.8, 0.3, 1.24, 'roof', { r: [0, 90, 0] }),
    box(1.55, 0.2, 1.455, 0.5, 0.22, 0.02, 'glass', { e: 0.8 }), box(1.55, 0.9, 1.3, 0.8, 0.2, 0.05, 'accent', { e: 0.8 }),
    box(0.3, 0.08, 1.38, 1.2, 0.2, 0.04, 'secondary'),
    lvl(2, [20, 160, 300].map(a => { const [x, y, z] = on(a, 0.12); return sphere(x, y, z, 0.14, 0.14, 0.14, 'light', { n: 5, e: 1 }); })),
    lvl(3, torus(-1.3, 1.2, 0.84, 1.98, 0.05, 1.98, 'light', { n: 18, r: [90, 0, 0], e: 1 })),
  );
}

// =============================================================================================== FUTURE
B('zero_g_dome', 'Zero-G Dome', 'future', 'bubble_chart', 'Float like an astronaut, flail like a tourist. Lunch is served before, never after.',
  { cost: 16000, upkeep: 400, unlock: 10, shape: 'circle', w: 3.6, capacity: 30, visit: 20, price: 44, need: 'fun', satisfy: 100, activity: 'ride', staff: 3, appeal: 2 },
  cyl(0, 0, 0, 3.5, 0.22, 3.5, 'secondary', { n: 16 }),
  dome(0, 0.22, 0, 3.2, 1.7, 3.2, 'glass', { n: 14, e: 0.5 }),
  torus(0, 0.2, 0, 3.3, 0.1, 3.3, 'trim', { n: 16 }),
  torus(0, 0.78, 0, 3.06, 0.07, 3.06, 'trim', { n: 16 }), torus(0, 1.38, 0, 2.34, 0.07, 2.34, 'trim', { n: 14 }),
  cyl(0, 1.9, 0, 0.5, 0.12, 0.5, 'metal', { n: 8 }),
  sphere(0, 2.0, 0, 0.3, 0.3, 0.3, 'purple', { n: 6, e: 1, anim: 'pulse', sp: 0.7, amp: 0.2 }),
  // airlock
  cyl(0, 0.36, 1.2, 0.72, 0.54, 0.72, 'primary', { n: 8, r: [90, 0, 0] }), cyl(0, 0.36, 1.74, 0.5, 0.02, 0.5, 'glass', { n: 8, r: [90, 0, 0], e: 0.9 }),
  // escaped guests
  grp(1, [0, 2.3, 0], { anim: 'spin', sp: 16 },
    [[0, 'pink', 2.5], [130, 'yellow', 2.75], [235, 'teal', 2.35]].map(([a, c, y]) => {
      const x = 1.05 * Math.sin(a * Math.PI / 180), z = 1.05 * Math.cos(a * Math.PI / 180);
      return [sphere(x, y, z, 0.26, 0.36, 0.26, c, { n: 6, r: [0, 0, 40 + a / 3] }), sphere(x - 0.16, y + 0.27, z, 0.2, 0.2, 0.2, '#F2C9A0', { n: 6 })];
    })),
  ring(3, 1.62, (x, z) => [cyl(x, 0, z, 0.14, 0.6, 0.14, 'metal', { n: 5, taper: 0.4 }), sphere(x, 0.56, z, 0.16, 0.16, 0.16, 'purple', { n: 5, e: 1 })], 60),
  lvl(2, torus(0, 0.1, 0, 3.52, 0.06, 3.52, 'light', { n: 16, e: 1 })),
  lvl(3, grp(2, [0, 2.3, 0], { anim: 'spin', sp: -24 }, sphere(-0.9, 3.0, 0.3, 0.3, 0.3, 0.3, 'orange', { n: 6 }), torus(-0.9, 3.12, 0.3, 0.52, 0.05, 0.52, 'yellow', { n: 8, r: [20, 0, 0] }))),
);

B('holo_arcade', 'Holo-Arcade', 'future', 'sports_esports', 'Fully immersive games. Please stop trying to eat the holographic fruit.',
  { cost: 17500, upkeep: 440, unlock: 11, w: 2.8, d: 2.4, capacity: 26, visit: 18, price: 46, need: 'fun', satisfy: 95, activity: 'ride', staff: 2, appeal: 1 },
  box(0, 0, -0.2, 2.5, 1.0, 1.8, 'dark'),
  box(0, 0.0, -0.2, 2.54, 0.08, 1.84, 'secondary', { e: 0.8 }), box(0, 0.92, -0.2, 2.56, 0.07, 1.86, 'accent', { e: 1 }), box(0, 0.99, -0.2, 2.5, 0.03, 1.8, 'dark'),
  box(0, 0, 0.66, 0.8, 0.78, 0.1, 'roof'), box(0, 0, 0.7, 0.54, 0.6, 0.08, 'purple', { e: 1 }),
  // screens
  mirror(box(0.84, 0.3, 0.705, 0.6, 0.46, 0.02, 'glass', { e: 0.9 })),
  cyl(0.84, 0.53, 0.72, 0.26, 0.02, 0.26, 'yellow', { n: 8, r: [90, 0, 0], e: 1 }), box(0.84, 0.36, 0.72, 0.08, 0.08, 0.02, 'pink', { e: 1 }),
  box(-0.94, 0.42, 0.72, 0.1, 0.1, 0.02, 'pink', { e: 1 }), box(-0.84, 0.52, 0.72, 0.1, 0.1, 0.02, 'pink', { e: 1 }), box(-0.74, 0.42, 0.72, 0.1, 0.1, 0.02, 'pink', { e: 1 }),
  // rooftop holograms
  cyl(-0.75, 1.0, -0.2, 0.3, 0.08, 0.3, 'metal', { n: 6 }), cyl(0.75, 1.0, -0.2, 0.3, 0.08, 0.3, 'metal', { n: 6 }), cyl(0, 1.0, -0.5, 0.3, 0.08, 0.3, 'metal', { n: 6 }),
  grp(1, [-0.75, 1.3, -0.2], { anim: 'bob', sp: 0.4, amp: 0.07 },
    cyl(-0.75, 1.3, -0.2, 0.56, 0.3, 0.5, 'teal', { n: 8, e: 1 }), dome(-0.75, 1.6, -0.2, 0.56, 0.3, 0.5, 'teal', { n: 8, e: 1 }),
    sphere(-0.87, 1.6, 0.04, 0.14, 0.16, 0.06, 'white', { n: 5, e: 1 }), sphere(-0.63, 1.6, 0.04, 0.14, 0.16, 0.06, 'white', { n: 5, e: 1 })),
  grp(2, [0.75, 1.55, -0.2], { anim: 'spin', sp: 40 },
    box(0.75, 1.28, -0.2, 0.2, 0.6, 0.12, 'pink', { e: 1 }), box(0.75, 1.48, -0.2, 0.6, 0.2, 0.12, 'pink', { e: 1 })),
  pyr(0, 1.3, -0.5, 0.56, 0.7, 0.56, 'yellow', { e: 1, anim: 'pulse', sp: 0.6, amp: 0.12 }),
  box(1.0, 0, 0.9, 0.26, 0.5, 0.2, 'secondary'), box(1.0, 0.3, 1.005, 0.18, 0.14, 0.02, 'light', { e: 1 }),
  lvl(2, cyl(-1.05, 1.0, -0.9, 0.05, 0.7, 0.05, 'metal', { n: 4 }), sphere(-1.05, 1.66, -0.9, 0.14, 0.14, 0.14, 'pink', { n: 5, e: 1, anim: 'pulse', sp: 1.4, amp: 0.3 })),
  lvl(3, torus(0, 1.95, -0.5, 0.9, 0.05, 0.9, 'teal', { n: 12, e: 1, r: [20, 0, 0], anim: 'spin', sp: 60, pv: [0, 1.95, -0.5] })),
);

B('teleporter', 'Teleporter Tours', 'future', 'blur_circular', 'See the whole planet in an instant. Most guests arrive with the correct number of legs.',
  { cost: 24000, upkeep: 600, unlock: 15, shape: 'circle', w: 2.8, capacity: 20, visit: 12, price: 62, need: 'fun', satisfy: 100, activity: 'ride', staff: 2, appeal: 2 },
  cyl(0, 0, 0, 2.7, 0.14, 2.7, 'secondary', { n: 14 }),
  torus(0, 0.1, 0, 2.5, 0.08, 2.5, 'accent', { n: 14, e: 1 }),
  cyl(0, 0.14, 0, 1.5, 0.06, 1.5, 'dark', { n: 12 }),
  // the gate
  torus(0, 1.3, -0.25, 2.1, 0.22, 2.1, 'primary', { n: 16, r: [90, 0, 0] }),
  cyl(0, 1.3, -0.16, 1.7, 0.04, 1.7, 'purple', { n: 14, r: [90, 0, 0], e: 1, anim: 'pulse', sp: 0.5, amp: 0.03 }),
  grp(1, [0, 1.3, -0.1], { anim: 'spin', ax: [0, 0, 1], sp: 70 },
    sphere(0.5, 1.2, -0.12, 0.2, 0.2, 0.08, 'pink', { n: 6, e: 1 }), sphere(-0.3, 1.64, -0.12, 0.16, 0.16, 0.08, 'white', { n: 6, e: 1 }),
    sphere(-0.2, 0.84, -0.12, 0.12, 0.12, 0.08, 'teal', { n: 6, e: 1 })),
  mirror(box(1.0, 0.14, -0.14, 0.34, 0.3, 0.4, 'primary')),
  // pylons with crystals
  mirror(cyl(1.06, 0.14, 0.62, 0.18, 0.7, 0.18, 'metal', { n: 6, taper: 0.4 }),
    pyr(1.06, 0.92, 0.62, 0.2, 0.3, 0.2, 'purple', { e: 1, anim: 'bob', sp: 0.5, amp: 0.05 }),
    pyr(1.06, 0.92, 0.62, 0.2, 0.16, 0.2, 'purple', { e: 1, r: [180, 0, 0] })),
  // console + what was left behind
  box(-0.5, 0.14, 1.02, 0.4, 0.34, 0.2, 'primary', { r: [0, 18, 0] }), box(-0.5, 0.48, 1.02, 0.36, 0.03, 0.18, 'light', { r: [-20, 18, 0], e: 1 }),
  box(0.12, 0.2, 0.2, 0.08, 0.04, 0.16, 'red'), box(0.26, 0.2, 0.24, 0.08, 0.04, 0.16, 'red', { r: [0, 20, 0] }),
  lvl(2, torus(0, 1.3, -0.2, 2.5, 0.05, 2.5, 'light', { n: 16, r: [90, 0, 0], e: 1 })),
  lvl(3, sphere(0, 2.5, -0.14, 0.26, 0.26, 0.26, 'purple', { n: 6, e: 1, anim: 'pulse', sp: 1, amp: 0.3 })),
);

B('antigrav_rink', 'Anti-Grav Rink', 'future', 'ice_skating', 'Ice skating without the ice, the skates or the ground. Falling over still hurts.',
  { cost: 30000, upkeep: 750, unlock: 16, shape: 'circle', w: 4.2, capacity: 46, visit: 22, price: 70, need: 'fun', satisfy: 100, activity: 'dance', show: true, staff: 3, appeal: 3, stand: [0.4, 1.6] },
  cyl(0, 0, 0, 4.1, 0.08, 4.1, 'dark', { n: 20 }),
  cyl(0, 0.05, 0, 3.6, 0.045, 3.6, '#C8F1FF', { n: 20, e: 0.5 }),
  torus(0, 0.03, 0, 3.86, 0.14, 3.86, 'secondary', { n: 20, e: 0.4 }),
  torus(0, 0.07, 0, 1.7, 0.04, 1.7, 'accent', { n: 14, e: 1 }),
  cyl(0, 0.096, 0, 0.5, 0.01, 0.5, 'accent', { n: 8, e: 1 }),
  ring(4, 1.86, (x, z) => [cyl(x, 0.08, z, 0.26, 1.4, 0.26, 'primary', { n: 6, taper: 0.5 }),
    sphere(x, 1.5, z, 0.24, 0.24, 0.24, 'purple', { n: 6, e: 1, anim: 'bob', sp: 0.5, amp: 0.06 })], 45),
  torus(0, 2.0, 0, 2.7, 0.1, 2.7, 'accent', { n: 18, e: 1, anim: 'bob', sp: 0.25, amp: 0.12 }),
  torus(0, 2.2, 0, 1.6, 0.08, 1.6, 'pink', { n: 14, e: 1, r: [14, 0, 0], anim: 'spin', sp: 40, pv: [0, 2.2, 0] }),
  sphere(0, 2.1, 0, 0.44, 0.44, 0.44, 'white', { n: 8, e: 0.9, anim: 'pulse', sp: 0.6, amp: 0.12 }),
  mirror(cyl(0.5, 0.08, 1.9, 0.09, 0.6, 0.09, 'trim', { n: 5 })), box(0, 0.66, 1.9, 1.16, 0.16, 0.07, 'accent', { e: 0.8 }),
  lvl(2, ring(8, 1.97, (x, z) => sphere(x, 0.08, z, 0.13, 0.13, 0.13, 'light', { n: 4, e: 1 }), 22.5)),
  lvl(3, torus(0, 2.5, 0, 0.9, 0.06, 0.9, 'light', { n: 12, e: 1, r: [-20, 0, 0], anim: 'spin', sp: -55, pv: [0, 2.5, 0] })),
);

// =============================================================================================== LANDMARKS
{
  const GOLD = '#EDBE4F', GOLD2 = '#D49F33';
  B('tourist_statue', 'The Unknown Tourist', 'landmark', 'emoji_events', 'He came, he saw, he asked where the toilets were. A hero to us all.',
    { cost: 9000, upkeep: 200, unlock: 8, w: 3.2, d: 3.4, capacity: 30, visit: 12, price: 8, need: 'fun', satisfy: 70, activity: 'watch', show: true, outdoor: true, staff: 1, appeal: 6, stand: [0, 0.6, 1.1, 0.65], look: [0, -1] },
    box(0, 0, 0, 3.1, 0.07, 3.3, 'stone'),
    cyl(0, 0.07, 0.3, 1.7, 0.012, 1.7, 'trim', { n: 14 }), cyl(0, 0.08, 0.3, 1.3, 0.012, 1.3, 'accent', { n: 14 }),
    cyl(0, 0.07, -1.0, 1.2, 0.5, 1.2, 'trim', { n: 8, taper: 0.12 }), box(0, 0.2, -0.44, 0.5, 0.2, 0.04, 'accent', { e: 0.5 }),
    // the great man
    mirror(cyl(0.2, 0.57, -1.0, 0.24, 0.7, 0.24, GOLD, { n: 6 }), box(0.2, 0.57, -0.94, 0.26, 0.06, 0.4, GOLD2)),
    cyl(0, 1.2, -1.0, 0.72, 0.4, 0.5, GOLD2, { n: 8 }),
    cyl(0, 1.58, -1.0, 0.82, 0.84, 0.56, GOLD, { n: 8, taper: 0.12 }),
    sphere(0, 2.4, -1.0, 0.6, 0.6, 0.56, GOLD, { n: 8 }),
    cyl(0, 2.86, -1.0, 0.98, 0.05, 0.98, GOLD2, { n: 10 }), dome(0, 2.9, -1.0, 0.56, 0.24, 0.56, GOLD2, { n: 8 }),
    box(0, 1.86, -0.68, 0.34, 0.24, 0.16, GOLD2), cyl(0, 1.98, -0.6, 0.16, 0.1, 0.16, 'glass', { n: 6, r: [90, 0, 0], e: 0.6 }),
    cyl(-0.42, 2.3, -1.0, 0.2, 0.8, 0.2, GOLD, { n: 6, r: [0, 0, 150] }),
    cyl(0.42, 2.2, -1.0, 0.2, 0.9, 0.2, GOLD, { n: 6, r: [0, 0, -40], anim: 'swing', ax: [0, 0, 1], sp: 0.5, amp: 14 }),
    cone(-0.8, 1.78, -1.0, 0.2, 0.3, 0.2, GOLD2, { n: 6, r: [180, 0, 0] }), sphere(-0.8, 1.74, -1.0, 0.26, 0.26, 0.26, GOLD, { n: 6 }),
    // seagull, obviously
    sphere(0.2, 3.1, -1.0, 0.24, 0.18, 0.18, 'white', { n: 6 }), sphere(0.32, 3.2, -1.0, 0.12, 0.12, 0.12, 'white', { n: 5 }), cone(0.38, 3.26, -1.0, 0.05, 0.1, 0.05, 'orange', { n: 4, r: [0, 0, -90] }),
    // benches + lamps
    mirror(box(1.36, 0.07, 0.4, 0.2, 0.18, 0.8, 'wood'), lamp(1.36, 0.07, 1.4, 0.7)),
    lvl(2, mirror(box(1.3, 0.07, -1.3, 0.34, 0.24, 0.34, 'stone'), bush(1.3, 0.3, -1.3, 0.4))),
    lvl(3, torus(0, 0.5, -1.0, 1.36, 0.06, 1.36, 'light', { n: 12, e: 1 })),
  );
}

B('grand_orrery', 'The Grand Orrery', 'landmark', 'public', 'A hovering model of the planet, on the planet. Philosophers find it troubling. Everyone else takes a selfie.',
  { cost: 40000, upkeep: 900, unlock: 18, shape: 'circle', w: 5.6, capacity: 60, visit: 14, price: 14, need: 'fun', satisfy: 100, activity: 'watch', show: true, outdoor: true, staff: 2, appeal: 12, stand: [1.0, 1.95], look: [0, 0] },
  cyl(0, 0, 0, 5.5, 0.07, 5.5, 'stone', { n: 20 }),
  cyl(0, 0.07, 0, 4.0, 0.012, 4.0, 'trim', { n: 16 }), cyl(0, 0.08, 0, 3.0, 0.012, 3.0, 'secondary', { n: 14 }),
  cyl(0, 0.09, 0, 1.2, 0.012, 1.2, 'accent', { n: 12, e: 0.8 }),
  // four gates at the compass points
  ring(4, 2.36, (x, z, a) => [
    box(x, 0.07, z, 1.3, 0.14, 0.5, 'trim', { r: [0, a, 0] }),
    ...[-0.5, 0.5].map(k => cyl(x + k * Math.cos(a * Math.PI / 180), 0.07, z - k * Math.sin(a * Math.PI / 180), 0.2, 1.5, 0.2, 'primary', { n: 6, taper: 0.3 })),
    box(x, 1.5, z, 1.36, 0.16, 0.26, 'roof', { r: [0, a, 0] }),
    sphere(x, 1.62, z, 0.26, 0.26, 0.26, 'light', { n: 6, e: 1 }),
  ]),
  // the planet
  grp(1, [0, 3.0, 0], { anim: 'spin', sp: 10 },
    sphere(0, 2.1, 0, 1.8, 1.8, 1.8, 'water', { n: 12, e: 0.25 }),
    sphere(0.45, 2.75, 0.5, 0.9, 0.5, 0.7, 'leaf', { n: 6, r: [30, 40, -25] }),
    sphere(-0.62, 3.0, -0.2, 0.7, 0.4, 0.8, 'leaf', { n: 6, r: [-10, 0, 40] }),
    sphere(0.1, 2.16, -0.66, 0.8, 0.5, 0.6, 'sand', { n: 6, r: [-50, 0, 0] }),
    sphere(0, 3.72, 0, 0.6, 0.22, 0.6, 'white', { n: 6 })),
  torus(0, 2.95, 0, 3.0, 0.1, 3.0, 'accent', { n: 16, e: 0.9, r: [16, 0, 8], anim: 'spin', sp: -18, pv: [0, 3.0, 0] }),
  grp(2, [0, 3.0, 0], { anim: 'spin', sp: 34 }, sphere(1.7, 3.3, 0, 0.3, 0.3, 0.3, 'white', { n: 6, e: 0.5 })),
  // fountain jets between the gates
  ring(4, 2.45, (x, z) => [cyl(x, 0.07, z, 0.5, 0.14, 0.5, 'trim', { n: 8 }), cone(x, 0.2, z, 0.22, 0.7, 0.22, 'water', { n: 5, e: 0.5, anim: 'pulse', sp: 0.9, amp: 0.2 })], 45),
  lvl(2, ring(4, 2.62, (x, z) => sphere(x, 0.03, z, 0.18, 0.18, 0.18, 'light', { n: 4, e: 1 }), 22.5)),
  lvl(3, torus(0, 2.95, 0, 3.7, 0.06, 3.7, 'pink', { n: 16, e: 1, r: [-20, 0, -12], anim: 'spin', sp: 26, pv: [0, 3.0, 0] })),
);

// =============================================================================================== MORE TO BUILD
// A second wave across every category: a cheap early pick, a solid middle option and a prestige piece that
// costs far more than anything before it, so there is always something to save up for.
const GOLD = '#EDBE4F', GOLD2 = '#D49F33', MARBLE = '#F4F1EA', ROCK = '#9C9690', ROCK2 = '#8A847E', MUD = '#7A5236';

// ------------------------------------------------------------------------------------------- more food
B('juice_bar', 'Squeeze the Day', 'food', 'local_drink', 'Fresh juice served from inside a giant orange. Nobody has asked where the rest of the orange went.',
  { cost: 1200, upkeep: 30, unlock: 3, shape: 'circle', w: 1.9, capacity: 8, visit: 12, price: 11, need: 'food', satisfy: 50, activity: 'eat', staff: 1, appeal: 0.5 },
  cyl(0, 0, 0, 1.84, 0.08, 1.84, 'wood', { n: 12 }),
  sphere(0, 0.08, -0.14, 1.3, 1.16, 1.3, '#FF9F43', { n: 12 }),
  box(0, 0.4, 0.46, 0.6, 0.36, 0.12, 'dark'), box(0, 0.36, 0.62, 0.82, 0.07, 0.3, 'primary'),
  box(0, 0.8, 0.6, 0.9, 0.05, 0.42, 'roof', { r: [18, 0, 0] }),
  cyl(-0.2, 0.43, 0.64, 0.1, 0.14, 0.1, 'yellow', { n: 6 }), cyl(0.18, 0.43, 0.66, 0.1, 0.14, 0.1, 'pink', { n: 6 }),
  // stalk, leaf and an heroic straw
  cyl(0, 1.2, -0.14, 0.06, 0.12, 0.06, '#6B8E3D', { n: 4 }), sphere(-0.2, 1.22, -0.1, 0.4, 0.08, 0.2, 'leaf', { n: 5, r: [0, 25, 16] }),
  cyl(0.34, 0.95, -0.3, 0.1, 0.95, 0.1, 'accent', { n: 6, r: [0, 0, -16] }),
  mirror(cyl(0.38, 0.08, 0.74, 0.16, 0.26, 0.16, 'accent', { n: 6 })),
  // lemon-slice sign
  cyl(-0.66, 0.08, 0.24, 0.05, 0.86, 0.05, 'metal', { n: 4 }),
  cyl(-0.66, 1.06, 0.21, 0.44, 0.05, 0.44, 'yellow', { n: 10, r: [90, 0, 0] }), cyl(-0.66, 1.06, 0.25, 0.34, 0.02, 0.34, '#FFF3B0', { n: 10, r: [90, 0, 0], e: 0.4 }),
  lvl(2, parasol(0.56, 0.08, 0.32, 'secondary', 0.6, 0.5), cyl(0.56, 0.08, 0.32, 0.26, 0.24, 0.26, 'white', { n: 6 })),
  lvl(3, ring(6, 0.82, (x, z) => sphere(x, 0.08, z, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }), 150, 300)),
);

B('pizzeria', 'Slice of Life', 'food', 'local_pizza', 'Stone-baked pizza on a sunny terrace. Pineapple available on request, judgement available free.',
  { cost: 4300, upkeep: 110, unlock: 6, w: 2.8, d: 2.4, capacity: 16, visit: 18, price: 20, need: 'food', satisfy: 75, activity: 'eat', staff: 2, appeal: 1 },
  box(0, 0, 0, 2.74, 0.1, 2.34, 'stone'),
  box(-0.3, 0.1, -0.5, 2.0, 0.92, 1.24, 'primary'),
  roof(-0.3, 1.02, -0.5, 1.38, 0.56, 2.16, 'roof', { r: [0, 90, 0] }),
  door(-0.3, 0.1, 0.12, 0.32, 0.44), box(-0.3, 0.64, 0.24, 0.9, 0.05, 0.28, 'accent', { r: [16, 0, 0] }),
  win(-0.95, 0.4, 0.12, 0.3, 0.3), win(0.35, 0.4, 0.12, 0.3, 0.3),
  // wood-fired oven and chimney
  dome(0.92, 0.1, -0.56, 0.86, 0.74, 0.86, 'stone', { n: 10 }), box(0.92, 0.12, -0.14, 0.32, 0.24, 0.06, 'orange', { e: 1 }),
  cyl(0.92, 0.7, -0.66, 0.2, 0.62, 0.2, 'stone', { n: 6 }), puff(0.92, 1.38, -0.66, 0.2, 2, 0.3), puff(0.98, 1.68, -0.7, 0.14, 3, 0.35),
  // the sign: one enormous pepperoni
  cyl(-0.3, 1.32, -0.5, 0.05, 0.36, 0.05, 'metal', { n: 4 }),
  cyl(-0.3, 1.84, -0.5, 0.74, 0.06, 0.74, '#E2A24E', { n: 10, r: [90, 0, 0] }), cyl(-0.3, 1.84, -0.45, 0.6, 0.03, 0.6, '#FFD45C', { n: 10, r: [90, 0, 0] }),
  [[-0.14, 0.1], [0.13, 0.06], [-0.02, -0.16]].map(([x, y]) => cyl(-0.3 + x, 1.84 + y, -0.43, 0.14, 0.02, 0.14, '#C0392B', { n: 6, r: [90, 0, 0] })),
  // terrace
  [[0.55, 0.78], [-0.95, 0.8]].map(([x, z]) => [cyl(x, 0.1, z, 0.4, 0.26, 0.4, 'white', { n: 8 }), parasol(x, 0.1, z, 'secondary', 0.66, 0.74),
    box(x - 0.32, 0.1, z, 0.14, 0.16, 0.14, 'wood'), box(x + 0.32, 0.1, z, 0.14, 0.16, 0.14, 'wood')]),
  lvl(2, cyl(1.18, 0.1, 0.78, 0.04, 0.8, 0.04, 'dark', { n: 4 }), [0.3, 0.6, 0.9].map(x => sphere(x, 0.82, 0.3, 0.08, 0.08, 0.08, 'light', { n: 4, e: 1 }))),
  lvl(3, torus(-0.3, 1.84, -0.47, 0.86, 0.05, 0.86, 'light', { n: 12, e: 1, r: [90, 0, 0] })),
);

B('sushi_orbit', 'Orbital Sushi', 'food', 'rice_bowl', 'The plates go round the chef the way moons go round a planet. Grab one before it reaches escape velocity.',
  { cost: 12500, upkeep: 310, unlock: 10, shape: 'circle', w: 3.2, capacity: 24, visit: 20, price: 38, need: 'food', satisfy: 90, activity: 'eat', staff: 2, appeal: 2 },
  cyl(0, 0, 0, 3.1, 0.12, 3.1, 'wood', { n: 16 }),
  cyl(0, 0.12, 0, 2.7, 0.02, 2.7, 'trim', { n: 16 }),
  // conveyor counter with the chef in the middle
  cyl(0, 0.12, 0, 2.0, 0.32, 2.0, 'secondary', { n: 16 }), cyl(0, 0.44, 0, 2.1, 0.04, 2.1, 'wood', { n: 16 }),
  torus(0, 0.48, 0, 1.8, 0.05, 1.8, 'dark', { n: 16 }),
  grp(1, [0, 0.48, 0], { anim: 'spin', sp: 18 },
    ring(10, 0.9, (x, z, a, i) => cyl(x, 0.49, z, 0.18, 0.04, 0.18, ['red', 'yellow', 'teal', 'white', 'pink'][i % 5], { n: 6 }))),
  cyl(0, 0.48, 0, 1.1, 0.12, 1.1, 'trim', { n: 10 }),
  cyl(0, 0.6, 0, 0.18, 0.3, 0.18, 'white', { n: 6 }), sphere(0, 0.88, 0, 0.16, 0.16, 0.16, '#F2C9A0', { n: 6 }), cyl(0, 1.02, 0, 0.16, 0.16, 0.16, 'white', { n: 6 }),
  // pillars and a two-tier roof
  ring(6, 1.4, (x, z) => cyl(x, 0.12, z, 0.12, 1.34, 0.12, '#C8423A', { n: 5 }), 30),
  torus(0, 1.42, 0, 2.86, 0.1, 2.86, 'wood', { n: 16 }),
  cone(0, 1.46, 0, 3.14, 0.44, 3.14, 'roof', { n: 8 }), cyl(0, 1.8, 0, 0.9, 0.3, 0.9, 'primary', { n: 8 }),
  cone(0, 2.1, 0, 1.6, 0.4, 1.6, 'roof', { n: 8 }), sphere(0, 2.44, 0, 0.18, 0.18, 0.18, GOLD, { n: 6 }),
  ring(4, 1.4, (x, z) => sphere(x, 1.02, z, 0.2, 0.26, 0.2, 'red', { n: 6, e: 0.9 }), 0),
  lvl(2, ring(8, 1.46, (x, z) => sphere(x, 1.3, z, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }), 22.5)),
  lvl(3, box(0, 2.62, 0, 0.5, 0.18, 0.28, 'white'), box(0, 2.8, 0, 0.56, 0.1, 0.32, '#FF8A5B'), box(0, 2.62, 0, 0.1, 0.3, 0.34, 'black')),
);

B('golden_banquet', 'The Gilded Galaxy', 'food', 'restaurant_menu', 'Twelve courses under a dome of real gold. The soup alone has a waiting list and its own publicist.',
  { cost: 68000, upkeep: 1500, unlock: 17, w: 4.4, d: 3.6, capacity: 60, visit: 26, price: 120, need: 'food', satisfy: 100, activity: 'eat', staff: 5, appeal: 5 },
  box(0, 0, 0, 4.3, 0.16, 3.5, 'stone'),
  box(0, 0.16, -0.4, 3.3, 1.3, 2.1, 'primary'),
  box(0, 1.46, -0.4, 3.44, 0.1, 2.24, 'trim'),
  // portico
  [-1.35, -0.45, 0.45, 1.35].map(x => [cyl(x, 0.16, 1.0, 0.22, 1.24, 0.22, 'trim', { n: 6 }), box(x, 1.32, 1.0, 0.3, 0.08, 0.3, GOLD2)]),
  box(0, 1.4, 0.8, 3.44, 0.16, 0.66, 'trim'), roof(0, 1.56, 0.8, 3.44, 0.46, 0.62, 'roof'),
  box(0, 0.16, 1.48, 2.2, 0.06, 0.5, 'stone'), box(0, 0.22, 1.2, 0.6, 0.02, 1.1, 'red'),
  door(0, 0.16, 0.66, 0.5, 0.74, GOLD),
  [-0.9, 0.9].map(x => win(x, 0.42, 0.66, 0.96, 0.66)),
  // the dome
  cyl(0, 1.56, -0.5, 1.7, 0.42, 1.7, 'primary', { n: 12 }),
  dome(0, 1.98, -0.5, 1.96, 1.1, 1.96, GOLD, { n: 12 }),
  cyl(0, 3.02, -0.5, 0.34, 0.32, 0.34, 'glass', { n: 8, e: 1 }), cone(0, 3.34, -0.5, 0.42, 0.5, 0.42, GOLD2, { n: 8 }),
  sphere(0, 3.8, -0.5, 0.22, 0.22, 0.22, 'light', { n: 6, e: 1 }),
  // corner towers
  mirror(cyl(1.84, 0.16, -1.0, 0.62, 1.72, 0.62, 'primary', { n: 8 }), cyl(1.84, 1.88, -1.0, 0.7, 0.08, 0.7, 'trim', { n: 8 }),
    dome(1.84, 1.96, -1.0, 0.66, 0.64, 0.66, GOLD, { n: 8 }), winX(1.53, 0.9, -1.0, 0.18, 0.34)),
  mirror(lamp(1.65, 0.16, 1.5, 0.8)),
  lvl(2, mirror(cyl(1.75, 0.16, 0.45, 0.34, 0.26, 0.34, 'trim', { n: 6 }), bush(1.75, 0.46, 0.45, 0.4, 'leafdark'))),
  lvl(3, torus(0, 3.5, -0.5, 1.0, 0.06, 1.0, 'light', { n: 12, e: 1, r: [12, 0, 0], anim: 'spin', sp: 24, pv: [0, 3.5, -0.5] }),
    mirror(box(0.34, 0.22, 1.2, 0.04, 0.03, 1.1, 'light', { e: 1 }))),
);

// ------------------------------------------------------------------------------------------- more places to stay
B('glamp_site', 'Glamp Camp', 'stay', 'festival', 'Camping, but with proper beds, fairy lights and somebody else to put the tent up.',
  { cost: 1500, upkeep: 36, unlock: 3, w: 2.4, d: 2.2, capacity: 10, price: 48, need: 'rest', satisfy: 100, activity: 'sleep', staff: 1, appeal: 0.5 },
  // three bell tents on wooden pads
  [[-0.6, -0.42, 0.94, 25], [0.62, -0.42, 0.94, -25], [-0.62, 0.62, 0.76, 60]].map(([x, z, s, a]) => [
    cyl(x, 0, z, s + 0.08, 0.08, s + 0.08, 'wood', { n: 8 }),
    cyl(x, 0.08, z, s, 0.3, s, 'primary', { n: 8 }),
    cone(x, 0.38, z, s + 0.06, 0.62 * s, s + 0.06, 'roof', { n: 8 }),
    cyl(x, 0.36 + 0.62 * s, z, 0.03, 0.14, 0.03, 'wood', { n: 4 }),
    box(x + Math.sin(a * Math.PI / 180) * s * 0.48, 0.08, z + Math.cos(a * Math.PI / 180) * s * 0.48, 0.24, 0.3, 0.04, 'accent', { r: [0, a, 0] }),
  ]),
  // campfire, logs and fairy lights
  torus(0.5, 0.02, 0.6, 0.46, 0.08, 0.46, ROCK, { n: 8 }),
  cone(0.5, 0.04, 0.6, 0.22, 0.3, 0.22, 'orange', { n: 5, e: 1, anim: 'pulse', sp: 2, amp: 0.2 }), cone(0.5, 0.05, 0.6, 0.11, 0.18, 0.11, 'yellow', { n: 4, e: 1 }),
  box(0.5, 0, 0.98, 0.5, 0.1, 0.12, '#8A5A3C'), box(0.9, 0, 0.5, 0.12, 0.1, 0.46, '#8A5A3C'),
  cyl(1.08, 0, 1.0, 0.04, 0.8, 0.04, 'wood', { n: 4 }), cyl(-1.08, 0, 0.12, 0.04, 0.8, 0.04, 'wood', { n: 4 }),
  [-0.7, -0.25, 0.2, 0.65].map((x, i) => sphere(x, 0.68 - (i === 1 || i === 2 ? 0.05 : 0), 0.12 + (x + 1.08) * 0.4, 0.08, 0.08, 0.08, ['yellow', 'pink', 'light', 'teal'][i], { n: 4, e: 1 })),
  lvl(2, cyl(0.98, 0, -1.0, 0.04, 0.6, 0.04, 'wood', { n: 4 }), sphere(0.98, 0.58, -1.0, 0.14, 0.18, 0.14, 'light', { n: 5, e: 1 }),
    box(0.06, 0, 0.98, 0.36, 0.08, 0.12, '#8A5A3C')),
  lvl(3, cyl(-0.1, 0, 0.2, 0.5, 0.3, 0.5, 'wood', { n: 8 }), cyl(-0.1, 0.24, 0.2, 0.42, 0.06, 0.42, 'water', { n: 8, e: 0.4 }), puff(-0.1, 0.36, 0.2, 0.16, 1, 0.3, 0.05)),
);

B('treetop_suites', 'Treetop Suites', 'stay', 'forest', 'Cabins in the branches of one enormous tree. Room service arrives by basket on a rope.',
  { cost: 10500, upkeep: 260, unlock: 8, w: 3.2, d: 3.0, capacity: 18, price: 170, need: 'rest', satisfy: 100, activity: 'sleep', staff: 2, appeal: 2 },
  cyl(0, 0, 0, 2.9, 0.06, 2.9, 'stone', { n: 12 }),
  // the tree
  cyl(0, 0.06, -0.3, 0.78, 3.0, 0.78, '#8A5A3C', { n: 8, taper: 0.4 }),
  ring(3, 0.4, (x, z, a) => cone(x, 0.06, z - 0.3, 0.36, 0.5, 0.36, '#7A4E34', { n: 5, r: [-24, a, 0] }), 40),
  sphere(0, 2.5, -0.3, 2.5, 1.3, 2.3, 'leaf', { n: 9, sway: 0.15 }),
  sphere(0.6, 3.3, -0.2, 1.4, 0.9, 1.3, 'leafdark', { n: 7, sway: 0.25 }), sphere(-0.62, 3.14, -0.55, 1.3, 0.8, 1.2, 'leaf', { n: 7, sway: 0.25 }),
  // cabin one, low and to the left
  [[-0.5, 0.06, 0.45], [-1.4, 0.06, 0.45], [-1.4, 0.06, -0.25]].map(([x, y, z]) => cyl(x, y, z, 0.07, 1.0, 0.07, 'wood', { n: 4 })),
  box(-0.95, 1.04, 0.1, 1.1, 0.08, 0.9, 'wood'),
  box(-0.98, 1.12, 0.04, 0.72, 0.56, 0.62, 'primary'), roof(-0.98, 1.68, 0.04, 0.88, 0.36, 0.78, 'roof'),
  win(-0.98, 1.3, 0.35, 0.22, 0.22), door(-0.7, 1.12, 0.35, 0.18, 0.34),
  box(-0.95, 0.06, 0.82, 0.3, 1.06, 0.04, 'wood', { r: [-14, 0, 0] }),
  // cabin two, higher and to the right, joined by a rope bridge
  box(1.0, 1.66, -0.2, 1.1, 0.08, 0.92, 'wood'), [[0.55, 0.3], [1.45, 0.3], [1.45, -0.6]].map(([x, z]) => cyl(x, 0.06, z, 0.07, 1.6, 0.07, 'wood', { n: 4 })),
  box(1.02, 1.74, -0.24, 0.74, 0.58, 0.64, 'primary'), roof(1.02, 2.32, -0.24, 0.9, 0.38, 0.8, 'roof'),
  win(1.02, 1.94, 0.08, 0.22, 0.22), winX(1.39, 1.94, -0.24, 0.22, 0.22),
  beam('box', [-0.4, 1.12, 0.1], [0.45, 1.7, -0.05], 0.26, 0.04, 'wood'),
  sphere(-0.36, 0.86, 0.64, 0.14, 0.18, 0.14, 'light', { n: 5, e: 1 }), sphere(0.5, 1.4, 0.3, 0.14, 0.18, 0.14, 'light', { n: 5, e: 1 }),
  lvl(2, beam('cyl', [1.4, 2.1, 0.2], [1.3, 0.3, 1.36], 0.025, 0.025, 'dark', { n: 3 }), cyl(1.3, 0.06, 1.36, 0.06, 0.3, 0.06, 'wood', { n: 4 })),
  lvl(3, torus(0, 2.9, -0.3, 2.6, 0.05, 2.4, 'light', { n: 14, e: 1 })),
);

B('bubble_suites', 'Bubble Suites', 'stay', 'nights_stay', 'Sleep under a glass bubble and count shooting stars. Blackout blinds sold separately, and in bulk.',
  { cost: 21000, upkeep: 520, unlock: 11, w: 3.6, d: 3.0, capacity: 28, price: 280, need: 'rest', satisfy: 100, activity: 'sleep', staff: 3, appeal: 3 },
  box(0, 0, 0, 3.5, 0.05, 2.9, 'trim'),
  box(0, 0.05, 0.05, 0.56, 0.04, 2.8, 'wood'), box(0, 0.05, 0.05, 3.3, 0.04, 0.5, 'wood'),
  [[-1.05, -0.65], [1.05, -0.65], [-1.05, 0.72], [1.05, 0.72]].map(([x, z], i) => {
    const fx = -Math.sign(x) * 0.5; // each door faces the boardwalk
    return [
      cyl(x, 0.05, z, 1.22, 0.1, 1.22, 'secondary', { n: 10 }),
      dome(x, 0.15, z, 1.06, 0.7, 1.06, 'glass', { n: 10, e: 0.45 }),
      torus(x, 0.15, z, 1.1, 0.06, 1.1, 'primary', { n: 10 }),
      box(x + fx, 0.15, z, 0.1, 0.4, 0.3, 'primary'),
      sphere(x + fx * 1.12, 0.05, z + (i < 2 ? 0.42 : -0.42), 0.1, 0.12, 0.1, 'light', { n: 4, e: 1 }),
    ];
  }),
  // reception pod and a stargazing telescope on the crossing
  cyl(0, 0.09, -1.0, 0.7, 0.46, 0.7, 'primary', { n: 8 }), dome(0, 0.55, -1.0, 0.8, 0.3, 0.8, 'roof', { n: 8 }),
  box(0, 0.09, -0.65, 0.26, 0.34, 0.04, 'glass', { e: 0.8 }),
  [-0.1, 0.1].map(x => beam('cyl', [x, 0.09, 0.14], [0, 0.36, 0.06], 0.025, 0.025, 'dark', { n: 3 })),
  beam('cyl', [0, 0.36, -0.04], [0.06, 0.6, 0.22], 0.08, 0.08, 'accent', { n: 6 }),
  lvl(2, [-1.6, 1.6].map(x => lamp(x, 0.05, 0.05, 0.5))),
  lvl(3, grp(1, [0, 1.8, 0], { anim: 'spin', sp: 10 }, torus(0, 1.8, 0, 1.8, 0.05, 1.8, 'light', { n: 14, e: 1, r: [10, 0, 0] }),
    sphere(0.9, 1.84, 0, 0.12, 0.12, 0.12, 'yellow', { n: 4, e: 1 }))),
);

{
  // The top of the hotel ladder: a palace with a forecourt fountain, golden onion dome and four flagged towers.
  const tower = (x, z, h, d, flag) => [cyl(x, 0.14, z, d, h, d, 'primary', { n: 8 }), cone(x, 0.14 + h, z, d + 0.14, d * 1.5, d + 0.14, 'roof', { n: 8 }),
    flag ? box(x + 0.15, 0.06 + h + d * 1.5, z, 0.26, 0.16, 0.02, 'accent', { anim: 'sway', sp: 0.7, amp: 0.05 }) : []];
  B('celestial_palace', 'The Celestial Palace', 'stay', 'castle', 'A palace of a hotel with golden domes, a butler per guest and a bath you could sail across.',
    { cost: 150000, upkeep: 3200, unlock: 18, w: 5.2, d: 4.4, capacity: 100, price: 650, need: 'rest', satisfy: 100, activity: 'sleep', staff: 8, appeal: 8 },
    box(0, 0, 0, 5.1, 0.14, 4.3, 'stone'),
    // keep and wings
    box(0, 0.14, -0.7, 2.0, 2.3, 1.6, 'primary'), box(0, 2.44, -0.7, 2.1, 0.1, 1.7, 'trim'),
    mirror(box(1.7, 0.14, -0.6, 1.4, 1.5, 1.3, 'primary'), roof(1.7, 1.64, -0.6, 1.4, 0.6, 1.5, 'roof', { r: [0, 90, 0] })),
    win(-0.58, 0.55, 0.11, 0.3, 0.5), win(0.58, 0.55, 0.11, 0.3, 0.5),
    [-0.58, 0, 0.58].map(x => win(x, 1.55, 0.11, 0.3, 0.5)),
    mirror(win(1.7, 0.42, 0.06, 0.7, 0.36), win(1.7, 1.0, 0.06, 0.7, 0.36)),
    // central tower and onion dome
    cyl(0, 2.54, -0.7, 1.16, 1.0, 1.16, 'primary', { n: 10 }),
    sphere(0, 3.5, -0.7, 1.34, 1.2, 1.34, GOLD, { n: 10 }), cone(0, 4.54, -0.7, 0.42, 0.9, 0.42, GOLD2, { n: 8 }),
    sphere(0, 5.38, -0.7, 0.2, 0.2, 0.2, 'light', { n: 6, e: 1 }),
    // corner towers
    tower(-2.2, -1.75, 2.0, 0.66, true), tower(2.2, -1.75, 2.0, 0.66, true), tower(-2.2, 0.35, 1.6, 0.6), tower(2.2, 0.35, 1.6, 0.6),
    // grand entrance with balcony
    box(0, 0.14, 0.14, 0.96, 1.16, 0.12, 'trim'), door(0, 0.14, 0.2, 0.5, 0.86, GOLD),
    box(0, 1.34, 0.32, 1.24, 0.07, 0.42, GOLD2),
    // forecourt fountain and lamps
    cyl(0, 0.14, 1.45, 1.1, 0.18, 1.1, 'trim', { n: 10 }), cyl(0, 0.2, 1.45, 0.92, 0.14, 0.92, 'water', { n: 10, e: 0.4 }),
    cone(0, 0.3, 1.45, 0.3, 0.7, 0.3, 'water', { n: 5, e: 0.5, anim: 'pulse', sp: 0.8, amp: 0.15 }),
    mirror(lamp(1.0, 0.14, 1.85, 0.8)),
    lvl(2, mirror(box(0.62, 1.66, 0.12, 0.26, 0.6, 0.02, 'accent'))),
    lvl(3, torus(0, 4.2, -0.7, 1.6, 0.06, 1.6, 'light', { n: 14, e: 1, r: [10, 0, 0], anim: 'spin', sp: 20, pv: [0, 4.2, -0.7] }),
      torus(0, 0.36, 1.45, 1.2, 0.05, 1.2, 'light', { n: 10, e: 1 })),
  );
}

// ------------------------------------------------------------------------------------------- more pools
// Swimmers are drawn at the base + 0.13 (CrowdRenderer.PoolWater), so every swimming area keeps its surface near 0.14.
B('splash_zone', 'Splash Zone', 'pool', 'water_drop', 'Fountains, sprinklers and a giant bucket that empties itself on whoever looks least prepared.',
  { cost: 2000, upkeep: 50, unlock: 3, shape: 'circle', w: 2.8, capacity: 16, visit: 16, price: 8, need: 'relax', satisfy: 50, activity: 'swim', show: true, outdoor: true, staff: 1, appeal: 1, stand: [0.55, 1.15] },
  cyl(0, 0, 0, 2.74, 0.08, 2.74, 'trim', { n: 16 }),
  cyl(0, 0.03, 0, 2.44, 0.1, 2.44, 'water', { n: 16, e: 0.3 }),
  torus(0, 0.12, 0, 1.7, 0.03, 1.7, 'accent', { n: 16 }),
  // play tower with the bucket on top
  [[-0.24, -0.24], [0.24, -0.24], [-0.24, 0.24], [0.24, 0.24]].map(([x, z]) => cyl(x, 0.08, z, 0.08, 1.0, 0.08, 'secondary', { n: 5 })),
  box(0, 0.62, 0, 0.62, 0.06, 0.62, 'primary'), pyr(0, 1.08, 0, 0.74, 0.32, 0.74, 'roof'),
  mirror(cyl(0.26, 1.08, 0, 0.05, 0.76, 0.05, 'metal', { n: 4 })), box(0, 1.82, 0, 0.6, 0.05, 0.05, 'metal'),
  cyl(0, 1.8, 0, 0.38, 0.32, 0.38, 'accent', { n: 8, taper: 0.25, r: [180, 0, 0], anim: 'swing', ax: [1, 0, 0], sp: 0.18, amp: 40, pv: [0, 1.82, 0] }),
  beam('box', [0, 0.64, -0.32], [0, 0.12, -1.0], 0.3, 0.04, 'accent'),
  // jets and a mushroom sprinkler
  ring(6, 0.95, (x, z, a, i) => cone(x, 0.1, z, 0.12, 0.34 + (i % 2) * 0.16, 0.12, 'water', { n: 5, e: 0.5, anim: 'pulse', sp: 0.7 + i * 0.12, amp: 0.3 }), 30),
  cyl(0.62, 0.08, -0.62, 0.07, 0.5, 0.07, 'white', { n: 5 }), dome(0.62, 0.56, -0.62, 0.5, 0.22, 0.5, 'pink', { n: 8 }),
  lvl(2, parasol(-0.8, 0.08, 0.65, 'roof', 0.62, 0.55)),
  lvl(3, ring(8, 1.28, (x, z) => sphere(x, 0.06, z, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }), 22.5)),
);

B('slide_mountain', 'Slide Mountain', 'pool', 'pool', 'A rocky peak with three water slides down it: straight, twisty and enclosed. Screaming is optional but universal.',
  { cost: 28000, upkeep: 700, unlock: 12, w: 4.4, d: 3.6, capacity: 44, visit: 20, price: 34, need: 'relax', satisfy: 90, activity: 'swim', show: true, outdoor: true, staff: 3, appeal: 3, stand: [0, 0.85, 1.55, 0.55] },
  box(0, 0, 0, 4.3, 0.09, 3.5, 'trim'),
  box(0, 0.03, 0.85, 3.8, 0.1, 1.6, 'primary'), box(0, 0.06, 0.85, 3.56, 0.08, 1.36, 'water', { e: 0.35 }),
  // the mountain
  cyl(-0.5, 0.09, -0.95, 2.6, 1.7, 1.5, ROCK, { n: 7, taper: 0.5, r: [0, 15, 0] }), cyl(0.75, 0.09, -0.9, 2.0, 1.1, 1.4, ROCK2, { n: 7, taper: 0.5 }),
  sphere(-1.2, 0.5, -1.15, 0.7, 0.4, 0.5, 'leafdark', { n: 6, sway: 0.2 }), sphere(1.2, 1.0, -0.95, 0.5, 0.3, 0.44, 'leaf', { n: 6, sway: 0.2 }),
  // summit platform under a big umbrella
  box(-0.5, 1.79, -0.95, 0.9, 0.08, 0.7, 'wood'), cyl(-0.5, 1.87, -1.15, 0.06, 0.7, 0.06, 'wood', { n: 4 }),
  cone(-0.5, 2.46, -1.15, 1.1, 0.34, 1.1, 'roof', { n: 8 }),
  // straight chute, twister and tube
  beam('box', [-0.85, 1.82, -0.62], [-1.45, 0.16, 0.6], 0.34, 0.06, 'accent'),
  beam('box', [-0.1, 1.82, -0.8], [1.0, 1.42, -0.62], 0.3, 0.06, 'roof'),
  torus(1.35, 1.2, -0.62, 1.0, 0.12, 1.0, 'roof', { n: 12, r: [14, 0, 8] }), torus(1.35, 0.66, -0.62, 1.0, 0.12, 1.0, 'roof', { n: 12, r: [-14, 0, -8] }),
  beam('box', [1.62, 0.58, -0.3], [1.3, 0.16, 0.42], 0.3, 0.06, 'roof'),
  beam('cyl', [-0.2, 1.84, -0.62], [0.4, 1.06, 0.0], 0.32, 0.32, 'secondary', { n: 8 }), sphere(0.4, 0.9, 0.0, 0.34, 0.34, 0.34, 'secondary', { n: 8 }),
  beam('cyl', [0.4, 1.06, 0.0], [0.2, 0.16, 0.5], 0.32, 0.32, 'secondary', { n: 8 }),
  palm(-1.82, 0.09, -1.42, 0.9, 0.9),
  torus(-0.6, 0.12, 0.9, 0.42, 0.11, 0.42, 'accent', { n: 10, anim: 'bob', sp: 0.5, amp: 0.02 }),
  sphere(0.9, 0.1, 1.15, 0.26, 0.26, 0.26, 'pink', { n: 6, anim: 'bob', sp: 0.55, amp: 0.03 }),
  lvl(2, box(1.86, 0.09, 1.25, 0.05, 0.7, 0.05, 'wood'), box(1.86, 0.79, 1.25, 0.34, 0.06, 0.3, 'white'), cone(1.86, 1.2, 1.25, 0.5, 0.18, 0.5, 'accent', { n: 6 }),
    cyl(1.86, 0.85, 1.25, 0.03, 0.36, 0.03, 'wood', { n: 4 })),
  lvl(3, torus(1.35, 0.93, -0.62, 1.2, 0.04, 1.2, 'light', { n: 12, e: 1 }), sphere(-0.5, 2.8, -1.15, 0.14, 0.14, 0.14, 'red', { n: 5, e: 1, anim: 'pulse', sp: 1, amp: 0.3 })),
);

B('infinity_pool', 'Horizon Pool', 'pool', 'pool', 'A glass-edged pool with a swim-up bar and private cabanas. The water appears to go on forever. It does not; we measured.',
  { cost: 56000, upkeep: 1300, unlock: 15, w: 4.8, d: 3.6, capacity: 50, visit: 22, price: 48, need: 'relax', satisfy: 100, activity: 'swim', show: true, outdoor: true, staff: 4, appeal: 5, stand: [-0.7, 0.6, 1.0, 0.7] },
  box(0, 0, 0, 4.7, 0.09, 3.5, 'stone'),
  box(0, 0.09, -1.22, 4.7, 0.3, 1.06, 'stone'), box(0, 0.09, -0.62, 3.0, 0.15, 0.16, 'trim'),
  box(0, 0.03, 0.6, 4.0, 0.1, 2.2, 'trim'), box(0, 0.06, 0.62, 3.8, 0.08, 2.06, 'water', { e: 0.35 }),
  box(0, 0.03, 1.69, 3.9, 0.16, 0.04, 'glass', { e: 0.6 }),
  // swim-up bar
  cyl(1.0, 0.06, 0.75, 0.76, 0.48, 0.76, 'wood', { n: 8 }), cyl(1.0, 0.54, 0.75, 0.88, 0.04, 0.88, 'trim', { n: 8 }),
  cyl(1.0, 0.58, 0.75, 0.05, 0.42, 0.05, 'wood', { n: 4 }), cone(1.0, 0.96, 0.75, 1.1, 0.36, 1.1, 'roof', { n: 8 }),
  ring(3, 0.58, (x, z) => cyl(1.0 + x, 0.06, 0.75 + z, 0.13, 0.3, 0.13, 'accent', { n: 6 }), -50, 100),
  // cabanas, loungers and palms on the terrace
  mirror([cyl(1.0, 0.39, -0.9, 0.06, 0.72, 0.06, 'wood', { n: 4 }), cyl(1.8, 0.39, -0.9, 0.06, 0.72, 0.06, 'wood', { n: 4 }),
    box(1.4, 0.39, -1.6, 0.9, 0.7, 0.05, 'white'), box(1.4, 0.39, -1.25, 0.74, 0.14, 0.52, 'white'),
    roof(1.4, 1.1, -1.25, 1.0, 0.3, 0.86, 'secondary')]),
  lounger(-0.3, 0.39, -1.2, 'white', 0), lounger(0.3, 0.39, -1.2, 'white', 0), parasol(0, 0.39, -1.5, 'roof', 0.62, 0.6),
  mirror(palm(2.1, 0.39, -1.45, 0.85, 0.9)),
  lvl(2, mirror(lamp(2.22, 0.09, 0.4, 0.6))),
  lvl(3, grp(1, [-1.0, 0.14, 1.0], { anim: 'bob', sp: 0.4, amp: 0.02 }, torus(-1.0, 0.13, 1.0, 0.5, 0.12, 0.5, 'pink', { n: 10 }),
    cyl(-1.0, 0.18, 0.82, 0.06, 0.34, 0.06, 'pink', { n: 5, r: [-14, 0, 0] }), sphere(-1.0, 0.48, 0.74, 0.14, 0.14, 0.16, 'pink', { n: 6 }))),
);

// ------------------------------------------------------------------------------------------- more spas
B('mud_baths', 'Mud, Glorious Mud', 'spa', 'hot_tub', 'Warm volcanic mud, said to do wonders for the skin. Mostly it does wonders for the laundry bill.',
  { cost: 3200, upkeep: 80, unlock: 5, shape: 'circle', w: 2.8, capacity: 12, visit: 22, price: 18, need: 'relax', satisfy: 70, activity: 'relax', show: true, outdoor: true, staff: 1, appeal: 1, stand: [0, 0.3, 0.7, 0.42] },
  cyl(0, 0, 0, 2.74, 0.06, 2.74, 'wood', { n: 16 }),
  cyl(0, 0.04, 0.3, 2.1, 0.07, 1.5, 'stone', { n: 12 }), cyl(0, 0.04, 0.3, 1.88, 0.09, 1.3, MUD, { n: 12 }),
  [[-0.4, 0.5, 0.5], [0.35, 0.1, 0.7], [0.55, 0.7, 0.6]].map(([x, z, sp]) => sphere(x, 0.1, z, 0.12, 0.08, 0.12, '#946A48', { n: 5, anim: 'bob', sp, amp: 0.02 })),
  puff(-0.2, 0.3, 0.2, 0.2, 1, 0.25, 0.08), puff(0.4, 0.36, 0.55, 0.16, 2, 0.3, 0.08),
  // cold plunge, bath house, towels and the cucumber
  cyl(-0.92, 0.04, -0.55, 0.62, 0.2, 0.62, 'wood', { n: 8 }), cyl(-0.92, 0.18, -0.55, 0.52, 0.07, 0.52, 'water', { n: 8, e: 0.35 }),
  box(0.25, 0.06, -0.85, 0.9, 0.6, 0.5, 'wood'), roof(0.25, 0.66, -0.85, 0.62, 0.3, 1.0, 'roof', { r: [0, 90, 0] }),
  door(0.25, 0.06, -0.6, 0.24, 0.4),
  cyl(0.98, 0.06, -0.2, 0.04, 0.42, 0.04, 'wood', { n: 4 }), cyl(0.98, 0.06, -0.62, 0.04, 0.42, 0.04, 'wood', { n: 4 }),
  box(0.98, 0.46, -0.41, 0.04, 0.04, 0.46, 'wood'), box(0.98, 0.24, -0.3, 0.06, 0.22, 0.16, 'white'), box(0.98, 0.22, -0.52, 0.06, 0.24, 0.16, 'accent'),
  cyl(-0.85, 0.06, 0.78, 0.04, 0.5, 0.04, 'wood', { n: 4 }),
  cyl(-0.85, 0.66, 0.76, 0.38, 0.05, 0.38, '#5DA04A', { n: 10, r: [90, 0, 0] }), cyl(-0.85, 0.66, 0.8, 0.3, 0.02, 0.3, '#D8F0B0', { n: 10, r: [90, 0, 0] }),
  lvl(2, mirror(cyl(0.3, 0.06, 1.1, 0.12, 0.2, 0.12, 'stone', { n: 6 })), puff(0, 0.32, 0.6, 0.14, 3, 0.35, 0.08)),
  lvl(3, lamp(0.95, 0.06, 0.55, 0.5), lamp(-1.05, 0.06, 0.05, 0.5)),
);

B('lotus_spa', 'Lotus Sanctuary', 'spa', 'spa', 'A spa in the shape of a giant lotus, floating on a warm pond. Guests leave so calm they forget which planet they are on.',
  { cost: 45000, upkeep: 1050, unlock: 14, shape: 'circle', w: 4.4, capacity: 40, visit: 26, price: 75, need: 'relax', satisfy: 100, activity: 'relax', staff: 4, appeal: 6 },
  cyl(0, 0, 0, 4.3, 0.1, 4.3, 'stone', { n: 18 }), cyl(0, 0.04, 0, 4.0, 0.08, 4.0, 'water', { n: 18, e: 0.35 }),
  [[-1.3, 0.9], [1.45, 0.55], [-1.1, -1.2], [1.2, -1.25]].map(([x, z]) => cyl(x, 0.12, z, 0.46, 0.02, 0.46, 'leaf', { n: 7 })),
  sphere(-1.25, 0.13, 0.95, 0.16, 0.14, 0.16, 'pink', { n: 5 }), sphere(1.2, 0.13, -1.2, 0.16, 0.14, 0.16, 'white', { n: 5 }),
  // the flower: two rings of petals around a glowing core and a golden seed pod
  cyl(0, 0.1, 0, 2.1, 0.3, 2.1, 'primary', { n: 12 }),
  ring(8, 0.95, (x, z, a) => sphere(x, 0.3, z, 0.78, 1.16, 0.2, 'pink', { n: 6, r: [40, a, 0] }), 22.5),
  ring(8, 0.6, (x, z, a) => sphere(x, 0.4, z, 0.6, 1.1, 0.16, '#FFD3E2', { n: 6, r: [18, a, 0] })),
  cyl(0, 0.4, 0, 1.2, 0.6, 1.2, 'glass', { n: 10, e: 0.8 }),
  dome(0, 1.0, 0, 1.3, 0.6, 1.3, 'accent', { n: 10 }), sphere(0, 1.5, 0, 0.22, 0.22, 0.22, 'light', { n: 6, e: 1 }),
  box(0, 0.1, 1.55, 0.5, 0.08, 1.2, 'wood'), mirror(lamp(0.42, 0.1, 1.95, 0.55)),
  lvl(2, sphere(1.4, 0.13, 0.6, 0.16, 0.14, 0.16, 'pink', { n: 5 }), sphere(-1.05, 0.13, -1.15, 0.16, 0.14, 0.16, 'yellow', { n: 5 }),
    ring(3, 1.75, (x, z) => sphere(x, 0.12, z, 0.14, 0.14, 0.14, 'light', { n: 4, e: 1 }), 120)),
  lvl(3, sphere(0, 2.0, 0, 0.36, 0.36, 0.36, 'light', { n: 7, e: 1, anim: 'bob', sp: 0.3, amp: 0.1 }), torus(0, 0.12, 0, 2.6, 0.05, 2.6, 'light', { n: 16, e: 1 })),
);

// ------------------------------------------------------------------------------------------- more shops
B('sweet_shop', 'Sugar Rush', 'shop', 'cake', 'Pick-and-mix by the kilo and a cupcake the size of a car on the roof. Dentists get a commission.',
  { cost: 2800, upkeep: 70, unlock: 4, w: 2.2, d: 2.0, capacity: 10, visit: 12, price: 16, need: 'shop', satisfy: 75, activity: 'shop', staff: 1, appeal: 0.5 },
  box(0, 0, 0, 2.14, 0.08, 1.94, 'stone'),
  box(0, 0.08, -0.3, 1.7, 1.0, 1.1, 'primary'), box(0, 1.08, -0.3, 1.82, 0.08, 1.22, 'roof'),
  win(-0.5, 0.28, 0.25, 0.46, 0.42), win(0.5, 0.28, 0.25, 0.46, 0.42), door(0, 0.08, 0.25, 0.3, 0.46, 'secondary'),
  [-0.68, -0.34, 0, 0.34, 0.68].map((x, i) => box(x, 0.84, 0.42, 0.34, 0.05, 0.4, i % 2 ? 'white' : 'roof', { r: [20, 0, 0] })),
  // the cupcake
  cyl(0, 1.5, -0.3, 0.8, 0.34, 0.8, '#F28DB2', { n: 10, taper: 0.2, r: [180, 0, 0] }),
  sphere(0, 1.42, -0.3, 0.92, 0.5, 0.92, CREAM, { n: 10 }), cone(0, 1.84, -0.3, 0.46, 0.3, 0.46, CREAM, { n: 8 }),
  sphere(0, 2.06, -0.3, 0.18, 0.18, 0.18, 'red', { n: 6 }),
  // giant lollipops by the door
  [[-0.85, 'teal'], [0.85, 'pink']].map(([x, c]) => [cyl(x, 0.08, 0.62, 0.04, 0.96, 0.04, 'white', { n: 4 }),
    cyl(x, 1.06, 0.6, 0.44, 0.05, 0.44, c, { n: 10, r: [90, 0, 0] }), torus(x, 1.06, 0.66, 0.28, 0.04, 0.28, 'white', { n: 10, r: [90, 0, 0] })]),
  lvl(2, cyl(0.92, 0.08, -0.5, 0.2, 0.3, 0.2, 'red', { n: 6 }), sphere(0.92, 0.38, -0.5, 0.3, 0.3, 0.3, 'glass', { n: 7, e: 0.3 })),
  lvl(3, [['yellow', 0.3, 0.1], ['teal', -0.25, 0.15], ['pink', 0.1, -0.3], ['purple', -0.15, -0.25]].map(([c, x, z]) => sphere(x, 1.74, -0.3 + z, 0.08, 0.08, 0.08, c, { n: 4 }))),
);

B('luxe_boutique', 'Maison Stellaire', 'shop', 'checkroom', 'Haute couture for the whole galaxy. If you have to ask the price, the doorman has already shown you out.',
  { cost: 52000, upkeep: 1200, unlock: 16, w: 3.6, d: 3.0, capacity: 30, visit: 18, price: 110, need: 'shop', satisfy: 100, activity: 'shop', staff: 4, appeal: 4 },
  box(0, 0, 0, 3.5, 0.12, 2.9, 'stone'),
  box(0, 0.12, -0.4, 3.0, 1.5, 1.8, 'primary'), box(0, 1.62, -0.4, 3.12, 0.1, 1.92, 'trim'),
  box(0, 1.72, -0.4, 3.0, 0.62, 1.8, 'roof', { taper: 0.22 }),
  [-0.9, 0, 0.9].map(x => [box(x, 1.76, 0.28, 0.36, 0.4, 0.22, 'roof'), win(x, 1.82, 0.4, 0.22, 0.26)]),
  [-1.1, -0.55, 0.55, 1.1].map(x => win(x, 0.32, 0.51, 0.36, 0.95)),
  door(0, 0.12, 0.51, 0.5, 0.8, GOLD),
  box(0, 1.0, 0.78, 1.0, 0.06, 0.56, 'dark'), box(0, 0.96, 1.05, 1.0, 0.1, 0.03, GOLD),
  box(0, 0.12, 0.98, 0.56, 0.015, 0.9, 'red'),
  mirror(cyl(0.44, 0.12, 1.1, 0.05, 0.36, 0.05, GOLD, { n: 5 }), sphere(0.44, 0.46, 1.1, 0.09, 0.09, 0.09, GOLD, { n: 5 })),
  mirror(cyl(1.38, 0.12, 0.95, 0.3, 0.24, 0.3, 'trim', { n: 6 }), sphere(1.38, 0.34, 0.95, 0.36, 0.36, 0.36, 'leafdark', { n: 6 }),
    sphere(1.38, 0.66, 0.95, 0.24, 0.24, 0.24, 'leafdark', { n: 6 })),
  // the diamond on the roof
  grp(1, [0, 2.75, -0.4], { anim: 'spin', sp: 30 }, pyr(0, 2.75, -0.4, 0.62, 0.36, 0.62, '#BFF4FF', { e: 0.6 }),
    pyr(0, 2.75, -0.4, 0.62, 0.46, 0.62, '#8FE3F0', { e: 0.6, r: [180, 0, 0] })),
  lvl(2, box(0, 0.4, 1.1, 0.84, 0.03, 0.03, 'red'), box(0, 1.64, 0.53, 3.0, 0.06, 0.03, GOLD, { e: 0.4 })),
  lvl(3, torus(0, 2.7, -0.4, 1.0, 0.04, 1.0, 'light', { n: 12, e: 1, r: [14, 0, 0], anim: 'spin', sp: -40, pv: [0, 2.7, -0.4] })),
);

// ------------------------------------------------------------------------------------------- more night life
B('karaoke_bar', 'Mic Drop Karaoke', 'night', 'mic', 'Private booths, ten thousand songs and a scoring machine that has never once been kind.',
  { cost: 2400, upkeep: 60, unlock: 4, w: 2.4, d: 2.2, capacity: 12, visit: 18, price: 14, need: 'fun', satisfy: 65, activity: 'dance', night: true, staff: 1, appeal: 0.5 },
  box(0, 0, 0, 2.34, 0.08, 2.14, 'stone'),
  box(0, 0.08, -0.3, 2.0, 1.0, 1.36, 'primary'), box(0, 1.08, -0.3, 2.12, 0.08, 1.48, 'roof'),
  box(-0.25, 0.2, 0.39, 1.2, 0.5, 0.04, 'glass', { e: 0.9 }), door(0.62, 0.08, 0.39, 0.3, 0.46),
  box(-0.25, 0.8, 0.41, 1.3, 0.18, 0.04, 'pink', { e: 1, anim: 'pulse', sp: 0.8, amp: 0.04 }),
  // the microphone
  beam('cyl', [-0.45, 1.16, -0.35], [-0.6, 1.86, -0.35], 0.16, 0.16, 'dark', { n: 8 }),
  sphere(-0.64, 1.78, -0.35, 0.46, 0.46, 0.46, 'metal', { n: 8 }), torus(-0.61, 1.82, -0.35, 0.34, 0.07, 0.34, 'accent', { n: 10, e: 1, r: [0, 0, 12] }),
  // music notes
  grp(1, [0.5, 1.5, -0.3], { anim: 'bob', sp: 0.4, amp: 0.08 }, sphere(0.45, 1.4, -0.3, 0.18, 0.13, 0.1, 'teal', { n: 6, e: 1 }),
    cyl(0.53, 1.46, -0.3, 0.03, 0.38, 0.03, 'teal', { n: 4, e: 1 }), box(0.6, 1.78, -0.3, 0.14, 0.04, 0.03, 'teal', { e: 1, r: [0, 0, -30] })),
  grp(2, [0.82, 1.7, -0.62], { anim: 'bob', sp: 0.5, amp: 0.1 }, sphere(0.78, 1.64, -0.62, 0.16, 0.12, 0.1, 'pink', { n: 6, e: 1 }),
    cyl(0.85, 1.69, -0.62, 0.03, 0.32, 0.03, 'pink', { n: 4, e: 1 })),
  // speakers either side of the porch
  mirror(box(1.0, 0.08, 0.66, 0.22, 0.44, 0.2, 'dark'), cyl(1.0, 0.32, 0.76, 0.14, 0.02, 0.14, 'grey', { n: 6, r: [90, 0, 0] })),
  lvl(2, box(-0.25, 1.0, 0.56, 1.4, 0.05, 0.34, 'accent', { r: [14, 0, 0] }),
    [-0.75, -0.42, -0.08, 0.25].map((x, i) => sphere(x, 0.86, 0.7, 0.08, 0.08, 0.08, ['yellow', 'pink', 'teal', 'light'][i], { n: 4, e: 1 }))),
  lvl(3, cyl(0.5, 1.16, -0.85, 0.03, 0.4, 0.03, 'metal', { n: 4 }), sphere(0.5, 1.44, -0.85, 0.3, 0.3, 0.3, 'white', { n: 8, e: 0.6, anim: 'spin', sp: 90 })),
);

B('starlight_arena', 'Starlight Arena', 'night', 'stadium', 'Open-air concerts with lasers, fireworks and a headliner who insists on being lowered in from orbit.',
  { cost: 75000, upkeep: 1700, unlock: 17, shape: 'circle', w: 5.6, capacity: 90, visit: 26, price: 60, need: 'fun', satisfy: 100, activity: 'dance', show: true, outdoor: true, night: true, staff: 5, appeal: 5, stand: [0, 0.75, 1.5, 0.85], look: [0, -1.5] },
  cyl(0, 0, 0, 5.5, 0.08, 5.5, 'dark', { n: 20 }), torus(0, 0.06, 0, 5.3, 0.06, 5.3, 'accent', { n: 20, e: 0.8 }),
  cyl(0, 0.08, 0.7, 3.8, 0.01, 3.4, 'stone', { n: 16 }),
  // stage, LED wall, truss and canopy
  box(0, 0.08, -1.55, 3.2, 0.5, 1.3, 'dark'), box(0, 0.52, -0.89, 3.2, 0.06, 0.04, 'accent', { e: 1 }),
  box(0, 0.58, -2.08, 3.0, 1.9, 0.12, 'dark'), box(0, 0.78, -2.01, 2.6, 1.4, 0.03, 'purple', { e: 1 }),
  mirror(box(1.7, 0.08, -1.4, 0.18, 2.62, 0.18, 'metal')), box(0, 2.6, -1.4, 3.58, 0.14, 0.14, 'metal'),
  box(0, 2.74, -1.45, 3.4, 0.08, 1.3, 'roof', { r: [-8, 0, 0] }),
  [-1.1, -0.4, 0.4, 1.1].map((x, i) => cone(x, 2.6, -1.3, 0.22, 0.26, 0.22, i % 2 ? 'pink' : 'light', { n: 6, e: 1, r: [180, 0, 0], anim: 'sway', sp: 0.3 + i * 0.07, amp: 0.25 })),
  // speakers, side screens and pyro
  mirror(box(1.85, 0.08, -0.95, 0.5, 1.1, 0.45, 'black'), cyl(1.85, 0.6, -0.72, 0.32, 0.02, 0.32, 'grey', { n: 8, r: [90, 0, 0] })),
  mirror(box(2.25, 0.08, 0.1, 0.12, 1.6, 0.9, 'dark', { r: [0, -28, 0] }), box(2.18, 0.68, 0.14, 0.03, 0.8, 0.72, '#7DF9FF', { e: 0.9, r: [0, -28, 0] })),
  mirror(cone(1.25, 0.58, -1.0, 0.24, 0.5, 0.24, 'orange', { n: 6, e: 1, anim: 'pulse', sp: 1.4, amp: 0.35 })),
  box(0, 0.08, -0.62, 2.8, 0.22, 0.06, 'metal'),
  // mixing desk at the back of the crowd
  box(0, 0.08, 2.1, 0.8, 0.36, 0.4, 'dark'), box(0, 0.7, 2.1, 0.96, 0.05, 0.56, 'roof'), mirror(cyl(0.42, 0.08, 2.32, 0.04, 0.62, 0.04, 'metal', { n: 4 })),
  lvl(2, mirror(box(1.86, 2.78, -1.4, 0.3, 0.2, 0.02, 'accent', { anim: 'sway', sp: 0.6, amp: 0.05 }))),
  lvl(3, mirror(beam('box', [1.3, 0.62, -1.0], [2.0, 3.4, 0.9], 0.04, 0.04, '#7CFF6B', { e: 1 }), beam('box', [0.6, 0.62, -1.0], [-0.6, 3.6, 0.9], 0.04, 0.04, '#FF5DA2', { e: 1 }))),
);

// ------------------------------------------------------------------------------------------- more rides
B('bumper_saucers', 'Bumper Saucers', 'ride', 'toys', 'Flying saucers with rubber bumpers and no brakes. Every collision is an interplanetary incident.',
  { cost: 1900, upkeep: 48, unlock: 3, w: 3.0, d: 2.4, capacity: 12, visit: 14, price: 14, need: 'fun', satisfy: 65, activity: 'ride', outdoor: true, staff: 1, appeal: 1 },
  box(0, 0, 0, 2.94, 0.08, 2.34, 'stone'), box(0, 0.08, -0.15, 2.5, 0.02, 1.8, 'dark'),
  box(0, 0.08, 0.8, 2.7, 0.16, 0.1, 'accent'), box(0, 0.08, -1.1, 2.7, 0.16, 0.1, 'accent'), mirror(box(1.3, 0.08, -0.15, 0.1, 0.16, 1.8, 'accent')),
  mirror(cyl(1.3, 0.08, 0.8, 0.1, 1.36, 0.1, 'metal', { n: 5 }), cyl(1.3, 0.08, -1.1, 0.1, 1.36, 0.1, 'metal', { n: 5 })),
  box(0, 1.44, -0.15, 2.76, 0.07, 2.06, 'roof'), box(0, 1.34, 0.86, 2.76, 0.1, 0.04, 'accent'),
  box(0, 1.51, 0.8, 1.2, 0.34, 0.06, 'secondary', { e: 0.6 }),
  // the saucers, two pairs chasing each other in opposite directions
  [[1, -0.55, 40, [[-0.95, -0.15, 'pink'], [-0.15, -0.15, 'yellow']]], [2, 0.55, -55, [[0.55, 0.27, 'teal'], [0.55, -0.57, 'purple']]]].map(([g, px, sp, cars]) =>
    grp(g, [px, 0.1, -0.15], { anim: 'spin', sp }, cars.map(([x, z, c]) => [sphere(x, 0.1, z, 0.5, 0.16, 0.5, c, { n: 8 }),
      dome(x, 0.2, z, 0.26, 0.16, 0.26, 'glass', { n: 6, e: 0.5 }), cyl(x, 0.22, z, 0.03, 1.22, 0.03, 'metal', { n: 4 })]))),
  box(1.15, 0.08, 1.0, 0.4, 0.5, 0.3, 'primary'), box(1.15, 0.58, 1.0, 0.5, 0.12, 0.34, 'roof', { taper: 0.4 }),
  box(-0.4, 0.08, 1.02, 1.6, 0.2, 0.04, 'secondary'),
  lvl(2, [-1.1, -0.55, 0, 0.55, 1.1].map(x => sphere(x, 1.24, 0.88, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }))),
  lvl(3, cyl(0, 1.22, -0.15, 0.02, 0.22, 0.02, 'metal', { n: 4 }), sphere(0, 0.98, -0.15, 0.26, 0.26, 0.26, 'white', { n: 8, e: 0.7, anim: 'spin', sp: 80 })),
);

B('teacup_ride', 'Cosmic Cuppa', 'ride', 'emoji_food_beverage', 'Giant teacups spinning round a giant teapot. Milk in first or milk in last, everyone comes off shaken.',
  { cost: 3400, upkeep: 85, unlock: 5, shape: 'circle', w: 3.0, capacity: 16, visit: 14, price: 18, need: 'fun', satisfy: 75, activity: 'ride', outdoor: true, staff: 2, appeal: 1 },
  cyl(0, 0, 0, 2.9, 0.1, 2.9, 'secondary', { n: 16 }),
  grp(1, [0, 0.1, 0], { anim: 'spin', sp: 22 },
    cyl(0, 0.1, 0, 2.5, 0.06, 2.5, 'trim', { n: 16 }),
    ring(5, 0.86, (x, z, a, i) => {
      const c = ['pink', 'teal', 'yellow', 'purple', 'orange'][i], sa = Math.sin(a * Math.PI / 180), ca = Math.cos(a * Math.PI / 180);
      return [cyl(x, 0.16, z, 0.6, 0.04, 0.6, 'white', { n: 8 }), cyl(x, 0.52, z, 0.52, 0.34, 0.52, c, { n: 8, taper: 0.3, r: [180, 0, 0] }),
        torus(x + sa * 0.3, 0.36, z + ca * 0.3, 0.2, 0.05, 0.2, c, { n: 6, r: [0, a, 90] })];
    }, 36)),
  // the teapot
  sphere(0, 0.16, 0, 0.84, 0.72, 0.84, 'primary', { n: 10 }), dome(0, 0.84, 0, 0.48, 0.2, 0.48, 'accent', { n: 8 }),
  sphere(0, 1.0, 0, 0.12, 0.12, 0.12, 'accent', { n: 5 }),
  beam('cyl', [0.3, 0.4, 0], [0.6, 0.84, 0], 0.13, 0.13, 'primary', { n: 6, taper: 0.4 }),
  torus(-0.4, 0.52, 0, 0.32, 0.07, 0.32, 'primary', { n: 8, r: [90, 0, 0] }),
  puff(0.64, 0.92, 0, 0.16, 3), puff(0.7, 1.1, 0.05, 0.12, 4, 0.45, 0.1),
  mirror(cyl(0.4, 0.1, 1.36, 0.07, 0.5, 0.07, 'trim', { n: 5 })), box(0, 0.54, 1.36, 0.94, 0.14, 0.06, 'accent', { e: 0.6 }),
  lvl(2, ring(8, 1.36, (x, z) => sphere(x, 0.1, z, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }), 22.5)),
  lvl(3, torus(0, 0.08, 0, 2.86, 0.07, 2.86, 'light', { n: 16, e: 1 })),
);

{
  // The chute runs from the mountain down into the splash pool; the log rides up and down it.
  const A = [-1.45, 1.6, -0.1], Z = [0.3, 0.15, 0.6], L = Math.hypot(Z[0] - A[0], Z[1] - A[1], Z[2] - A[2]);
  const at = (t, lift = 0) => [A[0] + t * (Z[0] - A[0]), A[1] + t * (Z[1] - A[1]) + lift, A[2] + t * (Z[2] - A[2])];
  const dir = [(Z[0] - A[0]) / L, (Z[1] - A[1]) / L, (Z[2] - A[2]) / L].map(v => Math.round(v * 1000) / 1000);
  const hx = Z[0] - A[0], hz = Z[2] - A[2], hl = Math.hypot(hx, hz), sx = -hz / hl * 0.23, sz = hx / hl * 0.23;
  B('log_flume', 'Timber Tumble', 'ride', 'kayaking', 'A hollow log, a mountain and a very large splash. Guests in the front row get the full experience, twice.',
    { cost: 19500, upkeep: 480, unlock: 11, w: 4.6, d: 3.4, capacity: 30, visit: 18, price: 40, need: 'fun', satisfy: 95, activity: 'ride', outdoor: true, staff: 3, appeal: 3 },
    box(0, 0, 0, 4.5, 0.08, 3.3, 'stone'),
    box(1.0, 0.08, 0.75, 2.4, 0.05, 1.5, 'wood'), box(1.0, 0.08, 0.75, 2.2, 0.07, 1.3, 'water', { e: 0.3 }),
    // the mountain
    cone(-1.6, 0.08, -0.3, 1.4, 2.4, 2.0, ROCK, { n: 7 }), cone(-0.6, 0.08, -1.0, 1.4, 1.5, 1.2, ROCK2, { n: 6 }),
    cone(-1.15, 0.5, -1.05, 0.4, 0.66, 0.4, 'leafdark', { n: 6 }), cone(-0.15, 0.4, -1.25, 0.36, 0.56, 0.36, 'leafdark', { n: 6 }),
    cone(-1.95, 1.6, -0.5, 0.3, 0.9, 0.3, 'white', { n: 6 }),
    // the chute
    beam('box', A, Z, 0.46, 0.1, 'wood'), beam('box', at(0, 0.1), at(1, 0.1), 0.32, 0.04, 'water', { e: 0.3 }),
    beam('box', [A[0] + sx, A[1] + 0.08, A[2] + sz], [Z[0] + sx, Z[1] + 0.08, Z[2] + sz], 0.05, 0.16, 'wood'),
    beam('box', [A[0] - sx, A[1] + 0.08, A[2] - sz], [Z[0] - sx, Z[1] + 0.08, Z[2] - sz], 0.05, 0.16, 'wood'),
    [0.35, 0.65].map(t => { const [x, y, z] = at(t); return cyl(x, 0.08, z, 0.1, y - 0.12, 0.1, 'wood', { n: 4 }); }),
    // the log and its passengers
    grp(1, at(0.55, 0.22), { anim: 'bob', ax: dir, sp: 0.22, amp: 0.68 },
      beam('cyl', at(0.44, 0.22), at(0.66, 0.22), 0.3, 0.3, '#A0703F', { n: 7 }),
      sphere(...at(0.5, 0.34), 0.17, 0.17, 0.17, '#F2C9A0', { n: 5 }), sphere(...at(0.6, 0.34), 0.17, 0.17, 0.17, '#C98E5F', { n: 5 })),
    cone(0.5, 0.15, 0.62, 0.36, 0.55, 0.36, 'water', { n: 5, e: 0.5, r: [0, 0, -18], anim: 'pulse', sp: 0.6, amp: 0.3 }),
    cone(0.55, 0.15, 0.82, 0.26, 0.4, 0.26, 'white', { n: 5, r: [24, 0, -10], anim: 'pulse', sp: 0.7, amp: 0.3 }),
    // the station
    box(1.6, 0.08, -0.85, 1.0, 0.56, 0.72, 'wood'), roof(1.6, 0.64, -0.85, 0.86, 0.32, 1.12, 'roof', { r: [0, 90, 0] }),
    box(1.6, 0.08, -0.48, 0.34, 0.42, 0.04, 'dark'), box(1.6, 1.0, -0.85, 0.9, 0.24, 0.05, 'accent', { e: 0.6 }),
    cyl(2.0, 0.08, 0.0, 0.1, 0.3, 0.1, '#8B5E34', { n: 5 }), cone(2.0, 0.36, 0.0, 0.5, 0.9, 0.5, 'leafdark', { n: 6 }),
    lvl(2, [0.2, 0.5, 0.8].map(t => { const [x, y, z] = at(t, 0.1); return sphere(x - sx * 1.1, y, z - sz * 1.1, 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 }); })),
    lvl(3, [0.1, 0.7, 1.3, 1.9].map(x => sphere(x, 0.13, 1.48, 0.09, 0.09, 0.09, 'light', { n: 4, e: 1 }))),
  );
}

{
  const cx = 0.5, cy = 1.35, cz = -0.35, R = 1.75, T = 14 * Math.PI / 180, sT = Math.sin(T), cT = Math.cos(T);
  const on = (a, lift = 0) => { const lx = R * Math.sin(a * Math.PI / 180), lz = R * Math.cos(a * Math.PI / 180); return [cx + lx, cy - lz * sT + lift, cz + lz * cT]; };
  const HOLE = [cx, 2.5, cz], JET = '#B9A6FF';
  B('mega_coaster', 'The Event Horizon', 'ride', 'all_inclusive', 'A coaster that orbits a captive black hole. Time slows down near the top, which makes the queue feel even longer.',
    { cost: 90000, upkeep: 2000, unlock: 17, w: 5.6, d: 4.4, capacity: 60, visit: 20, price: 70, need: 'fun', satisfy: 100, activity: 'ride', outdoor: true, staff: 4, appeal: 6 },
    box(0, 0, 0, 5.5, 0.08, 4.3, 'dark'),
    torus(cx, cy, cz, 2 * R + 0.1, 0.12, 2 * R + 0.1, 'accent', { n: 18, r: [14, 0, 0], e: 0.4 }),
    [20, 90, 160, 230, 300].map(a => { const [x, y, z] = on(a); return cyl(x, 0.08, z, 0.1, y - 0.06, 0.1, 'metal', { n: 5 }); }),
    // the black hole, its jets and the disc of everything it is eating
    cyl(cx, 0.08, cz, 0.14, 1.78, 0.14, JET, { n: 6, e: 1 }), cyl(cx, 3.12, cz, 0.14, 1.3, 0.14, JET, { n: 6, e: 1, taper: 0.8 }),
    sphere(cx, 1.85, cz, 1.3, 1.3, 1.3, 'black', { n: 10 }),
    torus(...HOLE, 1.55, 0.06, 1.55, 'white', { n: 12, e: 1, r: [90, 0, 0] }),
    grp(2, HOLE, { anim: 'spin', sp: 45 },
      cyl(cx, 2.49, cz, 2.5, 0.02, 2.5, '#FF8A3D', { n: 14, e: 0.7, r: [-12, 0, 8] }),
      torus(...HOLE, 2.6, 0.12, 2.6, 'orange', { n: 14, e: 1, r: [-12, 0, 8] }),
      torus(...HOLE, 1.8, 0.08, 1.8, 'yellow', { n: 12, e: 1, r: [-12, 0, 8] })),
    // the train
    grp(1, [cx, cy + 0.05, cz], { anim: 'spin', ax: [0, cT, sT], sp: 70 },
      [-0.42, 0, 0.42].map((k, i) => box(cx + R, cy + 0.1 - k * sT, cz + k * cT, 0.34, 0.22, 0.38, i === 2 ? 'roof' : 'secondary', { r: [14, 0, 0] })),
      box(cx + R, cy + 0.3 - 0.42 * sT, cz + 0.42 * cT, 0.2, 0.14, 0.2, 'glass', { r: [14, 0, 0], e: 0.6 })),
    // twin loops
    torus(-1.95, 1.17, -0.9, 2.0, 0.12, 2.0, 'secondary', { n: 14, r: [0, 0, 90], e: 0.3 }),
    torus(-1.55, 1.0, -0.6, 1.7, 0.12, 1.7, 'accent', { n: 12, r: [0, 0, 90], e: 0.3 }),
    box(-1.75, 0.08, -0.75, 0.62, 0.1, 0.5, 'metal'),
    // the station
    box(2.0, 0.08, 1.6, 1.2, 0.5, 0.8, 'primary'), roof(2.0, 0.58, 1.6, 0.86, 0.3, 1.3, 'roof', { r: [0, 90, 0] }),
    box(2.0, 0.22, 2.01, 0.6, 0.24, 0.02, 'glass', { e: 0.8 }), box(2.0, 0.94, 1.6, 1.0, 0.22, 0.05, 'purple', { e: 1 }),
    box(0.5, 0.08, 1.75, 1.6, 0.2, 0.04, 'secondary'),
    lvl(2, [20, 160, 300].map(a => { const [x, y, z] = on(a, 0.12); return sphere(x, y, z, 0.14, 0.14, 0.14, 'light', { n: 5, e: 1 }); })),
    lvl(3, torus(...HOLE, 3.2, 0.05, 3.2, 'purple', { n: 14, e: 1, r: [-12, 0, 8], anim: 'pulse', sp: 0.5, amp: 0.05 })),
  );
}

// ------------------------------------------------------------------------------------------- more landmarks
B('lighthouse', 'Lighthouse Point', 'landmark', 'flare', 'Candy-striped, fully working and visible from orbit. Ships keep well away, and the tourists head straight for it.',
  { cost: 4500, upkeep: 100, unlock: 5, shape: 'circle', w: 2.6, capacity: 14, visit: 10, price: 6, need: 'fun', satisfy: 60, activity: 'watch', show: true, outdoor: true, staff: 1, appeal: 4, stand: [0.75, 1.15] },
  cyl(0, 0, 0, 2.5, 0.07, 2.5, 'stone', { n: 14 }),
  cyl(0, 0.07, 0, 1.3, 0.22, 1.3, ROCK, { n: 7, taper: 0.15 }),
  [['white', 0.29], ['red', 0.79], ['white', 1.29], ['red', 1.79]].map(([c, y], i) => cyl(0, y, 0, 0.86 - i * 0.08, 0.5, 0.86 - i * 0.08, c, { n: 10, taper: 0.09 })),
  cyl(0, 2.29, 0, 0.9, 0.08, 0.9, 'dark', { n: 10 }), torus(0, 2.52, 0, 0.82, 0.03, 0.82, 'white', { n: 10 }),
  cyl(0, 2.37, 0, 0.44, 0.42, 0.44, 'light', { n: 8, e: 1 }),
  cone(0, 2.79, 0, 0.62, 0.36, 0.62, 'red', { n: 8 }), sphere(0, 3.12, 0, 0.1, 0.1, 0.1, 'dark', { n: 5 }),
  grp(1, [0, 2.58, 0], { anim: 'spin', sp: 70 },
    box(0, 2.39, 0.25, 0.22, 0.38, 0.04, 'dark'), box(0, 2.39, -0.25, 0.22, 0.38, 0.04, 'dark')),
  door(0, 0.29, 0.41, 0.2, 0.3), win(0, 1.0, 0.36, 0.12, 0.2), win(0, 1.55, 0.33, 0.12, 0.2),
  ring(3, 1.12, (x, z, a, i) => sphere(x, 0.07, z, 0.3 - i * 0.04, 0.2, 0.26, i % 2 ? ROCK2 : ROCK, { n: 5, r: [0, a, 0] }), 140, 80),
  dome(-0.72, 0.29, -0.5, 0.56, 0.22, 0.3, 'secondary', { n: 8, r: [180, 30, 0] }),
  lvl(2, mirror(lamp(0.75, 0.07, 0.82, 0.6))),
  lvl(3, torus(0, 0.1, 0, 2.38, 0.06, 2.38, 'light', { n: 14, e: 1 })),
);

B('sky_needle', 'The Sky Needle', 'landmark', 'cell_tower', 'A revolving restaurant six storeys up. On a clear day you can watch your own resort losing money.',
  { cost: 28000, upkeep: 640, unlock: 13, shape: 'circle', w: 3.4, capacity: 50, visit: 14, price: 20, need: 'fun', satisfy: 90, activity: 'watch', show: true, outdoor: true, staff: 2, appeal: 8, stand: [1.0, 1.55] },
  cyl(0, 0, 0, 3.3, 0.07, 3.3, 'stone', { n: 16 }), cyl(0, 0.07, 0, 2.0, 0.012, 2.0, 'trim', { n: 14 }),
  cyl(0, 0.07, 0, 0.7, 0.24, 0.7, 'secondary', { n: 8 }),
  ring(3, 0.8, (x, z) => beam('box', [x, 0.07, z], [x * 0.18, 2.9, z * 0.18], 0.16, 0.16, 'primary')),
  cyl(0, 0.31, 0, 0.34, 4.0, 0.34, 'trim', { n: 8, taper: 0.25 }),
  box(0, 1.8, 0.16, 0.18, 0.26, 0.1, 'glass', { e: 0.8, anim: 'bob', sp: 0.12, amp: 1.3 }),
  // the revolving deck
  cone(0, 4.15, 0, 1.9, 0.45, 1.9, 'primary', { n: 12, r: [180, 0, 0] }),
  cyl(0, 4.15, 0, 2.06, 0.1, 2.06, 'trim', { n: 14 }), cyl(0, 4.25, 0, 1.86, 0.32, 1.86, 'glass', { n: 14, e: 0.85 }),
  grp(1, [0, 4.4, 0], { anim: 'spin', sp: 8 }, ring(6, 0.93, (x, z, a) => box(x, 4.25, z, 0.08, 0.32, 0.06, 'trim', { r: [0, a, 0] }))),
  cone(0, 4.57, 0, 2.0, 0.4, 2.0, 'roof', { n: 14 }),
  torus(0, 5.3, 0, 0.5, 0.04, 0.5, 'accent', { n: 10, e: 0.8 }),
  cyl(0, 4.97, 0, 0.12, 1.3, 0.12, 'metal', { n: 5, taper: 0.7 }),
  sphere(0, 6.2, 0, 0.16, 0.16, 0.16, 'red', { n: 5, e: 1, anim: 'pulse', sp: 1.2, amp: 0.3 }),
  ring(3, 0.68, (x, z, a) => box(x, 0.07, z, 0.4, 0.14, 0.14, 'wood', { r: [0, a, 0] }), 60),
  lvl(2, ring(3, 0.5, (x, z) => sphere(x, 1.4, z, 0.14, 0.14, 0.14, 'light', { n: 4, e: 1 }))),
  lvl(3, torus(0, 4.2, 0, 2.3, 0.05, 2.3, 'light', { n: 16, e: 1 })),
);

B('hanging_gardens', 'The Hanging Gardens', 'landmark', 'local_florist', 'Seven wonders were not enough. Terraces of rare plants, a waterfall on every level and a gardener for every leaf.',
  { cost: 150000, upkeep: 2600, unlock: 19, w: 4.4, d: 4.0, capacity: 70, visit: 16, price: 16, need: 'fun', satisfy: 100, activity: 'watch', show: true, outdoor: true, staff: 3, appeal: 15, stand: [0, 1.4, 1.9, 0.45], look: [0, -0.8] },
  box(0, 0, 0, 4.3, 0.07, 3.9, 'stone'),
  box(0, 0.07, -0.75, 3.7, 0.66, 2.4, MARBLE), box(0, 0.73, -0.95, 2.8, 0.62, 1.8, MARBLE), box(0, 1.35, -1.15, 1.9, 0.58, 1.2, MARBLE),
  // hedges along every lip, with a gap for the water
  mirror(box(1.05, 0.73, 0.33, 1.6, 0.2, 0.22, 'leaf'), box(0.82, 1.35, -0.17, 1.16, 0.2, 0.22, 'leaf'), box(0.6, 1.93, -0.67, 0.7, 0.18, 0.2, 'leaf')),
  mirror(cone(1.2, 0.73, 0.51, 0.32, 0.44, 0.12, 'leafdark', { n: 5, r: [180, 0, 0] }), cone(0.95, 1.35, 0.01, 0.3, 0.4, 0.12, 'leafdark', { n: 5, r: [180, 0, 0] }), cone(0.6, 1.93, -0.49, 0.26, 0.34, 0.12, 'leafdark', { n: 5, r: [180, 0, 0] })),
  // the cascade
  box(0, 1.35, -0.54, 0.4, 0.58, 0.03, 'water', { e: 0.4 }), box(0, 1.35, -0.3, 0.4, 0.02, 0.5, 'water', { e: 0.4 }),
  box(0, 0.73, -0.04, 0.4, 0.62, 0.03, 'water', { e: 0.4 }), box(0, 0.73, 0.2, 0.4, 0.02, 0.5, 'water', { e: 0.4 }),
  box(0, 0.07, 0.46, 0.4, 0.66, 0.03, 'water', { e: 0.4 }),
  box(0, 0.07, 0.65, 1.3, 0.05, 0.4, 'trim'), box(0, 0.07, 0.65, 1.1, 0.07, 0.3, 'water', { e: 0.3 }),
  // the temple on top
  box(0, 1.93, -1.4, 1.0, 0.5, 0.36, 'trim'), mirror(cyl(0.4, 1.93, -0.98, 0.12, 0.5, 0.12, MARBLE, { n: 6 })),
  pyr(0, 2.43, -1.2, 1.1, 0.45, 0.8, GOLD), sphere(0, 2.84, -1.2, 0.16, 0.16, 0.16, GOLD2, { n: 6 }),
  mirror(palm(1.62, 0.73, -1.5, 0.9, 0.8)),
  mirror(sphere(1.15, 1.35, -1.2, 0.36, 0.3, 0.36, 'pink', { n: 6 })),
  grp(1, [0.9, 2.3, 0.2], { anim: 'bob', sp: 0.5, amp: 0.12 }, box(0.9, 2.3, 0.2, 0.16, 0.02, 0.1, 'yellow', { r: [0, 0, 20] }), box(-1.3, 1.6, 0.6, 0.14, 0.02, 0.1, 'orange', { r: [0, 0, -20] })),
  lvl(2, mirror(lamp(1.98, 0.07, 1.2, 0.7))),
  lvl(3, torus(0, 2.62, -1.2, 0.9, 0.04, 0.9, 'light', { n: 12, e: 1, r: [10, 0, 0], anim: 'spin', sp: 30, pv: [0, 2.62, -1.2] })),
);

{
  const C = [0, 2.4, -0.1], CRYSTAL = '#8FE3F0';
  B('cosmic_gateway', 'The Cosmic Gateway', 'landmark', 'cyclone', 'A ring of gold around a hole in space. Nobody knows what is on the other side, but the gift shop does very well.',
    { cost: 400000, upkeep: 4000, unlock: 20, shape: 'circle', w: 5.6, capacity: 90, visit: 16, price: 25, need: 'fun', satisfy: 100, activity: 'watch', show: true, outdoor: true, staff: 4, appeal: 20, stand: [1.95, 2.6], look: [0, 0] },
    cyl(0, 0, 0, 5.5, 0.08, 5.5, 'dark', { n: 20 }), cyl(0, 0.08, 0, 3.7, 0.14, 3.7, MARBLE, { n: 16 }), cyl(0, 0.22, 0, 2.5, 0.12, 2.5, 'trim', { n: 14 }),
    box(0, 0.08, 1.95, 1.2, 0.07, 0.4, MARBLE),
    box(0, 0.34, C[2], 0.9, 0.22, 0.6, GOLD2),
    torus(...C, 3.8, 0.3, 3.8, GOLD, { n: 20, r: [90, 0, 0] }),
    // the swirl: offset discs turning at different speeds
    grp(1, C, { anim: 'spin', ax: [0, 0, 1], sp: 30 }, cyl(0, 2.4, -0.13, 3.4, 0.04, 3.4, '#3B1F7A', { n: 16, r: [90, 0, 0], e: 0.8 })),
    grp(2, C, { anim: 'spin', ax: [0, 0, 1], sp: 70 }, cyl(0.25, 2.5, -0.11, 2.3, 0.03, 2.3, 'purple', { n: 14, r: [90, 0, 0], e: 1 })),
    grp(3, C, { anim: 'spin', ax: [0, 0, 1], sp: 120 }, cyl(-0.2, 2.3, -0.09, 1.4, 0.03, 1.4, 'pink', { n: 12, r: [90, 0, 0], e: 1 })),
    sphere(0, 2.2, -0.1, 0.4, 0.4, 0.4, 'white', { n: 8, e: 1, anim: 'pulse', sp: 0.8, amp: 0.25 }),
    [0, 45, -45, 90, -90, 135, -135].map(a => pyr(2.12 * Math.sin(a * Math.PI / 180), C[1] + 2.12 * Math.cos(a * Math.PI / 180), C[2], a ? 0.24 : 0.34, a ? 0.4 : 0.6, a ? 0.24 : 0.34, CRYSTAL, { e: 1, r: [0, 0, -a] })),
    ring(4, 1.55, (x, z) => [box(x, 0.22, z, 0.26, 1.5, 0.26, 'dark', { taper: 0.35 }), pyr(x, 1.72, z, 0.2, 0.3, 0.2, 'purple', { e: 1, anim: 'pulse', sp: 0.6, amp: 0.15 })], 45),
    grp(4, C, { anim: 'spin', sp: 12 },
      sphere(2.2, 3.3, 0.5, 0.4, 0.3, 0.34, ROCK, { n: 5 }), sphere(-1.9, 3.9, -1.2, 0.34, 0.26, 0.3, ROCK2, { n: 5 }),
      sphere(0.4, 4.4, -2.0, 0.3, 0.24, 0.3, ROCK, { n: 5 }), sphere(-1.4, 1.9, 1.8, 0.36, 0.28, 0.32, ROCK2, { n: 5 }),
      pyr(-1.4, 2.16, 1.8, 0.14, 0.26, 0.14, CRYSTAL, { e: 1 })),
    lvl(2, ring(8, 2.66, (x, z) => sphere(x, 0.08, z, 0.14, 0.14, 0.14, 'light', { n: 4, e: 1 }), 22.5)),
    lvl(3, torus(...C, 4.6, 0.06, 4.6, 'light', { n: 20, e: 1, r: [90, 0, 0], anim: 'pulse', sp: 0.5, amp: 0.04 })),
  );
}

export default { buildings: list };
