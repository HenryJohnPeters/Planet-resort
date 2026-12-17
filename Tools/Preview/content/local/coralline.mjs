// Coralline Reach — local specialities. An ancient reef that drifted up into an aqua sky: coral pink, peach and
// cream, branch coral, purple sea fans, anemones, brain coral, glowing pearls and starfish with opinions.
import { box, cyl, cone, sphere, dome, torus, roof, pyr, ring, lvl, grp, mirror, shift, beam, win, winX, door, lamp, parasol, lounger, bush } from '../lib.mjs';
import { local } from './kit.mjs';

const { F, D, list } = local('coralline');
const CORAL = '#FF7A66', CORAL2 = '#FF9A80', CORAL3 = '#E8806E', TIP = '#FFD3C4', PEACH = '#FFC6A8', CREAM = '#FFF2E4';
const SHELL = '#F6D3BF', SHELL2 = '#E9A98E', LIP = '#FF9CB0', LIP2 = '#F2708F', NACRE = '#F4E6F6', PEARL = '#FFF6FB';
const FAN = '#9B4FC4', FAN2 = '#D96BC8', FAN3 = '#B57EE0', FANSTEM = '#7A3E96', ANEM = '#FF9CCB', ANEM2 = '#D9609E';
const BRAIN = '#F29E7E', BRAIN2 = '#D9786A', AQUA = '#4FF2E4', DEEP = '#08869A', SAND = '#F7DCC8', INK = '#2A2433';
const SUB = '#FF8A5C', SUB2 = '#E8663E';

// ---- rotate a set of parts rigidly about a pivot (Unity Euler order: R = Ry * Rx * Rz)
const D2R = Math.PI / 180, r3 = v => Math.round(v * 1000) / 1000;
const mx = a => { const c = Math.cos(a * D2R), s = Math.sin(a * D2R); return [[1, 0, 0], [0, c, -s], [0, s, c]]; };
const my = a => { const c = Math.cos(a * D2R), s = Math.sin(a * D2R); return [[c, 0, s], [0, 1, 0], [-s, 0, c]]; };
const mz = a => { const c = Math.cos(a * D2R), s = Math.sin(a * D2R); return [[c, -s, 0], [s, c, 0], [0, 0, 1]]; };
const mm = (A, B) => A.map(row => [0, 1, 2].map(j => row[0] * B[0][j] + row[1] * B[1][j] + row[2] * B[2][j]));
const mv = (A, v) => A.map(row => row[0] * v[0] + row[1] * v[1] + row[2] * v[2]);
const eul = ([x, y, z]) => mm(my(y), mm(mx(x), mz(z)));
const toEul = M => {
  const x = Math.asin(Math.max(-1, Math.min(1, -M[1][2])));
  const [y, z] = Math.abs(Math.cos(x)) > 1e-6 ? [Math.atan2(M[0][2], M[2][2]), Math.atan2(M[1][0], M[1][1])] : [Math.atan2(-M[2][0], M[0][0]), 0];
  return [x, y, z].map(v => Math.round(v / D2R * 100) / 100);
};
const xf = (pv, r, ...parts) => {
  const R = eul(r);
  const at = q => { const d = mv(R, [q[0] - pv[0], q[1] - pv[1], q[2] - pv[2]]); return [r3(pv[0] + d[0]), r3(pv[1] + d[1]), r3(pv[2] + d[2])]; };
  return parts.flat(Infinity).map(p => ({ ...p, p: at(p.p), r: toEul(mm(R, eul(p.r || [0, 0, 0]))), ...(p.pv ? { pv: at(p.pv) } : {}) }));
};

