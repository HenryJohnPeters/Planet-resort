using UnityEngine;
using UnityEngine.Rendering;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Sky life: drifting cloud puffs, the storm cell that follows the simulation's weather, rain around
    /// the camera when it is under that storm, and meteor showers on the night side.
    /// Clouds fade out as the camera comes down (and sooner while building) so they never hide the ground
    /// the player is working on; far-off clouds stay, so the horizon is still alive from street level.
    /// </summary>
    public sealed class WeatherFx
    {
        const int CloudCount = 64, StormCount = 16, Variants = 3, MaxMeteors = 20;

        struct Cloud
        {
            public Vector3 axis, start;
            public float speed, altitude, size, yaw, rank;
            public int variant;
        }

        struct StormPuff
        {
            public float angle, reach, altitude, size, yaw;
            public int variant;
        }

        struct Meteor
        {
            public Vector3 start, velocity;
            public float age, life, size;
        }

        /// <summary>Master cloud opacity (1 = normal). Cinematic modes may lower it.</summary>
        public float CloudOpacity = 1f;
        public int CloudsDrawn { get; private set; }
        public bool RainVisible { get; private set; }

        readonly Cloud[] clouds = new Cloud[CloudCount];
        readonly StormPuff[] storm = new StormPuff[StormCount];
        readonly Meteor[] meteors = new Meteor[MaxMeteors];
        int meteorCount;
        float meteorTimer;
        Rng rng;

        ResortSim sim;
        Mesh[] meshes;
        TintBatch[] batches;
        Material cloudMaterial, rainMaterial;
        Vector4 cloudTint = new Vector4(1f, 1f, 1f, 1f);
        float buildBlend;

        ParticleSystem rain;
        Transform rainTransform;
        float particleScale = 1f;

        public void Init(LivingFrame f, Transform parent)
        {
            sim = f.Sim;
            int seed = sim.Planet.seed * 13 + 1;
            rng = new Rng((uint)sim.Planet.seed * 40503u + 9u);
            Color tint = Gfx.ToColor(sim.Planet.cloud, Color.white);
            cloudTint = new Vector4(tint.r, tint.g, tint.b, 1f);

            cloudMaterial = new Material(Gfx.FindShader("PlanetResort/Cloud")) { name = "PR Cloud", enableInstancing = true, hideFlags = HideFlags.DontSave };
            meshes = new Mesh[Variants];
            batches = new TintBatch[Variants];
            for (int v = 0; v < Variants; v++)
            {
                meshes[v] = Gfx.ToMesh(LivingMeshes.Cloud(v), null, "Cloud " + v);
                meshes[v].bounds = new Bounds(new Vector3(0f, 0.4f, 0f), new Vector3(3.2f, 2f, 2.4f));
                batches[v] = new TintBatch(meshes[v], cloudMaterial, Gfx.ColorId);
            }

            for (int i = 0; i < CloudCount; i++)
            {
                Cloud c;
                c.axis = LivingMath.HashDir(seed, i * 8 + 1);
                // Start anywhere on the great circle around the axis.
                Vector3 p = LivingMath.Perpendicular(c.axis);
                c.start = LivingMath.Orbit(p, c.axis, LivingMath.Hash01(seed, i * 8 + 2) * LivingMath.TwoPi).normalized;
                c.speed = LivingMath.HashRange(seed, i * 8 + 3, 0.002f, 0.006f);
                c.altitude = LivingMath.HashRange(seed, i * 8 + 4, 6f, 9f);
                c.size = LivingMath.HashRange(seed, i * 8 + 5, 1.6f, 3.4f);
                c.yaw = LivingMath.Hash01(seed, i * 8 + 6) * LivingMath.TwoPi;
                c.rank = (i + 0.5f) / CloudCount;
                c.variant = i % Variants;
                clouds[i] = c;
            }
            for (int i = 0; i < StormCount; i++)
            {
                StormPuff s;
                s.angle = i * 2.39996f; // golden angle: an even, unpatterned spread
                s.reach = Mathf.Sqrt((i + 0.5f) / StormCount);
                s.altitude = LivingMath.HashRange(seed, 900 + i * 4, 6.2f, 8.2f);
                s.size = LivingMath.HashRange(seed, 901 + i * 4, 3f, 4.8f);
                s.yaw = LivingMath.Hash01(seed, 902 + i * 4) * LivingMath.TwoPi;
                s.variant = i % Variants;
                storm[i] = s;
            }

            BuildRain(parent);
        }

        public void Dispose()
        {
            if (meshes != null) foreach (Mesh m in meshes) LivingGfx.Destroy(m);
            LivingGfx.Destroy(cloudMaterial);
            LivingGfx.Destroy(rainMaterial);
            if (rainTransform != null) Object.Destroy(rainTransform.gameObject);
            meshes = null;
        }

        /// <summary>0..1 from the quality profile; scales rain density.</summary>
        public void SetParticleScale(float scale) { particleScale = Mathf.Clamp01(scale); }

        public void Tick(LivingFrame f, bool building)
        {
            DrawClouds(f, building);
            UpdateRain(f);
            UpdateMeteors(f);
        }

        // ------------------------------------------------------------------ clouds

        void DrawClouds(LivingFrame f, bool building)
        {
            for (int v = 0; v < Variants; v++) batches[v].ResetStats();
            Shader.SetGlobalFloat(LivingGfx.CloudFade, Mathf.Clamp01(CloudOpacity));

            Weather w = sim.Weather;
            float R = f.Radius;
            // Camera low: every cloud near it melts away. While building the threshold is higher still.
            buildBlend = Mathf.MoveTowards(buildBlend, building ? 1f : 0f, f.Dt * 1.5f);
            float lowStart = Mathf.Lerp(14f, 30f, buildBlend), lowEnd = Mathf.Lerp(26f, 52f, buildBlend);
            float lowFade = LivingMath.Smooth01((f.Altitude - lowStart) / (lowEnd - lowStart));
            float cover = Mathf.Clamp01(w.Cloudiness) * 1.7f;
            float t = f.LifeTime;

            for (int i = 0; i < CloudCount; i++)
            {
                Cloud c = clouds[i];
                float present = Mathf.Clamp01((cover - c.rank) * 5f);
                if (present <= 0.01f) continue;
                Vector3 dir = LivingMath.Orbit(c.start, c.axis, t * c.speed).normalized;
                if (!f.VisibleAt(dir, c.altitude + 2f, 0.1f)) continue;
                Vector3 pos = dir * (R + c.altitude);
                if (!f.InFrustum(pos, c.size * 1.8f)) continue;
                float alpha = present * Mathf.Max(lowFade, LivingMath.Smooth01((Vector3.Distance(pos, f.CamPos) - 18f) / 14f));
                if (alpha <= 0.01f) continue;
                // Clouds caught in the storm darken with it.
                float gloom = w.Intensity > 0f ? w.RainAt(dir) : 0f;
                float shade = 1f - 0.4f * gloom;
                Vector4 col = new Vector4(cloudTint.x * shade, cloudTint.y * shade, cloudTint.z * (shade + 0.04f * gloom), alpha);
                batches[c.variant].Add(LivingGfx.Standing(pos, dir, SphereMath.Forward(dir, c.yaw), c.size), col);
            }

            if (w.Intensity > 0.01f)
            {
                SphereMath.Basis(w.Centre, out Vector3 east, out Vector3 north);
                float reach = Mathf.Tan(Mathf.Min(1.2f, w.Size * 0.8f));
                for (int i = 0; i < StormCount; i++)
                {
                    StormPuff s = storm[i];
                    float a = s.angle + t * 0.01f;
                    Vector3 dir = (w.Centre + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * (reach * s.reach)).normalized;
                    if (!f.VisibleAt(dir, s.altitude + 2f, 0.12f)) continue;
                    Vector3 pos = dir * (R + s.altitude);
                    if (!f.InFrustum(pos, s.size * 1.8f)) continue;
                    float alpha = w.Intensity * Mathf.Max(lowFade, LivingMath.Smooth01((Vector3.Distance(pos, f.CamPos) - 18f) / 14f));
                    if (alpha <= 0.01f) continue;
                    batches[s.variant].Add(LivingGfx.Standing(pos, dir, SphereMath.Forward(dir, s.yaw), s.size), new Vector4(0.56f, 0.58f, 0.66f, alpha));
                }
            }

            int drawn = 0;
            for (int v = 0; v < Variants; v++) { batches[v].Flush(); drawn += batches[v].Drawn; }
            CloudsDrawn = drawn;
        }

        // ------------------------------------------------------------------ rain

        void BuildRain(Transform parent)
        {
            var go = new GameObject("Rain");
            rainTransform = go.transform;
            rainTransform.SetParent(parent, false);
            rain = go.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = rain.main;
            main.loop = true; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 900;
            main.startLifetime = 0.7f; main.startSpeed = 11f; main.startSize = 0.05f;
            main.startColor = new Color(0.82f, 0.9f, 1f, 0.5f);
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule em = rain.emission;
            em.enabled = true; em.rateOverTime = 0f;

            // A thin box above the scene; drops leave it along the emitter's forward axis, which is kept
            // pointing at the planet centre (with a slight slant for wind).
            ParticleSystem.ShapeModule sh = rain.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(10f, 10f, 0.2f);

            var r = go.GetComponent<ParticleSystemRenderer>();
            rainMaterial = Gfx.NewFx(Gfx.SoftDot, false, true);
            rainMaterial.name = "PR Rain";
            r.sharedMaterial = rainMaterial;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 6f; r.velocityScale = 0f; r.cameraVelocityScale = 0f;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void UpdateRain(LivingFrame f)
        {
            if (rain == null) return;
            float strength = sim.Weather.RainAt(f.Focus);
            bool active = strength > 0.05f && f.Altitude < 48f;
            RainVisible = active;
            ParticleSystem.EmissionModule em = rain.emission;
            if (!active)
            {
                em.rateOverTime = 0f;
                if (rain.isPlaying && rain.particleCount == 0) rain.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                return;
            }

            float R = f.Radius;
            Vector3 up = f.Focus;
            float ground = Mathf.Max(0f, f.Terrain.SampleHeight(up));
            // The curtain is as wide as the view and starts a little above it.
            float height = Mathf.Clamp(f.Altitude * 0.55f, 3.5f, 11f);
            float width = Mathf.Clamp(f.Altitude * 1.3f, 7f, 34f);
            float speed = 9f + height * 0.8f;
            Vector3 wind = f.Planet.Wind;
            Vector3 slant = wind - up * Vector3.Dot(wind, up);
            Vector3 fall = (-up + slant.normalized * (slant.sqrMagnitude > 1e-6f ? 0.14f : 0f)).normalized;
            SphereMath.Basis(up, out Vector3 east, out _);
            Vector3 across = (east - fall * Vector3.Dot(east, fall)).normalized;
            rainTransform.SetPositionAndRotation(up * (R + ground + height) - fall * 0.5f, Quaternion.LookRotation(fall, across));

            ParticleSystem.ShapeModule sh = rain.shape;
            sh.scale = new Vector3(width, width, 0.2f);
            ParticleSystem.MainModule main = rain.main;
            main.startSpeed = speed;
            main.startLifetime = (height + 0.6f) / speed;
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f + f.Altitude * 0.0016f, 0.03f + f.Altitude * 0.0024f);
            float density = 420f * strength * particleScale * (f.ReduceMotion ? 0.45f : 1f) * Mathf.Clamp(width / 12f, 0.7f, 1.8f);
            em.rateOverTime = density;
            if (!rain.isPlaying) rain.Play(true);
        }

        // ------------------------------------------------------------------ meteors

        void UpdateMeteors(LivingFrame f)
        {
            float R = f.Radius;
            if (sim.Events.MeteorShower > 0f && !f.Paused)
            {
                meteorTimer -= f.LifeDt;
                if (meteorTimer <= 0f && meteorCount < MaxMeteors)
                {
                    meteorTimer = rng.Range(0.18f, 0.55f) * (f.ReduceMotion ? 2.5f : 1f);
                    // Somewhere in the sky this camera can see, and only where it is dark enough to show.
                    float capAngle = Mathf.Acos(Mathf.Clamp(f.Planet.HorizonCos, -1f, 1f));
                    SphereMath.Basis(f.CamDir, out Vector3 east, out Vector3 north);
                    for (int attempt = 0; attempt < 4; attempt++)
                    {
                        float a = rng.Range(0f, LivingMath.TwoPi);
                        float off = Mathf.Tan(Mathf.Min(1.3f, capAngle * Mathf.Sqrt(rng.Value)));
                        Vector3 dir = (f.CamDir + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * off).normalized;
                        if (sim.Clock.Daylight(dir) > 0.1f) continue;
                        SphereMath.Basis(dir, out Vector3 e, out Vector3 n);
                        float h = rng.Range(0f, LivingMath.TwoPi);
                        Vector3 along = e * Mathf.Cos(h) + n * Mathf.Sin(h);
                        float speed = rng.Range(22f, 40f);
                        meteors[meteorCount++] = new Meteor
                        {
                            start = dir * (R + rng.Range(13f, 28f)), velocity = (along - dir * 0.28f).normalized * speed,
                            age = 0f, life = rng.Range(0.7f, 1.3f), size = rng.Range(0.7f, 1.3f)
                        };
                        break;
                    }
                }
            }

            for (int i = meteorCount - 1; i >= 0; i--)
            {
                Meteor m = meteors[i];
                m.age += f.LifeDt;
                if (m.age >= m.life) { meteors[i] = meteors[--meteorCount]; continue; }
                meteors[i] = m;
                float t = m.age / m.life;
                Vector3 pos = m.start + m.velocity * m.age;
                float dist = pos.magnitude;
                if (dist < R + 1f) continue;
                if (!f.VisibleAt(pos / dist, dist - R, 0.1f)) continue;
                float glow = Mathf.Sin(t * Mathf.PI);
                Vector3 axis = m.velocity.normalized;
                // A long tapering tail behind a bright head; both scale with distance so they read from orbit.
                float far = Mathf.Clamp(Vector3.Distance(pos, f.CamPos) / 40f, 1f, 3f);
                float length = (4f + 5f * glow) * m.size * far;
                float width = 0.55f * m.size * far;
                f.Glow.Add(LivingGfx.Streak(f, pos - axis * (length * 0.45f), axis, length, width), new Vector4(1f, 0.9f, 0.65f, 0.75f * glow));
                float head = 1.5f * m.size * far;
                f.Glow.Add(LivingGfx.Billboard(f, pos, head, head), new Vector4(1f, 1f, 0.95f, glow));
            }
        }
    }
}
