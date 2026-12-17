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
        /// Ribbon for one path, draped on the terrain. The ribbon is laid out on the sphere with three vertices per
        /// cross-section and round end caps, then cut along the terrain's own triangle edges (see Drape), so it
        /// follows every fold of the ground instead of only touching it at its vertices. Over water it lifts into
        /// a boardwalk automatically, so players can bridge lagoons without a separate tool. Overlays drawn without
        /// a depth test cannot be hidden by the ground and pass exact = false to skip the cut (several times cheaper).
        /// </summary>
        public static void BuildPath(PlanetTerrain t, IList<Vector3> pts, float width, Color32 colour, Color32 edge, Color32 boardwalk, float lift, MeshData m, bool exact = true)
        {
            m.Clear();
            int n = pts.Count;
            if (n == 0) return;
            float R = t.Radius, half = width * 0.5f;
            colour.a = 0; edge.a = 0; boardwalk.a = 0;
            Color32 boardEdge = Palette.Scale(boardwalk, 0.82f);
            Drape d = drape ?? (drape = new Drape());
            d.Begin(t, lift);

            if (n == 1)
            {
                float rc = d.Ground(pts[0], out bool wet);
                Disc(pts[0], SphereMath.Forward(pts[0], 0f), 0f, Mathf.PI * 2f, wet, rc);
                d.Emit(m, exact);
                return;
            }

            int prev = -1;
            bool firstBridge = false, lastBridge = false;
            float firstDeck = 0f, lastDeck = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 c = pts[i];
                Vector3 tan = SphereMath.Heading(i > 0 ? pts[i - 1] : c, i < n - 1 ? pts[i + 1] : c);
                if (i == 0) tan = SphereMath.Heading(c, pts[1]); else if (i == n - 1) tan = -SphereMath.Heading(c, pts[n - 2]);
                Vector3 side = Vector3.Cross(c, tan).normalized; // right-hand side of travel
                Vector3 dl = (c * R - side * half).normalized, dr = (c * R + side * half).normalized;
                float rc = d.Ground(c, out bool wet), rl = d.Ground(dl, out bool wl), rr = d.Ground(dr, out bool wr);
                bool bridge = wet || wl || wr;
                // Keep the deck level across its width.
                float deck = Mathf.Max(rc, Mathf.Max(rl, rr));
                Color32 cc = bridge ? boardwalk : colour, ce = bridge ? boardEdge : edge;
                int o = d.Vertex(dl, ce, bridge, bridge ? deck : rl);
                d.Vertex(c, cc, bridge, bridge ? deck : rc);
                d.Vertex(dr, ce, bridge, bridge ? deck : rr);
                if (prev >= 0)
                {
                    d.Tri(prev, o, o + 1); d.Tri(prev, o + 1, prev + 1);
                    d.Tri(prev + 1, o + 1, o + 2); d.Tri(prev + 1, o + 2, prev + 2);
                }
                prev = o;
                if (i == 0) { firstBridge = bridge; firstDeck = deck; }
                lastBridge = bridge; lastDeck = deck;
            }
            // Round caps make ends tidy and let overlapping paths read as junctions. They carry on the deck of the
            // cross-section they close, so a boardwalk does not step down at its ends.
            Vector3 startTan = SphereMath.Heading(pts[0], pts[1]);
            Disc(pts[0], startTan, Mathf.PI * 0.5f, Mathf.PI, firstBridge, firstDeck);
            Vector3 endTan = -SphereMath.Heading(pts[n - 1], pts[n - 2]);
            Disc(pts[n - 1], endTan, -Mathf.PI * 0.5f, Mathf.PI, lastBridge, lastDeck);
            d.Emit(m, exact);

            void Disc(Vector3 c, Vector3 forward, float startAngle, float sweep, bool bridge, float deck)
            {
                Color32 cc = bridge ? boardwalk : colour, ce = bridge ? boardEdge : edge;
                Vector3 right = Vector3.Cross(c, forward).normalized;
                int centre = d.Vertex(c, cc, bridge, bridge ? deck : d.Ground(c, out _));
                const int seg = 8;
                int steps = sweep > Mathf.PI * 1.5f ? seg * 2 : seg;
                for (int s = 0; s <= steps; s++)
                {
                    float a = startAngle + sweep * s / steps;
                    Vector3 rd = (c * R + (forward * Mathf.Cos(a) + right * Mathf.Sin(a)) * half).normalized;
                    d.Vertex(rd, ce, bridge, bridge ? deck : d.Ground(rd, out _));
                }
                for (int s = 0; s < steps; s++) d.Tri(centre, centre + 1 + s, centre + 2 + s);
            }
        }

        [System.ThreadStatic] static Drape drape;

        /// <summary>
        /// Lays triangles drawn on the sphere onto the terrain exactly. The terrain is flat between its grid
        /// vertices and folds along the grid edges, so a ribbon whose heights are only sampled at its own vertices
        /// cuts beneath every ridge and convex bank that falls between them, and the ground shows through the path.
        /// Each layout triangle is clipped against every terrain triangle it overlaps (all edges on both sides are
        /// great circles, so the clip planes pass through the planet's centre); each piece then lies over one flat
        /// terrain triangle and is lifted parallel to it. Cut vertices are shared through a key naming the features
        /// that made them, so neighbouring pieces meet without cracks.
        /// </summary>
        sealed class Drape
        {
            /// <summary>
            /// A vertex of the layout: where it is and its colour. deck is the radius the plain ribbon puts it at (the
            /// level deck on a bridge, the ground elsewhere); bridge is 1 on a boardwalk.
            /// </summary>
            struct Src { public Vector3 dir; public Color32 colour; public float bridge, deck; public int near; }

            /// <summary>
            /// What a cut vertex is, so every piece that reaches it shares one mesh vertex: a layout vertex (i, -1, -1, -1),
            /// a layout edge crossing a terrain edge (i, j, a, b), or a terrain vertex inside layout triangle k (-2 - k, -1, v, -1).
            /// </summary>
            readonly struct Key : System.IEquatable<Key>
            {
                readonly int a, b, c, d;
                public Key(int a, int b, int c, int d) { this.a = a; this.b = b; this.c = c; this.d = d; }
                public bool Equals(Key o) => a == o.a && b == o.b && c == o.c && d == o.d;
                public override bool Equals(object o) => o is Key k && Equals(k);
                public override int GetHashCode() => (a * 73856093) ^ (b * 19349663) ^ (c * 83492791) ^ (d * 50331653);
            }

            /// <summary>A corner of the polygon being clipped. 'side' names the line from it to the next corner: 0-2 a terrain edge (opposite that corner of the terrain triangle), 3-5 a layout edge.</summary>
            struct Corner { public Vector3 dir; public Key key; public int side; }

            const int MaxCorners = 24;
            readonly List<Src> src = new List<Src>();
            readonly List<int> tris = new List<int>();
            readonly Dictionary<Key, int> weld = new Dictionary<Key, int>();
            readonly List<int> queue = new List<int>();
            Corner[] polyA = new Corner[MaxCorners], polyB = new Corner[MaxCorners];
            int[] seen;
            int seenId, head, hint = -1;
            PlanetTerrain terrain;
            GeoGrid grid;
            float radius, lift;

            // The layout triangle being cut: its vertices and barycentric planes.
            int k, s0, s1, s2;
            Vector3 nA, nB, nC;
            // The terrain triangle it is being clipped against.
            int t0, t1, t2;
            Vector3 m0, m1, m2;

            public void Begin(PlanetTerrain t, float lift)
            {
                terrain = t; grid = t.Grid; radius = t.Radius; this.lift = lift;
                src.Clear(); tris.Clear(); weld.Clear();
                if (seen == null || seen.Length != grid.TriangleCount) { seen = new int[grid.TriangleCount]; seenId = 0; }
                if (hint >= grid.VertexCount) hint = -1;
            }

            /// <summary>Radius of the bare drape at dir: the ground, or a little above the sea, plus the lift.</summary>
            public float Ground(Vector3 dir, out bool wet)
            {
                hint = grid.Nearest(dir, hint);
                float h = terrain.SampleHeight(dir, hint);
                wet = h < 0.04f;
                return radius + Mathf.Max(h, 0.1f) + lift;
            }

            /// <summary>Adds a layout vertex. On a bridge, deck is the level deck radius; elsewhere the ground radius there.</summary>
            public int Vertex(Vector3 dir, Color32 colour, bool bridge, float deck)
            {
                hint = grid.Nearest(dir, hint);
                src.Add(new Src { dir = dir, colour = colour, bridge = bridge ? 1f : 0f, deck = deck, near = hint });
                return src.Count - 1;
            }

            public void Tri(int a, int b, int c) { tris.Add(a); tris.Add(b); tris.Add(c); }

            public void Emit(MeshData m, bool exact)
            {
                if (exact)
                {
                    for (int i = 0; i < tris.Count; i += 3) Cut(i / 3, tris[i], tris[i + 1], tris[i + 2], m);
                    return;
                }
                foreach (Src v in src) m.Add(v.dir * v.deck, v.dir, v.colour, Vector2.zero);
                for (int i = 0; i < tris.Count; i += 3) m.Tri(tris[i], tris[i + 1], tris[i + 2]);
            }

            void Cut(int tri, int a, int b, int c, MeshData m)
            {
                k = tri; s0 = a; s1 = b; s2 = c;
                Vector3 A = src[a].dir, B = src[b].dir, C = src[c].dir;
                nA = Vector3.Cross(B, C); nB = Vector3.Cross(C, A); nC = Vector3.Cross(A, B);
                if (++seenId == int.MaxValue) { System.Array.Clear(seen, 0, seen.Length); seenId = 1; }
                // Start from the terrain triangles around one corner and spread across shared edges through every
                // one the triangle overlaps (the overlap of two convex shapes never hops a gap, so edges suffice).
                queue.Clear(); head = 0;
                Star(src[a].near);
                bool any = Flood(A, B, C, m);
                if (!any) { Star(src[b].near); Star(src[c].near); any = Flood(A, B, C, m); }
                if (!any) Fallback(m);
            }

            bool Flood(Vector3 A, Vector3 B, Vector3 C, MeshData m)
            {
                bool any = false;
                for (; head < queue.Count; head++)
                {
                    int tri = queue[head];
                    Corner[] poly = Clip(tri, A, B, C, out int count);
                    if (count == 0) continue;
                    any = true;
                    if (count >= 3) Fan(poly, count, m);
                    Push(Across(tri, t1, t2)); Push(Across(tri, t2, t0)); Push(Across(tri, t0, t1));
                }
                return any;
            }

            void Star(int v)
            {
                int o = v * GeoGrid.MaxNeighbours;
                for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
                {
                    int tri = grid.VertTris[o + i];
                    if (tri < 0) break;
                    Push(tri);
                }
            }

            void Push(int tri)
            {
                if (tri < 0 || seen[tri] == seenId) return;
                seen[tri] = seenId;
                queue.Add(tri);
            }

            /// <summary>The terrain triangle on the other side of edge (u, v) from tri.</summary>
            int Across(int tri, int u, int v)
            {
                int o = u * GeoGrid.MaxNeighbours;
                int[] T = grid.Tris;
                for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
                {
                    int other = grid.VertTris[o + i];
                    if (other < 0) break;
                    if (other != tri && (T[other * 3] == v || T[other * 3 + 1] == v || T[other * 3 + 2] == v)) return other;
                }
                return -1;
            }

            /// <summary>The part of the layout triangle over one terrain triangle (Sutherland-Hodgman against its three edge planes).</summary>
            Corner[] Clip(int tri, Vector3 A, Vector3 B, Vector3 C, out int count)
            {
                count = 0;
                t0 = grid.Tris[tri * 3]; t1 = grid.Tris[tri * 3 + 1]; t2 = grid.Tris[tri * 3 + 2];
                Vector3 p0 = grid.Verts[t0], p1 = grid.Verts[t1], p2 = grid.Verts[t2];
                m0 = Vector3.Cross(p1, p2); float e0 = m0.magnitude * OnEdge;
                if (Outside(m0, e0, A, B, C)) return null;
                m1 = Vector3.Cross(p2, p0); float e1 = m1.magnitude * OnEdge;
                if (Outside(m1, e1, A, B, C)) return null;
                m2 = Vector3.Cross(p0, p1); float e2 = m2.magnitude * OnEdge;
                if (Outside(m2, e2, A, B, C)) return null;
                Corner[] cur = polyA, next = polyB;
                cur[0] = new Corner { dir = A, key = new Key(s0, -1, -1, -1), side = 3 };
                cur[1] = new Corner { dir = B, key = new Key(s1, -1, -1, -1), side = 4 };
                cur[2] = new Corner { dir = C, key = new Key(s2, -1, -1, -1), side = 5 };
                int n = Plane(cur, 3, next, m0, e0, 0);
                if (n > 0) n = Plane(next, n, cur, m1, e1, 1);
                if (n > 0) n = Plane(cur, n, next, m2, e2, 2);
                count = n;
                return next;
            }

            /// <summary>
            /// Points this close to a terrain edge (in radians, about half a millimetre on a planet of radius 40) count
            /// as on it. Paths often start on a grid vertex or run straight through one; without a tolerance, rounding
            /// cuts slivers there whose facing is noise.
            /// </summary>
            const float OnEdge = 1e-5f;

            static bool Outside(Vector3 n, float eps, Vector3 a, Vector3 b, Vector3 c) => Vector3.Dot(a, n) < -eps && Vector3.Dot(b, n) < -eps && Vector3.Dot(c, n) < -eps;

            int Plane(Corner[] from, int count, Corner[] to, Vector3 n, float eps, int edge)
            {
                int o = 0;
                for (int i = 0; i < count; i++)
                {
                    if (o >= MaxCorners - 1) return 0; // degenerate input; drop the piece rather than overrun
                    Corner a = from[i], b = from[i + 1 < count ? i + 1 : 0];
                    float da = Vector3.Dot(a.dir, n), db = Vector3.Dot(b.dir, n);
                    if (da >= -eps)
                    {
                        // A corner on the edge itself, where the polygon leaves: the side from it now runs along the edge.
                        if (da <= eps && db < -eps) a.side = edge;
                        to[o++] = a;
                        if (da > eps && db < -eps) to[o++] = Crossing(a, b, da, db, edge, edge);
                    }
                    else if (db > eps) to[o++] = Crossing(a, b, da, db, edge, a.side);
                }
                return o;
            }

            Corner Crossing(in Corner a, in Corner b, float da, float db, int edge, int side)
            {
                float t = Mathf.Clamp01(da / (da - db));
                return new Corner { dir = (a.dir + (b.dir - a.dir) * t).normalized, key = Meet(a.side, edge), side = side };
            }

            /// <summary>Key of the point where the polygon side 'line' crosses terrain edge 'edge'.</summary>
            Key Meet(int line, int edge)
            {
                int ea = Corner3(t0, t1, t2, edge + 1), eb = Corner3(t0, t1, t2, edge + 2);
                if (line < 3) return new Key(-2 - k, -1, Corner3(t0, t1, t2, 3 - line - edge), -1); // two terrain edges meet at their shared vertex
                int sa = Corner3(s0, s1, s2, line - 3), sb = Corner3(s0, s1, s2, line - 2);
                return new Key(Mathf.Min(sa, sb), Mathf.Max(sa, sb), Mathf.Min(ea, eb), Mathf.Max(ea, eb));
            }

            static int Corner3(int a, int b, int c, int i) { i %= 3; return i == 0 ? a : i == 1 ? b : c; }

            void Fan(Corner[] poly, int count, MeshData m)
            {
                int first = Index(poly[0], m), prev = Index(poly[1], m);
                for (int i = 2; i < count; i++)
                {
                    int cur = Index(poly[i], m);
                    if (first != prev && prev != cur && cur != first) m.Tri(first, prev, cur);
                    prev = cur;
                }
            }

            int Index(in Corner c, MeshData m)
            {
                if (weld.TryGetValue(c.key, out int index)) return index;
                Vector3 d = c.dir;
                // Ground under this point, from the terrain triangle the piece lies over.
                float x = Vector3.Dot(d, m0), y = Vector3.Dot(d, m1), z = Vector3.Dot(d, m2);
                Weights(ref x, ref y, ref z);
                float[] H = terrain.Height;
                float r = radius + Mathf.Max(H[t0] * x + H[t1] * y + H[t2] * z, 0.1f) + lift;
                index = Add(d, r, m);
                weld[c.key] = index;
                return index;
            }

            /// <summary>Adds a mesh vertex at dir, blending colour and deck from the layout triangle.</summary>
            int Add(Vector3 d, float ground, MeshData m)
            {
                float u = Vector3.Dot(d, nA), v = Vector3.Dot(d, nB), w = Vector3.Dot(d, nC);
                Weights(ref u, ref v, ref w);
                Src a = src[s0], b = src[s1], c = src[s2];
                float r = ground;
                // Boardwalks stay level over the water and ramp down to the ground where they meet land, but never
                // dip under it.
                float bridge = a.bridge * u + b.bridge * v + c.bridge * w;
                if (bridge > 0f) r += bridge * Mathf.Max(0f, a.deck * u + b.deck * v + c.deck * w - r);
                var col = new Color32(Mix(a.colour.r, b.colour.r, c.colour.r, u, v, w), Mix(a.colour.g, b.colour.g, c.colour.g, u, v, w), Mix(a.colour.b, b.colour.b, c.colour.b, u, v, w), 0);
                return m.Add(d * r, d, col, Vector2.zero);
            }

            /// <summary>The layout triangle found no terrain beneath it (should not happen): drape its corners only.</summary>
            void Fallback(MeshData m)
            {
                int a = Add(src[s0].dir, Ground(src[s0].dir, out _), m);
                int b = Add(src[s1].dir, Ground(src[s1].dir, out _), m);
                int c = Add(src[s2].dir, Ground(src[s2].dir, out _), m);
                m.Tri(a, b, c);
            }

            static byte Mix(byte a, byte b, byte c, float u, float v, float w) => (byte)Mathf.Clamp(Mathf.RoundToInt(a * u + b * v + c * w), 0, 255);

            /// <summary>Normalises barycentric weights from signed volumes, clamped onto the triangle.</summary>
            static void Weights(ref float u, ref float v, ref float w)
            {
                float s = u + v + w;
                if (Mathf.Abs(s) < 1e-30f) { u = 1f; v = w = 0f; return; }
                u = Mathf.Max(0f, u / s); v = Mathf.Max(0f, v / s); w = Mathf.Max(0f, w / s);
                s = u + v + w;
                if (s < 1e-6f) { u = 1f; v = w = 0f; return; }
                u /= s; v /= s; w /= s;
            }
        }
    }
}
