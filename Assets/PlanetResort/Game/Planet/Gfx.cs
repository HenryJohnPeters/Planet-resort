using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Shared rendering helpers: mesh upload, the handful of materials the game uses, procedural textures.</summary>
    public static class Gfx
    {
        public static readonly int SunDir = Shader.PropertyToID("_PR_SunDir");
        public static readonly int SunColor = Shader.PropertyToID("_PR_SunColor");
        public static readonly int AmbientDay = Shader.PropertyToID("_PR_AmbientDay");
        public static readonly int AmbientNight = Shader.PropertyToID("_PR_AmbientNight");
        public static readonly int Atmosphere = Shader.PropertyToID("_PR_Atmosphere");
        public static readonly int WaterShallow = Shader.PropertyToID("_PR_WaterShallow");
        public static readonly int WaterDeep = Shader.PropertyToID("_PR_WaterDeep");
        public static readonly int Foam = Shader.PropertyToID("_PR_Foam");
        public static readonly int Wind = Shader.PropertyToID("_PR_Wind");
        public static readonly int TimeId = Shader.PropertyToID("_PR_Time");
        public static readonly int Radius = Shader.PropertyToID("_PR_Radius");
        public static readonly int Rain = Shader.PropertyToID("_PR_Rain");
        public static readonly int ColorId = Shader.PropertyToID("_Color");
        public static readonly int TintId = Shader.PropertyToID("_Tint");
        public static readonly int MainTex = Shader.PropertyToID("_MainTex");

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Texture2D softDot, ring, glow;

        public static Shader FindShader(string name)
        {
            Shader s = Shader.Find(name);
            if (s == null)
            {
                // Shaders live in Resources so they are always included in player builds.
                s = Resources.Load<Shader>("Shaders/" + name.Substring(name.LastIndexOf('/') + 1));
            }
            if (s == null) { Debug.LogError("Missing shader " + name); s = Shader.Find("Sprites/Default"); }
            return s;
        }

        static Material Get(string key, string shader, bool instancing, System.Action<Material> setup = null)
        {
            if (materials.TryGetValue(key, out Material m) && m != null) return m;
            m = new Material(FindShader(shader)) { name = key, enableInstancing = instancing, hideFlags = HideFlags.DontSave };
            setup?.Invoke(m);
            materials[key] = m;
            return m;
        }

        public static Material Terrain => Get("PR Terrain", "PlanetResort/Terrain", false);
        public static Material Lit => Get("PR Lit", "PlanetResort/Lit", true, m => m.SetColor(TintId, Color.white));
        public static Material Path => Get("PR Path", "PlanetResort/Path", false);
        public static Material Ocean => Get("PR Ocean", "PlanetResort/Ocean", false);
        public static Material AtmosphereMat => Get("PR Atmosphere", "PlanetResort/Atmosphere", false);
        public static Material GhostMat => Get("PR Ghost", "PlanetResort/Ghost", false);

        /// <summary>Alpha-blended unlit material with a soft round dot texture (particles, markers).</summary>
        public static Material FxSoft => Get("PR Fx Soft", "PlanetResort/Fx", true, m => { m.SetTexture(MainTex, SoftDot); SetBlend(m, false, true); });
        /// <summary>Additive glow material (night lights, sun, sparkles).</summary>
        public static Material FxGlow => Get("PR Fx Glow", "PlanetResort/Fx", true, m => { m.SetTexture(MainTex, GlowTex); SetBlend(m, true, true); });
        /// <summary>Flat unlit lines and rings that draw over the terrain (guides, footprints, selection).</summary>
        public static Material FxOverlay => Get("PR Fx Overlay", "PlanetResort/Fx", false, m => { SetBlend(m, false, false); m.renderQueue = (int)RenderQueue.Transparent + 30; });
        public static Material FxFlat => Get("PR Fx Flat", "PlanetResort/Fx", true, m => SetBlend(m, false, true));

        public static void SetBlend(Material m, bool additive, bool depthTest)
        {
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZTest", (float)(depthTest ? CompareFunction.LessEqual : CompareFunction.Always));
        }

        public static Material NewFx(Texture tex, bool additive, bool depthTest = true)
        {
            var m = new Material(FindShader("PlanetResort/Fx")) { enableInstancing = true, hideFlags = HideFlags.DontSave };
            if (tex != null) m.SetTexture(MainTex, tex);
            SetBlend(m, additive, depthTest);
            return m;
        }

        public static Texture2D SoftDot => softDot != null ? softDot : (softDot = Radial(64, (d) => Mathf.SmoothStep(1f, 0f, d)));
        public static Texture2D GlowTex => glow != null ? glow : (glow = Radial(64, (d) => { float f = Mathf.Clamp01(1f - d); return f * f * f; }));
        public static Texture2D RingTex => ring != null ? ring : (ring = Radial(128, (d) => Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(d - 0.86f) / 0.1f)));

        public static Texture2D Radial(int size, System.Func<float, float> alpha)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(d)) * 255f));
                }
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        /// <summary>Uploads Core mesh buffers into a Unity mesh, reusing the mesh object when given.</summary>
        public static Mesh ToMesh(MeshData d, Mesh mesh = null, string name = null, bool dynamic = false)
        {
            if (mesh == null) { mesh = new Mesh { hideFlags = HideFlags.DontSave }; if (dynamic) mesh.MarkDynamic(); }
            else mesh.Clear();
            if (name != null) mesh.name = name;
            mesh.indexFormat = d.VertexCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(d.V);
            mesh.SetNormals(d.N);
            mesh.SetColors(d.C);
            mesh.SetUVs(0, d.UV);
            mesh.SetTriangles(d.T, 0, true);
            return mesh;
        }

        public static Mesh Quad(float size = 1f)
        {
            float h = size * 0.5f;
            var m = new Mesh { name = "PR Quad", hideFlags = HideFlags.DontSave };
            m.SetVertices(new List<Vector3> { new Vector3(-h, -h, 0), new Vector3(-h, h, 0), new Vector3(h, h, 0), new Vector3(h, -h, 0) });
            m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
            m.SetColors(new List<Color32> { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * size);
            return m;
        }

        /// <summary>World pose for something standing on the planet: +Y along the surface normal, +Z along its heading.</summary>
        public static Quaternion SurfaceRotation(Vector3 up, float yaw)
        {
            Vector3 f = SphereMath.Forward(up, yaw);
            return Quaternion.LookRotation(f, up);
        }

        public static Quaternion SurfaceRotation(Vector3 up, Vector3 forward)
        {
            Vector3 f = forward - up * Vector3.Dot(forward, up);
            if (f.sqrMagnitude < 1e-8f) SphereMath.Basis(up, out _, out f);
            return Quaternion.LookRotation(f.normalized, up);
        }

        public static Color ToColor(string hex, Color fallback)
        {
            Color32 f = fallback;
            return Palette.Hex(hex, f);
        }

        public static GameObject NewObject(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return go;
        }
    }
}
