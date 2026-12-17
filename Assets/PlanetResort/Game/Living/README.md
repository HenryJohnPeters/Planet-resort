# Living world

Everything on the planet that moves by itself. `LivingWorld` (one MonoBehaviour, created by `GameSession`)
owns plain C# subsystems and runs them once per frame in `LateUpdate`, after the camera has moved:

| File | What it draws | How |
| --- | --- | --- |
| `CrowdRenderer`, `CrowdJob` | every guest | instanced, animated in the vertex shader |
| `GuestLooks` | who wears what: shirt, shorts, hair, hats, sunglasses | pure functions of a guest's seed |
| `StaffCrowd` | uniformed staff around buildings | same batches as guests, positions are a function of time |
| `Markers` | VIP star, selection ring and arrow, "!" over runaways, hearts | instanced Lit meshes that face the camera |
| `ShipViews` | simulated ships, satellites and passing craft | `DrawMesh`, closed-form flight paths |
| `Wildlife` | bird flocks, crabs, hoppers, dolphins, escaped animals | instanced through the Crowd shader |
| `WeatherFx` | clouds, storm cell, rain, meteors | instanced Cloud shader, one particle system, glow sprites |
| `NightGlow` | halos over lit buildings at night | instanced additive quads |
| `LivingMath`, `LivingMeshes` | flight paths, loops, all procedural meshes | pure functions, no engine types beyond `Vector3` |

Nothing here owns simulation state. Guests, ships, weather and events are read from `ResortSim`; everything
else (staff, birds, critters, clouds, traffic) is a closed-form function of time and a seed. No GameObjects
are created per guest, bird or cloud, and the per-frame code allocates nothing.

## Crowd level of detail

Applied in this order every frame:

1. **Horizon**: `dot(guest, cameraDir) < planet.VisibleCos(0.1)` → skipped. Roughly half the planet, free.
2. **Frustum**: four side planes and the near plane, with a 12 % guard band. Off-screen guests cost nothing
   on the GPU and, more importantly, do not use up the detail budget.
3. **Full bodies** for the nearest `crowdDetailed` guests (250 / 600 / 1,200 on Low / Medium / High), found
   with a 64-bucket histogram of squared camera distance rather than a sort. Bodies are 284–392 triangles
   (294–435 vertices); hair, a hat and sunglasses add 12–104 triangles each, as extra instances (see "How
   guests look"). VIPs and the inspected guest always get a body. Nobody beyond 70 units does.
4. **Impostors** (9 triangles, same shader, same two colours) for everyone else in view.
5. **Orbit**: above 75 units of altitude everyone is an impostor. Beyond 45 units from the camera figures are
   scaled up smoothly (to 2.6× at 170 units) so a busy resort still shows as moving dots of colour.
6. **Thinning** only if more than `crowdTotal` guests are in view at once (1,200 / 2,500 / 4,000 — the same
   numbers as the simulation caps, so in practice this does not trigger). It removes impostors by a hash of
   the guest's seed, never bodies, and the kept fraction moves by at most 2 % per frame: no flicker.

Population is never reduced for quality's sake while the view is under budget.

Standing height comes from `PlanetTerrain.WalkHeight`, cached per guest: resampled when the guest crosses to
another grid vertex, every 4th frame for walkers in view, every 32nd off screen, every 64th when standing
still. The job eases the drawn height toward the cached value so nobody steps up terraces. Swimmers sit at
sea level; guests on show inside an open-air venue stand on its deck or float in its pool.

## Shader conventions (`Resources/Shaders/Crowd.shader`)

Mesh: `colour.rgb` albedo multiplier · `colour.a` tint mask (0 skin, 0.25 second colour, 0.5 untinted, 1
clothes; the shader rounds it to quarters) · `uv.x` limb code (0 body, ±1 legs, ±2 arms or wings) · `uv.y`
distance from the limb's pivot.
Instance: `_ColorA` clothes (alpha = seat drop) · `_ColorB` skin (alpha = the second colour, packed as a whole
number `r5 * 2048 + g6 * 32 + b5`; `GuestLooks.Pack`) · `_Anim` (phase, animation id, speed, scale).
The instance matrix is rotation + translation only (+Y planet up, +Z heading); scale is applied in the shader,
which is why `assumeuniformscaling` is safe. Animation ids 0–7 are `TAnim`; 8 flaps wings, 9 hops, anything
else is static. Limb motion is done with shears instead of joint rotations: indistinguishable at this size
and a fraction of the cost. `_PR_CrowdTime` is a global set here; it pauses and speeds up with the game.

`Cloud.shader` is alpha-blended with depth writes, queue Transparent+10 (after glows and particles, before the
atmosphere shell). Cloud meshes have their interior faces removed so a fading puff never shows its insides.

## Jobs, Burst and ECS: what was done and why

**Jobified.** `CrowdBuildJob` (`IJobParallelFor`, `[BurstCompile]`, batches of 128) does the per-guest work
that is pure arithmetic: height easing, horizon test, frustum test, tangent frame, instance matrix, animation
vector, distance key. The simulation's managed arrays are copied into persistent `NativeArray`s first (nine
`memcpy`s, about 180 KB for a full planet). While the job runs the main thread draws ships, wildlife, weather
and glow, then calls `Complete()`. The job uses no managed objects, no `Mathf`, no `Quaternion` — only field
arithmetic and `System.Math.Sqrt` — so Burst has nothing to fall back on.

