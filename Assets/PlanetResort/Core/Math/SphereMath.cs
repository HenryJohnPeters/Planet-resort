using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>
    /// Geometry on a sphere. Positions are unit vectors ("dirs") from the planet centre; distances are
    /// either angles in radians or surface units (angle * radius). A "yaw" is a rotation about the local
    /// up axis measured clockwise from local north, so every placed object has a stable, saveable heading.
    /// </summary>
    public static class SphereMath
    {
        /// <summary>Stable tangent frame for a point on the sphere. Degenerates gracefully at the poles.</summary>
        public static void Basis(Vector3 up, out Vector3 east, out Vector3 north)
        {
            Vector3 e = Vector3.Cross(up, Vector3.up);
            if (e.sqrMagnitude < 1e-6f) e = Vector3.Cross(up, Vector3.forward);
            east = e.normalized;
            north = Vector3.Cross(east, up);
        }

        /// <summary>Rodrigues rotation of v around a unit axis by rad radians.</summary>
        public static Vector3 Rotate(Vector3 v, Vector3 axis, float rad)
        {
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            return v * c + Vector3.Cross(axis, v) * s + axis * (Vector3.Dot(axis, v) * (1f - c));
        }

        /// <summary>Angle in radians between two unit vectors; stable for tiny and near-PI angles.</summary>
        public static float Angle(Vector3 a, Vector3 b)
        {
            return Mathf.Atan2(Vector3.Cross(a, b).magnitude, Vector3.Dot(a, b));
        }

        /// <summary>Unit tangent at 'from' pointing along the great circle toward 'to'.</summary>
        public static Vector3 Heading(Vector3 from, Vector3 to)
        {
            Vector3 t = to - from * Vector3.Dot(from, to);
            float m = t.magnitude;
            if (m < 1e-6f) { Basis(from, out _, out Vector3 n); return n; }
            return t / m;
        }

        /// <summary>Moves along the great circle from 'from' toward 'to' by at most maxAngle radians.</summary>
        public static Vector3 MoveToward(Vector3 from, Vector3 to, float maxAngle)
        {
            float ang = Angle(from, to);
            if (ang <= maxAngle || ang < 1e-6f) return to;
            Vector3 axis = Vector3.Cross(from, to);
            float m = axis.magnitude;
            if (m < 1e-6f) { Basis(from, out axis, out _); } else axis /= m;
            return Rotate(from, axis, maxAngle).normalized;
        }

        public static Vector3 Slerp(Vector3 a, Vector3 b, float t)
        {
            float ang = Angle(a, b);
            if (ang < 1e-5f) return a;
            float s = Mathf.Sin(ang);
            return ((a * Mathf.Sin((1f - t) * ang) + b * Mathf.Sin(t * ang)) / s).normalized;
        }

        /// <summary>Local forward (tangent) for a yaw at 'up'. Yaw 0 faces north, PI/2 faces east.</summary>
        public static Vector3 Forward(Vector3 up, float yaw)
        {
            Basis(up, out Vector3 e, out Vector3 n);
            return n * Mathf.Cos(yaw) + e * Mathf.Sin(yaw);
        }

        public static Vector3 Right(Vector3 up, float yaw)
        {
            Basis(up, out Vector3 e, out Vector3 n);
            return e * Mathf.Cos(yaw) - n * Mathf.Sin(yaw);
        }

        /// <summary>Yaw of a tangent direction at 'up'.</summary>
        public static float YawOf(Vector3 up, Vector3 tangent)
        {
            Basis(up, out Vector3 e, out Vector3 n);
            return Mathf.Atan2(Vector3.Dot(tangent, e), Vector3.Dot(tangent, n));
        }

        /// <summary>
        /// Point reached by stepping localX to the right and localZ forward (surface units) from 'dir' in
        /// the frame given by yaw. Exact for small offsets, which is all construction ever needs.
        /// </summary>
        public static Vector3 Offset(Vector3 dir, float yaw, float localX, float localZ, float radius)
        {
            Vector3 f = Forward(dir, yaw);
            Vector3 r = Vector3.Cross(dir, f);
            return (dir * radius + r * localX + f * localZ).normalized;
        }

        /// <summary>Expresses 'p' in the local frame (right, forward) of 'origin' with the given yaw, in surface units.</summary>
        public static Vector2 ToLocal(Vector3 origin, float yaw, Vector3 p, float radius)
        {
            float d = Vector3.Dot(origin, p);
            if (d < 0.05f) return new Vector2(1e6f, 1e6f);
            Vector3 proj = p / d - origin; // gnomonic projection onto the tangent plane
            Vector3 f = Forward(origin, yaw);
            Vector3 r = Vector3.Cross(origin, f);
            return new Vector2(Vector3.Dot(proj, r) * radius, Vector3.Dot(proj, f) * radius);
        }

        /// <summary>Carries a yaw from one point to another so an object keeps its visual heading while dragged.</summary>
        public static float TransportYaw(Vector3 from, float yaw, Vector3 to)
        {
            Vector3 f = Forward(from, yaw);
            Vector3 axis = Vector3.Cross(from, to);
            float m = axis.magnitude;
            if (m < 1e-6f) return yaw;
            f = Rotate(f, axis / m, Angle(from, to));
            return YawOf(to, f);
        }

        public static float WrapAngle(float rad)
        {
            const float twoPi = Mathf.PI * 2f;
            rad %= twoPi;
            if (rad > Mathf.PI) rad -= twoPi; else if (rad < -Mathf.PI) rad += twoPi;
            return rad;
        }

        public static Vector3 FromLatLon(float latDeg, float lonDeg)
        {
            float la = latDeg * Mathf.Deg2Rad, lo = lonDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(la) * Mathf.Cos(lo), Mathf.Sin(la), Mathf.Cos(la) * Mathf.Sin(lo));
        }
    }

    /// <summary>3x3 rotation used by the procedural modeller. Matches Unity's Quaternion.Euler (Z, then X, then Y).</summary>
    public struct Mat3
    {
        public Vector3 c0, c1, c2; // columns: images of X, Y, Z

        public static Mat3 Identity => new Mat3 { c0 = Vector3.right, c1 = Vector3.up, c2 = Vector3.forward };

        public static Mat3 Euler(float xDeg, float yDeg, float zDeg)
        {
            float x = xDeg * Mathf.Deg2Rad, y = yDeg * Mathf.Deg2Rad, z = zDeg * Mathf.Deg2Rad;
            float cx = Mathf.Cos(x), sx = Mathf.Sin(x), cy = Mathf.Cos(y), sy = Mathf.Sin(y), cz = Mathf.Cos(z), sz = Mathf.Sin(z);
            // R = Ry * Rx * Rz
            return new Mat3
            {
                c0 = new Vector3(cy * cz + sy * sx * sz, cx * sz, -sy * cz + cy * sx * sz),
                c1 = new Vector3(-cy * sz + sy * sx * cz, cx * cz, sy * sz + cy * sx * cz),
                c2 = new Vector3(sy * cx, -sx, cy * cx)
            };
        }

        public Vector3 Mul(Vector3 v) => c0 * v.x + c1 * v.y + c2 * v.z;
    }
}
