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
| First Class (one-off full-game unlock) rules in Core with tests; offer screens and upsells | Written |
| Unity IAP 5 and AdMob (with UMP consent) adapters, compiled only when the packages are installed | Written |
| Editor script that applies player settings, icons, scene and build menu | Written |
| Build post-processing: Android gallery permission (≤ API 28), iOS photo-library text and export flag | Written |
| 113 unit, content-validation, construction, navigation, soak, balance, regression and First Class tests, plus a scripted player bot | Done |
| First import in the Unity Editor; fixing whatever the shader compiler and Editor reject | **Open** |
| Play-testing, tuning of feel, layout checks on real aspect ratios | **Open** |
| Profiling fully populated planets on representative phones | **Open** |
| Real AdMob ids, store products, consent messages and store listings (`docs/MONETISATION.md` checklist) | **Open** |

## Polish pass (December 2026)

Three audits (UI, graphics and performance, gameplay) were run over the written code. This pass fixed what they found.

**UI and feel**
- Buttons, toggles and long-press controls stopped answering after their first animation: they switched themselves
  off to save frames, and uGUI does not deliver taps to disabled components. A separate `UIDriver` now runs their
  animations.
- Buttons have a spring press. A tap on a disabled button gives deny feedback with a reason, e.g. "You need X more
  for this upgrade."
- Whole-row slider hit areas, and a drag threshold that scales with screen density.
- Toasts collapse smoothly instead of jumping. Settings writes are debounced.
- Money, mood and guest counters keep a fixed width so they no longer jitter, and give coin-pop and spend-flash
  feedback.
- The XP ring eases. Build-menu cards stagger in, and their affordability updates live.
- Count-ups on the level-up and welcome-back cards.
- Undo and redo say what they changed and offer the way back.
- Event choices drop the clock to normal speed while the card is up, with a visible countdown.
- Thumbnail capture works with MSAA render targets.
- Every motion effect respects Reduce Motion.

**Camera and controls**
- Two-finger pan works, and pinch zooms about the point between the fingers.
- Edge auto-scroll while dragging runs the right way.
- A drag that stops before lifting no longer flings the globe, and a touch catches a coasting globe.
- The build ghost glides between snap points; its footprint outline stays exact.

**Graphics**
- Haze depends on distance, so near buildings stay crisp and only the horizon fades. A highlight shoulder stops noon
  clipping.
- A sky dome blends the horizon into haze and warms toward the sun at dusk.
- Baked ground occlusion and soft contact shadows ground buildings; the shadows fade out from orbit.
- Paths and boardwalks draw above the sea, and guests' and staff's feet sit on top of them.
- The atmosphere shell fades out near the camera. Wind sway follows the ground on a sphere.
- A soft moonlight fill keeps shapes readable on the night side.
- `node render.mjs scene --game` previews all of this with the game's own shader code.

**Gameplay and economy** (each fix has a regression test in `Tests/EditMode/GameplayFixTests.cs`)
- Offline earnings could compound without limit. Windfalls fed the income rate, so each reload paid more: about
  9.7k, then 321k, then 176k for a minute away. Offline pay now follows the operating rate (takings minus running
  costs), capped by what the guests present could spend. Inflated rates in old saves are clamped on load. Time spent
  in the background now earns the same as time with the app closed.
- Event windfalls no longer count toward the income objective. Today's books are saved, so objective progress
  survives a reload.
- The rating no longer snaps on load: the reviews it averages are saved, and old saves rebuild an equivalent set.
- The device's guest cap applies while a save loads, not only after.
- Snapping never turns a valid spot into an invalid one; it falls back to the unsnapped pose.
- Need alerts open a build tab that has something affordable and unlocked.
- Undo works for two in-game minutes and is cleared at day end and when an objective completes, so it cannot farm
  refunds or rewards. Money stays symmetric between undo and redo.
- A night without a bed is penalised once, not on every attempt to find one.
- Attractions and pools come earlier in the objectives, and Critically Acclaimed moves after Deliriously Happy.
  Saves now record completed objectives by id, and old saves are mapped through the previous order.
- All sixteen play-tests (both rounds) pass. In 12 days, CarefulBeginner, IgnoresEverything and PriceGouger complete 30 objectives instead of 23; the others are unchanged. Spendthrift still stalls on the path objective, because that persona never lays a path.

