using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>Builds renderable geometry for the planet: terrain chunks, the ocean shell and path ribbons.</summary>
    public static class TerrainMesher
    {
        [System.ThreadStatic] static int[] remap;
        [System.ThreadStatic] static int[] stamp;
        [System.ThreadStatic] static int stampId;

        /// <summary>One of the 80 terrain chunks, with shared smooth-shaded vertices.</summary>
        public static void BuildChunk(PlanetTerrain t, int chunk, MeshData m)
        {
            m.Clear();
            GeoGrid g = t.Grid;
            if (remap == null || remap.Length != g.VertexCount) { remap = new int[g.VertexCount]; stamp = new int[g.VertexCount]; }
            stampId++;
            int first = chunk * g.TrisPerChunk * 3, last = first + g.TrisPerChunk * 3;
            for (int i = first; i < last; i++)
            {
                int v = g.Tris[i];
                if (stamp[v] != stampId)
                {
                    stamp[v] = stampId;
                    remap[v] = m.Add(t.VertexPoint(v), t.VertexNormal(v), t.Colors[v], Vector2.zero);
                }
                m.T.Add(remap[v]);
            }
        }

        public static Vector3 ChunkCentre(GeoGrid g, int chunk)
        {
            int first = chunk * g.TrisPerChunk * 3;
            // The four level-1 children are emitted corner, corner, corner, centre; averaging a spread of
            // triangles gives a stable centre for horizon culling.
            Vector3 sum = Vector3.zero;
            int step = Mathf.Max(1, g.TrisPerChunk / 16) * 3;
            for (int i = first; i < first + g.TrisPerChunk * 3; i += step) sum += g.Verts[g.Tris[i]];
            return sum.normalized;
        }

        /// <summary>
        /// Sea surface at sea level. Only triangles near or over water are emitted. Vertex alpha encodes
        /// shallowness (1 at the shoreline, 0 over deep water) for shore foam and colour in the shader.
        /// </summary>
        public static void BuildOcean(PlanetTerrain t, MeshData m, int level = 5)
        {
            m.Clear();
            GeoGrid g = GeoGrid.Get(level);
            int n = g.VertexCount;
            var h = new float[n];
            var index = new int[n];
            int hint = -1;
            for (int i = 0; i < n; i++)
            {
                hint = t.Grid.Nearest(g.Verts[i], hint);
                h[i] = t.SampleHeight(g.Verts[i], hint);
                index[i] = -1;
            }
            for (int ti = 0; ti < g.Tris.Length; ti += 3)
            {
                int a = g.Tris[ti], b = g.Tris[ti + 1], c = g.Tris[ti + 2];
                if (h[a] > 0.35f && h[b] > 0.35f && h[c] > 0.35f) continue;
                for (int k = 0; k < 3; k++)
                {
                    int v = g.Tris[ti + k];
                    if (index[v] < 0)
                    {
                        float shallow = Mathf.Clamp01(1f + h[v] / 0.9f);
                        var col = new Color32(255, 255, 255, (byte)(shallow * 255f));
                        index[v] = m.Add(g.Verts[v] * t.Radius, g.Verts[v], col, Vector2.zero);
                    }
                    m.T.Add(index[v]);
                }
            }
        }

        /// <summary>
        /// Ribbon for one path, draped on the terrain with three vertices per cross-section. Over water it
        /// lifts into a boardwalk automatically, so players can bridge lagoons without a separate tool.
        /// </summary>
        public static void BuildPath(PlanetTerrain t, IList<Vector3> pts, float width, Color32 colour, Color32 edge, Color32 boardwalk, float lift, MeshData m)
        {
            m.Clear();
            int n = pts.Count;
            if (n == 0) return;
            float R = t.Radius, half = width * 0.5f;
            colour.a = 0; edge.a = 0; boardwalk.a = 0;
            int hint = -1;

            Vector3 SurfaceAt(Vector3 dir, out bool wet)
            {
                hint = t.Grid.Nearest(dir, hint);
                float h = t.SampleHeight(dir, hint);
                wet = h < 0.04f;
                return dir * (R + Mathf.Max(h, 0.1f) + lift);
            }

            if (n == 1)
            {
                Disc(pts[0], SphereMath.Forward(pts[0], 0f), 0f, Mathf.PI * 2f);
                return;
            }

            int prev = -1;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = pts[i];
                Vector3 tan = SphereMath.Heading(i > 0 ? pts[i - 1] : d, i < n - 1 ? pts[i + 1] : d);
                if (i == 0) tan = SphereMath.Heading(d, pts[1]); else if (i == n - 1) tan = -SphereMath.Heading(d, pts[n - 2]);
                Vector3 side = Vector3.Cross(d, tan).normalized; // right-hand side of travel
                Vector3 dl = (d * R - side * half).normalized, dr = (d * R + side * half).normalized;
                Vector3 pc = SurfaceAt(d, out bool wet);
                Vector3 pl = SurfaceAt(dl, out bool wl), pr = SurfaceAt(dr, out bool wr);
                bool bridge = wet || wl || wr;
                if (bridge)
                {
                    // Keep the deck level across its width.
                    float r = Mathf.Max(pc.magnitude, Mathf.Max(pl.magnitude, pr.magnitude));
                    pc = d * r; pl = dl * r; pr = dr * r;
                }
                Color32 cc = bridge ? boardwalk : colour, ce = bridge ? Palette.Scale(boardwalk, 0.82f) : edge;
                int o = m.Add(pl, dl, ce, Vector2.zero); m.Add(pc, d, cc, Vector2.zero); m.Add(pr, dr, ce, Vector2.zero);
                if (prev >= 0)
                {
                    m.Tri(prev, o, o + 1); m.Tri(prev, o + 1, prev + 1);
                    m.Tri(prev + 1, o + 1, o + 2); m.Tri(prev + 1, o + 2, prev + 2);
                }
                prev = o;
            }
            // Round caps make ends tidy and let overlapping paths read as junctions.
            Vector3 startTan = SphereMath.Heading(pts[0], pts[1]);
            Disc(pts[0], startTan, Mathf.PI * 0.5f, Mathf.PI);
            Vector3 endTan = -SphereMath.Heading(pts[n - 1], pts[n - 2]);
            Disc(pts[n - 1], endTan, -Mathf.PI * 0.5f, Mathf.PI);

            void Disc(Vector3 d, Vector3 forward, float startAngle, float sweep)
            {
                Vector3 centre = SurfaceAt(d, out bool wet);
                Color32 cc = wet ? boardwalk : colour, ce = wet ? Palette.Scale(boardwalk, 0.82f) : edge;
                Vector3 right = Vector3.Cross(d, forward).normalized;
                int c = m.Add(centre, d, cc, Vector2.zero);
                const int seg = 8;
                int steps = sweep > Mathf.PI * 1.5f ? seg * 2 : seg;
                for (int s = 0; s <= steps; s++)
                {
                    float a = startAngle + sweep * s / steps;
                    Vector3 rd = (d * R + (forward * Mathf.Cos(a) + right * Mathf.Sin(a)) * half).normalized;
                    Vector3 p = SurfaceAt(rd, out _);
                    if (wet) p = rd * centre.magnitude;
                    m.Add(p, rd, ce, Vector2.zero);
                }
                for (int s = 0; s < steps; s++) m.Tri(c, c + 1 + s, c + 2 + s);
            }
        }
    }
}
