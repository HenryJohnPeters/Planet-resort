using System;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Draws every guest straight from the simulation's arrays with GPU instancing: no GameObjects, no
    /// Animators, no per-frame allocation.
    ///
    /// Level of detail, in order:
    ///   1. horizon and frustum culling (in the job) — the far side of the planet is free;
    ///   2. the nearest 'crowdDetailed' guests get their species' animated body, plus the hair, hat and
    ///      sunglasses they wear (<see cref="GuestLooks"/>) as extra instances of small meshes;
    ///   3. everyone else gets a nine-triangle impostor in the same colours, up to 'crowdTotal';
    ///   4. above <see cref="AllImpostorAltitude"/> everyone is an impostor, drawn larger with distance;
    ///   5. only if more than 'crowdTotal' are in view are impostors thinned, by a per-guest hash so the
    ///      same guests stay hidden from frame to frame.
    /// </summary>
    public sealed class CrowdRenderer
    {
        /// <summary>Run the frame build as a Burst job (true) or as a plain loop on the main thread (false). Same output either way.</summary>
        public bool UseJobs = true;

        public const int Impostor = LivingMeshes.BodyCount;
        /// <summary>Batch index of the first accessory mesh; accessory k is drawn in batch FirstAccessory + k.</summary>
        public const int FirstAccessory = Impostor + 1;
        const int Slots = 3;
        public const float AllImpostorAltitude = 75f;
        public const float DetailRange = 70f;
        const float GrowStart = 45f, GrowEnd = 170f, GrowAmount = 1.6f;
        const float Lift = 0.02f, DeckLift = 0.08f, PoolWater = 0.13f;
        /// <summary>Path ribbons sit at max(ground, 0.1) plus about 0.035 (TerrainMesher.BuildPath); this puts feet on top of them.</summary>
        public const float PathRise = 0.02f;

        /// <summary>
        /// Ground height for feet at a nav node: on top of the path or boardwalk where there is one (boardwalks
        /// stand above the sea, and paths are lifted off the shore), otherwise the terrain, or the sea surface.
        /// </summary>
        public static float FootHeight(PlanetTerrain terrain, NavGraph nav, Vector3 dir, int node)
        {
            float h = terrain.SampleHeight(dir, node);
            if (node >= 0 && nav != null && nav.OnPath(node)) return Mathf.Max(h, 0.1f) + PathRise;
            return Mathf.Max(0f, h);
        }
        const float NearRadius = 6f;
        const int HistBuckets = 64;
        public const float StaticAnim = 15f;

        public int VisibleGuests { get; private set; }
        public int DetailedGuests { get; private set; }
        public float DensityNearFocus { get; private set; }
        /// <summary>Squared camera distance inside which things are drawn with full bodies this frame.</summary>
        public float DetailCutoffSqr { get; private set; }
        public Material Material => material;

        static readonly Color32 VipGold = new Color32(255, 205, 70, 255);
        static readonly Color32 DefaultSkin = new Color32(240, 200, 170, 255);

        ResortSim sim;
        PlanetTerrain terrain;
        int capacity, count;
        float radius;

        // Native mirrors of the simulation arrays plus the job's working set.
        NativeArray<Vector3> nPos, nHeading;
        NativeArray<byte> nState, nAnim, nSnap;
        NativeArray<uint> nSeed;
        NativeArray<float> nTarget, nScale, nPace, nHeight, nKey;
        NativeArray<Matrix4x4> nMatrix;
        NativeArray<Vector4> nAnimOut;
        JobHandle handle;
        bool scheduled, created;

        // Managed per-slot caches.
        int[] lastId, lastNode;
        byte[] lastState, lastAnim, body, snap, shown;
        float[] target, scale, pace, keys, thinRank;
        Vector4[] colA, colB;
        // What each guest wears: Slots accessory ids (GuestLooks.None for an empty slot) and their colours.
        byte[] acc;
        Vector4[] accCol;
        Vector4[][] speciesSkins;
        readonly int[] hist = new int[HistBuckets];

        Mesh[] meshes;
        Material material;
        CrowdBatch[] batches;
        float cutoffSmooth, keepSmooth = 1f;
        int selected = -1;

        public void Init(LivingFrame f)
        {
            sim = f.Sim; terrain = f.Terrain; radius = f.Radius;
            TouristSim t = sim.Tourists;
            capacity = t.Capacity;

            nPos = new NativeArray<Vector3>(capacity, Allocator.Persistent);
            nHeading = new NativeArray<Vector3>(capacity, Allocator.Persistent);
            nState = new NativeArray<byte>(capacity, Allocator.Persistent);
            nAnim = new NativeArray<byte>(capacity, Allocator.Persistent);
            nSnap = new NativeArray<byte>(capacity, Allocator.Persistent);
            nSeed = new NativeArray<uint>(capacity, Allocator.Persistent);
            nTarget = new NativeArray<float>(capacity, Allocator.Persistent);
            nScale = new NativeArray<float>(capacity, Allocator.Persistent);
            nPace = new NativeArray<float>(capacity, Allocator.Persistent);
            nHeight = new NativeArray<float>(capacity, Allocator.Persistent);
            nKey = new NativeArray<float>(capacity, Allocator.Persistent);
            nMatrix = new NativeArray<Matrix4x4>(capacity, Allocator.Persistent);
            nAnimOut = new NativeArray<Vector4>(capacity, Allocator.Persistent);
            created = true;

            lastId = new int[capacity]; lastNode = new int[capacity];
            lastState = new byte[capacity]; lastAnim = new byte[capacity]; body = new byte[capacity]; snap = new byte[capacity]; shown = new byte[capacity];
            target = new float[capacity]; scale = new float[capacity]; pace = new float[capacity]; keys = new float[capacity]; thinRank = new float[capacity];
            colA = new Vector4[capacity]; colB = new Vector4[capacity];
            acc = new byte[capacity * Slots]; accCol = new Vector4[capacity * Slots];
            for (int i = 0; i < capacity; i++) { lastAnim[i] = TAnim.Hidden; lastNode[i] = -1; scale[i] = 1f; pace[i] = 1f; keys[i] = -1f; }

            SpeciesDef[] species = sim.Data.Species ?? new SpeciesDef[0];
            speciesSkins = new Vector4[Mathf.Max(1, species.Length)][];
            for (int s = 0; s < speciesSkins.Length; s++)
            {
                string[] cols = s < species.Length && species[s] != null ? species[s].colors : null;
                int n = cols != null && cols.Length > 0 ? cols.Length : 1;
                speciesSkins[s] = new Vector4[n];
                for (int k = 0; k < n; k++)
                    speciesSkins[s][k] = LivingGfx.Rgb(cols != null && k < cols.Length ? Palette.Hex(cols[k], DefaultSkin) : DefaultSkin);
            }

            material = new Material(Gfx.FindShader("PlanetResort/Crowd")) { name = "PR Crowd", enableInstancing = true, hideFlags = HideFlags.DontSave };
            material.SetFloat(LivingGfx.Glow, 0.25f);
            material.SetFloat(LivingGfx.Motion, 1f);
            meshes = new Mesh[FirstAccessory + LivingMeshes.AccessoryCount];
            batches = new CrowdBatch[meshes.Length];
            for (int b = 0; b < LivingMeshes.BodyCount; b++) meshes[b] = LivingGfx.Upload(LivingMeshes.Body(b), "Guest body " + b, 2f);
            meshes[Impostor] = LivingGfx.Upload(LivingMeshes.Impostor(), "Guest impostor", 2f);
            for (int a = 0; a < LivingMeshes.AccessoryCount; a++) meshes[FirstAccessory + a] = LivingGfx.Upload(LivingMeshes.Accessory(a), "Guest accessory " + a, 2f);
            for (int b = 0; b < batches.Length; b++) batches[b] = new CrowdBatch(meshes[b], material);
        }

        public void Dispose()
        {
            if (scheduled) { handle.Complete(); scheduled = false; }
            if (created)
            {
                nPos.Dispose(); nHeading.Dispose(); nState.Dispose(); nAnim.Dispose(); nSnap.Dispose(); nSeed.Dispose();
                nTarget.Dispose(); nScale.Dispose(); nPace.Dispose(); nHeight.Dispose(); nKey.Dispose(); nMatrix.Dispose(); nAnimOut.Dispose();
                created = false;
            }
            if (meshes != null) foreach (Mesh m in meshes) LivingGfx.Destroy(m);
            LivingGfx.Destroy(material);
            meshes = null; material = null;
        }

        // ------------------------------------------------------------------ per-guest look and footing

        void SetupLook(TouristSim t, int i)
        {
            SpeciesDef[] species = sim.Data.Species;
            int si = species != null && species.Length > 0 ? Mathf.Min(t.Species[i], species.Length - 1) : -1;
            SpeciesDef sp = si >= 0 ? species[si] : null;
            int b = sp != null ? LivingMeshes.BodyIndex(sp.body) : LivingMeshes.Human;
            body[i] = (byte)b;
            scale[i] = sp != null && sp.scale > 0.05f ? sp.scale : 1f;
            pace[i] = sp != null && sp.speed > 0.05f ? sp.speed : 1f;
            uint s = t.Seed[i];
            Vector4[] skins = speciesSkins[Mathf.Clamp(si, 0, speciesSkins.Length - 1)];
            bool vip = (t.Flags[i] & TFlag.Vip) != 0;
            Color32 cloth = vip ? VipGold : GuestLooks.Shirt(s);
            float seat = LivingMeshes.SeatDrop[b];
            colA[i] = LivingGfx.Rgb(cloth, seat);
            GuestLooks.Look look = GuestLooks.ForGuest(b, s, vip);
            Vector4 skin = skins[(int)((s >> 3) % (uint)skins.Length)];
            skin.w = GuestLooks.Pack(look.second);
            colB[i] = skin;
            for (int k = 0; k < Slots; k++)
            {
                acc[i * Slots + k] = look.Acc(k);
                accCol[i * Slots + k] = LivingGfx.Rgb(look.Col(k), seat); // accessories sit down with their wearer
            }
            thinRank[i] = (Rng.Hash(s) & 0xFFFF) / 65536f;
        }

        float TargetHeight(TouristSim t, int i, byte state, byte anim)
        {
            if (state == TState.Use)
            {
                // On show inside an open-air venue: stand on its deck, or float in its pool.
                Placed p = sim.World.Get(t.Dest[i]);
                if (p != null) return p.baseHeight + (anim == TAnim.Swim ? PoolWater : DeckLift);
            }
            if (anim == TAnim.Swim) return 0f; // the sea surface
            return FootHeight(terrain, sim.World.Nav, t.Pos[i], t.Node[i]);
        }

        /// <summary>Where a guest's feet are in world space (also valid for guests hidden indoors).</summary>
        public Vector3 WorldPosition(int index)
        {
            if (sim == null || index < 0 || index >= capacity) return Vector3.zero;
            TouristSim t = sim.Tourists;
            Vector3 dir = t.Pos[index];
            if (dir.sqrMagnitude < 0.25f) return Vector3.zero;
            float h;
            if (created && !scheduled && index < count && lastId[index] == t.Id[index] && lastAnim[index] != TAnim.Hidden && t.State[index] != TState.Free) h = nHeight[index];
            else h = FootHeight(terrain, sim.World.Nav, dir, t.Node[index]);
            return dir * (radius + h + Lift);
        }

        // ------------------------------------------------------------------ frame build

        /// <summary>Snapshots the simulation and starts the build. Call End later in the same frame.</summary>
        public void Begin(LivingFrame f, int selectedGuest)
        {
            // A build left running by an interrupted frame must finish before its arrays are touched again.
            if (scheduled) { handle.Complete(); scheduled = false; }
            TouristSim t = sim.Tourists;
            int n = Mathf.Min(t.HighWater, capacity);
            count = n;
            selected = selectedGuest;
            material.SetFloat(LivingGfx.Motion, f.Motion);
            if (n == 0) return;

            int frame = f.FrameIndex;
            for (int i = 0; i < n; i++)
            {
                byte st = t.State[i];
                if (st == TState.Free) { lastId[i] = 0; lastAnim[i] = TAnim.Hidden; continue; }
                int id = t.Id[i];
                bool fresh = id != lastId[i];
                if (fresh) { lastId[i] = id; SetupLook(t, i); }
                byte an = t.Anim[i];
                if (an == TAnim.Hidden) { lastAnim[i] = an; lastState[i] = st; continue; }

                // Teleports (arriving, stepping out of a building, onto a dance floor) snap; everything else eases.
                bool snapNow = fresh || lastAnim[i] == TAnim.Hidden || (st == TState.Use) != (lastState[i] == TState.Use);
                int node = t.Node[i];
                bool moving = st == TState.Walk || st == TState.Leave || st == TState.Wander;
                // Height is resampled when the guest crosses to a new grid cell, and otherwise on a
                // staggered timer: often for walkers in view, rarely for anyone standing still or off screen.
                int mask = shown[i] != 0 ? (moving ? 3 : 63) : 31;
                if (snapNow || node != lastNode[i] || ((i + frame) & mask) == 0)
                {
                    target[i] = TargetHeight(t, i, st, an);
                    lastNode[i] = node;
                }
                snap[i] = snapNow ? (byte)1 : (byte)0;
                lastAnim[i] = an; lastState[i] = st;
            }

            NativeArray<Vector3>.Copy(t.Pos, nPos, n);
            NativeArray<Vector3>.Copy(t.Heading, nHeading, n);
            NativeArray<byte>.Copy(t.State, nState, n);
            NativeArray<byte>.Copy(t.Anim, nAnim, n);
            NativeArray<uint>.Copy(t.Seed, nSeed, n);
            NativeArray<float>.Copy(target, nTarget, n);
            NativeArray<byte>.Copy(snap, nSnap, n);
            NativeArray<float>.Copy(scale, nScale, n);
            NativeArray<float>.Copy(pace, nPace, n);

            var job = new CrowdBuildJob
            {
                Pos = nPos, Heading = nHeading, State = nState, Anim = nAnim, Seed = nSeed,
                TargetHeight = nTarget, Snap = nSnap, Scale = nScale, Pace = nPace,
                Height = nHeight, Matrix = nMatrix, AnimOut = nAnimOut, Key = nKey,
                CamPos = f.CamPos, CamDir = f.Planet.CameraDir,
                PlaneL = f.PlaneL, PlaneR = f.PlaneR, PlaneT = f.PlaneT, PlaneB = f.PlaneB, PlaneN = f.PlaneN,
                VisibleCos = f.Planet.VisibleCos(0.1f), Radius = radius, Lift = Lift,
                Smooth = 1f - Mathf.Exp(-Mathf.Min(f.Dt, 0.1f) * 12f),
                CullRadius = 0.8f + GrowAmount * 0.4f,
                GrowStart = GrowStart, GrowInvRange = 1f / (GrowEnd - GrowStart), GrowAmount = GrowAmount
            };
            if (UseJobs)
            {
                handle = job.Schedule(n, 128);
                scheduled = true;
                JobHandle.ScheduleBatchedJobs();
            }
            else
            {
                for (int i = 0; i < n; i++) job.Execute(i);
            }
        }

        /// <summary>Waits for the build, sorts guests into detail levels and fills the draw batches.</summary>
        public void End(LivingFrame f, Markers markers)
        {
            for (int b = 0; b < batches.Length; b++) batches[b].ResetStats();
            if (scheduled) { handle.Complete(); scheduled = false; }
            int n = count;
            TouristSim t = sim.Tourists;
            n = Mathf.Min(n, t.HighWater);
            VisibleGuests = 0; DetailedGuests = 0;
            if (n > 0) NativeArray<float>.Copy(nKey, keys, n);

            // Pass 1: who is in view, how far away are they, how busy is it around the focus.
            Array.Clear(hist, 0, HistBuckets);
            const float maxSqr = DetailRange * DetailRange;
            const float histScale = HistBuckets / maxSqr;
            int visible = 0, near = 0, inRange = 0;
            Vector3 focus = f.Focus;
            float focusCos = Mathf.Cos(NearRadius / radius);
            Vector3[] pos = t.Pos;
            for (int i = 0; i < n; i++)
            {
                float k = keys[i];
                if (k < 0f || t.State[i] == TState.Free) { shown[i] = 0; keys[i] = -1f; continue; }
                shown[i] = 1; visible++;
                if (k < maxSqr)
                {
                    int bucket = (int)(k * histScale);
                    hist[bucket < HistBuckets ? bucket : HistBuckets - 1]++;
                    inRange++;
                }
                Vector3 p = pos[i];
                if (p.x * focus.x + p.y * focus.y + p.z * focus.z > focusCos) near++;
            }
            DensityNearFocus = Mathf.Clamp01(near / 45f);

            // (b) The detail budget goes to the nearest guests: find the distance that contains it.
            int budget = f.Altitude > AllImpostorAltitude ? 0 : Mathf.Max(0, f.Profile.crowdDetailed);
            float cutoff = CutoffFor(f, budget, inRange);
            int detailEstimate = Mathf.Min(budget, inRange);
            // Ease the boundary so guests near it do not flip-flop while the camera drifts.
            cutoffSmooth = cutoff < cutoffSmooth * 0.5f || cutoffSmooth <= 0f ? cutoff : Mathf.Lerp(cutoffSmooth, cutoff, 0.35f);
            if (budget == 0) cutoffSmooth = 0f;
            DetailCutoffSqr = cutoffSmooth;

            // (e) Thinning only when the view holds more than the total budget, and only among impostors.
            int total = Mathf.Max(budget, f.Profile.crowdTotal);
            float keepTarget = 1f;
            if (visible > total && visible > detailEstimate) keepTarget = Mathf.Clamp01((total - detailEstimate) / (float)(visible - detailEstimate));
            keepSmooth = Mathf.MoveTowards(keepSmooth, keepTarget, 0.02f);
            float keep = keepSmooth > 0.999f ? 2f : keepSmooth;

            // Pass 2: fill the batches.
            int detailed = 0, drawn = 0;
            float cut = cutoffSmooth;
            byte[] flags = t.Flags;
            for (int i = 0; i < n; i++)
            {
                float k = keys[i];
                if (k < 0f) continue;
                bool special = i == selected || (flags[i] & TFlag.Vip) != 0;
                Matrix4x4 m = nMatrix[i];
                Vector4 a = nAnimOut[i];
                if (budget > 0 && k < maxSqr && ((k < cut && detailed < budget) || special))
                {
                    int b = body[i];
                    if (LivingMeshes.StaysUpright(b) && (a.y == TAnim.Swim || a.y == TAnim.Sleep || a.y == TAnim.Relax)) { a.y = TAnim.Idle; a.z = 1.6f; }
                    batches[b].Add(m, colA[i], colB[i], a);
                    for (int s = 0, o = i * Slots; s < Slots; s++)
                    {
                        byte id = acc[o + s];
                        if (id != GuestLooks.None) batches[FirstAccessory + id].Add(m, accCol[o + s], colB[i], a);
                    }
                    detailed++;
                }
                else
                {
                    if (!special && thinRank[i] > keep) continue;
                    a.y = StaticAnim;
                    batches[Impostor].Add(m, colA[i], colB[i], a);
                }
                drawn++;
                if (special && markers != null)
                {
                    var at = new Vector3(m.m03, m.m13, m.m23);
                    float tall = 0.24f * a.w;
                    if ((flags[i] & TFlag.Vip) != 0) markers.Star(f, at, pos[i], tall);
                    if (i == selected) markers.Select(f, at, pos[i], tall);
                }
            }
            VisibleGuests = drawn; DetailedGuests = detailed;
        }

        float CutoffFor(LivingFrame f, int budget, int inRange)
        {
            const float maxSqr = DetailRange * DetailRange;
            if (budget <= 0) return 0f;
            if (inRange <= budget) return maxSqr;
            int acc = 0;
            for (int b = 0; b < HistBuckets; b++)
            {
                int c = hist[b];
                if (acc + c > budget) return (b + (budget - acc) / (float)Mathf.Max(1, c)) * (maxSqr / HistBuckets);
                acc += c;
            }
            return maxSqr;
        }

        /// <summary>
        /// Adds a non-guest figure (staff) to the same batches, choosing body or impostor by distance. Returns
        /// true when it got a full body, which is when its accessories should be added too.
        /// </summary>
        public bool AddFigure(LivingFrame f, int bodyKind, in Matrix4x4 matrix, Vector4 clothes, Vector4 skin, Vector4 anim)
        {
            float dx = matrix.m03 - f.CamPos.x, dy = matrix.m13 - f.CamPos.y, dz = matrix.m23 - f.CamPos.z;
            float d2 = dx * dx + dy * dy + dz * dz;
            if (d2 < DetailCutoffSqr) { batches[Mathf.Clamp(bodyKind, 0, LivingMeshes.BodyCount - 1)].Add(matrix, clothes, skin, anim); return true; }
            anim.y = StaticAnim; batches[Impostor].Add(matrix, clothes, skin, anim);
            return false;
        }

        /// <summary>Hair, hat or sunglasses for a figure added with <see cref="AddFigure"/>: same matrix, skin and animation.</summary>
        public void AddAccessory(int accessory, in Matrix4x4 matrix, Vector4 colour, Vector4 skin, Vector4 anim)
        {
            if (accessory >= 0 && accessory < LivingMeshes.AccessoryCount) batches[FirstAccessory + accessory].Add(matrix, colour, skin, anim);
        }

        /// <summary>Scale-up applied to far-away figures so they stay visible; matches what the job does for guests.</summary>
        public static float DistanceGrow(float distance)
        {
            return 1f + GrowAmount * LivingMath.Smooth01((distance - GrowStart) / (GrowEnd - GrowStart));
        }

        public void Flush()
        {
            for (int b = 0; b < batches.Length; b++) batches[b].Flush();
        }
    }
}
