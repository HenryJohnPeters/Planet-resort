using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Pooled one-shot particle bursts (dust, sparkles, coins, confetti) from a single particle system.</summary>
    public sealed class Effects : MonoBehaviour
    {
        public static Effects Instance { get; private set; }
        /// <summary>Scales particle counts; lowered by the quality system and "reduce motion".</summary>
        public float Amount = 1f;

        ParticleSystem ps;
        ParticleSystem.EmitParams emit;
        static readonly Color32[] Confetti =
        {
            new Color32(255, 127, 102, 255), new Color32(255, 201, 74, 255), new Color32(94, 196, 201, 255),
            new Color32(155, 109, 222, 255), new Color32(255, 143, 177, 255), new Color32(134, 199, 92, 255)
        };

        void Awake()
        {
            Instance = this;
            ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = false; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            main.startLifetime = 0.7f; main.startSpeed = 0f; main.startSize = 0.3f;
            main.gravityModifier = 0f;
            ParticleSystem.EmissionModule em = ps.emission; em.enabled = false;
            ParticleSystem.ShapeModule sh = ps.shape; sh.enabled = false;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.6f)));
            ParticleSystem.LimitVelocityOverLifetimeModule lim = ps.limitVelocityOverLifetime;
            lim.enabled = true; lim.dampen = 0.12f; lim.limit = 0.4f;
            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Gfx.FxSoft;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Burst(Vector3 pos, Vector3 up, int count, Color32 colour, float spread, float rise, float size, float life, bool rainbow = false)
        {
            count = Mathf.Max(1, Mathf.RoundToInt(count * Amount));
            SphereMath.Basis(up, out Vector3 e, out Vector3 n);
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f, s = Random.Range(0.3f, 1f) * spread;
                Vector3 dir = e * Mathf.Cos(a) + n * Mathf.Sin(a);
                emit.position = pos + dir * Random.Range(0f, spread * 0.25f) + up * 0.05f;
                emit.velocity = dir * s + up * rise * Random.Range(0.5f, 1.2f);
                emit.startSize = size * Random.Range(0.6f, 1.3f);
                emit.startLifetime = life * Random.Range(0.7f, 1.2f);
                emit.startColor = rainbow ? Confetti[Random.Range(0, Confetti.Length)] : colour;
                ps.Emit(emit, 1);
            }
        }

        /// <summary>Dust ring kicked up when something lands on the ground.</summary>
        public void Dust(Vector3 pos, Vector3 up, float radius)
        {
            Burst(pos, up, Mathf.RoundToInt(10 + radius * 8), new Color32(240, 226, 190, 200), 1.6f + radius * 1.4f, 0.5f, 0.35f + radius * 0.12f, 0.65f);
        }

        public void Poof(Vector3 pos, Vector3 up, float radius)
        {
            Burst(pos, up, Mathf.RoundToInt(12 + radius * 8), new Color32(215, 215, 225, 210), 1.2f + radius, 1.6f, 0.5f + radius * 0.15f, 0.7f);
        }

        public void Sparkle(Vector3 pos, Vector3 up, int count = 10)
        {
            Burst(pos, up, count, new Color32(255, 236, 150, 255), 1.4f, 2.6f, 0.2f, 0.6f);
        }

        public void Coins(Vector3 pos, Vector3 up, int count = 4)
        {
            Burst(pos, up, count, new Color32(255, 205, 70, 255), 0.5f, 3.2f, 0.22f, 0.75f);
        }

        public void ConfettiBurst(Vector3 pos, Vector3 up, int count = 40)
        {
            Burst(pos, up, count, default, 2.6f, 4.5f, 0.2f, 1.2f, true);
        }

        public void Splash(Vector3 pos, Vector3 up)
        {
            Burst(pos, up, 8, new Color32(220, 245, 255, 220), 1f, 2f, 0.22f, 0.5f);
        }
    }
}