/** A sphere placed by its centre, rotated about that centre. */
const ell = (cx, cy, cz, w, h, d, c, r, o = {}) => xf([cx, cy, cz], r, sphere(cx, cy - h / 2, cz, w, h, d, c, o));
/** Euler angles for a disc that faces direction a (degrees) and is spun t degrees about its own axis. */
const discR = (a, t) => toEul(mm(eul([0, a, 0]), mm(eul([90, 0, 0]), eul([0, t, 0]))));
/** A clump of branch coral: three forked tapering branches and one glowing tip. */
const coral = (x, y, z, s = 1, c = CORAL, c2 = CORAL2) => [
  cyl(x, y, z, 0.12 * s, 0.6 * s, 0.12 * s, c, { n: 4, taper: 0.5, r: [0, 0, 14], sway: 0.2 }),
  cyl(x, y, z, 0.1 * s, 0.46 * s, 0.1 * s, c2, { n: 4, taper: 0.5, r: [24, 40, -20], sway: 0.2 }),
  sphere(x - 0.15 * s, y + 0.56 * s, z, 0.12 * s, 0.12 * s, 0.12 * s, TIP, { n: 4, e: 0.6 }),
];
/** A pearl lamp: slim post, glowing pearl. */
const pearlLamp = (x, y, z, h = 0.56) => [cyl(x, y, z, 0.05, h, 0.05, 'trim', { n: 4 }), sphere(x, y + h - 0.03, z, 0.17, 0.17, 0.17, PEARL, { n: 6, e: 1 })];
/** A sea anemone: soft dome with a crown of glowing tentacles. */
const anemone = (x, y, z, s = 1) => [
  sphere(x, y - 0.05 * s, z, 0.34 * s, 0.24 * s, 0.34 * s, ANEM2, { n: 5 }),
  ring(4, 0.001, (dx, dz, a) => cyl(x, y + 0.08 * s, z, 0.07 * s, 0.28 * s, 0.07 * s, ANEM, { n: 3, taper: 0.5, r: [28, a + 45, 0], sway: 0.8, e: 0.3 })),
];

// =============================================================================================== FACILITIES

{
  // A spinning-top body whorl with a knobbed shoulder, a short stepped spire, and a big pink aperture on the
  // front whose lip flares out to one side; the way in glows at the bottom of it.
  const Z = -0.12, SH = 1.7;
  const lowR = y => 0.4 + 0.65 * (y - 0.05) / 1.65;
  const port = (a, y, rad, tilt) => {
    const s = Math.sin(a * D2R), c = Math.cos(a * D2R);
    return cyl(rad * s, y, Z + rad * c, 0.26, 0.07, 0.26, 'glass', { n: 8, e: 0.85, r: [90 + tilt, a, 0] });
  };
  const lowPort = (a, y) => port(a, y, lowR(y) - 0.02, 22);
  const whorls = [[1.95, 1.56, 0.4, 0.3], [2.3, 1.1, 0.34, 0.32], [2.58, 0.72, 0.28, 0.36]];
  F('coralline_conch_hotel', 'Conch Shell Hotel', 'stay', 'hotel', 'Rooms spiral up a giant conch, every one with a porthole. Put an ear to the wall and you can hear the sea, or at least the guests next door.',
    { cost: 27000, upkeep: 660, unlock: 12, shape: 'circle', w: 3.4, capacity: 36, price: 330, need: 'rest', satisfy: 100, activity: 'sleep', staff: 3, appeal: 3.5 },
    cyl(0, 0, 0, 3.3, 0.1, 3.3, 'stone', { n: 16 }),
    cyl(0, SH, Z, 2.1, SH - 0.05, 2.1, 'primary', { n: 10, taper: 0.62, r: [180, 0, 0] }),
    sphere(0, SH - 0.36, Z, 2.22, 0.72, 2.22, 'primary', { n: 10 }),
    whorls.map(([y, w, h, t], i) => cyl(0.05 * i, y, Z - 0.03 * i, w, h, w, 'primary', { n: 10, taper: t, r: [0, i * 17, 0] })),
    cone(0.12, 2.84, Z - 0.08, 0.46, 0.5, 0.46, 'primary', { n: 8 }),
    ring(8, 1.02, (x, z, a) => cone(x, SH - 0.12, z + Z, 0.26, 0.5, 0.26, 'roof', { n: 4, r: [44, a, 0] }), 22.5),
    // the aperture and its flared lip
    ell(0.86, 1.08, 0.3, 1.1, 2.0, 0.22, LIP, [0, 24, -34], { n: 8 }),
    ell(0.3, 0.84, 0.6, 0.62, 1.44, 0.3, LIP2, [0, 22, -8], { n: 7 }),
    box(0.27, 0.1, 0.72, 0.3, 0.52, 0.05, 'light', { e: 0.9, r: [0, 22, 0] }),
    [[-75, 0.9], [-35, 0.75], [-125, 1.1], [-40, 1.35]].map(([a, y]) => lowPort(a, y)),
    port(-30, 2.1, 0.64, -20), port(40, 2.14, 0.64, -20), port(-10, 2.44, 0.45, -24),
    sphere(0.12, 3.3, Z - 0.08, 0.24, 0.24, 0.24, PEARL, { n: 6, e: 1 }),
    // pearl lamps, coral and brain coral round the plaza
    pearlLamp(-0.62, 0.1, 1.3), pearlLamp(0.62, 0.1, 1.32),
    coral(-1.25, 0.1, 0.55, 1.0), coral(1.2, 0.1, -0.9, 0.9, CORAL3, CORAL),
    lvl(2, pearlLamp(-1.38, 0.1, -0.5), lowPort(160, 1.0), port(-100, 2.06, 0.62, -20)),
    lvl(3, torus(0, SH - 0.02, Z, 2.24, 0.07, 2.24, PEARL, { n: 12, e: 1 }), cyl(0.12, 3.5, Z - 0.08, 0.03, 0.4, 0.03, 'metal', { n: 4 }),
      box(0.24, 3.76, Z - 0.08, 0.22, 0.14, 0.02, 'accent', { anim: 'sway', sp: 0.7, amp: 0.06 })),
  );
}

