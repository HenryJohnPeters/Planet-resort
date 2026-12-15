using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetResort.Game
{
    /// <summary>
    /// The Planet Resort logo, drawn entirely from kit shapes so it stays sharp at any size and needs no
    /// texture: a little lagoon planet with two islands, a beach umbrella planted on top and a tourist
    /// rocket circling on a golden orbit, above the two-tone wordmark. Shared by the splash, the main menu,
    /// the loading screen and postcards.
    /// </summary>
    public sealed class BrandLogo : MonoBehaviour
    {
        const float RingTilt = -16f;
        const float EmblemHeight = 1.5f; // in planet diameters: room for the umbrella above and the orbit below
        const float RingWidth = 1.9f, RingHeight = 0.6f, RingStroke = 0.875f; // in planet diameters; stroke centre as a fraction of the radius
        static readonly Color Lagoon = UITheme.Teal;
        static readonly Color Beach = UITheme.Hex("#F6E4AE");
        static readonly Color Meadow = UITheme.Hex("#8FD06A");

        public RectTransform Rt => (RectTransform)transform;
        /// <summary>Design size of the whole logo (emblem plus wordmark).</summary>
        public Vector2 Size { get; private set; }
        /// <summary>Gentle idle bob of the emblem.</summary>
        public bool Bob = true;

        float diameter;
        RectTransform emblem, rocketBack, rocketFront;
        Vector2 emblemHome, planetCentre;
        float orbit = 5.5f;
        LetterPop[] words;
        float introTime, introLength;
        bool introRunning;

        /// <param name="diameter">Diameter of the planet in canvas units; everything else scales from it.</param>
        public static BrandLogo Create(Transform parent, float diameter, bool wordmark = true, string tagline = null, bool onDark = true)
        {
            RectTransform rt = UI.Rect("Brand Logo", parent);
            var logo = rt.gameObject.AddComponent<BrandLogo>();
            logo.Build(diameter, wordmark, tagline, onDark);
            return logo;
        }

        void Build(float d, bool wordmark, string tagline, bool onDark)
        {
            diameter = d;
            float fontSize = Mathf.Round(d * 0.42f);
            float emblemHeight = d * EmblemHeight;
            float wordsHeight = wordmark ? fontSize * 1.25f + (string.IsNullOrEmpty(tagline) ? 0f : fontSize * 0.46f) : 0f;
            Size = new Vector2(Mathf.Max(d * 2f, wordmark ? fontSize * 7.4f : 0f), emblemHeight + wordsHeight);
            Rt.sizeDelta = Size;
            Rt.Size(Size.x, Size.y);

            emblem = BuildEmblem(Rt, d, out planetCentre, out rocketBack, out rocketFront);
            emblem.Pin(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(d * 2f, emblemHeight));
            emblemHome = emblem.anchoredPosition;
            PlaceRocket(rocketBack, rocketFront, d, planetCentre, orbit);

            if (!wordmark) return;
            RectTransform block = UI.VStack(Rt, "Words", 0f, 0f, TextAnchor.UpperCenter, false);
            block.anchorMin = block.anchorMax = new Vector2(0.5f, 0f); block.pivot = new Vector2(0.5f, 0f);
            block.anchoredPosition = Vector2.zero;
            block.Fit(true, true);
            RectTransform row = UI.HStack(block, "Wordmark", fontSize * 0.26f, 0f, TextAnchor.MiddleCenter);
            Text planet = ShellKit.FixedText(row, "Planet", fontSize, onDark ? UITheme.Cream : UITheme.Ink, true);
            Text resort = ShellKit.FixedText(row, "Resort", fontSize, UITheme.Coral, true);
            words = new[] { planet.gameObject.AddComponent<LetterPop>(), resort.gameObject.AddComponent<LetterPop>() };
            words[1].Delay = 6 * words[0].Stagger;
            introLength = 12 * words[0].Stagger + words[0].Duration + 0.05f;
            if (onDark)
            {
                ShellKit.Shadowed(planet, Mathf.Max(2f, fontSize * 0.05f));
                ShellKit.Shadowed(resort, Mathf.Max(2f, fontSize * 0.05f));
            }
            if (!string.IsNullOrEmpty(tagline))
            {
                Text tag = ShellKit.FixedText(block, tagline, fontSize * 0.3f, onDark ? UITheme.WithAlpha(UITheme.Cream, 0.82f) : UITheme.InkSoft, false);
                if (onDark) ShellKit.Shadowed(tag, 2f);
            }
        }

        /// <summary>Compact one-line version: tiny emblem followed by the name. Shrink-wraps; pin it wherever it is needed.</summary>
        public static RectTransform Wordmark(Transform parent, float textSize, bool onDark = true)
        {
            RectTransform row = UI.HStack(parent, "Wordmark", textSize * 0.2f, 0f, TextAnchor.MiddleCenter);
            float d = textSize * 0.9f;
            RectTransform holder = UI.Rect("Mark", row);
            holder.Size(d * 1.9f, d * EmblemHeight);
            RectTransform mark = BuildEmblem(holder, d, out Vector2 centre, out RectTransform back, out RectTransform front);
            var half = new Vector2(0.5f, 0.5f);
            mark.Pin(half, half, Vector2.zero, new Vector2(d * 2f, d * EmblemHeight));
            PlaceRocket(back, front, d, centre, 5.5f);
            Text planet = ShellKit.FixedText(row, "Planet", textSize, onDark ? UITheme.White : UITheme.Ink, true);
            Text resort = ShellKit.FixedText(row, "Resort", textSize, UITheme.Coral, true);
            if (onDark) { ShellKit.Shadowed(planet, 2f, 0.7f); ShellKit.Shadowed(resort, 2f, 0.7f); }
            row.Fit(true, true);
            return row;
        }

        // ------------------------------------------------------------------ emblem

        static Image Shape(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size, float rotation = 0f)
        {
            Image img = UI.Image(parent, name, sprite, color);
            var half = new Vector2(0.5f, 0.5f);
            img.rectTransform.Pin(half, half, position, size);
            if (rotation != 0f) img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            return img;
        }

        static RectTransform Glyph(Transform parent, string icon, float size, Color color, Vector2 position, float rotation = 0f)
        {
            Text t = UI.Icon(parent, icon, Mathf.Max(8, Mathf.RoundToInt(size)), color);
            var half = new Vector2(0.5f, 0.5f);
            t.rectTransform.Pin(half, half, position, new Vector2(size, size));
            if (rotation != 0f) t.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            return t.rectTransform;
        }

        static RectTransform BuildEmblem(Transform parent, float d, out Vector2 centre, out RectTransform rocketBack, out RectTransform rocketFront)
        {
            RectTransform e = UI.Rect("Emblem", parent);
            e.sizeDelta = new Vector2(d * 2f, d * EmblemHeight);
            Vector2 c = centre = new Vector2(0f, -d * 0.16f);
            var ringSize = new Vector2(d * RingWidth, d * RingHeight);

            Shape(e, "Glow", UISprites.Circle, UITheme.WithAlpha(Lagoon, 0.10f), c, new Vector2(d * 1.5f, d * 1.5f));
            Shape(e, "Glow Inner", UISprites.Circle, UITheme.WithAlpha(Lagoon, 0.14f), c, new Vector2(d * 1.24f, d * 1.24f));
            // Far half of the orbit, then everything that sits behind the planet's edge.
            Shape(e, "Orbit Back", UISprites.Ring, UITheme.SunDark, c, ringSize, RingTilt);
            rocketBack = Glyph(e, "rocket", d * 0.24f, UITheme.Cream, c);
            Glyph(e, "beach_access", d * 0.52f, UITheme.Coral, c + new Vector2(d * 0.04f, d * 0.62f), -10f);

            Shape(e, "Sea", UISprites.Circle, Lagoon, c, new Vector2(d, d));
            Shape(e, "Shallows", UISprites.Circle, UITheme.WithAlpha(UITheme.White, 0.10f), c + new Vector2(-d * 0.06f, d * 0.06f), new Vector2(d * 0.8f, d * 0.8f));
            Shape(e, "Island Sand", UISprites.Circle, Beach, c + new Vector2(-d * 0.14f, d * 0.10f), new Vector2(d * 0.42f, d * 0.30f), 20f);
            Shape(e, "Island Green", UISprites.Circle, Meadow, c + new Vector2(-d * 0.15f, d * 0.115f), new Vector2(d * 0.29f, d * 0.19f), 20f);
            Shape(e, "Islet Sand", UISprites.Circle, Beach, c + new Vector2(d * 0.17f, -d * 0.17f), new Vector2(d * 0.26f, d * 0.18f), -12f);
            Shape(e, "Islet Green", UISprites.Circle, Meadow, c + new Vector2(d * 0.175f, -d * 0.16f), new Vector2(d * 0.16f, d * 0.10f), -12f);
            Shape(e, "Sandbar", UISprites.Circle, Beach, c + new Vector2(d * 0.21f, d * 0.2f), new Vector2(d * 0.09f, d * 0.07f));
            Shape(e, "Shine", UISprites.Circle, UITheme.WithAlpha(UITheme.White, 0.26f), c + new Vector2(-d * 0.2f, d * 0.27f), new Vector2(d * 0.2f, d * 0.09f), 35f);
            Image shade = Shape(e, "Shade", UISprites.Ring, UITheme.WithAlpha(UITheme.Night, 0.2f), c, new Vector2(d, d));
            shade.type = Image.Type.Filled; shade.fillMethod = Image.FillMethod.Radial360;
            shade.fillOrigin = (int)Image.Origin360.Bottom; shade.fillClockwise = false; shade.fillAmount = 0.42f;
            shade.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -28f);

            // Near half of the orbit crosses in front of the planet.
            Image front = Shape(e, "Orbit Front", UISprites.Ring, UITheme.Sun, c, ringSize, RingTilt);
            front.type = Image.Type.Filled; front.fillMethod = Image.FillMethod.Vertical;
            front.fillOrigin = (int)Image.OriginVertical.Bottom; front.fillAmount = 0.5f;
            rocketFront = Glyph(e, "rocket", d * 0.24f, UITheme.White, c);
            return e;
        }

        /// <summary>Puts the rocket at angle t (radians) on the tilted orbit, in front of or behind the planet as appropriate.</summary>
        static void PlaceRocket(RectTransform back, RectTransform front, float d, Vector2 centre, float t)
        {
            float a = d * RingWidth * 0.5f * RingStroke, b = d * RingHeight * 0.5f * RingStroke;
            float cos = Mathf.Cos(t), sin = Mathf.Sin(t);
            Quaternion tilt = Quaternion.Euler(0f, 0f, RingTilt);
            Vector2 pos = centre + (Vector2)(tilt * new Vector3(a * cos, b * sin, 0f));
            Vector2 heading = tilt * new Vector3(-a * sin, b * cos, 0f);
            bool near = sin < 0f;
            if (front.gameObject.activeSelf != near) front.gameObject.SetActive(near);
            if (back.gameObject.activeSelf == near) back.gameObject.SetActive(!near);
            RectTransform r = near ? front : back;
            r.anchoredPosition = pos;
            r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg - 90f);
            float s = 0.92f - 0.16f * sin;
            r.localScale = new Vector3(s, s, 1f);
        }

        // ------------------------------------------------------------------ animation

        /// <summary>Pops the emblem in and then the wordmark, one letter at a time. Does nothing with Reduce Motion on.</summary>
        public void PlayIntro(float delay = 0f)
        {
            if (ShellKit.Calm) return;
            UITween.Pop(emblem, 0.6f, 0.5f);
            if (words == null) return;
            introTime = -Mathf.Max(0f, delay);
            introRunning = true;
            foreach (LetterPop w in words) w.Set(0f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (introRunning)
            {
                introTime += dt;
                bool done = introTime >= introLength;
                foreach (LetterPop w in words) w.Set(done ? LetterPop.Finished : Mathf.Max(0f, introTime));
                if (done) introRunning = false;
            }
            if (ShellKit.Calm) return;
            orbit += dt * 0.85f;
            if (orbit > Mathf.PI * 2f) orbit -= Mathf.PI * 2f;
            PlaceRocket(rocketBack, rocketFront, diameter, planetCentre, orbit);
            if (Bob) emblem.anchoredPosition = emblemHome + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 1.4f) * diameter * 0.018f);
        }
    }

    /// <summary>
    /// Scales each character of a Text from nothing to full size in sequence, by editing the generated mesh.
    /// Unlike separate letter objects this keeps the font's own spacing, so the word looks typeset.
    /// </summary>
    public sealed class LetterPop : BaseMeshEffect
    {
        public const float Finished = 1000f;
        /// <summary>Seconds since the animation started; set through Set().</summary>
        public float Elapsed = Finished;
        public float Stagger = 0.07f, Duration = 0.34f, Delay;
        static readonly List<UIVertex> stream = new List<UIVertex>();

        public void Set(float elapsed)
        {
            Elapsed = elapsed;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || Elapsed >= Finished) return;
            stream.Clear();
            vh.GetUIVertexStream(stream);
            int quads = stream.Count / 6;
            for (int q = 0; q < quads; q++)
            {
                float t = Mathf.Clamp01((Elapsed - Delay - q * Stagger) / Duration);
                float s = t <= 0f ? 0f : UITween.Evaluate(Ease.OutBack, t);
                if (s == 1f) continue;
                int o = q * 6;
                Vector3 min = stream[o].position, max = min;
                for (int k = 1; k < 6; k++) { Vector3 p = stream[o + k].position; min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
                Vector3 pivot = new Vector3((min.x + max.x) * 0.5f, min.y, 0f);
                for (int k = 0; k < 6; k++)
                {
                    UIVertex v = stream[o + k];
                    v.position = pivot + (v.position - pivot) * s;
                    stream[o + k] = v;
                }
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(stream);
        }
    }
}
