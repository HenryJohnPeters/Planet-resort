using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    public enum BrushMode { Raise, Lower, Smooth, Flatten, Paint, Erase }

    /// <summary>A reversible terrain edit: the before and after state of every vertex touched.</summary>
    public sealed class SculptDelta
    {
        public readonly List<int> verts = new List<int>();
        public readonly List<float> before = new List<float>();
        public readonly List<float> after = new List<float>();
        public readonly List<byte> paintBefore = new List<byte>();
        public readonly List<byte> paintAfter = new List<byte>();
        readonly Dictionary<int, int> index = new Dictionary<int, int>();

        public bool IsEmpty => verts.Count == 0;

        /// <summary>Records a vertex the first time it is touched, then tracks its latest value.</summary>
        public void Record(PlanetTerrain t, int v, float newHeight, byte newPaint)
        {
            if (!index.TryGetValue(v, out int i))
            {
                i = verts.Count; index[v] = i;
                verts.Add(v); before.Add(t.Height[v]); after.Add(newHeight);
                paintBefore.Add(t.Paint[v]); paintAfter.Add(newPaint);
            }
            else { after[i] = newHeight; paintAfter[i] = newPaint; }
            t.Height[v] = newHeight; t.Paint[v] = newPaint;
        }

        public void Apply(PlanetTerrain t, bool undo)
        {
            for (int i = 0; i < verts.Count; i++)
            {
                t.Height[verts[i]] = undo ? before[i] : after[i];
                t.Paint[verts[i]] = undo ? paintBefore[i] : paintAfter[i];
            }
            t.Refresh(verts);
        }
    }

    public static class Landscaping
    {
        public const float MinHeight = -2.4f, MaxHeight = 7f;
        [System.ThreadStatic] static List<int> scratch;

        /// <summary>
        /// Levels the ground beneath a footprint to 'target' and blends the surroundings into it, so a new
        /// building always sits flush: no floating corners, no terrain poking through floors.
        /// </summary>
        /// <param name="moving">The building being relocated, if any: its old footprint does not count as someone else's floor.</param>
        public static SculptDelta FlattenFor(World w, BuildingDef def, Vector3 dir, float yaw, float target, SculptDelta delta = null, Placed moving = null)
        {
            delta = delta ?? new SculptDelta();
            if (def.water || def.IsDeco) return delta;
            PlanetTerrain t = w.Terrain;
            float R = w.Radius;
            if (scratch == null) scratch = new List<int>();
            const float skirt = 1.5f;
            float edge = t.Grid.EdgeAngle * R; // a vertex this close to the footprint still shapes the ground under it
            t.Grid.Within(dir, (def.BoundRadius + skirt + edge) / R, scratch);
            for (int i = 0; i < scratch.Count; i++)
            {
                int v = scratch[i];
                Vector2 l = SphereMath.ToLocal(dir, yaw, t.Grid.Verts[v], R);
                float outside = def.IsCircle
                    ? l.magnitude - def.HalfW
                    : Mathf.Max(Mathf.Abs(l.x) - def.HalfW, Mathf.Abs(l.y) - def.HalfD);
                // Ground under someone else's floor is left alone unless it is under the new footprint itself.
                // (Measured before the margin below is applied, or a flush neighbour would lose a strip of its floor.)
                if (outside > 0f && w.Nav.BlockCount[v] > (moving != null && Covers(moving, t.Grid.Verts[v], R) ? 1 : 0)) continue;
                outside -= edge;
                if (outside >= skirt) continue;
                float h = t.Height[v];
                float k = outside <= 0f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, outside / skirt);
                float nh = Mathf.Lerp(h, target, k);
                if (Mathf.Abs(nh - h) > 0.002f) delta.Record(t, v, nh, t.Paint[v]);
            }
            if (!delta.IsEmpty) { t.Refresh(delta.verts); w.Paths.MarkDirtyNear(dir, def.BoundRadius + skirt); }
            return delta;
        }

        /// <summary>Same footprint test the navigation grid uses to block vertices.</summary>
        static bool Covers(Placed p, Vector3 vertex, float radius)
        {
            Vector2 l = SphereMath.ToLocal(p.dir, p.yaw, vertex, radius);
            return p.def.IsCircle ? l.magnitude <= p.def.HalfW : Mathf.Abs(l.x) <= p.def.HalfW && Mathf.Abs(l.y) <= p.def.HalfD;
        }

        /// <summary>One dab of a landscaping brush. Call repeatedly while the finger moves, sharing one delta per stroke.</summary>
        public static void Brush(World w, Vector3 dir, float radiusUnits, BrushMode mode, float strength, byte paintBiome, SculptDelta delta, float flattenTarget = 0f)
        {
            PlanetTerrain t = w.Terrain;
            float R = w.Radius;
            if (scratch == null) scratch = new List<int>();
            t.Grid.Within(dir, radiusUnits / R, scratch);
            float cosEdge = Mathf.Cos(radiusUnits / R);
            float avg = 0f;
            if (mode == BrushMode.Smooth)
            {
                for (int i = 0; i < scratch.Count; i++) avg += t.Height[scratch[i]];
                avg /= Mathf.Max(1, scratch.Count);
            }
            var touched = new List<int>(scratch.Count);
            for (int i = 0; i < scratch.Count; i++)
            {
                int v = scratch[i];
                if (w.Nav.BlockCount[v] > 0) continue; // ground under buildings stays put
                float d = SphereMath.Angle(t.Grid.Verts[v], dir) * R;
                if (d > radiusUnits) continue;
                float fall = 1f - Mathf.SmoothStep(0f, 1f, d / radiusUnits);
                float h = t.Height[v], nh = h;
                byte paint = t.Paint[v];
                switch (mode)
                {
                    case BrushMode.Raise: nh = h + strength * fall; break;
                    case BrushMode.Lower: nh = h - strength * fall; break;
                    case BrushMode.Smooth: nh = Mathf.Lerp(h, avg, Mathf.Clamp01(strength * 2f) * fall); break;
                    case BrushMode.Flatten: nh = Mathf.Lerp(h, flattenTarget, Mathf.Clamp01(strength * 3f) * Mathf.Max(fall, 0.35f)); break;
                    case BrushMode.Paint: if (fall > 0.15f && h >= 0f) paint = (byte)(paintBiome + 1); break;
                    case BrushMode.Erase: if (fall > 0.15f) paint = 0; break;
                }
                nh = Mathf.Clamp(nh, MinHeight, MaxHeight);
                if (Mathf.Abs(nh - h) < 0.0005f && paint == t.Paint[v]) continue;
                delta.Record(t, v, nh, paint);
                touched.Add(v);
            }
            if (touched.Count > 0)
            {
                t.Refresh(touched);
                w.Paths.MarkDirtyNear(dir, radiusUnits);
            }
        }
    }
}