{
  // The lid is modelled shut, then swung open about the hinge at the back.
  const H = [0, 0.52, -1.12], OPEN = -64;
  const valve = (up, c) => [
    dome(0, 0.52, 0, 2.6, 0.5, 2.3, c, { n: 10, ...(up ? {} : { r: [180, 0, 0] }) }),
    [-0.66, 0, 0.66].map(x => {
      const k = Math.sqrt(1 - (x / 1.3) ** 2);
      return dome(x, 0.52, 0, 0.32, 0.5 * k + 0.04, 2.3 * k, SHELL2, { n: 6, ...(up ? {} : { r: [180, 0, 0] }) });
    }),
  ];
  F('coralline_giant_clam', 'The Giant Clam', 'food', 'set_meal', 'Dinner inside an enormous clam, lit by a pearl the size of a sofa. The clam is very understanding about it and only closes at closing time.',
    { cost: 23000, upkeep: 570, unlock: 13, shape: 'circle', w: 3.2, capacity: 34, visit: 22, price: 60, need: 'food', satisfy: 100, activity: 'eat', staff: 3, appeal: 3.5 },
    cyl(0, 0, 0, 3.12, 0.08, 3.12, 'stone', { n: 16 }),
    valve(false, 'primary'),
    torus(0, 0.44, 0, 2.62, 0.16, 2.32, 'secondary', { n: 12 }),
    xf(H, [OPEN, 0, 0], valve(true, 'primary'), torus(0, 0.48, 0, 2.62, 0.14, 2.32, 'secondary', { n: 12 })),
    // the pearl lamp and the tables
    cyl(0, 0.52, -0.5, 0.36, 0.14, 0.36, SHELL2, { n: 6 }),
    sphere(0, 0.62, -0.5, 0.62, 0.62, 0.62, PEARL, { n: 8, e: 1, anim: 'pulse', sp: 0.4, amp: 0.04 }),
    [[-0.62, 0.22], [0.62, 0.22], [0, 0.62]].map(([x, z]) => cyl(x, 0.52, z, 0.34, 0.22, 0.34, 'white', { n: 6, taper: 0.2 })),
    box(0, 0.08, 1.24, 0.7, 0.2, 0.3, 'stone'),
    // reef garden around it
    coral(-1.28, 0.08, 0.55, 1.0), coral(1.25, 0.08, 0.6, 0.9, CORAL3, CORAL),
    anemone(0.85, 0.08, 1.12, 0.9),
    dome(-0.8, 0.06, 1.14, 0.46, 0.24, 0.42, BRAIN, { n: 6 }),
    pearlLamp(-0.5, 0.08, 1.38, 0.5), pearlLamp(0.5, 0.08, 1.38, 0.5),
    lvl(2, [[-0.62, 0.22], [0.62, 0.22], [0, 0.62]].map(([x, z]) => sphere(x, 0.74, z, 0.08, 0.1, 0.08, 'light', { n: 4, e: 1 }))),
    lvl(3, xf(H, [OPEN, 0, 0], ring(5, 1.14, (x, z) => sphere(x * 1.1, 0.5, z, 0.12, 0.12, 0.12, PEARL, { n: 4, e: 1 }), 90, 180)),
      coral(-1.0, 0.08, -0.95, 0.8, FAN, FAN2)),
  );
}

