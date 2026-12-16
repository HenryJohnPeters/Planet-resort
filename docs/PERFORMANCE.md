# Performance design and budgets

Nothing in this document has been measured on a phone yet. The numbers are design budgets and the techniques
are implemented; the profiling protocol at the end is what turns them into facts.

## Targets

| | Low tier | Mid tier | High tier |
| --- | --- | --- | --- |
| Example class | 3 GB RAM, 2019 budget phone | 6 GB, 2021 mid-range | recent flagship |
| Frame rate | 30 fps locked | 60 fps (30 in battery saver) | 60 fps |
| 3D render scale | 0.70 | 0.85 | 1.0 |
| Guests simulated individually | 1,200 | 2,500 | 4,000 |
| Guests drawn animated / total | 250 / 1,200 | 600 / 2,500 | 1,200 / 4,000 |
| MSAA | off | 2× | 4× |

Population above the simulated cap is carried statistically (`TouristSim.AbstractGuests`) so head-count and
income stay correct on every tier. The planet never looks emptier because of the tier until the visible
count exceeds the draw budget, and then thinning is by stable hash, not by distance popping.

## What keeps it cheap

| Brief item | Implementation |
| --- | --- |
| GPU instancing | One instanced material for all buildings, props, vegetation and ships; crowd and contact shadows drawn with `DrawMeshInstanced` in batches of 1,023; paths merged into one mesh per terrain chunk. |
| Batching | Buildings share meshes per (type, colour scheme, theme, level) from `ModelCache`; identical neighbours batch automatically. |
| Texture atlases | There are no textures to atlas: colour is per vertex, UI shapes are generated at startup, text is two dynamic fonts. Texture memory is a few megabytes. |
| Pooling | Particles come from one pooled system (`Effects`); audio voices are pooled; UI world labels are pooled; guests live in fixed arrays with a free list. |
| LOD | Crowd: animated mesh → impostor → statistical. Vegetation density falls with altitude. Clouds fade near the ground. |
| Planetary horizon culling | Chunks, buildings, paths, vegetation, guests, glows and staff are tested against the horizon cone, which removes roughly half of everything at any time. Vegetation is also frustum-culled per chunk and per tree. |
| Lightweight crowd rendering | Animation is in the vertex shader, driven by a per-instance vector; no skinned meshes, no Animators, no GameObjects per guest. |
| Cached spherical navigation | One flow field per destination (1 byte per vertex, 40 KB on the level-6 grid), computed on a worker thread, LRU-capped at 384 fields (~16 MB worst case; only destinations in use get one). Replaced and evicted fields are recycled, and the worker reuses one scratch buffer, so steady-state navigation allocates nothing. |
| Staggered AI | Decisions are rationed per tick; off-camera guests step at quarter rate; building upkeep and alerts run on 1–3 s timers. |
| Abstract distant simulation | Off-camera quarter-rate stepping plus the statistical pool beyond the cap. |
| Adaptive graphics | `QualityManager`: render scale is reduced first (UI stays native), then the tier drops; it climbs back when there is headroom. 30/60 fps option, manual tiers, battery saver (auto below 20 % charge). |
| Memory pressure | On the OS low-memory warning the game saves, trims the path-finding cache to its 32 most recent fields (and caps it at 96 for the rest of the visit), frees building portraits when no screen shows them, then unloads unused assets. |
| Memory | No per-frame allocations in the simulation or renderers by design; meshes for unused looks are never built; audio is generated at reduced sample rates within a fixed budget. |
| Battery / thermal | 30 fps cap and reduced resolution in battery saver; 30 fps after 40 s without a touch ("Rest when idle", on by default; Auto quality pauses its tuning meanwhile, so it neither mistakes this for slowness nor climbs tiers on frames that are easy only because they are rationed) and the screen allowed to sleep after ten idle minutes; accelerometer off; no real-time lights or shadows; all lighting per vertex so fill-rate cost is minimal. |

## Jobs, Burst and ECS — evaluation

- **Used**: Burst-compiled jobs for the crowd's per-frame transform and visibility build (see
  `Game/Living/README.md`). It is pure arithmetic over flat arrays, the textbook case.
- **Not used for the simulation itself.** `TouristSim` is already data-oriented (structure-of-arrays, no
  objects per guest) and costs well under a millisecond per step for thousands of guests on a desktop core in
  the off-engine tests. Keeping it engine-independent is what allows it to be unit-tested and soak-tested
  without Unity; moving it into jobs would trade that away for time the frame does not currently need.
- **Flow fields use a plain worker thread**, not a job: they are long-running, infrequent and must outlive a
  frame.
- **ECS / Entities was rejected**: it adds a large package dependency and a second world model for a game
  whose entity count (≤ 4,000 agents, a few hundred buildings) is comfortably handled by arrays plus
  instancing. Revisit only if profiling on low-tier devices shows the simulation, not rendering, is the limit.

## Assessment, December 2026 (off-device)

There is still no phone measurement; everything below was measured off-engine or derived from the code. It narrows
what the device pass has to confirm.

**Simulation CPU (measured).** `ResortSim.Step` was timed on .NET 8 (Release build, one desktop core) on a level-5
stress resort built by the test harness. In the game, one step runs per frame (`dt` = frame time × speed):

| Guests simulated | Buildings + decor | Mean step, 60 fps × 1 | Mean step, 60 fps × 3 | p99 at × 3 | Allocation per step |
| --- | --- | --- | --- | --- | --- |
| 1,000 | 206 | 0.19 ms | 0.13 ms | 0.20 ms | ~0 B |
| 2,500 | 326 | 0.39 ms | 0.37 ms | 0.52 ms | ~0 B |
| 4,000 | 447 | 0.67 ms | 0.63 ms | 0.92 ms | ~0 B |

