// Planet Resort — local specialities: things only one planet sells (BuildingDef.planet). Each planet has its own
// module in ./local/ (see kit.mjs); this gathers them, in planet-unlock order, into local.json.
const PLANETS = ['paradiso', 'leonis', 'mossmoor', 'glacia', 'petalia', 'verdantia', 'aurum', 'scorchio', 'citrine', 'coralline', 'candyfloss', 'selenia', 'umbra'];

const list = [];
for (const id of PLANETS) {
  const mod = await import(new URL(`./local/${id}.mjs`, import.meta.url));
  for (const d of mod.default) {
    if (d.planet !== id) throw new Error(`local/${id}.mjs: '${d.id}' belongs to planet '${d.planet}'`);
    list.push(d);
  }
}

export default { buildings: list };