{
  // Dock deck on pilings with a moon pool; the submarine bobs in it as one group.
  const S = [0, 0.1, 0.08];
  F('coralline_submarine', 'Reef Submarine', 'ride', 'scuba_diving', 'A bright little submarine that shows guests the reef from the inside. The portholes are cleaned daily; the fish do the outside for free.',
    { cost: 25000, upkeep: 620, unlock: 14, shape: 'circle', w: 3.2, capacity: 24, visit: 18, price: 50, need: 'fun', satisfy: 98, activity: 'ride', water: true, staff: 2, appeal: 2.5 },
    ring(4, 1.25, (x, z) => cyl(x, -0.42, z, 0.14, 0.46, 0.14, 'wood', { n: 5 }), 45),
    cyl(0, 0, 0, 3.1, 0.12, 3.1, 'wood', { n: 16 }),
    torus(0, 0.02, 0, 3.14, 0.12, 3.14, 'secondary', { n: 14 }),
    cyl(0, 0.12, 0.08, 2.24, 0.012, 1.72, DEEP, { n: 12 }),
    cyl(0, 0.125, 0.08, 2.04, 0.012, 1.52, AQUA, { n: 12, e: 0.35 }),
    grp(1, [0, 0.1, 0.08], { anim: 'bob', sp: 0.35, amp: 0.05 },
      sphere(S[0], S[1] - 0.12, S[2], 1.5, 0.52, 0.52, SUB, { n: 10 }),
      cyl(0.12, S[1] + 0.28, S[2], 0.44, 0.32, 0.26, SUB, { n: 8 }),
      cyl(0.12, S[1] + 0.6, S[2], 0.48, 0.04, 0.3, CREAM, { n: 8 }),
      cyl(0.2, S[1] + 0.62, S[2], 0.04, 0.36, 0.04, 'metal', { n: 4 }),
      box(0.24, S[1] + 0.94, S[2], 0.12, 0.06, 0.06, 'metal'),
      [-0.42, -0.08, 0.26].map(x => cyl(x, S[1] + 0.14, S[2] + 0.22 * Math.sqrt(1 - (x / 0.75) ** 2) + 0.02, 0.15, 0.05, 0.15, 'glass', { n: 8, e: 0.85, r: [90, 0, 0] })),
      box(-0.72, S[1] + 0.12, S[2], 0.2, 0.04, 0.46, SUB2),
      box(-0.72, S[1] - 0.04, S[2], 0.2, 0.36, 0.04, SUB2),
      cyl(-0.8, S[1] + 0.14, S[2], 0.2, 0.04, 0.2, 'metal', { n: 5, r: [0, 0, 90] }),
      sphere(0.72, S[1] + 0.08, S[2], 0.1, 0.1, 0.1, 'light', { n: 4, e: 1 })),
    // ticket kiosk with a shell roof, gangway, bollards and a life ring
    cyl(-0.84, 0.12, -0.84, 0.5, 0.5, 0.5, 'primary', { n: 8 }),
    cone(-0.84, 0.62, -0.84, 0.68, 0.36, 0.68, 'roof', { n: 8 }),
    box(-0.7, 0.3, -0.62, 0.2, 0.16, 0.05, 'glass', { e: 0.85, r: [0, 35, 0] }),
    box(0.34, 0.12, 0.78, 0.26, 0.04, 0.6, 'wood'),
    [[1.1, 0.7], [-1.15, 0.6]].map(([x, z]) => cyl(x, 0.12, z, 0.1, 0.14, 0.1, 'dark', { n: 5 })),
    torus(1.2, 0.12, -0.45, 0.34, 0.08, 0.34, 'red', { n: 8, r: [0, 0, 70] }),
    coral(1.0, 0.12, -0.95, 0.8), pearlLamp(-0.6, 0.12, 1.25, 0.5), pearlLamp(0.95, 0.12, 1.0, 0.5),
    lvl(2, cyl(-0.84, 0.96, -0.84, 0.03, 0.4, 0.03, 'metal', { n: 4 }), box(-0.72, 1.22, -0.84, 0.22, 0.14, 0.02, 'accent', { anim: 'sway', sp: 0.7, amp: 0.06 }),
      anemone(-1.3, 0.12, 0.2, 0.7)),
    lvl(3, [[0.3, 0.2, 2], [-0.3, 0.45, 3], [0.05, 0.3, 4]].map(([x, dz, g]) => sphere(x, 0.2, S[2] + 0.36 + dz * 0.3, 0.1, 0.1, 0.1, '#DFFBFF', { n: 4, e: 0.5, g, anim: 'bob', sp: 0.5 + g * 0.1, amp: 0.1, pv: [x, 0.2, S[2]] }))),
  );
}

