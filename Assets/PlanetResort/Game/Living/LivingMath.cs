using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Where a spaceship is and how it is leaning at one instant of its flight.</summary>
    public struct ShipPose
    {
        public Vector3 pos, up, forward;
        /// <summary>Model scale multiplier (ships grow out of / shrink into the sky).</summary>
        public float scale;
        /// <summary>0..1 engine effort, for the glow under the hull.</summary>
        public float thrust;
    }

    /// <summary>
    /// The closed-form motion used by the living world: ship flight paths, orbits, flock and critter loops,
    /// leap arcs. Everything here is a pure function of its arguments (Vector3 and Mathf only), so nothing
    /// needs simulation state, nothing drifts, and the same inputs always draw the same frame.
    /// </summary>
    public static class LivingMath
    {
        public const float TwoPi = 6.2831853f;

        /// <summary>How far above the pad an arriving ship first appears, and how far to the side.</summary>
        public const float ApproachHeight = 70f, ApproachSide = 38f;
        public const float DepartHeight = 95f, DepartSide = 55f;

        public static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Stable 0..1 value from two integers.</summary>
        public static float Hash01(int a, int b) => Rng.Hash01(a, b);

        /// <summary>Stable value in [min, max) from two integers.</summary>
        public static float HashRange(int a, int b, float min, float max) => min + (max - min) * Rng.Hash01(a, b);

        /// <summary>Uniformly distributed unit vector from two integers.</summary>
        public static Vector3 HashDir(int a, int b)
        {
            float y = Rng.Hash01(a, b) * 2f - 1f;
            float ang = Rng.Hash01(a, b + 7919) * TwoPi;
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            return new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
        }

        /// <summary>
        /// Orthonormal frame for something standing at 'up' and facing roughly along 'forwardHint'.
        /// right = up × forward, which is Unity's left-handed convention (X = Y × Z).
        /// </summary>
        public static void Frame(Vector3 up, Vector3 forwardHint, out Vector3 right, out Vector3 forward)
        {
            Vector3 f = forwardHint - up * Vector3.Dot(forwardHint, up);
            float m = f.magnitude;
            if (m < 1e-5f) SphereMath.Basis(up, out _, out f); else f /= m;
            forward = f;
            right = Vector3.Cross(up, f);
        }

        /// <summary>
        /// Cosine threshold for "an object at this altitude can be seen over the horizon". horizonCos is the
        /// camera's sea-level horizon (planet radius / camera distance). Compare with dot(dir, cameraDir).
        /// </summary>
        public static float ElevatedVisibleCos(float horizonCos, float radius, float altitude, float marginRadians)
        {
            float a = Mathf.Acos(Mathf.Clamp(horizonCos, -1f, 1f));
            float b = Mathf.Acos(Mathf.Clamp(radius / (radius + Mathf.Max(0f, altitude)), -1f, 1f));
            return Mathf.Cos(Mathf.Min(Mathf.PI, a + b + marginRadians));
        }

        /// <summary>Point on the great circle perpendicular to 'axis', 'angle' radians on from 'start'.</summary>
        public static Vector3 Orbit(Vector3 start, Vector3 axis, float angle)
        {
            return SphereMath.Rotate(start, axis, angle);
        }

        /// <summary>A unit vector perpendicular to 'axis', chosen stably.</summary>
        public static Vector3 Perpendicular(Vector3 axis)
        {
            Vector3 p = Vector3.Cross(axis, Vector3.up);
            if (p.sqrMagnitude < 1e-4f) p = Vector3.Cross(axis, Vector3.right);
            return p.normalized;
        }

        // ------------------------------------------------------------------ spaceships

        /// <summary>
        /// Descent toward a pad. t runs 0..1 over the approach. The ship appears high and off to one side
        /// ('side' is a unit tangent at the pad), sheds its sideways offset faster than its height so the
        /// last stretch is a vertical let-down, and eases out so touchdown is gentle.
        /// restRadius is the distance from the planet centre at which the hull rests on the pad.
        /// </summary>
        public static ShipPose ShipApproach(Vector3 padDir, float restRadius, Vector3 side, float t, float wobblePhase, float motion = 1f)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            float alt = ApproachHeight * Mathf.Pow(u, 2.2f);
            float lat = ApproachSide * u * u * u;
            Vector3 across = Vector3.Cross(padDir, side);
            float wob = Mathf.Sin(wobblePhase + t * 11f) * 0.45f * u * motion;
            ShipPose p;
            p.pos = padDir * (restRadius + alt) + side * lat + across * wob;
            // Bank into the turn while still travelling sideways; level out for the landing.
            float bank = 0.5f * Mathf.Sqrt(u) * u;
            float roll = Mathf.Cos(wobblePhase + t * 11f) * 0.10f * u * motion;
            p.up = (padDir + side * bank + across * roll).normalized;
            p.forward = Tangent(-side, p.up, across);
            p.scale = Mathf.Lerp(0.2f, 1f, Smooth01(t / 0.3f));
            p.thrust = 0.45f + 0.55f * Smooth01(u * 1.5f);
            return p;
        }

        /// <summary>
        /// Sitting on the pad. sinceLanded drives a small damped bounce on the landing gear; after that
        /// the ship hovers a finger's width above the deck with a slow bob.
        /// </summary>
        public static ShipPose ShipRest(Vector3 padDir, float restRadius, Vector3 side, float sinceLanded, float time, float motion = 1f)
        {
            float bounce = sinceLanded < 1.2f ? 0.11f * Mathf.Exp(-4.5f * sinceLanded) * Mathf.Abs(Mathf.Sin(sinceLanded * 9f)) : 0f;
            float hover = 0.02f + 0.012f * Mathf.Sin(time * 2.1f) * motion;
            Vector3 across = Vector3.Cross(padDir, side);
            ShipPose p;
            p.pos = padDir * (restRadius + bounce * motion + hover);
            float settle = sinceLanded < 1.2f ? Mathf.Exp(-4f * sinceLanded) * Mathf.Sin(sinceLanded * 12f) * 0.05f * motion : 0f;
            p.up = (padDir + across * settle).normalized;
            p.forward = Tangent(-side, p.up, across);
            p.scale = 1f;
            p.thrust = 0.12f;
            return p;
        }

        /// <summary>
        /// Take-off. t runs 0..1. The ship lifts straight up, tips its nose in the direction it was already
        /// facing (away from where it arrived), accelerates away and shrinks into the sky.
        /// </summary>
        public static ShipPose ShipDepart(Vector3 padDir, float restRadius, Vector3 side, float t)
        {
            t = Mathf.Clamp01(t);
            float alt = DepartHeight * Mathf.Pow(t, 2.6f);
            float lat = DepartSide * Mathf.Pow(t, 3.2f);
            Vector3 across = Vector3.Cross(padDir, side);
            ShipPose p;
            p.pos = padDir * (restRadius + 0.02f + alt) - side * lat;
            float tilt = 0.55f * Smooth01(t * 2.2f);
            p.up = (padDir - side * tilt).normalized;
            p.forward = Tangent(-side, p.up, across);
            p.scale = 1f - 0.92f * Smooth01((t - 0.5f) / 0.5f);
            p.thrust = 0.5f + 0.5f * Smooth01(t * 5f);
            return p;
        }

        static Vector3 Tangent(Vector3 want, Vector3 up, Vector3 fallback)
        {
            Vector3 f = want - up * Vector3.Dot(want, up);
            if (f.sqrMagnitude < 1e-8f) f = fallback - up * Vector3.Dot(fallback, up);
            return f.normalized;
        }

        // ------------------------------------------------------------------ wildlife

        /// <summary>
        /// Centre of a wheeling flock: a slow Lissajous loop in the tangent plane of its home point, pushed
        /// back onto the sphere. rx/ry are the loop's half-extents in surface units.
        /// </summary>
        public static Vector3 FlockCentre(Vector3 anchor, Vector3 east, Vector3 north, float radius, float t, float rx, float ry, float w1, float w2, float phase)
        {
            float x = Mathf.Cos(t * w1 + phase) * rx;
            float y = Mathf.Sin(t * w2 + phase * 1.7f) * ry;
            return (anchor * radius + east * x + north * y).normalized;
        }

        /// <summary>A bird's place in the flock's own frame (x right, y up, z forward): a loose, shifting V.</summary>
        public static Vector3 FlockSlot(int index, int count, float t, float phase, float spacing)
        {
            // Leader at the front; the rest alternate left and right, each a little further back.
            int rank = (index + 1) / 2;
            float sideSign = (index & 1) == 0 ? 1f : -1f;
            if (index == 0) sideSign = 0f;
            float drift = Mathf.Sin(t * 0.7f + phase + index * 1.9f);
            float x = sideSign * rank * spacing + drift * spacing * 0.25f;
            float z = -rank * spacing * 0.8f + Mathf.Cos(t * 0.53f + index * 2.3f + phase) * spacing * 0.2f;
            float y = Mathf.Sin(t * 0.9f + index * 1.3f + phase) * spacing * 0.22f;
            return new Vector3(x, y, z);
        }

        /// <summary>Height of a leap above the surface at t in 0..1: a parabola that starts and ends under water.</summary>
        public static float LeapHeight(float t, float peak, float depth)
        {
            t = Mathf.Clamp01(t);
            return 4f * (peak + depth) * t * (1f - t) - depth;
        }

        /// <summary>Slope of LeapHeight with respect to t (for pitching the animal along its arc).</summary>
        public static float LeapSlope(float t, float peak, float depth)
        {
            return 4f * (peak + depth) * (1f - 2f * Mathf.Clamp01(t));
        }

        /// <summary>
        /// A staff member's walk around a building. Returns the distance travelled along the perimeter and
        /// whether they are currently on the move: stroll for a few seconds, stop to tidy, repeat.
        /// </summary>
        public static float PatrolDistance(float time, float hash, float cycleSeconds, float walkFraction, float stride, out bool walking)
        {
            float c = time / cycleSeconds + hash * 37f;
            float whole = Mathf.Floor(c), frac = c - whole;
            walking = frac < walkFraction;
            float prog = walking ? frac / walkFraction : 1f;
            return (whole + prog) * stride;
        }

        /// <summary>Point and travel direction at distance s along a rectangle's perimeter (clockwise seen from above, starting mid-front).</summary>
        public static void RectPerimeter(float halfW, float halfD, float s, out float x, out float z, out float tx, out float tz)
        {
            float total = 4f * (halfW + halfD);
            s = s - Mathf.Floor(s / total) * total;
            // Front edge (z = +halfD) from the middle toward +x, then round the corners.
            if (s < halfW) { x = s; z = halfD; tx = 1f; tz = 0f; return; }
            s -= halfW;
            if (s < 2f * halfD) { x = halfW; z = halfD - s; tx = 0f; tz = -1f; return; }
            s -= 2f * halfD;
            if (s < 2f * halfW) { x = halfW - s; z = -halfD; tx = -1f; tz = 0f; return; }
            s -= 2f * halfW;
            if (s < 2f * halfD) { x = -halfW; z = -halfD + s; tx = 0f; tz = 1f; return; }
            s -= 2f * halfD;
            x = -halfW + s; z = halfD; tx = 1f; tz = 0f;
        }

        /// <summary>HSV to RGB (h, s, v in 0..1) without touching Unity's Color API.</summary>
        public static Vector3 Hsv(float h, float s, float v)
        {
            h = (h - Mathf.Floor(h)) * 6f;
            float c = v * s;
            float x = c * (1f - Mathf.Abs(h % 2f - 1f));
            float m = v - c;
            Vector3 rgb;
            if (h < 1f) rgb = new Vector3(c, x, 0f);
            else if (h < 2f) rgb = new Vector3(x, c, 0f);
            else if (h < 3f) rgb = new Vector3(0f, c, x);
            else if (h < 4f) rgb = new Vector3(0f, x, c);
            else if (h < 5f) rgb = new Vector3(x, 0f, c);
            else rgb = new Vector3(c, 0f, x);
            return new Vector3(rgb.x + m, rgb.y + m, rgb.z + m);
        }
    }
}
