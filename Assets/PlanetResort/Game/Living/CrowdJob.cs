using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace PlanetResort.Game
{
    /// <summary>
    /// Per-guest frame build: smooth the standing height, cull against the horizon and the view frustum,
    /// and write the instance matrix and animation vector for everyone who survives.
    ///
    /// Pure arithmetic over flat arrays: no managed objects, no engine calls, not even Mathf, so Burst can
    /// vectorise it and the worker threads can split it freely (every index only touches its own slot).
    /// The same Execute is also called in a plain loop on the main thread when jobs are switched off, which
    /// is what guarantees the two paths draw the same frame.
    /// </summary>
    [BurstCompile]
    public struct CrowdBuildJob : IJobParallelFor
    {
        // Snapshot of the simulation's structure-of-arrays.
        [ReadOnly] public NativeArray<Vector3> Pos;
        [ReadOnly] public NativeArray<Vector3> Heading;
        [ReadOnly] public NativeArray<byte> State;
        [ReadOnly] public NativeArray<byte> Anim;
        [ReadOnly] public NativeArray<uint> Seed;
        // Renderer-side per-guest data.
        [ReadOnly] public NativeArray<float> TargetHeight;
        [ReadOnly] public NativeArray<byte> Snap;
        [ReadOnly] public NativeArray<float> Scale;
        [ReadOnly] public NativeArray<float> Pace;

        /// <summary>Smoothed standing height; persists between frames.</summary>
        public NativeArray<float> Height;

        [WriteOnly] public NativeArray<Matrix4x4> Matrix;
        /// <summary>x phase, y animation id, z speed, w scale: the Crowd shader's _Anim.</summary>
        [WriteOnly] public NativeArray<Vector4> AnimOut;
        /// <summary>Squared distance to the camera, or -1 when the guest is not drawn this frame.</summary>
        [WriteOnly] public NativeArray<float> Key;

        public Vector3 CamPos, CamDir;
        public Vector4 PlaneL, PlaneR, PlaneT, PlaneB, PlaneN;
        public float VisibleCos, Radius, Lift, Smooth, CullRadius;
        /// <summary>Distant guests are drawn larger so a crowd stays visible from orbit.</summary>
        public float GrowStart, GrowInvRange, GrowAmount;

        const byte StateFree = 0, AnimHidden = 255;

        public void Execute(int i)
        {
            byte anim = Anim[i];
            if (State[i] == StateFree || anim == AnimHidden) { Key[i] = -1f; return; }

            // Height follows its target smoothly whether or not the guest is on screen, so nobody pops
            // into place when the camera swings round.
            float target = TargetHeight[i];
            float h = Height[i];
            h = Snap[i] != 0 ? target : h + (target - h) * Smooth;
            Height[i] = h;

            // (a) Planetary horizon: the far side of the planet costs nothing beyond this point.
            Vector3 up = Pos[i];
            if (up.x * CamDir.x + up.y * CamDir.y + up.z * CamDir.z < VisibleCos) { Key[i] = -1f; return; }

            float r = Radius + h + Lift;
            float px = up.x * r, py = up.y * r, pz = up.z * r;

            // View frustum (sides and near plane).
            float cr = -CullRadius;
            if (PlaneL.x * px + PlaneL.y * py + PlaneL.z * pz + PlaneL.w < cr
                || PlaneR.x * px + PlaneR.y * py + PlaneR.z * pz + PlaneR.w < cr
                || PlaneT.x * px + PlaneT.y * py + PlaneT.z * pz + PlaneT.w < cr
                || PlaneB.x * px + PlaneB.y * py + PlaneB.z * pz + PlaneB.w < cr
                || PlaneN.x * px + PlaneN.y * py + PlaneN.z * pz + PlaneN.w < cr)
            {
                Key[i] = -1f; return;
            }

            // Tangent frame: forward = heading with any radial component removed; right = up × forward.
            Vector3 hd = Heading[i];
            float along = hd.x * up.x + hd.y * up.y + hd.z * up.z;
            float fx = hd.x - up.x * along, fy = hd.y - up.y * along, fz = hd.z - up.z * along;
            float len2 = fx * fx + fy * fy + fz * fz;
            if (len2 < 1e-10f)
            {
                // No usable heading: any tangent will do. up × worldY, or up × worldZ at the poles.
                fx = -up.z; fy = 0f; fz = up.x;
                len2 = fx * fx + fz * fz;
                if (len2 < 1e-6f) { fx = up.y; fy = -up.x; fz = 0f; len2 = fx * fx + fy * fy; }
            }
            float inv = 1f / (float)System.Math.Sqrt(len2);
            fx *= inv; fy *= inv; fz *= inv;
            float rx = up.y * fz - up.z * fy, ry = up.z * fx - up.x * fz, rz = up.x * fy - up.y * fx;

            Matrix4x4 m;
            m.m00 = rx; m.m10 = ry; m.m20 = rz; m.m30 = 0f;
            m.m01 = up.x; m.m11 = up.y; m.m21 = up.z; m.m31 = 0f;
            m.m02 = fx; m.m12 = fy; m.m22 = fz; m.m32 = 0f;
            m.m03 = px; m.m13 = py; m.m23 = pz; m.m33 = 1f;
            Matrix[i] = m;

            float dx = px - CamPos.x, dy = py - CamPos.y, dz = pz - CamPos.z;
            float dist2 = dx * dx + dy * dy + dz * dz;

            // Animation parameters. Phases come from the guest's seed so neighbours never move in step,
            // except on the dance floor, where everyone bounces on the same beat.
            uint seed = Seed[i];
            float phase = (seed & 1023u) * (6.2831853f / 1024f);
            float speed;
            if (anim == 0) speed = 11f * Pace[i];                               // walk
            else if (anim == 1) speed = 1.5f + ((seed >> 10) & 7u) * 0.12f;     // idle
            else if (anim == 2) speed = 4.5f;                                   // swim
            else if (anim == 3) { speed = 6.5f; phase = (seed & 3u) * 3.14159265f; } // dance
            else if (anim == 4) speed = 2.4f;                                   // eat
            else if (anim == 5) speed = 1.1f;                                   // sleep
            else if (anim == 6) speed = 0.9f;                                   // relax
            else speed = 5f + ((seed >> 10) & 3u) * 0.5f;                       // cheer

            float g = ((float)System.Math.Sqrt(dist2) - GrowStart) * GrowInvRange;
            g = g < 0f ? 0f : (g > 1f ? 1f : g);
            g = g * g * (3f - 2f * g);

            Vector4 a;
            a.x = phase; a.y = anim; a.z = speed; a.w = Scale[i] * (1f + GrowAmount * g);
            AnimOut[i] = a;
            Key[i] = dist2;
        }
    }
}