**The managed path** (`LivingWorld.UseJobs = false`) calls the same `Execute` in a plain loop on the main
thread with no scheduling and no Burst. Identical output by construction, and a one-line escape hatch if a
device or Burst version misbehaves.

**Deliberately not jobified.**
- Terrain height lookups: they walk the managed `GeoGrid` neighbour tables. They are staggered instead (a few
  hundred per frame at most).
- The bucketing into draw batches: `DrawMeshInstanced` needs managed arrays and the pass is a linear copy.
- The simulation itself (`TouristSim`): it is engine-independent C# so it can be unit- and soak-tested off
  engine, and it is already structure-of-arrays. Moving it into jobs would trade that testability for time
  the frame does not currently need.

**ECS / Entities: rejected.** Agents are already data-oriented; there are at most 4,096 of them; rendering is
already instanced. Entities would add a large package, a second world model and a baking workflow in exchange
for nothing this game is short of. Revisit only if device profiling shows the simulation, not rendering, is
the bottleneck on low-tier phones.

**An honest note on the size of the win.** At ≤ 4,096 guests this job is small. The estimates below are
reasoned from operation counts, **not measured** — nothing in this repository has been profiled on a device:

| Step (4,000 guests, mid-range phone) | Estimate |
| --- | --- |
| Managed pre-pass (look-up of new guests, staggered height samples) | 0.10–0.25 ms |
| Array copies to native | < 0.02 ms |
| Frame build, managed loop (IL2CPP) | 0.15–0.35 ms |
| Frame build, Burst, spread over worker threads | 0.02–0.06 ms main-thread wait |
| Histogram + batch fill (visible guests only) | 0.05–0.20 ms |
| `DrawMeshInstanced` submission, 6–10 batches | 0.10–0.30 ms |
| GPU: ≈ 1,200 figures × ~400 vertices (body plus what they wear) + impostors × 27 | ≈ 0.5 M vertices worst case |

So Burst is expected to save a few tenths of a millisecond per frame, more on low-tier CPUs, and to keep the
cost flat as the crowd grows. It is worth having because the job is trivially safe; it is not what makes the
crowd affordable. Instancing, vertex-shader animation, culling and impostors do that. In the Editor the
`NativeArray` safety checks make the batch-fill pass several times slower than in a player build; profile a
build, not the Editor.

## How guests look

