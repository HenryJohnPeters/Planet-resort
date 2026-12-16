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
        public static readonly int Sky = Shader.PropertyToID("_PR_Sky");
        public static readonly int ColorId = Shader.PropertyToID("_Color");
        public static readonly int TintId = Shader.PropertyToID("_Tint");
        public static readonly int MainTex = Shader.PropertyToID("_MainTex");

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Texture2D softDot, ring, glow, softBox;
        static Mesh groundQuad;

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
        public static Material SkyMat => Get("PR Sky", "PlanetResort/Sky", false);

        /// <summary>Alpha-blended unlit material with a soft round dot texture (particles, markers).</summary>
        public static Material FxSoft => Get("PR Fx Soft", "PlanetResort/Fx", true, m => { m.SetTexture(MainTex, SoftDot); SetBlend(m, false, true); });
        /// <summary>Additive glow material (night lights, sun, sparkles).</summary>
        public static Material FxGlow => Get("PR Fx Glow", "PlanetResort/Fx", true, m => { m.SetTexture(MainTex, GlowTex); SetBlend(m, true, true); });
        /// <summary>Flat unlit lines and rings that draw over the terrain (guides, footprints, selection).</summary>
        public static Material FxOverlay => Get("PR Fx Overlay", "PlanetResort/Fx", false, m => { SetBlend(m, false, false); m.renderQueue = (int)RenderQueue.Transparent + 30; });
        public static Material FxFlat => Get("PR Fx Flat", "PlanetResort/Fx", true, m => SetBlend(m, false, true));

        /// <summary>
        /// Soft contact shadow under placed things (there are no real-time shadows). Drawn after the sea and paths
        /// (Path.shader is Transparent-15) so it darkens both, and before guests' and buildings' transparent
        /// effects. Instanced, so every shadow on screen costs one or two draw calls in total.
        /// </summary>
        public static Material ContactShadow(bool round) => Get(round ? "PR Contact Shadow Round" : "PR Contact Shadow", "PlanetResort/Fx", true, m =>
        {
            m.SetTexture(MainTex, round ? SoftDot : SoftBox);
            SetBlend(m, false, true);
            m.SetColor(ColorId, new Color(0.05f, 0.07f, 0.16f, 0.5f));
            m.renderQueue = (int)RenderQueue.Transparent - 14;
        });

        /// <summary>Unit quad lying in the XZ plane, facing +Y (a model's local up).</summary>
        public static Mesh GroundQuad
        {
            get
            {
                if (groundQuad != null) return groundQuad;
                groundQuad = new Mesh { name = "PR Ground Quad", hideFlags = HideFlags.DontSave };
                groundQuad.SetVertices(new List<Vector3> { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) });
                groundQuad.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
                groundQuad.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
                var white = new Color32(255, 255, 255, 255);
                groundQuad.SetColors(new List<Color32> { white, white, white, white });
                groundQuad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
                groundQuad.bounds = new Bounds(Vector3.zero, new Vector3(1f, 0.1f, 1f));
                return groundQuad;
            }
        }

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

        /// <summary>Soft rounded square: solid in the middle, fading out over the outer part (rectangular shadows).</summary>
        public static Texture2D SoftBox
        {
            get
            {
                if (softBox != null) return softBox;
                const int size = 64;
                softBox = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var px = new Color32[size * size];
                float c = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        // Distance to a rounded box covering the inner 55%, normalised so the edge of the texture is 1.
                        float qx = Mathf.Max(0f, Mathf.Abs(x - c) / c - 0.45f), qy = Mathf.Max(0f, Mathf.Abs(y - c) / c - 0.45f);
                        float d = Mathf.Sqrt(qx * qx + qy * qy) / 0.55f;
                        float a = Mathf.SmoothStep(1f, 0f, d);
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                    }
                softBox.SetPixels32(px);
                softBox.Apply(true, true);
                return softBox;
            }
        }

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
