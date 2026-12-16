using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    public struct SnapOptions
    {
        /// <summary>Master switch for all assistance; off = fully free placement.</summary>
        public bool enabled;
        public float angleStepDeg;
        public static SnapOptions Free => new SnapOptions { enabled = false, angleStepDeg = 15f };
        public static SnapOptions Assist => new SnapOptions { enabled = true, angleStepDeg = 15f };
    }

    public enum PlaceIssue { None, Overlap, DeepWater, NeedsWater, Locked, TooPoor }

    public sealed class PlacementResult
    {
        public bool valid;
        public PlaceIssue issue;
        public Vector3 dir;
        public float yaw;
        /// <summary>Height the building will sit at after the ground is levelled for it.</summary>
        public float height;
        public Placed blocker;
        /// <summary>Alignment guide: a line from the neighbour being aligned to. Valid when hasGuide.</summary>
        public bool hasGuide;
        public Vector3 guideFrom, guideTo;
        public bool snappedToPath, snappedToNeighbour, snappedAngle;
        /// <summary>Decorations that will be cleared to make room.</summary>
        public readonly List<Placed> displaced = new List<Placed>();

        public static string Describe(PlaceIssue i)
        {
            switch (i)
            {
                case PlaceIssue.Overlap: return "Too close to another building";
                case PlaceIssue.DeepWater: return "The water is too deep here";
                case PlaceIssue.NeedsWater: return "This one floats — place it on water";
                case PlaceIssue.Locked: return "Not unlocked yet";
                case PlaceIssue.TooPoor: return "Not enough money";
                default: return "";
            }
        }
    }

    /// <summary>
    /// Decides where a building ends up and whether it may stand there. The rules are deliberately
    /// forgiving: ground is levelled automatically, decorations in the way are cleared, and decorations
    /// themselves can go almost anywhere. Only two things ever say no: another building, and deep sea.
    /// </summary>
    public static class Placement
    {
        const float Gap = 0.06f;
        static readonly List<Placed> near = new List<Placed>();
        static readonly Vector2[] polyA = new Vector2[12], polyB = new Vector2[12];

        public static PlacementResult Solve(World w, BuildingDef def, Vector3 rawDir, float rawYaw, SnapOptions snap, int ignoreUid = 0, PlacementResult reuse = null)
        {
            PlacementResult r = reuse ?? new PlacementResult();
            r.displaced.Clear();
            r.hasGuide = r.snappedToPath = r.snappedToNeighbour = r.snappedAngle = false;
            r.blocker = null; r.issue = PlaceIssue.None;
            Vector3 dir = rawDir.normalized;
            float yaw = rawYaw, R = w.Radius;

            if (snap.enabled && !def.IsDeco)
            {
                if (!SnapToNeighbour(w, def, ref dir, ref yaw, ignoreUid, r))
                {
                    if (!SnapToPath(w, def, ref dir, ref yaw, r) && snap.angleStepDeg > 0f)
                    {
                        float step = snap.angleStepDeg * Mathf.Deg2Rad;
                        float snappedYaw = Mathf.Round(yaw / step) * step;
                        r.snappedAngle = Mathf.Abs(snappedYaw - yaw) > 1e-4f;
                        yaw = snappedYaw;
                    }
                }
            }

            r.dir = dir; r.yaw = SphereMath.WrapAngle(yaw);
            Validate(w, def, r, ignoreUid);

            // Snapping is a suggestion. If it would turn a spot the player can use into a red ghost, place exactly
            // where they pointed instead; if neither works, keep the snapped pose so the ghost does not jitter.
            if (!r.valid && (r.snappedToNeighbour || r.snappedToPath || r.snappedAngle))
            {
                Vector3 snappedDir = r.dir; float snappedYaw = r.yaw;
                r.dir = rawDir.normalized; r.yaw = SphereMath.WrapAngle(rawYaw);
                Validate(w, def, r, ignoreUid);
                if (r.valid) r.hasGuide = r.snappedToPath = r.snappedToNeighbour = r.snappedAngle = false;
                else { r.dir = snappedDir; r.yaw = snappedYaw; Validate(w, def, r, ignoreUid); }
            }
            return r;
        }

        /// <summary>Checks terrain and overlap for an exact pose without any snapping.</summary>
        public static void Validate(World w, BuildingDef def, PlacementResult r, int ignoreUid)
        {
            float R = w.Radius;
            PlanetTerrain t = w.Terrain;
            r.valid = true; r.issue = PlaceIssue.None; r.blocker = null; r.displaced.Clear();

            // Terrain: sample the centre and the footprint corners.
            int hint = t.Grid.Nearest(r.dir);
            float hc = t.SampleHeight(r.dir, hint);
            float min = hc, max = hc, sum = hc; int count = 1;
            int nc = Corners(def, 0f, polyA);
            for (int i = 0; i < nc; i++)
            {
                Vector3 p = SphereMath.Offset(r.dir, r.yaw, polyA[i].x, polyA[i].y, R);
                float h = t.SampleHeight(p, hint);
                min = Mathf.Min(min, h); max = Mathf.Max(max, h); sum += h; count++;
            }
            if (def.water)
            {
                r.height = 0f;
                if (max > -0.08f) { r.valid = false; r.issue = PlaceIssue.NeedsWater; }
            }
            else
            {
                float avg = sum / count;
                r.height = Mathf.Max(def.IsDeco ? Mathf.Max(hc, 0.02f) : Mathf.Max(avg, 0.12f), 0.02f);
                if (hc < PlanetTerrain.DeepWater || min < PlanetTerrain.DeepWater - 0.5f) { r.valid = false; r.issue = PlaceIssue.DeepWater; }
            }

            // Other objects.
            w.Query(r.dir, def.BoundRadius + 0.2f, near);
            for (int i = 0; i < near.Count; i++)
            {
                Placed o = near[i];
                if (o.uid == ignoreUid) continue;
                if (def.IsDeco)
                {
                    if (o.def.IsDeco)
                    {
                        // Decorations may overlap freely; just avoid stacking two on the very same spot.
                        if (SphereMath.Angle(o.dir, r.dir) * R < 0.12f && o.def == def) { Fail(r, o); return; }
                    }
                    else if (Overlaps(def, r.dir, r.yaw, o, R, -0.1f)) { Fail(r, o); return; }
                }
                else
                {
                    if (!Overlaps(def, r.dir, r.yaw, o, R, o.def.IsDeco ? -0.05f : Gap)) continue;
                    if (o.def.IsDeco) r.displaced.Add(o);
                    else { Fail(r, o); return; }
                }
            }
        }

        static void Fail(PlacementResult r, Placed blocker)
        {
            r.valid = false; r.issue = PlaceIssue.Overlap; r.blocker = blocker; r.displaced.Clear();
        }

        /// <summary>Footprint polygon in local (x right, y forward) space, grown by 'grow' on every side.</summary>
        public static int Corners(BuildingDef def, float grow, Vector2[] poly)
        {
            if (def.IsCircle)
            {
                float rad = def.HalfW + grow;
                const int n = 10;
                // Circumscribe so the polygon never under-reports the circle.
                float k = rad / Mathf.Cos(Mathf.PI / n);
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    poly[i] = new Vector2(Mathf.Cos(a) * k, Mathf.Sin(a) * k);
                }
                return n;
            }
            float hx = def.HalfW + grow, hz = def.HalfD + grow;
            poly[0] = new Vector2(-hx, -hz); poly[1] = new Vector2(hx, -hz); poly[2] = new Vector2(hx, hz); poly[3] = new Vector2(-hx, hz);
            return 4;
        }

        /// <summary>Do the footprints of a candidate pose and an existing object intersect (with a gap margin)?</summary>
        public static bool Overlaps(BuildingDef def, Vector3 dir, float yaw, Placed other, float R, float gap)
        {
            float dist = SphereMath.Angle(dir, other.dir) * R;
            if (dist > def.BoundRadius + other.def.BoundRadius + Mathf.Max(0f, gap)) return false;
            if (def.IsCircle && other.def.IsCircle) return dist < def.HalfW + other.def.HalfW + gap;

            int na = Corners(def, gap * 0.5f, polyA);
            int nb = Corners(other.def, gap * 0.5f, polyB);
            // Express B in A's tangent frame.
            for (int i = 0; i < nb; i++)
            {
                Vector3 world = SphereMath.Offset(other.dir, other.yaw, polyB[i].x, polyB[i].y, R);
                polyB[i] = SphereMath.ToLocal(dir, yaw, world, R);
            }
            return !Separated(polyA, na, polyB, nb) && !Separated(polyB, nb, polyA, na);
        }

        /// <summary>Separating-axis test using the edge normals of polygon a.</summary>
        static bool Separated(Vector2[] a, int na, Vector2[] b, int nb)
        {
            for (int i = 0; i < na; i++)
            {
                Vector2 e = a[(i + 1) % na] - a[i];
                var axis = new Vector2(-e.y, e.x);
                float minA = float.MaxValue, maxA = float.MinValue, minB = float.MaxValue, maxB = float.MinValue;
                for (int k = 0; k < na; k++) { float d = Vector2.Dot(a[k], axis); if (d < minA) minA = d; if (d > maxA) maxA = d; }
                for (int k = 0; k < nb; k++) { float d = Vector2.Dot(b[k], axis); if (d < minB) minB = d; if (d > maxB) maxB = d; }
                if (maxA <= minB || maxB <= minA) return true;
            }
            return false;
        }

        /// <summary>
        /// Intelligent alignment: near another building, match its rotation (in 90° steps), line up centres,
        /// and close small gaps so neighbours sit neatly side by side.
        /// </summary>
        static bool SnapToNeighbour(World w, BuildingDef def, ref Vector3 dir, ref float yaw, int ignoreUid, PlacementResult r)
        {
            float R = w.Radius;
            w.Query(dir, def.BoundRadius + 2.2f, near);
            Placed best = null; float bestDist = float.MaxValue;
            for (int i = 0; i < near.Count; i++)
            {
                Placed o = near[i];
                if (o.uid == ignoreUid || o.def.IsDeco) continue;
                float d = SphereMath.Angle(o.dir, dir) * R - o.def.BoundRadius;
                if (d < bestDist) { bestDist = d; best = o; }
            }
            if (best == null) return false;

            // Rotation relative to the neighbour, snapped to quarter turns when already close.
            float nbYawHere = SphereMath.TransportYaw(best.dir, best.yaw, dir);
            float rel = SphereMath.WrapAngle(yaw - nbYawHere);
            float quarter = Mathf.Round(rel / (Mathf.PI * 0.5f)) * (Mathf.PI * 0.5f);
            bool rotSnap = Mathf.Abs(rel - quarter) < 20f * Mathf.Deg2Rad;
            if (rotSnap) rel = quarter;

            Vector2 l = SphereMath.ToLocal(best.dir, best.yaw, dir, R);
            bool moved = false;
            if (rotSnap)
            {
                // Our extents along the neighbour's axes after the quarter-turn.
                bool swapped = Mathf.Abs(Mathf.Sin(rel)) > 0.5f;
                float myHalfX = swapped ? def.HalfD : def.HalfW, myHalfZ = swapped ? def.HalfW : def.HalfD;
                const float centreTol = 0.55f, gapTol = 0.7f;
                if (Mathf.Abs(l.x) < centreTol) { l.x = 0f; moved = true; }
                if (Mathf.Abs(l.y) < centreTol) { l.y = 0f; moved = true; }
                float gapX = Mathf.Abs(l.x) - (best.def.HalfW + myHalfX);
                float gapZ = Mathf.Abs(l.y) - (best.def.HalfD + myHalfZ);
                if (gapX > -gapTol && gapX < gapTol && gapZ < 0f) { l.x = Mathf.Sign(l.x) * (best.def.HalfW + myHalfX + Gap * 2f); moved = true; }
                else if (gapZ > -gapTol && gapZ < gapTol && gapX < 0f) { l.y = Mathf.Sign(l.y) * (best.def.HalfD + myHalfZ + Gap * 2f); moved = true; }
            }
            if (!rotSnap && !moved) return false;

            if (moved) dir = SphereMath.Offset(best.dir, best.yaw, l.x, l.y, R);
            yaw = SphereMath.TransportYaw(best.dir, best.yaw, dir) + rel;
            r.snappedToNeighbour = true;
            r.hasGuide = true; r.guideFrom = best.dir; r.guideTo = dir;
            return true;
        }

        /// <summary>Turns the front door toward a nearby path and nudges the building up to the kerb.</summary>
        static bool SnapToPath(World w, BuildingDef def, ref Vector3 dir, ref float yaw, PlacementResult r)
        {
            float R = w.Radius;
            float reach = def.HalfD + 1.6f;
            if (!w.Paths.Nearest(dir, reach, out Vector3 p, out PathEdge e, out _)) return false;
            float dist = SphereMath.Angle(dir, p) * R;
            if (dist < 0.05f) return false;
            Vector3 toward = SphereMath.Heading(dir, p);
            yaw = SphereMath.YawOf(dir, toward);
            float want = def.HalfD + e.width * 0.5f + 0.12f;
            if (Mathf.Abs(dist - want) < 1.2f)
            {
                Vector3 away = SphereMath.Heading(p, dir);
                Vector3 moved = (p * R + away * want).normalized;
                yaw = SphereMath.YawOf(moved, SphereMath.Heading(moved, p));
                dir = moved;
            }
            r.snappedToPath = true;
            r.hasGuide = true; r.guideFrom = p; r.guideTo = dir;
            return true;
        }
    }
}
