using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Soft additive halos over every lit building on the night side: the thing that makes a resort read
    /// as "alive after dark" from orbit. Ordinary buildings glow warm; nightlife venues cycle slowly
    /// through party colours. One instanced quad each, horizon-culled, largest first, capped.
    /// </summary>
    public sealed class NightGlow
    {
        public const int Cap = 250;

        struct Source
        {
            public Vector3 dir;
            public float height, radius, strength, hue;
            public bool party;
            public int uid;
        }

        static readonly Vector3[] Warm =
        {
            new Vector3(1f, 0.86f, 0.55f), new Vector3(1f, 0.74f, 0.42f), new Vector3(1f, 0.93f, 0.72f), new Vector3(1f, 0.8f, 0.6f)
        };
        static readonly System.Comparison<Source> BiggestFirst = (a, b) => b.radius.CompareTo(a.radius);

        readonly List<Source> sources = new List<Source>();
        readonly Dictionary<BuildingDef, float> emissive = new Dictionary<BuildingDef, float>();
        ResortSim sim;
        int builtVersion = -1;

        public int Drawn { get; private set; }

        public void Init(LivingFrame f) { sim = f.Sim; }

        /// <summary>How brightly a building type glows: 0 when it has no emissive parts at all.</summary>
        float EmissiveOf(BuildingDef def)
        {
            if (emissive.TryGetValue(def, out float e)) return e;
            float sum = 0f;
            if (def.parts != null)
                foreach (PartDef p in def.parts) if (p != null && p.e > 0f) sum += p.e;
            e = sum <= 0f ? 0f : Mathf.Clamp01(0.4f + sum * 0.07f);
            emissive[def] = e;
            return e;
        }

        void Rebuild()
        {
            World w = sim.World;
            builtVersion = w.Version;
            sources.Clear();
            for (int i = 0; i < w.Items.Count; i++)
            {
                Placed p = w.Items[i];
                BuildingDef def = p.def;
                float e = EmissiveOf(def);
                if (e <= 0f) continue;
                float h = def.modelHeight > 0f ? def.modelHeight : 1f;
                sources.Add(new Source
                {
                    dir = p.dir, uid = p.uid,
                    height = p.baseHeight + Mathf.Min(h, 3f) * 0.5f * p.scale,
                    radius = Mathf.Max(0.35f, def.BoundRadius * p.scale),
                    strength = e,
                    party = def.cat == "night" || def.night,
                    hue = LivingMath.Hash01(p.uid, 5)
                });
            }
            // Largest first, so when the cap bites it is the street lamps that go, not the nightclubs.
            sources.Sort(BiggestFirst);
        }

        public void Tick(LivingFrame f)
        {
            Drawn = 0;
            if (sim.World.Version != builtVersion) Rebuild();
            if (sources.Count == 0) return;

            float R = f.Radius;
            float limit = f.Planet.VisibleCos(0.06f);
            Vector3 camDir = f.Planet.CameraDir;
            Vector3 sun = sim.Clock.SunDir;
            // Halos widen a little with altitude so a town still sparkles when it is a few pixels across.
            float spread = 1f + f.Altitude / 130f;
            float t = f.LifeTime;
            int drawn = 0;
            for (int i = 0; i < sources.Count && drawn < Cap; i++)
            {
                Source s = sources[i];
                if (Vector3.Dot(s.dir, camDir) < limit) continue;
                // Lights come on through dusk, in step with the emissive ramp in PR_Shade.
                float night = LivingMath.Smooth01((0.05f - Vector3.Dot(s.dir, sun)) / 0.22f);
                if (night <= 0.02f) continue;
                Vector3 centre = s.dir * (R + s.height);
                // Up close a halo would fill the screen (and the fill-rate budget): shrink and soften it with
                // proximity. Near the ground the lit windows do the work; the halos are for the wide shots.
                float dist = Vector3.Distance(centre, f.CamPos);
                float size = (s.radius * 2.6f + 1.1f) * spread * Mathf.Clamp(dist / 40f, 0.45f, 1f);
                size = Mathf.Min(size, dist * 0.35f);
                if (!f.InFrustum(centre, size)) continue;

                Vector3 rgb = s.party ? LivingMath.Hsv(s.hue + t * 0.035f, 0.68f, 1f) : Warm[(s.uid & 0x7fffffff) % Warm.Length];
                float shimmer = 0.93f + 0.07f * Mathf.Sin(t * (s.party ? 5f : 1.7f) + s.hue * 40f) * f.Motion;
                float alpha = night * s.strength * (s.party ? 0.42f : 0.3f) * shimmer * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01((dist - 8f) / 30f));
                // Pulled toward the camera so the glow washes over the building instead of hiding behind it.
                Vector3 pos = centre + (f.CamPos - centre).normalized * (s.radius * 0.9f);
                f.Glow.Add(LivingGfx.Billboard(f, pos, size, size), new Vector4(rgb.x, rgb.y, rgb.z, alpha));
                drawn++;
            }
            Drawn = drawn;
        }
    }
}
