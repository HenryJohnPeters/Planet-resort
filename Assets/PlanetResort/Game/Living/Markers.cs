using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// The little floating signs that make individuals findable in a crowd: a star over celebrities, a ring
    /// and arrow on the guest being inspected, a "!" over runaway animals, hearts when a romance starts.
    /// They are chunky 3D shapes that face the camera and keep a readable size at any zoom.
    /// </summary>
    public sealed class Markers
    {
        const int MaxPops = 24;
        static readonly Vector4 Gold = new Vector4(1f, 0.82f, 0.24f, 1f);
        static readonly Vector4 Pick = new Vector4(1f, 0.95f, 0.55f, 1f);
        static readonly Vector4 Alarm = new Vector4(1f, 0.27f, 0.2f, 1f);
        static readonly Vector4 Love = new Vector4(1f, 0.36f, 0.52f, 1f);

        struct Pop { public Vector3 pos, up; public float age, life; }

        Mesh starMesh, heartMesh, arrowMesh, bangMesh, quad;
        TintBatch stars, hearts, arrows, bangs;
        Material ringMaterial;
        MaterialPropertyBlock ringBlock;
        readonly Pop[] pops = new Pop[MaxPops];
        int popCount;
        int starsThisFrame;

        public void Init(LivingFrame f)
        {
            starMesh = MarkerMesh(LivingMeshes.Star(), "Marker star");
            heartMesh = MarkerMesh(LivingMeshes.Heart(), "Marker heart");
            arrowMesh = MarkerMesh(LivingMeshes.Arrow(), "Marker arrow");
            bangMesh = MarkerMesh(LivingMeshes.Bang(), "Marker bang");
            Material lit = Gfx.Lit;
            stars = new TintBatch(starMesh, lit, Gfx.TintId);
            hearts = new TintBatch(heartMesh, lit, Gfx.TintId);
            arrows = new TintBatch(arrowMesh, lit, Gfx.TintId);
            bangs = new TintBatch(bangMesh, lit, Gfx.TintId);
            quad = Gfx.Quad(1f);
            // Drawn without depth testing so a slope can never swallow the selection ring.
            ringMaterial = Gfx.NewFx(Gfx.RingTex, false, false);
            ringMaterial.name = "PR Selection Ring";
            ringMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 25;
            ringBlock = new MaterialPropertyBlock();
        }

        static Mesh MarkerMesh(MeshData data, string name)
        {
            Mesh m = Gfx.ToMesh(data, null, name);
            m.bounds = new Bounds(new Vector3(0f, 0.5f, 0f), Vector3.one * 3f);
            return m;
        }

        public void Dispose()
        {
            LivingGfx.Destroy(starMesh); LivingGfx.Destroy(heartMesh); LivingGfx.Destroy(arrowMesh); LivingGfx.Destroy(bangMesh);
            LivingGfx.Destroy(quad); LivingGfx.Destroy(ringMaterial);
        }

        /// <summary>Camera-facing pose that rocks from side to side about the screen's vertical.</summary>
        static Matrix4x4 Facing(LivingFrame f, Vector3 pos, float rock, float size)
        {
            float c = Mathf.Cos(rock), s = Mathf.Sin(rock);
            Vector3 right = f.CamRight * c + f.CamForward * s;
            Vector3 up = f.CamUp;
            Vector3 forward = Vector3.Cross(right, up);
            return LivingGfx.Basis(pos, right, up, forward, size);
        }

        /// <summary>Bouncing gold star above a VIP. 'tall' is the guest's drawn height.</summary>
        public void Star(LivingFrame f, Vector3 at, Vector3 up, float tall)
        {
            if (starsThisFrame++ >= 48) return;
            float s = f.ScreenScale(at, 0.019f, 0.13f, 2.4f);
            float phase = at.x * 3.1f + at.z * 2.3f;
            float bob = Mathf.Abs(Mathf.Sin(f.LifeTime * 3.2f + phase)) * 0.22f * s * f.Motion;
            Vector3 pos = at + up * (tall + 0.05f) + f.CamUp * (s * 0.62f + bob);
            stars.Add(Facing(f, pos, Mathf.Sin(f.LifeTime * 2.1f + phase) * 0.7f * f.Motion, s), Gold);
        }

        /// <summary>Pulsing ring on the ground and a bobbing arrow over the inspected guest.</summary>
        public void Select(LivingFrame f, Vector3 at, Vector3 up, float tall)
        {
            float s = f.ScreenScale(at, 0.019f, 0.13f, 2.4f);
            float pulse = 1f + 0.1f * Mathf.Sin(Time.unscaledTime * 5f) * f.Motion;
            float ring = Mathf.Max(0.55f, s * 2.6f) * pulse;
            SphereMath.Basis(up, out Vector3 east, out Vector3 north);
            Matrix4x4 m = LivingGfx.Basis(at + up * 0.04f, east * ring, north * ring, up, 1f);
            ringBlock.SetColor(Gfx.ColorId, new Color(1f, 0.96f, 0.6f, 0.95f));
            Graphics.DrawMesh(quad, m, ringMaterial, 0, null, 0, ringBlock, false, false, false);

            float bob = (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f)) * 0.25f * s * f.Motion;
            Vector3 pos = at + up * (tall + 0.04f) + f.CamUp * (s * 0.15f + bob);
            arrows.Add(Facing(f, pos, Mathf.Sin(Time.unscaledTime * 1.7f) * 0.5f * f.Motion, s * 0.9f), Pick);
        }

        /// <summary>Bobbing "!" above a runaway animal: bigger than the other markers, because finding them is the game.</summary>
        public void Bang(LivingFrame f, Vector3 at, Vector3 up, float tall, float phase)
        {
            float s = f.ScreenScale(at, 0.03f, 0.3f, 3.4f);
            float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4.5f + phase)) * 0.3f * s * f.Motion;
            Vector3 pos = at + up * (tall + 0.06f) + f.CamUp * (s * 0.15f + bob);
            bangs.Add(Facing(f, pos, Mathf.Sin(Time.unscaledTime * 3f + phase) * 0.35f * f.Motion, s), Alarm);
        }

        /// <summary>A heart that pops up, drifts and shrinks away.</summary>
        public void PopHeart(Vector3 at, Vector3 up)
        {
            if (popCount >= MaxPops) return;
            pops[popCount++] = new Pop { pos = at, up = up, age = 0f, life = 2.2f };
        }

        /// <summary>Advances the pops and submits everything queued this frame.</summary>
        public void Tick(LivingFrame f)
        {
            for (int i = popCount - 1; i >= 0; i--)
            {
                Pop p = pops[i];
                p.age += f.Dt;
                if (p.age >= p.life) { pops[i] = pops[--popCount]; continue; }
                pops[i] = p;
                float t = p.age / p.life;
                float s = f.ScreenScale(p.pos, 0.022f, 0.16f, 2.6f);
                // Overshoot on the way in, melt away on the way out.
                float grow = t < 0.18f ? LivingMath.Smooth01(t / 0.18f) * 1.25f : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((t - 0.18f) / 0.12f));
                float fade = 1f - LivingMath.Smooth01((t - 0.65f) / 0.35f);
                float size = s * grow * fade;
                if (size < 0.01f) continue;
                Vector3 pos = p.pos + p.up * 0.3f + f.CamUp * (s * (0.5f + t * 1.4f));
                hearts.Add(Facing(f, pos, Mathf.Sin(p.age * 3.5f) * 0.5f * f.Motion, size), Love);
            }
            stars.Flush(); hearts.Flush(); arrows.Flush(); bangs.Flush();
            stars.ResetStats(); hearts.ResetStats(); arrows.ResetStats(); bangs.ResetStats();
            starsThisFrame = 0;
        }
    }
}