{
  // Each jellyfish lantern: glowing bell, frilled mouth, three trailing tentacles; each bobs on its own.
  const jelly = (x, y, z, s, c, c2, g, sp) => grp(g, [x, y, z], { anim: 'bob', sp, amp: 0.12 },
    dome(x, y, z, 0.9 * s, 0.62 * s, 0.9 * s, c, { n: 8, e: 0.75 }),
    cone(x, y + 0.02, z, 0.62 * s, 0.3 * s, 0.62 * s, c2, { n: 8, e: 0.9, r: [180, 0, 0] }),
    ring(2, 0.24 * s, (dx, dz) => cone(x + dx, y + 0.02, z + dz, 0.08 * s, 0.85 * s, 0.08 * s, c2, { n: 4, e: 0.7, r: [180, 0, 0] }), 60));
  F('coralline_jelly_lounge', 'Jellyfish Lounge', 'night', 'nightlife', 'Dance all night under giant glowing jellyfish. They are lanterns, mostly, and they have never once stung a DJ who took requests.',
    { cost: 34000, upkeep: 820, unlock: 16, shape: 'circle', w: 3.6, capacity: 44, visit: 24, price: 54, need: 'fun', satisfy: 100, activity: 'dance', show: true, outdoor: true, night: true, staff: 3, appeal: 3.5,
      stand: [0, 0.3, 0.85, 0.65], look: [0, -1.4] },
    cyl(0, 0, 0, 3.5, 0.1, 3.5, 'dark', { n: 18 }),
    torus(0, 0.04, 0, 3.4, 0.08, 3.4, 'accent', { n: 18, e: 0.8 }),
    cyl(0, 0.1, 0.25, 2.3, 0.02, 2.3, '#1E7F9C', { n: 12, e: 0.5 }),
    cyl(0, 0.12, 0.25, 1.5, 0.02, 1.5, '#FF7FB8', { n: 12, e: 0.8 }),
    cyl(0, 0.14, 0.25, 0.7, 0.02, 0.7, AQUA, { n: 10, e: 1, anim: 'pulse', sp: 1, amp: 0.15 }),
    // brain-coral DJ booth and two shell speakers
    dome(0, 0.1, -1.32, 1.1, 0.62, 0.62, BRAIN, { n: 8 }),
    box(0, 0.2, -1.04, 0.84, 0.12, 0.04, AQUA, { e: 1 }),
    box(0, 0.7, -1.3, 0.6, 0.04, 0.24, 'black'),
    mirror(cyl(1.12, 0.1, -0.94, 0.42, 0.9, 0.42, 'secondary', { n: 6, taper: 0.5 })),
    // the jellies
    jelly(-0.95, 1.7, 0.6, 1.0, '#FF9CD6', '#FFD1EE', 1, 0.32),
    jelly(0.95, 1.95, 0.45, 1.1, '#8FF5FF', '#D6FBFF', 2, 0.27),
    jelly(-0.55, 2.3, -0.75, 1.2, '#C9A2FF', '#EBDDFF', 3, 0.22),
    jelly(0.7, 1.55, -0.55, 0.8, '#FFC27A', '#FFE6C4', 4, 0.38),
    // reef edging
    coral(-1.42, 0.1, -0.5, 0.8), coral(1.4, 0.1, 0.55, 0.7, CORAL3, CORAL),
    lvl(2, pearlLamp(-1.15, 0.1, 1.0, 0.6), pearlLamp(1.15, 0.1, 1.0, 0.6)),
    lvl(3, jelly(0.05, 2.3, 1.0, 0.68, '#9CFFC9', '#DDFFEE', 5, 0.3)),
  );
}

