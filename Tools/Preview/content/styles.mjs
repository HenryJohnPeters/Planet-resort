// Planet Resort — colour schemes, architectural themes and path styles.
import { box, cyl, cone, sphere, torus, pyr, flat, mirror, grp } from './lib.mjs';

const variants = [
  { id: 'coral', name: 'Coral Reef', primary: '#FFF7E8', secondary: '#5EC4C9', roof: '#FF7F66', accent: '#FFC94A' },
  { id: 'lagoon', name: 'Blue Lagoon', primary: '#F2FBFF', secondary: '#FF9F6B', roof: '#2EC4B6', accent: '#FFE066' },
  { id: 'sunset', name: 'Sunset Sorbet', primary: '#FFE8D1', secondary: '#C9618F', roof: '#F28B50', accent: '#FFD166' },
  { id: 'mint', name: 'Mint Julep', primary: '#F4FFF8', secondary: '#F7A072', roof: '#6BCB9A', accent: '#FFE08A' },
  { id: 'bubblegum', name: 'Bubblegum Pop', primary: '#FFF0F6', secondary: '#7BC8F6', roof: '#FF7EB6', accent: '#FFF07C' },
  { id: 'lavender', name: 'Lavender Haze', primary: '#F6F0FF', secondary: '#F2A6C2', roof: '#9B7EDE', accent: '#FFD97D' },
  { id: 'nautical', name: 'Ahoy Sailor', primary: '#FFFFFF', secondary: '#E94F4F', roof: '#2F5D9B', accent: '#FFD23F' },
  { id: 'jungle', name: 'Jungle Lodge', primary: '#F3E9D2', secondary: '#D98E3F', roof: '#3F8F6B', accent: '#F2C14E' },
  { id: 'terracotta', name: 'Terracotta Siesta', primary: '#F7E3C8', secondary: '#4C9F9B', roof: '#C8643C', accent: '#F6C85F' },
  { id: 'lemon', name: 'Lemon Fizz', primary: '#FFFBE0', secondary: '#5DB7DE', roof: '#FFD23F', accent: '#FF8A5B' },
  { id: 'moonbase', name: 'Moonbase Chic', primary: '#ECEFF4', secondary: '#8FA3BF', roof: '#5E6C84', accent: '#FF6B6B' },
  { id: 'midnight', name: 'Midnight Luxe', primary: '#454A6B', secondary: '#E8C36A', roof: '#2A2D45', accent: '#7DF9FF' },
  // Cosmetic packs (see Game/App/Monetisation.cs). Extras only: everything above is free.
  { id: 'synthwave', name: 'Synthwave Sunset', primary: '#3B2A5E', secondary: '#FF6AD5', roof: '#231942', accent: '#FFD166', pack: 'neon_nights' },
  { id: 'arcade', name: 'Arcade Glow', primary: '#1F2540', secondary: '#39E5C8', roof: '#F9357A', accent: '#F9F871', pack: 'neon_nights' },
  { id: 'laser', name: 'Laser Lemon', primary: '#2C2F3F', secondary: '#B8FF4F', roof: '#6A4CFF', accent: '#FF5DA2', pack: 'neon_nights' },
  { id: 'amethyst', name: 'Amethyst Frost', primary: '#F3EEFF', secondary: '#B79CF2', roof: '#7A5CC9', accent: '#9BF6FF', pack: 'crystal_coast' },
  { id: 'aurora', name: 'Aurora Ice', primary: '#EEFBFF', secondary: '#7DE3D0', roof: '#5AA9E6', accent: '#F7AEF8', pack: 'crystal_coast' },
  { id: 'rosequartz', name: 'Rose Quartz', primary: '#FFF4F7', secondary: '#F4A6C0', roof: '#D98BB0', accent: '#C3B3FF', pack: 'crystal_coast' },
  // The First Class collection (Core/Save/FirstClass.cs): only with the full game.
  { id: 'champagne', name: 'Champagne Gold', primary: '#FFF8E8', secondary: '#B8892B', roof: '#D4AF37', accent: '#FFFDF5', pack: 'first_class' },
  { id: 'platinum', name: 'Platinum Lounge', primary: '#F2F4F7', secondary: '#AEB7C4', roof: '#3C4658', accent: '#E8C36A', pack: 'first_class' },
  { id: 'velvet', name: 'Velvet Rope', primary: '#FFF1F1', secondary: '#C9A227', roof: '#7B1E3A', accent: '#F7D774', pack: 'first_class' },
  { id: 'starliner', name: 'Starliner Navy', primary: '#FFFFFF', secondary: '#1D3557', roof: '#C1121F', accent: '#E9C46A', pack: 'first_class' },
];

