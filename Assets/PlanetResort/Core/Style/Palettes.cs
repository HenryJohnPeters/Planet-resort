using System;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>A colour as hue, saturation and brightness, each 0..1. What the Colour Studio's sliders edit.</summary>
    [Serializable]
    public struct Hsv
    {
        public float h, s, v;

        public Hsv(float h, float s, float v)
        {
            this.h = Wrap(h); this.s = Mathf.Clamp01(s); this.v = Mathf.Clamp01(v);
        }

        static float Wrap(float h) { h %= 1f; return h < 0f ? h + 1f : h; }

        public Color32 ToColor32()
        {
            float r, g, b;
            float hh = Wrap(h) * 6f;
            int sector = Mathf.FloorToInt(hh) % 6;
            float f = hh - Mathf.Floor(hh);
            float p = v * (1f - s), q = v * (1f - s * f), t = v * (1f - s * (1f - f));
            switch (sector)
            {
                case 0: r = v; g = t; b = p; break;
                case 1: r = q; g = v; b = p; break;
                case 2: r = p; g = v; b = t; break;
                case 3: r = p; g = q; b = v; break;
                case 4: r = t; g = p; b = v; break;
                default: r = v; g = p; b = q; break;
            }
            return new Color32((byte)Mathf.RoundToInt(r * 255f), (byte)Mathf.RoundToInt(g * 255f), (byte)Mathf.RoundToInt(b * 255f), 255);
        }

        public static Hsv FromColor32(Color32 c)
        {
            float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f;
            float max = Mathf.Max(r, Mathf.Max(g, b)), min = Mathf.Min(r, Mathf.Min(g, b));
            float d = max - min, h = 0f;
            if (d > 1e-6f)
            {
                if (max == r) h = ((g - b) / d) % 6f;
                else if (max == g) h = (b - r) / d + 2f;
                else h = (r - g) / d + 4f;
                h /= 6f;
                if (h < 0f) h += 1f;
            }
            return new Hsv(h, max <= 0f ? 0f : d / max, max);
        }

        public static Hsv FromHex(string hex) => FromColor32(Palette.Hex(hex, new Color32(255, 255, 255, 255)));

        public string ToHex() => Palettes.ToHex(ToColor32());

        public override string ToString() => "hsv(" + h.ToString("0.000") + ", " + s.ToString("0.00") + ", " + v.ToString("0.00") + ")";
    }

    /// <summary>
    /// A colour scheme the player designed in the Colour Studio. Kept with the career (not a planet), so the
    /// same house style works on every planet, and editing it repaints every building that wears it.
    /// </summary>
    [Serializable]
    public class CustomScheme
    {
        public string name;
        public string primary, secondary, roof, accent;
        /// <summary>The slot has been designed at least once (empty slots are hidden from pickers).</summary>
        public bool used;

        public string Get(int slot)
        {
            switch (slot)
            {
                case 0: return primary;
                case 1: return secondary;
                case 2: return roof;
                default: return accent;
            }
        }

        public void Set(int slot, string hex)
        {
            switch (slot)
            {
                case 0: primary = hex; break;
                case 1: secondary = hex; break;
                case 2: roof = hex; break;
                default: accent = hex; break;
            }
        }

        public CustomScheme Clone() => new CustomScheme { name = name, primary = primary, secondary = secondary, roof = roof, accent = accent, used = used };

        public void CopyFrom(VariantDef v)
        {
            if (v == null) return;
            primary = v.primary; secondary = v.secondary; roof = v.roof; accent = v.accent;
        }

        public void ApplyTo(VariantDef v)
        {
            if (v == null) return;
            v.primary = primary; v.secondary = secondary; v.roof = roof; v.accent = accent;
            if (!string.IsNullOrEmpty(name)) v.name = name;
        }

        public bool SameColours(CustomScheme o) => o != null && primary == o.primary && secondary == o.secondary && roof == o.roof && accent == o.accent;
    }

    /// <summary>
    /// Colour helpers for the Colour Studio: hex formatting, a curated swatch palette, a generator of
    /// pleasing four-colour schemes ("Inspire me") built on colour-harmony rules, and cheerful names.
    /// </summary>
    public static class Palettes
    {
        /// <summary>The four colour roles of a scheme, as the Studio labels them.</summary>
        public static readonly string[] SlotNames = { "Walls", "Trim", "Roof", "Accent" };
        public static readonly string[] SlotIcons = { "home", "border_style", "roofing", "auto_awesome" };

        public static string ToHex(Color32 c) => "#" + c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2");

        /// <summary>Normalises any accepted hex spelling to #RRGGBB upper case; null if it is not a colour.</summary>
        public static string Normalise(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return null;
            int i = hex[0] == '#' ? 1 : 0;
            if (hex.Length - i != 6) return null;
            for (int k = i; k < hex.Length; k++) if (Uri.IsHexDigit(hex[k]) == false) return null;
            return "#" + hex.Substring(i).ToUpperInvariant();
        }

        /// <summary>Relative luminance 0..1 (sRGB), for choosing readable text over a swatch.</summary>
        public static float Luminance(Color32 c)
        {
            float L(byte x) { float f = x / 255f; return f <= 0.03928f ? f / 12.92f : Mathf.Pow((f + 0.055f) / 1.055f, 2.4f); }
            return 0.2126f * L(c.r) + 0.7152f * L(c.g) + 0.0722f * L(c.b);
        }

        /// <summary>
        /// Hand-picked swatches for quick picking, in rainbow order with soft and deep versions of each family
        /// and a row of neutrals. Chosen to look good on sunny low-poly buildings.
        /// </summary>
        public static readonly string[] Swatches =
        {
            // neutrals: whitewash to charcoal
            "#FFFFFF", "#FFF7E8", "#F3E9D2", "#E8E2D6", "#C9C4BC", "#8FA3BF", "#5E6C84", "#3A3F5C", "#23263A",
            // reds and corals
            "#FFD6CF", "#FF9F8E", "#FF7F66", "#E94F4F", "#C8643C", "#9B2C2C",
            // oranges and golds
            "#FFE0B8", "#FFB26B", "#F28B50", "#FF9F1C", "#E8C36A", "#B8824A",
            // yellows
            "#FFF4B8", "#FFE066", "#FFD23F", "#F6C85F", "#F9F871", "#D4B000",
            // greens
            "#DFF5D8", "#B8FF4F", "#8BD17C", "#6BCB9A", "#3F8F6B", "#2D6A4F",
            // teals and aquas
            "#D4F6F2", "#7DE3D0", "#39E5C8", "#2EC4B6", "#4C9F9B", "#1F6F78",
            // blues
            "#DDF0FF", "#9EE7FF", "#7BC8F6", "#5AA9E6", "#2F5D9B", "#1D3557",
            // purples
            "#EDE4FF", "#C3B3FF", "#B79CF2", "#9B7EDE", "#6A4CFF", "#3B2A5E",
            // pinks
            "#FFE3EF", "#F7AEF8", "#FF7EB6", "#FF5DA2", "#C9618F", "#8E3B66",
        };

        // ------------------------------------------------------------------ Inspire me

        /// <summary>The harmony families the generator draws from, for display ("Inspired by: Pastel").</summary>
        public static readonly string[] Moods = { "Seaside", "Pastel", "Bold", "Night Luxe", "Tonal", "Tropical" };

        /// <summary>Makes a fresh, harmonious scheme. The same seed always gives the same result.</summary>
        public static CustomScheme Inspire(ref Rng rng, out int mood)
        {
            float h = rng.Value;
            float roll = rng.Value;
            mood = roll < 0.26f ? 0 : roll < 0.46f ? 1 : roll < 0.62f ? 2 : roll < 0.74f ? 3 : roll < 0.88f ? 4 : 5;
            Hsv walls, trim, roof, accent;
            switch (mood)
            {
                case 1: // Pastel: soft triad on near-white walls
                    walls = new Hsv(h, rng.Range(0.04f, 0.1f), rng.Range(0.97f, 1f));
                    roof = new Hsv(h, rng.Range(0.32f, 0.45f), rng.Range(0.9f, 0.98f));
                    trim = new Hsv(h + 1f / 3f + rng.Range(-0.04f, 0.04f), rng.Range(0.26f, 0.38f), rng.Range(0.9f, 0.98f));
                    accent = new Hsv(h + 2f / 3f + rng.Range(-0.04f, 0.04f), rng.Range(0.3f, 0.45f), 1f);
                    break;
                case 2: // Bold: saturated triad on white
                    walls = new Hsv(h, rng.Range(0f, 0.04f), rng.Range(0.97f, 1f));
                    roof = new Hsv(h, rng.Range(0.72f, 0.85f), rng.Range(0.78f, 0.9f));
                    trim = new Hsv(h + 1f / 3f, rng.Range(0.65f, 0.8f), rng.Range(0.75f, 0.88f));
                    accent = new Hsv(h + 2f / 3f, rng.Range(0.7f, 0.85f), 1f);
                    break;
                case 3: // Night Luxe: deep walls, darker roof, metallic or neon details
                    walls = new Hsv(h, rng.Range(0.28f, 0.42f), rng.Range(0.36f, 0.46f));
                    roof = new Hsv(h + rng.Range(-0.03f, 0.03f), rng.Range(0.4f, 0.55f), rng.Range(0.13f, 0.19f));
                    trim = rng.Chance(0.5f) ? new Hsv(0.12f, rng.Range(0.45f, 0.6f), rng.Range(0.85f, 0.95f)) : new Hsv(h + 0.5f, rng.Range(0.55f, 0.75f), 1f);
                    accent = new Hsv(h + rng.Range(0.4f, 0.6f), rng.Range(0.5f, 0.75f), 1f);
                    break;
                case 4: // Tonal: one family, light to deep
                    walls = new Hsv(h, rng.Range(0.06f, 0.14f), rng.Range(0.95f, 1f));
                    roof = new Hsv(h + rng.Range(-0.02f, 0.02f), rng.Range(0.55f, 0.7f), rng.Range(0.55f, 0.7f));
                    trim = new Hsv(h + rng.Range(-0.05f, 0.05f), rng.Range(0.3f, 0.45f), rng.Range(0.8f, 0.9f));
                    accent = new Hsv(h + rng.Range(0.06f, 0.12f), rng.Range(0.7f, 0.85f), 1f);
                    break;
                case 5: // Tropical: split complementary, punchy accents
                    walls = new Hsv(0.1f + rng.Range(-0.03f, 0.03f), rng.Range(0.08f, 0.16f), rng.Range(0.95f, 1f));
                    roof = new Hsv(h, rng.Range(0.6f, 0.78f), rng.Range(0.8f, 0.95f));
                    trim = new Hsv(h + 0.5f - 0.08f, rng.Range(0.55f, 0.7f), rng.Range(0.75f, 0.9f));
                    accent = new Hsv(h + 0.5f + 0.08f, rng.Range(0.65f, 0.8f), 1f);
                    break;
                default: // Seaside: complementary trim on a warm white
                    walls = new Hsv(0.09f + rng.Range(-0.03f, 0.03f), rng.Range(0.05f, 0.12f), rng.Range(0.97f, 1f));
                    roof = new Hsv(h, rng.Range(0.55f, 0.72f), rng.Range(0.82f, 0.95f));
                    trim = new Hsv(h + 0.5f + rng.Range(-0.05f, 0.05f), rng.Range(0.42f, 0.58f), rng.Range(0.72f, 0.86f));
                    accent = new Hsv(0.13f + rng.Range(-0.03f, 0.03f), rng.Range(0.6f, 0.75f), 1f);
                    break;
            }
            var s = new CustomScheme { primary = walls.ToHex(), secondary = trim.ToHex(), roof = roof.ToHex(), accent = accent.ToHex(), used = true };
            s.name = Name(ref rng, roof.h, mood == 3);
            return s;
        }

        // ------------------------------------------------------------------ names

        static readonly string[][] HueWords =
        {
            new[] { "Cherry", "Flamingo", "Ruby", "Strawberry", "Coral" },          // red
            new[] { "Mango", "Papaya", "Tangerine", "Apricot", "Peach" },           // orange
            new[] { "Lemon", "Banana", "Sunbeam", "Honey", "Pineapple" },           // yellow
            new[] { "Lime", "Pistachio", "Palm", "Kiwi", "Matcha" },                // green
            new[] { "Lagoon", "Mint", "Seafoam", "Aqua", "Reef" },                  // cyan
            new[] { "Ocean", "Cobalt", "Bluebird", "Skyline", "Tidepool" },        // blue
            new[] { "Grape", "Orchid", "Nebula", "Lavender", "Plum" },              // purple
            new[] { "Bubblegum", "Candyfloss", "Rose", "Watermelon", "Peony" },     // pink
        };
        static readonly string[] Endings = { "Fizz", "Sorbet", "Splash", "Dream", "Breeze", "Punch", "Twist", "Sundae", "Swirl", "Spritz", "Daydream", "Paradise", "Cove", "Getaway", "Parade", "Holiday" };
        static readonly string[] NightEndings = { "Nights", "Lounge", "After Dark", "Moonlight", "Velvet", "Noir", "Starlight", "Deluxe" };

        /// <summary>A cheerful name like "Mango Sorbet", chosen from the scheme's main hue.</summary>
        public static string Name(ref Rng rng, float hue, bool night = false)
        {
            float h = (hue % 1f + 1f) % 1f;
            int family = h < 0.04f || h >= 0.94f ? 0 : h < 0.11f ? 1 : h < 0.19f ? 2 : h < 0.42f ? 3 : h < 0.53f ? 4 : h < 0.7f ? 5 : h < 0.84f ? 6 : 7;
            string word = rng.Pick(HueWords[family]);
            string end = rng.Pick(night ? NightEndings : Endings);
            return word + " " + end;
        }

        /// <summary>Hue of the most colourful of a scheme's roof and trim, for naming a hand-made scheme.</summary>
        public static float MainHue(CustomScheme s)
        {
            Hsv a = Hsv.FromHex(s.roof), b = Hsv.FromHex(s.secondary);
            return a.s * a.v >= b.s * b.v ? a.h : b.h;
        }
    }
}
