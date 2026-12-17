// Renders PNG contact sheets of the exported models and planets with three.js in headless Chromium.
//
//   node render.mjs                      everything
//   node render.mjs models               catalogue sheets (day + night)
//   node render.mjs variants themes levels ships planets
//   node render.mjs --only id,id,...     one custom sheet (out/only.png + only_night.png), big cells
//   node render.mjs scene --game         built resort with the game's own shaders (out/game_*.png)
//   options: --cell 400  --cols 4  --yaw 32  --pitch 30  --planet id  --no-night
//            --out dir   read dir/data (the exporter's --out) and write the PNGs to dir instead of out/
//
// Run the exporter first (see README.md). Output goes to Tools/Preview/out/*.png.
import { createRequire } from 'module';
import http from 'http';
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');

const root = path.dirname(fileURLToPath(import.meta.url));
const args = process.argv.slice(2);
const what = new Set();
const opt = { cell: 0, cols: 0, yaw: undefined, pitch: undefined, only: null, planet: null, night: true, name: null, game: false };
for (let i = 0; i < args.length; i++) {
  const a = args[i];
  if (a === '--cell') opt.cell = +args[++i];
  else if (a === '--cols') opt.cols = +args[++i];
  else if (a === '--yaw') opt.yaw = +args[++i];
  else if (a === '--pitch') opt.pitch = +args[++i];
  else if (a === '--only') opt.only = args[++i].split(',').map(s => s.trim()).filter(Boolean);
  else if (a === '--planet') opt.planet = args[++i];
  else if (a === '--name') opt.name = args[++i];
  else if (a === '--no-night') opt.night = false;
  else if (a === '--game') opt.game = true;
  else if (a === '--out') opt.out = args[++i];
  else what.add(a);
}
// A separate output folder lets several renders run side by side; the viewer still asks for /out/data/...
const outDir = opt.out ? path.resolve(opt.out) : path.join(root, 'out');
if (what.size === 0 && !opt.only) what.add('all');
const want = k => what.has('all') || what.has(k);