// Ornament positions are normalised by ModelBuilder: x,z in [-1,1] of the half-footprint and y in BUILDING
// HEIGHTS. So a part can only start on the ground (y = 0) or float relative to the roof (y ≈ 1.07);
// nothing may be stacked at an absolute height. Ground ornaments are therefore built from nested shapes
// that all start at y = 0 (a short wide sleeve around a taller thin core). They flank the entrance at
// |x| 0.76, z 0.64 — on the rim of a circular footprint and inside the front corners of a rectangle.
const FX = 0.76, FZ = 0.64;
const themes = [
  { id: 'classic', name: 'Classic Resort', desc: 'Whitewash, warm wood and good intentions.', unlock: 1,
    ornaments: flat(mirror(cyl(FX, 0, FZ, 0.3, 0.14, 0.3, 'stone', { n: 6 }), sphere(FX, 0, FZ, 0.26, 0.44, 0.26, 'leaf', { n: 6, sway: 0.3 }))) },
  { id: 'tiki', name: 'Tiki Lagoon', desc: 'Bamboo, thatch and torches. Fire insurance sold separately.', unlock: 4,
    trim: '#F0DCA8', wood: '#8B5A2B', stone: '#C2A878', metal: '#B8824A', glass: '#FFD27A', light: '#FFB347',
    ornaments: flat(mirror(cyl(FX, 0, FZ, 0.26, 0.1, 0.26, 'trim', { n: 6 }), cyl(FX, 0, FZ, 0.16, 0.6, 0.16, 'wood', { n: 6 }),
      cyl(FX, 0, FZ, 0.14, 0.84, 0.14, 'orange', { n: 5, taper: 0.5, e: 1, anim: 'pulse', sp: 2, amp: 0.06 }))) },
  { id: 'neon', name: 'Neon Nights', desc: 'Every surface glows. Sunglasses recommended after dark.', unlock: 7,
    trim: '#3A3F5C', wood: '#4A3F6B', stone: '#34384F', metal: '#6C7BA8', glass: '#7DF9FF', light: '#FF4FD8',
    ornaments: flat(mirror(box(FX, 0, FZ, 0.14, 0.7, 0.14, 'trim'), box(FX, 0, FZ, 0.17, 0.52, 0.08, 'light', { e: 1 }), box(FX, 0, FZ, 0.08, 0.6, 0.17, 'glass', { e: 1 })),
      torus(0, 1.07, 0, 0.7, 0.06, 0.7, 'glass', { n: 12, e: 1, r: [14, 0, 0], anim: 'spin', sp: 45 })) },
  { id: 'crystal', name: 'Crystal Coast', desc: 'Frosted glass and levitating gemstones. Extremely tasteful, mildly radioactive.', unlock: 10,
    trim: '#EEF6FF', wood: '#A9B9DB', stone: '#CBD8EC', metal: '#B8C4E0', glass: '#C3B3FF', light: '#9BF6FF',
    ornaments: flat(mirror(pyr(FX, 0, FZ, 0.2, 0.62, 0.2, 'glass', { e: 0.8, r: [0, 20, 0] }), pyr(FX, 0, FZ, 0.16, 0.4, 0.16, 'light', { e: 0.8, r: [0, 50, -24] })),
      grp(1, [0, 1.08, 0], { anim: 'bob', sp: 0.3, amp: 0.05 }, pyr(0, 1.08, 0, 0.24, 0.36, 0.24, 'glass', { e: 0.9 }), pyr(0, 1.08, 0, 0.24, 0.22, 0.24, 'light', { e: 0.9, r: [180, 0, 0] }))) },
  { id: 'rocket', name: 'Retro Rocket', desc: 'The future, as imagined in 1957. Chrome fins on everything.', unlock: 13,
    trim: '#F5F0E1', wood: '#D9534F', stone: '#D8D3C4', metal: '#E6E9EF', glass: '#9EE7FF', light: '#FFD23F',
    ornaments: flat(mirror(cone(FX, 0, FZ, 0.34, 0.24, 0.34, 'wood', { n: 3 }), cyl(FX, 0, FZ, 0.19, 0.5, 0.19, 'trim', { n: 6, taper: 0.3 }),
      cone(FX, 0, FZ, 0.17, 0.8, 0.17, 'wood', { n: 6 })),
      grp(1, [0, 1.1, 0], { anim: 'spin', sp: 60 }, sphere(0.4, 1.1, 0, 0.18, 0.18, 0.18, 'metal', { n: 6 }), cyl(0.4, 1.1, 0, 0.02, 0.3, 0.02, 'light', { n: 4, e: 1, r: [0, 0, -40] }))) },
  // Pack-exclusive themes: purely cosmetic (no district totem), usable as soon as the pack is owned.
  { id: 'synth', name: 'Synthwave Strip', desc: 'Hot pink grids and chrome palms. It is always 1986 somewhere.', unlock: 1, pack: 'neon_nights',
    trim: '#2B1E4F', wood: '#5A2A82', stone: '#241A44', metal: '#C9B6FF', glass: '#FF7AE0', light: '#39E5C8',
    ornaments: flat(mirror(cone(FX, 0, FZ, 0.3, 0.9, 0.3, 'light', { n: 4, e: 1 }), cyl(FX, 0, FZ, 0.36, 0.08, 0.36, 'trim', { n: 6 })),
      grp(1, [0, 1.08, 0], { anim: 'spin', sp: 30 }, pyr(0, 1.08, 0, 0.5, 0.4, 0.5, 'glass', { e: 1 }), torus(0, 1.08, 0, 0.8, 0.05, 0.8, 'light', { n: 10, e: 1 }))) },
  { id: 'aurora', name: 'Aurora Glass', desc: 'Frosted panes that shimmer green and violet. Window cleaners charge triple.', unlock: 1, pack: 'crystal_coast',
    trim: '#F4FBFF', wood: '#BFE3EC', stone: '#DCEFF5', metal: '#CFE0F2', glass: '#8EF0C8', light: '#C9A7FF',
    ornaments: flat(mirror(cyl(FX, 0, FZ, 0.14, 0.76, 0.14, 'glass', { n: 6, taper: 0.6, e: 0.9 }), sphere(FX, 0, FZ, 0.3, 0.2, 0.3, 'trim', { n: 6 })),
      grp(1, [0, 1.08, 0], { anim: 'bob', sp: 0.25, amp: 0.06 }, sphere(0, 1.08, 0, 0.3, 0.3, 0.3, 'glass', { n: 6, e: 1 }), torus(0, 1.08, 0, 0.56, 0.05, 0.56, 'light', { n: 10, e: 1, r: [20, 0, 0] }))) },
  // First Class: marble columns with gilt finials and lamps, a gold dome and a slow ring of lights on the roof.
  { id: 'grand', name: 'Grand Hotel', desc: 'Marble, gilt and a doorman who remembers your name. Tipping is mandatory.', unlock: 1, pack: 'first_class',
    trim: '#FFF8EC', wood: '#6B2E3A', stone: '#EFE6D2', metal: '#D4AF37', glass: '#FFE9A8', light: '#FFD27A',
    ornaments: flat(mirror(cyl(FX, 0, FZ, 0.3, 0.1, 0.3, 'stone', { n: 8 }), cyl(FX, 0, FZ, 0.15, 0.68, 0.15, 'trim', { n: 8 }),
      cyl(FX, 0, FZ, 0.12, 0.8, 0.12, 'metal', { n: 8, taper: 0.5 }), sphere(FX, 0, FZ, 0.09, 0.9, 0.09, 'light', { n: 6, e: 1 })),
      sphere(0, 1.04, 0, 0.36, 0.24, 0.36, 'metal', { n: 8 }), cyl(0, 1.04, 0, 0.03, 0.46, 0.03, 'metal', { n: 4 }),
      grp(1, [0, 1.06, 0], { anim: 'spin', sp: 12 }, torus(0, 1.06, 0, 0.62, 0.04, 0.62, 'light', { n: 12, e: 0.9 }))) },
];

const paths = [
  { id: 'sand', name: 'Sandy Path', color: '#EBD9A8', edge: '#D9C48C', width: 0.8, unlock: 1, cost: 4, speed: 1 },
  { id: 'boardwalk', name: 'Boardwalk', color: '#C99B6B', edge: '#A97C50', width: 0.9, unlock: 3, cost: 7, speed: 1.05 },
  { id: 'cobble', name: 'Cobbled Promenade', color: '#CFCAC2', edge: '#A9A39B', width: 1.0, unlock: 6, cost: 10, speed: 1.12 },
  { id: 'neon', name: 'Glideway', color: '#3A3F5C', edge: '#7DF9FF', width: 1.0, unlock: 11, cost: 16, speed: 1.25 },
];

export default { variants, themes, paths };
