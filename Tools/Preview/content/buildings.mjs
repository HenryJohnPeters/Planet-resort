// Planet Resort — facilities. Front of every building is +Z. Scale: a tourist is 0.22 tall, a door ~0.4.
// Colour slots: primary/secondary/roof/accent follow the colour scheme; trim/wood/stone/metal/glass/light
// follow the architectural theme; hex and named colours never change.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, flat, mirror, win, winX, door, lamp, parasol, lounger, bush, palm } from './lib.mjs';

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
  cyl(-1.25, 0.1, -1.25, 0.52, 0.85, 0.52, 'primary', { n: 8, taper: 0.12 }),
  cyl(-1.25, 0.9, -1.25, 0.64, 0.22, 0.64, 'glass', { n: 8, e: 0.85 }),
  dome(-1.25, 1.12, -1.25, 0.74, 0.26, 0.74, 'roof', { n: 8 }),
  cyl(-1.25, 1.34, -1.25, 0.035, 0.4, 0.035, 'metal', { n: 4 }),
  sphere(-1.25, 1.72, -1.25, 0.12, 0.12, 0.12, 'red', { e: 1, n: 6, anim: 'pulse', sp: 1.2, amp: 0.3 }),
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
    dome(-1.8, 0.82, 0.4, 0.42, 0.16, 0.42, 'white', { n: 8, r: [150, 0, 0], anim: 'spin', sp: 60 })),
  lvl(3, torus(0, 0.1, 0, 3.75, 0.07, 3.75, 'light', { n: 20, e: 1 })),
);

