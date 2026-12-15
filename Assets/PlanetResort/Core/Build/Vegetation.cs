using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>
    /// Wild trees, rocks and flowers. At most one item per grid vertex, generated deterministically from the
    /// planet seed, so nothing needs saving except the vertices a player has cleared. Items hide
    /// automatically wherever a building or path covers them and return if it is removed.
    /// </summary>
    public sealed class Vegetation
    {
        public readonly short[] Item;    // index into Defs, -1 = none
        public readonly float[] Scale;
        public readonly float[] Yaw;
        public readonly Vector3[] Dir;   // jittered position
        public readonly ushort[] Covered;
        public readonly bool[] Cleared;
        public readonly List<BuildingDef> Defs = new List<BuildingDef>();
        public int Version;

        readonly PlanetTerrain terrain;
        readonly List<int> scratch = new List<int>();

        public Vegetation(PlanetTerrain t, GameData data)
        {
            terrain = t;
            int n = t.Grid.VertexCount;
            Item = new short[n]; Scale = new float[n]; Yaw = new float[n]; Dir = new Vector3[n];
            Covered = new ushort[n]; Cleared = new bool[n];
            for (int i = 0; i < n; i++) Item[i] = -1;

            var rules = new VegRule[Biome.Count];
            var ruleItems = new int[Biome.Count][];
            if (t.Def.vegetation != null)
            {
                foreach (VegRule r in t.Def.vegetation)
                {
                    int b = Biome.Index(r.biome);
                    if (b < 0 || r.items == null) continue;
                    var idx = new List<int>();
                    foreach (string id in r.items)
                    {
                        BuildingDef d = data.Building(id);
                        if (d == null) continue;
                        int k = Defs.IndexOf(d);
                        if (k < 0) { k = Defs.Count; Defs.Add(d); }
                        idx.Add(k);
                    }
                    if (idx.Count > 0) { rules[b] = r; ruleItems[b] = idx.ToArray(); }
                }
            }

            float jitter = t.Grid.EdgeAngle * 0.38f;
            var noise = new Noise(t.Def.seed + 77);
            for (int v = 0; v < n; v++)
            {
                VegRule r = rules[t.Biomes[v]];
                if (r == null || t.Slope(v) > 0.5f) continue;
                Vector3 d = t.Grid.Verts[v];
                // Clump vegetation into groves and clearings rather than an even sprinkle.
                float clump = Mathf.Clamp01(noise.Fbm(d * 6.5f, 2) * 0.9f + 0.55f);
                var rng = new Rng(Rng.Hash(v, t.Def.seed));
                if (rng.Value > r.density * clump * 1.6f) continue;
                int[] items = ruleItems[t.Biomes[v]];
                Item[v] = (short)items[rng.Range(0, items.Length)];
                Scale[v] = rng.Range(0.75f, 1.3f);
                Yaw[v] = rng.Range(0f, Mathf.PI * 2f);
                SphereMath.Basis(d, out Vector3 e, out Vector3 nn);
                Dir[v] = (d + e * rng.Range(-jitter, jitter) + nn * rng.Range(-jitter, jitter)).normalized;
            }
        }

        public bool Visible(int v) => Item[v] >= 0 && Covered[v] == 0 && !Cleared[v] && terrain.Height[v] > 0.02f;

        public void Cover(Placed p, int sign, float radius)
        {
            float reach = (p.def.BoundRadius + 0.35f) / radius;
            terrain.Grid.Within(p.dir, reach, scratch);
            Apply(scratch, sign);
        }

        public void CoverPath(IList<Vector3> pts, float width, int sign, float radius)
        {
            float reach = (width * 0.5f + 0.3f) / radius;
            int hint = -1;
            for (int i = 0; i < pts.Count; i++)
            {
                hint = terrain.Grid.Nearest(pts[i], hint);
                terrain.Grid.Within(pts[i], reach, scratch, hint);
                Apply(scratch, sign);
            }
        }

        void Apply(List<int> verts, int sign)
        {
            for (int i = 0; i < verts.Count; i++)
            {
                int v = verts[i];
                if (sign > 0) Covered[v]++; else if (Covered[v] > 0) Covered[v]--;
            }
            Version++;
        }

        /// <summary>Bulldozes wild vegetation within a radius. Returns the vertices cleared (for undo).</summary>
        public List<int> Clear(Vector3 dir, float units, float radius)
        {
            var cleared = new List<int>();
            terrain.Grid.Within(dir, units / radius, scratch);
            foreach (int v in scratch)
                if (Item[v] >= 0 && !Cleared[v]) { Cleared[v] = true; cleared.Add(v); }
            if (cleared.Count > 0) Version++;
            return cleared;
        }

        public void SetCleared(IList<int> verts, bool value)
        {
            for (int i = 0; i < verts.Count; i++)
                if (verts[i] >= 0 && verts[i] < Cleared.Length) Cleared[verts[i]] = value;
            Version++;
        }

        public int[] ClearedList()
        {
            var l = new List<int>();
            for (int i = 0; i < Cleared.Length; i++) if (Cleared[i]) l.Add(i);
            return l.ToArray();
        }

        /// <summary>The nearest visible wild item to dir within 'units', or -1.</summary>
        public int Pick(Vector3 dir, float units, float radius)
        {
            terrain.Grid.Within(dir, units / radius, scratch);
            int best = -1; float bestDot = -1f;
            foreach (int v in scratch)
            {
                if (!Visible(v)) continue;
                float d = Vector3.Dot(Dir[v], dir);
                if (d > bestDot) { bestDot = d; best = v; }
            }
            return best;
        }
    }
}
