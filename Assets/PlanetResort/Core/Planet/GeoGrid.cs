using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>
    /// Subdivided icosahedron: the single spatial structure shared by terrain, navigation and construction.
    /// Vertices are near-uniformly spaced, every vertex has 5 or 6 neighbours, and there are no seams or
    /// poles, which is what makes the whole planet equally buildable.
    /// Triangles are emitted depth-first so each chunk (a level-1 face) owns a contiguous triangle range.
    /// </summary>
    public sealed class GeoGrid
    {
        public const int MaxNeighbours = 6;
        public const int ChunkCount = 80;

        public readonly int Level;
        public readonly Vector3[] Verts;
        public readonly int[] Tris;
        /// <summary>Flattened neighbour table, 6 slots per vertex, -1 padded.</summary>
        public readonly int[] Nb;
        /// <summary>Flattened incident-triangle table, 6 slots per vertex, -1 padded.</summary>
        public readonly int[] VertTris;
        public readonly int TrisPerChunk;
        /// <summary>Mean angular distance between neighbouring vertices, in radians.</summary>
        public readonly float EdgeAngle;

        public int VertexCount => Verts.Length;
        public int TriangleCount => Tris.Length / 3;

        static readonly Dictionary<int, GeoGrid> Cache = new Dictionary<int, GeoGrid>();

        public static GeoGrid Get(int level)
        {
            lock (Cache)
            {
                if (!Cache.TryGetValue(level, out GeoGrid g)) Cache[level] = g = new GeoGrid(level);
                return g;
            }
        }

        GeoGrid(int level)
        {
            Level = Mathf.Max(1, level);
            var verts = new List<Vector3>(10 * (1 << (2 * Level)) + 2);
            var tris = new List<int>(60 * (1 << (2 * Level)));
            var mid = new Dictionary<long, int>();

            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] ico =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < 12; i++) verts.Add(ico[i].normalized);
            int[] faces =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            for (int f = 0; f < 20; f++)
                Subdivide(faces[f * 3], faces[f * 3 + 1], faces[f * 3 + 2], Level, verts, tris, mid); // Cross(b-a, c-a) points outward = Unity front face

            Verts = verts.ToArray();
            Tris = tris.ToArray();
            TrisPerChunk = TriangleCount / ChunkCount;

            int n = Verts.Length;
            Nb = new int[n * MaxNeighbours];
            VertTris = new int[n * MaxNeighbours];
            for (int i = 0; i < Nb.Length; i++) { Nb[i] = -1; VertTris[i] = -1; }
            for (int ti = 0; ti < Tris.Length; ti += 3)
            {
                int a = Tris[ti], b = Tris[ti + 1], c = Tris[ti + 2];
                AddNb(a, b); AddNb(b, a); AddNb(b, c); AddNb(c, b); AddNb(c, a); AddNb(a, c);
                AddTri(a, ti / 3); AddTri(b, ti / 3); AddTri(c, ti / 3);
            }
            EdgeAngle = SphereMath.Angle(Verts[Tris[0]], Verts[Tris[1]]);
        }

        int Midpoint(int a, int b, List<Vector3> verts, Dictionary<long, int> mid)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (mid.TryGetValue(key, out int m)) return m;
            m = verts.Count;
            verts.Add((verts[a] + verts[b]).normalized);
            mid[key] = m;
            return m;
        }

        void Subdivide(int a, int b, int c, int depth, List<Vector3> verts, List<int> tris, Dictionary<long, int> mid)
        {
            if (depth == 0) { tris.Add(a); tris.Add(b); tris.Add(c); return; }
            int ab = Midpoint(a, b, verts, mid), bc = Midpoint(b, c, verts, mid), ca = Midpoint(c, a, verts, mid);
            Subdivide(a, ab, ca, depth - 1, verts, tris, mid);
            Subdivide(ab, b, bc, depth - 1, verts, tris, mid);
            Subdivide(ca, bc, c, depth - 1, verts, tris, mid);
            Subdivide(ab, bc, ca, depth - 1, verts, tris, mid);
        }

        void AddNb(int v, int other)
        {
            int o = v * MaxNeighbours;
            for (int i = 0; i < MaxNeighbours; i++)
            {
                if (Nb[o + i] == other) return;
                if (Nb[o + i] < 0) { Nb[o + i] = other; return; }
            }
        }

        void AddTri(int v, int tri)
        {
            int o = v * MaxNeighbours;
            for (int i = 0; i < MaxNeighbours; i++)
                if (VertTris[o + i] < 0) { VertTris[o + i] = tri; return; }
        }

        public int ChunkOfTriangle(int tri) => tri / TrisPerChunk;

        /// <summary>
        /// Nearest vertex to a unit direction by greedy ascent over neighbours. With a hint (for example an
        /// agent's previous vertex) this is effectively O(1); without one it starts from the best corner of
        /// the icosahedron and takes at most a few dozen steps.
        /// </summary>
        public int Nearest(Vector3 dir, int hint = -1)
        {
            int cur = hint;
            float best;
            if (cur < 0 || cur >= Verts.Length)
            {
                cur = 0; best = Vector3.Dot(Verts[0], dir);
                for (int i = 1; i < 12; i++)
                {
                    float d = Vector3.Dot(Verts[i], dir);
                    if (d > best) { best = d; cur = i; }
                }
            }
            else best = Vector3.Dot(Verts[cur], dir);

            while (true)
            {
                int o = cur * MaxNeighbours, next = -1;
                for (int i = 0; i < MaxNeighbours; i++)
                {
                    int nb = Nb[o + i];
                    if (nb < 0) break;
                    float d = Vector3.Dot(Verts[nb], dir);
                    if (d > best) { best = d; next = nb; }
                }
                if (next < 0) return cur;
                cur = next;
            }
        }

        /// <summary>Triangle containing dir plus barycentric weights. Falls back to the closest incident triangle.</summary>
        public void Locate(Vector3 dir, int nearestVertex, out int a, out int b, out int c, out float wa, out float wb, out float wc)
        {
            int o = nearestVertex * MaxNeighbours;
            float bestMin = float.NegativeInfinity;
            a = b = c = nearestVertex; wa = 1f; wb = wc = 0f;
            for (int i = 0; i < MaxNeighbours; i++)
            {
                int tri = VertTris[o + i];
                if (tri < 0) break;
                int ia = Tris[tri * 3], ib = Tris[tri * 3 + 1], ic = Tris[tri * 3 + 2];
                Vector3 pa = Verts[ia], pb = Verts[ib], pc = Verts[ic];
                // Spherical barycentrics via signed volumes.
                float u = Vector3.Dot(dir, Vector3.Cross(pb, pc));
                float v = Vector3.Dot(dir, Vector3.Cross(pc, pa));
                float w = Vector3.Dot(dir, Vector3.Cross(pa, pb));
                float sum = u + v + w;
                if (Mathf.Abs(sum) < 1e-12f) continue;
                u /= sum; v /= sum; w /= sum;
                float min = Mathf.Min(u, Mathf.Min(v, w));
                if (min > bestMin)
                {
                    bestMin = min; a = ia; b = ib; c = ic;
                    wa = Mathf.Clamp01(u); wb = Mathf.Clamp01(v); wc = Mathf.Clamp01(w);
                    if (min >= 0f) break;
                }
            }
            float s = wa + wb + wc;
            if (s > 1e-6f) { wa /= s; wb /= s; wc /= s; } else { wa = 1f; wb = wc = 0f; }
        }

        /// <summary>Collects every vertex within 'angle' radians of dir (breadth-first from the nearest vertex).</summary>
        public void Within(Vector3 dir, float angle, List<int> results, int hint = -1)
        {
            results.Clear();
            int start = Nearest(dir, hint);
            float cos = Mathf.Cos(Mathf.Min(angle + EdgeAngle * 0.01f, Mathf.PI));
            results.Add(start);
            visitStamp++;
            if (visit == null || visit.Length != Verts.Length) visit = new int[Verts.Length];
            visit[start] = visitStamp;
            for (int head = 0; head < results.Count; head++)
            {
                int o = results[head] * MaxNeighbours;
                for (int i = 0; i < MaxNeighbours; i++)
                {
                    int nb = Nb[o + i];
                    if (nb < 0) break;
                    if (visit[nb] == visitStamp) continue;
                    visit[nb] = visitStamp;
                    if (Vector3.Dot(Verts[nb], dir) >= cos) results.Add(nb);
                }
            }
            // The seed is always returned even when it lies just outside the radius; callers filter if needed.
        }

        [System.ThreadStatic] static int[] visit;
        [System.ThreadStatic] static int visitStamp;
    }
}