Guests are chunky, big-headed toy figures built from the same smooth cylinders and spheres as the buildings
(`LivingMeshes`), with faces: small dark eyes on humans, one big eye and a grin on Glooplings. Each species has
a body of its own: `human`, `alien` (Zorblaxians: the human figure with antennae), `blob` (Glooplings, in a
rubber ring), `slug` (Slugarchs: top hat, bow tie, eye stalks), `tall` (Loftians, nose in the air), `floaty`
(Nimboids: a balloon in a propeller beanie) and `bot` (Holibots, in a holiday shirt).

Variety comes from three colours and up to three accessories per figure:

- **Colours.** Shirt (`_ColorA`, the resort's bright palette or VIP gold), skin (`_ColorB`, from the species'
  colours), and a second colour for shorts or Loftian linen (packed into `_ColorB.a`).
- **Accessories.** Short, long, bun or curly hair, a straw sun hat, a cap, a chef's hat and wrap-around
  sunglasses are separate small meshes in the human head's space. A guest who wears one gets an extra
  instance of it, with the guest's own matrix, `_ColorB` and `_Anim` and its own `_ColorA` (hair colour, cap
  colour, hat band). Every pose in the shader is a function of the vertex position, so a hat moves, sits and
  dances exactly with the head, and only guests who wear something pay for drawing it. Accessories are drawn
  for full bodies only, never on impostors. Only the `human` and `alien` bodies wear them.
- **Who wears what** is `GuestLooks.ForGuest(body, seed, vip)`: about one in five humans wears a sun hat and
  about one in five sunglasses; one in ten is bald; VIPs always wear sunglasses. Buns and curls give way to
  short hair under a hat. Staff (`GuestLooks.ForStaff`) wear navy trousers, chef's hats in food buildings,
  sunglasses on the nightlife door, nothing on their heads in spas, and a cap in the uniform colour elsewhere.

Slugs and Glooplings would look silly tipped over (a sleeping slug would stand on its tail, a swimming
Gloopling would dive out of its ring), so `LivingMeshes.StaysUpright` bodies idle instead of sleeping,
relaxing or swimming: in the sea that means bobbing upright on the surface.

To add an accessory: build it in `LivingMeshes.Accessory` around `HeadC`, give it an id below
`AccessoryCount`, and pick it in `GuestLooks`. To add a body: add a builder to `LivingMeshes.Body`, a name to
`BodyIndex`, a seat drop to `SeatDrop`, and the name to `ContentTests.Bodies`.

## Using it from other systems

- `GuestWorldPosition(index)`: feet position in world space, terrain included (works for hidden guests too).
- `VisibleGuests`, `DetailedGuests`, `CrowdDensityNearFocus` (0..1), plus `VisibleStaff`, `NightGlows`,
  `WildlifeDrawn`, `CloudsDrawn` for debug overlays.
- `Scene`: the `AudioScene` sent to `Audio.SetScene` every frame.
- `SubmitNow()`: queues this frame's draws immediately. Everything here is drawn with `Graphics.DrawMesh*`
  and a null camera, which only reaches cameras that render *after* the call. If you render the world
  camera by hand before `LateUpdate` (a postcard capture from a button handler, say), call `SubmitNow()`
  first or do the capture at end of frame. `CaptureAspect` widens culling for captures wider than the screen.

## Needs a device or the Editor to confirm

- Both shaders pass the off-engine HLSL type check; Unity's compiler and each back end (GLES3, Vulkan, Metal)
  have the final say, especially on instanced property arrays with `assumeuniformscaling`.
- Animation amplitudes, marker sizes, glow strength, cloud density and fade distances were tuned by
  arithmetic (pose extents were checked numerically against a C# mirror of the vertex shader), not by eye.
- Rain uses a stretched-billboard particle system whose box emitter is aimed at the planet centre.
- Burst compilation of `CrowdBuildJob` on the target toolchains.