// =============================================================================================== DECORATIONS

{
  /** One fan: short stem and a thin disc facing direction a (degrees); `back` adds a darker spun copy behind it
   *  for a ragged two-tone edge; dark veins fan out across the front. */
  const fan = (x, z, a, w, h, c, veins, back) => {
    const s = Math.sin(a * D2R), co = Math.cos(a * D2R), y0 = 0.16 + h * 0.42;
    return [
      cyl(x, 0, z, 0.06, 0.26, 0.06, FANSTEM, { n: 4, sway: 0.3 }),
      cyl(x - s * 0.02, y0, z - co * 0.02, w, 0.04, h, c, { n: 7, r: discR(a, 0), sway: 0.45 }),
      back ? [cyl(x - s * 0.045, y0 + 0.02, z - co * 0.045, w * 1.06, 0.03, h * 1.06, back, { n: 6, r: discR(a, 26), sway: 0.45 })] : [],
      veins.map(t => beam('box', [x + s * 0.03, 0.2, z + co * 0.03], [x + s * 0.03 + co * Math.sin(t) * w * 0.4, y0 + h * 0.42 * Math.cos(t), z + co * 0.03 - s * Math.sin(t) * w * 0.4],
        0.025, 0.02, '#F0A6EC', { e: 0.45, sway: 0.45 })),
    ];
  };
  D('coralline_sea_fan', 'Sea Fan Coral', 'nature', 'grass', 'Purple sea fans that wave at everyone who passes. It is nothing personal; they also wave at the wind, the tide and the furniture.',
    { cost: 180, unlock: 12, shape: 'circle', w: 0.8, appeal: 2.4 },
    sphere(0, -0.08, 0, 0.62, 0.22, 0.5, '#D9907E', { n: 6 }),
    fan(-0.02, -0.08, 0, 0.74, 0.58, FAN, [-0.75, 0.75], '#6E2E96'),
    fan(0.19, 0.12, 35, 0.48, 0.42, FAN2, [], '#A8479E'),
    fan(-0.21, 0.12, -40, 0.42, 0.38, FAN3, []));
}

{
  // Stands on two of its arms, one arm on its hip, and gives your resort a long, slow look over its sunglasses.
  const C = 0.5, ORANGE = '#FF8A5C', ORANGE2 = '#FF7448';
  const arm = (deg, L, c = ORANGE) => cyl(0, C, 0, 0.3, L, 0.16, c, { n: 5, taper: 0.78, r: [0, 0, deg] });
  D('coralline_starfish', 'Opinionated Starfish', 'deco', 'star', 'Five arms, no brain and a great many opinions about your resort. The sunglasses stay on: it has seen the prices.',
    { cost: 320, unlock: 12, shape: 'circle', w: 0.9, appeal: 3 },
    cyl(0, 0, 0, 0.62, 0.09, 0.62, SAND, { n: 8 }),
    arm(0, 0.42), arm(76, 0.4, ORANGE2), arm(-108, 0.34, ORANGE2), arm(146, 0.48), arm(-146, 0.48),
    sphere(0, C - 0.22, 0, 0.46, 0.44, 0.2, ORANGE, { n: 8 }),
    mirror(sphere(0.1, C - 0.02, 0.07, 0.18, 0.13, 0.07, INK, { n: 6 })),
    box(0.1, C + 0.15, 0.1, 0.15, 0.03, 0.04, INK, { r: [0, 0, -8] }),
    box(-0.1, C + 0.19, 0.1, 0.15, 0.03, 0.04, INK, { r: [0, 0, 26] }),
    box(0.0, C - 0.16, 0.11, 0.13, 0.026, 0.03, INK, { r: [0, 0, -5] }));
}

