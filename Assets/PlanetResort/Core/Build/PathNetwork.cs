using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    public sealed class PathEdge
    {
        public int id;
        public int style;
        public List<Vector3> pts;
        public float length;
        public float width;
    }

    /// <summary>Player-drawn paths. Each edge is a smoothed polyline of unit directions.</summary>
    public sealed class PathNetwork
    {
        public const float Spacing = 0.45f;

        public readonly List<PathEdge> Edges = new List<PathEdge>();
        public event Action<PathEdge> Added, Removed, Dirty;
        public float TotalLength;

        readonly World world;
        int nextId = 1;

        public PathNetwork(World world) { this.world = world; }

        public PathStyleDef Style(int index)
        {
            PathStyleDef[] s = world.Data.Paths;
            return s.Length == 0 ? null : s[Mathf.Clamp(index, 0, s.Length - 1)];
        }

        public PathEdge Add(int style, List<Vector3> pts, int id = 0)
        {
            PathStyleDef def = Style(style);
            var e = new PathEdge { id = id > 0 ? id : nextId, style = style, pts = pts, width = def != null ? def.width : 0.8f };
            nextId = Mathf.Max(nextId, e.id) + 1;
            e.length = Length(pts, world.Radius);
            Edges.Add(e);
            TotalLength += e.length;
            world.Nav.ApplyPath(pts, e.width, +1, world.Radius);
            world.Vegetation.CoverPath(pts, e.width, +1, world.Radius);
            Added?.Invoke(e);
            return e;
        }

        public PathEdge Get(int id) { foreach (PathEdge e in Edges) if (e.id == id) return e; return null; }

        public bool Remove(int id)
        {
            PathEdge e = Get(id);
            if (e == null) return false;
            Edges.Remove(e);
            TotalLength -= e.length;
            world.Nav.ApplyPath(e.pts, e.width, -1, world.Radius);
            world.Vegetation.CoverPath(e.pts, e.width, -1, world.Radius);
            Removed?.Invoke(e);
            return true;
        }

        public static float Length(IList<Vector3> pts, float radius)
        {
            float len = 0f;
            for (int i = 1; i < pts.Count; i++) len += SphereMath.Angle(pts[i - 1], pts[i]) * radius;
            return len;
        }

        /// <summary>Nearest point on any path within maxUnits. Returns false if none.</summary>
        public bool Nearest(Vector3 dir, float maxUnits, out Vector3 point, out PathEdge edge, out int index)
        {
            point = dir; edge = null; index = -1;
            float best = Mathf.Cos(Mathf.Min(Mathf.PI, maxUnits / world.Radius));
            foreach (PathEdge e in Edges)
            {
                List<Vector3> p = e.pts;
                for (int i = 0; i < p.Count; i++)
                {
                    float d = Vector3.Dot(p[i], dir);
                    if (d > best) { best = d; point = p[i]; edge = e; index = i; }
                }
            }
            return edge != null;
        }

        /// <summary>Tells views to re-drape any path that passes through a landscaped area.</summary>
        public void MarkDirtyNear(Vector3 dir, float units)
        {
            float cos = Mathf.Cos(Mathf.Min(Mathf.PI, (units + 1f) / world.Radius));
            foreach (PathEdge e in Edges)
            {
                for (int i = 0; i < e.pts.Count; i += 2)
                    if (Vector3.Dot(e.pts[i], dir) > cos) { Dirty?.Invoke(e); break; }
            }
        }

        /// <summary>
        /// Converts a raw finger stroke into a tidy curved path: resampled to even spacing, corner-cut
        /// smoothed, and with both ends pulled onto nearby paths or building entrances so that networks
        /// connect themselves. The stroke is cut short where it would enter deep water.
        /// </summary>
        public List<Vector3> Process(IList<Vector3> raw, bool snapEnds, out bool truncated)
        {
            truncated = false;
            float R = world.Radius;
            var pts = new List<Vector3>();
            if (raw == null || raw.Count == 0) return pts;

            var ctrl = new List<Vector3>(raw);
            if (snapEnds)
            {
                ctrl[0] = SnapPoint(ctrl[0], out bool s0);
                if (ctrl.Count > 1) ctrl[ctrl.Count - 1] = SnapPoint(ctrl[ctrl.Count - 1], out bool s1);
            }

            // Thin the control polygon so jittery input does not create wobble.
            var thin = new List<Vector3> { ctrl[0] };
            for (int i = 1; i < ctrl.Count; i++)
                if (i == ctrl.Count - 1 || SphereMath.Angle(thin[thin.Count - 1], ctrl[i]) * R >= 0.9f) thin.Add(ctrl[i]);
            if (thin.Count > 2 && SphereMath.Angle(thin[thin.Count - 1], thin[thin.Count - 2]) * R < 0.3f) thin.RemoveAt(thin.Count - 2);

            // Chaikin corner cutting keeps endpoints fixed and rounds everything else.
            for (int iter = 0; iter < 2 && thin.Count > 2; iter++)
            {
                var next = new List<Vector3> { thin[0] };
                for (int i = 0; i < thin.Count - 1; i++)
                {
                    next.Add(SphereMath.Slerp(thin[i], thin[i + 1], 0.25f));
                    next.Add(SphereMath.Slerp(thin[i], thin[i + 1], 0.75f));
                }
                next.Add(thin[thin.Count - 1]);
                thin = next;
            }

            // Resample to even spacing.
            pts.Add(thin[0]);
            float carry = 0f;
            float step = Spacing / R;
            for (int i = 1; i < thin.Count; i++)
            {
                Vector3 a = thin[i - 1], b = thin[i];
                float seg = SphereMath.Angle(a, b);
                if (seg < 1e-7f) continue;
                float t = step - carry;
                while (t <= seg)
                {
                    pts.Add(SphereMath.Slerp(a, b, t / seg));
                    t += step;
                }
                carry = seg - (t - step);
            }
            Vector3 last = thin[thin.Count - 1];
            if (SphereMath.Angle(pts[pts.Count - 1], last) * R > 0.12f) pts.Add(last); else pts[pts.Count - 1] = last;

            // Cut at deep water.
            int hint = -1;
            for (int i = 0; i < pts.Count; i++)
            {
                hint = world.Terrain.Grid.Nearest(pts[i], hint);
                if (world.Terrain.SampleHeight(pts[i], hint) < PlanetTerrain.DeepWater - 0.25f)
                {
                    pts.RemoveRange(i, pts.Count - i);
                    truncated = true;
                    break;
                }
            }
            return pts;
        }

        /// <summary>Pulls a stroke endpoint onto an existing path or a building's front door when close.</summary>
        public Vector3 SnapPoint(Vector3 dir, out bool snapped)
        {
            snapped = false;
            if (Nearest(dir, 1.1f, out Vector3 p, out _, out _)) { snapped = true; return p; }
            float best = 1.6f / world.Radius; Vector3 result = dir;
            foreach (Placed b in world.Items)
            {
                if (b.def.IsDeco) continue;
                float a = SphereMath.Angle(b.entranceDir, dir);
                if (a < best) { best = a; result = b.entranceDir; snapped = true; }
            }
            return result;
        }
    }
}
