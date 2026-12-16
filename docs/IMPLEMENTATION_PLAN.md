# Planet Resort — implementation plan

The repository started empty. This plan orders the work so that the three things the brief ranks highest —
spherical construction, a living crowd, and performance — are settled in the architecture before content is
added on top.

Status key: **Done** = implemented and exercised by automated tests off-engine. **Written** = implemented and
type-checked against Unity reference assemblies, but not yet run inside the Unity Editor or on a device.
**Open** = not done; needs the Editor, a device, or an external account.

## Ground rules that shaped everything

1. **One spatial structure for the whole planet.** A level-6 subdivided icosahedron (40,962 vertices, ~0.7 unit
   spacing on a radius-40 planet) is the terrain mesh, the navigation graph and the landscaping grid at once.
   There are no poles, seams or special cases, so every square metre is equally buildable.
2. **The simulation does not know Unity exists.** `PlanetResort.Core` uses only `Vector3`/`Mathf`-level types.
   It compiles and runs on plain .NET, which is how it is unit-tested, soak-tested and balanced without an Editor.
3. **Everything is data.** Buildings, decorations, ships, planets, species, traits, thoughts, reviews, events,
   radio lines, packages, adverts, levels and objectives are JSON under `Resources/Data`. Models are lists of
   primitives; no texture or mesh assets exist.
4. **Complexity behind the scenes, not in the controls.** One finger on the thing you are building moves it;
   everything else moves the camera. Ground levels itself. Decorations in the way are cleared. Undo covers
   every construction action, which removes the need for confirmation dialogs.

## Phase 1 — Spherical foundations (Done / Written)

| Item | Where | Status |
| --- | --- | --- |
| Sphere maths: tangent frames, great-circle motion, yaw transport | `Core/Math` | Done |
| Geodesic grid with neighbour tables, nearest-vertex walk, 80 contiguous chunks | `Core/Planet/GeoGrid.cs` | Done |
| Seeded terrain: continents, beaches, ridged mountains, biomes, per-vertex colour | `Core/Planet/PlanetTerrain.cs` | Done |
| Terrain / ocean / path meshers | `Core/Mesh/TerrainMesher.cs` | Done |
| Planet view: chunk meshes, sea, atmosphere, stars, sun, horizon culling | `Game/Planet` | Written |
| Lighting model: per-vertex, sun direction as a global, local day/night terminator | `Resources/Shaders` | Written |
| Camera: grab-to-spin with inertia, pinch, twist, tilt-with-zoom, fly-to, follow, showcase | `Game/Camera` | Written |
| Gesture layer with priority capture and UI blocking | `Game/Input` | Written |

## Phase 2 — Construction (Done / Written)

| Item | Where | Status |
| --- | --- | --- |
| Footprints (rectangle and circle), SAT overlap in the tangent plane | `Core/Build/Placement.cs` | Done |
| Free 360° rotation; optional snapping: angle steps, neighbour alignment, flush gaps, face-the-path | `Core/Build/Placement.cs` | Done |
| Automatic ground levelling under footprints with blended skirt; foundation skirt on every model | `Core/Build/Landscaping.cs`, `Core/Mesh/ModelBuilder.cs` | Done |
| Curved paths from finger strokes: thinning, corner-cutting, even resampling, end snapping, auto boardwalk over water | `Core/Build/PathNetwork.cs` | Done |
| Landscaping brushes: raise, lower, smooth, flatten, paint, erase | `Core/Build/Landscaping.cs` | Done |
| Undo / redo for place, move, remove, restyle, upgrade, paths, sculpting, clearing | `Core/Build/Commands.cs` | Done |
| Colour schemes, architectural themes with footprint-relative ornaments, upgrade-level parts | `Core/Mesh/ModelBuilder.cs`, `styles.json` | Done |
| Construction controller, ghost preview, rotate handle, alignment guides, edge scrolling | `Game/Build` | Written |
| Placement bounce, dust, sparkles, sounds and haptics | `Game/Build`, `Game/Audio` | Written |

