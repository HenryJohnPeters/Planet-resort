using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Procedural low-poly meshes for everything alive: seven guest bodies, the hair, hats and sunglasses
    /// they can wear, the crowd impostor, birds, critters, dolphins, clouds, satellites and the floating
    /// markers. Built once from MeshKit primitives into engine-independent MeshData.
    ///
    /// Vertex format understood by the PlanetResort/Crowd shader:
    ///   colour.rgb  albedo multiplier
    ///   colour.a    tint mask: 0 = skin (_ColorB), 64 = second colour (packed in _ColorB.a), 128 = no tint
    ///               (fixed colour), 255 = clothes (_ColorA)
    ///   uv.x        limb code: 0 body, ±1 left/right leg, ±2 left/right arm (or wing)
    ///   uv.y        for limbs, distance from the limb's pivot (hip, shoulder, wing root) in model units
    /// All bodies stand with their feet at y = 0 and face +Z; a scale-1 human is 0.22 units tall.
    ///
    /// Guests are chunky, big-headed toy figures built from the same smooth cylinders and spheres as the
    /// buildings, so they belong to the same world. Accessories (<see cref="Accessory"/>) are separate meshes
    /// in the human head's space, drawn as extra instances with the guest's own matrix and animation vector:
    /// every pose in the shader is a function of the vertex position, so a hat moves exactly with the head,
    /// and only guests who wear something pay for drawing it.
    /// </summary>
    public static class LivingMeshes
    {
        public const int Human = 0, Blob = 1, Tall = 2, Floaty = 3, Bot = 4, Alien = 5, Slug = 6, BodyCount = 7;
        public const byte Skin = 0, Second = 64, Fixed = 128, Cloth = 255;

        public const int HairShort = 0, HairLong = 1, HairBun = 2, HairCurly = 3, SunHat = 4, Cap = 5, ChefHat = 6, Shades = 7, AccessoryCount = 8;

        /// <summary>How far each body drops when it sits down (roughly its leg length).</summary>
        public static readonly float[] SeatDrop = { 0.058f, 0.012f, 0.105f, 0.03f, 0.02f, 0.058f, 0.008f };

        public static int BodyIndex(string body)
        {
            switch (body)
            {
                case "blob": return Blob;
                case "tall": return Tall;
                case "floaty": return Floaty;
                case "bot": return Bot;
                case "alien": return Alien;
                case "slug": return Slug;
                default: return Human;
            }
        }

        /// <summary>Can this body wear the human hair, hats and sunglasses?</summary>
        public static bool WearsAccessories(int body) => body == Human || body == Alien;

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

        // ------------------------------------------------------------------ building blocks

        /// <summary>
        /// Smooth ellipsoid with centre 'c' and radii 'r', or only its top down to polar angle 'phiMax' (an open
        /// cap, for hair and hats that sit on a head). 'rot' turns it about its centre. The seams are offset half
        /// a side so a flat face, not a ridge, looks forward (+Z): eyes and visors sit flush on it.
        /// </summary>
        static void Ball(MeshData m, Vector3 c, Vector3 r, int sides, int rings, Color32 col, float phiMax = Mathf.PI, Mat3? rot = null)
        {
            Mat3 R = rot ?? Mat3.Identity;
            int b = m.VertexCount;
            for (int i = 0; i <= rings; i++)
            {
                float phi = phiMax * i / rings;
                float y = Mathf.Cos(phi), s = Mathf.Sin(phi);
                for (int k = 0; k <= sides; k++)
                {
                    float a = (k + 0.5f) * LivingMath.TwoPi / sides + Mathf.PI * 0.5f;
                    var u = new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s);
                    var p = new Vector3(u.x * r.x, u.y * r.y, u.z * r.z);
                    Vector3 n = new Vector3(u.x / r.x, u.y / r.y, u.z / r.z).normalized;
                    m.Add(c + R.Mul(p), R.Mul(n), col, Vector2.zero);
                }
            }
            int w = sides + 1;
            for (int i = 0; i < rings; i++)
                for (int k = 0; k < sides; k++)
                {
                    int o = b + i * w + k;
                    // Rows at the poles are single points: skip the triangles that would have no area there.
                    if (i > 0) m.Tri(o + w, o, o + 1);
                    if (i < rings - 1 || phiMax < Mathf.PI - 1e-3f) m.Tri(o + w, o + 1, o + w + 1);
                }
        }

        /// <summary>
        /// Smooth-sided tube in MeshKit's unit space (radius 0.5 at the bottom, 0.5 × (1 - taper) at the top,
        /// height 1) under 'x', with each cap only if asked for. Figures are made of parts pushed into one
        /// another, so most caps are buried and would only cost vertices.
        /// </summary>
        static void Tube(MeshData m, in MeshKit.Xf x, int sides, float taper, bool bottom, bool top)
        {
            float tr = 0.5f * (1f - Mathf.Clamp01(taper)), slope = 0.5f - tr;
            int b = m.VertexCount;
            for (int i = 0; i <= sides; i++)
            {
                float a = i * LivingMath.TwoPi / sides, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                Vector3 n = x.Nrm(new Vector3(cs, slope, sn));
                m.Add(x.P(new Vector3(cs * 0.5f, 0f, sn * 0.5f)), n, x.color, x.uv);
                m.Add(x.P(new Vector3(cs * tr, 1f, sn * tr)), n, x.color, x.uv);
            }
            for (int i = 0; i < sides; i++) { int o = b + i * 2; m.Tri(o, o + 1, o + 3); m.Tri(o, o + 3, o + 2); }
            if (bottom) Disc(m, x, sides, 0f, 0.5f, false);
            if (top && tr > 1e-4f) Disc(m, x, sides, 1f, tr, true);
        }

        static void Disc(MeshData m, in MeshKit.Xf x, int sides, float y, float r, bool up)
        {
            Vector3 n = x.Nrm(up ? Vector3.up : Vector3.down);
            int c = m.Add(x.P(new Vector3(0f, y, 0f)), n, x.color, x.uv);
            for (int i = 0; i < sides; i++)
            {
                float a = i * LivingMath.TwoPi / sides;
                m.Add(x.P(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)), n, x.color, x.uv);
            }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                if (up) m.Tri(c, c + 1 + j, c + 1 + i); else m.Tri(c, c + 1 + i, c + 1 + j);
            }
        }

        /// <summary>Upright tube from 'basePos' up 'height': radius rb at the bottom, rt (≤ rb) at the top, depth squashed by 'zs'.</summary>
        static void Cyl(MeshData m, Vector3 basePos, float rb, float rt, float height, int sides, Color32 col, bool bottom, bool top, float zs = 1f)
        {
            Tube(m, At(basePos, new Vector3(rb * 2f, height, rb * 2f * zs), col), sides, 1f - Mathf.Min(rt, rb) / rb, bottom, top);
        }

        /// <summary>Tube turned by 'rot' about 'pivot' (its base starts at 'basePos' before turning).</summary>
        static void CylAbout(MeshData m, Vector3 pivot, Mat3 rot, Vector3 basePos, float rb, float rt, float height, int sides, Color32 col, bool bottom, bool top)
        {
            MeshKit.Xf x = At(pivot + rot.Mul(basePos - pivot), new Vector3(rb * 2f, height, rb * 2f), col);
            x.rot = rot;
            Tube(m, x, sides, 1f - Mathf.Min(rt, rb) / rb, bottom, top);
        }

        /// <summary>Box turned by 'rot' about 'pivot'.</summary>
        static void BoxAbout(MeshData m, Vector3 pivot, Mat3 rot, Vector3 basePos, Vector3 size, Color32 col, float taper = 0f)
        {
            MeshKit.Xf x = At(pivot + rot.Mul(basePos - pivot), size, col);
            x.rot = rot;
            MeshKit.Box(m, x, taper);
        }

        /// <summary>
        /// One flat four-cornered face (eyes, cheeks, mouths): corners in order bottom-left, bottom-right,
        /// top-right, top-left as seen from the front. Four vertices instead of a box's twenty-four.
        /// </summary>
        static void Plate(MeshData m, Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Color32 col)
        {
            Vector3 n = Vector3.Cross(br - bl, tr - bl).normalized;
            int i = m.Add(bl, n, col, Vector2.zero); m.Add(br, n, col, Vector2.zero); m.Add(tr, n, col, Vector2.zero); m.Add(tl, n, col, Vector2.zero);
            m.Quad(i, i + 1, i + 2, i + 3);
        }

        /// <summary>Front-facing plate centred at 'c', 'w' wide and 'h' tall, its top leaning 'lean' further forward than its bottom.</summary>
        static void FacePlate(MeshData m, Vector3 c, float w, float h, float lean, Color32 col)
        {
            float x = w * 0.5f, y = h * 0.5f, z = lean * 0.5f;
            Plate(m, c + new Vector3(-x, -y, -z), c + new Vector3(x, -y, -z), c + new Vector3(x, y, z), c + new Vector3(-x, y, z), col);
        }

        /// <summary>
        /// The point at azimuth 'az' (radians from +Z toward +X) and height 'y' on the faceted surface that an
        /// unturned <see cref="Ball"/>(c, r, sides, rings) builds, and that facet's outward normal, so a face
        /// feature can lie flush on whichever facet it lands on.
        /// </summary>
        static Vector3 OnBall(Vector3 c, Vector3 r, int sides, int rings, float az, float y, out Vector3 normal)
        {
            float step = LivingMath.TwoPi / sides, ang = Mathf.PI * 0.5f - az;
            float a1 = (Mathf.Floor((ang - Mathf.PI * 0.5f) / step - 0.5f) + 0.5f) * step + Mathf.PI * 0.5f, a2 = a1 + step;
            float ringStep = Mathf.PI / rings;
            float phi = Mathf.Acos(Mathf.Clamp((y - c.y) / r.y, -1f, 1f));
            int i = Mathf.Clamp((int)(phi / ringStep), 0, rings - 1);
            float p1 = i * ringStep, p2 = p1 + ringStep;
            Vector3 q11 = BallPoint(r, a1, p1), q21 = BallPoint(r, a2, p1), q12 = BallPoint(r, a1, p2), q22 = BallPoint(r, a2, p2);
            float u = (ang - a1) / step, v = Mathf.Clamp01((y - c.y - q11.y) / (q12.y - q11.y));
            Vector3 p = Vector3.Lerp(Vector3.Lerp(q11, q21, u), Vector3.Lerp(q12, q22, u), v);
            // Use the facet's wider edge: at a pole the other one is a single point.
            Vector3 across = (q22 - q12).sqrMagnitude > (q21 - q11).sqrMagnitude ? q22 - q12 : q21 - q11;
            normal = Vector3.Cross(across, q12 - q11).normalized;
            if (Vector3.Dot(normal, p) < 0f) normal = -normal;
            return c + p;
        }

        static Vector3 BallPoint(Vector3 r, float a, float phi)
        {
            float s = Mathf.Sin(phi);
            return new Vector3(Mathf.Cos(a) * s * r.x, Mathf.Cos(phi) * r.y, Mathf.Sin(a) * s * r.z);
        }

        /// <summary>
        /// Flat features drawn on a surface at 'p' with outward normal 'n', lifted a hair off it. Every four
        /// points of 'quad' are one quad (bottom-left, bottom-right, top-right, top-left) in the surface's own
        /// right/up coordinates, as seen from outside.
        /// </summary>
        static void Decal(MeshData m, Vector3 p, Vector3 n, Color32 col, params Vector2[] quad)
        {
            Vector3 right = Vector3.Cross(Vector3.up, n).normalized, up = Vector3.Cross(n, right);
            p += n * 0.0007f;
            for (int q = 0; q + 3 < quad.Length; q += 4)
            {
                int i = m.VertexCount;
                for (int k = 0; k < 4; k++) m.Add(p + right * quad[q + k].x + up * quad[q + k].y, n, col, Vector2.zero);
                m.Quad(i, i + 1, i + 2, i + 3);
            }
        }

        /// <summary>A rounded patch (a hexagon in two quads), 'w' wide and 'h' tall: cheeks.</summary>
        static void Blush(MeshData m, Vector3 p, Vector3 n, float w, float h, Color32 col)
        {
            float x = w * 0.5f, x2 = w * 0.25f, y = h * 0.5f;
            Decal(m, p, n, col,
                new Vector2(-x2, -y), new Vector2(x2, -y), new Vector2(x, 0f), new Vector2(-x, 0f),
                new Vector2(-x, 0f), new Vector2(x, 0f), new Vector2(x2, y), new Vector2(-x2, y));
        }

        /// <summary>A half-moon smile: flat along the top, rounded below.</summary>
        static void Smile(MeshData m, Vector3 p, Vector3 n, float w, float h, Color32 col)
        {
            float x = w * 0.5f, x2 = w * 0.32f, y = h * 0.5f;
            Decal(m, p, n, col,
                new Vector2(-x2, -y * 0.1f), new Vector2(0f, -y), new Vector2(0f, y), new Vector2(-x, y),
                new Vector2(0f, -y), new Vector2(x2, -y * 0.1f), new Vector2(x, y), new Vector2(0f, y));
        }

        /// <summary>Rounded shoe: the top half of an ellipsoid on a flat sole, toe forward.</summary>
        static void Shoe(MeshData m, Vector3 c, Vector3 r, Color32 col)
        {
            Ball(m, c, r, 6, 2, col, Mathf.PI * 0.5f);
            Disc(m, At(c, new Vector3(r.x * 1.9f, 1f, r.z * 1.9f), col), 6, 0f, 0.5f, false);
        }

        /// <summary>'a' applied after 'b'.</summary>
        static Mat3 Compose(Mat3 a, Mat3 b) => new Mat3 { c0 = a.Mul(b.c0), c1 = a.Mul(b.c1), c2 = a.Mul(b.c2) };

        /// <summary>Marks every vertex added since 'start' as part of a limb swinging from height 'pivotY'.</summary>
        static void Limbify(MeshData m, int start, float code, float pivotY)
        {
            for (int i = start; i < m.VertexCount; i++) m.UV[i] = new Vector2(code, Mathf.Max(0f, pivotY - m.V[i].y));
        }

        // ------------------------------------------------------------------ guest bodies

        // The human (and alien) figure: short legs, a pear-shaped shirt, short sleeves and a big round head.
        const float HipY = 0.062f, ShoulderY = 0.122f;
        static readonly Vector3 HeadC = new Vector3(0f, 0.171f, 0f), HeadR = new Vector3(0.047f, 0.045f, 0.044f);
        static readonly Color32 EyeDark = new Color32(38, 40, 52, Fixed);

        public static MeshData Body(int kind)
        {
            switch (kind)
            {
                case Blob: return BuildBlob();
                case Tall: return BuildTall();
                case Floaty: return BuildFloaty();
                case Bot: return BuildBot();
                case Alien: return BuildAlien();
                case Slug: return BuildSlug();
                default: return BuildHuman();
            }
        }

        /// <summary>
        /// Bodies that look silly tipped over (the shader lays sleepers flat and tilts swimmers forward):
        /// a slug would stand on its tail and a Gloopling would dive out of its rubber ring.
        /// <see cref="CrowdRenderer"/> shows them idling instead, which in the sea means bobbing upright.
        /// </summary>
        public static bool StaysUpright(int body) => body == Blob || body == Slug;

        static void HumanFigure(MeshData m, float eyeH, bool blush)
        {
            Color32 skin = C(255, 255, 255, Skin), shirt = C(255, 255, 255, Cloth), shorts = C(255, 255, 255, Second), shoe = C(246, 244, 238, Fixed);
            for (int s = -1; s <= 1; s += 2)
            {
                int start = m.VertexCount;
                float x = 0.018f * s;
                Cyl(m, new Vector3(x, 0.006f, 0f), 0.0125f, 0.0125f, HipY - 0.006f, 6, skin, false, false);
                Cyl(m, new Vector3(x, 0.034f, 0f), 0.0165f, 0.016f, HipY - 0.034f, 6, shorts, true, false);
                // Chunky rounded sneakers, toes forward.
                Shoe(m, new Vector3(x, 0f, 0.006f), new Vector3(0.0135f, 0.0155f, 0.0205f), shoe);
                Limbify(m, start, s, HipY);
            }
            Cyl(m, new Vector3(0f, 0.046f, 0f), 0.038f, 0.037f, 0.032f, 8, shorts, true, false, 0.84f);
            Cyl(m, new Vector3(0f, 0.074f, 0f), 0.04f, 0.031f, 0.058f, 8, shirt, false, true, 0.82f);
            for (int s = -1; s <= 1; s += 2)
            {
                int start = m.VertexCount;
                float x = 0.045f * s;
                Cyl(m, new Vector3(x, 0.099f, 0f), 0.0135f, 0.0125f, ShoulderY - 0.099f, 6, shirt, true, true);
                Cyl(m, new Vector3(x, 0.072f, 0f), 0.0105f, 0.0105f, 0.029f, 6, skin, false, false);
                // Round toy hands.
                Ball(m, new Vector3(x + 0.001f * s, 0.067f, 0.002f), new Vector3(0.0125f, 0.0125f, 0.0125f), 6, 3, skin);
                Limbify(m, start, 2f * s, ShoulderY);
            }
            Ball(m, HeadC, HeadR, 8, 6, skin);
            // The head's front face bends back below the middle ring, so the eyes lean with it.
            for (int s = -1; s <= 1; s += 2)
                FacePlate(m, new Vector3(0.0155f * s, 0.1655f, 0.0403f), 0.0095f, eyeH, 0.003f, EyeDark);
            // A small smile, and rosy cheeks: a skin-tinted patch, so it suits every skin tone.
            Vector3 n;
            Vector3 mouth = OnBall(HeadC, HeadR, 8, 6, 0f, 0.1505f, out n);
            Smile(m, mouth, n, 0.0125f, 0.0052f, C(96, 44, 52, Fixed));
            if (blush)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 cheek = OnBall(HeadC, HeadR, 8, 6, 0.66f * s, 0.1535f, out n);
                    Blush(m, cheek, n, 0.0105f, 0.0068f, C(255, 166, 156, Skin));
                }
        }

        static MeshData BuildHuman()
        {
            var m = new MeshData();
            HumanFigure(m, 0.015f, true);
            return m;
        }

        /// <summary>Zorblaxian: the human figure with bobbing antennae and bigger eyes, and no hair.</summary>
        static MeshData BuildAlien()
        {
            var m = new MeshData();
            HumanFigure(m, 0.019f, false);
            Color32 stalk = C(225, 225, 225, Skin), bobble = C(255, 255, 255, Skin);
            for (int s = -1; s <= 1; s += 2)
            {
                Mat3 lean = Mat3.Euler(-8f, 0f, -24f * s);
                Vector3 root = new Vector3(0.017f * s, 0.205f, -0.004f);
                CylAbout(m, root, lean, root, 0.0045f, 0.0035f, 0.042f, 5, stalk, false, false);
                Ball(m, root + lean.Mul(new Vector3(0f, 0.045f, 0f)), new Vector3(0.012f, 0.012f, 0.012f), 6, 4, bobble);
            }
            return m;
        }

        /// <summary>Gloopling: a wobbly jelly drop with one big eye, a grin and a rubber ring in the clothes colour.</summary>
        static MeshData BuildBlob()
        {
            var m = new MeshData();
            Color32 body = C(255, 255, 255, Skin), mitt = C(225, 225, 225, Skin), ring = C(255, 255, 255, Cloth);
            int start = m.VertexCount;
            Ball(m, new Vector3(0f, 0.068f, 0f), new Vector3(0.082f, 0.074f, 0.078f), 10, 7, body);
            // Flatten the underside so it sits on the ground like a dropped jelly.
            for (int i = start; i < m.VertexCount; i++)
            {
                Vector3 p = m.V[i];
                if (p.y < 0.016f) { p.y = 0.016f - (0.016f - p.y) * 0.25f; m.V[i] = p; }
            }
            Ball(m, new Vector3(0f, 0.094f, 0.066f), new Vector3(0.03f, 0.031f, 0.014f), 8, 5, C(252, 252, 250, Fixed));
            Ball(m, new Vector3(0f, 0.096f, 0.077f), new Vector3(0.014f, 0.016f, 0.0065f), 6, 3, EyeDark);
            FacePlate(m, new Vector3(0.0055f, 0.1025f, 0.0845f), 0.0055f, 0.0055f, 0.002f, C(255, 255, 255, Fixed));
            Plate(m, new Vector3(-0.008f, 0.046f, 0.0755f), new Vector3(0.008f, 0.046f, 0.0755f), new Vector3(0.017f, 0.054f, 0.0745f), new Vector3(-0.017f, 0.054f, 0.0745f), C(70, 40, 52, Fixed));
            MeshKit.Torus(m, At(new Vector3(0f, 0.012f, 0f), new Vector3(0.2f, 0.034f, 0.2f), ring), 11);
            Limb(m, -1f, true, new Vector3(-0.08f, 0.082f, 0f), new Vector3(0.03f, 0.05f, 0.03f), mitt, true);
            Limb(m, 1f, true, new Vector3(0.08f, 0.082f, 0f), new Vector3(0.03f, 0.05f, 0.03f), mitt, true);
            return m;
        }

        /// <summary>Loftian: long legs in pale linen, a slim coat, a long neck and an egg head tipped back, nose in the air.</summary>
        static MeshData BuildTall()
        {
            var m = new MeshData();
            Color32 skin = C(255, 255, 255, Skin), coat = C(255, 255, 255, Cloth), linen = C(255, 255, 255, Second), shoe = C(70, 62, 72, Fixed), gold = C(255, 214, 92, Fixed);
            const float hip = 0.108f, shoulder = 0.186f;
            for (int s = -1; s <= 1; s += 2)
            {
                int start = m.VertexCount;
                Cyl(m, new Vector3(0.014f * s, 0.008f, 0f), 0.0105f, 0.0095f, hip - 0.008f, 6, linen, false, false);
                Box(m, new Vector3(0.014f * s, 0f, 0.006f), new Vector3(0.02f, 0.01f, 0.034f), shoe);
                Limbify(m, start, s, hip);
            }
            Cyl(m, new Vector3(0f, 0.082f, 0f), 0.036f, 0.031f, 0.045f, 8, coat, true, false, 0.8f);
            Cyl(m, new Vector3(0f, 0.11f, 0f), 0.031f, 0.026f, shoulder - 0.104f, 8, coat, false, true, 0.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                int start = m.VertexCount;
                Cyl(m, new Vector3(0.036f * s, 0.118f, 0f), 0.009f, 0.008f, shoulder - 0.118f, 6, coat, false, true);
                Cyl(m, new Vector3(0.036f * s, 0.104f, 0f), 0.007f, 0.007f, 0.016f, 5, skin, true, false);
                Limbify(m, start, 2f * s, shoulder);
            }
            Cyl(m, new Vector3(0f, 0.18f, 0f), 0.009f, 0.008f, 0.034f, 6, skin, false, false);
            Mat3 snoot = Mat3.Euler(-16f, 0f, 0f);
            Vector3 hc = new Vector3(0f, 0.236f, 0.002f);
            Ball(m, hc, new Vector3(0.027f, 0.04f, 0.029f), 8, 6, skin, Mathf.PI, snoot);
            // Half-closed eyes, a nose pointed at the sky and a little gold crest.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 e = hc + snoot.Mul(new Vector3(0.0105f * s, -0.001f, 0.0272f));
                Plate(m, e + snoot.Mul(new Vector3(-0.0045f, -0.0022f, 0f)), e + snoot.Mul(new Vector3(0.0045f, -0.0022f, 0f)),
                      e + snoot.Mul(new Vector3(0.0045f, 0.0022f, 0f)), e + snoot.Mul(new Vector3(-0.0045f, 0.0022f, 0f)), EyeDark);
            }
            Vector3 nose = hc + snoot.Mul(new Vector3(0f, -0.012f, 0.024f));
            BoxAbout(m, nose, Compose(snoot, Mat3.Euler(58f, 0f, 0f)), nose, new Vector3(0.009f, 0.02f, 0.009f), skin, 1f);
            Ball(m, hc + snoot.Mul(new Vector3(0f, 0.044f, 0f)), new Vector3(0.008f, 0.01f, 0.008f), 5, 3, gold);
            return m;
        }

        /// <summary>Nimboid: a giddy balloon with rosy cheeks, trailing ribbons and a propeller beanie in the clothes colour.</summary>
        static MeshData BuildFloaty()
        {
            var m = new MeshData();
            Color32 skin = C(255, 255, 255, Skin), pale = C(228, 228, 236, Skin), beanie = C(255, 255, 255, Cloth);
            Vector3 c = new Vector3(0f, 0.128f, 0f);
            Ball(m, c, new Vector3(0.068f, 0.066f, 0.066f), 10, 7, skin);
            BoxRot(m, new Vector3(0f, 0.066f, 0f), new Vector3(0.026f, 0.018f, 0.026f), pale, 0.55f, 180f, 0f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                Ball(m, new Vector3(0.022f * s, 0.136f, 0.0585f), new Vector3(0.008f, 0.012f, 0.006f), 6, 3, EyeDark);
                Ball(m, new Vector3(0.04f * s, 0.116f, 0.05f), new Vector3(0.011f, 0.007f, 0.006f), 6, 3, C(255, 140, 160, Fixed));
            }
            Ball(m, new Vector3(0f, 0.108f, 0.0605f), new Vector3(0.008f, 0.009f, 0.005f), 6, 3, C(90, 44, 60, Fixed));
            // Ribbons hang like legs and swing when it bobs along; stubby fins wave like arms.
            Limb(m, -1f, false, new Vector3(-0.012f, 0.066f, 0f), new Vector3(0.012f, 0.066f, 0.01f), pale, true);
            Limb(m, 1f, false, new Vector3(0.012f, 0.066f, 0f), new Vector3(0.012f, 0.066f, 0.01f), pale, true);
            Limb(m, -1f, true, new Vector3(-0.064f, 0.118f, 0f), new Vector3(0.022f, 0.04f, 0.018f), pale, true);
            Limb(m, 1f, true, new Vector3(0.064f, 0.118f, 0f), new Vector3(0.022f, 0.04f, 0.018f), pale, true);
            Ball(m, new Vector3(0f, 0.168f, -0.004f), new Vector3(0.052f, 0.034f, 0.052f), 8, 3, beanie, 1.45f, Mat3.Euler(-12f, 0f, 0f));
            Cyl(m, new Vector3(0f, 0.198f, -0.01f), 0.004f, 0.004f, 0.016f, 5, C(80, 84, 96, Fixed), false, false);
            BoxRot(m, new Vector3(0f, 0.213f, -0.01f), new Vector3(0.07f, 0.004f, 0.014f), C(255, 214, 80, Fixed), 0f, 0f, 30f, 0f);
            BoxRot(m, new Vector3(0f, 0.213f, -0.01f), new Vector3(0.014f, 0.004f, 0.07f), C(240, 96, 96, Fixed), 0f, 0f, 30f, 0f);
            return m;
        }

        /// <summary>Holibot: a round toy robot on legally mandated leave, holiday shirt included.</summary>
        static MeshData BuildBot()
        {
            var m = new MeshData();
            Color32 shell = C(255, 255, 255, Skin), shirt = C(255, 255, 255, Cloth), dark = C(58, 63, 75, Fixed), metal = C(176, 188, 202, Fixed), lamp = C(120, 236, 255, Fixed);
            Cyl(m, new Vector3(0f, 0f, 0f), 0.04f, 0.036f, 0.026f, 10, dark, false, false);
            Cyl(m, new Vector3(0f, 0.022f, 0f), 0.044f, 0.04f, 0.03f, 10, shell, false, false, 0.9f);
            Cyl(m, new Vector3(0f, 0.05f, 0f), 0.046f, 0.04f, 0.052f, 10, shirt, false, true, 0.9f);
            Cyl(m, new Vector3(0f, 0.1f, 0f), 0.012f, 0.012f, 0.014f, 6, metal, false, false);
            Ball(m, new Vector3(0f, 0.146f, 0f), new Vector3(0.05f, 0.04f, 0.044f), 8, 6, shell);
            Ball(m, new Vector3(0f, 0.146f, 0.03f), new Vector3(0.036f, 0.022f, 0.016f), 8, 4, dark);
            for (int s = -1; s <= 1; s += 2)
                FacePlate(m, new Vector3(0.014f * s, 0.148f, 0.0465f), 0.011f, 0.013f, 0f, lamp);
            Cyl(m, new Vector3(0f, 0.18f, 0f), 0.003f, 0.003f, 0.028f, 5, metal, false, false);
            Ball(m, new Vector3(0f, 0.212f, 0f), new Vector3(0.011f, 0.011f, 0.011f), 5, 3, C(240, 84, 84, Fixed));
            for (int s = -1; s <= 1; s += 2)
            {
                int start = m.VertexCount;
                Cyl(m, new Vector3(0.056f * s, 0.05f, 0f), 0.009f, 0.009f, 0.048f, 6, metal, false, true);
                Ball(m, new Vector3(0.056f * s, 0.046f, 0f), new Vector3(0.013f, 0.012f, 0.013f), 6, 4, shell);
                Limbify(m, start, 2f * s, 0.098f);
            }
            return m;
        }

        /// <summary>Slugarch: a long, slow aristocrat of a slug with eye stalks, a top hat and a bow tie.</summary>
        static MeshData BuildSlug()
        {
            var m = new MeshData();
            Color32 skin = C(255, 255, 255, Skin), silk = C(255, 255, 255, Cloth), hat = C(48, 46, 58, Fixed);
            int start = m.VertexCount;
            Ball(m, new Vector3(0f, 0.032f, -0.03f), new Vector3(0.052f, 0.036f, 0.1f), 10, 5, skin);
            for (int i = start; i < m.VertexCount; i++)
            {
                Vector3 p = m.V[i];
                if (p.y < 0.008f) { p.y = 0.008f - (0.008f - p.y) * 0.2f; m.V[i] = p; }
            }
            Ball(m, new Vector3(0f, 0.07f, 0.046f), new Vector3(0.044f, 0.05f, 0.042f), 8, 6, skin);
            for (int s = -1; s <= 1; s += 2)
            {
                Mat3 lean = Mat3.Euler(14f, 0f, -18f * s);
                Vector3 root = new Vector3(0.016f * s, 0.1f, 0.072f);
                CylAbout(m, root, lean, root, 0.006f, 0.005f, 0.048f, 5, skin, false, false);
                Vector3 tip = root + lean.Mul(new Vector3(0f, 0.05f, 0f));
                Ball(m, tip, new Vector3(0.013f, 0.013f, 0.013f), 6, 4, C(250, 250, 248, Fixed));
                FacePlate(m, tip + new Vector3(0f, 0f, 0.0125f), 0.009f, 0.009f, 0f, EyeDark);
            }
            Cyl(m, new Vector3(0f, 0.106f, 0.02f), 0.044f, 0.044f, 0.004f, 10, hat, true, true);
            Cyl(m, new Vector3(0f, 0.109f, 0.02f), 0.028f, 0.028f, 0.012f, 8, silk, false, false);
            Cyl(m, new Vector3(0f, 0.121f, 0.02f), 0.028f, 0.027f, 0.04f, 8, hat, false, true);
            // Bow tie: two wedges meeting in the middle.
            for (int s = -1; s <= 1; s += 2)
                BoxRot(m, new Vector3(0.017f * s, 0.042f, 0.088f), new Vector3(0.024f, 0.017f, 0.01f), silk, 0.8f, 0f, 0f, 90f * s);
            return m;
        }

        // ------------------------------------------------------------------ accessories (human head space)

        /// <summary>Hair, hats and sunglasses for the human and alien figure. Tinted by the instance's clothes colour.</summary>
        public static MeshData Accessory(int kind)
        {
            var m = new MeshData();
            Color32 tint = C(255, 255, 255, Cloth), straw = C(240, 214, 152, Fixed), white = C(250, 250, 248, Fixed);
            Mat3 back = Mat3.Euler(-21f, 0f, 0f);
            Vector3 hairC = HeadC + new Vector3(0f, 0.001f, -0.003f), hairR = new Vector3(0.0505f, 0.049f, 0.049f);
            switch (kind)
            {
                case HairShort:
                    Ball(m, hairC, hairR, 8, 4, tint, 1.64f, back);
                    break;
                case HairLong:
                    Ball(m, hairC, hairR, 8, 4, tint, 1.64f, back);
                    Ball(m, HeadC + new Vector3(0f, -0.022f, -0.022f), new Vector3(0.05f, 0.046f, 0.03f), 8, 4, tint);
                    break;
                case HairBun:
                    Ball(m, hairC, hairR, 8, 4, tint, 1.64f, back);
                    Ball(m, HeadC + new Vector3(0f, 0.05f, -0.024f), new Vector3(0.022f, 0.02f, 0.022f), 7, 4, tint);
                    break;
                case HairCurly:
                    Ball(m, HeadC + new Vector3(0f, 0.006f, -0.006f), new Vector3(0.058f, 0.056f, 0.056f), 9, 4, tint, 1.7f, Mat3.Euler(-26f, 0f, 0f));
                    break;
                case SunHat:
                {
                    Mat3 tilt = Mat3.Euler(-9f, 0f, 0f);
                    CylAbout(m, HeadC, tilt, HeadC + new Vector3(0f, 0.016f, 0f), 0.082f, 0.08f, 0.006f, 12, straw, true, true);
                    CylAbout(m, HeadC, tilt, HeadC + new Vector3(0f, 0.021f, 0f), 0.0505f, 0.05f, 0.011f, 9, tint, false, false);
                    CylAbout(m, HeadC, tilt, HeadC + new Vector3(0f, 0.032f, 0f), 0.05f, 0.042f, 0.026f, 9, straw, false, true);
                    break;
                }
                case Cap:
                {
                    Ball(m, HeadC + new Vector3(0f, 0.004f, -0.002f), new Vector3(0.0535f, 0.052f, 0.052f), 8, 4, tint, 1.32f, Mat3.Euler(-10f, 0f, 0f));
                    Mat3 peak = Mat3.Euler(10f, 0f, 0f);
                    Vector3 at = HeadC + new Vector3(0f, 0.022f, 0.046f);
                    BoxAbout(m, at, peak, at, new Vector3(0.06f, 0.005f, 0.05f), C(228, 228, 228, Cloth));
                    break;
                }
                case ChefHat:
                    Cyl(m, HeadC + new Vector3(0f, 0.02f, 0f), 0.046f, 0.045f, 0.044f, 9, white, true, false);
                    Ball(m, HeadC + new Vector3(0f, 0.072f, 0f), new Vector3(0.056f, 0.03f, 0.054f), 9, 4, white);
                    break;
                case Shades:
                {
                    // Wrap-arounds: a front lens across the face's flat front and two that follow its sides back.
                    Color32 lens = C(34, 36, 46, Fixed);
                    Box(m, new Vector3(0f, 0.157f, 0.0405f), new Vector3(0.038f, 0.017f, 0.006f), lens);
                    for (int s = -1; s <= 1; s += 2)
                        BoxRot(m, new Vector3(0.0305f * s, 0.157f, 0.0305f), new Vector3(0.028f, 0.017f, 0.006f), lens, 0f, 0f, 43f * s, 0f);
                    break;
                }
            }
            return m;
        }

        /// <summary>
        /// Distant guests: a three-sided body in the clothes colour with a three-sided head in the skin
        /// colour, big-headed like the full figures. Nine triangles, and still reads as "a person in a bright
        /// shirt" from orbit.
        /// </summary>
        public static MeshData Impostor()
        {
            var m = new MeshData();
            Color32 body = C(255, 255, 255, Cloth), head = C(255, 255, 255, Skin);
            const float r0 = 0.052f, r1 = 0.04f, y1 = 0.13f, y2 = 0.222f;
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
                // Head: wider than the shoulders, like the big-headed figures, so it catches the light.
                Vector3 hi = new Vector3(t[i].x * 1.4f, y1, t[i].z * 1.4f), hj = new Vector3(t[j].x * 1.4f, y1, t[j].z * 1.4f);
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
