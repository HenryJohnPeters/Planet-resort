using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlanetResort.Game
{
    public enum ButtonStyle { Primary, Secondary, Sun, Ghost, Light, Danger, Dark }
    public enum Ease { Linear, OutCubic, InCubic, InOutCubic, OutBack, OutElastic }

    /// <summary>Remembers a label's design size so the accessibility text-scale setting can be applied live.</summary>
    public sealed class ScaledText : MonoBehaviour
    {
        public int baseSize;
        /// <summary>Smallest size a shrink-to-fit label may reach (0 = as it was set up).</summary>
        public int bestFitMin;

        public void Apply(float scale)
        {
            var t = GetComponent<Text>();
            if (t == null) return;
            int size = Mathf.RoundToInt(baseSize * scale);
            t.fontSize = size;
            // A shrink-to-fit label draws at its max size, not fontSize: keep that in step with the text-size setting.
            if (t.resizeTextForBestFit)
            {
                if (bestFitMin <= 0) bestFitMin = t.resizeTextMinSize;
                t.resizeTextMaxSize = size;
                t.resizeTextMinSize = Mathf.Min(bestFitMin, size);
            }
        }
    }

    /// <summary>
    /// Code-first widget factory. Every screen in the game is assembled from these few pieces, which is
    /// what keeps typography, colours, corner radii and touch feedback consistent everywhere.
    /// </summary>
    public static class UI
    {
        // ------------------------------------------------------------------ rects and layout

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Fill the parent, inset by the given margins.</summary>
        public static RectTransform Stretch(this RectTransform rt, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Fixed-size rect pinned to a point of the parent (anchor and pivot in 0..1).</summary>
        public static RectTransform Pin(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = position; rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Full-width strip pinned to the top (edge = 1) or bottom (edge = 0) of the parent.</summary>
        public static RectTransform Dock(this RectTransform rt, float edge, float height, float margin = 0f, float sideMargin = 0f)
        {
            rt.anchorMin = new Vector2(0f, edge); rt.anchorMax = new Vector2(1f, edge); rt.pivot = new Vector2(0.5f, edge);
            rt.offsetMin = new Vector2(sideMargin, 0f); rt.offsetMax = new Vector2(-sideMargin, 0f);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
            rt.anchoredPosition = new Vector2(0f, edge > 0.5f ? -margin : margin);
            return rt;
        }

        public static LayoutElement Size(this Component c, float width = -1f, float height = -1f, float flexWidth = -1f, float flexHeight = -1f)
        {
            LayoutElement le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (width >= 0f) { le.minWidth = width; le.preferredWidth = width; }
            if (height >= 0f) { le.minHeight = height; le.preferredHeight = height; }
            if (flexWidth >= 0f) le.flexibleWidth = flexWidth;
            if (flexHeight >= 0f) le.flexibleHeight = flexHeight;
            return le;
        }

        public static RectTransform VStack(Transform parent, string name, float spacing = UITheme.Gap, float padding = 0f, TextAnchor align = TextAnchor.UpperCenter, bool expandWidth = true)
        {
            RectTransform rt = Rect(name, parent);
            var g = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            g.spacing = spacing; g.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
            g.childAlignment = align;
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = expandWidth; g.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform HStack(Transform parent, string name, float spacing = UITheme.Gap, float padding = 0f, TextAnchor align = TextAnchor.MiddleLeft, bool expandHeight = false)
        {
            RectTransform rt = Rect(name, parent);
            var g = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = spacing; g.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
            g.childAlignment = align;
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = false; g.childForceExpandHeight = expandHeight;
            return rt;
        }

        /// <summary>Makes a layout container shrink-wrap its children along the chosen axes.</summary>
        public static ContentSizeFitter Fit(this Component c, bool horizontal, bool vertical)
        {
            ContentSizeFitter f = c.GetComponent<ContentSizeFitter>();
            if (f == null) f = c.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            f.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            return f;
        }

        public static RectTransform Spacer(Transform parent, float width = 0f, float height = 0f, bool flexible = false)
        {
            RectTransform rt = Rect("Spacer", parent);
            LayoutElement le = rt.Size(width, height);
            if (flexible) { le.flexibleWidth = 1f; le.flexibleHeight = 1f; }
            return rt;
        }

        public static CanvasGroup Group(this Component c)
        {
            CanvasGroup g = c.GetComponent<CanvasGroup>();
            return g != null ? g : c.gameObject.AddComponent<CanvasGroup>();
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject go = t.GetChild(i).gameObject;
                go.SetActive(false); // Destroy is deferred to end of frame; hide now so layouts do not count it
                UnityEngine.Object.Destroy(go);
            }
        }

        // ------------------------------------------------------------------ visuals

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            RectTransform rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = raycast;
            if (sprite != null && sprite.border.sqrMagnitude > 0f) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        /// <summary>Rounded surface. Blocks touches from reaching the world behind it.</summary>
        public static Image Panel(Transform parent, string name, Color color, float radius = UITheme.Radius, bool shadow = false)
        {
            if (shadow)
            {
                // The shadow is a sibling behind the panel; callers lay out the returned panel as usual.
                RectTransform holder = Rect(name, parent);
                Image sh = Image(holder, "Shadow", UISprites.Shadow, new Color(0.05f, 0.07f, 0.16f, 0.5f));
                sh.rectTransform.Stretch(-18f, -10f, -18f, -30f);
                Image body = Image(holder, "Body", UISprites.Rounded(radius), color, true);
                body.rectTransform.Stretch();
                return body;
            }
            return Image(parent, name, UISprites.Rounded(radius), color, true);
        }

        /// <summary>The rect to position when a panel was created with a shadow (its holder), otherwise the panel itself.</summary>
        public static RectTransform Root(this Image panel)
        {
            Transform p = panel.transform.parent;
            return panel.name == "Body" && p != null ? (RectTransform)p : panel.rectTransform;
        }

        public static Text Label(Transform parent, string text, int size = UITheme.Body, Color? color = null, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            RectTransform rt = Rect("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = bold ? UITheme.Bold : UITheme.Regular;
            t.text = text ?? "";
            t.color = color ?? UITheme.Ink;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; t.supportRichText = true;
            float scale = App.Settings != null ? App.Settings.TextScale : 1f;
            t.fontSize = Mathf.RoundToInt(size * scale);
            rt.gameObject.AddComponent<ScaledText>().baseSize = size;
            return t;
        }

        /// <summary>Changes a label's design size, keeping it in step with the player's text-size setting.</summary>
        public static Text Resize(this Text t, int size)
        {
            if (t == null) return null;
            ScaledText st = t.GetComponent<ScaledText>();
            if (st == null) st = t.gameObject.AddComponent<ScaledText>();
            st.baseSize = size;
            st.Apply(App.Settings != null ? App.Settings.TextScale : 1f);
            return t;
        }

        /// <summary>A single-line label that never wraps (titles, numbers).</summary>
        public static Text Line(Transform parent, string text, int size = UITheme.Body, Color? color = null, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            Text t = Label(parent, text, size, color, bold, align);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        public static Text Icon(Transform parent, string icon, int size = 48, Color? color = null)
        {
            RectTransform rt = Rect("Icon", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = UITheme.IconFont;
            t.text = Icons.Glyph(icon);
            t.fontSize = size; t.color = color ?? UITheme.Ink;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            rt.sizeDelta = new Vector2(size, size);
            return t;
        }

        public static void SetIcon(this Text iconText, string icon) { iconText.text = Icons.Glyph(icon); }

        // ------------------------------------------------------------------ controls

        public static UIButton Button(Transform parent, string label, string icon = null, ButtonStyle style = ButtonStyle.Primary, Action onClick = null, float height = UITheme.Touch)
        {
            RectTransform rt = Rect("Button " + label, parent);
            var b = rt.gameObject.AddComponent<UIButton>();
            b.Build(label, icon, style, height, false);
            b.OnClick = onClick;
            rt.Size(-1f, height);
            return b;
        }

        /// <summary>Round icon-only button.</summary>
        public static UIButton IconButton(Transform parent, string icon, Action onClick, ButtonStyle style = ButtonStyle.Light, float size = UITheme.Touch)
        {
            RectTransform rt = Rect("Button " + icon, parent);
            var b = rt.gameObject.AddComponent<UIButton>();
            b.Build(null, icon, style, size, true);
            b.OnClick = onClick;
            rt.sizeDelta = new Vector2(size, size);
            rt.Size(size, size);
            return b;
        }

        /// <summary>A switch row: label on the left, toggle on the right.</summary>
        public static UIToggle Toggle(Transform parent, string label, bool value, Action<bool> onChange)
        {
            RectTransform rt = Rect("Toggle " + label, parent);
            var t = rt.gameObject.AddComponent<UIToggle>();
            t.Build(label, value, onChange);
            rt.Size(-1f, UITheme.Touch);
            return t;
        }

        public static Slider Slider(Transform parent, float min, float max, float value, Action<float> onChange, Color? fill = null)
        {
            RectTransform rt = Rect("Slider", parent);
            rt.Size(-1f, 88f);
            // The whole row is the touch target: tapping the track jumps there and a drag anywhere on it moves
            // the value. Only the small handle used to respond, and a drag on the track scrolled the list instead.
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f); hit.raycastTarget = true;
            Image track = Image(rt, "Track", UISprites.Rounded(10), UITheme.Sand);
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f); track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(-40f, 20f);
            RectTransform fillArea = Rect("Fill Area", rt);
            fillArea.anchorMin = new Vector2(0f, 0.5f); fillArea.anchorMax = new Vector2(1f, 0.5f); fillArea.sizeDelta = new Vector2(-40f, 20f);
            Image fillImg = Image(fillArea, "Fill", UISprites.Rounded(10), fill ?? UITheme.Teal);
            fillImg.rectTransform.sizeDelta = Vector2.zero;
            RectTransform handleArea = Rect("Handle Area", rt);
            handleArea.Stretch(36f, 0f, 36f, 0f);
            Image handle = Image(handleArea, "Handle", UISprites.Circle, UITheme.White, true);
            handle.rectTransform.sizeDelta = new Vector2(64f, 0f);
            Image dot = Image(handle.transform, "Dot", UISprites.Circle, fill ?? UITheme.Teal);
            dot.rectTransform.Stretch(14f, 14f, 14f, 14f);
            // The whole row takes the touch, not just the knob; UISlider sorts sideways drags from scrolling.
            Image hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
            HitArea.Ensure(hit);
            var s = rt.gameObject.AddComponent<UISlider>();
            s.fillRect = fillImg.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = min; s.maxValue = max; s.value = value;
            if (onChange != null) s.onValueChanged.AddListener(v => onChange(v));
            return s;
        }

        /// <summary>Rounded progress / meter bar. Set Value (0..1).</summary>
        public static UIBar Bar(Transform parent, Color fill, float height = 22f)
        {
            RectTransform rt = Rect("Bar", parent);
            rt.Size(-1f, height);
            var b = rt.gameObject.AddComponent<UIBar>();
            b.Build(fill, height);
            return b;
        }

        /// <summary>Scrollable list. Add children to 'content'; it grows along the scroll axis automatically.</summary>
        public static ScrollRect Scroll(Transform parent, string name, bool vertical, out RectTransform content, float spacing = UITheme.Gap, float padding = UITheme.Pad)
        {
            RectTransform rt = Rect(name, parent);
            var scroll = rt.gameObject.AddComponent<UIScroll>();
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0); bg.raycastTarget = true; // catches drags between items
            RectTransform viewport = Rect("Viewport", rt);
            viewport.Stretch();
            viewport.gameObject.AddComponent<RectMask2D>();
            content = vertical ? VStack(viewport, "Content", spacing, padding) : HStack(viewport, "Content", spacing, padding);
            if (vertical)
            {
                content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.pivot = new Vector2(0.5f, 1f);
                content.Fit(false, true);
            }
            else
            {
                content.anchorMin = new Vector2(0f, 0f); content.anchorMax = new Vector2(0f, 1f); content.pivot = new Vector2(0f, 0.5f);
                content.Fit(true, false);
            }
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            scroll.viewport = viewport; scroll.content = content;
            scroll.horizontal = !vertical; scroll.vertical = vertical;
            scroll.movementType = ScrollRect.MovementType.Elastic; scroll.elasticity = 0.08f;
            scroll.decelerationRate = 0.135f; scroll.scrollSensitivity = 40f;
            return scroll;
        }

        /// <summary>Small rounded tag with text, e.g. "NEW", "Lv 4", a price.</summary>
        public static Image Badge(Transform parent, string text, Color background, Color? textColor = null, int size = UITheme.Tiny)
        {
            Image bg = Image(parent, "Badge", UISprites.Rounded(16), background);
            var hl = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(16, 16, 6, 6); hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            Line(bg.transform, text, size, textColor ?? UITheme.White, true, TextAnchor.MiddleCenter);
            // Inside a layout group the parent sizes the badge from its preferred size; only a free-standing
            // badge needs to size itself.
            if (parent.GetComponent<LayoutGroup>() == null) bg.Fit(true, true);
            return bg;
        }

        public static Image Divider(Transform parent)
        {
            Image d = Image(parent, "Divider", UISprites.White, UITheme.Sand);
            d.Size(-1f, 3f);
            return d;
        }

        public static void ButtonColors(ButtonStyle style, out Color bg, out Color fg)
        {
            switch (style)
            {
                case ButtonStyle.Secondary: bg = UITheme.Teal; fg = UITheme.White; break;
                case ButtonStyle.Sun: bg = UITheme.Sun; fg = UITheme.Ink; break;
                case ButtonStyle.Ghost: bg = new Color(1f, 1f, 1f, 0f); fg = UITheme.Ink; break;
                case ButtonStyle.Light: bg = UITheme.Cream; fg = UITheme.Ink; break;
                case ButtonStyle.Danger: bg = UITheme.Danger; fg = UITheme.White; break;
                case ButtonStyle.Dark: bg = UITheme.WithAlpha(UITheme.Night, 0.78f); fg = UITheme.White; break;
                default: bg = UITheme.Coral; fg = UITheme.White; break;
            }
        }
    }

    /// <summary>
    /// Runs a per-frame step for a component that handles pointer events, and switches itself off when the step
    /// reports it is finished. An event handler must never disable itself to save its Update: uGUI only sends
    /// pointer events to enabled behaviours, so a button that switched itself off once its press animation had
    /// settled (one frame after it was created) never heard another tap.
    /// </summary>
    public sealed class UIDriver : MonoBehaviour
    {
        Func<bool> step;

        /// <summary>Adds a sleeping driver to the owner's GameObject. 'step' returns true while it wants more frames.</summary>
        public static UIDriver For(Component owner, Func<bool> step)
        {
            var d = owner.gameObject.AddComponent<UIDriver>();
            d.step = step;
            d.enabled = false;
            return d;
        }

        public void Wake() { if (!enabled) enabled = true; }

        void Update() { if (step == null || !step()) enabled = false; }
    }

    /// <summary>Button with a springy press, sound and haptic tick built in.</summary>
    /// <summary>
    /// Grows a control's touch area to a finger-sized minimum without changing how it looks: the graphic's
    /// raycast padding is pushed outwards until the area is at least <see cref="UITheme.MinHit"/> square.
    /// It follows size changes, and masks (scroll views) still clip the extra margin.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class HitArea : MonoBehaviour
    {
        public Graphic Target;
        public float Min = UITheme.MinHit;

        public static HitArea Ensure(Graphic g, float min = UITheme.MinHit)
        {
            if (g == null) return null;
            HitArea h = g.GetComponent<HitArea>();
            if (h == null) h = g.gameObject.AddComponent<HitArea>();
            h.Target = g; h.Min = min;
            h.Apply();
            return h;
        }

        /// <summary>Padding (left, bottom, right, top; negative grows) that brings a w x h rect up to min.</summary>
        public static Vector4 PaddingFor(float w, float h, float min)
        {
            PlanetResort.Core.Ergonomics.HitPadding(w, h, min, out float x, out float y);
            return new Vector4(-x, -y, -x, -y);
        }

        void OnEnable() { Apply(); } // sizes worked out while the screen was hidden send no callback
        void OnRectTransformDimensionsChange() { Apply(); }
        void OnTransformParentChanged() { Apply(); }

        public void Apply()
        {
            if (Target == null) return;
            var self = (RectTransform)transform;
            Rect r = self.rect;
            if (r.width <= 0f && r.height <= 0f) return; // not laid out yet
            Gaps(self, out float gx, out float gy);
            PlanetResort.Core.Ergonomics.HitPadding(r.width, r.height, Min, gx, gy, out float x, out float y);
            Target.raycastPadding = new Vector4(-x, -y, -x, -y);
        }

        /// <summary>
        /// The room between this control and its neighbours (negative = no limit), so neither a tight strip of
        /// swatches nor a column of sliders ever has two touch areas overlapping. Along the axis its own row or
        /// column lays it out, that is the group's spacing; across it, the control's slack inside its row plus the
        /// spacing between rows, when an outer stack lays the rows out.
        /// </summary>
        static void Gaps(RectTransform self, out float gx, out float gy)
        {
            gx = gy = -1f;
            Transform parent = self.parent;
            LayoutGroup g = Group(parent);
            if (g == null) return;
            if (g is GridLayoutGroup grid) { gx = Mathf.Max(0f, grid.spacing.x); gy = Mathf.Max(0f, grid.spacing.y); return; }
            if (g is HorizontalLayoutGroup hg) { gx = Mathf.Max(0f, hg.spacing); gy = Across(self, parent, false); }
            else if (g is VerticalLayoutGroup vg) { gy = Mathf.Max(0f, vg.spacing); gx = Across(self, parent, true); }
        }

        static float Across(RectTransform self, Transform line, bool horizontal)
        {
            LayoutGroup outer = Group(line.parent);
            if (outer == null) return -1f;
            float spacing;
            if (horizontal && outer is HorizontalLayoutGroup oh) spacing = oh.spacing;
            else if (!horizontal && outer is VerticalLayoutGroup ov) spacing = ov.spacing;
            else if (outer is GridLayoutGroup og) spacing = horizontal ? og.spacing.x : og.spacing.y;
            else return -1f;
            Rect lr = ((RectTransform)line).rect, sr = self.rect;
            float slack = horizontal ? lr.width - sr.width : lr.height - sr.height;
            return Mathf.Max(0f, slack) + Mathf.Max(0f, spacing);
        }

        static LayoutGroup Group(Transform t)
        {
            if (t == null) return null;
            LayoutGroup g = t.GetComponent<LayoutGroup>();
            return g != null && g.enabled ? g : null;
        }
    }

    public sealed class UIButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        public Action OnClick;
        /// <summary>Called when a disabled button is tapped, e.g. to explain why (not enough money).</summary>
        public Action OnDeniedClick;
        public Image Background { get; private set; }
        public Text LabelText { get; private set; }
        public Text IconText { get; private set; }
        /// <summary>Sound played on click; set to null for silent buttons that play their own.</summary>
        public Sfx? ClickSound = Sfx.Tap;

        bool interactable = true, pressed, selected;
        float scale = 1f, target = 1f, velocity, shake;
        ButtonStyle style;
        Color bg, fg;
        Image badge;
        RectTransform row;
        UIDriver driver;

        static bool Calm => App.Settings != null && App.Settings.ReduceMotion;

        public bool Interactable
        {
            get => interactable;
            set { interactable = value; Paint(); }
        }

        /// <summary>Highlighted state for tabs and toggles-as-buttons.</summary>
        public bool Selected
        {
            get => selected;
            set { selected = value; Paint(); }
        }

        public void Build(string label, string icon, ButtonStyle style, float height, bool round)
        {
            this.style = style;
            UI.ButtonColors(style, out bg, out fg);
            Background = gameObject.AddComponent<Image>();
            Background.sprite = round ? UISprites.Circle : UISprites.Rounded(Mathf.Min(UITheme.Radius, height * 0.5f));
            if (!round) Background.type = Image.Type.Sliced;
            Background.raycastTarget = true;
            HitArea.Ensure(Background);
            row = UI.HStack(transform, "Row", 12f, 0f, TextAnchor.MiddleCenter);
            row.Stretch(round ? 0f : 28f, 0f, round ? 0f : 28f, 0f);
            if (!string.IsNullOrEmpty(icon))
            {
                IconText = UI.Icon(row, icon, Mathf.RoundToInt(height * (round ? 0.5f : 0.46f)), fg);
                IconText.Size(IconText.fontSize, IconText.fontSize);
            }
            if (!string.IsNullOrEmpty(label)) LabelText = UI.Line(row, label, height >= 96f ? UITheme.Body : UITheme.Small, fg, true, TextAnchor.MiddleCenter);
            Paint();
        }

        public void SetLabel(string text) { if (LabelText != null) LabelText.text = text; }
        public void SetIcon(string icon) { if (IconText != null) IconText.SetIcon(icon); }

        public void SetStyle(ButtonStyle s) { style = s; UI.ButtonColors(s, out bg, out fg); Paint(); }

        /// <summary>Overrides the resting background colour, and keeps it through Interactable/Selected changes.</summary>
        public void SetBackground(Color color) { bg = color; Paint(); }

        /// <summary>Small attention dot in the corner (new unlocks, pending alerts).</summary>
        public void SetBadge(bool on, Color? color = null)
        {
            if (on && badge == null)
            {
                badge = UI.Image(transform, "Dot", UISprites.Circle, color ?? UITheme.Danger);
                badge.rectTransform.Pin(new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-10f, -10f), new Vector2(28f, 28f));
                badge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            if (badge != null) { badge.gameObject.SetActive(on); if (color.HasValue) badge.color = color.Value; }
        }

        void Paint()
        {
            if (Background == null) return;
            Color b = bg, f = fg;
            if (selected) { b = UITheme.Ink; f = UITheme.White; }
            if (!interactable) { b = style == ButtonStyle.Ghost ? b : UITheme.Disabled; f = style == ButtonStyle.Ghost ? UITheme.Disabled : UITheme.Paper; }
            else if (pressed)
            {
                // A visible press even for flat styles, where the scale alone barely registers.
                if (b.a < 0.05f) b = UITheme.WithAlpha(UITheme.Sand, 0.9f);
                else b = UITheme.Darken(b, 0.9f);
            }
            Background.color = b;
            if (LabelText != null) LabelText.color = f;
            if (IconText != null) IconText.color = f;
        }

        void Animate()
        {
            if (driver == null) driver = UIDriver.For(this, Step);
            driver.Wake();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!interactable) return;
            pressed = true; Paint();
            if (!Calm) { target = 0.94f; Animate(); }
        }

        public void OnPointerUp(PointerEventData e) { if (pressed) { pressed = false; Paint(); } target = 1f; Animate(); }
        public void OnPointerExit(PointerEventData e) { if (pressed) { pressed = false; Paint(); target = 1f; Animate(); } }

        public void OnPointerClick(PointerEventData e)
        {
            if (!interactable)
            {
                Audio.Play(Sfx.Deny, 0.6f);
                Haptics.Warning();
                // A short "no" shake of the contents (the button itself is placed by its layout).
                if (!Calm && row != null) { shake = 1f; Animate(); }
                OnDeniedClick?.Invoke();
                return;
            }
            if (ClickSound.HasValue) Audio.Play(ClickSound.Value);
            Haptics.Selection();
            // Release with a springy overshoot rather than a one-frame jump.
            if (!Calm) { velocity = 3.2f; target = 1f; Animate(); }
            OnClick?.Invoke();
        }

        void OnDisable()
        {
            scale = target = 1f; velocity = 0f; shake = 0f; pressed = false;
            transform.localScale = Vector3.one;
            if (row != null) row.anchoredPosition = new Vector2(0f, row.anchoredPosition.y);
            if (driver != null) driver.enabled = false;
            Paint();
        }

        bool Step()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            // Critically-damped-ish spring toward the target scale.
            float accel = (target - scale) * 520f - velocity * 34f;
            velocity += accel * dt;
            scale += velocity * dt;
            bool settled = Mathf.Abs(scale - target) < 0.002f && Mathf.Abs(velocity) < 0.02f;
            if (settled) { scale = target; velocity = 0f; }
            transform.localScale = new Vector3(scale, scale, 1f);

            if (shake > 0f && row != null)
            {
                shake = Mathf.Max(0f, shake - dt * 4f);
                float x = Mathf.Sin((1f - shake) * Mathf.PI * 6f) * 14f * shake;
                row.anchoredPosition = new Vector2(x, row.anchoredPosition.y);
            }
            return !settled || shake > 0f;
        }
    }

    /// <summary>
    /// A scroll view that only takes drags along its own direction. A drag across it goes on to whatever holds
    /// it: an up-and-down swipe that starts on a sideways strip of swatches still scrolls the list around it, or
    /// pulls its sheet down to close, instead of being swallowed by a strip that cannot move that way.
    /// </summary>
    public sealed class UIScroll : ScrollRect
    {
        bool across;

        public override void OnInitializePotentialDrag(PointerEventData e)
        {
            // Touching the outer list stops its fling too, wherever the finger lands.
            Up(e, ExecuteEvents.initializePotentialDrag);
            base.OnInitializePotentialDrag(e);
        }

        public override void OnBeginDrag(PointerEventData e)
        {
            Vector2 d = e.position - e.pressPosition;
            bool sideways = Mathf.Abs(d.x) >= Mathf.Abs(d.y);
            across = horizontal != vertical && (horizontal ? !sideways : sideways);
            if (across) Up(e, ExecuteEvents.beginDragHandler);
            else base.OnBeginDrag(e);
        }

        public override void OnDrag(PointerEventData e)
        {
            if (across) Up(e, ExecuteEvents.dragHandler);
            else base.OnDrag(e);
        }

        public override void OnEndDrag(PointerEventData e)
        {
            if (!across) { base.OnEndDrag(e); return; }
            across = false;
            Up(e, ExecuteEvents.endDragHandler);
        }

        void Up<T>(PointerEventData e, ExecuteEvents.EventFunction<T> f) where T : IEventSystemHandler
        {
            Transform p = transform.parent;
            if (p == null) return;
            GameObject target = ExecuteEvents.GetEventHandler<T>(p.gameObject);
            if (target != null) ExecuteEvents.Execute(target, e, f);
        }
    }

    /// <summary>
    /// A slider that behaves on a touch screen. Unity's own jumps the moment a finger lands and claims every
    /// drag, so scrolling a settings list across a volume slider changes the volume. This one waits: a tap
    /// sets the value where you tapped, a sideways drag slides it, and an up-and-down drag scrolls the list.
    /// </summary>
    public sealed class UISlider : Slider, IPointerClickHandler, IBeginDragHandler, IEndDragHandler
    {
        ScrollRect scroll;
        bool toScroll, sliding;

        ScrollRect Outer()
        {
            ScrollRect s = transform.parent != null ? transform.parent.GetComponentInParent<ScrollRect>() : null;
            return s != null && s.vertical ? s : null;
        }

        /// <summary>Whether a drag that has moved by 'delta' is a scroll of the list rather than a slide.</summary>
        public static bool IsScroll(Vector2 delta) => PlanetResort.Core.Ergonomics.IsVerticalDrag(delta.x, delta.y);

        public override void OnInitializePotentialDrag(PointerEventData e)
        {
            e.useDragThreshold = true; // the base turns it off, which is what makes it grab every touch
            scroll = Outer();
            if (scroll != null) scroll.OnInitializePotentialDrag(e);
        }

        // Deliberately does not move the value on touch-down: the finger may be about to scroll.
        public override void OnPointerDown(PointerEventData e) { }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.dragging || !IsActive() || !IsInteractable() || e.button != PointerEventData.InputButton.Left) return;
            base.OnPointerDown(e); // jumps to the tap
            base.OnPointerUp(e);
            Haptics.Selection();
        }

        public void OnBeginDrag(PointerEventData e)
        {
            scroll = Outer();
            toScroll = scroll != null && IsScroll(e.position - e.pressPosition);
            if (toScroll) { scroll.OnBeginDrag(e); return; }
            sliding = true;
            base.OnPointerDown(e); // grabs the knob where it was touched, or jumps to the finger
        }

        public override void OnDrag(PointerEventData e)
        {
            if (toScroll) { if (scroll != null) scroll.OnDrag(e); return; }
            if (sliding) base.OnDrag(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (toScroll && scroll != null) scroll.OnEndDrag(e);
            toScroll = sliding = false;
        }
    }

    public sealed class UIToggle : MonoBehaviour, IPointerClickHandler
    {
        public bool Value { get; private set; }
        Action<bool> onChange;
        Image track, knob;
        float pos, target;
        UIDriver driver;

        public void Build(string label, bool value, Action<bool> onChange)
        {
            this.onChange = onChange; Value = value;
            var hit = gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
            HitArea.Ensure(hit);
            Text l = UI.Label(transform, label, UITheme.Body);
            l.rectTransform.Stretch(0f, 0f, 150f, 0f);
            track = UI.Image(transform, "Track", UISprites.Rounded(30), UITheme.Sand);
            track.rectTransform.Pin(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(124f, 64f));
            knob = UI.Image(track.transform, "Knob", UISprites.Circle, UITheme.White);
            knob.rectTransform.Pin(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(32f, 0f), new Vector2(52f, 52f));
            pos = target = value ? 1f : 0f;
            driver = UIDriver.For(this, Step);
            Paint();
        }

        public void Set(bool value, bool notify = false)
        {
            Value = value; target = value ? 1f : 0f;
            if (App.Settings != null && App.Settings.ReduceMotion) { pos = target; Paint(); }
            else if (driver != null) driver.Wake();
            if (notify) onChange?.Invoke(value);
        }

        public void OnPointerClick(PointerEventData e)
        {
            Set(!Value, true);
            Audio.Play(Sfx.Toggle); Haptics.Selection();
        }

        void OnDisable() { pos = target; if (track != null) Paint(); }

        void Paint()
        {
            track.color = Color.Lerp(UITheme.Sand, UITheme.Teal, pos);
            float eased = UITween.Evaluate(Ease.InOutCubic, pos);
            knob.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(32f, 92f, eased), 0f);
        }

        bool Step()
        {
            pos = Mathf.MoveTowards(pos, target, Time.unscaledDeltaTime * 6f);
            Paint();
            return pos != target;
        }
    }

    public sealed class UIBar : MonoBehaviour
    {
        Image fill; RectTransform fillRt;
        float shown = -1f, target;
        public bool Smooth = true;

        public void Build(Color fillColor, float height)
        {
            Image bg = gameObject.AddComponent<Image>();
            bg.sprite = UISprites.Rounded(height * 0.5f); bg.type = Image.Type.Sliced; bg.color = UITheme.Sand; bg.raycastTarget = false;
            fill = UI.Image(transform, "Fill", UISprites.Rounded(height * 0.5f), fillColor);
            fillRt = fill.rectTransform;
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(0f, 1f); fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
        }

        public Color Color { get => fill.color; set => fill.color = value; }

        public float Value
        {
            get => target;
            set
            {
                target = Mathf.Clamp01(value);
                if (shown < 0f || !Smooth) { shown = target; Apply(); } else enabled = true;
            }
        }

        void Apply()
        {
            fillRt.anchorMax = new Vector2(Mathf.Max(shown, 0.0001f), 1f);
            fill.enabled = shown > 0.005f;
        }

        void Update()
        {
            shown = Mathf.Lerp(shown, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f));
            if (Mathf.Abs(shown - target) < 0.002f) { shown = target; enabled = false; }
            Apply();
        }
    }

    /// <summary>Tiny tween runner on unscaled time (so menus animate while the game is paused).</summary>
    public static class UITween
    {
        public static float Evaluate(Ease ease, float t)
        {
            t = Mathf.Clamp01(t);
            switch (ease)
            {
                case Ease.OutCubic: { float u = 1f - t; return 1f - u * u * u; }
                case Ease.InCubic: return t * t * t;
                case Ease.InOutCubic: return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
                case Ease.OutBack: { const float c1 = 1.70158f, c3 = c1 + 1f; float u = t - 1f; return 1f + c3 * u * u * u + c1 * u * u; }
                case Ease.OutElastic:
                    if (t <= 0f) return 0f; if (t >= 1f) return 1f;
                    return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * (2f * Mathf.PI / 3f)) + 1f;
                default: return t;
            }
        }

        static bool Instant => App.Settings != null && App.Settings.ReduceMotion;

        /// <summary>Runs step(0..1 eased) over 'duration' seconds on the UI root. Returns the coroutine so it can be stopped.</summary>
        public static Coroutine Run(float duration, Action<float> step, Action done = null, Ease ease = Ease.OutCubic, float delay = 0f)
        {
            UIRoot host = UIRoot.Instance;
            if (host == null || !host.isActiveAndEnabled) { step?.Invoke(1f); done?.Invoke(); return null; }
            // Reduce Motion removes the animation, not the wait: timed hides must still be timed.
            return host.StartCoroutine(Routine(Instant ? 0f : duration, step, done, ease, delay));
        }

        static IEnumerator Routine(float duration, Action<float> step, Action done, Ease ease, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            float t = 0f;
            while (t < duration)
            {
                step?.Invoke(Evaluate(ease, t / duration));
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            step?.Invoke(1f);
            done?.Invoke();
        }

        public static void Stop(Coroutine c) { if (c != null && UIRoot.Instance != null) UIRoot.Instance.StopCoroutine(c); }

        public static Coroutine Fade(CanvasGroup g, float to, float duration = 0.2f, Action done = null)
        {
            if (g == null) return null;
            float from = g.alpha;
            return Run(duration, t => { if (g != null) g.alpha = Mathf.Lerp(from, to, t); }, done);
        }

        /// <summary>Pop-in: scale from 'from' to 1 with a little overshoot.</summary>
        public static Coroutine Pop(Transform tr, float from = 0.8f, float duration = 0.28f)
        {
            if (tr == null) return null;
            return Run(duration, t => { if (tr != null) { float s = Mathf.LerpUnclamped(from, 1f, t); tr.localScale = new Vector3(s, s, 1f); } }, null, Ease.OutBack);
        }

        public static Coroutine Move(RectTransform rt, Vector2 from, Vector2 to, float duration = 0.3f, Ease ease = Ease.OutCubic, Action done = null)
        {
            if (rt == null) return null;
            return Run(duration, t => { if (rt != null) rt.anchoredPosition = Vector2.LerpUnclamped(from, to, t); }, done, ease);
        }

        /// <summary>Counts a number label up or down to a new value.</summary>
        public static Coroutine Count(Text label, double from, double to, Func<double, string> format, float duration = 0.5f)
        {
            if (label == null) return null;
            return Run(duration, t => { if (label != null) label.text = format(from + (to - from) * t); });
        }
    }
}