{
  const H = [0, 0.2, -0.24];
  const shellTop = [
    dome(0, 0.2, 0.06, 0.74, 0.2, 0.6, SHELL2, { n: 8 }),
    cyl(0, 0.18, 0.06, 0.64, 0.02, 0.5, NACRE, { n: 8, e: 0.2 }),
  ];
  D('coralline_pearl', 'Pearl Oyster', 'deco', 'diamond', 'An oyster that spent forty years on one pearl and would like it noticed. It glows at night, mostly out of pride.',
    { cost: 1100, unlock: 14, shape: 'circle', w: 0.9, appeal: 4.6 },
    sphere(0, -0.08, 0.02, 0.86, 0.2, 0.8, SAND, { n: 6 }),
    dome(0, 0.22, 0.06, 0.74, 0.18, 0.6, SHELL2, { n: 8, r: [180, 0, 0] }),
    cyl(0, 0.2, 0.06, 0.64, 0.02, 0.5, NACRE, { n: 8, e: 0.2 }),
    xf(H, [-62, 0, 0], shellTop),
    sphere(0, 0.2, 0.1, 0.3, 0.3, 0.3, PEARL, { n: 7, e: 1, anim: 'pulse', sp: 0.5, amp: 0.06 }),
    coral(0.3, 0, 0.1, 0.5), dome(-0.3, -0.02, 0.16, 0.2, 0.14, 0.18, BRAIN, { n: 5 }));
}

{
  // Side-on S: tail curled round a brain-coral rock, belly, neck, head and snout; coral sprigs for a crest.
  D('coralline_seahorse', 'Coral Seahorse', 'deco', 'waves', 'A seahorse grown slowly from living coral, one polyp at a time. The sculptor meant it to be a goldfish but got carried away.',
    { cost: 2600, unlock: 16, shape: 'circle', w: 1.0, appeal: 6 },
    dome(0, 0, 0, 0.76, 0.28, 0.66, BRAIN, { n: 7 }),
    torus(-0.04, 0.44, -0.06, 0.34, 0.11, 0.34, CORAL, { n: 6, r: [90, 0, 0] }),
    beam('cyl', [0.12, 0.92, 0], [0.06, 0.5, 0], 0.26, 0.22, CORAL, { n: 5, taper: 0.55 }),
    sphere(0.15, 0.72, 0, 0.42, 0.54, 0.32, CORAL2, { n: 6 }),
    beam('cyl', [0.1, 1.08, 0], [0.0, 1.36, 0], 0.28, 0.22, CORAL, { n: 5, taper: 0.3 }),
    sphere(0.02, 1.22, 0, 0.36, 0.3, 0.26, CORAL, { n: 6 }),
    beam('cyl', [0.12, 1.37, 0], [0.42, 1.3, 0], 0.11, 0.11, CORAL, { n: 5, taper: 0.1 }),
    box(-0.02, 1.48, 0, 0.14, 0.2, 0.12, CORAL2, { taper: 1, r: [0, 45, 14] }),
    sphere(-0.06, 0.78, 0, 0.2, 0.34, 0.05, PEACH, { n: 5, r: [0, 0, 12], sway: 0.4 }),
    sphere(0.08, 1.34, 0.11, 0.07, 0.07, 0.04, INK, { n: 4 }),
    beam('cyl', [-0.08, 1.32, 0], [-0.26, 1.58, 0.04], 0.07, 0.07, CORAL3, { n: 4, taper: 0.5 }),
    sphere(-0.3, 1.56, 0.04, 0.1, 0.1, 0.1, TIP, { n: 4, e: 0.6 }));
}

export default list;
