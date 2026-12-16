using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    public static class Biome
    {
        public const byte Deep = 0, Shallow = 1, Beach = 2, Meadow = 3, Forest = 4, Dry = 5, Rock = 6, Snow = 7, Exotic = 8, Count = 9;
        public static readonly string[] Names = { "deep", "shallow", "beach", "meadow", "forest", "dry", "rock", "snow", "exotic" };
        public static int Index(string name) => System.Array.IndexOf(Names, name);
    }

    /// <summary>
    /// Height, biome and colour for every vertex of the planet grid. Heights are in world units relative to
    /// sea level (negative = seabed). Generation is deterministic from the planet seed; player landscaping is
    /// stored as a sparse delta on top so saves stay small.
    /// </summary>
    public sealed class PlanetTerrain
    {
        public const int GridLevel = 6;
        public const float DeepWater = -0.55f;
        public const float BeachTop = 0.2f;

        public readonly GeoGrid Grid;
        public readonly PlanetDef Def;
        public readonly float Radius;
        public readonly float[] Height;
        public readonly float[] BaseHeight;
        public readonly byte[] Biomes;
        /// <summary>Player paint override: 0 = natural, otherwise biome + 1.</summary>
        public readonly byte[] Paint;
        public readonly Color32[] Colors;
        public readonly bool[] DirtyChunks = new bool[GeoGrid.ChunkCount];
        public bool AnyDirty;
        public int Version;

        readonly byte[] climate; // 0 dry, 1 meadow, 2 forest, 3 exotic
        readonly bool[] polar;
        readonly Color32[] pal = new Color32[Biome.Count];
        readonly int seed;

        public PlanetTerrain(PlanetDef def)
        {
            Def = def;
            Radius = def.radius > 1f ? def.radius : 40f;
            Grid = GeoGrid.Get(GridLevel);
            int n = Grid.VertexCount;
            Height = new float[n]; BaseHeight = new float[n];
            Biomes = new byte[n]; Paint = new byte[n]; Colors = new Color32[n];
            climate = new byte[n]; polar = new bool[n];
            seed = def.seed;

            pal[Biome.Deep] = Palette.Hex(def.deep, new Color32(38, 84, 124, 255));
            pal[Biome.Shallow] = Palette.Hex(def.shallow, new Color32(214, 196, 142, 255));
            pal[Biome.Beach] = Palette.Hex(def.beach, new Color32(244, 226, 170, 255));
            pal[Biome.Meadow] = Palette.Hex(def.meadow, new Color32(134, 199, 92, 255));
            pal[Biome.Forest] = Palette.Hex(def.forest, new Color32(84, 160, 88, 255));
            pal[Biome.Dry] = Palette.Hex(def.dry, new Color32(222, 190, 120, 255));
            pal[Biome.Rock] = Palette.Hex(def.rock, new Color32(150, 140, 135, 255));
            pal[Biome.Snow] = Palette.Hex(def.snow, new Color32(245, 248, 255, 255));
            pal[Biome.Exotic] = Palette.Hex(def.exotic, new Color32(214, 120, 200, 255));

            Generate();
        }

        void Generate()
        {
            var noise = new Noise(seed);
            int n = Grid.VertexCount;
            float cf = Def.continentFreq > 0f ? Def.continentFreq : 1.1f;
            var o1 = new Vector3(17.3f, -4.1f, 9.7f); var o2 = new Vector3(-31.7f, 12.9f, 5.3f); var o3 = new Vector3(3.1f, 27.4f, -19.6f);

            for (int i = 0; i < n; i++)
            {
                Vector3 d = Grid.Verts[i];
                Vector3 p = d * cf + o1;
                var warp = new Vector3(noise.Sample(p * 1.7f + o2), noise.Sample(p * 1.7f + o3), noise.Sample(p * 1.7f - o2)) * 0.22f;
                float c = noise.Fbm(p + warp, 5);
                float e = c - Def.sea;
                float h;
                if (e > 0f)
                {
                    float rolling = 0.6f + 0.4f * noise.Fbm(d * 4.1f + o2, 3);
                    float plains = 0.1f + 0.85f * Mathf.SmoothStep(0f, 1f, e / 0.4f) * rolling;
                    float range = Mathf.SmoothStep(0f, 1f, (noise.Fbm(d * 1.9f + o3, 3) + 0.12f) / 0.4f);
                    float inland = Mathf.SmoothStep(0f, 1f, (e - 0.16f) / 0.26f);
                    float ridge = noise.Ridged(d * 3.3f + o1, 4);
                    float mountains = Mathf.Pow(ridge, 1.7f) * Def.mountain * inland * range;
                    float detail = noise.Fbm(d * 9.5f, 2) * 0.05f * Def.roughness;
                    h = Mathf.Lerp(0.015f, plains + mountains + detail, Mathf.SmoothStep(0f, 1f, e / 0.055f));
                }
                else
                {
                    h = -Mathf.Pow(Mathf.Min(1f, -e / 0.5f), 0.8f) * 2.2f - 0.02f;
                }
                BaseHeight[i] = Height[i] = h;

                float moist = noise.Fbm(d * 2.3f + o3 * 2f, 3) * 0.5f + 0.5f;
                float patch = noise.Fbm(d * 3.1f - o1 * 3f, 2) * 0.5f + 0.5f;
                climate[i] = Def.exoticAmount > 0f && patch > 1f - Def.exoticAmount ? (byte)3 : moist < Def.dryness ? (byte)0 : moist > 0.6f ? (byte)2 : (byte)1;
                float lat = Mathf.Abs(d.y) + noise.Sample(d * 5f) * 0.05f;
                polar[i] = lat > Def.snowLat;
            }
            for (int i = 0; i < n; i++) Classify(i);
            for (int c = 0; c < DirtyChunks.Length; c++) DirtyChunks[c] = true;
            AnyDirty = true;
        }

        public float Slope(int v)
        {
            int o = v * GeoGrid.MaxNeighbours;
            float h = Height[v], max = 0f;
            for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
            {
                int nb = Grid.Nb[o + i];
                if (nb < 0) break;
                float dh = Mathf.Abs(Height[nb] - h);
                if (dh > max) max = dh;
            }
            return max;
        }

        void Classify(int v)
        {
            float h = Height[v];
            byte b;
            if (h < DeepWater) b = Biome.Deep;
            else if (h < 0f) b = Biome.Shallow;
            else if (Paint[v] != 0) b = (byte)(Paint[v] - 1);
            else if (polar[v] && h > 0.06f) b = Biome.Snow;
            else if (h < BeachTop) b = Biome.Beach;
            else if (h > Def.mountain * 0.62f + 0.9f) b = Biome.Snow;
            else if (Slope(v) > 0.42f) b = Biome.Rock;
            else b = climate[v] == 0 ? Biome.Dry : climate[v] == 2 ? Biome.Forest : climate[v] == 3 ? Biome.Exotic : Biome.Meadow;
            Biomes[v] = b;

            Color32 col;
            if (h < 0f)
            {
                float t = Mathf.Clamp01(-h / 1.6f);
                col = Palette.Lerp(pal[Biome.Shallow], pal[Biome.Deep], t);
            }
            else
            {
                col = pal[b];
                if (Paint[v] == 0)
                {
                    // Soft transitions: sand bleeds into grass, grass darkens with altitude.
                    if (b != Biome.Beach && b != Biome.Snow && h < BeachTop + 0.18f) col = Palette.Lerp(pal[Biome.Beach], col, (h - BeachTop * 0.6f) / 0.26f);
                    if (b == Biome.Meadow || b == Biome.Forest || b == Biome.Dry) col = Palette.Lerp(col, pal[Biome.Rock], Mathf.Clamp01((h - 1.6f) / 3f) * 0.6f);
                }
                float jitter = 0.94f + Rng.Hash01(v, seed) * 0.12f;
                col = Palette.Scale(col, jitter);
            }
            col.a = 255;
            Colors[v] = col;
        }

        void MarkDirty(int v)
        {
            int o = v * GeoGrid.MaxNeighbours;
            for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
            {
                int tri = Grid.VertTris[o + i];
                if (tri < 0) break;
                DirtyChunks[Grid.ChunkOfTriangle(tri)] = true;
            }
            AnyDirty = true;
        }

        /// <summary>Re-derives biome and colour for edited vertices (and their neighbours, whose slope changed).</summary>
        public void Refresh(IList<int> verts)
        {
            for (int k = 0; k < verts.Count; k++)
            {
                int v = verts[k];
                Classify(v); MarkDirty(v);
                int o = v * GeoGrid.MaxNeighbours;
                for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
                {
                    int nb = Grid.Nb[o + i];
                    if (nb < 0) break;
                    Classify(nb); MarkDirty(nb);
                }
            }
            Version++;
        }

        public void RefreshAll()
        {
            for (int i = 0; i < Height.Length; i++) Classify(i);
            for (int c = 0; c < DirtyChunks.Length; c++) DirtyChunks[c] = true;
            AnyDirty = true; Version++;
        }

        /// <summary>Interpolated terrain height at any direction.</summary>
        public float SampleHeight(Vector3 dir, int hint = -1)
        {
            int v = Grid.Nearest(dir, hint);
            Grid.Locate(dir, v, out int a, out int b, out int c, out float wa, out float wb, out float wc);
            return Height[a] * wa + Height[b] * wb + Height[c] * wc;
        }

        /// <summary>Height things stand at: the ground, or the sea surface when over water.</summary>
        public float WalkHeight(Vector3 dir, int hint = -1) => Mathf.Max(0f, SampleHeight(dir, hint));

        public Vector3 SurfacePoint(Vector3 dir, float extra = 0f) => dir * (Radius + SampleHeight(dir) + extra);

        public Vector3 VertexPoint(int v) => Grid.Verts[v] * (Radius + Height[v]);

        public Vector3 VertexNormal(int v)
        {
            // Area-weighted normal from the incident triangles.
            int o = v * GeoGrid.MaxNeighbours;
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
            {
                int tri = Grid.VertTris[o + i];
                if (tri < 0) break;
                Vector3 a = VertexPoint(Grid.Tris[tri * 3]), b = VertexPoint(Grid.Tris[tri * 3 + 1]), c = VertexPoint(Grid.Tris[tri * 3 + 2]);
                sum += Vector3.Cross(b - a, c - a);
            }
            return sum.sqrMagnitude > 1e-12f ? sum.normalized : Grid.Verts[v];
        }

        /// <summary>Exports landscaping as (vertex, height) pairs for saving.</summary>
        public void GetSculpt(List<int> verts, List<float> heights, List<int> paintVerts, List<int> paintValues)
        {
            for (int i = 0; i < Height.Length; i++)
            {
                if (Mathf.Abs(Height[i] - BaseHeight[i]) > 0.0005f) { verts.Add(i); heights.Add(Height[i]); }
                if (Paint[i] != 0) { paintVerts.Add(i); paintValues.Add(Paint[i]); }
            }
        }

        public void ApplySculpt(int[] verts, float[] heights, int[] paintVerts, int[] paintValues)
        {
            if (verts != null && heights != null)
                for (int i = 0; i < verts.Length && i < heights.Length; i++)
                    if (verts[i] >= 0 && verts[i] < Height.Length) Height[verts[i]] = heights[i];
            if (paintVerts != null && paintValues != null)
                for (int i = 0; i < paintVerts.Length && i < paintValues.Length; i++)
                    if (paintVerts[i] >= 0 && paintVerts[i] < Paint.Length) Paint[paintVerts[i]] = (byte)paintValues[i];
            RefreshAll();
        }

        /// <summary>Picks a pleasant coastal spot to start the camera on: flat land near a beach.</summary>
        /// <summary>
        /// Where the camera opens on a new planet: the most room to build, with some coast in view. Shortlists
        /// gentle, low, flat-ish spots first, then compares how much buildable ground surrounds each.
        /// </summary>
        public Vector3 FindStartSite()
        {
            const int Shortlist = 48;
            var candidates = new List<KeyValuePair<float, int>>();
            for (int v = 0; v < Height.Length; v += 3)
            {
                float h = Height[v];
                if (h < 0.15f || h > 0.9f) continue;
                Vector3 d = Grid.Verts[v];
                if (Mathf.Abs(d.y) > 0.75f) continue; // keep clear of the poles and their ice
                float score = -Mathf.Abs(d.y) * 0.8f - Slope(v) * 6f - Mathf.Abs(h - 0.4f);
                int o = v * GeoGrid.MaxNeighbours; int land = 0;
                for (int i = 0; i < GeoGrid.MaxNeighbours; i++) { int nb = Grid.Nb[o + i]; if (nb >= 0 && Height[nb] > 0.1f && Height[nb] < 1f) land++; }
                score += land * 0.3f + Rng.Hash01(v, seed) * 0.2f;
                candidates.Add(new KeyValuePair<float, int>(score, v));
            }
            if (candidates.Count == 0) return Grid.Verts[0];
            candidates.Sort((x, y) => y.Key.CompareTo(x.Key));
            // Spread the shortlist across the planet rather than taking 48 neighbours of the same hillside.
            var picked = new List<int>();
            foreach (var c in candidates)
            {
                bool close = false;
                foreach (int p in picked) if (Vector3.Dot(Grid.Verts[p], Grid.Verts[c.Value]) > 0.985f) { close = true; break; }
                if (close) continue;
                picked.Add(c.Value);
                if (picked.Count >= Shortlist) break;
            }
            var near = new List<int>(); var far = new List<int>();
            int best = picked[0]; float bestScore = float.NegativeInfinity;
            foreach (int v in picked)
            {
                Grid.Within(Grid.Verts[v], 12f / Radius, near, v);
                int good = 0;
                foreach (int u in near) if (Height[u] > 0.08f && Height[u] < 1.2f && Slope(u) < 0.25f) good++;
                Grid.Within(Grid.Verts[v], 22f / Radius, far, v);
                int sea = 0;
                foreach (int u in far) if (Height[u] < -0.1f) sea++;
                float buildable = good / (float)Mathf.Max(1, near.Count), seaShare = sea / (float)Mathf.Max(1, far.Count);
                float score = buildable * 6f - Mathf.Abs(seaShare - 0.3f) * 2f - Mathf.Abs(Grid.Verts[v].y) * 0.8f;
                if (score > bestScore) { bestScore = score; best = v; }
            }
            return Grid.Verts[best];
        }
    }
}
