using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Draws the planet itself — terrain chunks, sea, atmosphere, stars and sun — and owns the global
    /// lighting state every other shader reads. Also answers "what is under this screen point?".
    /// </summary>
    public sealed class PlanetView : MonoBehaviour
    {
        public ResortSim Sim { get; private set; }
        public PlanetTerrain Terrain => Sim.Terrain;
        public float Radius => Sim.Terrain.Radius;

        /// <summary>Unit vector from the planet centre to the camera, refreshed every frame.</summary>
        public Vector3 CameraDir { get; private set; } = Vector3.up;
        /// <summary>Cosine of the angle from CameraDir to the visible horizon (for points at sea level).</summary>
        public float HorizonCos { get; private set; }
        public Vector3 SunDir { get; private set; } = Vector3.right;
        /// <summary>Camera height above sea level.</summary>
        public float CameraAltitude { get; private set; } = 60f;
        public Camera Cam => cam;
        /// <summary>Wind direction and strength used by vegetation, flags and weather.</summary>
        public Vector4 Wind = new Vector4(0.7f, 0f, 0.7f, 1f);
        /// <summary>
        /// Weather mood around the camera, written each frame by WeatherFx: how overcast it is (0..1), the light of a
        /// lightning strike (0..1), and a haze colour whose alpha says how much it tints the air (dust, snow, drizzle).
        /// All zero leaves the planet's own palette exactly as it is.
        /// </summary>
        [System.NonSerialized] public float WeatherGloom, WeatherFlash;
        [System.NonSerialized] public Color WeatherHaze = Color.clear;

        readonly MeshData scratch = new MeshData();
        Mesh[] chunkMeshes;
        MeshRenderer[] chunkRenderers;
        Vector3[] chunkCentres;
        Mesh oceanMesh, atmoMesh, starMesh, sunMesh, skyMesh;
        MeshRenderer sunRenderer, starRenderer;
        Transform sunTransform, starTransform, skyTransform;
        float contactAlpha = -1f;
        /// <summary>Opacity of contact shadows this frame: 0 from high orbit, where they are not drawn at all.</summary>
        public float ContactShadowAlpha => Mathf.Max(0f, contactAlpha);
        Material starMaterial, sunMaterial;
        float oceanDirtyTimer = -1f;
        int oceanTerrainVersion;
        Color skyDay, skyNight, atmosphere, sunBase, ambientDayBase, ambientNightBase;
        float moodGloom = -1f, moodFlash = -1f, moodHaze = -1f;
        Camera cam;

        const float ChunkAngularRadius = 0.40f;

        public void Build(ResortSim sim, Camera camera)
        {
            Sim = sim; cam = camera;
            PlanetDef def = sim.Planet;
            GeoGrid grid = sim.Terrain.Grid;

            chunkMeshes = new Mesh[GeoGrid.ChunkCount];
            chunkRenderers = new MeshRenderer[GeoGrid.ChunkCount];
            chunkCentres = new Vector3[GeoGrid.ChunkCount];
            var terrainRoot = new GameObject("Terrain").transform;
            terrainRoot.SetParent(transform, false);
            for (int c = 0; c < GeoGrid.ChunkCount; c++)
            {
                TerrainMesher.BuildChunk(sim.Terrain, c, scratch);
                chunkMeshes[c] = Gfx.ToMesh(scratch, null, "Chunk " + c, true);
                GameObject go = Gfx.NewObject("Chunk " + c, terrainRoot, chunkMeshes[c], Gfx.Terrain);
                chunkRenderers[c] = go.GetComponent<MeshRenderer>();
                chunkCentres[c] = TerrainMesher.ChunkCentre(grid, c);
                sim.Terrain.DirtyChunks[c] = false;
            }
            sim.Terrain.AnyDirty = false;

            TerrainMesher.BuildOcean(sim.Terrain, scratch);
            oceanMesh = Gfx.ToMesh(scratch, null, "Ocean", true);
            oceanMesh.bounds = new Bounds(Vector3.zero, Vector3.one * (Radius * 2.2f));
            Gfx.NewObject("Ocean", transform, oceanMesh, Gfx.Ocean);
            oceanTerrainVersion = sim.Terrain.Version;

            // Atmosphere shell: reuse a coarse geodesic sphere.
            GeoGrid shell = GeoGrid.Get(4);
            scratch.Clear();
            for (int i = 0; i < shell.VertexCount; i++) scratch.Add(shell.Verts[i] * (Radius * 1.075f), shell.Verts[i], new Color32(255, 255, 255, 255), Vector2.zero);
            scratch.T.AddRange(shell.Tris);
            atmoMesh = Gfx.ToMesh(scratch, null, "Atmosphere");
            Gfx.NewObject("Atmosphere", transform, atmoMesh, Gfx.AtmosphereMat);

            BuildSky(def);

            skyDay = Gfx.ToColor(def.skyDay, new Color(0.43f, 0.76f, 0.96f));
            skyNight = Gfx.ToColor(def.skyNight, new Color(0.04f, 0.06f, 0.19f));
            atmosphere = Gfx.ToColor(def.atmosphere, new Color(0.56f, 0.83f, 1f));
            sunBase = Gfx.ToColor(def.sun, new Color(1f, 0.95f, 0.8f)) * 1.02f;
            ambientDayBase = Color.Lerp(skyDay, Color.white, 0.55f) * 0.46f;
            ambientNightBase = Color.Lerp(skyNight, new Color(0.35f, 0.42f, 0.75f), 0.55f) * 0.62f;
            moodGloom = moodFlash = moodHaze = -1f;
            ApplyLight(0f, 0f, Color.clear);
            Shader.SetGlobalColor(Gfx.WaterShallow, Gfx.ToColor(def.water, new Color(0.25f, 0.76f, 0.88f)));
            Shader.SetGlobalColor(Gfx.WaterDeep, Gfx.ToColor(def.waterDeep, new Color(0.12f, 0.44f, 0.71f)));
            Shader.SetGlobalColor(Gfx.Foam, Gfx.ToColor(def.foam, Color.white));
            Shader.SetGlobalFloat(Gfx.Radius, Radius);
            UpdateGlobals();
        }

        void BuildSky(PlanetDef def)
        {
            // Gradient dome around the camera (Sky.shader). Its size does not matter, as the shader pins it to the
            // far plane; it only needs to sit well outside the near plane and follow the camera.
            GeoGrid dome = GeoGrid.Get(3);
            scratch.Clear();
            for (int i = 0; i < dome.VertexCount; i++) scratch.Add(dome.Verts[i] * 100f, -dome.Verts[i], new Color32(255, 255, 255, 255), Vector2.zero);
            scratch.T.AddRange(dome.Tris);
            skyMesh = Gfx.ToMesh(scratch, null, "Sky");
            skyMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200f);
            skyTransform = Gfx.NewObject("Sky", transform, skyMesh, Gfx.SkyMat).transform;

            // Stars: tiny camera-facing-ish quads on a huge sphere, one mesh, additive.
            var rng = new Rng((uint)def.seed + 99u);
            var m = new MeshData();
            const float dist = 480f;
            for (int i = 0; i < 700; i++)
            {
                Vector3 d = new Vector3(rng.Range(-1f, 1f), rng.Range(-1f, 1f), rng.Range(-1f, 1f));
                if (d.sqrMagnitude < 0.05f || d.sqrMagnitude > 1f) { i--; continue; }
                d.Normalize();
                SphereMath.Basis(d, out Vector3 e, out Vector3 n);
                float s = rng.Range(0.5f, 1.6f) * (rng.Chance(0.06f) ? 2.2f : 1f);
                byte b = (byte)rng.Range(130, 255);
                var col = new Color32(b, b, (byte)Mathf.Min(255, b + rng.Range(0, 40)), 255);
                Vector3 c = d * dist;
                int o = m.Add(c - e * s - n * s, -d, col, new Vector2(0, 0));
                m.Add(c - e * s + n * s, -d, col, new Vector2(0, 1));
                m.Add(c + e * s + n * s, -d, col, new Vector2(1, 1));
                m.Add(c + e * s - n * s, -d, col, new Vector2(1, 0));
                m.Quad(o, o + 1, o + 2, o + 3);
            }
            starMesh = Gfx.ToMesh(m, null, "Stars");
            starMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
            starMaterial = Gfx.NewFx(Gfx.GlowTex, true);
            // After the sky dome (Geometry+499), which would otherwise paint over them; depth-tested, so the planet
            // still hides the stars behind it.
            starMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry + 500;
            GameObject stars = Gfx.NewObject("Stars", transform, starMesh, starMaterial);
            starRenderer = stars.GetComponent<MeshRenderer>();
            starTransform = stars.transform;

            sunMaterial = Gfx.NewFx(Gfx.GlowTex, true);
            sunMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry + 501;
            sunMaterial.SetColor(Gfx.ColorId, Gfx.ToColor(def.sun, new Color(1f, 0.95f, 0.8f)));
            sunMesh = Gfx.Quad(1f);
            GameObject sun = Gfx.NewObject("Sun", transform, sunMesh, sunMaterial);
            sunRenderer = sun.GetComponent<MeshRenderer>();
            sunTransform = sun.transform;
            sunTransform.localScale = Vector3.one * 150f;
        }

        void LateUpdate()
        {
            if (Sim == null) return;
            UpdateGlobals();
            RebuildDirtyChunks(4);
            UpdateOcean();
            Cull();
        }

        void UpdateGlobals()
        {
            SunDir = Sim.Clock.SunDir;
            Shader.SetGlobalVector(Gfx.SunDir, SunDir);
            Shader.SetGlobalFloat(Gfx.TimeId, Time.time);
            Shader.SetGlobalVector(Gfx.Wind, Wind);
            Shader.SetGlobalFloat(Gfx.Rain, Sim.Weather.Intensity);

            if (cam == null) return;
            Vector3 cp = cam.transform.position;
            float d = cp.magnitude;
            CameraDir = d > 1e-3f ? cp / d : Vector3.up;
            HorizonCos = Mathf.Clamp(Radius / Mathf.Max(d, Radius + 0.1f), -1f, 1f);

            // Sky: black space from orbit, the planet's sky colour when down among the palm trees.
            float altitude = d - Radius;
            CameraAltitude = altitude;
            float low = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(10f, 60f, altitude));
            float day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.2f, 0.25f, Vector3.Dot(CameraDir, SunDir)));
            Color sky = Color.Lerp(skyNight * 0.35f, Color.Lerp(skyNight, skyDay, day), low * 0.9f);
            float gloom = Mathf.Clamp01(WeatherGloom), flash = Mathf.Clamp01(WeatherFlash), hazeAmt = Mathf.Clamp01(WeatherHaze.a);
            if (gloom > 0f || flash > 0f || hazeAmt > 0f)
            {
                // Under a storm the backdrop greys over; dust and snow tint it; a strike lights it up for a moment.
                sky = Color.Lerp(sky, Grey(sky) * 0.8f, 0.6f * gloom * low);
                sky = Color.Lerp(sky, WeatherHaze * Mathf.Lerp(0.25f, 0.9f, day), 0.55f * hazeAmt * low);
                sky += new Color(0.55f, 0.6f, 0.75f) * (flash * low * 0.5f);
                sky.a = 1f;
            }
            ApplyLight(gloom, flash, WeatherHaze);
            cam.backgroundColor = sky;
            Shader.SetGlobalColor(Gfx.Sky, new Color(sky.r, sky.g, sky.b, low));
            if (skyTransform != null) skyTransform.position = cp;
            // Contact shadows ground buildings up close; from high orbit they would only read as smudges.
            float contact = 0.5f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(60f, 140f, altitude)));
            if (Mathf.Abs(contact - contactAlpha) > 0.004f)
            {
                contactAlpha = contact;
                var shade = new Color(0.05f, 0.07f, 0.16f, contact);
                Gfx.ContactShadow(false).SetColor(Gfx.ColorId, shade);
                Gfx.ContactShadow(true).SetColor(Gfx.ColorId, shade);
            }
            float haze = Mathf.Lerp(0.55f, 0.95f, low);
            Color air = Color.Lerp(atmosphere, WeatherHaze, 0.6f * hazeAmt);
            Shader.SetGlobalColor(Gfx.Atmosphere, new Color(air.r, air.g, air.b, Mathf.Min(1f, haze + 0.35f * hazeAmt * low)));
            float starFade = 1f - low * day;
            starMaterial.SetColor(Gfx.ColorId, new Color(1f, 1f, 1f, starFade));
            starTransform.position = cp;
            sunTransform.position = cp + SunDir * 430f;
            sunTransform.rotation = Quaternion.LookRotation(SunDir, cam.transform.up);
        }

        void RebuildDirtyChunks(int budget)
        {
            PlanetTerrain t = Sim.Terrain;
            if (!t.AnyDirty) return;
            bool remaining = false;
            // Visible chunks first so edits under the finger appear instantly.
            for (int pass = 0; pass < 2; pass++)
                for (int c = 0; c < GeoGrid.ChunkCount; c++)
                {
                    if (!t.DirtyChunks[c]) continue;
                    bool visible = chunkRenderers[c].enabled;
                    if ((pass == 0) != visible) continue;
                    if (budget <= 0) { remaining = true; continue; }
                    TerrainMesher.BuildChunk(t, c, scratch);
                    Gfx.ToMesh(scratch, chunkMeshes[c]);
                    t.DirtyChunks[c] = false;
                    budget--;
                }
            t.AnyDirty = remaining;
        }

        void UpdateOcean()
        {
            PlanetTerrain t = Sim.Terrain;
            if (t.Version != oceanTerrainVersion) { oceanTerrainVersion = t.Version; oceanDirtyTimer = 0.6f; }
            if (oceanDirtyTimer < 0f) return;
            oceanDirtyTimer -= Time.unscaledDeltaTime;
            if (oceanDirtyTimer >= 0f) return;
            // Shorelines moved: rebuild once the player pauses, so sculpting stays smooth.
            TerrainMesher.BuildOcean(t, scratch);
            Gfx.ToMesh(scratch, oceanMesh);
            oceanMesh.bounds = new Bounds(Vector3.zero, Vector3.one * (Radius * 2.2f));
        }

        void Cull()
        {
            float limit = Mathf.Cos(Mathf.Min(Mathf.PI, Mathf.Acos(HorizonCos) + ChunkAngularRadius + 0.12f));
            for (int c = 0; c < chunkRenderers.Length; c++)
            {
                bool v = Vector3.Dot(chunkCentres[c], CameraDir) >= limit;
                if (chunkRenderers[c].enabled != v) chunkRenderers[c].enabled = v;
            }
        }

        /// <summary>True when a surface point could be on screen (it is on the camera's side of the horizon).</summary>
        /// <summary>Sun and ambient light for the weather mood; only touched when the mood has moved.</summary>
        void ApplyLight(float gloom, float flash, Color haze)
        {
            float amt = Mathf.Clamp01(haze.a);
            if (Mathf.Abs(gloom - moodGloom) < 0.002f && Mathf.Abs(flash - moodFlash) < 0.002f && Mathf.Abs(amt - moodHaze) < 0.002f) return;
            moodGloom = gloom; moodFlash = flash; moodHaze = amt;
            var tint = new Color(haze.r, haze.g, haze.b, 1f);
            Color sun = sunBase * (1f - 0.5f * gloom);
            sun = Color.Lerp(sun, sun * tint, 0.4f * amt);
            Color day = Color.Lerp(ambientDayBase, Grey(ambientDayBase) * 0.9f, 0.5f * gloom);
            day = Color.Lerp(day, tint * 0.5f, 0.25f * amt);
            var bolt = new Color(0.6f, 0.65f, 0.85f);
            Shader.SetGlobalColor(Gfx.SunColor, sun + new Color(0.9f, 0.95f, 1f) * (0.8f * flash));
            Shader.SetGlobalColor(Gfx.AmbientDay, day + bolt * (0.7f * flash));
            Shader.SetGlobalColor(Gfx.AmbientNight, ambientNightBase + bolt * (0.9f * flash));
        }

        static Color Grey(Color c)
        {
            float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            return new Color(l, l, l, c.a);
        }

        public bool IsVisible(Vector3 dir, float marginRadians = 0.06f)
        {
            float limit = Mathf.Cos(Mathf.Min(Mathf.PI, Mathf.Acos(HorizonCos) + marginRadians));
            return Vector3.Dot(dir, CameraDir) >= limit;
        }

        /// <summary>Cosine threshold for "on the visible hemisphere", widened by a margin. Compare with dot(dir, CameraDir).</summary>
        public float VisibleCos(float marginRadians = 0.06f) => Mathf.Cos(Mathf.Min(Mathf.PI, Mathf.Acos(HorizonCos) + marginRadians));

        public Vector3 SurfacePoint(Vector3 dir, float lift = 0f) => dir * (Radius + Mathf.Max(0f, Terrain.SampleHeight(dir)) + lift);

        /// <summary>
        /// Finds the point of the planet under a screen position. Terrain relief is handled by refining a
        /// sphere intersection a few times, which is exact enough for touch and far cheaper than colliders.
        /// </summary>
        public bool ScreenToSurface(Vector2 screen, out Vector3 dir)
        {
            dir = Vector3.up;
            if (cam == null) return false;
            return RayToSurface(ScreenRay(screen), out dir);
        }

        /// <summary>Ray through a screen position. Works in viewport space so it stays correct when the world is rendered at reduced resolution.</summary>
        public Ray ScreenRay(Vector2 screen) => cam.ViewportPointToRay(new Vector3(screen.x / Screen.width, screen.y / Screen.height, 0f));

        /// <summary>World position to screen pixels (z = distance in front of the camera; negative when behind).</summary>
        public Vector3 WorldToScreen(Vector3 world)
        {
            Vector3 v = cam.WorldToViewportPoint(world);
            return new Vector3(v.x * Screen.width, v.y * Screen.height, v.z);
        }

        public bool RayToSurface(Ray ray, out Vector3 dir)
        {
            dir = Vector3.up;
            float r = Radius;
            bool hit = false;
            int hint = -1;
            for (int i = 0; i < 5; i++)
            {
                if (!RaySphere(ray, r, out Vector3 p)) break;
                hit = true;
                dir = p.normalized;
                hint = Terrain.Grid.Nearest(dir, hint);
                float h = Mathf.Max(0f, Terrain.SampleHeight(dir, hint));
                float nr = Radius + h;
                if (Mathf.Abs(nr - r) < 0.01f) break;
                r = nr;
            }
            return hit;
        }

        static bool RaySphere(Ray ray, float radius, out Vector3 point)
        {
            point = Vector3.zero;
            Vector3 o = ray.origin, d = ray.direction;
            float b = Vector3.Dot(o, d);
            float c = Vector3.Dot(o, o) - radius * radius;
            float disc = b * b - c;
            if (disc < 0f) return false;
            float t = -b - Mathf.Sqrt(disc);
            if (t < 0f) return false;
            point = o + d * t;
            return true;
        }

        void OnDestroy()
        {
            if (chunkMeshes != null) foreach (Mesh m in chunkMeshes) if (m != null) Destroy(m);
            if (oceanMesh != null) Destroy(oceanMesh);
            if (atmoMesh != null) Destroy(atmoMesh);
            if (starMesh != null) Destroy(starMesh);
            if (sunMesh != null) Destroy(sunMesh);
            if (skyMesh != null) Destroy(skyMesh);
            if (starMaterial != null) Destroy(starMaterial);
            if (sunMaterial != null) Destroy(sunMaterial);
        }
    }
}