## Phase 3 — Living planet (Done / Written)

| Item | Where | Status |
| --- | --- | --- |
| Flow-field navigation over the grid, cached per destination, computed on a worker thread | `Core/Nav` | Done |
| Guests as structure-of-arrays: needs, personality, species, money, relationships, thoughts | `Core/Sim/Tourists.cs` | Done |
| Staggered decisions, quarter-rate updates off camera, statistical pool beyond the agent cap | `Core/Sim/Tourists.cs` | Done |
| Ships with approach / unload / board / depart phases driven by demand | `Core/Sim/Ships.cs` | Done |
| Reviews written from what actually happened to each guest | `Core/Sim/Ships.cs` (`Reviews`) | Done |
| Events: choices, celebrity visits, weddings, escaped animals, inspector, meteor showers | `Core/Sim/Events.cs` | Done |
| Radio DJ reacting to real triggers, rate limited | `Core/Sim/Events.cs` | Done |
| Instanced crowd rendering with vertex-shader animation and impostor level of detail | `Game/Living` | Written |
| Ship views, ambient traffic, wildlife, clouds, rain, night glow | `Game/Living` | Written |

## Phase 4 — Economy and progression (Done)

Demand that grows with resort level and reputation, money and daily ledger, three-tier pricing per building, holiday packages, advertising campaigns, one-knob
staffing policy, scenic appeal from decoration, themed districts, levels, objectives, alerts with one-tap
fixes, extra planets, sandbox mode, capped welcome-back earnings. All in `Core/Sim`.

## Phase 5 — Presentation (Written)

UI kit and theme, splash, main menu over the live planet, HUD, build menu with rendered thumbnails,
inspectors, management screens, tutorial, settings and accessibility, showcase mode, guest camera,
postcards and sharing, procedural audio (sound effects, generative soundtrack, ambience, radio voice),
app icon and launch logo.

## Phase 6 — Production readiness (Done / Written / Open)

| Item | Status |
| --- | --- |
| Checksummed saves, temp-file writes, two rotating backups, recovery path | Done |
| Autosave on a timer and on pause / focus loss / quit | Written |
| Adaptive quality: render scale first, then density, tiers, 30/60 fps, battery saver | Written |
| Monetisation interfaces with no SDK bound (all offers hidden until one is) | Written |
| Editor script that applies player settings, icons, scene and build menu | Written |
| Build post-processing: Android gallery permission (≤ API 28), iOS photo-library text and export flag | Written |
| 80 unit, content-validation, construction, navigation, soak and balance tests, plus a scripted player bot | Done |
| First import in the Unity Editor; fixing whatever the shader compiler and Editor reject | **Open** |
| Play-testing, tuning of feel, layout checks on real aspect ratios | **Open** |
| Profiling fully populated planets on representative phones | **Open** |
| Ads / store SDK integration and store listings | **Open** |

## Balance at a glance (from the automated balance report)

| Resort | Level | Guests | Happiness | Rating | Net per in-game day |
| --- | --- | --- | --- | --- | --- |
| Starter | 2 | 14 | 79 | 3.97 | +869 (a new building pays back in ~1.5 days) |
| Starter with no food | 2 | 13 | 44 | 1.79 | −440 |
| Mid-game | 8 | 131 | 82 | 3.96 | +20,530 |
| Late-game | 16 | 582 | 77 | 4.13 | +112,565 |

The scripted player reaches level 5 after about 10 real minutes at 1× speed, level 10 after 35 and level 15
after 80. These come from simulation, not from people; real play-testing will move them.

## What "Open" means in practice

No Unity Editor was available where this was written. C# is checked against the real Unity API surface and
the simulation is tested for real, but shaders have never been compiled, nothing has been seen running, and
no frame has been timed on a phone. The next session with an Editor should expect a round of fixes before the
first clean Play, then the device work in `docs/TESTING.md` and `docs/PERFORMANCE.md`.
