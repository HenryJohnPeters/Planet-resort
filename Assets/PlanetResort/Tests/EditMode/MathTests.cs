using System;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    public class MathTests
    {
        internal static Vector3 RandomDir(ref Rng r)
        {
            while (true)
            {
                var v = new Vector3(r.Range(-1f, 1f), r.Range(-1f, 1f), r.Range(-1f, 1f));
                float m = v.magnitude;
                if (m > 0.1f && m <= 1f) return v / m;
            }
        }

        internal static void AssertVec(Vector3 expected, Vector3 actual, float tol, string what = "")
        {
            Assert.IsTrue((expected - actual).magnitude <= tol, what + " expected " + Str(expected) + " but was " + Str(actual));
        }

        static string Str(Vector3 v) => "(" + v.x.ToString("F5") + ", " + v.y.ToString("F5") + ", " + v.z.ToString("F5") + ")";

        static readonly Vector3[] Awkward =
        {
            Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back,
            new Vector3(1e-4f, 1f, 0f).normalized, new Vector3(0f, -1f, 1e-4f).normalized
        };

        // ------------------------------------------------------------------ tangent frames

        [Test]
        public void BasisIsOrthonormalEverywhere()
        {
            var rng = new Rng(11);
            for (int i = 0; i < 2000; i++)
            {
                Vector3 up = i < Awkward.Length ? Awkward[i] : RandomDir(ref rng);
                SphereMath.Basis(up, out Vector3 e, out Vector3 n);
                Assert.AreEqual(1f, e.magnitude, 1e-4f, "east length at " + up);
                Assert.AreEqual(1f, n.magnitude, 1e-4f, "north length at " + up);
                Assert.AreEqual(0f, Vector3.Dot(e, n), 1e-4f);
                Assert.AreEqual(0f, Vector3.Dot(e, up), 1e-4f);
                Assert.AreEqual(0f, Vector3.Dot(n, up), 1e-4f);
            }
        }

        [Test]
        public void BasisNorthPointsTowardThePole()
        {
            var rng = new Rng(12);
            for (int i = 0; i < 500; i++)
            {
                Vector3 up = RandomDir(ref rng);
                if (Mathf.Abs(up.y) > 0.999f) continue;
                SphereMath.Basis(up, out _, out Vector3 n);
                Assert.Greater(Vector3.Dot(n, Vector3.up), 0f, "north should have a +Y component at " + up);
            }
        }

        /// <summary>Unity is left-handed: with y up and z forward, Cross(up, forward) must be +x (right).</summary>
        [Test]
        public void FrameMatchesUnityHandedness()
        {
            AssertVec(Vector3.right, Vector3.Cross(Vector3.up, Vector3.forward), 1e-6f, "Cross(up, forward)");
            var rng = new Rng(13);
            for (int i = 0; i < 1000; i++)
            {
                Vector3 up = i < Awkward.Length ? Awkward[i] : RandomDir(ref rng);
                float yaw = rng.Range(-Mathf.PI, Mathf.PI);
                Vector3 f = SphereMath.Forward(up, yaw), r = SphereMath.Right(up, yaw);
                AssertVec(r, Vector3.Cross(up, f), 1e-4f, "Right == Cross(up, forward)");
                Assert.AreEqual(1f, f.magnitude, 1e-4f);
                Assert.AreEqual(0f, Vector3.Dot(f, up), 1e-4f);
                // Yaw 0 looks north, a quarter turn clockwise looks east.
                SphereMath.Basis(up, out Vector3 e, out Vector3 n);
                AssertVec(n, SphereMath.Forward(up, 0f), 1e-5f, "yaw 0 = north");
                AssertVec(e, SphereMath.Forward(up, Mathf.PI * 0.5f), 1e-5f, "yaw 90 = east");
                AssertVec(e, SphereMath.Right(up, 0f), 1e-5f, "right at yaw 0 = east");
            }
        }

        [Test]
        public void YawOfInvertsForward()
        {
            var rng = new Rng(14);
            for (int i = 0; i < 1000; i++)
            {
                Vector3 up = RandomDir(ref rng);
                float yaw = rng.Range(-3.1f, 3.1f);
                Assert.AreEqual(yaw, SphereMath.YawOf(up, SphereMath.Forward(up, yaw)), 2e-3f);
            }
        }

        // ------------------------------------------------------------------ movement on the sphere

        [Test]
        public void AngleAgreesWithAcosAndStaysPreciseWhenTiny()
        {
            var rng = new Rng(15);
            for (int i = 0; i < 500; i++)
            {
                Vector3 a = RandomDir(ref rng), b = RandomDir(ref rng);
                float expected = Mathf.Acos(Mathf.Clamp(Vector3.Dot(a, b), -1f, 1f));
                Assert.AreEqual(expected, SphereMath.Angle(a, b), 2e-3f);
            }
            Vector3 p = new Vector3(0.3f, 0.5f, 0.8f).normalized;
            SphereMath.Basis(p, out Vector3 e, out _);
            foreach (float tiny in new[] { 1e-5f, 1e-4f, 1e-3f })
            {
                Vector3 q = SphereMath.Rotate(p, Vector3.Cross(p, e).normalized, tiny);
                Assert.AreEqual(tiny, SphereMath.Angle(p, q), tiny * 0.05f + 2e-7f, "tiny angle " + tiny);
            }
            Assert.AreEqual(0f, SphereMath.Angle(p, p), 1e-6f);
            Assert.AreEqual(Mathf.PI, SphereMath.Angle(p, -p), 1e-3f);
        }

        [Test]
        public void RotatePreservesLengthAndComposes()
        {
            var rng = new Rng(16);
            for (int i = 0; i < 300; i++)
            {
                Vector3 v = RandomDir(ref rng) * rng.Range(0.5f, 3f), axis = RandomDir(ref rng);
                float a = rng.Range(-6f, 6f);
                Vector3 r = SphereMath.Rotate(v, axis, a);
                Assert.AreEqual(v.magnitude, r.magnitude, 1e-4f);
                Assert.AreEqual(Vector3.Dot(v, axis), Vector3.Dot(r, axis), 1e-4f, "component along the axis is untouched");
                AssertVec(v, SphereMath.Rotate(r, axis, -a), 1e-4f, "rotate back");
                AssertVec(v, SphereMath.Rotate(v, axis, Mathf.PI * 2f), 1e-4f, "full turn");
            }
            // A quarter turn about +Y takes +Z to +X (clockwise seen from above), like Quaternion.AngleAxis.
            AssertVec(Vector3.right, SphereMath.Rotate(Vector3.forward, Vector3.up, Mathf.PI * 0.5f), 1e-5f, "quarter turn");
        }

        [Test]
        public void MoveTowardStepsAlongTheGreatCircleAndNeverOvershoots()
        {
            var rng = new Rng(17);
            for (int i = 0; i < 1000; i++)
            {
                Vector3 a = RandomDir(ref rng), b = RandomDir(ref rng);
                float total = SphereMath.Angle(a, b), step = rng.Range(0.001f, 0.6f);
                Vector3 m = SphereMath.MoveToward(a, b, step);
                Assert.AreEqual(1f, m.magnitude, 1e-4f);
                if (total <= step) { AssertVec(b, m, 1e-6f, "arrives exactly"); continue; }
                Assert.AreEqual(step, SphereMath.Angle(a, m), 2e-4f, "moved by the step");
                Assert.AreEqual(total - step, SphereMath.Angle(m, b), 5e-4f, "got closer by the step");
                // Still on the great circle through a and b.
                Vector3 normal = Vector3.Cross(a, b).normalized;
                Assert.AreEqual(0f, Vector3.Dot(m, normal), 1e-4f);
            }
        }

        [Test]
        public void MoveTowardHandlesDegenerateTargets()
        {
            Vector3 a = new Vector3(0.2f, 0.9f, -0.3f).normalized;
            AssertVec(a, SphereMath.MoveToward(a, a, 0.1f), 1e-6f, "same point");
            Vector3 anti = SphereMath.MoveToward(a, -a, 0.25f);
            Assert.IsFalse(float.IsNaN(anti.x) || float.IsNaN(anti.y) || float.IsNaN(anti.z), "antipodal target must not produce NaN");
            Assert.AreEqual(1f, anti.magnitude, 1e-4f);
            Assert.AreEqual(0.25f, SphereMath.Angle(a, anti), 1e-3f);
            // Walking in many small steps reaches the target in the expected number of steps.
            Vector3 from = Vector3.right, to = new Vector3(-0.5f, 0.6f, 0.62f).normalized;
            float dist = SphereMath.Angle(from, to);
            int steps = 0;
            while ((from - to).sqrMagnitude > 1e-12f && steps < 10000) { from = SphereMath.MoveToward(from, to, 0.01f); steps++; }
            Assert.AreEqual(Mathf.CeilToInt(dist / 0.01f), steps, 2);
        }

        [Test]
        public void SlerpInterpolatesByAngle()
        {
            var rng = new Rng(18);
            for (int i = 0; i < 300; i++)
            {
                Vector3 a = RandomDir(ref rng), b = RandomDir(ref rng);
                float total = SphereMath.Angle(a, b);
                if (total > 3f) continue;
                AssertVec(a, SphereMath.Slerp(a, b, 0f), 1e-4f, "t=0");
                AssertVec(b, SphereMath.Slerp(a, b, 1f), 1e-4f, "t=1");
                float t = rng.Range(0.05f, 0.95f);
                Vector3 m = SphereMath.Slerp(a, b, t);
                Assert.AreEqual(1f, m.magnitude, 1e-4f);
                Assert.AreEqual(total * t, SphereMath.Angle(a, m), 1e-3f);
            }
        }

        [Test]
        public void HeadingIsTangentAndPointsAtTheTarget()
        {
            var rng = new Rng(19);
            for (int i = 0; i < 300; i++)
            {
                Vector3 a = RandomDir(ref rng), b = RandomDir(ref rng);
                if (SphereMath.Angle(a, b) > 3f) continue;
                Vector3 h = SphereMath.Heading(a, b);
                Assert.AreEqual(1f, h.magnitude, 1e-4f);
                Assert.AreEqual(0f, Vector3.Dot(h, a), 1e-4f);
                Assert.Less(SphereMath.Angle(SphereMath.MoveToward(a, b, 0.01f), (a + h * 0.01f).normalized), 1e-3f);
            }
            Vector3 p = Vector3.forward;
            Assert.AreEqual(1f, SphereMath.Heading(p, p).magnitude, 1e-4f, "heading to self falls back to north");
        }

        // ------------------------------------------------------------------ local frames used by construction

        [Test]
        public void OffsetAndToLocalRoundTrip()
        {
            var rng = new Rng(20);
            const float R = 40f;
            for (int i = 0; i < 2000; i++)
            {
                Vector3 dir = i < Awkward.Length ? Awkward[i] : RandomDir(ref rng);
                float yaw = rng.Range(-Mathf.PI, Mathf.PI), x = rng.Range(-6f, 6f), z = rng.Range(-6f, 6f);
                Vector3 p = SphereMath.Offset(dir, yaw, x, z, R);
                Assert.AreEqual(1f, p.magnitude, 1e-4f);
                Vector2 l = SphereMath.ToLocal(dir, yaw, p, R);
                Assert.AreEqual(x, l.x, 2e-3f, "local x");
                Assert.AreEqual(z, l.y, 2e-3f, "local z");
            }
        }

        [Test]
        public void OffsetMovesRightAndForward()
        {
            const float R = 40f;
            Vector3 dir = new Vector3(0.6f, 0.3f, 0.74f).normalized;
            float yaw = 0.7f;
            Vector3 right = SphereMath.Offset(dir, yaw, 1f, 0f, R), fwd = SphereMath.Offset(dir, yaw, 0f, 1f, R);
            Assert.Greater(Vector3.Dot(SphereMath.Heading(dir, right), SphereMath.Right(dir, yaw)), 0.999f);
            Assert.Greater(Vector3.Dot(SphereMath.Heading(dir, fwd), SphereMath.Forward(dir, yaw)), 0.999f);
            Assert.AreEqual(1f, SphereMath.Angle(dir, fwd) * R, 2e-3f, "one unit is one unit");
            // Points behind the horizon are reported as very far away rather than wrapping round.
            Assert.Greater(SphereMath.ToLocal(dir, yaw, -dir, R).magnitude, 1e5f);
        }

        [Test]
        public void TransportYawKeepsHeadingAlongTheWay()
        {
            var rng = new Rng(21);
            for (int i = 0; i < 500; i++)
            {
                Vector3 a = RandomDir(ref rng);
                SphereMath.Basis(a, out Vector3 e, out Vector3 n);
                float ang = rng.Range(0f, 6.28f);
                Vector3 b = SphereMath.Rotate(a, Vector3.Cross(a, e * Mathf.Cos(ang) + n * Mathf.Sin(ang)).normalized, rng.Range(0.01f, 0.5f));
                if (Mathf.Abs(a.y) > 0.98f || Mathf.Abs(b.y) > 0.98f) continue;

                // The direction of travel stays the direction of travel.
                float yawTravel = SphereMath.YawOf(a, SphereMath.Heading(a, b));
                float moved = SphereMath.TransportYaw(a, yawTravel, b);
                Vector3 expected = -SphereMath.Heading(b, a);
                Assert.Greater(Vector3.Dot(SphereMath.Forward(b, moved), expected), 0.9995f, "travel direction preserved");

                // There and back again returns the original yaw, and relative angles are preserved.
                float yaw = rng.Range(-3f, 3f);
                float there = SphereMath.TransportYaw(a, yaw, b), back = SphereMath.TransportYaw(b, there, a);
                Assert.AreEqual(0f, SphereMath.WrapAngle(back - yaw), 2e-3f, "round trip");
                Assert.AreEqual(SphereMath.WrapAngle(yaw - yawTravel), SphereMath.WrapAngle(there - moved), 2e-3f, "angle to the travel direction preserved");
            }
            Vector3 p = new Vector3(0.5f, 0.5f, 0.7f).normalized;
            Assert.AreEqual(1.234f, SphereMath.TransportYaw(p, 1.234f, p), 1e-6f, "no movement, no change");
        }

        [Test]
        public void WrapAngleAndLatLon()
        {
            for (float a = -20f; a < 20f; a += 0.37f)
            {
                float w = SphereMath.WrapAngle(a);
                Assert.IsTrue(w >= -Mathf.PI - 1e-5f && w <= Mathf.PI + 1e-5f, "wrapped " + a + " -> " + w);
                Assert.AreEqual(Mathf.Sin(a), Mathf.Sin(w), 1e-4f);
                Assert.AreEqual(Mathf.Cos(a), Mathf.Cos(w), 1e-4f);
            }
            AssertVec(Vector3.up, SphereMath.FromLatLon(90f, 0f), 1e-5f, "north pole");
            AssertVec(Vector3.right, SphereMath.FromLatLon(0f, 0f), 1e-5f, "lon 0");
            AssertVec(Vector3.forward, SphereMath.FromLatLon(0f, 90f), 1e-5f, "lon 90");
            Assert.AreEqual(Mathf.Sin(30f * Mathf.Deg2Rad), SphereMath.FromLatLon(30f, 123f).y, 1e-5f);
        }

        // ------------------------------------------------------------------ Mat3 (must match Quaternion.Euler)

        [Test]
        public void EulerMatchesHandComputedUnityRotations()
        {
            const float t = 1e-5f;
            Mat3 id = Mat3.Euler(0f, 0f, 0f);
            AssertVec(Vector3.right, id.c0, t); AssertVec(Vector3.up, id.c1, t); AssertVec(Vector3.forward, id.c2, t);

            // Yaw: Quaternion.Euler(0, 90, 0) turns forward into right and right into back.
            Mat3 yaw = Mat3.Euler(0f, 90f, 0f);
            AssertVec(Vector3.right, yaw.Mul(Vector3.forward), t, "yaw forward");
            AssertVec(Vector3.back, yaw.Mul(Vector3.right), t, "yaw right");
            AssertVec(Vector3.up, yaw.Mul(Vector3.up), t, "yaw up");

            // Pitch: Quaternion.Euler(90, 0, 0) tips forward down and up forward.
            Mat3 pitch = Mat3.Euler(90f, 0f, 0f);
            AssertVec(Vector3.down, pitch.Mul(Vector3.forward), t, "pitch forward");
            AssertVec(Vector3.forward, pitch.Mul(Vector3.up), t, "pitch up");
            AssertVec(Vector3.right, pitch.Mul(Vector3.right), t, "pitch right");

            // Roll: Quaternion.Euler(0, 0, 90) turns right into up and up into left.
            Mat3 roll = Mat3.Euler(0f, 0f, 90f);
            AssertVec(Vector3.up, roll.Mul(Vector3.right), t, "roll right");
            AssertVec(Vector3.left, roll.Mul(Vector3.up), t, "roll up");
            AssertVec(Vector3.forward, roll.Mul(Vector3.forward), t, "roll forward");

            // Order is Z, then X, then Y. Euler(90, 90, 0): up -> forward (X) -> right (Y).
            Mat3 xy = Mat3.Euler(90f, 90f, 0f);
            AssertVec(Vector3.right, xy.Mul(Vector3.up), t, "x then y: up");
            AssertVec(Vector3.down, xy.Mul(Vector3.forward), t, "x then y: forward");
            // Euler(0, 90, 90): right -> up (Z) -> up (Y); up -> left (Z) -> forward (Y).
            Mat3 zy = Mat3.Euler(0f, 90f, 90f);
            AssertVec(Vector3.up, zy.Mul(Vector3.right), t, "z then y: right");
            AssertVec(Vector3.forward, zy.Mul(Vector3.up), t, "z then y: up");
            // Euler(90, 0, 90): right -> up (Z) -> forward (X).
            Mat3 zx = Mat3.Euler(90f, 0f, 90f);
            AssertVec(Vector3.forward, zx.Mul(Vector3.right), t, "z then x: right");

            // A 45 degree yaw of forward lands between forward and right.
            float h = Mathf.Sqrt(0.5f);
            AssertVec(new Vector3(h, 0f, h), Mat3.Euler(0f, 45f, 0f).Mul(Vector3.forward), t, "45 degree yaw");
            // 30 degree pitch: forward dips by sin(30).
            AssertVec(new Vector3(0f, -0.5f, Mathf.Cos(30f * Mathf.Deg2Rad)), Mat3.Euler(30f, 0f, 0f).Mul(Vector3.forward), t, "30 degree pitch");
        }

        [Test]
        public void EulerIsAlwaysAProperRotation()
        {
            var rng = new Rng(22);
            for (int i = 0; i < 500; i++)
            {
                Mat3 m = Mat3.Euler(rng.Range(-360f, 360f), rng.Range(-360f, 360f), rng.Range(-360f, 360f));
                Assert.AreEqual(1f, m.c0.magnitude, 1e-4f); Assert.AreEqual(1f, m.c1.magnitude, 1e-4f); Assert.AreEqual(1f, m.c2.magnitude, 1e-4f);
                Assert.AreEqual(0f, Vector3.Dot(m.c0, m.c1), 1e-4f); Assert.AreEqual(0f, Vector3.Dot(m.c1, m.c2), 1e-4f); Assert.AreEqual(0f, Vector3.Dot(m.c0, m.c2), 1e-4f);
                // Determinant +1: no mirroring, so triangle winding survives every part rotation.
                Assert.AreEqual(1f, Vector3.Dot(Vector3.Cross(m.c0, m.c1), m.c2), 1e-4f);
                Vector3 v = RandomDir(ref rng) * 2f;
                Assert.AreEqual(2f, m.Mul(v).magnitude, 1e-4f);
            }
        }

        // ------------------------------------------------------------------ noise and random numbers

        [Test]
        public void NoiseIsDeterministicBoundedAndSmooth()
        {
            var a = new Noise(7); var b = new Noise(7); var c = new Noise(8);
            var rng = new Rng(23);
            float min = 1f, max = -1f, sum = 0f; int differs = 0; const int n = 20000;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = new Vector3(rng.Range(-40f, 40f), rng.Range(-40f, 40f), rng.Range(-40f, 40f));
                float v = a.Sample(p);
                Assert.AreEqual(v, b.Sample(p), "same seed, same value");
                if (Mathf.Abs(v - c.Sample(p)) > 1e-4f) differs++;
                Assert.IsFalse(float.IsNaN(v));
                min = Mathf.Min(min, v); max = Mathf.Max(max, v); sum += v;

                float fbm = a.Fbm(p, 5);
                Assert.IsTrue(fbm >= -1.05f && fbm <= 1.05f, "fbm out of range: " + fbm);
                float ridged = a.Ridged(p, 4);
                Assert.IsTrue(ridged >= 0f && ridged <= 1.0001f, "ridged out of range: " + ridged);
            }
            Assert.GreaterOrEqual(min, -1.05f); Assert.LessOrEqual(max, 1.05f);
            Assert.Less(min, -0.6f, "noise should use most of its range"); Assert.Greater(max, 0.6f);
            Assert.AreEqual(0f, sum / n, 0.03f, "noise should be centred");
            Assert.Greater(differs, n * 9 / 10, "different seeds should give different fields");

            // Continuity: a tiny step never produces a jump (seams would show up as cliffs in the terrain).
            for (int i = 0; i < 4000; i++)
            {
                Vector3 p = new Vector3(rng.Range(-20f, 20f), rng.Range(-20f, 20f), rng.Range(-20f, 20f));
                Vector3 q = p + RandomDir(ref rng) * 0.002f;
                Assert.Less(Mathf.Abs(a.Sample(p) - a.Sample(q)), 0.02f, "discontinuity near " + p);
            }
        }

        [Test]
        public void RngIsDeterministicAndInRange()
        {
            var a = new Rng(99); var b = new Rng(99); var z = new Rng(0);
            var buckets = new int[10];
            for (int i = 0; i < 20000; i++)
            {
                float v = a.Value;
                Assert.AreEqual(v, b.Value);
                Assert.IsTrue(v >= 0f && v < 1f);
                buckets[(int)(v * 10f)]++;
                int k = a.Range(3, 9); b.Range(3, 9);
                Assert.IsTrue(k >= 3 && k < 9);
                float f = a.Range(-2f, 5f); b.Range(-2f, 5f);
                Assert.IsTrue(f >= -2f && f < 5f);
            }
            foreach (int count in buckets) Assert.IsTrue(count > 1700 && count < 2300, "uneven distribution: " + count);
            Assert.AreNotEqual(z.Next(), z.Next(), "a zero seed must still produce a sequence");
            Assert.AreEqual(5, a.Range(5, 5), "empty range returns min");
            Assert.AreEqual(5, a.Range(5, 2), "inverted range returns min");
            Assert.IsNull(a.Pick<string>(null));
            Assert.IsNull(a.Pick(new string[0]));
            Assert.AreEqual(Rng.Hash(12, 34), Rng.Hash(12, 34));
            Assert.AreNotEqual(Rng.Hash(12, 34), Rng.Hash(34, 12));
            float h = Rng.Hash01(5, 6);
            Assert.IsTrue(h >= 0f && h < 1f);
        }

        [Test]
        public void PaletteParsesHexAndFallsBack()
        {
            Color32 c = Palette.Hex("#FF8000");
            Assert.AreEqual(255, c.r); Assert.AreEqual(128, c.g); Assert.AreEqual(0, c.b); Assert.AreEqual(255, c.a);
            Color32 noHash = Palette.Hex("0a0B0c");
            Assert.AreEqual(10, noHash.r); Assert.AreEqual(11, noHash.g); Assert.AreEqual(12, noHash.b);
            var fallback = new Color32(1, 2, 3, 4);
            foreach (string bad in new[] { null, "", "#12", "#GGGGGG", "banana" })
            {
                Color32 f = Palette.Hex(bad, fallback);
                Assert.AreEqual(1, f.r, "fallback for '" + bad + "'"); Assert.AreEqual(4, f.a);
            }
            Color32 mid = Palette.Lerp(new Color32(0, 0, 0, 255), new Color32(200, 100, 50, 255), 0.5f);
            Assert.AreEqual(100, mid.r); Assert.AreEqual(50, mid.g); Assert.AreEqual(25, mid.b);
            Color32 bright = Palette.Scale(new Color32(200, 100, 50, 9), 2f);
            Assert.AreEqual(255, bright.r); Assert.AreEqual(200, bright.g); Assert.AreEqual(100, bright.b); Assert.AreEqual(9, bright.a);
        }
    }
}