const mime = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.json': 'application/json', '.png': 'image/png' };
const shaderDir = path.join(root, '..', '..', 'Assets', 'PlanetResort', 'Resources', 'Shaders');
const server = http.createServer((req, res) => {
  const rel = decodeURIComponent(req.url.split('?')[0]);
  // The game's own shader sources, for --game shading (read-only, shader files only).
  const sm = rel.match(/^\/shaders\/([\w.]+\.(cginc|shader))$/);
  if (sm) {
    const f = path.join(shaderDir, sm[1]);
    if (!fs.existsSync(f)) { res.writeHead(404); res.end('not found'); return; }
    res.writeHead(200, { 'Content-Type': 'text/plain', 'Cache-Control': 'no-store' });
    fs.createReadStream(f).pipe(res); return;
  }
  const base = rel.startsWith('/out/') ? outDir : root;
  const file = path.normalize(path.join(base, rel.startsWith('/out/') ? rel.slice(4) : rel));
  if (!file.startsWith(base) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { res.writeHead(404); res.end('not found'); return; }
  res.writeHead(200, { 'Content-Type': mime[path.extname(file)] || 'application/octet-stream', 'Cache-Control': 'no-store' });
  fs.createReadStream(file).pipe(res);
});
await new Promise(r => server.listen(0, '127.0.0.1', r));
const port = server.address().port;

if (!fs.existsSync(path.join(outDir, 'data', 'models.json'))) {
  console.error('out/data/models.json is missing — run the exporter first (see README.md).');
  process.exit(1);
}

const browser = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const page = await browser.newPage({ viewport: { width: 800, height: 600 } });
page.on('console', m => { if (m.type() === 'error' || m.type() === 'warning') console.log('[page]', m.text()); });
page.on('pageerror', e => console.log('[page error]', e.message));
await page.goto(`http://127.0.0.1:${port}/viewer.html`);
await page.waitForFunction('window.viewerReady === true');

const written = [];
function save(name, dataUrl) {
  const file = path.join(outDir, name);
  fs.writeFileSync(file, Buffer.from(dataUrl.split(',')[1], 'base64'));
  written.push(file);
  console.log('  ' + path.relative(process.cwd(), file));
}

async function sheet(name, title, keys, { cols, cell, night = false, cellAspect = 1 }) {
  if (keys.length === 0) return;
  const url = await page.evaluate(s => window.renderSheet(s), { items: keys, cols, cell, title, night, yaw: opt.yaw, pitch: opt.pitch, cellAspect });
  save(name, url);
}

async function paged(prefix, title, keys, { cols, rows, cell }) {
  const per = cols * rows, pages = Math.ceil(keys.length / per);
  for (let p = 0; p < pages; p++) {
    const part = keys.slice(p * per, (p + 1) * per);
    const suffix = pages > 1 ? `_${p + 1}` : '';
    const t = `${title}${pages > 1 ? `  ${p + 1}/${pages}` : ''}`;
    await sheet(`${prefix}${suffix}.png`, t, part, { cols, cell });
    if (opt.night) await sheet(`${prefix}${suffix}_night.png`, t + '  (night)', part, { cols, cell, night: true });
  }
}

const info = await page.evaluate(() => window.listModels());
const keysOf = g => info.entries.filter(e => e.group === g).map(e => e.group + '|' + e.key);
const groups = [...new Set(info.entries.map(e => e.group))];
const stamp = `variant ${info.variant}, theme ${info.theme}, level ${info.level}`;

if (opt.only) {
  const keys = [];
  for (const id of opt.only) {
    const e = info.entries.find(x => x.key === id && !x.group.includes(':') && x.group !== 'levels') || info.entries.find(x => x.key === id);
    if (e) keys.push(e.group + '|' + e.key); else console.log(`[warn] no model '${id}'`);
  }
  const cols = opt.cols || Math.min(4, Math.max(1, Math.ceil(Math.sqrt(keys.length))));
  const cell = opt.cell || (cols <= 2 ? 640 : cols === 3 ? 520 : 420);
  const name = opt.name || 'only';
  await sheet(`${name}.png`, null, keys, { cols, cell });
  if (opt.night) await sheet(`${name}_night.png`, null, keys, { cols, cell, night: true });
}

if (want('models')) {
  console.log('catalogue sheets');
  // Buildings grouped by category so related silhouettes sit side by side.
  const order = ['port', 'stay', 'food', 'pool', 'spa', 'shop', 'night', 'ride', 'future', 'landmark'];
  const b = info.entries.filter(e => e.group === 'buildings').sort((x, y) => order.indexOf(x.cat) - order.indexOf(y.cat));
  await paged('sheet_buildings', `Buildings — ${stamp}`, b.map(e => e.group + '|' + e.key), { cols: opt.cols || 4, rows: 3, cell: opt.cell || 420 });
  await paged('sheet_decorations', 'Decorations', keysOf('decorations'), { cols: opt.cols || 5, rows: 4, cell: opt.cell || 330 });
  // Local specialities stay in planet order (the file's order), so each world's set reads together.
  await paged('sheet_local', 'Local specialities', keysOf('local'), { cols: opt.cols || 4, rows: 4, cell: opt.cell || 360 });
  await paged('sheet_nature', 'Wild scatter items', keysOf('nature'), { cols: opt.cols || 6, rows: 4, cell: opt.cell || 280 });
}
if (want('models') || want('ships')) await paged('sheet_ships', 'Ships', keysOf('ships'), { cols: 4, rows: 1, cell: opt.cell || 420 });
if (want('levels')) await paged('levels', 'Upgrade levels', keysOf('levels'), { cols: opt.cols || 6, rows: 4, cell: opt.cell || 280 });
if (want('variants')) for (const g of groups.filter(g => g.startsWith('variants:'))) {
  console.log(g);
  await paged('variants_' + g.split(':')[1], `Colour variants — ${g.split(':')[1]}`, keysOf(g), { cols: opt.cols || 6, rows: 4, cell: opt.cell || 300 });
}
if (want('themes')) for (const g of groups.filter(g => g.startsWith('themes:'))) {
  console.log(g);
  await paged('themes_' + g.split(':')[1], `Themes — ${g.split(':')[1]}`, keysOf(g), { cols: opt.cols || 4, rows: 3, cell: opt.cell || 400 });
}

if (want('planets')) {
  const planets = (await page.evaluate(() => window.listPlanets())).filter(id => !opt.planet || opt.planet.split(',').includes(id));
  for (const id of planets) {
    console.log('planet ' + id);
    const views = [{ lon: 0, lat: 12 }, { lon: 120, lat: 20, name: '+120°' }, { lon: 240, lat: -15, name: '+240°' }, { pole: 1, name: 'north pole' }];
    save(`planet_${id}.png`, await page.evaluate(s => window.renderPlanet(s), { id, size: 640, cols: 2, views }));
    save(`planet_${id}_coast.png`, await page.evaluate(s => window.renderPlanet(s), { id, size: 900, cols: 2, views: [{ coast: true, az: 30 }, { coast: true, az: 200, back: 22, height: 15, name: 'start site, wider' }] }));
    if (opt.night) save(`planet_${id}_night.png`, await page.evaluate(s => window.renderPlanet(s), { id, size: 640, cols: 2, night: true, views: [{ lon: 0, lat: 12 }, { coast: true, az: 30, name: 'coast at night' }] }));
  }
}

if (what.has('scene')) {
  const id = opt.planet || 'paradiso';
  const shots = {
    resort_overview:   { tx: 7, tz: -3, az: 20, back: 19, height: 27, fov: 40, lookUp: 0 },
    resort_promenade:  { tx: 7, tz: 0, az: 90, back: 12, height: 5.2, fov: 46, lookUp: -0.6 },
    resort_beach:      { tx: -8, tz: -4, az: 110, back: 12, height: 5.5, fov: 42 },
    resort_landing:    { ship: true, az: 40, back: 13, height: 11, fov: 40, lookUp: -1.5 },
    resort_rides:      { tx: 14, tz: -7, az: 320, back: 13, height: 6.5, fov: 40, lookUp: 1.5 },
    resort_night:      { tx: 16, tz: 1.5, az: 330, back: 15, height: 11, fov: 40, night: true, lookUp: -0.5 },
    resort_from_orbit: { tx: 8, tz: -2, az: 10, back: 55, height: 90, fov: 34, orbit: true, shadow: 0 },
  };
  for (const [name, shot] of Object.entries(shots)) {
    const file = opt.game ? name.replace('resort_', 'game_') : name;
    console.log(file);
    save(`${file}.png`, await page.evaluate(s => window.renderScene(s), { id, shot, game: opt.game }));
  }
}

await browser.close();
server.close();
console.log(`${written.length} image(s) written to ${path.relative(process.cwd(), outDir) || '.'}`);
