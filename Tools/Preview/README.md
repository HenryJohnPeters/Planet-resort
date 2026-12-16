# Preview — see the procedural art without the Unity Editor

1. Build + run the exporter (real Core code on .NET 8; also validates the content and prints violations):
   `dotnet run --project Tools/Preview/Exporter --artifacts-path <scratch-dir> -- [--level 1..3] [--variant id] [--theme id] [--planets all|none|id,id] [--variants-of id,id] [--themes-of id,id] [--check]`
2. Install the renderer once: `cd Tools/Preview && npm install` (three.js; Playwright must be resolvable via `NODE_PATH`).
3. Render contact sheets: `node render.mjs` (everything) or `node render.mjs models|ships|levels|variants|themes|planets`, or `node render.mjs --only id,id --name mysheet` for a quick close-up; add `--no-night`, `--yaw`, `--pitch`, `--cell`, `--cols`, `--planet id`.
4. Look at `Tools/Preview/out/*.png` (git-ignored): `sheet_*` catalogue (day + `_night` emissive), `levels_*`, `variants_<id>`, `themes_<id>`, `planet_<id>`, `planet_<id>_coast`, `planet_<id>_night`. Red outline = footprint, tick = front (+Z), pink figure = a 0.22-unit tourist.
5. The art JSON in `Assets/PlanetResort/Resources/Data` (buildings, decorations, nature, styles, planets, ships) is generated from `content/*.mjs`: `node Tools/Preview/content/build.mjs` refreshes models but keeps gameplay numbers already tuned in the JSON; `--reset` rewrites everything from the sources.

The viewer mirrors Z and flips triangle winding, so models appear exactly as in Unity (left-handed, clockwise front faces); materials are single-sided, so a wrongly wound primitive shows up as a hole.

## Built resort scene

`dotnet run --project Tools/Preview/Exporter --artifacts-path <scratch-dir> -- --scene paradiso` lays out a hand-designed
resort with the game's own construction code (placement solver and snapping, ground levelling, path processing) in
sandbox mode, runs the real simulation until guests have arrived and spread out, and exports `out/data/scene_<id>.json`.
Then `node render.mjs scene --planet paradiso` renders seven framed shots (`out/resort_*.png`): overview, promenade,
beach, rides, landing, night and from orbit. Guests are drawn as simple stand-in figures here; the game uses its own
animated crowd meshes.
