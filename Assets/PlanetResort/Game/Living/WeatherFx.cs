using UnityEngine;
using UnityEngine.Rendering;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Sky life: drifting cloud puffs, the storm cell that follows the simulation's weather, whatever that storm
    /// drops around the camera (rain, snow or blowing dust, by the planet's climate), lightning and thunder when a
    /// front brings them, the mood of the light under it, and meteor showers on the night side.
    /// Clouds fade out as the camera comes down (and sooner while building) so they never hide the ground
    /// the player is working on; far-off clouds stay, so the horizon is still alive from street level.
    /// </summary>
    public sealed class WeatherFx
    {
        const int CloudCount = 64, StormCount = 16, Variants = 3, MaxMeteors = 20, MaxBolts = 3, BoltSteps = 9;
        /// <summary>World units a thunderclap travels per second: slow enough that a far strike rumbles in late.</summary>
        const float SoundSpeed = 45f;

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

        struct Bolt
        {
            public Vector3 top, ground;
            public float age, life, size;
            public uint seed;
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
        readonly Bolt[] bolts = new Bolt[MaxBolts];
        readonly Vector3[] boltPath = new Vector3[BoltSteps + 1];
        int boltCount;
        float boltTimer = 4f, flash, thunderDelay = -1f, thunderVolume;
        Vector3 thunderAt;
        Rng rng;

        // What this planet's fronts look like: set once from its climate.
        Precip kind;
        Color fall = new Color(0.82f, 0.9f, 1f, 0.5f), haze = new Color(0.62f, 0.66f, 0.74f, 0f);
        Vector4 stormShade = new Vector4(0.56f, 0.58f, 0.66f, 1f);
        float stormAltitude = 1f, baseHaze;
        bool flurries;

        ResortSim sim;
        PlanetView view;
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
            SetClimate(sim.Planet, sim.Weather);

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
            if (view != null) { view.WeatherGloom = 0f; view.WeatherFlash = 0f; view.WeatherHaze = Color.clear; }
            view = null;
        }

        /// <summary>Colours and behaviour of the weather for this planet's climate.</summary>
        void SetClimate(PlanetDef def, Weather w)
        {
            kind = w.Kind;
            ClimateDef c = w.Climate;
            float temp = c != null ? c.temp : 20f;
            switch (kind)
            {
                case Precip.Snow:
                    fall = new Color(1f, 1f, 1f, 0.9f);
                    haze = new Color(0.9f, 0.93f, 1f, 0f);
                    stormShade = new Vector4(0.8f, 0.83f, 0.9f, 1f);
                    break;
                case Precip.Dust:
                    Color dust = Color.Lerp(Gfx.ToColor(def.dry, new Color(0.82f, 0.64f, 0.42f)), new Color(1f, 0.9f, 0.72f), 0.3f);
                    fall = new Color(dust.r, dust.g, dust.b, 0.4f);
                    haze = new Color(dust.r, dust.g * 0.95f, dust.b * 0.85f, 0f);
                    stormShade = new Vector4(dust.r * 0.85f, dust.g * 0.8f, dust.b * 0.75f, 1f);
                    stormAltitude = 0.62f;     // a dust storm is a low wall, not a raincloud
                    break;
                default:
                    Color sea = Gfx.ToColor(def.water, new Color(0.25f, 0.76f, 0.88f));
                    Color drop = Color.Lerp(new Color(0.82f, 0.9f, 1f), sea, 0.15f);
                    fall = new Color(drop.r, drop.g, drop.b, 0.5f);
                    break;
            }
            // Hot worlds shimmer warm and frozen ones hang pale even under a clear sky; the coldest ones flurry all the time.
            float hot = Mathf.InverseLerp(30f, 46f, temp), cold = Mathf.InverseLerp(4f, -8f, temp);
            baseHaze = 0.22f * hot + 0.16f * cold;
            if (hot > 0f && kind != Precip.Dust) haze = Color.Lerp(haze, new Color(1f, 0.82f, 0.6f), hot);
            flurries = kind == Precip.Snow && temp <= -4f;
        }

        /// <summary>0..1 from the quality profile; scales rain density.</summary>
        public void SetParticleScale(float scale) { particleScale = Mathf.Clamp01(scale); }

        public void Tick(LivingFrame f, bool building)
        {
            view = f.Planet;
            DrawClouds(f, building);
            UpdateRain(f);
            UpdateLightning(f);
            UpdateMood(f);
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
                Vector4 shade = stormShade * (w.Thunder ? 0.76f : 1f);
                SphereMath.Basis(w.Centre, out Vector3 east, out Vector3 north);
                float reach = Mathf.Tan(Mathf.Min(1.2f, w.Size * 0.8f));
                for (int i = 0; i < StormCount; i++)
                {
                    StormPuff s = storm[i];
                    float a = s.angle + t * 0.01f;
                    Vector3 dir = (w.Centre + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * (reach * s.reach)).normalized;
                    if (!f.VisibleAt(dir, s.altitude + 2f, 0.12f)) continue;
                    Vector3 pos = dir * (R + s.altitude * stormAltitude);
                    if (!f.InFrustum(pos, s.size * 1.8f)) continue;
                    float alpha = w.Intensity * Mathf.Max(lowFade, LivingMath.Smooth01((Vector3.Distance(pos, f.CamPos) - 18f) / 14f));
                    if (alpha <= 0.01f) continue;
                    // A strike lights the storm from inside, its heart (the first few puffs) the most.
                    float lit = flash * (i < 4 ? 1f : 0.4f);
                    batches[s.variant].Add(LivingGfx.Standing(pos, dir, SphereMath.Forward(dir, s.yaw), s.size),
                        new Vector4(shade.x + lit, shade.y + lit, shade.z + lit * 1.1f, alpha));
                }
            }

            int drawn = 0;
            for (int v = 0; v < Variants; v++) { batches[v].Flush(); drawn += batches[v].Drawn; }
            CloudsDrawn = drawn;
        }

        // ------------------------------------------------------------------ rain, snow and dust

        void BuildRain(Transform parent)
        {
            var go = new GameObject(kind == Precip.Snow ? "Snow" : kind == Precip.Dust ? "Dust" : "Rain");
            rainTransform = go.transform;
            rainTransform.SetParent(parent, false);
            rain = go.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = rain.main;
            main.loop = true; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = kind == Precip.Snow ? 1400 : kind == Precip.Dust ? 700 : 900;
            main.startLifetime = 0.7f; main.startSpeed = 11f; main.startSize = 0.05f;
            main.startColor = fall;
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule em = rain.emission;
            em.enabled = true; em.rateOverTime = 0f;

            // A thin box above the scene; drops leave it along the emitter's forward axis, which is kept
            // pointing at the planet centre (with a slant for wind; dust is all slant).
            ParticleSystem.ShapeModule sh = rain.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(10f, 10f, 0.2f);

            if (kind != Precip.Rain)
            {
                // Flakes tumble and dust swirls: a little turbulence on top of the fall.
                ParticleSystem.NoiseModule nz = rain.noise;
                nz.enabled = true;
                nz.quality = ParticleSystemNoiseQuality.Low;
                nz.strength = kind == Precip.Snow ? 0.7f : 1.4f;
                nz.frequency = kind == Precip.Snow ? 0.45f : 0.25f;
                nz.scrollSpeed = 0.3f;
                // Fade in and out rather than pop, as these hang in view for seconds.
                ParticleSystem.ColorOverLifetimeModule col = rain.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            rainMaterial = Gfx.NewFx(Gfx.SoftDot, false, true);
            rainMaterial.name = "PR " + go.name;
            r.sharedMaterial = rainMaterial;
            r.renderMode = kind == Precip.Rain ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            r.lengthScale = 6f; r.velocityScale = 0f; r.cameraVelocityScale = 0f;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void UpdateRain(LivingFrame f)
        {
            if (rain == null) return;
            float strength = sim.Weather.RainAt(f.Focus);
            if (flurries) strength = Mathf.Max(strength, 0.14f);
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
            Vector3 wind = f.Planet.Wind;
            Vector3 slant = wind - up * Vector3.Dot(wind, up);
            if (slant.sqrMagnitude < 1e-6f) slant = LivingMath.Perpendicular(up);
            slant.Normalize();
            float gust = sim.Weather.Wind;
            float speed, lean, density;
            Vector2 size;
            switch (kind)
            {
                case Precip.Snow:      // slow, big, drifting flakes
                    speed = 1.6f + height * 0.12f; lean = 0.25f * gust;
                    size = new Vector2(0.06f + f.Altitude * 0.003f, 0.13f + f.Altitude * 0.005f);
                    density = 260f;
                    break;
                case Precip.Dust:      // blown nearly flat along the wind, low to the ground
                    height *= 0.5f;
                    speed = 5f + 2.5f * gust; lean = 3.2f;
                    size = new Vector2(0.12f + f.Altitude * 0.006f, 0.35f + f.Altitude * 0.012f);
                    density = 120f;
                    break;
                default:
                    speed = 9f + height * 0.8f; lean = 0.14f * Mathf.Max(1f, gust);
                    size = new Vector2(0.018f + f.Altitude * 0.0016f, 0.03f + f.Altitude * 0.0024f);
                    density = 420f;
                    break;
            }
            Vector3 dir = (-up + slant * lean).normalized;
            SphereMath.Basis(up, out Vector3 east, out _);
            Vector3 across = (east - dir * Vector3.Dot(east, dir)).normalized;
            // Slanted curtains start upwind, so what falls still lands in front of the camera.
            float drop = 1f / Mathf.Max(0.2f, -Vector3.Dot(dir, up));   // path length per unit of height
            Vector3 upwind = -slant * (height * lean * 0.5f);
            rainTransform.SetPositionAndRotation(up * (R + ground + height) + upwind - dir * 0.5f, Quaternion.LookRotation(dir, across));

            ParticleSystem.ShapeModule sh = rain.shape;
            sh.scale = new Vector3(width, width, kind == Precip.Dust ? height : 0.2f);
            ParticleSystem.MainModule main = rain.main;
            main.startSpeed = speed;
            main.startLifetime = (height + 0.6f) * drop / speed;
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            em.rateOverTime = density * strength * particleScale * (f.ReduceMotion ? 0.45f : 1f) * Mathf.Clamp(width / 12f, 0.7f, 1.8f);
            if (!rain.isPlaying) rain.Play(true);
        }

        // ------------------------------------------------------------------ lightning and thunder

        void UpdateLightning(LivingFrame f)
        {
            Weather w = sim.Weather;
            if (w.Thunder && w.Intensity > 0.3f && !f.Paused)
            {
                // Real time, not game time: fast-forward must not turn a storm into a strobe.
                boltTimer -= f.LifeDt;
                if (boltTimer <= 0f)
                {
                    // Every few seconds, quicker as the storm peaks; with reduced motion, rarer and softer.
                    boltTimer = rng.Range(2.2f, 6.5f) / Mathf.Max(0.4f, w.Intensity) * (f.ReduceMotion ? 2f : 1f);
                    Strike(f, w);
                }
            }

            flash = Mathf.MoveTowards(flash, 0f, f.LifeDt * 5f);
            for (int i = boltCount - 1; i >= 0; i--)
            {
                Bolt b = bolts[i];
                b.age += f.LifeDt;
                if (b.age >= b.life) { bolts[i] = bolts[--boltCount]; continue; }
                bolts[i] = b;
                DrawBolt(f, b);
            }

            if (thunderDelay >= 0f)
            {
                thunderDelay -= f.LifeDt;
                if (thunderDelay < 0f) Audio.PlayAt(Sfx.Thunder, thunderAt, thunderVolume);
            }
        }

        void Strike(LivingFrame f, Weather w)
        {
            if (boltCount >= MaxBolts) return;
            float R = f.Radius;
            SphereMath.Basis(w.Centre, out Vector3 east, out Vector3 north);
            float a = rng.Range(0f, LivingMath.TwoPi), reach = Mathf.Tan(Mathf.Min(1.1f, w.Size * 0.6f)) * Mathf.Sqrt(rng.Value);
            Vector3 dir = (w.Centre + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * reach).normalized;
            float ground = Mathf.Max(0f, f.Terrain.SampleHeight(dir));
            var b = new Bolt
            {
                ground = dir * (R + ground), top = dir * (R + rng.Range(6.5f, 8f)) + LivingMath.Perpendicular(dir) * rng.Range(-1f, 1f),
                life = rng.Range(0.28f, 0.42f), size = rng.Range(0.8f, 1.2f), seed = rng.Next()
            };
            bolts[boltCount++] = b;

            // The flash lights what the camera sees when the strike is in view and near it.
            bool seen = f.VisibleAt(dir, 7f, 0.1f);
            float near = Mathf.Clamp01(1f - Vector3.Distance(b.ground, f.CamPos) / 90f);
            if (seen) flash = Mathf.Max(flash, (f.ReduceMotion ? 0.3f : 1f) * Mathf.Lerp(0.35f, 1f, near));

            // Thunder follows after the light, later the further away it struck; a far strike only rumbles.
            float dist = Vector3.Distance(b.ground, f.CamPos);
            if (thunderDelay < 0f && (seen || near > 0f))
            {
                thunderDelay = Mathf.Clamp(dist / SoundSpeed, 0.12f, 2.8f);
                thunderAt = b.ground;
                thunderVolume = Mathf.Lerp(0.35f, 1f, near) * w.Intensity;
            }
        }

        void DrawBolt(LivingFrame f, in Bolt b)
        {
            Vector3 dir = b.ground.normalized;
            if (!f.VisibleAt(dir, 7f, 0.1f)) return;
            if (!f.InFrustum((b.top + b.ground) * 0.5f, Vector3.Distance(b.top, b.ground))) return;
            float t = b.age / b.life;
            // Bright, a flicker off, bright again, then gone: two pulses, never more than a couple of flashes a second.
            float pulse = t < 0.3f ? 1f : t < 0.45f ? 0.25f : t < 0.75f ? 0.85f : 1f - (t - 0.75f) / 0.25f;
            if (f.ReduceMotion) pulse = Mathf.Min(pulse, 0.6f) * (1f - t);

            // A jagged path from the cloud to the ground, the same for the whole life of the bolt.
            var r = new Rng(b.seed);
            Vector3 side = LivingMath.Perpendicular(dir), side2 = Vector3.Cross(dir, side);
            float span = Vector3.Distance(b.top, b.ground);
            for (int i = 0; i <= BoltSteps; i++)
            {
                float u = (float)i / BoltSteps;
                Vector3 p = Vector3.Lerp(b.top, b.ground, u);
                if (i > 0 && i < BoltSteps) p += (side * r.Range(-1f, 1f) + side2 * r.Range(-1f, 1f)) * (span * 0.07f);
                boltPath[i] = p;
            }
            float far = Mathf.Clamp(Vector3.Distance(b.ground, f.CamPos) / 40f, 1f, 3f);
            float width = 0.22f * b.size * far;
            var core = new Vector4(0.92f, 0.95f, 1f, pulse);
            var glow = new Vector4(0.6f, 0.7f, 1f, 0.45f * pulse);
            for (int i = 0; i < BoltSteps; i++)
            {
                Vector3 p0 = boltPath[i], p1 = boltPath[i + 1], seg = p1 - p0;
                float len = seg.magnitude;
                if (len < 1e-4f) continue;
                Vector3 axis = seg / len, mid = (p0 + p1) * 0.5f;
                f.Glow.Add(LivingGfx.Streak(f, mid, axis, len * 1.08f, width), core);
                f.Glow.Add(LivingGfx.Streak(f, mid, axis, len * 1.1f, width * 4f), glow);
            }
            // A short fork off the upper part.
            int from = 2 + (int)(r.Value * 3f);
            Vector3 fork = boltPath[from] + (side * r.Range(-1f, 1f) - dir * 0.6f).normalized * (span * 0.22f);
            Vector3 fa = fork - boltPath[from];
            f.Glow.Add(LivingGfx.Streak(f, (boltPath[from] + fork) * 0.5f, fa.normalized, fa.magnitude, width * 0.7f), new Vector4(core.x, core.y, core.z, core.w * 0.8f));
            float cloud = 6f * b.size * far;
            f.Glow.Add(LivingGfx.Billboard(f, b.top, cloud, cloud), new Vector4(0.7f, 0.75f, 1f, 0.5f * pulse));
        }

        // ------------------------------------------------------------------ light

        /// <summary>Tells the planet how gloomy, flashing and hazy the air around the camera is.</summary>
        void UpdateMood(LivingFrame f)
        {
            if (view == null) return;
            Weather w = sim.Weather;
            // Strongest close to the ground: from orbit a storm is just a smudge on one side of the planet.
            float near = 1f - LivingMath.Smooth01((f.Altitude - 30f) / 70f);
            float under = w.Intensity > 0f ? w.RainAt(f.Focus) : 0f;
            float gloom = under * near * (kind == Precip.Snow ? 0.35f : kind == Precip.Dust ? 0.45f : 0.6f) * (w.Thunder ? 1.4f : 1f);
            float hazeAmt = Mathf.Max(baseHaze * Mathf.Lerp(0.5f, 1f, near), under * near * (kind == Precip.Dust ? 0.85f : kind == Precip.Snow ? 0.55f : 0.3f));
            // Eased, so walking the camera into a storm darkens it rather than switching it.
            float k = 1f - Mathf.Exp(-f.LifeDt / 0.5f);
            view.WeatherGloom += (Mathf.Clamp01(gloom) - view.WeatherGloom) * k;
            float a = view.WeatherHaze.a + (Mathf.Clamp01(hazeAmt) - view.WeatherHaze.a) * k;
            view.WeatherHaze = new Color(haze.r, haze.g, haze.b, a);
            view.WeatherFlash = flash * near;
            // Trees and flags sway harder on blustery worlds and harder still in a front.
            float sway = Mathf.Clamp(w.Wind, 0.6f, 2f) * (1f + 0.7f * under);
            view.Wind.w += (sway - view.Wind.w) * k;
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
