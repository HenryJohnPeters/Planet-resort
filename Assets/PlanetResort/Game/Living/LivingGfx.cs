using UnityEngine;
using UnityEngine.Rendering;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Everything the living-world subsystems need to know about the current frame, gathered once by
    /// LivingWorld so each subsystem stays a plain class with no Unity lifecycle of its own.
    /// </summary>
    public sealed class LivingFrame
    {
        public GameSession Session;
        public ResortSim Sim;
        public PlanetView Planet;
        public PlanetCamera Camera;
        public Camera Cam;
        public PlanetTerrain Terrain;
        public float Radius;

        /// <summary>Real seconds this frame, and the same scaled to zero while the game is paused.</summary>
        public float Dt, LifeDt;
        /// <summary>Seconds of un-paused play; drives all ambient motion so the world freezes when the game does.</summary>
        public float LifeTime;
        public int FrameIndex;
        public bool Paused;

        public Vector3 CamPos, CamRight, CamUp, CamForward;
        /// <summary>Unit vector from the planet centre to the camera, and the point the camera is looking at.</summary>
        public Vector3 CamDir, Focus;
        public float Altitude;
        /// <summary>Daylight (-1..1) at the camera focus.</summary>
        public float FocusDaylight;

        public bool ReduceMotion;
        /// <summary>1 normally, lower with "reduce motion": scales bounces, wobbles and flaps.</summary>
        public float Motion = 1f;
        public QualityManager.Profile Profile;

        /// <summary>Additive glow sprites shared by every subsystem (engine glows, beacons, halos, meteors).</summary>
        public TintBatch Glow;

        // Frustum side planes (inward normals) and the near plane, as (nx, ny, nz, d).
        public Vector4 PlaneL, PlaneR, PlaneT, PlaneB, PlaneN;

        /// <summary>On the camera's side of the planet (sea-level horizon plus a margin)?</summary>
        public bool Visible(Vector3 dir, float marginRadians = 0.08f) => Vector3.Dot(dir, Planet.CameraDir) >= Planet.VisibleCos(marginRadians);

        /// <summary>Horizon test for something flying at 'altitude' above sea level.</summary>
        public bool VisibleAt(Vector3 dir, float altitude, float marginRadians = 0.05f)
        {
            return Vector3.Dot(dir, Planet.CameraDir) >= LivingMath.ElevatedVisibleCos(Planet.HorizonCos, Radius, altitude, marginRadians);
        }

        public bool InFrustum(Vector3 p, float radius)
        {
            return Side(PlaneL, p) >= -radius && Side(PlaneR, p) >= -radius && Side(PlaneT, p) >= -radius && Side(PlaneB, p) >= -radius && Side(PlaneN, p) >= -radius;
        }

        static float Side(Vector4 plane, Vector3 p) => plane.x * p.x + plane.y * p.y + plane.z * p.z + plane.w;

        /// <summary>
        /// Builds the culling planes from the live camera. minAspect widens the horizontal field so a
        /// postcard rendered at a broader aspect than the screen still contains everything.
        /// </summary>
        public void BuildPlanes(float minAspect, float guard)
        {
            float halfV = Cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float tanV = Mathf.Tan(halfV) * guard;
            float tanH = tanV * Mathf.Max(Cam.aspect, minAspect);
            PlaneL = Plane(CamRight + CamForward * tanH);
            PlaneR = Plane(-CamRight + CamForward * tanH);
            PlaneB = Plane(CamUp + CamForward * tanV);
            PlaneT = Plane(-CamUp + CamForward * tanV);
            Vector3 n = CamForward;
            PlaneN = new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, CamPos + CamForward * Cam.nearClipPlane));
        }

        Vector4 Plane(Vector3 normal)
        {
            normal.Normalize();
            return new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(normal, CamPos));
        }

        /// <summary>A size that looks roughly constant on screen: grows with distance from the camera.</summary>
        public float ScreenScale(Vector3 worldPos, float perUnit, float min, float max)
        {
            return Mathf.Clamp(Vector3.Distance(worldPos, CamPos) * perUnit, min, max);
        }
    }

    /// <summary>Matrix builders that avoid quaternions: every pose here already knows its axes.</summary>
    public static class LivingGfx
    {
        public static readonly int ColorA = Shader.PropertyToID("_ColorA");
        public static readonly int ColorB = Shader.PropertyToID("_ColorB");
        public static readonly int Anim = Shader.PropertyToID("_Anim");
        public static readonly int CrowdTime = Shader.PropertyToID("_PR_CrowdTime");
        public static readonly int CloudFade = Shader.PropertyToID("_PR_CloudFade");
        public static readonly int Glow = Shader.PropertyToID("_Glow");
        public static readonly int Motion = Shader.PropertyToID("_Motion");

        /// <summary>Columns are the images of the model's X, Y and Z axes; 'scale' is uniform.</summary>
        public static Matrix4x4 Basis(Vector3 pos, Vector3 right, Vector3 up, Vector3 forward, float scale = 1f)
        {
            Matrix4x4 m;
            m.m00 = right.x * scale; m.m10 = right.y * scale; m.m20 = right.z * scale; m.m30 = 0f;
            m.m01 = up.x * scale; m.m11 = up.y * scale; m.m21 = up.z * scale; m.m31 = 0f;
            m.m02 = forward.x * scale; m.m12 = forward.y * scale; m.m22 = forward.z * scale; m.m32 = 0f;
            m.m03 = pos.x; m.m13 = pos.y; m.m23 = pos.z; m.m33 = 1f;
            return m;
        }

        /// <summary>Upright pose on (or above) the planet: +Y along 'up', +Z along the heading.</summary>
        public static Matrix4x4 Standing(Vector3 pos, Vector3 up, Vector3 heading, float scale = 1f)
        {
            LivingMath.Frame(up, heading, out Vector3 right, out Vector3 forward);
            return Basis(pos, right, up, forward, scale);
        }

        /// <summary>Camera-facing quad (for the unit quad from Gfx.Quad) of the given width and height.</summary>
        public static Matrix4x4 Billboard(LivingFrame f, Vector3 pos, float width, float height)
        {
            Matrix4x4 m;
            Vector3 r = f.CamRight * width, u = f.CamUp * height, z = f.CamForward;
            m.m00 = r.x; m.m10 = r.y; m.m20 = r.z; m.m30 = 0f;
            m.m01 = u.x; m.m11 = u.y; m.m21 = u.z; m.m31 = 0f;
            m.m02 = z.x; m.m12 = z.y; m.m22 = z.z; m.m32 = 0f;
            m.m03 = pos.x; m.m13 = pos.y; m.m23 = pos.z; m.m33 = 1f;
            return m;
        }

        /// <summary>Quad stretched along 'axis' and turned about it to face the camera (streaks, trails).</summary>
        public static Matrix4x4 Streak(LivingFrame f, Vector3 pos, Vector3 axis, float length, float width)
        {
            Vector3 toCam = f.CamPos - pos;
            Vector3 across = Vector3.Cross(axis, toCam);
            if (across.sqrMagnitude < 1e-8f) across = Vector3.Cross(axis, f.CamUp);
            across.Normalize();
            Vector3 normal = Vector3.Cross(axis, across);
            return Basis(pos, axis * length, across * width, normal, 1f);
        }

        public static Vector4 Rgb(Color32 c, float w = 1f) => new Vector4(c.r / 255f, c.g / 255f, c.b / 255f, w);

        public static Mesh Upload(MeshData data, string name, float boundsSize)
        {
            Mesh mesh = Gfx.ToMesh(data, null, name);
            // Generous bounds: the vertex shader moves and scales vertices beyond the authored shape.
            mesh.bounds = new Bounds(new Vector3(0f, boundsSize * 0.25f, 0f), Vector3.one * boundsSize);
            return mesh;
        }

        public static void Destroy(Object o)
        {
            if (o != null) Object.Destroy(o);
        }
    }

    /// <summary>
    /// Instanced draw list for the Crowd shader: matrices plus three per-instance vectors, flushed in
    /// batches of 1023 with no per-frame allocation.
    /// </summary>
    public sealed class CrowdBatch
    {
        public const int Max = 1023;

        readonly Mesh mesh;
        readonly Material material;
        readonly Matrix4x4[] matrices = new Matrix4x4[Max];
        readonly Vector4[] colA = new Vector4[Max], colB = new Vector4[Max], anim = new Vector4[Max];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        int count;

        /// <summary>Instances submitted since the last ResetStats.</summary>
        public int Drawn { get; private set; }

        public CrowdBatch(Mesh mesh, Material material) { this.mesh = mesh; this.material = material; }

        public void ResetStats() { Drawn = 0; }

        public void Add(in Matrix4x4 matrix, Vector4 clothes, Vector4 skin, Vector4 animation)
        {
            matrices[count] = matrix; colA[count] = clothes; colB[count] = skin; anim[count] = animation;
            if (++count == Max) Flush();
        }

        public void Flush()
        {
            if (count == 0) return;
            if (SystemInfo.supportsInstancing)
            {
                block.SetVectorArray(LivingGfx.ColorA, colA);
                block.SetVectorArray(LivingGfx.ColorB, colB);
                block.SetVectorArray(LivingGfx.Anim, anim);
                Graphics.DrawMeshInstanced(mesh, 0, material, matrices, count, block, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off);
            }
            else
            {
                // Vanishingly rare on supported devices, but never draw nothing.
                for (int i = 0; i < count; i++)
                {
                    block.Clear();
                    block.SetVector(LivingGfx.ColorA, colA[i]); block.SetVector(LivingGfx.ColorB, colB[i]); block.SetVector(LivingGfx.Anim, anim[i]);
                    Graphics.DrawMesh(mesh, matrices[i], material, 0, null, 0, block, false, false, false);
                }
            }
            Drawn += count;
            count = 0;
        }
    }

    /// <summary>Instanced draw list with a single per-instance colour (the Lit material's _Tint, Fx and Cloud's _Color).</summary>
    public sealed class TintBatch
    {
        public const int Max = 1023;

        readonly Mesh mesh;
        readonly Material material;
        readonly int property;
        readonly Matrix4x4[] matrices = new Matrix4x4[Max];
        readonly Vector4[] colours = new Vector4[Max];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        int count;

        public int Drawn { get; private set; }
        public Mesh Mesh => mesh;

        public TintBatch(Mesh mesh, Material material, int property) { this.mesh = mesh; this.material = material; this.property = property; }

        public void ResetStats() { Drawn = 0; }

        public void Add(in Matrix4x4 matrix, Vector4 colour)
        {
            matrices[count] = matrix; colours[count] = colour;
            if (++count == Max) Flush();
        }

        public void Flush()
        {
            if (count == 0) return;
            if (SystemInfo.supportsInstancing)
            {
                block.SetVectorArray(property, colours);
                Graphics.DrawMeshInstanced(mesh, 0, material, matrices, count, block, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off);
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    block.Clear();
                    block.SetVector(property, colours[i]);
                    Graphics.DrawMesh(mesh, matrices[i], material, 0, null, 0, block, false, false, false);
                }
            }
            Drawn += count;
            count = 0;
        }
    }
}