B('star_port', 'Grand Spaceport', 'port', 'rocket_launch', 'Handles the really big ships. Duty-free the size of a moon. Lost luggage sent to an actual moon.',
  { cost: 26000, upkeep: 620, unlock: 9, shape: 'circle', w: 6.0, capacity: 64, staff: 4, appeal: 1 },
  cyl(0, 0, 0, 5.9, 0.1, 5.9, 'stone', { n: 24 }),
  cyl(0, 0.1, 0, 5.1, 0.03, 5.1, 'dark', { n: 24 }),
  torus(0, 0.085, 0, 4.3, 0.1, 4.3, 'accent', { n: 22, e: 0.6 }),
  cyl(0, 0.13, 0, 1.9, 0.012, 1.9, 'white', { n: 14 }),
  cyl(0, 0.142, 0, 1.5, 0.012, 1.5, 'secondary', { n: 14 }),
  cyl(0, 0.154, 0, 0.6, 0.012, 0.6, 'white', { n: 8, e: 0.5 }),
  ring(8, 2.8, (x, z) => sphere(x, 0.06, z, 0.15, 0.15, 0.15, 'light', { e: 1, n: 5 }), 22.5),
  // terminal arc along the back
  ring(3, 2.42, (x, z, a) => [
    box(x, 0.1, z, 1.3, 0.62, 0.74, 'primary', { r: [0, a, 0] }),
    box(x, 0.72, z, 1.4, 0.1, 0.84, 'roof', { r: [0, a, 0] }),
    box(x * 0.84, 0.3, z * 0.84, 1.1, 0.26, 0.05, 'glass', { r: [0, a, 0], e: 0.85 }),
  ], 143, 74),
  // control tower, left
  cyl(-2.4, 0.1, 0, 0.62, 1.9, 0.62, 'primary', { n: 8, taper: 0.22 }),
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
  box(2.38, 0.1, -0.05, 0.12, 0.12, 0.8, 'accent'),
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
  box(0, 0.12, -0.22, 1.36, 0.7, 1.2, 'primary', { taper: 0.05 }),
  roof(0, 0.8, -0.22, 1.7, 0.62, 1.46, 'roof'),
  box(0, 1.36, -0.22, 0.12, 0.08, 1.52, 'secondary'),
  door(0, 0.12, 0.37, 0.3, 0.42),
  win(-0.42, 0.38, 0.37, 0.24, 0.24), win(0.42, 0.38, 0.37, 0.24, 0.24),
  box(0, 0.86, 0.5, 0.3, 0.24, 0.04, 'glass', { e: 0.7 }),
  mirror(cyl(0.82, 0.12, 0.82, 0.08, 0.62, 0.08, 'wood', { n: 6 })),
  box(0, 0.72, 0.66, 1.8, 0.06, 0.46, 'accent', { r: [9, 0, 0], anim: 'sway', sp: 0.4, amp: 0.03 }),
  sphere(0.24, 0.6, 0.42, 0.09, 0.09, 0.09, 'light', { e: 1, n: 5 }),
  lounger(-0.62, 0.12, 0.62, 'white', 20),
  lvl(2, sphere(0.66, 0.1, 0.5, 0.18, 0.72, 0.06, 'pink', { n: 6, r: [-12, 0, 0] }), box(-0.42, 0.3, 0.42, 0.3, 0.07, 0.08, 'wood'),
    sphere(-0.48, 0.34, 0.42, 0.1, 0.1, 0.1, 'pink', { n: 5 }), sphere(-0.36, 0.34, 0.42, 0.1, 0.1, 0.1, 'yellow', { n: 5 })),
  lvl(3, box(0.4, 0.95, -0.55, 0.22, 0.5, 0.22, 'stone'), box(0.4, 1.45, -0.55, 0.28, 0.06, 0.28, 'dark'),
    cyl(-0.78, 0.12, -0.2, 0.2, 0.14, 0.2, 'stone', { n: 6 }), bush(-0.78, 0.26, -0.2, 0.3)),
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

{
  const dia = y => 1.9 * (1 - 0.14 * (y - 0.5) / 3.4) + 0.03;
  B('luxury_tower', 'Stardust Tower', 'stay', 'apartment', 'Forty floors of five-star indulgence. The lift music has its own conductor.',
    { cost: 34000, upkeep: 850, unlock: 13, shape: 'circle', w: 3.2, capacity: 48, price: 400, need: 'rest', satisfy: 100, activity: 'sleep', staff: 4, appeal: 3 },
    cyl(0, 0, 0, 2.8, 0.5, 2.8, 'primary', { n: 12 }),
    cyl(0, 0.16, 0, 2.84, 0.2, 2.84, 'glass', { n: 12, e: 0.8 }),
    cyl(0, 0.5, 0, 2.92, 0.07, 2.92, 'secondary', { n: 12 }),
    door(0, 0, 1.36, 0.44, 0.42), box(0, 0.46, 1.4, 0.7, 0.06, 0.24, 'accent'),
    cyl(0, 0.5, 0, 1.9, 3.4, 1.9, 'primary', { n: 12, taper: 0.14 }),
    [0.95, 1.5, 2.05, 2.6, 3.15].map(y => cyl(0, y, 0, dia(y), 0.26, dia(y), 'glass', { n: 12, e: 0.85 })),
    // sky lounge
    cyl(0, 4.2, 0, 2.6, 0.36, 2.6, 'secondary', { n: 14, taper: 0.42, r: [180, 0, 0] }),
    cyl(0, 4.2, 0, 2.46, 0.28, 2.46, 'glass', { n: 14, e: 0.9 }),
    dome(0, 4.48, 0, 2.7, 0.42, 2.7, 'roof', { n: 14 }),
    cyl(0, 4.86, 0, 0.07, 0.7, 0.07, 'metal', { n: 5 }),
    sphere(0, 5.5, 0, 0.18, 0.18, 0.18, 'light', { e: 1, n: 6, anim: 'pulse', sp: 0.8, amp: 0.3 }),
    ring(4, 1.18, (x, z) => bush(x, 0.56, z, 0.3), 45),
    lvl(2, torus(0, 0.54, 0, 2.6, 0.1, 2.6, 'water', { n: 14, e: 0.4 })),
    lvl(3, torus(0, 5.1, 0, 1.5, 0.07, 1.5, 'accent', { n: 14, e: 1, r: [14, 0, 0], anim: 'spin', sp: 30, pv: [0, 5.1, 0] })),
  );
}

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
  dome(0, 1.19, -0.2, 0.84, 0.36, 0.84, BUN2, { n: 10 }),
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
    sphere(0, 1.4, 0, 0.7, 0.56, 0.7, 'pink', { n: 8 }),
    sphere(0, 1.8, 0, 0.54, 0.46, 0.54, CREAM, { n: 8 }),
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
  dome(0, 1.56, -0.13, 1.1, 0.48, 1.1, 'white', { n: 10, r: [180, 0, 0] }),
  cyl(0, 1.5, -0.13, 1.12, 0.07, 1.12, 'red', { n: 10 }),
  dome(0, 1.56, -0.13, 0.96, 0.16, 0.96, '#F3D98B', { n: 8 }),
  sphere(-0.22, 1.62, -0.05, 0.26, 0.14, 0.26, 'white', { n: 6 }), sphere(-0.22, 1.69, -0.05, 0.12, 0.08, 0.12, 'orange', { n: 5 }),
  cyl(0.2, 1.6, -0.3, 0.035, 0.85, 0.035, 'wood', { n: 4, r: [0, 0, -38] }), cyl(0.3, 1.6, -0.12, 0.035, 0.85, 0.035, 'wood', { n: 4, r: [0, 0, -38] }),
  puff(0.05, 1.95, -0.2, 0.2, 1), puff(-0.15, 2.2, -0.3, 0.14, 2, 0.3),
  lvl(2, box(-0.95, 0, -0.1, 0.1, 0.9, 0.1, 'wood'), box(-0.95, 0.5, -0.1, 0.04, 0.36, 0.3, 'accent', { e: 0.6 })),
  lvl(3, mirror(sphere(0.5, 0.36, 0.72, 0.16, 0.2, 0.16, 'red', { n: 6, e: 0.9 }))),
);

B('bean_cafe', 'Bean There Café', 'food', 'local_cafe', 'Artisan coffee served with a small biscuit and a large opinion.',
  { cost: 2400, upkeep: 60, unlock: 5, w: 2.4, d: 2.0, capacity: 10, visit: 14, price: 14, need: 'food', satisfy: 55, activity: 'eat', staff: 1, appeal: 0.5 },
  box(-0.3, 0, -0.2, 1.6, 0.8, 1.3, 'primary'),
  box(-0.3, 0.8, -0.2, 1.74, 0.1, 1.44, 'roof'),
  door(-0.75, 0, 0.45, 0.3, 0.42),
  box(-0.05, 0.22, 0.45, 0.86, 0.36, 0.05, 'glass', { e: 0.85 }),
  box(-0.3, 0.66, 0.66, 1.66, 0.05, 0.44, 'secondary', { r: [14, 0, 0], anim: 'sway', sp: 0.4, amp: 0.03 }),
  // giant cup
  cyl(-0.3, 0.9, -0.2, 1.0, 0.05, 1.0, 'secondary', { n: 10 }),
  cyl(-0.3, 1.5, -0.2, 0.78, 0.55, 0.78, 'white', { n: 10, taper: 0.25, r: [180, 0, 0] }),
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
    sphere(-0.3, 1.36, -0.35, 1.1, 0.56, 0.4, 'orange', { n: 8 }),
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

export default { buildings: list };