A mid-range phone core is roughly 3–5× slower than this desktop core, which suggests about 1.1–2 ms at the
Medium cap (2,500) and 2–3.5 ms at the High cap (4,000). That is comfortable inside a 16.7 ms frame, and the step
itself is allocation-free.

**Flow fields (measured; fixed).** At 4,000 guests the stress resort has about 320 live destinations, but the cache
held only 160. Every new field evicted one that was still in use, which was requested again straight away. The worker
recomputed fields without stopping: 15.9 s of CPU per 2 minutes of game time at ×3 speed (about 40 % of a core,
continuously). It also allocated 974 MB in that time, because a fresh 0.5 MB scratch buffer was made per field.
On a phone that means heat, battery drain and frequent garbage-collector pauses on the main thread.

The fix:
- The unused distance array is gone (fields are 1 byte per vertex instead of 3).
- The cap is 384, which costs less memory than the old 160.
- The worker reuses its scratch buffer, and retired fields are recycled once no guest can still be reading them.

Result: each destination is computed once (324 fields, 0.73 s, 7 MB in the same run). `FlowFieldTests` guards the
behaviour; it fails on the old cap.

**GPU budget (derived from the exported Paradiso scene).**

| Item | Whole resort | Typical mid-zoom view |
| --- | --- | --- |
| Terrain | ~82k tris (80 chunks) | ~35–40k (horizon culling leaves about half the chunks) |
| Buildings and props | 29.9k tris | most of the resort |
| Vegetation | 143k tris if every wild item were drawn | ~20–35k (horizon + new frustum culling + distance thinning) |
| Guests | 7.8k tris in the sample scene | ≤ 600 / 1,200 animated (tier cap), the rest impostors |
| Paths | 632 tris, one merged mesh per terrain chunk | far-side chunks skipped |
| Sky dome (new) | 1.3k tris, one draw | per-vertex colour; drawn last at the far plane, so only sky pixels shade |
| Contact shadows (new) | 2 tris per building | two instanced draws in all (square and round); small blended quads |

That comes to roughly 100–150k triangles and 200–300 draw calls at mid zoom, within a mid-range phone's budget. All
lighting stays per vertex. The new tone curve and distance haze add two `exp` and one `length` per vertex, and the
new fragment work is limited to the contact-shadow quads.

**Other changes for mobile in this pass.**
- Automatic quality backs off after an upgrade it had to undo, instead of cycling about every 15 s.
- In Auto, the guest simulation cap follows the device tier, not the momentary frame rate, so throttling no longer
  thins the resort.
- MSAA is applied only to the world render target, with memoryless MSAA on tiling GPUs. It no longer touches the
  native-resolution back buffer (which carried only the UI), and a tier change no longer rebuilds the Android display
  surface.
- An edit now rebuilds only the vegetation chunks it touched. Before, every edit (and every 0.15 s while sculpting)
  rebuilt all trees.
- `Lit.shader` instancing assumes uniform scaling, so Unity skips a per-instance inverse matrix.
- The near clip plane moves out with altitude, which protects depth precision on 16-bit depth buffers.
- No per-frame allocations remain in the path renderer.

**Follow-up pass (done).** The four items the assessment listed as still worth doing are in. Counts are from the
447-item stress resort in the test harness, measured off-device.
- **Paths are merged per terrain chunk.** `PathViews` keeps each segment's draped ribbon and files it under the
  chunk its centre lies in. Each chunk is one mesh and one renderer, horizon-culled as a whole. 200 path segments
  become 5 meshes (60 become 3). An edit re-merges only its chunk. Re-merging the busiest chunk (74 segments, 12k
  vertices) takes 0.33 ms on the desktop core, so at most one chunk is re-merged per frame while sculpting. Within a
  chunk, paths draw in style order, so the path on top at a junction no longer flips as the camera moves.
- **Contact shadows are two instanced draws.** They were a child renderer per building, which Unity had to cull and
  sort one by one in the transparent queue. With square and round shadows interleaved, it could rarely batch them.
  `BuildingViews` now queues every visible shadow each frame with `Graphics.DrawMeshInstanced`: one draw for 272
  square shadows and one for 168 round ones. That is 440 fewer GameObjects. From high orbit, where the shadows fade
  out, nothing is drawn.
- **Impostors skip the crowd pose maths.** `Crowd.shader` wraps the animation block in a `UNITY_BRANCH` on the
  animation id. Impostors and static wildlife come in their own draws, so the branch is uniform across a batch, and
  the most numerous instances when zoomed out run only the transform and lighting.
- **Moving parts switch on an enum.** `AnimPart.anim` is an `AnimKind`, parsed once when the model is built, so the
  per-frame loop no longer compares strings for every spinning or bobbing part.

**Still to do.** Confirm all of the above on devices with the protocol below. There was no device or Unity Editor
here, so batch counts, SetPass calls and frame times are still unmeasured.

## Profiling protocol (to be run)

1. Build `Planet Resort → Build → Android APK (development)` and attach the Unity Profiler.
2. Use sandbox mode to build the stress resort described in `docs/TESTING.md` until the HUD shows 3,000+ guests.
3. Record 60 s at each of: orbit view, mid zoom over the busiest district, ground-level follow of a guest,
   night side with nightlife, rain. Capture CPU main thread, render thread, GC allocations, batches,
   SetPass calls and memory.
4. Repeat on one device per tier. Record skin temperature and battery drop over 20 minutes at 60 and 30 fps.
5. Compare against the table above; adjust `QualityManager` profiles and `GuessTier` thresholds from the data.
6. Check `QualityManager` in Auto: it should settle within ~15 s and not oscillate.
