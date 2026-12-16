using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>
    /// Engine-agnostic mesh buffers. Colour alpha carries the night-emissive mask and uv.x the wind-sway
    /// weight, so one material and one vertex format cover every building and prop (cheap batching).
    /// </summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Color32> C = new List<Color32>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<int> T = new List<int>();

        public int VertexCount => V.Count;
        public int TriangleCount => T.Count / 3;

        public void Clear() { V.Clear(); N.Clear(); C.Clear(); UV.Clear(); T.Clear(); }

        public int Add(Vector3 v, Vector3 n, Color32 c, Vector2 uv)
        {
            V.Add(v); N.Add(n); C.Add(c); UV.Add(uv);
            return V.Count - 1;
        }

        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
        public void Quad(int a, int b, int c, int d) { T.Add(a); T.Add(b); T.Add(c); T.Add(a); T.Add(c); T.Add(d); }

        public void Append(MeshData o, Vector3 offset)
        {
            int b = V.Count;
            // Bulk copies where nothing changes: merging path chunks appends thousands of vertices at a time.
            if (offset.x == 0f && offset.y == 0f && offset.z == 0f) V.AddRange(o.V);
            else for (int i = 0; i < o.V.Count; i++) V.Add(o.V[i] + offset);
            N.AddRange(o.N); C.AddRange(o.C); UV.AddRange(o.UV);
            if (T.Capacity < T.Count + o.T.Count) T.Capacity = T.Count + o.T.Count;
            for (int i = 0; i < o.T.Count; i++) T.Add(o.T[i] + b);
        }

        public void Bounds(out Vector3 min, out Vector3 max)
        {
            if (V.Count == 0) { min = max = Vector3.zero; return; }
            min = max = V[0];
            for (int i = 1; i < V.Count; i++) { min = Vector3.Min(min, V[i]); max = Vector3.Max(max, V[i]); }
        }
    }

    /// <summary>Low-poly primitive generator. Every primitive lives in a unit box (x,z in ±0.5, y in 0..1) before its transform.</summary>
    public static class MeshKit
    {
        public struct Xf
        {
            public Vector3 pos, scale; public Mat3 rot; public Color32 color; public Vector2 uv;

            public Vector3 P(Vector3 v) => pos + rot.Mul(Vector3.Scale(v, scale));
            public Vector3 Nrm(Vector3 n)
            {
                var s = new Vector3(n.x / Mathf.Max(scale.x, 1e-4f), n.y / Mathf.Max(scale.y, 1e-4f), n.z / Mathf.Max(scale.z, 1e-4f));
                return rot.Mul(s).normalized;
            }
        }

        static void FlatQuad(MeshData m, in Xf x, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 pa = x.P(a), pb = x.P(b), pc = x.P(c), pd = x.P(d);
            Vector3 n = Vector3.Cross(pb - pa, pc - pa);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(pc - pa, pd - pa);
            n = n.normalized;
            int i = m.Add(pa, n, x.color, x.uv); m.Add(pb, n, x.color, x.uv); m.Add(pc, n, x.color, x.uv); m.Add(pd, n, x.color, x.uv);
            m.Quad(i, i + 1, i + 2, i + 3);
        }

        static void FlatTri(MeshData m, in Xf x, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 pa = x.P(a), pb = x.P(b), pc = x.P(c);
            Vector3 n = Vector3.Cross(pb - pa, pc - pa).normalized;
            int i = m.Add(pa, n, x.color, x.uv); m.Add(pb, n, x.color, x.uv); m.Add(pc, n, x.color, x.uv);
            m.Tri(i, i + 1, i + 2);
        }

        /// <summary>Box; taper 1 makes a pyramid.</summary>
        public static void Box(MeshData m, in Xf x, float taper)
        {
            float t = 0.5f * (1f - Mathf.Clamp01(taper));
            Vector3 a = new Vector3(-0.5f, 0, -0.5f), b = new Vector3(0.5f, 0, -0.5f), c = new Vector3(0.5f, 0, 0.5f), d = new Vector3(-0.5f, 0, 0.5f);
            Vector3 e = new Vector3(-t, 1, -t), f = new Vector3(t, 1, -t), g = new Vector3(t, 1, t), h = new Vector3(-t, 1, t);
            if (t > 1e-4f)
            {
                FlatQuad(m, x, a, e, f, b); FlatQuad(m, x, b, f, g, c); FlatQuad(m, x, c, g, h, d); FlatQuad(m, x, d, h, e, a);
                FlatQuad(m, x, e, h, g, f);
            }
            else
            {
                Vector3 top = new Vector3(0, 1, 0);
                FlatTri(m, x, a, top, b); FlatTri(m, x, b, top, c); FlatTri(m, x, c, top, d); FlatTri(m, x, d, top, a);
            }
            FlatQuad(m, x, a, b, c, d);
        }

        /// <summary>Cylinder with smooth sides and flat caps; taper 1 makes a cone.</summary>
        public static void Cylinder(MeshData m, in Xf x, int sides, float taper)
        {
            sides = Mathf.Clamp(sides <= 0 ? 10 : sides, 3, 32);
            float tr = 0.5f * (1f - Mathf.Clamp01(taper));
            int baseI = m.VertexCount;
            float slope = 0.5f - tr; // radial change over unit height → tilts the side normals
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                Vector3 n = x.Nrm(new Vector3(cs, slope, sn));
                m.Add(x.P(new Vector3(cs * 0.5f, 0, sn * 0.5f)), n, x.color, x.uv);
                m.Add(x.P(new Vector3(cs * tr, 1, sn * tr)), n, x.color, x.uv);
            }
            for (int i = 0; i < sides; i++)
            {
                int o = baseI + i * 2;
                m.Tri(o, o + 1, o + 3); m.Tri(o, o + 3, o + 2);
            }
            Cap(m, x, sides, 0f, 0.5f, false);
            if (tr > 1e-4f) Cap(m, x, sides, 1f, tr, true);
        }

        static void Cap(MeshData m, in Xf x, int sides, float y, float r, bool up)
        {
            Vector3 n = x.Nrm(up ? Vector3.up : Vector3.down);
            int c = m.Add(x.P(new Vector3(0, y, 0)), n, x.color, x.uv);
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                m.Add(x.P(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)), n, x.color, x.uv);
            }
            for (int i = 0; i < sides; i++)
            {
                if (up) m.Tri(c, c + 2 + i, c + 1 + i); else m.Tri(c, c + 1 + i, c + 2 + i);
            }
        }

        /// <summary>UV sphere (dome = upper half only, sitting on its base).</summary>
        public static void Sphere(MeshData m, in Xf x, int sides, bool dome)
        {
            sides = Mathf.Clamp(sides <= 0 ? 10 : sides, 4, 24);
            int rings = dome ? Mathf.Max(2, sides / 4 + 1) : Mathf.Max(3, sides / 2);
            int baseI = m.VertexCount;
            for (int r = 0; r <= rings; r++)
            {
                // phi: 0 at the top.
                float phi = dome ? (Mathf.PI * 0.5f) * (1f - (float)r / rings) : Mathf.PI * (1f - (float)r / rings);
                // dome: r=0 → equator (phi=PI/2), r=rings → top. sphere: r=0 → bottom, r=rings → top.
                float y = Mathf.Cos(phi), rad = Mathf.Sin(phi);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    var unit = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
                    Vector3 local = dome ? new Vector3(unit.x * 0.5f, unit.y, unit.z * 0.5f) : new Vector3(unit.x * 0.5f, unit.y * 0.5f + 0.5f, unit.z * 0.5f);
                    Vector3 nl = dome ? new Vector3(unit.x * 2f, unit.y, unit.z * 2f) : unit;
                    m.Add(x.P(local), x.Nrm(nl), x.color, x.uv);
                }
            }
            int w = sides + 1;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int o = baseI + r * w + s;
                    m.Tri(o, o + w, o + w + 1); m.Tri(o, o + w + 1, o + 1);
                }
            if (dome) Cap(m, x, sides, 0f, 0.5f, false);
        }

        /// <summary>Torus lying flat; the tube thickness comes from the part's height.</summary>
        public static void Torus(MeshData m, in Xf x, int sides)
        {
            sides = Mathf.Clamp(sides <= 0 ? 12 : sides, 5, 32);
            const int tube = 6;
            float rxz = Mathf.Clamp(0.5f * x.scale.y / Mathf.Max(0.01f, (x.scale.x + x.scale.z) * 0.5f), 0.02f, 0.25f);
            float major = 0.5f - rxz;
            int baseI = m.VertexCount;
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                for (int j = 0; j <= tube; j++)
                {
                    float b = j * Mathf.PI * 2f / tube;
                    float cb = Mathf.Cos(b), sb = Mathf.Sin(b);
                    var local = new Vector3((major + rxz * cb) * ca, 0.5f + 0.5f * sb, (major + rxz * cb) * sa);
                    var nl = new Vector3(cb * ca / rxz, sb / 0.5f, cb * sa / rxz);
                    m.Add(x.P(local), x.Nrm(nl.normalized), x.color, x.uv);
                }
            }
            int w = tube + 1;
            for (int i = 0; i < sides; i++)
                for (int j = 0; j < tube; j++)
                {
                    int o = baseI + i * w + j;
                    m.Tri(o, o + 1, o + w + 1); m.Tri(o, o + w + 1, o + w);
                }
        }

        /// <summary>Gabled roof: triangular prism with its ridge along local Z.</summary>
        public static void Roof(MeshData m, in Xf x)
        {
            Vector3 a = new Vector3(-0.5f, 0, -0.5f), b = new Vector3(0.5f, 0, -0.5f), c = new Vector3(0.5f, 0, 0.5f), d = new Vector3(-0.5f, 0, 0.5f);
            Vector3 r0 = new Vector3(0, 1, -0.5f), r1 = new Vector3(0, 1, 0.5f);
            FlatQuad(m, x, a, d, r1, r0);
            FlatQuad(m, x, c, b, r0, r1);
            FlatTri(m, x, a, r0, b);
            FlatTri(m, x, c, r1, d);
            FlatQuad(m, x, a, b, c, d);
        }

        public static void Add(MeshData m, string shape, in Xf x, float taper, int sides)
        {
            switch (shape)
            {
                case "cyl": Cylinder(m, x, sides, taper); break;
                case "cone": Cylinder(m, x, sides, 1f); break;
                case "disc": Cylinder(m, x, sides <= 0 ? 14 : sides, 0f); break;
                case "sphere": Sphere(m, x, sides, false); break;
                case "dome": Sphere(m, x, sides, true); break;
                case "torus": Torus(m, x, sides); break;
                case "roof": Roof(m, x); break;
                case "pyramid": Box(m, x, 1f); break;
                default: Box(m, x, taper); break;
            }
        }
    }
}
