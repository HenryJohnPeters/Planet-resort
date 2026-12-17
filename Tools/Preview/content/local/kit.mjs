// Helpers for the local-speciality modules: one file per planet, each a list of things only that planet sells.
// Facilities follow buildings.mjs (they take the player's colour scheme); decorations and plants follow
// decorations.mjs (fixed colours). Budgets: facilities ≤ 45 parts / 1800 triangles, decorations ≤ 12 / 350.
import { flat, scaled } from '../lib.mjs';

const SHAPES = ['box', 'cyl', 'cone', 'sphere', 'dome', 'torus', 'roof', 'disc', 'pyramid'];
/** A stray value in a part list would otherwise become a default unit box at the origin. */
function checked(id, parts) {
  parts.forEach((q, i) => {
    const ok = q && SHAPES.includes(q.s) && Array.isArray(q.p) && q.p.length === 3 && Array.isArray(q.sc) && q.sc.length === 3;
    if (!ok) throw new Error(`${id}: part ${i} is not a part: ${JSON.stringify(q)}`);
  });
  return parts;
}

export function local(planet) {
  const list = [];
  const own = id => {
    if (!id.startsWith(planet + '_')) throw new Error(`local item '${id}' must start with '${planet}_'`);
    if (list.some(d => d.id === id)) throw new Error(`duplicate local item '${id}'`);
  };
  /** A facility: stay | food | pool | spa | shop | night | ride | future | landmark. */
  function F(id, name, cat, icon, desc, stats, ...parts) {
    own(id);
    list.push({ id, name, cat, icon, desc, planet, ...stats, parts: checked(id, flat(parts)) });
  }
  /** A decoration or plant: deco | nature. stats.k (optional) shrinks a model authored at hero size. */
  function D(id, name, cat, icon, desc, stats, ...parts) {
    own(id);
    const { k = 1, ...rest } = stats;
    const r2 = v => Math.round(v * 100) / 100;
    if (rest.w) rest.w = r2(rest.w * k);
    if (rest.d) rest.d = r2(rest.d * k);
    list.push({ id, name, cat, icon, desc, planet, tint: false, ...rest, parts: checked(id, k === 1 ? flat(parts) : scaled(k, parts)) });
  }
  return { F, D, list };
}
