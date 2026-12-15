// Planet Resort — passenger ships. Base at y = 0 is the landing position on a pad; +Z is the nose.
import { box, cyl, cone, sphere, dome, torus, pyr, ring, flat, mirror } from './lib.mjs';

const ships = [
  { id: 'pod', name: 'Shuttle Pod', desc: 'Seats eight. Legroom not included.', unlock: 1, seats: 8, scale: 1, parts: flat(
    ring(3, 0.46, (x, z, a) => [cyl(x * 0.55, 0.3, z * 0.55, 0.07, 0.4, 0.07, 'metal', { n: 4, r: [140, a, 0] }), cyl(x * 1.15, 0, z * 1.15, 0.2, 0.05, 0.2, 'dark', { n: 6 })], 60),
    sphere(0, 0.22, 0, 1.3, 0.72, 1.3, 'white', { n: 10 }),
    torus(0, 0.5, 0, 1.58, 0.15, 1.58, 'red', { n: 14 }),
    dome(0, 0.76, 0, 0.74, 0.36, 0.74, 'glass', { n: 8, e: 0.8 }),
    ring(4, 0.6, (x, z, a) => sphere(x, 0.56, z, 0.2, 0.2, 0.12, 'glass', { n: 6, e: 0.9, r: [0, a, 0] }), 45),
    cyl(0, 0.2, 0, 0.5, 0.06, 0.5, 'orange', { n: 8, e: 1 }),
    cyl(0, 1.08, 0, 0.03, 0.26, 0.03, 'metal', { n: 4 }),
    sphere(0, 1.3, 0, 0.11, 0.11, 0.11, 'yellow', { n: 5, e: 1, anim: 'pulse', sp: 1.5, amp: 0.3 }),
  ) },
  { id: 'star_bus', name: 'Star Hopper', desc: 'It is a bus. In space. Exact change only, no standing past the yellow line.', unlock: 5, seats: 16, scale: 1, parts: flat(
    mirror(cyl(0.36, 0, 0.7, 0.24, 0.3, 0.24, 'dark', { n: 6, taper: 0.3, r: [0, 0, 0] }), cyl(0.36, 0, -0.7, 0.24, 0.3, 0.24, 'dark', { n: 6, taper: 0.3 })),
    box(0, 0.26, 0, 1.0, 0.62, 2.1, 'yellow'),
    box(0, 0.88, 0, 0.92, 0.1, 1.96, 'white'),
    box(0, 0.26, 0, 1.03, 0.12, 2.12, 'dark'),
    mirror(box(0.5, 0.54, -0.1, 0.03, 0.22, 1.5, 'glass', { e: 0.9 })),
    box(0, 0.5, 1.045, 0.8, 0.28, 0.03, 'glass', { e: 0.9 }),
    box(0, 0.8, 1.045, 0.6, 0.1, 0.03, 'black'), box(0, 0.82, 1.06, 0.4, 0.06, 0.02, 'orange', { e: 1 }),
    mirror(sphere(0.34, 0.34, 1.03, 0.14, 0.14, 0.08, 'white', { n: 5, e: 1 })),
    // rocket conversion kit
    mirror(cyl(0.3, 0.56, -1.05, 0.3, 0.34, 0.3, 'metal', { n: 8, r: [-90, 0, 0] }), cone(0.3, 0.56, -1.36, 0.22, 0.18, 0.22, 'orange', { n: 6, e: 1, r: [-90, 0, 0] })),
    mirror(box(0.56, 0.4, -0.7, 0.5, 0.06, 0.6, 'red', { taper: 0.5, r: [0, 0, -78] })),
    box(0, 0.98, -0.7, 0.06, 0.4, 0.6, 'red', { taper: 0.5 }),
    cyl(0.3, 0.98, 0.6, 0.03, 0.3, 0.03, 'metal', { n: 4 }), sphere(0.3, 1.26, 0.6, 0.1, 0.1, 0.1, 'red', { n: 5, e: 1, anim: 'pulse', sp: 1.5, amp: 0.3 }),
  ) },
  { id: 'sky_whale', name: 'Sky Whale', desc: 'A luxury airship shaped like a whale, because the designer’s daughter was six and very persuasive.', unlock: 9, seats: 32, scale: 1, parts: flat(
    // gondola (lands on its skids)
    mirror(box(0.36, 0, 0.3, 0.1, 0.06, 1.5, 'dark')),
    box(0, 0.06, 0.3, 0.9, 0.4, 1.4, 'white'), box(0, 0.2, 0.3, 0.93, 0.16, 1.2, 'glass', { e: 0.9 }), box(0, 0.2, 1.01, 0.6, 0.16, 0.03, 'glass', { e: 0.9 }),
    // whale
    sphere(0, 0.38, 0.3, 1.7, 1.3, 2.5, '#6FA8DC', { n: 12 }),
    sphere(0, 0.36, 0.4, 1.5, 0.8, 2.1, '#EAF4FF', { n: 10 }),
    cone(0, 1.0, -0.72, 0.7, 0.72, 0.5, '#6FA8DC', { n: 6, r: [-100, 0, 0] }),
    mirror(sphere(0.34, 1.04, -1.36, 0.74, 0.14, 0.46, '#5B93C7', { n: 6, r: [0, 25, 0] })),
    mirror(sphere(0.86, 0.6, 0.6, 0.7, 0.12, 0.44, '#5B93C7', { n: 6, r: [0, -20, -28] })),
    mirror(sphere(0.62, 1.14, 1.1, 0.18, 0.18, 0.1, 'white', { n: 6, r: [0, 55, 0] }), sphere(0.66, 1.17, 1.14, 0.09, 0.09, 0.06, 'black', { n: 5, r: [0, 55, 0] })),
    mirror(ring(3, 0, (x, z, a, i) => sphere(0.8, 0.98, -0.1 + i * 0.36, 0.16, 0.16, 0.1, 'glass', { n: 5, e: 0.9, r: [0, 90, 0] }))),
    // blowhole
    cyl(0, 1.62, 0.7, 0.14, 0.1, 0.14, '#5B93C7', { n: 6 }),
    sphere(0, 1.78, 0.7, 0.26, 0.2, 0.26, 'white', { n: 6, g: 1, anim: 'bob', sp: 0.5, amp: 0.06, pv: [0, 1.78, 0.7] }), sphere(0.08, 1.96, 0.66, 0.16, 0.14, 0.16, 'white', { n: 5, g: 1, pv: [0, 1.78, 0.7] }),
  ) },
  { id: 'grand_saucer', name: 'The Grand Saucer', desc: 'Sixty-four berths, nine restaurants and a captain who waves. The classic.', unlock: 14, seats: 64, scale: 1, parts: flat(
    ring(4, 0.95, (x, z, a) => [cyl(x * 0.7, 0.62, z * 0.7, 0.1, 0.68, 0.1, 'metal', { n: 5, r: [150, a, 0] }), cyl(x * 1.08, 0, z * 1.08, 0.34, 0.06, 0.34, 'dark', { n: 6 })], 45),
    dome(0, 0.92, 0, 2.3, 0.5, 2.3, 'grey', { n: 14, r: [180, 0, 0] }),
    cyl(0, 0.44, 0, 0.9, 0.06, 0.9, 'orange', { n: 10, e: 1 }),
    cyl(0, 0.9, 0, 3.1, 0.2, 3.1, 'white', { n: 20, taper: 0.12 }),
    torus(0, 0.86, 0, 3.12, 0.1, 3.12, 'red', { n: 20 }),
    ring(10, 1.34, (x, z) => sphere(x, 1.06, z, 0.15, 0.1, 0.15, 'yellow', { n: 5, e: 1 }), 18),
    cyl(0, 1.1, 0, 2.1, 0.3, 2.1, 'glass', { n: 14, e: 0.9 }),
    cyl(0, 1.4, 0, 2.3, 0.08, 2.3, 'white', { n: 14 }),
    dome(0, 1.48, 0, 1.5, 0.5, 1.5, 'teal', { n: 12 }),
    cyl(0, 1.48, 0, 1.56, 0.1, 1.56, 'glass', { n: 12, e: 0.9 }),
    cyl(0, 1.94, 0, 0.05, 0.4, 0.05, 'metal', { n: 4 }),
    sphere(0, 2.3, 0, 0.16, 0.16, 0.16, 'red', { n: 6, e: 1, anim: 'pulse', sp: 1.2, amp: 0.3 }),
    torus(0, 2.0, 0, 0.6, 0.05, 0.6, 'yellow', { n: 10, e: 1, r: [18, 0, 0], anim: 'spin', sp: 60, pv: [0, 2.02, 0] }),
  ) },
];

export default { ships };