**Performance** (details in `docs/PERFORMANCE.md`)
- The flow-field cache thrash is fixed. It had kept a core busy and churned about 1 GB per 2 game-minutes at 4,000
  guests.
- Automatic quality no longer oscillates or shrinks the guest count.
- MSAA is applied only to the world target.
- Vegetation rebuilds only edited chunks and is frustum-culled. Paths are horizon-culled.
- Uniform-scale instancing, and a dynamic near plane.
- Follow-up: paths merge into one mesh per terrain chunk (200 segments become 5 draws). Contact shadows are two
  instanced draws instead of a renderer per building. Crowd impostors skip the pose maths in the vertex shader.
  Moving parts switch on an enum instead of a string. None of this has been measured on a device yet.

## Balance at a glance (from the automated balance report)

| Resort | Level | Guests | Happiness | Rating | Net per in-game day |
| --- | --- | --- | --- | --- | --- |
| Starter | 2 | 14 | 79 | 3.87 | +1,745 (a new building pays back within a day) |
| Starter with no food | 2 | 14 | 45 | 1.81 | +376, and reviews collapse |
| Mid-game | 8 | 130 | 75 | 3.67 | +20,770 |
| Late-game | 16 | 580 | 72 | 3.94 | +113,895 |

These come from simulation, not from people; real play-testing will move them.

## Automated play-testing

`Tests/EditMode/Playtest.cs` plays the real simulation as different kinds of player for 12 in-game days each
(careful beginner, tutorial-then-idle, overbuilder, price gouger, spendthrift, ignores everything, chases five
stars) plus a controlled price-by-staffing grid, and reports anything a tester would flag. Changes it led to:

- **Staffing follows the crowd.** Wages were charged per building, so building cafés ahead of guests could trap a
  resort in permanent debt. The rota now scales with guests (one per 6 at balanced staffing).
- **Pricing and staffing are real trade-offs.** Premium prices with a skeleton crew used to win on every count.
  Now premium prices sting in ordinary venues and thin bookings; a skeleton crew serves more slowly and lets
  busy venues get grubby. Fair prices with balanced staff earn the most per day.
- **The prices alert is honest.** It counted guests who had simply spent their holiday money; it now counts only
  guests who still have money left, so following its advice no longer hurts.
- **New alert for departure queues**, pointing at building another landing pad.
- **Debt advice** now explains that demolishing refunds part of the price.

Round two (`Tests/EditMode/PlaytestRound2.cs`) covered every planet, every package, a 40-day campaign, save and
load mid-game, investment payback, a pre-filled 3,600-bed resort at each device tier, and five random seeds:

- **Demand now matters.** Interest in a resort was 3–4× its beds, so rooms were always full and reputation,
  prices, packages and adverts changed nothing. The market is now sized so a growing resort sits around
  1.3–1.5× its beds, and bookings follow a sharper curve, so adverts fill spare rooms and pricing is a choice.
- **Start sites** are chosen for the most buildable ground with some coast in view (40–75% buildable within
  15 units, up from 21–50%).
- **The statistical crowd leaves at the measured rate** of the simulated crowd (walk to the pad and the wait
  included). At the low tier, population is within 3% of a fully simulated resort (was 17% low).
- **The last objectives are reachable.** "Practically Perfect" asked for 4.6 stars, which nobody reached in 40
  days, blocking the final three objectives; it is now 4.3. Two slow "guests served" objectives were shortened.
- **Guests pick the quickest way home, not the nearest pad.** In big resorts the closest small pad was besieged
  (233-second waits, players building 100+ pads) while spaceports idled. Guests now weigh the walk against
  the queue and ship size; at 2,100 guests 15 ports suffice and the longest wait is about 20 seconds.
- **The staff screen shows real wages** (it still used one wage per building) and explains the policies; the
  price buttons say what cheap and premium do.

## What "Open" means in practice

No Unity Editor was available where this was written. C# is checked against the real Unity API surface and
the simulation is tested for real, but shaders have never been compiled, nothing has been seen running, and
no frame has been timed on a phone. The next session with an Editor should expect a round of fixes before the
first clean Play, then the device work in `docs/TESTING.md` and `docs/PERFORMANCE.md`.
