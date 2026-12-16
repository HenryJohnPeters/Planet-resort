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
| GPU instancing | One instanced material for all buildings, props, vegetation and ships; crowd drawn with `DrawMeshInstanced` in batches of 1,023. |
| Batching | Buildings share meshes per (type, colour scheme, theme, level) from `ModelCache`; identical neighbours batch automatically. |
| Texture atlases | There are no textures to atlas: colour is per vertex, UI shapes are generated at startup, text is two dynamic fonts. Texture memory is a few megabytes. |
| Pooling | Particles come from one pooled system (`Effects`); audio voices are pooled; UI world labels are pooled; guests live in fixed arrays with a free list. |
| LOD | Crowd: animated mesh → impostor → statistical. Vegetation density falls with altitude. Clouds fade near the ground. |
| Planetary horizon culling | Chunks, buildings, vegetation, guests, glows and staff are tested against the horizon cone, which removes roughly half of everything at any time. |
| Lightweight crowd rendering | Animation is in the vertex shader, driven by a per-instance vector; no skinned meshes, no Animators, no GameObjects per guest. |
| Cached spherical navigation | One flow field per destination (1 byte per vertex), computed on a worker thread, LRU-capped at 160 fields (~6.5 MB worst case). |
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

## Profiling protocol (to be run)

1. Build `Planet Resort → Build → Android APK (development)` and attach the Unity Profiler.
2. Use sandbox mode to build the stress resort described in `docs/TESTING.md` until the HUD shows 3,000+ guests.
3. Record 60 s at each of: orbit view, mid zoom over the busiest district, ground-level follow of a guest,
   night side with nightlife, rain. Capture CPU main thread, render thread, GC allocations, batches,
   SetPass calls and memory.
4. Repeat on one device per tier. Record skin temperature and battery drop over 20 minutes at 60 and 30 fps.
5. Compare against the table above; adjust `QualityManager` profiles and `GuessTier` thresholds from the data.
6. Check `QualityManager` in Auto: it should settle within ~15 s and not oscillate.
