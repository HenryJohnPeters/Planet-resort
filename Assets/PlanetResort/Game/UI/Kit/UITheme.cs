using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Game
{
    /// <summary>
    /// The visual identity in one place: palette, type scale, spacing and shapes. "Sunset on a toy planet":
    /// warm cream surfaces, deep navy ink, coral for the primary action, lagoon teal and sunshine yellow as
    /// accents. Everything is rounded and chunky to match the 3D style.
    /// </summary>
    public static class UITheme
    {
        // Brand palette
        public static readonly Color Ink = Hex("#1B2440");          // text, icons
        public static readonly Color InkSoft = Hex("#5B6584");      // secondary text
        public static readonly Color Cream = Hex("#FFF7E8");        // panels
        public static readonly Color Paper = Hex("#FFFDF8");        // cards on panels
        public static readonly Color Sand = Hex("#F3E6CC");         // insets, dividers
        public static readonly Color Coral = Hex("#FF7F66");        // primary action
        public static readonly Color CoralDark = Hex("#E2603F");
        public static readonly Color Teal = Hex("#2EC4B6");         // secondary action, positive
        public static readonly Color TealDark = Hex("#1F9E93");
        public static readonly Color Sun = Hex("#FFC94A");          // highlights, money, stars
        public static readonly Color SunDark = Hex("#E5A91F");
        public static readonly Color Grape = Hex("#8B6FE0");        // rare / premium
        public static readonly Color Trophy = Hex("#C9971C");       // awards, planet stars
        public static readonly Color Sky = Hex("#5AB8F0");          // info
        public static readonly Color Danger = Hex("#E5484D");
        public static readonly Color Success = Hex("#3FBF7F");
        public static readonly Color Night = Hex("#141B33");        // dark overlays, splash
        public static readonly Color Scrim = new Color(0.06f, 0.08f, 0.17f, 0.62f);
        public static readonly Color White = Color.white;
        public static readonly Color Disabled = Hex("#B9B6AE");

        // Type scale, in canvas units (1,080 across a phone's short side, so 1 unit is about 0.37 pt).
        // Small and Tiny are the floor for anything a player has to read: about 11 pt and 10 pt on a phone.
        public const int Display = 96, H1 = 64, H2 = 48, H3 = 40, Body = 34, Small = 30, Tiny = 27;
        // Spacing
        public const float U = 8f, Pad = 24f, PadSmall = 12f, PadLarge = 36f, Gap = 16f;
        /// <summary>Standard height of a control.</summary>
        public const float Touch = 104f;
        /// <summary>
        /// Smallest area a finger can hit reliably, in canvas units. On a phone the canvas is about 1,080 units
        /// across, so 120 is roughly 44 pt (Apple) or 48 dp (Android). Controls drawn smaller than this get an
        /// invisible margin that still takes the tap; see <see cref="HitArea"/>.
        /// </summary>
        public const float MinHit = PlanetResort.Core.Ergonomics.MinHit;
        public const float Radius = 36f, RadiusSmall = 20f;

        static Font regular, bold, icons;
        public static Font Regular => regular != null ? regular : (regular = LoadFont("Fonts/Fredoka-Regular"));
        public static Font Bold => bold != null ? bold : (bold = LoadFont("Fonts/Fredoka-SemiBold"));
        public static Font IconFont => icons != null ? icons : (icons = LoadFont("Fonts/MaterialIconsRound"));

        static Font LoadFont(string path)
        {
            Font f = Resources.Load<Font>(path);
            if (f == null)
            {
                Debug.LogWarning("Missing font " + path + ", falling back to the system font");
                f = Font.CreateDynamicFontFromOSFont(new[] { "Helvetica Neue", "Roboto", "Arial" }, 32);
            }
            return f;
        }

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }
        public static Color Darken(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        /// <summary>Colour used for each building category across menus, map pins and charts.</summary>
        public static Color CategoryColor(string cat)
        {
            switch (cat)
            {
                case "port": return Sky;
                case "stay": return Hex("#7C9CF5");
                case "food": return Hex("#FF9F5A");
                case "pool": return Hex("#3FC1E0");
                case "spa": return Hex("#7ED6A5");
                case "shop": return Hex("#F58FB5");
                case "night": return Grape;
                case "ride": return Coral;
                case "future": return Hex("#4FD6D0");
                case "landmark": return Sun;
                case "deco": return Hex("#E7B45A");
                case "nature": return Hex("#6CC56A");
                case "local": return Hex("#E0567A");
                default: return InkSoft;
            }
        }

        public static string CategoryIcon(string cat)
        {
            switch (cat)
            {
                case "port": return "rocket_launch";
                case "stay": return "hotel";
                case "food": return "restaurant";
                case "pool": return "pool";
                case "spa": return "spa";
                case "shop": return "shopping_bag";
                case "night": return "nightlife";
                case "ride": return "attractions";
                case "future": return "science";
                case "landmark": return "account_balance";
                case "deco": return "emoji_objects";
                case "nature": return "park";
                case "local": return "public";
                default: return "category";
            }
        }

        public static string CategoryName(string cat)
        {
            switch (cat)
            {
                case "port": return "Arrivals";
                case "stay": return "Stay";
                case "food": return "Food";
                case "pool": return "Pools";
                case "spa": return "Spas";
                case "shop": return "Shops";
                case "night": return "Nightlife";
                case "ride": return "Rides";
                case "future": return "Future Fun";
                case "landmark": return "Landmarks";
                case "deco": return "Decor";
                case "nature": return "Nature";
                case "local": return "Local";
                default: return cat;
            }
        }

        public static readonly string[] NeedIcons = { "restaurant", "celebration", "bedtime", "self_improvement", "shopping_bag" };
    }

    /// <summary>Maps Material Icons names to glyphs of the bundled icon font.</summary>
    public static class Icons
    {
        static Dictionary<string, string> map;

        static void Load()
        {
            map = new Dictionary<string, string>(2300);
            TextAsset t = Resources.Load<TextAsset>("Fonts/MaterialIconsRound.codepoints");
            if (t == null) { Debug.LogWarning("Icon codepoints missing"); return; }
            foreach (string line in t.text.Split('\n'))
            {
                int sp = line.IndexOf(' ');
                if (sp <= 0) continue;
                string hex = line.Substring(sp + 1).Trim();
                if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out int cp)) map[line.Substring(0, sp)] = char.ConvertFromUtf32(cp);
            }
        }

        public static string Glyph(string name)
        {
            if (map == null) Load();
            if (string.IsNullOrEmpty(name)) return "";
            if (map.TryGetValue(name, out string g)) return g;
            return map.TryGetValue("help_outline", out g) ? g : "?";
        }

        public static bool Exists(string name) { if (map == null) Load(); return !string.IsNullOrEmpty(name) && map.ContainsKey(name); }
    }

    /// <summary>Procedurally drawn, anti-aliased UI shapes, so the interface ships with zero texture assets.</summary>
    public static class UISprites
    {
        static readonly Dictionary<int, Sprite> rounded = new Dictionary<int, Sprite>();
        static readonly Dictionary<int, Sprite> outlines = new Dictionary<int, Sprite>();
        static Sprite circle, shadow, gradient, ring, white;

        /// <summary>9-sliced rounded rectangle. Use with Image.Type.Sliced.</summary>
        public static Sprite Rounded(float radius)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(radius), 2, 64);
            if (rounded.TryGetValue(r, out Sprite s) && s != null) return s;
            int size = r * 2 + 4;
            Texture2D t = Make(size, size, (x, y) => RoundedAlpha(x, y, size, size, r));
            s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r + 1, r + 1, r + 1, r + 1));
            rounded[r] = s;
            return s;
        }

        /// <summary>9-sliced rounded outline of the given stroke width.</summary>
        public static Sprite Outline(float radius, float stroke = 4f)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(radius), 4, 64);
            int key = r * 100 + Mathf.RoundToInt(stroke);
            if (outlines.TryGetValue(key, out Sprite s) && s != null) return s;
            int size = r * 2 + 4;
            Texture2D t = Make(size, size, (x, y) =>
            {
                float outer = RoundedAlpha(x, y, size, size, r);
                float inner = RoundedAlphaInset(x, y, size, size, r, stroke);
                return Mathf.Clamp01(outer - inner);
            });
            s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r + 1, r + 1, r + 1, r + 1));
            outlines[key] = s;
            return s;
        }

        public static Sprite Circle => circle != null ? circle : (circle = Simple(96, (x, y) =>
        {
            float d = Mathf.Sqrt((x - 47.5f) * (x - 47.5f) + (y - 47.5f) * (y - 47.5f));
            return Mathf.Clamp01(47f - d);
        }));

        public static Sprite Ring => ring != null ? ring : (ring = Simple(96, (x, y) =>
        {
            float d = Mathf.Sqrt((x - 47.5f) * (x - 47.5f) + (y - 47.5f) * (y - 47.5f));
            return Mathf.Clamp01(47f - d) * Mathf.Clamp01(d - 37f);
        }));

        /// <summary>Soft drop shadow, 9-sliced. Place behind panels, slightly larger and offset downward.</summary>
        public static Sprite Shadow
        {
            get
            {
                if (shadow != null) return shadow;
                const int size = 96, r = 40;
                Texture2D t = Make(size, size, (x, y) =>
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - 47.5f) - (47.5f - r)), dy = Mathf.Max(0f, Mathf.Abs(y - 47.5f) - (47.5f - r));
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                    float a = Mathf.Clamp01(1f - d);
                    return a * a * 0.55f;
                });
                shadow = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r + 4, r + 4, r + 4, r + 4));
                return shadow;
            }
        }

        /// <summary>Vertical gradient, transparent at the top to opaque at the bottom. Tint with Image.color.</summary>
        public static Sprite Gradient
        {
            get
            {
                if (gradient != null) return gradient;
                Texture2D t = Make(4, 64, (x, y) => 1f - y / 63f);
                gradient = Sprite.Create(t, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f));
                return gradient;
            }
        }

        public static Sprite White => white != null ? white : (white = Simple(4, (x, y) => 1f));

        static Sprite Simple(int size, System.Func<int, int, float> alpha)
        {
            Texture2D t = Make(size, size, alpha);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static Texture2D Make(int w, int h, System.Func<int, int, float> alpha)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x, y)) * 255f));
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static float RoundedAlpha(int x, int y, int w, int h, float r) => RoundedAlphaInset(x, y, w, h, r, 0f);

        static float RoundedAlphaInset(int x, int y, int w, int h, float r, float inset)
        {
            // Signed distance to a rounded box, 1px soft edge.
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;
            float hw = w * 0.5f - 1f - inset, hh = h * 0.5f - 1f - inset;
            float rr = Mathf.Max(0f, r - inset);
            float qx = Mathf.Abs(x - cx) - (hw - rr), qy = Mathf.Abs(y - cy) - (hh - rr);
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float d = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - rr;
            return Mathf.Clamp01(0.5f - d);
        }
    }
}
