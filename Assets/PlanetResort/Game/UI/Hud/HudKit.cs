using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// HUD-specific helpers layered on the UI kit: translucent pills, chips, cards, the coin, number
    /// formatting and a few tiny behaviours. Nothing here introduces a new visual language; it only
    /// composes kit pieces into the shapes the in-game HUD repeats everywhere.
    /// </summary>
    public static class HudKit
    {
        /// <summary>Translucent navy used for everything that floats directly over the planet.</summary>
        public static readonly Color Glass = UITheme.WithAlpha(UITheme.Night, 0.76f);
        public static readonly Color GlassStrong = UITheme.WithAlpha(UITheme.Night, 0.9f);
        public static readonly Color WhiteSoft = new Color(1f, 1f, 1f, 0.72f);
        public static readonly Color WhiteFaint = new Color(1f, 1f, 1f, 0.16f);
        static readonly Color ShadowColor = new Color(0.05f, 0.07f, 0.16f, 0.5f);
        static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);

        /// <summary>Visible bodies are inset by this much inside their Touch-tall hit areas.</summary>
        public const float HitPad = 10f;
        public const float Margin = 16f;

        // ------------------------------------------------------------------ canvas metrics

        public static bool IsLandscape => Screen.width > Screen.height;

        /// <summary>
        /// Size of the safe area in canvas units, worked out from the screen directly so it is correct even
        /// in the frame where the canvas scaler has not caught up with a rotation yet.
        /// </summary>
        public static Vector2 CanvasSize()
        {
            float sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height);
            Rect s = Screen.safeArea;
            if (s.width <= 0f || s.height <= 0f) s = new Rect(0f, 0f, sw, sh);
            float scale = Mathf.Min(sw, sh) / UIRoot.ShortSide();
            return new Vector2(s.width / scale, s.height / scale);
        }

        /// <summary>A rect inside a full-screen layer that matches the device safe area (modals live outside it).</summary>
        public static RectTransform SafeRect(Transform parent)
        {
            RectTransform rt = UI.Rect("Safe", parent);
            float sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height);
            Rect s = Screen.safeArea;
            if (s.width <= 0f || s.height <= 0f) s = new Rect(0f, 0f, sw, sh);
            rt.anchorMin = new Vector2(s.xMin / sw, s.yMin / sh);
            rt.anchorMax = new Vector2(s.xMax / sw, s.yMax / sh);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Removes all children now (they are hidden immediately so layout groups ignore them this frame).</summary>
        public static void Wipe(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject c = t.GetChild(i).gameObject;
                c.SetActive(false);
                UnityEngine.Object.Destroy(c);
            }
        }

        public static void Kill(Component c)
        {
            if (c == null) return;
            c.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(c.gameObject);
        }

        public static void Kill(GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            UnityEngine.Object.Destroy(go);
        }

        // ------------------------------------------------------------------ touch

        /// <summary>Makes a container catch touches without drawing anything.</summary>
        public static Image Hit(Component c)
        {
            Image img = c.GetComponent<Image>();
            if (img == null)
            {
                img = c.gameObject.AddComponent<Image>();
                img.color = new Color(0f, 0f, 0f, 0f);
                img.canvasRenderer.cullTransparentMesh = true;
            }
            img.raycastTarget = true;
            return img;
        }

        /// <summary>Gives any rect the kit button's springy press, sound and haptic tick.</summary>
        public static UIButton Clickable(Component c, Action onClick, Sfx? sound = Sfx.Tap)
        {
            // Small chips and tool buttons answer a finger-sized touch, like kit buttons do.
            HitArea.Ensure(Hit(c));
            UIButton b = c.GetComponent<UIButton>();
            if (b == null) b = c.gameObject.AddComponent<UIButton>();
            b.OnClick = onClick; b.ClickSound = sound;
            return b;
        }

        public static LayoutElement Ignore(Component c)
        {
            LayoutElement le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            return le;
        }

        public static void SetPadding(Component group, int left, int right, int top, int bottom)
        {
            var g = group.GetComponent<HorizontalOrVerticalLayoutGroup>();
            if (g != null) g.padding = new RectOffset(left, right, top, bottom);
        }

        // ------------------------------------------------------------------ shapes

        /// <summary>
        /// Dark translucent capsule holding a row of content. The row is Touch tall (the hit area); the
        /// visible body is slimmer so the top of the screen stays light.
        /// </summary>
        public static RectTransform Pill(Transform parent, string name, Action onClick = null, float spacing = 10f, int padX = 22, Color? color = null)
        {
            RectTransform rt = UI.HStack(parent, name, spacing, 0f, TextAnchor.MiddleCenter);
            SetPadding(rt, padX, padX, 0, 0);
            rt.Size(-1f, UITheme.Touch);
            Image bg = UI.Image(rt, "Bg", UISprites.Rounded(UITheme.Radius), color ?? Glass, onClick == null);
            Ignore(bg);
            bg.rectTransform.Stretch(0f, HitPad, 0f, HitPad);
            if (onClick != null) Clickable(rt, onClick);
            return rt;
        }

        public static Image PillBody(RectTransform pill) => pill.GetChild(0).GetComponent<Image>();

        /// <summary>Plain positioned surface with an optional soft shadow. Add content as children.</summary>
        public static RectTransform Surface(Transform parent, string name, Color color, bool shadow = true, float radius = UITheme.Radius)
        {
            RectTransform rt = UI.Rect(name, parent);
            if (shadow)
            {
                Image sh = UI.Image(rt, "Shadow", UISprites.Shadow, ShadowColor);
                sh.rectTransform.Stretch(-18f, -10f, -18f, -30f);
            }
            Image bg = UI.Image(rt, "Bg", UISprites.Rounded(radius), color, true);
            bg.rectTransform.Stretch();
            return rt;
        }

        /// <summary>Vertical stack that draws its own rounded background and grows with its content.</summary>
        public static RectTransform VCard(Transform parent, string name, Color color, float padding = UITheme.Pad, float spacing = UITheme.PadSmall, float radius = UITheme.RadiusSmall, bool shadow = false)
        {
            RectTransform rt = UI.VStack(parent, name, spacing, padding, TextAnchor.UpperLeft);
            Backdrop(rt, color, radius, shadow);
            return rt;
        }

        public static RectTransform HCard(Transform parent, string name, Color color, float padding = UITheme.PadSmall, float spacing = UITheme.PadSmall, float radius = UITheme.RadiusSmall, bool shadow = false)
        {
            RectTransform rt = UI.HStack(parent, name, spacing, padding, TextAnchor.MiddleLeft);
            Backdrop(rt, color, radius, shadow);
            return rt;
        }

        /// <summary>Adds a background (and shadow) behind a layout container without taking part in its layout.</summary>
        public static Image Backdrop(RectTransform rt, Color color, float radius = UITheme.RadiusSmall, bool shadow = false)
        {
            if (shadow)
            {
                Image sh = UI.Image(rt, "Shadow", UISprites.Shadow, ShadowColor);
                Ignore(sh);
                sh.rectTransform.Stretch(-18f, -10f, -18f, -30f);
                sh.transform.SetAsFirstSibling();
            }
            Image bg = UI.Image(rt, "Bg", UISprites.Rounded(radius), color, true);
            Ignore(bg);
            bg.rectTransform.Stretch();
            bg.transform.SetSiblingIndex(shadow ? 1 : 0);
            return bg;
        }

        /// <summary>Centred card for modals: fixed width, height follows the content.</summary>
        public static RectTransform ModalCard(Transform parent, string name, float width, float padding = UITheme.PadLarge, float spacing = UITheme.Gap)
        {
            RectTransform rt = UI.VStack(parent, name, spacing, padding, TextAnchor.UpperCenter);
            Backdrop(rt, UITheme.Cream, UITheme.Radius, true);
            rt.anchorMin = rt.anchorMax = Centre; rt.pivot = Centre;
            rt.sizeDelta = new Vector2(width, 200f);
            rt.anchoredPosition = Vector2.zero;
            rt.Fit(false, true);
            rt.gameObject.AddComponent<FitOnScreen>();
            return rt;
        }

        /// <summary>The background image of a VCard/HCard (to tint the current choice, say).</summary>
        public static Image CardBody(RectTransform card)
        {
            Transform t = card.Find("Bg");
            return t != null ? t.GetComponent<Image>() : null;
        }

        /// <summary>A row that centres fixed-size things inside a stretching stack (which would otherwise stretch them).</summary>
        public static RectTransform CentreRow(Transform parent, float spacing = UITheme.PadSmall)
        {
            return UI.HStack(parent, "Centre", spacing, 0f, TextAnchor.MiddleCenter);
        }

        public static Text Ico(Transform parent, string icon, int size, Color? color = null)
        {
            Text t = UI.Icon(parent, icon, size, color);
            t.Size(size, size);
            return t;
        }

        /// <summary>Icon on a coloured disc.</summary>
        public static Image IconDisc(Transform parent, string icon, float size, Color disc, Color? iconColor = null)
        {
            Image img = UI.Image(parent, "Disc", UISprites.Circle, disc);
            img.rectTransform.sizeDelta = new Vector2(size, size);
            img.Size(size, size);
            Text t = UI.Icon(img.transform, icon, Mathf.RoundToInt(size * 0.56f), iconColor ?? UITheme.White);
            t.rectTransform.Stretch();
            return img;
        }

        public static Text DiscIcon(Image disc) => disc.transform.GetChild(0).GetComponent<Text>();

        /// <summary>The resort's coin: used wherever a number means money.</summary>
        public static RectTransform Coin(Transform parent, float size = 40f)
        {
            RectTransform rt = UI.Rect("Coin", parent);
            rt.sizeDelta = new Vector2(size, size);
            rt.Size(size, size);
            Image rim = UI.Image(rt, "Rim", UISprites.Circle, UITheme.SunDark);
            rim.rectTransform.Stretch();
            Image face = UI.Image(rt, "Face", UISprites.Circle, UITheme.Sun);
            float inset = size * 0.13f;
            face.rectTransform.Stretch(inset, inset, inset, inset);
            Image shine = UI.Image(rt, "Shine", UISprites.Circle, new Color(1f, 1f, 1f, 0.6f));
            shine.rectTransform.Pin(new Vector2(0.36f, 0.66f), Centre, Vector2.zero, new Vector2(size * 0.22f, size * 0.22f));
            return rt;
        }

        /// <summary>Coin followed by an amount, as one tight row.</summary>
        public static Text Money(Transform parent, double amount, int size = UITheme.Small, Color? color = null, bool bold = true)
        {
            RectTransform row = UI.HStack(parent, "Money", 8f, 0f, TextAnchor.MiddleLeft);
            Coin(row, Mathf.Round(size * 1.05f));
            return UI.Line(row, Economy.Format(amount), size, color, bold);
        }

        public static Text Header(Transform parent, string text)
        {
            Text t = UI.Line(parent, text.ToUpperInvariant(), UITheme.Tiny, UITheme.InkSoft, true);
            t.Size(-1f, 40f);
            return t;
        }

        /// <summary>"Label ........ value" row for stat lists. Returns the value text.</summary>
        public static Text StatRow(Transform parent, string icon, string label, string value)
        {
            RectTransform row = UI.HStack(parent, "Stat " + label, 12f, 0f, TextAnchor.MiddleLeft);
            row.Size(-1f, 52f);
            if (icon != null) Ico(row, icon, 36, UITheme.InkSoft);
            Text l = UI.Line(row, label, UITheme.Small, UITheme.InkSoft);
            l.Size(-1f, -1f, 1f);
            return UI.Line(row, value, UITheme.Small, UITheme.Ink, true, TextAnchor.MiddleRight);
        }

        /// <summary>"Label [====    ]" meter row. Returns the bar.</summary>
        public static UIBar MeterRow(Transform parent, string icon, string label, Color fill, float labelWidth = 250f)
        {
            RectTransform row = UI.HStack(parent, "Meter " + label, 12f, 0f, TextAnchor.MiddleLeft);
            row.Size(-1f, 52f);
            if (icon != null) Ico(row, icon, 36, UITheme.InkSoft);
            Text l = UI.Line(row, label, UITheme.Small, UITheme.InkSoft);
            l.Size(labelWidth, -1f);
            UIBar bar = UI.Bar(row, fill, 20f);
            bar.Size(-1f, 20f, 1f);
            return bar;
        }

        // ------------------------------------------------------------------ text behaviour

        /// <summary>Shrinks text to fit a fixed box instead of spilling out of it.</summary>
        public static Text BestFit(this Text t, int minSize = 18)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = Mathf.Min(minSize, t.fontSize);
            ScaledText st = t.GetComponent<ScaledText>();
            if (st != null) st.bestFitMin = minSize;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        /// <summary>A title that takes the leftover width of a row and shrinks rather than overflowing.</summary>
        public static Text Title(Transform parent, string text, int size, float height, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            Text t = UI.Label(parent, text, size, color, true, align);
            t.BestFit(Mathf.RoundToInt(size * 0.6f));
            LayoutElement le = t.Size(-1f, height, 1f);
            le.minWidth = 0f; le.preferredWidth = 0f;
            return t;
        }

        /// <summary>Wrapped body text that fills the width its layout parent gives it.</summary>
        public static Text Para(Transform parent, string text, int size = UITheme.Small, Color? color = null, TextAnchor align = TextAnchor.UpperLeft)
        {
            Text t = UI.Label(parent, text, size, color ?? UITheme.InkSoft, false, align);
            t.lineSpacing = 1.05f;
            return t;
        }

        /// <summary>Lets a kit button's caption wrap and shrink (event choices can be long).</summary>
        public static UIButton WrapLabel(UIButton b)
        {
            if (b.LabelText == null) return b;
            b.LabelText.BestFit(22);
            LayoutElement le = b.LabelText.Size(-1f, -1f, 1f);
            le.minWidth = 0f;
            return b;
        }

        /// <summary>
        /// Kit buttons have no intrinsic width (their caption lives in a stretched child), so in a horizontal
        /// row they need one. This sizes a button to hug its caption, with a sensible minimum.
        /// </summary>
        public static UIButton Hug(this UIButton b, float min = 0f, float extra = 0f)
        {
            float w = 56f + extra;
            if (b.IconText != null) w += b.IconText.fontSize + 12f;
            if (b.LabelText != null) w += b.LabelText.preferredWidth;
            b.Size(Mathf.Max(min, Mathf.Ceil(w)), -1f);
            return b;
        }

        public static void SetText(Text t, string value)
        {
            if (t != null && !ReferenceEquals(t.text, value) && t.text != value) t.text = value;
        }

        // ------------------------------------------------------------------ formatting

        static readonly string[] smallInts = BuildInts(256);
        static string[] BuildInts(int n) { var a = new string[n]; for (int i = 0; i < n; i++) a[i] = i.ToString(); return a; }

        /// <summary>Integer to string without garbage for the small values the HUD shows constantly.</summary>
        public static string Int(int v) => v >= 0 && v < smallInts.Length ? smallInts[v] : v.ToString();

        /// <summary>Real-world time span: "45s", "12m", "2h 14m", "3 days".</summary>
        public static string Duration(double seconds)
        {
            if (seconds < 60) return Mathf.Max(1, (int)seconds) + "s";
            if (seconds < 3600) return (int)(seconds / 60) + "m";
            if (seconds < 86400) { int h = (int)(seconds / 3600), m = (int)(seconds % 3600 / 60); return m > 0 ? h + "h " + m + "m" : h + "h"; }
            int d = (int)(seconds / 86400);
            return d == 1 ? "1 day" : d + " days";
        }

        /// <summary>In-game time span from simulation seconds: "5 hrs", "1 day 6 hrs".</summary>
        public static string GameSpan(float simSeconds)
        {
            float hours = Mathf.Max(0f, simSeconds) / GameClock.DayLength * 24f;
            int d = (int)(hours / 24f), h = Mathf.RoundToInt(hours - d * 24f);
            if (h == 24) { d++; h = 0; }
            if (d == 0) return h <= 0 ? "under an hour" : h == 1 ? "1 hr" : h + " hrs";
            string days = d == 1 ? "1 day" : d + " days";
            return h == 0 ? days : days + " " + h + (h == 1 ? " hr" : " hrs");
        }

        public static string Days(float days)
        {
            if (Mathf.Abs(days - Mathf.Round(days)) < 0.05f) { int n = Mathf.RoundToInt(days); return n == 1 ? "1 day" : n + " days"; }
            return days.ToString("0.#") + " days";
        }

        public static string Signed(double amount) => (amount >= 0 ? "+" : "-") + Economy.Format(Math.Abs(amount));

        public static string MoodIcon(float happy)
        {
            return happy >= 78f ? "sentiment_very_satisfied" : happy >= 58f ? "sentiment_satisfied" : happy >= 42f ? "sentiment_neutral"
                : happy >= 25f ? "sentiment_dissatisfied" : "sentiment_very_dissatisfied";
        }

        public static int MoodBand(float happy) => happy >= 78f ? 4 : happy >= 58f ? 3 : happy >= 42f ? 2 : happy >= 25f ? 1 : 0;

        public static Color MoodColor(float happy)
        {
            return happy >= 58f ? UITheme.Success : happy >= 42f ? UITheme.Sun : happy >= 25f ? UITheme.Coral : UITheme.Danger;
        }

        public static string MoodWord(float happy)
        {
            return happy >= 78f ? "Delighted" : happy >= 58f ? "Happy" : happy >= 42f ? "So-so" : happy >= 25f ? "Grumpy" : "Miserable";
        }

        public static Color Meter(float v01) => v01 >= 0.55f ? UITheme.Teal : v01 >= 0.3f ? UITheme.Sun : UITheme.Coral;

        public static Color ParseHex(string hex, Color fallback)
        {
            Color32 f = fallback;
            return Palette.Hex(hex, f);
        }

        public static string NeedIcon(int need) => need >= 0 && need < UITheme.NeedIcons.Length ? UITheme.NeedIcons[need] : "help_outline";

        /// <summary>Row of five stars for a 0..5 rating (halves supported).</summary>
        public static RectTransform Stars(Transform parent, float rating, int size = 36)
        {
            RectTransform row = UI.HStack(parent, "Stars", 0f, 0f, TextAnchor.MiddleLeft);
            for (int i = 0; i < 5; i++)
            {
                float f = rating - i;
                string icon = f >= 0.75f ? "star" : f >= 0.25f ? "star_half" : "star_border";
                Ico(row, icon, size, f >= 0.25f ? UITheme.SunDark : UITheme.Disabled);
            }
            return row;
        }
    }

    // ---------------------------------------------------------------------- small widgets

    /// <summary>Selectable capsule: category tabs, themes, path styles, price tiers.</summary>
    public sealed class HudChip
    {
        public RectTransform Rt;
        public Image Body;
        public Text Icon, Label;
        public UIButton Button;
        Color accent, idle, idleFg;
        bool selected, locked;

        /// <param name="onDark">True on the glass toolbars, false on cream sheets.</param>
        public static HudChip Create(Transform parent, string label, string icon, Action onClick, bool onDark = false, Color? accent = null, int textSize = UITheme.Small)
        {
            var c = new HudChip
            {
                idle = onDark ? HudKit.WhiteFaint : UITheme.Sand,
                idleFg = onDark ? UITheme.White : UITheme.Ink,
                accent = accent ?? (onDark ? UITheme.Cream : UITheme.Ink)
            };
            c.Rt = UI.HStack(parent, "Chip " + label, 10f, 0f, TextAnchor.MiddleCenter);
            HudKit.SetPadding(c.Rt, 26, 26, 0, 0);
            c.Rt.Size(-1f, UITheme.Touch);
            c.Body = UI.Image(c.Rt, "Bg", UISprites.Rounded(UITheme.Radius), c.idle);
            HudKit.Ignore(c.Body);
            c.Body.rectTransform.Stretch(0f, HudKit.HitPad, 0f, HudKit.HitPad);
            if (!string.IsNullOrEmpty(icon)) c.Icon = HudKit.Ico(c.Rt, icon, 40, c.idleFg);
            if (!string.IsNullOrEmpty(label)) c.Label = UI.Line(c.Rt, label, textSize, c.idleFg, true, TextAnchor.MiddleCenter);
            c.Button = HudKit.Clickable(c.Rt, onClick);
            c.Paint();
            return c;
        }

        public bool Selected { get => selected; set { if (selected == value) return; selected = value; Paint(); } }

        /// <summary>Shows a padlock in place of the icon and dims the chip; it stays tappable so it can explain itself.</summary>
        public void SetLocked(bool on)
        {
            locked = on;
            if (on)
            {
                if (Icon == null) { Icon = HudKit.Ico(Rt, "lock", 34, idleFg); Icon.transform.SetSiblingIndex(1); }
                else Icon.SetIcon("lock");
            }
            Paint();
        }

        public void SetLabel(string text) { if (Label != null) Label.text = text; }

        void Paint()
        {
            bool on = selected && !locked;
            Body.color = on ? accent : idle;
            // Pick ink or white for contrast with the accent.
            float lum = accent.r * 0.299f + accent.g * 0.587f + accent.b * 0.114f;
            Color fg = on ? (lum < 0.62f ? UITheme.White : UITheme.Ink) : idleFg;
            if (locked) fg.a = 0.55f;
            if (Label != null) Label.color = fg;
            if (Icon != null) Icon.color = fg;
        }
    }

    /// <summary>Icon-over-caption button for the bottom bar, tool palettes and sheet action rows.</summary>
    public sealed class HudToolButton
    {
        public RectTransform Rt;
        public Text Icon, Label;
        public UIButton Button;
        Image body, dot;
        Color fg, idle;
        bool selected;

        public static HudToolButton Create(Transform parent, string icon, string label, Action onClick, bool onDark, float height = 112f)
        {
            var t = new HudToolButton
            {
                fg = onDark ? UITheme.White : UITheme.Ink,
                idle = onDark ? new Color(1f, 1f, 1f, 0f) : UITheme.Sand
            };
            t.Rt = UI.VStack(parent, "Tool " + label, 0f, 0f, TextAnchor.MiddleCenter, false);
            LayoutElement le = t.Rt.Size(-1f, height, 1f);
            le.minWidth = UITheme.Touch; le.preferredWidth = UITheme.Touch;
            t.body = UI.Image(t.Rt, "Bg", UISprites.Rounded(28f), t.idle);
            HudKit.Ignore(t.body);
            t.body.rectTransform.Stretch(2f, 4f, 2f, 4f);
            t.Icon = HudKit.Ico(t.Rt, icon, 50, t.fg);
            t.Label = UI.Line(t.Rt, label, UITheme.Tiny, t.fg, true, TextAnchor.MiddleCenter);
            t.Label.Size(-1f, 34f);
            t.Button = HudKit.Clickable(t.Rt, onClick);
            return t;
        }

        public bool Selected
        {
            get => selected;
            set
            {
                if (selected == value) return;
                selected = value;
                body.color = value ? UITheme.Coral : idle;
                Icon.color = Label.color = value ? UITheme.White : fg;
            }
        }

        /// <summary>Recolours the idle state (e.g. a red-tinted Demolish).</summary>
        public void Tint(Color foreground)
        {
            fg = foreground;
            if (!selected) Icon.color = Label.color = fg;
        }

        public void SetBadge(bool on)
        {
            if (on && dot == null)
            {
                dot = UI.Image(Rt, "Dot", UISprites.Circle, UITheme.Coral);
                HudKit.Ignore(dot);
                dot.rectTransform.Pin(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(30f, -22f), new Vector2(24f, 24f));
            }
            if (dot != null) dot.gameObject.SetActive(on);
        }
    }

    /// <summary>Coin + amount appended to a kit button ("Build  (o) 1,500").</summary>
    public sealed class HudCostButton
    {
        public UIButton Button;
        Text amount;
        GameObject coin;
        int shown = int.MinValue;

        public static HudCostButton Create(Transform parent, string label, string icon, ButtonStyle style, Action onClick, float height = UITheme.Touch)
        {
            var c = new HudCostButton { Button = UI.Button(parent, label, icon, style, onClick, height) };
            Transform row = c.Button.transform.Find("Row");
            c.coin = HudKit.Coin(row, 36f).gameObject;
            c.amount = UI.Line(row, "", height >= 96f ? UITheme.Body : UITheme.Small, c.Button.LabelText != null ? c.Button.LabelText.color : UITheme.White, true, TextAnchor.MiddleCenter);
            c.SetCost(0);
            return c;
        }

        /// <summary>Zero or less hides the coin entirely.</summary>
        public void SetCost(int cost)
        {
            if (cost == shown) return;
            shown = cost;
            bool on = cost > 0;
            coin.SetActive(on); amount.gameObject.SetActive(on);
            if (on) amount.text = Economy.Format(cost);
        }

        public void SetLabel(string text) => Button.SetLabel(text);

        public bool Interactable
        {
            get => Button.Interactable;
            set
            {
                if (Button.Interactable != value) Button.Interactable = value;
                if (Button.LabelText != null) amount.color = Button.LabelText.color;
            }
        }
    }

    /// <summary>
    /// Keeps a changing number from making its pill, and every pill after it in the row, twitch sideways while it
    /// counts (the font's digits have different widths): the label's width only ever grows. Call Track after the
    /// text may have changed and Reset when the context changes (a new resort).
    /// </summary>
    public sealed class GrowOnlyWidth
    {
        readonly Text text;
        readonly LayoutElement layout;
        string seen;

        public GrowOnlyWidth(Text t)
        {
            text = t;
            layout = t.GetComponent<LayoutElement>();
            if (layout == null) layout = t.gameObject.AddComponent<LayoutElement>();
        }

        public void Track()
        {
            if (text == null || ReferenceEquals(text.text, seen)) return;
            seen = text.text;
            float w = Mathf.Ceil(text.preferredWidth);
            if (w > layout.minWidth) layout.minWidth = w;
        }

        public void Reset() { layout.minWidth = -1f; seen = null; Track(); }
    }

    /// <summary>
    /// A number that counts toward its target. Text is only rebuilt when the visible figure actually
    /// changes, and small steady drifts (money trickling in) snap instead of animating every frame.
    /// </summary>
    public sealed class HudNumber
    {
        public Text Label;
        public bool AsMoney;
        public string Suffix;
        double shown, target;
        long key = long.MinValue;
        bool primed;

        public HudNumber(Text label, bool money = false, string suffix = null) { Label = label; AsMoney = money; Suffix = suffix; }

        public bool Animating => primed && shown != target;

        /// <summary>Forget what is on the label (after something else wrote to it), so the next value repaints.</summary>
        public void Invalidate() { key = long.MinValue; primed = false; }

        public void Set(double value, bool instant = false)
        {
            target = value;
            double diff = Math.Abs(value - shown);
            if (!primed || instant || diff < Math.Max(2.0, Math.Abs(shown) * 0.004) || (App.Settings != null && App.Settings.ReduceMotion))
            {
                primed = true; shown = value; Paint();
            }
        }

        public void Frame(float dt)
        {
            if (!primed || shown == target) return;
            shown += (target - shown) * (1.0 - Math.Exp(-dt * 9.0));
            if (Math.Abs(target - shown) < Math.Max(0.6, Math.Abs(target) * 0.002)) shown = target;
            Paint();
        }

        void Paint()
        {
            long k = AsMoney ? MoneyKey(shown) : (long)Math.Round(shown);
            if (k == key || Label == null) return;
            key = k;
            string s = AsMoney ? Economy.Format(shown) : HudKit.Int((int)Math.Round(shown));
            Label.text = Suffix != null ? s + Suffix : s;
        }

        // Mirrors the tiers of Economy.Format so equal keys always mean equal text.
        static long MoneyKey(double v)
        {
            double a = Math.Abs(v);
            long k = a >= 1e9 ? 3000000000L + (long)Math.Round(a / 1e7)
                : a >= 1e6 ? 2000000000L + (long)Math.Round(a / 1e4)
                : a >= 1e4 ? 1000000000L + (long)Math.Round(a / 100.0)
                : (long)Math.Floor(a);
            return v < 0 ? -k - 1 : k;
        }
    }

    /// <summary>Fires once when a finger rests on a control. Scrolling cancels it, and the click that follows can be swallowed.</summary>
    public sealed class HudLongPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action OnLongPress;
        public float HoldTime = 0.45f;
        PointerEventData press;
        float timer;
        bool fired;
        UIDriver driver;

        /// <summary>True (once) if the press that just ended was a long press: use it to skip the normal click.</summary>
        public bool Consume() { bool f = fired; fired = false; return f; }

        // The hold is timed by a separate driver: this component handles pointer events, so it must stay enabled.
        public void OnPointerDown(PointerEventData e)
        {
            press = e; timer = 0f; fired = false;
            if (driver == null) driver = UIDriver.For(this, Step);
            driver.Wake();
        }

        public void OnPointerUp(PointerEventData e) { press = null; }
        public void OnPointerExit(PointerEventData e) { press = null; }

        void OnDisable() { press = null; }

        bool Step()
        {
            if (press == null) return false;
            float slop = TouchInput.Slop;
            if (press.dragging || (press.position - press.pressPosition).sqrMagnitude > slop * slop) { press = null; return false; }
            timer += Time.unscaledDeltaTime;
            if (timer < HoldTime) return true;
            press = null; fired = true;
            Haptics.Medium();
            OnLongPress?.Invoke();
            return false;
        }
    }

    /// <summary>
    /// Drag or flick a bottom sheet down to close it, as on every phone. A small grab bar at the top edge
    /// says it can be done. Lists and sliders inside the sheet keep their own drags; anything else (the
    /// title, the background, a button that the finger slides off) moves the sheet.
    /// </summary>
    /// <summary>
    /// Shrinks a content-sized card evenly when it would run past the top and bottom of the screen: a long
    /// story choice on a landscape phone with large text still shows every line and every button.
    /// </summary>
    public sealed class FitOnScreen : MonoBehaviour
    {
        public float Margin = 20f;
        public float MinScale = 0.7f;

        void OnEnable() { Apply(); }
        void OnRectTransformDimensionsChange() { Apply(); }
        void OnTransformParentChanged() { Apply(); }

        void Apply()
        {
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            if (parent == null) return;
            float h = rt.rect.height, room = parent.rect.height - 2f * Margin;
            float s = h > room && h > 0f && room > 0f ? Mathf.Max(MinScale, room / h) : 1f;
            if (!Mathf.Approximately(rt.localScale.x, s)) rt.localScale = new Vector3(s, s, 1f);
        }
    }

    public sealed class SheetSwipe : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        Action close;
        RectTransform rt;
        float baseY, offset, speed;
        bool active, moved;
        Coroutine settle;

        public static SheetSwipe Attach(RectTransform panel, Action close)
        {
            SheetSwipe s = panel.gameObject.AddComponent<SheetSwipe>();
            s.rt = panel; s.close = close;
            Image bar = UI.Image(panel, "Grab bar", UISprites.Rounded(3), UITheme.WithAlpha(UITheme.Ink, 0.2f));
            bar.rectTransform.Pin(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(64f, 5f));
            return s;
        }

        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = true; }

        public void OnBeginDrag(PointerEventData e)
        {
            Vector2 d = e.position - e.pressPosition;
            active = d.y < 0f && Mathf.Abs(d.y) > Mathf.Abs(d.x);
            if (!active)
            {
                // Not a pull down: hand the gesture back to the button under the finger, so a tap that wobbled
                // a couple of millimetres still clicks (uGUI cancels the press when the drag goes elsewhere).
                // Only for its own drags: one passed on by a strip inside the sheet stays with that strip.
                if (e.pointerPress != null && e.pointerDrag == gameObject) e.pointerDrag = e.pointerPress;
                return;
            }
            UITween.Stop(settle);
            if (!moved) baseY = rt.anchoredPosition.y;
            moved = true; offset = baseY - rt.anchoredPosition.y; speed = 0f;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!active) return;
            float perPixel = UIRoot.Instance != null ? UIRoot.Instance.PixelToCanvas : 1f;
            float dy = -e.delta.y * perPixel;
            // Pulling up past the resting place gives a little, then stops.
            offset = offset + dy < 0f ? Mathf.Max(-12f, offset + dy * 0.25f) : offset + dy;
            float inst = dy / Mathf.Max(1e-3f, Time.unscaledDeltaTime);
            speed = Mathf.Lerp(speed, inst, 0.35f);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, baseY - offset);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!active) return;
            active = false;
            if (Ergonomics.SheetShouldClose(offset, speed, rt.rect.height))
            {
                Haptics.Selection();
                close?.Invoke(); // the sheet fades out where it is; OnDisable puts it back for next time
                return;
            }
            float from = offset;
            settle = UITween.Run(0.18f, t =>
            {
                offset = Mathf.LerpUnclamped(from, 0f, t);
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, baseY - offset);
            }, () => { offset = 0f; moved = false; }, Ease.OutCubic);
        }

        void OnDisable() { Restore(); }

        /// <summary>Puts a pulled sheet back where it rests (it may be shown again before its close fade ends).</summary>
        public void Restore()
        {
            UITween.Stop(settle);
            if (moved && rt != null) rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, baseY);
            active = moved = false; offset = 0f;
        }
    }

    /// <summary>Gentle breathing scale to draw the eye. Stays still when Reduce Motion is on.</summary>
    public sealed class HudPulse : MonoBehaviour
    {
        public float Amount = 0.08f, Speed = 4.2f;
        float phase;

        void OnEnable() { phase = 0f; }
        void OnDisable() { transform.localScale = Vector3.one; }

        void Update()
        {
            if (App.Settings != null && App.Settings.ReduceMotion) { transform.localScale = Vector3.one; return; }
            phase += Time.unscaledDeltaTime * Speed;
            float s = 1f + Mathf.Sin(phase) * Amount;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }

    /// <summary>Common shape of a HUD component: bound to one session at a time, refreshed a few times a second.</summary>
    public abstract class HudPart
    {
        protected Hud hud;
        protected GameSession session;
        protected ResortSim sim;

        public bool Bound => session != null;

        public void Attach(Hud owner) { hud = owner; }

        public void Bind(GameSession s)
        {
            if (session != null) Unbind();
            session = s; sim = s.Sim;
            OnBind();
        }

        public void Unbind()
        {
            if (session == null) return;
            OnUnbind();
            session = null; sim = null;
        }

        protected virtual void OnBind() { }
        protected virtual void OnUnbind() { }
        /// <summary>About five times a second while playing.</summary>
        public virtual void Tick() { }
        /// <summary>Every frame while a session is bound.</summary>
        public virtual void Frame(float dt) { }
    }

    /// <summary>
    /// Base for the HUD's sheets: a panel docked to the bottom in portrait (never taller than ~45% of the
    /// screen) and to the dominant-hand side in landscape. Rebuilds itself when the layout changes.
    /// </summary>
    public abstract class HudSheet : UIScreen
    {
        protected RectTransform Panel { get; private set; }
        protected bool Landscape { get; private set; }
        protected Vector2 Area { get; private set; }
        bool dirty, built;

        /// <summary>Largest height a portrait sheet may take.</summary>
        protected float MaxPortraitHeight => Mathf.Floor(Area.y * 0.45f);
        protected virtual float LandscapeWidth => 760f;

        protected override void Build() { Rebuild(); }

        /// <summary>Called by the HUD when orientation, safe area, handedness or text size changed.</summary>
        public void Relayout()
        {
            if (!built) return;
            if (IsOpen) { Rebuild(); Refresh(); } else dirty = true;
        }

        protected override void OnShow()
        {
            if (dirty) Rebuild();
            // Swiped closed and reopened within the fade: the panel never went inactive, so put it back here.
            if (Panel != null)
            {
                SheetSwipe swipe = Panel.GetComponent<SheetSwipe>();
                if (swipe != null) swipe.Restore();
            }
            Refresh();
        }

        void Rebuild()
        {
            dirty = false; built = true;
            HudKit.Wipe(Content);
            Landscape = HudKit.IsLandscape;
            Area = HudKit.CanvasSize();
            Panel = HudKit.Surface(Content, "Panel", UITheme.Cream);
            Compose();
            if (!Landscape && SwipeToClose && Closable) SheetSwipe.Attach(Panel, Hide);
        }

        /// <summary>Portrait sheets docked at the bottom can be dragged or flicked down to close.</summary>
        protected virtual bool SwipeToClose => true;

        /// <summary>Positions the panel for the current orientation. Portrait uses 'height' (clamped); landscape fills the side.</summary>
        protected void Place(float height)
        {
            if (Panel == null) return;
            if (!Landscape)
            {
                Panel.Dock(0f, Mathf.Min(height, MaxPortraitHeight), 12f, 12f);
            }
            else
            {
                bool left = App.Settings != null && App.Settings.LeftHanded;
                float w = Mathf.Min(LandscapeWidth, Area.x * 0.46f);
                float h = Mathf.Min(height, Area.y - 140f);
                float ax = left ? 0f : 1f;
                Panel.anchorMin = new Vector2(ax, 0f); Panel.anchorMax = new Vector2(ax, 0f); Panel.pivot = new Vector2(ax, 0f);
                Panel.sizeDelta = new Vector2(w, h);
                Panel.anchoredPosition = new Vector2(left ? 12f : -12f, 12f);
            }
        }

        /// <summary>Height currently covered at the bottom of the screen (portrait only), so toasts can sit above it.</summary>
        public virtual float Covered => IsOpen && Panel != null && !Landscape ? Panel.sizeDelta.y + 12f : 0f;

        /// <summary>Tallest a sheet may be in the current orientation.</summary>
        protected float MaxHeight => Landscape ? Area.y - 140f : MaxPortraitHeight;

        protected abstract void Compose();
        protected abstract void Refresh();
    }

    /// <summary>Base for the HUD's modal cards: content sits inside the device safe area and is rebuilt on every show.</summary>
    public abstract class HudModal : UIScreen
    {
        public override ScreenKind Kind => ScreenKind.Modal;
        protected RectTransform Safe { get; private set; }
        protected bool Landscape { get; private set; }
        protected Vector2 Area { get; private set; }

        protected override void Build() { }

        protected override void OnShow() { Recompose(); }

        /// <summary>Throws the card away and builds it again from current data.</summary>
        public void Recompose()
        {
            HudKit.Wipe(Content);
            Landscape = HudKit.IsLandscape;
            Area = HudKit.CanvasSize();
            Safe = HudKit.SafeRect(Content);
            Compose();
        }

        public void Relayout() { if (IsOpen) Recompose(); }

        protected float CardWidth(float preferred) => Mathf.Min(preferred, Area.x - 48f);

        protected abstract void Compose();
    }
}
