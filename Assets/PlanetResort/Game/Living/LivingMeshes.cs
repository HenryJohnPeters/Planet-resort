using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Procedural low-poly meshes for everything alive: five guest bodies, the crowd impostor, birds,
    /// critters, dolphins, clouds, satellites and the floating markers. Built once from MeshKit primitives
    /// into engine-independent MeshData.
    ///
    /// Vertex format understood by the PlanetResort/Crowd shader:
    ///   colour.rgb  albedo multiplier
    ///   colour.a    tint mask: 0 = per-instance body/skin colour, 128 = no tint (fixed colour), 255 = clothes colour
    ///   uv.x        limb code: 0 body, ±1 left/right leg, ±2 left/right arm (or wing)
    ///   uv.y        for limbs, distance from the limb's pivot (hip, shoulder, wing root) in model units
    /// All bodies stand with their feet at y = 0 and face +Z; a scale-1 human is 0.22 units tall.
    /// </summary>
    public static class LivingMeshes
    {
        public const int Human = 0, Blob = 1, Tall = 2, Floaty = 3, Bot = 4, BodyCount = 5;
        public const byte Skin = 0, Fixed = 128, Cloth = 255;

        /// <summary>How far each body drops when it sits down (roughly its leg length).</summary>
        public static readonly float[] SeatDrop = { 0.085f, 0.012f, 0.11f, 0.03f, 0.02f };

        public static int BodyIndex(string body)
        {
            switch (body)
            {
                case "blob": return Blob;
                case "tall": return Tall;
                case "floaty": return Floaty;
                case "bot": return Bot;
                default: return Human;
            }
        }

        static Color32 C(int r, int g, int b, byte mask) => new Color32((byte)r, (byte)g, (byte)b, mask);

        static MeshKit.Xf At(Vector3 basePos, Vector3 size, Color32 col)
        {
            return new MeshKit.Xf { pos = basePos, scale = size, rot = Mat3.Identity, color = col, uv = Vector2.zero };
        }

        static void Box(MeshData m, Vector3 basePos, Vector3 size, Color32 col, float taper = 0f)
        {
            MeshKit.Box(m, At(basePos, size, col), taper);
        }

        /// <summary>Box whose unit +Y is turned to point along -Y (hangs down from its position) or along another axis.</summary>
        static void BoxRot(MeshData m, Vector3 pos, Vector3 size, Color32 col, float taper, float rx, float ry, float rz)
        {
            MeshKit.Xf x = At(pos, size, col);
            x.rot = Mat3.Euler(rx, ry, rz);
            MeshKit.Box(m, x, taper);
        }

        /// <summary>
        /// A limb hanging from 'pivot' (its top centre). side: -1 left, +1 right. Writes the limb code and
        /// each vertex's distance below the pivot so the shader can swing it without bones.
        /// pointed = an inverted pyramid (wide at the pivot, sharp at the tip) for tentacles and mittens.
        /// </summary>
        static void Limb(MeshData m, float side, bool arm, Vector3 pivot, Vector3 size, Color32 col, bool pointed = false)
        {
            int start = m.VertexCount;
            if (pointed) BoxRot(m, pivot, size, col, 1f, 180f, 0f, 0f);
            else Box(m, new Vector3(pivot.x, pivot.y - size.y, pivot.z), size, col);
            float code = side * (arm ? 2f : 1f);
            for (int i = start; i < m.VertexCount; i++) m.UV[i] = new Vector2(code, Mathf.Max(0f, pivot.y - m.V[i].y));
        }

        // ------------------------------------------------------------------ guest bodies

        public static MeshData Body(int kind)
        {
            switch (kind)
            {
                case Blob: return BuildBlob();
                case Tall: return BuildTall();
                case Floaty: return BuildFloaty();
                case Bot: return BuildBot();
                default: return BuildHuman();
            }
        }

        static MeshData BuildHuman()
        {
            var m = new MeshData();
            Color32 skin = C(255, 255, 255, Skin), shirt = C(255, 255, 255, Cloth), trousers = C(150, 150, 165, Cloth), hair = C(112, 84, 66, Skin);
            Limb(m, -1f, false, new Vector3(-0.021f, 0.085f, 0f), new Vector3(0.034f, 0.085f, 0.04f), trousers);
            Limb(m, 1f, false, new Vector3(0.021f, 0.085f, 0f), new Vector3(0.034f, 0.085f, 0.04f), trousers);
            Box(m, new Vector3(0f, 0.085f, 0f), new Vector3(0.086f, 0.075f, 0.05f), shirt, 0.08f);
            Limb(m, -1f, true, new Vector3(-0.055f, 0.156f, 0f), new Vector3(0.024f, 0.075f, 0.03f), skin);
            Limb(m, 1f, true, new Vector3(0.055f, 0.156f, 0f), new Vector3(0.024f, 0.075f, 0.03f), skin);
            Box(m, new Vector3(0f, 0.16f, 0f), new Vector3(0.068f, 0.062f, 0.064f), skin);
            Box(m, new Vector3(0f, 0.207f, -0.006f), new Vector3(0.076f, 0.02f, 0.072f), hair);
            return m;
        }

        static MeshData BuildBlob()
        {
            var m = new MeshData();
            Color32 body = C(255, 255, 255, Skin), mitt = C(215, 215, 215, Skin), hat = C(255, 255, 255, Cloth);
            MeshKit.Sphere(m, At(new Vector3(0f, 0f, 0f), new Vector3(0.16f, 0.15f, 0.145f), body), 6, false);
            // One big friendly eye.
            Box(m, new Vector3(0f, 0.082f, 0.058f), new Vector3(0.05f, 0.042f, 0.022f), C(250, 250, 250, Fixed));
            Box(m, new Vector3(0f, 0.092f, 0.076f), new Vector3(0.022f, 0.022f, 0.01f), C(40, 42, 54, Fixed));
            MeshKit.Cylinder(m, At(new Vector3(0f, 0.14f, 0f), new Vector3(0.075f, 0.06f, 0.075f), hat), 5, 1f);
            Limb(m, -1f, true, new Vector3(-0.078f, 0.09f, 0f), new Vector3(0.03f, 0.055f, 0.03f), mitt, true);
            Limb(m, 1f, true, new Vector3(0.078f, 0.09f, 0f), new Vector3(0.03f, 0.055f, 0.03f), mitt, true);
            return m;
        }

        static MeshData BuildTall()
        {
            var m = new MeshData();
            Color32 skin = C(255, 255, 255, Skin), robe = C(255, 255, 255, Cloth), dark = C(165, 160, 180, Cloth);
            Limb(m, -1f, false, new Vector3(-0.018f, 0.11f, 0f), new Vector3(0.024f, 0.11f, 0.028f), dark);
            Limb(m, 1f, false, new Vector3(0.018f, 0.11f, 0f), new Vector3(0.024f, 0.11f, 0.028f), dark);
            Box(m, new Vector3(0f, 0.11f, 0f), new Vector3(0.066f, 0.09f, 0.044f), robe, 0.3f);
            Limb(m, -1f, true, new Vector3(-0.04f, 0.192f, 0f), new Vector3(0.018f, 0.1f, 0.022f), skin);
            Limb(m, 1f, true, new Vector3(0.04f, 0.192f, 0f), new Vector3(0.018f, 0.1f, 0.022f), skin);
            Box(m, new Vector3(0f, 0.2f, 0f), new Vector3(0.05f, 0.062f, 0.05f), skin);
            Box(m, new Vector3(0f, 0.262f, 0f), new Vector3(0.022f, 0.036f, 0.022f), C(255, 214, 92, Fixed), 1f);
            return m;
        }

        static MeshData BuildFloaty()
        {
            var m = new MeshData();
            Color32 skin = C(255, 255, 255, Skin), pale = C(225, 225, 235, Skin), skirt = C(255, 255, 255, Cloth);
            MeshKit.Sphere(m, At(new Vector3(0f, 0.1f, 0f), new Vector3(0.135f, 0.09f, 0.135f), skin), 6, true);
            // Skirt hangs below the dome and narrows toward the bottom (a flipped, tapered cylinder).
            MeshKit.Xf x = At(new Vector3(0f, 0.1f, 0f), new Vector3(0.12f, 0.055f, 0.12f), skirt);
            x.rot = Mat3.Euler(180f, 0f, 0f);
            MeshKit.Cylinder(m, x, 6, 0.5f);
            Box(m, new Vector3(0f, 0.122f, 0.05f), new Vector3(0.062f, 0.02f, 0.02f), C(40, 42, 54, Fixed));
            Limb(m, -1f, true, new Vector3(-0.058f, 0.09f, 0f), new Vector3(0.022f, 0.07f, 0.022f), pale, true);
            Limb(m, 1f, true, new Vector3(0.058f, 0.09f, 0f), new Vector3(0.022f, 0.07f, 0.022f), pale, true);
            Limb(m, -1f, false, new Vector3(-0.022f, 0.05f, 0f), new Vector3(0.02f, 0.05f, 0.02f), pale, true);
            Limb(m, 1f, false, new Vector3(0.022f, 0.05f, 0f), new Vector3(0.02f, 0.05f, 0.02f), pale, true);
            return m;
        }

        static MeshData BuildBot()
        {
            var m = new MeshData();
            Color32 shell = C(255, 255, 255, Skin), paint = C(255, 255, 255, Cloth), dark = C(58, 63, 75, Fixed), metal = C(170, 182, 196, Fixed);
            Box(m, new Vector3(0f, 0f, 0f), new Vector3(0.092f, 0.036f, 0.1f), dark);
            Box(m, new Vector3(0f, 0.036f, 0f), new Vector3(0.08f, 0.09f, 0.06f), shell, 0.15f);
            Box(m, new Vector3(0f, 0.132f, 0f), new Vector3(0.072f, 0.05f, 0.06f), paint);
            Box(m, new Vector3(0f, 0.146f, 0.028f), new Vector3(0.052f, 0.018f, 0.012f), C(40, 42, 54, Fixed));
            Box(m, new Vector3(0f, 0.182f, 0f), new Vector3(0.014f, 0.036f, 0.014f), C(232, 84, 84, Fixed), 1f);
            Limb(m, -1f, true, new Vector3(-0.052f, 0.118f, 0f), new Vector3(0.02f, 0.07f, 0.024f), metal);
            Limb(m, 1f, true, new Vector3(0.052f, 0.118f, 0f), new Vector3(0.02f, 0.07f, 0.024f), metal);
            return m;
        }

        /// <summary>
        /// Distant guests: a three-sided body in the clothes colour with a three-sided head in the skin
        /// colour. Nine triangles, and still reads as "a person in a bright shirt" from orbit.
        /// </summary>
        public static MeshData Impostor()
        {
            var m = new MeshData();
            Color32 body = C(255, 255, 255, Cloth), head = C(255, 255, 255, Skin);
            const float r0 = 0.058f, r1 = 0.04f, y1 = 0.145f, y2 = 0.215f;
            var b = new Vector3[3]; var t = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                float a = i * LivingMath.TwoPi / 3f + 0.5236f;
                b[i] = new Vector3(Mathf.Cos(a) * r0, 0f, Mathf.Sin(a) * r0);
                t[i] = new Vector3(Mathf.Cos(a) * r1, y1, Mathf.Sin(a) * r1);
            }
            var axisLow = new Vector3(0f, y1 * 0.5f, 0f);
            var apex = new Vector3(0f, y2, 0f);
            for (int i = 0; i < 3; i++)
            {
                int j = (i + 1) % 3;
                OutTri(m, b[i], t[i], t[j], axisLow, body);
                OutTri(m, b[i], t[j], b[j], axisLow, body);
                // Head: slightly wider than the shoulders so it catches the light.
                Vector3 hi = new Vector3(t[i].x * 1.15f, y1, t[i].z * 1.15f), hj = new Vector3(t[j].x * 1.15f, y1, t[j].z * 1.15f);
                OutTri(m, hi, apex, hj, new Vector3(0f, y1, 0f), head);
            }
            return m;
        }

        /// <summary>Adds a flat-shaded triangle, winding it so its face points away from 'inside'.</summary>
        static void OutTri(MeshData m, Vector3 a, Vector3 b, Vector3 c, Vector3 inside, Color32 col, Vector2 uv = default)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f) { Vector3 s = b; b = c; c = s; n = -n; }
            n = n.sqrMagnitude > 1e-16f ? n.normalized : Vector3.up;
            int i = m.Add(a, n, col, uv); m.Add(b, n, col, uv); m.Add(c, n, col, uv);
            m.Tri(i, i + 1, i + 2);
        }

        /// <summary>Flat triangle visible from both sides (wings, fins).</summary>
        static void TwoSided(MeshData m, Vector3 a, Vector3 b, Vector3 c, Color32 col, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            n = n.sqrMagnitude > 1e-16f ? n.normalized : Vector3.up;
            int i = m.Add(a, n, col, ua); m.Add(b, n, col, ub); m.Add(c, n, col, uc);
            m.Tri(i, i + 1, i + 2);
            i = m.Add(a, -n, col, ua); m.Add(c, -n, col, uc); m.Add(b, -n, col, ub);
            m.Tri(i, i + 1, i + 2);
        }

        // ------------------------------------------------------------------ wildlife

        /// <summary>Gull-like bird, wingspan about 0.5. Wings carry limb code ±2 so the shader can flap them.</summary>
        public static MeshData Bird()
        {
            var m = new MeshData();
            Color32 body = C(255, 255, 255, Skin), tip = C(150, 155, 170, Skin), beak = C(255, 170, 60, Fixed);
            // Body: a pyramid laid on its side, apex forward.
            BoxRot(m, new Vector3(0f, 0f, -0.1f), new Vector3(0.07f, 0.26f, 0.055f), body, 1f, 90f, 0f, 0f);
            BoxRot(m, new Vector3(0f, 0.004f, 0.13f), new Vector3(0.02f, 0.05f, 0.018f), beak, 1f, 90f, 0f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                float root = 0.022f * s, tipX = 0.25f * s;
                var a = new Vector3(root, 0.012f, 0.07f); var b = new Vector3(tipX, 0.012f, -0.03f); var c = new Vector3(root, 0.012f, -0.06f);
                float code = 2f * s;
                TwoSided(m, a, b, c, body, new Vector2(code, 0f), new Vector2(code, 0.228f), new Vector2(code, 0f));
                // Darker wing tip overlay, a hair above the wing so it does not z-fight.
                var d = new Vector3(tipX * 0.6f + root * 0.4f, 0.0135f, 0.01f); var e = new Vector3(tipX, 0.0135f, -0.03f); var f = new Vector3(tipX * 0.6f + root * 0.4f, 0.0135f, -0.042f);
                float dd = Mathf.Abs(d.x - root);
                TwoSided(m, d, e, f, tip, new Vector2(code, dd), new Vector2(code, 0.228f), new Vector2(code, dd));
            }
            // Tail.
            TwoSided(m, new Vector3(-0.03f, 0.008f, -0.16f), new Vector3(0f, 0.008f, -0.08f), new Vector3(0.03f, 0.008f, -0.16f), tip, Vector2.zero, Vector2.zero, Vector2.zero);
            return m;
        }

        /// <summary>Dolphin-ish leaper, about 0.55 long, nose toward +Z, centred on its middle.</summary>
        public static MeshData Dolphin()
        {
            var m = new MeshData();
            Color32 body = C(255, 255, 255, Skin), belly = C(235, 240, 245, Fixed), fin = C(200, 205, 215, Skin);
            // Stretched sphere turned so its long axis runs front to back.
            MeshKit.Xf x = At(new Vector3(0f, 0f, -0.26f), new Vector3(0.13f, 0.52f, 0.15f), body);
            x.rot = Mat3.Euler(90f, 0f, 0f);
            MeshKit.Sphere(m, x, 6, false);
            BoxRot(m, new Vector3(0f, -0.02f, 0.2f), new Vector3(0.05f, 0.12f, 0.04f), belly, 1f, 90f, 0f, 0f);
            Box(m, new Vector3(0f, 0.06f, -0.04f), new Vector3(0.02f, 0.09f, 0.1f), fin, 1f);
            TwoSided(m, new Vector3(-0.1f, 0f, -0.34f), new Vector3(0f, 0f, -0.22f), new Vector3(0.1f, 0f, -0.34f), fin, Vector2.zero, Vector2.zero, Vector2.zero);
            return m;
        }

        /// <summary>Beach crab, about 0.16 wide. Legs carry leg codes (they scuttle), claws carry arm codes (they wave).</summary>
        public static MeshData Crab()
        {
            var m = new MeshData();
            Color32 shell = C(255, 255, 255, Skin), dark = C(200, 190, 190, Skin), eye = C(40, 42, 54, Fixed);
            MeshKit.Sphere(m, At(new Vector3(0f, 0.022f, 0f), new Vector3(0.13f, 0.06f, 0.095f), shell), 6, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Limb(m, s, false, new Vector3(0.062f * s, 0.045f, 0.026f), new Vector3(0.016f, 0.045f, 0.016f), dark, true);
                Limb(m, -s, false, new Vector3(0.062f * s, 0.045f, -0.026f), new Vector3(0.016f, 0.045f, 0.016f), dark, true);
                // Claw: held up and forward.
                int start = m.VertexCount;
                Box(m, new Vector3(0.07f * s, 0.05f, 0.05f), new Vector3(0.036f, 0.034f, 0.036f), shell);
                for (int i = start; i < m.VertexCount; i++) m.UV[i] = new Vector2(2f * s, 0.03f);
                Box(m, new Vector3(0.022f * s, 0.075f, 0.036f), new Vector3(0.012f, 0.022f, 0.012f), eye);
            }
            return m;
        }

        /// <summary>
        /// Round, long-eared hopper about 0.2 tall. Used in soft colours as meadow wildlife and in loud
        /// colours, bigger, as the escaped animals the player has to catch.
        /// </summary>
        public static MeshData Hopper()
        {
            var m = new MeshData();
            Color32 fur = C(255, 255, 255, Skin), inner = C(255, 255, 255, Cloth), eye = C(40, 42, 54, Fixed), white = C(250, 250, 250, Fixed);
            MeshKit.Sphere(m, At(new Vector3(0f, 0.025f, 0f), new Vector3(0.15f, 0.14f, 0.16f), fur), 6, false);
            Box(m, new Vector3(-0.03f, 0.15f, -0.01f), new Vector3(0.03f, 0.085f, 0.02f), inner, 1f);
            Box(m, new Vector3(0.03f, 0.15f, -0.01f), new Vector3(0.03f, 0.085f, 0.02f), inner, 1f);
            Box(m, new Vector3(-0.03f, 0.1f, 0.068f), new Vector3(0.02f, 0.024f, 0.012f), eye);
            Box(m, new Vector3(0.03f, 0.1f, 0.068f), new Vector3(0.02f, 0.024f, 0.012f), eye);
            Box(m, new Vector3(0f, 0.06f, -0.085f), new Vector3(0.04f, 0.04f, 0.03f), white);
            Limb(m, -1f, false, new Vector3(-0.04f, 0.03f, 0.02f), new Vector3(0.036f, 0.03f, 0.06f), fur);
            Limb(m, 1f, false, new Vector3(0.04f, 0.03f, 0.02f), new Vector3(0.036f, 0.03f, 0.06f), fur);
            return m;
        }

        // ------------------------------------------------------------------ sky

        /// <summary>
        /// A cumulus puff about two units across: several squashed low-poly spheres with flat bottoms. Faces
        /// buried inside a neighbouring sphere are removed, so the hull can be alpha-faded without its
        /// insides showing through.
        /// </summary>
        public static MeshData Cloud(int variant)
        {
            var m = new MeshData();
            int n = 4 + (variant % 3);
            var centres = new Vector3[n]; var radii = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float f = n > 1 ? i / (float)(n - 1) : 0.5f;
                float x = (f - 0.5f) * 1.7f + LivingMath.HashRange(variant * 31 + i, 1, -0.12f, 0.12f);
                float z = LivingMath.HashRange(variant * 31 + i, 2, -0.3f, 0.3f);
                float big = 1f - Mathf.Abs(f - 0.5f) * 0.9f;
                float w = LivingMath.HashRange(variant * 31 + i, 3, 0.62f, 0.9f) * (0.55f + 0.6f * big);
                float h = w * LivingMath.HashRange(variant * 31 + i, 4, 0.6f, 0.85f);
                radii[i] = new Vector3(w * 0.5f, h * 0.5f, w * 0.5f * LivingMath.HashRange(variant * 31 + i, 5, 0.8f, 1f));
                centres[i] = new Vector3(x, radii[i].y * 0.72f, z);
            }
            var white = new Color32(255, 255, 255, 255);
            var starts = new int[n + 1];
            for (int i = 0; i < n; i++)
            {
                starts[i] = m.VertexCount;
                Vector3 r = radii[i], c = centres[i];
                MeshKit.Sphere(m, At(new Vector3(c.x, c.y - r.y, c.z), new Vector3(r.x * 2f, r.y * 2f, r.z * 2f), white), 7, false);
            }
            starts[n] = m.VertexCount;

            // Which vertices are buried inside another puff?
            var buried = new bool[m.VertexCount];
            for (int i = 0; i < n; i++)
                for (int v = starts[i]; v < starts[i + 1]; v++)
                    for (int j = 0; j < n && !buried[v]; j++)
                    {
                        if (j == i) continue;
                        Vector3 d = m.V[v] - centres[j];
                        float q = d.x * d.x / (radii[j].x * radii[j].x) + d.y * d.y / (radii[j].y * radii[j].y) + d.z * d.z / (radii[j].z * radii[j].z);
                        if (q < 0.9f) buried[v] = true;
                    }
            var keep = new List<int>(m.T.Count);
            for (int t = 0; t < m.T.Count; t += 3)
            {
                int a = m.T[t], b = m.T[t + 1], c = m.T[t + 2];
                if (buried[a] && buried[b] && buried[c]) continue;
                // The sphere primitive's pole triangles have no area; no point shipping them 80 times over.
                if (Vector3.Cross(m.V[b] - m.V[a], m.V[c] - m.V[a]).sqrMagnitude < 1e-10f) continue;
                keep.Add(a); keep.Add(b); keep.Add(c);
            }
            m.T.Clear(); m.T.AddRange(keep);

            // Flat bottoms and a touch of shade underneath.
            for (int v = 0; v < m.VertexCount; v++)
            {
                Vector3 p = m.V[v];
                if (p.y < 0.1f) { p.y = 0.1f + (p.y - 0.1f) * 0.15f; m.V[v] = p; }
                float shade = Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(p.y / 0.45f));
                m.C[v] = new Color32((byte)(shade * 250f), (byte)(shade * 252f), 255, 255);
            }
            Compact(m);
            // Centre the puff on its own origin so it can be spun and scaled freely.
            m.Bounds(out Vector3 min, out Vector3 max);
            Vector3 mid = (min + max) * 0.5f; mid.y = min.y;
            for (int v = 0; v < m.VertexCount; v++) m.V[v] -= mid;
            return m;
        }

        /// <summary>Drops vertices no triangle uses.</summary>
        public static void Compact(MeshData m)
        {
            int n = m.VertexCount;
            var map = new int[n];
            for (int i = 0; i < n; i++) map[i] = -1;
            var v = new List<Vector3>(); var nn = new List<Vector3>(); var c = new List<Color32>(); var uv = new List<Vector2>();
            for (int t = 0; t < m.T.Count; t++)
            {
                int old = m.T[t];
                if (map[old] < 0)
                {
                    map[old] = v.Count;
                    v.Add(m.V[old]); nn.Add(m.N[old]); c.Add(m.C[old]); uv.Add(m.UV[old]);
                }
                m.T[t] = map[old];
            }
            m.V.Clear(); m.V.AddRange(v); m.N.Clear(); m.N.AddRange(nn); m.C.Clear(); m.C.AddRange(c); m.UV.Clear(); m.UV.AddRange(uv);
        }

        /// <summary>Little orbital satellite for the Lit material: body, two solar panels, a dish. About one unit wide.</summary>
        public static MeshData Satellite()
        {
            var m = new MeshData();
            Box(m, new Vector3(0f, -0.12f, 0f), new Vector3(0.24f, 0.24f, 0.34f), new Color32(225, 225, 232, 0));
            Box(m, new Vector3(-0.42f, -0.012f, 0f), new Vector3(0.5f, 0.024f, 0.26f), new Color32(70, 110, 200, 40));
            Box(m, new Vector3(0.42f, -0.012f, 0f), new Vector3(0.5f, 0.024f, 0.26f), new Color32(70, 110, 200, 40));
            MeshKit.Cylinder(m, At(new Vector3(0f, 0.12f, 0.06f), new Vector3(0.2f, 0.07f, 0.2f), new Color32(250, 250, 250, 0)), 6, 1f);
            Box(m, new Vector3(0f, 0.12f, -0.1f), new Vector3(0.05f, 0.05f, 0.05f), new Color32(255, 90, 90, 255));
            return m;
        }

        // ------------------------------------------------------------------ markers (Lit material; alpha = night glow)

        /// <summary>Faceted outline shape: 'outline' points in the XY plane, pinched to a ridge front and back.</summary>
        static MeshData Gem(Vector2[] outline, float thickness, Color32 col)
        {
            var m = new MeshData();
            var front = new Vector3(0f, 0f, thickness * 0.5f); var back = new Vector3(0f, 0f, -thickness * 0.5f);
            Vector2 centre = Vector2.zero;
            for (int i = 0; i < outline.Length; i++) centre += outline[i];
            centre /= outline.Length;
            front.x = back.x = centre.x; front.y = back.y = centre.y;
            var inside = new Vector3(centre.x, centre.y, 0f);
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 oa = outline[i], ob = outline[(i + 1) % outline.Length];
                Vector3 a = new Vector3(oa.x, oa.y, 0f), b = new Vector3(ob.x, ob.y, 0f);
                OutTri(m, a, b, front, inside, col);
                OutTri(m, a, b, back, inside, col);
            }
            return m;
        }

        /// <summary>Five-pointed star, one unit tall, centred, facing ±Z.</summary>
        public static MeshData Star()
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = (i & 1) == 0 ? 0.5f : 0.21f;
                pts[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return Gem(pts, 0.26f, new Color32(255, 255, 255, 255));
        }

        /// <summary>Heart, one unit tall, centred, facing ±Z.</summary>
        public static MeshData Heart()
        {
            const int n = 14;
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float t = i * LivingMath.TwoPi / n;
                float s = Mathf.Sin(t);
                float x = 16f * s * s * s;
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                pts[i] = new Vector2(x / 32f, (y + 2.5f) / 32f);
            }
            return Gem(pts, 0.3f, new Color32(255, 255, 255, 255));
        }

        /// <summary>Downward-pointing arrow, one unit tall, tip at y = 0.</summary>
        public static MeshData Arrow()
        {
            var m = new MeshData();
            var white = new Color32(255, 255, 255, 255);
            BoxRot(m, new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 0.55f, 0.6f), white, 1f, 180f, 0f, 0f);
            Box(m, new Vector3(0f, 0.55f, 0f), new Vector3(0.24f, 0.45f, 0.24f), white);
            return m;
        }

        /// <summary>Exclamation mark, one unit tall, bottom at y = 0.</summary>
        public static MeshData Bang()
        {
            var m = new MeshData();
            var white = new Color32(255, 255, 255, 255);
            Box(m, new Vector3(0f, 0f, 0f), new Vector3(0.2f, 0.2f, 0.2f), white);
            // Wider at the top: a flipped, half-tapered box.
            BoxRot(m, new Vector3(0f, 1f, 0f), new Vector3(0.3f, 0.68f, 0.3f), white, 0.45f, 180f, 0f, 0f);
            return m;
        }
    }
}
