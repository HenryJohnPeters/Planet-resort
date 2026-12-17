// Writes the art-owned content JSON (buildings, decorations, nature, local, styles, planets, ships) from the
// sources in this folder.
//
//   node Tools/Preview/content/build.mjs            refresh models/looks only; gameplay numbers already in
//                                                   the JSON (cost, price, unlock, capacity, ...) are kept
//   node Tools/Preview/content/build.mjs --reset    rewrite everything from the sources
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';
import { toJson } from './lib.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const dataDir = path.resolve(here, '../../../Assets/PlanetResort/Resources/Data');
const reset = process.argv.includes('--reset');
const only = process.argv.filter(a => !a.startsWith('--')).slice(2);

// Fields a balance pass tunes directly in the JSON; never overwritten unless --reset.
const TUNED = ['cost', 'upkeep', 'unlock', 'capacity', 'visit', 'price', 'satisfy', 'staff', 'appeal', 'district', 'startMoney', 'seats', 'rainChance', 'speed'];

function merge(file, generated) {
  const target = path.join(dataDir, file + '.json');
  if (!reset && fs.existsSync(target)) {
    let old = null;
    try { old = JSON.parse(fs.readFileSync(target, 'utf8')); } catch { old = null; }
    if (old) for (const rk of Object.keys(generated)) {
      const byId = new Map((old[rk] || []).map(d => [d.id, d]));
      for (const d of generated[rk]) {
        const o = byId.get(d.id);
        if (o) for (const k of TUNED) if (o[k] !== undefined && d[k] !== undefined) d[k] = o[k];
      }
    }
  }
  fs.writeFileSync(target, toJson(generated));
  const n = Object.values(generated).reduce((a, l) => a + l.length, 0);
  console.log(`${file}.json: ${n} entries`);
}

const files = ['buildings', 'decorations', 'nature', 'local', 'styles', 'planets', 'ships'];
for (const f of files) {
  if (only.length && !only.includes(f)) continue;
  const src = path.join(here, f + '.mjs');
  if (!fs.existsSync(src)) { console.log(`(no source for ${f} yet)`); continue; }
  const mod = await import(src);
  merge(f, mod.default);
}
