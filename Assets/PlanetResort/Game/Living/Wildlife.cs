using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Birds wheeling over the coast, crabs on the beaches, hoppers in the meadows, dolphins leaping near
    /// wherever the camera is looking, and the runaway animals of the escape event. None of it is simulated:
    /// positions are closed-form functions of time and a seed, drawn instanced through the Crowd shader and
    /// culled against the horizon like everything else.
    /// </summary>
    public sealed class Wildlife
    {
        const int FlockCount = 5, CritterCount = 44, MaxLeaps = 8;
        const float CritterRange = 70f;

        struct Flock
        {
            public Vector3 anchor, east, north;
            public float rx, ry, w1, w2, phase, altitude, size;
            public int count;
            public Vector4 colour;
        }

        struct Critter
        {
            public Vector3 home, east, north;
            public float r1, r2, w1, w2, phase, size, height;
            public int vertex;
            public bool crab, blocked, sampled;
            public Vector4 colour, accent;
        }

        struct Leap
        {
            public Vector3 dir, heading;
            public float age, life, peak, size;
            public bool splashedOut, splashedIn;
            public Vector4 colour;
        }

        static readonly Vector4[] BirdColours =
        {
            new Vector4(0.98f, 0.98f, 0.96f, 1f), new Vector4(1f, 0.72f, 0.78f, 1f), new Vector4(0.45f, 0.85f, 0.82f, 1f),
            new Vector4(1f, 0.86f, 0.45f, 1f), new Vector4(0.8f, 0.86f, 0.98f, 1f)
        };
        static readonly Vector4[] CrabColours = { new Vector4(0.93f, 0.36f, 0.3f, 1f), new Vector4(1f, 0.56f, 0.28f, 1f), new Vector4(0.86f, 0.32f, 0.5f, 1f) };
        static readonly Vector4[] HopperColours = { new Vector4(0.98f, 0.93f, 0.84f, 1f), new Vector4(0.82f, 0.76f, 0.96f, 1f), new Vector4(0.72f, 0.88f, 0.98f, 1f), new Vector4(0.98f, 0.82f, 0.7f, 1f) };
        static readonly Vector4[] EscapeeColours = { new Vector4(1f, 0.25f, 0.62f, 1f), new Vector4(1f, 0.86f, 0.1f, 1f), new Vector4(0.2f, 0.95f, 0.95f, 1f), new Vector4(0.62f, 1f, 0.25f, 1f) };
        static readonly Vector4 NoCloth = new Vector4(1f, 1f, 1f, 0f);

        readonly Flock[] flocks = new Flock[FlockCount];
        readonly Critter[] critters = new Critter[CritterCount];
        readonly Leap[] leaps = new Leap[MaxLeaps];
        int leapCount;
        float leapTimer = 3f;
        Rng rng;

        ResortSim sim;
        PlanetTerrain terrain;
        Mesh birdMesh, crabMesh, hopperMesh, dolphinMesh;
        CrowdBatch birds, crabs, hoppers, dolphins;

        public void Init(LivingFrame f, Material crowdMaterial)
        {
            sim = f.Sim; terrain = f.Terrain;
            rng = new Rng((uint)sim.Planet.seed * 2654435761u + 77u);
            birdMesh = LivingGfx.Upload(LivingMeshes.Bird(), "Bird", 3f);
            crabMesh = LivingGfx.Upload(LivingMeshes.Crab(), "Crab", 2f);
            hopperMesh = LivingGfx.Upload(LivingMeshes.Hopper(), "Hopper", 4f);
            dolphinMesh = LivingGfx.Upload(LivingMeshes.Dolphin(), "Dolphin", 3f);
            birds = new CrowdBatch(birdMesh, crowdMaterial);
            crabs = new CrowdBatch(crabMesh, crowdMaterial);
            hoppers = new CrowdBatch(hopperMesh, crowdMaterial);
            dolphins = new CrowdBatch(dolphinMesh, crowdMaterial);
            PlaceFlocks();
            PlaceCritters();
        }

        public void Dispose()
        {
            LivingGfx.Destroy(birdMesh); LivingGfx.Destroy(crabMesh); LivingGfx.Destroy(hopperMesh); LivingGfx.Destroy(dolphinMesh);
        }

        // ------------------------------------------------------------------ placement (once, deterministic)

        bool Coastal(int v)
        {
            GeoGrid g = terrain.Grid;
            int o = v * GeoGrid.MaxNeighbours;
            for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
            {
                int nb = g.Nb[o + i];
                if (nb < 0) break;
                if (terrain.Height[nb] < 0f) return true;
            }
            return false;
        }

        void PlaceFlocks()
        {
            GeoGrid g = terrain.Grid;
            int seed = sim.Planet.seed * 17 + 3;
            Vector3 resort = sim.StartSite;
            int n = g.VertexCount;
            for (int fi = 0; fi < FlockCount; fi++)
            {
                float best = float.NegativeInfinity; int pick = -1;
                for (int v = fi; v < n; v += 9)
                {
                    float h = terrain.Height[v];
                    if (h < 0.02f || h > 0.8f) continue;
                    Vector3 d = g.Verts[v];
                    float score = Rng.Hash01(v, seed + fi);
                    // The first two flocks live within sight of the resort; the rest are spread around the globe.
                    float toResort = Vector3.Dot(d, resort);
                    if (fi < 2) score += toResort > 0.93f ? 2f : toResort;
                    if (Coastal(v)) score += 1f;
                    for (int j = 0; j < fi; j++) if (Vector3.Dot(d, flocks[j].anchor) > 0.97f) score -= 4f;
                    if (score > best) { best = score; pick = v; }
                }
                Flock fl;
                fl.anchor = pick >= 0 ? g.Verts[pick] : LivingMath.HashDir(seed, fi);
                SphereMath.Basis(fl.anchor, out fl.east, out fl.north);
                fl.rx = LivingMath.HashRange(seed, fi * 7 + 1, 2.5f, 5f);
                fl.ry = LivingMath.HashRange(seed, fi * 7 + 2, 2f, 4.5f);
                fl.w1 = LivingMath.HashRange(seed, fi * 7 + 3, 0.22f, 0.36f) * ((fi & 1) == 0 ? 1f : -1f);
                fl.w2 = LivingMath.HashRange(seed, fi * 7 + 4, 0.17f, 0.3f);
                fl.phase = LivingMath.Hash01(seed, fi * 7 + 5) * LivingMath.TwoPi;
                fl.altitude = LivingMath.HashRange(seed, fi * 7 + 6, 2.2f, 4.6f);
                fl.count = 6 + (int)(LivingMath.Hash01(seed, fi * 7 + 7) * 6.99f);
                fl.size = LivingMath.HashRange(seed, fi * 7 + 8, 1.1f, 1.5f);
                fl.colour = BirdColours[fi % BirdColours.Length];
                flocks[fi] = fl;
            }
        }

        void PlaceCritters()
        {
            GeoGrid g = terrain.Grid;
            int seed = sim.Planet.seed * 29 + 11;
            Vector3 resort = sim.StartSite;
            int n = g.VertexCount;
            for (int ci = 0; ci < CritterCount; ci++)
            {
                bool crab = (ci & 1) == 0;
                bool nearResort = ci < CritterCount / 2;
                float best = float.NegativeInfinity; int pick = -1;
                for (int v = (ci * 5) % 13; v < n; v += 13)
                {
                    byte b = terrain.Biomes[v];
                    float h = terrain.Height[v];
                    if (crab ? (b != Biome.Beach || h < 0.03f) : ((b != Biome.Meadow && b != Biome.Forest && b != Biome.Exotic && b != Biome.Dry) || h > 1.6f)) continue;
                    Vector3 d = g.Verts[v];
                    float toResort = Vector3.Dot(d, resort);
                    if (nearResort && toResort < 0.86f) continue;
                    float score = Rng.Hash01(v, seed + ci) + (nearResort ? toResort * 0.5f : 0f) - terrain.Slope(v);
                    if (score > best) { best = score; pick = v; }
                }
                Critter c = new Critter();
                c.vertex = pick;
                if (pick >= 0)
                {
                    c.home = g.Verts[pick];
                    SphereMath.Basis(c.home, out c.east, out c.north);
                    c.crab = crab;
                    c.r1 = LivingMath.HashRange(seed, ci * 9 + 1, 0.5f, 1.3f);
                    c.r2 = LivingMath.HashRange(seed, ci * 9 + 2, 0.4f, 1.1f);
                    c.w1 = LivingMath.HashRange(seed, ci * 9 + 3, 0.35f, 0.7f) * (crab ? 1.3f : 1f);
                    c.w2 = LivingMath.HashRange(seed, ci * 9 + 4, 0.3f, 0.6f) * (crab ? 1.3f : 1f);
                    c.phase = LivingMath.Hash01(seed, ci * 9 + 5) * LivingMath.TwoPi;
                    c.size = LivingMath.HashRange(seed, ci * 9 + 6, 0.85f, 1.25f);
                    int col = (int)(LivingMath.Hash01(seed, ci * 9 + 7) * 97f);
                    c.colour = crab ? CrabColours[col % CrabColours.Length] : HopperColours[col % HopperColours.Length];
                    c.accent = crab ? NoCloth : new Vector4(1f, 0.72f, 0.78f, 0f);
                }
                critters[ci] = c;
            }
        }

        // ------------------------------------------------------------------ per frame

        public int Drawn { get; private set; }

        public void Tick(LivingFrame f, Markers markers)
        {
            birds.ResetStats(); crabs.ResetStats(); hoppers.ResetStats(); dolphins.ResetStats();
            DrawBirds(f);
            DrawCritters(f);
            DrawLeaps(f);
            DrawEscapees(f, markers);
            birds.Flush(); crabs.Flush(); hoppers.Flush(); dolphins.Flush();
            Drawn = birds.Drawn + crabs.Drawn + hoppers.Drawn + dolphins.Drawn;
        }

        void DrawBirds(LivingFrame f)
        {
            float R = f.Radius;
            float t = f.LifeTime;
            float flap = f.ReduceMotion ? 7f : 13f;
            for (int fi = 0; fi < FlockCount; fi++)
            {
                Flock fl = flocks[fi];
                // Birds roost after dark: they sink, shrink and vanish as the light goes.
                float awake = LivingMath.Smooth01((sim.Clock.Daylight(fl.anchor) + 0.05f) / 0.22f);
                if (awake <= 0.02f) continue;
                if (!f.VisibleAt(fl.anchor, fl.altitude + 2f, 0.25f)) continue;

                Vector3 c0 = LivingMath.FlockCentre(fl.anchor, fl.east, fl.north, R, t, fl.rx, fl.ry, fl.w1, fl.w2, fl.phase);
                Vector3 c1 = LivingMath.FlockCentre(fl.anchor, fl.east, fl.north, R, t + 0.3f, fl.rx, fl.ry, fl.w1, fl.w2, fl.phase);
                Vector3 c2 = LivingMath.FlockCentre(fl.anchor, fl.east, fl.north, R, t + 0.6f, fl.rx, fl.ry, fl.w1, fl.w2, fl.phase);
                float alt = (fl.altitude + Mathf.Sin(t * 0.13f + fl.phase) * 0.8f) * awake + 0.25f + Mathf.Max(0f, terrain.SampleHeight(c0));
                Vector3 centre = c0 * (R + alt);
                if (!f.InFrustum(centre, 6f)) continue;

                LivingMath.Frame(c0, c1 - c0, out Vector3 right, out Vector3 forward);
                LivingMath.Frame(c1, c2 - c1, out _, out Vector3 forwardNext);
                // Bank into the turn.
                float turn = Vector3.Dot(Vector3.Cross(forward, forwardNext), c0);
                float bank = Mathf.Clamp(turn * 6f, -0.6f, 0.6f) * f.Motion;
                Vector3 up = (c0 + right * bank).normalized;
                right = Vector3.Cross(up, forward).normalized;
                Vector3 fwd = Vector3.Cross(right, up);

                float grow = Mathf.Clamp(Vector3.Distance(centre, f.CamPos) / 45f, 1f, 2.6f);
                float size = fl.size * grow * (0.35f + 0.65f * awake);
                float spacing = 0.6f * grow;
                for (int b = 0; b < fl.count; b++)
                {
                    Vector3 slot = LivingMath.FlockSlot(b, fl.count, t, fl.phase, spacing);
                    Vector3 pos = centre + right * slot.x + up * slot.y + fwd * slot.z;
                    Vector4 anim;
                    anim.x = b * 1.7f + fl.phase; anim.y = 8f; anim.z = flap + (b % 3); anim.w = size;
                    birds.Add(LivingGfx.Basis(pos, right, up, fwd, 1f), NoCloth, fl.colour, anim);
                }
            }
        }

        void DrawCritters(LivingFrame f)
        {
            float R = f.Radius;
            float limit = f.Planet.VisibleCos(0.05f);
            Vector3 camDir = f.Planet.CameraDir;
            float maxSqr = CritterRange * CritterRange;
            NavGraph nav = sim.World.Nav;
            for (int ci = 0; ci < CritterCount; ci++)
            {
                Critter c = critters[ci];
                if (c.vertex < 0) continue;
                if (Vector3.Dot(c.home, camDir) < limit) continue;
                Vector3 homePos = c.home * R;
                if ((homePos - f.CamPos).sqrMagnitude > maxSqr || !f.InFrustum(homePos, 3f)) continue;

                // A building on top of the burrow sends its owner into hiding (checked now and then).
                if (!c.sampled || ((ci + f.FrameIndex) & 63) == 0) c.blocked = !nav.Walkable(c.vertex);
                if (c.blocked) { c.sampled = true; critters[ci] = c; continue; }

                // Uneven pace: scurry, dawdle, scurry.
                float t = f.LifeTime + Mathf.Sin(f.LifeTime * 0.4f + c.phase) * 1.2f;
                float a1 = t * c.w1 + c.phase, a2 = t * c.w2 + c.phase * 1.3f;
                Vector3 dir = (c.home * R + c.east * (Mathf.Cos(a1) * c.r1) + c.north * (Mathf.Sin(a2) * c.r2)).normalized;
                Vector3 heading = c.east * (-Mathf.Sin(a1) * c.w1 * c.r1) + c.north * (Mathf.Cos(a2) * c.w2 * c.r2);
                if (!c.sampled || ((ci + f.FrameIndex) & 3) == 0) { c.height = terrain.SampleHeight(dir, c.vertex); c.sampled = true; }
                critters[ci] = c;
                if (c.height < (c.crab ? -0.08f : 0.01f)) continue; // crabs paddle, hoppers stay dry

                Vector3 pos = dir * (R + Mathf.Max(c.height, -0.03f) + 0.015f);
                float dist = Vector3.Distance(pos, f.CamPos);
                float size = c.size * Mathf.Clamp(dist / 28f, 1f, 2.2f);
                Vector4 anim;
                anim.x = c.phase; anim.y = 9f; anim.z = c.crab ? 15f : 7.5f; anim.w = size;
                // Crabs travel sideways, naturally.
                Vector3 face = c.crab ? Vector3.Cross(dir, heading) : heading;
                if (c.crab) crabs.Add(LivingGfx.Standing(pos, dir, face), NoCloth, c.colour, anim);
                else hoppers.Add(LivingGfx.Standing(pos, dir, face), c.accent, c.colour, anim);
            }
        }

        void DrawLeaps(LivingFrame f)
        {
            float R = f.Radius;
            // Something leaps near the camera focus every few seconds, as long as there is sea to leap from.
            if (!f.Paused && f.Altitude < 48f)
            {
                leapTimer -= f.LifeDt;
                if (leapTimer <= 0f)
                {
                    leapTimer = rng.Range(1.8f, 4.5f) * (f.ReduceMotion ? 2.2f : 1f);
                    TrySpawnPod(f);
                }
            }

            for (int i = leapCount - 1; i >= 0; i--)
            {
                Leap l = leaps[i];
                l.age += f.LifeDt;
                if (l.age >= l.life) { leaps[i] = leaps[--leapCount]; continue; }
                if (l.age < 0f) { leaps[i] = l; continue; }
                float t = l.age / l.life;
                const float depth = 0.3f, travel = 1.5f;
                float h = LivingMath.LeapHeight(t, l.peak, depth) * l.size;
                Vector3 dir = (l.dir * R + l.heading * ((t - 0.5f) * travel * l.size)).normalized;
                Vector3 surface = dir * R;
                if (!l.splashedOut && h > -0.05f)
                {
                    l.splashedOut = true;
                    if (Effects.Instance != null) Effects.Instance.Splash(surface, dir);
                }
                if (!l.splashedIn && t > 0.5f && h < 0.02f)
                {
                    l.splashedIn = true;
                    if (Effects.Instance != null) Effects.Instance.Splash(surface, dir);
                    Audio.PlayAt(Sfx.Splash, surface, 0.35f);
                }
                leaps[i] = l;

                // Nose follows the arc: up on the way out, down on the way in.
                LivingMath.Frame(dir, l.heading, out Vector3 right, out Vector3 flat);
                float slope = LivingMath.LeapSlope(t, l.peak, depth);
                Vector3 fwd = (flat * travel + dir * slope).normalized;
                Vector3 up = Vector3.Cross(fwd, right);
                Vector3 pos = dir * (R + h);
                if (!f.InFrustum(pos, 1.5f)) continue;
                Vector4 anim;
                anim.x = 0f; anim.y = CrowdRenderer.StaticAnim; anim.z = 0f; anim.w = l.size;
                dolphins.Add(LivingGfx.Basis(pos, right, up, fwd, 1f), NoCloth, l.colour, anim);
            }
        }

        void TrySpawnPod(LivingFrame f)
        {
            float R = f.Radius;
            GeoGrid g = terrain.Grid;
            SphereMath.Basis(f.Focus, out Vector3 east, out Vector3 north);
            for (int attempt = 0; attempt < 5; attempt++)
            {
                float ang = rng.Range(0f, LivingMath.TwoPi);
                float dist = rng.Range(2f, 5f + f.Altitude * 0.4f);
                Vector3 dir = (f.Focus * R + (east * Mathf.Cos(ang) + north * Mathf.Sin(ang)) * dist).normalized;
                int v = g.Nearest(dir);
                // Open water only: deep enough to dive back into, and not under a pier or an overwater villa.
                if (terrain.Height[v] > -0.45f || terrain.SampleHeight(dir, v) > -0.4f || !sim.World.Nav.Walkable(v) || sim.World.Nav.OnPath(v)) continue;
                if (!f.Visible(dir, 0f)) continue;

                float ha = rng.Range(0f, LivingMath.TwoPi);
                SphereMath.Basis(dir, out Vector3 e, out Vector3 n);
                Vector3 heading = e * Mathf.Cos(ha) + n * Mathf.Sin(ha);
                Vector3 side = Vector3.Cross(dir, heading);
                int pod = 1 + (rng.Chance(0.45f) ? 1 : 0) + (rng.Chance(0.2f) ? 1 : 0);
                // Scale with the camera so a leap is an event from up high and not a monster up close.
                float size = Mathf.Clamp(f.Altitude / 14f, 0.9f, 2.6f);
                Vector4 colour = rng.Chance(0.15f) ? new Vector4(1f, 0.66f, 0.76f, 1f) : new Vector4(0.42f, 0.6f, 0.78f, 1f);
                for (int k = 0; k < pod && leapCount < MaxLeaps; k++)
                {
                    float lateral = (k - (pod - 1) * 0.5f) * 0.45f * size;
                    leaps[leapCount++] = new Leap
                    {
                        dir = (dir * R + side * lateral - heading * (k * 0.3f * size)).normalized, heading = heading,
                        age = -0.22f * k, life = rng.Range(1.0f, 1.25f), peak = rng.Range(0.45f, 0.7f), size = size, colour = colour
                    };
                }
                return;
            }
        }

        void DrawEscapees(LivingFrame f, Markers markers)
        {
            List<Escapee> list = sim.Events.Escapees;
            if (list.Count == 0) return;
            float R = f.Radius;
            for (int i = 0; i < list.Count; i++)
            {
                Escapee e = list[i];
                if (e.caught || !f.Visible(e.pos, 0.05f)) continue;
                float h = Mathf.Max(0f, terrain.SampleHeight(e.pos)) + 0.02f;
                Vector3 pos = e.pos * (R + h);
                if (!f.InFrustum(pos, 3f)) continue;
                // Loud, large and bouncing: these are meant to be spotted and tapped, even from high up.
                float dist = Vector3.Distance(pos, f.CamPos);
                float size = Mathf.Clamp(dist * 0.055f, 1.7f, 6f);
                float phase = (e.seed & 1023u) * (LivingMath.TwoPi / 1024f);
                Vector4 anim;
                anim.x = phase; anim.y = 9f; anim.z = 12f; anim.w = size;
                Vector4 colour = EscapeeColours[(int)(e.seed % (uint)EscapeeColours.Length)];
                hoppers.Add(LivingGfx.Standing(pos, e.pos, e.heading), new Vector4(1f, 1f, 1f, 0f), colour, anim);
                if (markers != null) markers.Bang(f, pos, e.pos, 0.22f * size, phase);
            }
        }
    }
}
