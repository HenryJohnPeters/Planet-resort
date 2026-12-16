using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>How an animated part moves. Parsed once from the data's string when the model is built, so the
    /// per-frame loop in BuildingViews switches on an int rather than comparing strings.</summary>
    public enum AnimKind : byte { None, Spin, Bob, Swing, Sway, Pulse }

    public sealed class AnimPart
    {
        public MeshData mesh = new MeshData(); // vertices relative to pivot
        public Vector3 pivot, axis = Vector3.up;
        public AnimKind anim;
        public float speed, amp;

        /// <summary>The kind for a data name ("spin", "bob", ...). Unknown or empty names do not move.</summary>
        public static AnimKind Parse(string name)
        {
            switch (name)
            {
                case "spin": return AnimKind.Spin;
                case "bob": return AnimKind.Bob;
                case "swing": return AnimKind.Swing;
                case "sway": return AnimKind.Sway;
                case "pulse": return AnimKind.Pulse;
                default: return AnimKind.None;
            }
        }
    }

    public sealed class ModelData
    {
        public MeshData mesh = new MeshData();
        public List<AnimPart> anims = new List<AnimPart>();
        public float height;
    }

    /// <summary>
    /// Turns data-defined parts into meshes. Buildings are authored once and re-skinned at build time by a
    /// colour scheme (variant) and an architectural theme, which is how the game offers hundreds of looks
    /// from a small catalogue with no texture memory at all.
    /// </summary>
    public static class ModelBuilder
    {
        static readonly Dictionary<string, Color32> Named = new Dictionary<string, Color32>
        {
            { "white", new Color32(247, 243, 234, 255) }, { "dark", new Color32(58, 63, 75, 255) },
            { "water", new Color32(79, 195, 232, 255) }, { "leaf", new Color32(93, 187, 99, 255) },
            { "leafdark", new Color32(58, 148, 84, 255) }, { "sand", new Color32(240, 221, 166, 255) },
            { "glow", new Color32(255, 224, 138, 255) }, { "red", new Color32(232, 84, 84, 255) },
            { "pink", new Color32(255, 143, 177, 255) }, { "orange", new Color32(255, 159, 67, 255) },
            { "yellow", new Color32(255, 214, 92, 255) }, { "teal", new Color32(46, 196, 182, 255) },
            { "blue", new Color32(84, 140, 232, 255) }, { "purple", new Color32(155, 109, 222, 255) },
            { "grey", new Color32(160, 166, 178, 255) }, { "black", new Color32(34, 36, 44, 255) },
            // Theme-able material slots (defaults = "Classic" theme).
            { "trim", new Color32(247, 243, 234, 255) }, { "wood", new Color32(176, 122, 82, 255) },
            { "stone", new Color32(201, 196, 188, 255) }, { "metal", new Color32(170, 182, 196, 255) },
            { "glass", new Color32(150, 214, 236, 255) }, { "light", new Color32(255, 232, 160, 255) },
            // Variant slots (defaults used by non-tinted models and thumbnails).
            { "primary", new Color32(255, 247, 232, 255) }, { "secondary", new Color32(94, 196, 201, 255) },
            { "roof", new Color32(255, 127, 102, 255) }, { "accent", new Color32(255, 201, 74, 255) },
        };

        public static Color32 ResolveColor(string slot, VariantDef variant, ThemeDef theme)
        {
            if (string.IsNullOrEmpty(slot)) slot = "primary";
            if (slot[0] == '#') return Palette.Hex(slot);
            string over = null;
            if (variant != null)
            {
                switch (slot)
                {
                    case "primary": over = variant.primary; break;
                    case "secondary": over = variant.secondary; break;
                    case "roof": over = variant.roof; break;
                    case "accent": over = variant.accent; break;
                }
            }
            if (over == null && theme != null)
            {
                switch (slot)
                {
                    case "trim": over = theme.trim; break;
                    case "wood": over = theme.wood; break;
                    case "stone": over = theme.stone; break;
                    case "metal": over = theme.metal; break;
                    case "glass": over = theme.glass; break;
                    case "light": over = theme.light; break;
                }
            }
            if (!string.IsNullOrEmpty(over)) return Palette.Hex(over);
            return Named.TryGetValue(slot, out Color32 c) ? c : new Color32(255, 0, 255, 255);
        }

        public static bool IsKnownColor(string slot) => !string.IsNullOrEmpty(slot) && (slot[0] == '#' ? slot.Length == 7 : Named.ContainsKey(slot));

        static Vector3 V3(float[] a, Vector3 def) => a != null && a.Length >= 3 ? new Vector3(a[0], a[1], a[2]) : def;

        public static ModelData Build(BuildingDef def, VariantDef variant, ThemeDef theme, int level)
        {
            var model = new ModelData();
            if (!def.tint) { variant = null; theme = null; }
            var groups = new Dictionary<int, AnimPart>();

            AddParts(model, groups, def.parts, variant, theme, level, Vector3.one, 0);
            model.mesh.Bounds(out _, out Vector3 max);
            float h = Mathf.Max(0.2f, max.y);
            foreach (AnimPart a in model.anims) { a.mesh.Bounds(out _, out Vector3 amax); h = Mathf.Max(h, amax.y + a.pivot.y); }
            model.height = h;
            def.modelHeight = h;

            if (!def.IsDeco && !def.wild)
            {
                // Foundation skirt: hides any gap on uneven ground so nothing ever floats.
                var x = new MeshKit.Xf { rot = Mat3.Identity, uv = Vector2.zero };
                if (def.water)
                {
                    x.color = ResolveColor("dark", null, null);
                    x.pos = new Vector3(0, -0.35f, 0); x.scale = new Vector3(def.w + 0.15f, 0.42f, (def.IsCircle ? def.w : def.d) + 0.15f);
                }
                else
                {
                    x.color = ResolveColor("stone", variant, theme);
                    x.pos = new Vector3(0, -0.6f, 0); x.scale = new Vector3(def.w + 0.12f, 0.64f, (def.IsCircle ? def.w : def.d) + 0.12f);
                }
                x.color.a = 0;
                if (def.IsCircle) MeshKit.Cylinder(model.mesh, x, 16, 0f); else MeshKit.Box(model.mesh, x, 0f);

                if (theme != null && theme.ornaments != null)
                    AddParts(model, groups, theme.ornaments, variant, theme, level, new Vector3(def.HalfW, h, def.HalfD), 1000);
            }
            ApplyGroundOcclusion(model, h);
            return model;
        }

        /// <summary>Albedo multiplier at the very base of a model; 1 at and above the occlusion height.</summary>
        public const float GroundOcclusion = 0.7f;

        /// <summary>
        /// Darkens each model gently toward its base, as sky light would be blocked near the ground. There are no
        /// real-time shadows, and without this every building, tree and prop looked pasted onto the terrain.
        /// Baked into vertex colour once per model, so it costs nothing at run time. The height of the falloff
        /// follows the model's size, so a flower bed is not darkened as if it were the foot of a hotel.
        /// Emissive vertices (alpha > 0) are left alone so night lights stay vivid.
        /// </summary>
        static void ApplyGroundOcclusion(ModelData model, float height)
        {
            float reach = Mathf.Clamp(height * 0.3f, 0.15f, 0.6f);
            Occlude(model.mesh, 0f, reach);
            foreach (AnimPart a in model.anims) Occlude(a.mesh, a.pivot.y, reach);
        }

        static void Occlude(MeshData m, float yOffset, float reach)
        {
            for (int i = 0; i < m.C.Count; i++)
            {
                Color32 c = m.C[i];
                if (c.a != 0) continue;
                float t = Mathf.Clamp01((m.V[i].y + yOffset) / reach);
                float k = Mathf.Lerp(GroundOcclusion, 1f, t * t * (3f - 2f * t));
                if (k >= 0.999f) continue;
                m.C[i] = new Color32((byte)(c.r * k + 0.5f), (byte)(c.g * k + 0.5f), (byte)(c.b * k + 0.5f), c.a);
            }
        }

        static void AddParts(ModelData model, Dictionary<int, AnimPart> groups, PartDef[] parts, VariantDef variant, ThemeDef theme, int level, Vector3 posScale, int groupOffset)
        {
            if (parts == null) return;
            foreach (PartDef p in parts)
            {
                if (p == null || p.lvl > level) continue;
                Vector3 pos = Vector3.Scale(V3(p.p, Vector3.zero), posScale);
                Vector3 scale = V3(p.sc, Vector3.one);
                Vector3 rot = V3(p.r, Vector3.zero);
                Color32 col = ResolveColor(p.c, variant, theme);
                col.a = (byte)(Mathf.Clamp01(p.e) * 255f);
                var x = new MeshKit.Xf { pos = pos, scale = scale, rot = Mat3.Euler(rot.x, rot.y, rot.z), color = col, uv = new Vector2(Mathf.Clamp01(p.sway), 0f) };

                MeshData target = model.mesh;
                bool animated = !string.IsNullOrEmpty(p.anim) || p.g != 0;
                if (animated)
                {
                    AnimPart ap = null;
                    int key = p.g != 0 ? p.g + groupOffset : 0;
                    if (key != 0) groups.TryGetValue(key, out ap);
                    if (ap == null)
                    {
                        ap = new AnimPart { pivot = p.pv != null && p.pv.Length >= 3 ? Vector3.Scale(V3(p.pv, pos), posScale) : pos };
                        model.anims.Add(ap);
                        if (key != 0) groups[key] = ap;
                    }
                    AnimKind kind = AnimPart.Parse(p.anim);
                    if (kind != AnimKind.None && ap.anim == AnimKind.None)
                    {
                        ap.anim = kind;
                        ap.axis = V3(p.ax, Vector3.up).normalized;
                        ap.speed = p.sp != 0f ? p.sp : (kind == AnimKind.Spin ? 40f : 0.5f);
                        ap.amp = p.amp != 0f ? p.amp : (kind == AnimKind.Swing ? 18f : 0.15f);
                    }
                    x.pos = pos - ap.pivot;
                    target = ap.mesh;
                }
                MeshKit.Add(target, p.s, x, p.taper, p.n);
            }
        }
    }
}
