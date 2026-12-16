# Architecture

```
Assets/PlanetResort/
  Core/        PlanetResort.Core   — simulation and geometry. No scene, no MonoBehaviour, runs on plain .NET.
    Math/      sphere maths, RNG, simplex noise, phone ergonomics (canvas size, touch areas, idle rules)
    Planet/    geodesic grid, terrain generation
    Mesh/      mesh buffers, primitive kit, data-driven modeller, terrain/ocean/path meshers
    Data/      content definitions and the JSON loader
    Build/     world registry, placement solver, paths, landscaping, vegetation, undo/redo commands
    Nav/       walking costs and flow fields
    Sim/       guests, ships, economy, progression, staff, weather, events, radio, alerts, ResortSim
    Career/    account-wide progress: statistics, Passport stamps, daily postcard tasks
    Style/     colour maths and the Colour Studio's palettes, swatches and scheme generator
    Save/      save model and crash-safe file store
  Game/        PlanetResort.Game   — everything Unity: rendering, input, audio, UI.
    App/       boot, session lifetime, settings, saves, adaptive quality, monetisation and First Class
    Planet/    terrain/sea/sky rendering, paths, instanced vegetation, shared materials
    Camera/    orbit camera
    Input/     gesture recognition and routing
    Build/     construction controller, ghost preview, building views, particle bursts
    Living/    crowd renderer, ships, wildlife, weather effects, night glow
    Audio/     synthesised sound effects, generative music, ambience, radio voice, haptics
    UI/Kit     theme, procedural sprites, widget factory, screen base class
    UI/Hud     in-game interface
    UI/Shell   splash, menus, settings, shop, postcards
  Monetisation/ PlanetResort.Monetisation — Unity IAP and AdMob adapters, compiled only when those packages are installed
  Editor/      project setup and build menu
  Resources/   Data (JSON), Shaders, Fonts
  Tests/       EditMode tests (also run off-engine by Tools/CoreTests)
Tools/         off-engine harnesses: CoreTests, CompileCheck, Preview, AudioCheck, Branding
```

## Boot

There is nothing to set up in a scene. `App` is created by `RuntimeInitializeOnLoadMethod`, loads content from
`Resources/Data`, loads the save, builds the camera, UI and audio, then loads the active planet. Terrain
generation and save restoration run on a worker thread (`ResortSim` is pure C#); views are created over a few
frames while the splash animates. The main menu is an overlay on the player's own live planet.

The numbers that make it comfortable in the hand (canvas units per screen size, the 44 pt touch minimum,
tap slop, when a sheet closes, when the game rests) live in `Core/Math/Ergonomics.cs` so they are tested off
engine. `UIRoot` sizes the canvas from them, `HitArea` grows small controls' raycast padding, `TouchInput`
and the EventSystem share one physical slop, and `App` handles the idle saver, rotation lock and the takings
paid when the app returns from the background.

## The planet as one grid

`GeoGrid` (subdivided icosahedron) provides vertices, triangles, a 6-slot neighbour table and incident
triangles. Triangles are emitted depth-first so each of the 80 render chunks owns a contiguous range.

- **Terrain**: a height and colour per vertex. Landscaping edits heights; only the touched chunks re-mesh.
- **Navigation**: a walking cost per vertex. Building footprints block vertices, paths make them cheap.
- **Queries**: nearest vertex is a greedy walk over neighbours, O(1) with a hint (an agent's last vertex).

## Construction

`Placement.Solve` takes a raw pose and returns the final pose plus validity. Snapping is layered: match a
neighbour's rotation in quarter turns, align centres, close small gaps; otherwise face and hug a nearby path;
otherwise round the angle. Validation is a separating-axis test between footprint polygons projected into
the candidate's tangent plane. Only another building or deep sea ever refuses a placement; decorations in the
way are displaced (and restored on undo) and the ground is levelled by `Landscaping.FlattenFor`.

Every mutation is a `BuildCommand` on `BuildHistory`, which charges and refunds through the economy.

## Guests

`TouristSim` holds parallel arrays. Per tick: needs decay, mood drifts toward need satisfaction, and a small
state machine runs (idle → walk → queue → use → …). Decisions are budgeted per tick. Guests outside the camera's
hemisphere are stepped every fourth tick with a 4× time step. Beyond the configured agent cap, arrivals join a
statistical pool that still pays, departs and reviews at the rates measured from the simulated crowd, so
population and income stay truthful.

Walking uses `FlowFieldCache`: one Dijkstra per destination entrance, stored as a byte per vertex ("which
neighbour next"). Fields are computed on a background thread, served stale while being refreshed, and evicted
LRU. A guest's step is two array reads and a great-circle move.

## Rendering

- All lighting is per vertex in `PRCommon.cginc`. The planet is fixed at the origin; the sun direction is a
  shader global, so time of day anywhere is `dot(up, sunDir)` and night lights (vertex alpha = emissive mask)
  switch on along the terminator.
- One instanced material (`PlanetResort/Lit`) draws every building, prop, tree and ship.
- Frustum culling cannot hide the far side of a sphere, so terrain chunks, buildings, vegetation and guests
  are additionally culled against the horizon.
- The 3D view renders into a scaled buffer (`WorldCompositor`) and is presented behind a native-resolution UI.

## Career and customisation

`Career` (`Core/Career`) is the one account-wide object: it outlives planets, is saved inside `SaveGame`, and
attaches to whichever `ResortSim` is loaded. It counts what the player does (from the command history and a
few simulation events) into named statistics, earns Passport stamps when a statistic reaches a target, hands
out three date-seeded daily tasks, and owns the Colour Studio designs. In sandbox it only tracks design work
and never pays out.

Colour Studio designs are ordinary colour schemes: `GameData.InstallCustomVariants` appends eight `VariantDef`s
after the authored ones, and the career copies each design's colours into its slot. Editing a design
invalidates that variant in the model cache and rebuilds every building wearing it. Saves store look ids
(`vid`, `tid`) alongside the indexes, so content can be reordered without repainting anyone's resort.

Longer-term goals live with each resort in `Core/Sim/Goals.cs`: `PlanetStars` (three goals from `goals.json`,
a bit mask in the planet save), `SeasonAwards` (tallies the season from sim events and samples, judges it at
the end of every fifth day, pays prizes) and `ChallengeBoard` (offers, accepts, times out on in-game time,
pays on success, never charges for failure). All three share `ResortSim.Measure`, the same measuring stick
as objectives, and switch off in sandbox. `ResortSim.CarriedLevel` (the best level on any planet) unlocks
buildings across planets. The career counts trophies, stars (once per goal, ever) and challenges for stamps.

`Game/Build/Looks.cs` answers "may the player use this look?" (pack, level, stamp, or an empty studio slot) for
every picker, and `Game/UI/Hud/Studio.cs` and `Passport.cs` hold the screens.

## Saving

`SaveStore` writes `MAGIC|crc32|json` to a temp file, verifies it by reading it back, rotates two backups and
renames. Loading tries the main file, then each backup. Guests are not saved individually; the population
count is, and guests are redistributed around facilities on load.
