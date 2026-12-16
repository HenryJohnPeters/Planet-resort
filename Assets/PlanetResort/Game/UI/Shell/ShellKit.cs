using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlanetResort.Game
{
    /// <summary>
    /// Two extra canvas layers owned by the shell. 'Under' sits just below the kit's modal layer and holds
    /// the main menu, showcase and postcard overlays, so settings and dialogs open on top of them.
    /// 'ModalHost' sits above everything (including full-screen menus) and holds the shell's modal cards
    /// and dialogs; 'Toasts' is the safe-area rect above those.
    /// </summary>
    public static class ShellLayers
    {
        public static UIRoot Root { get; private set; }
        public static RectTransform Under { get; private set; }
        public static RectTransform ModalHost { get; private set; }
        public static RectTransform Toasts { get; private set; }

        public static void Build(UIRoot root)
        {
            Root = root;
            Under = UI.Rect("Shell", root.Full).Stretch();
            Under.SetSiblingIndex(root.ModalLayer.GetSiblingIndex());
            Under.gameObject.AddComponent<ShellGestures>();
            RectTransform top = UI.Rect("Shell Top", root.Full).Stretch();
            top.SetAsLastSibling();
            ModalHost = UI.Rect("Modals", top).Stretch();
            Toasts = ShellKit.SafeRect(top, root);
            Toasts.name = "Toasts";
        }
    }

    /// <summary>Keeps a rect glued to the device safe area. The parent must cover the whole screen.</summary>
    public sealed class ShellSafeArea : MonoBehaviour
    {
        UIRoot root;

        public void Init(UIRoot uiRoot)
        {
            root = uiRoot;
            root.LayoutChanged += Apply;
            Apply();
        }

        void OnDestroy() { if (root != null) root.LayoutChanged -= Apply; }

        void Apply()
        {
            if (root == null || root.Safe == null) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = root.Safe.anchorMin; rt.anchorMax = root.Safe.anchorMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// Sits on the rect a centred card lives in and keeps the card inside it: never wider or taller than the
    /// space available, never larger than its design size. A MaxHeight of zero leaves the height to the
    /// card's own ContentSizeFitter.
    /// </summary>
    public sealed class ShellCardSizer : UIBehaviour
    {
        public RectTransform Card;
        public float MaxWidth = 960f, MaxHeight, Margin = 40f;

        protected override void OnEnable() { base.OnEnable(); Apply(); }
        protected override void OnRectTransformDimensionsChange() { base.OnRectTransformDimensionsChange(); Apply(); }

        public void Apply()
        {
            if (Card == null) return;
            Rect r = ((RectTransform)transform).rect;
            if (r.width <= 1f || r.height <= 1f) return;
            Vector2 size = Card.sizeDelta;
            size.x = Mathf.Max(320f, Mathf.Min(MaxWidth, r.width - Margin * 2f));
            if (MaxHeight > 0f) size.y = Mathf.Max(320f, Mathf.Min(MaxHeight, r.height - Margin * 2f));
            if (size != Card.sizeDelta) Card.sizeDelta = size;
        }
    }

    /// <summary>Segmented control: a row of mutually exclusive choices.</summary>
    public sealed class ShellSegmented : MonoBehaviour
    {
        UIButton[] buttons;
        Action<int> onChange;
        public int Index { get; private set; }

        public static ShellSegmented Create(Transform parent, string[] labels, int selected, Action<int> onChange, float height = 88f)
        {
            RectTransform row = UI.HStack(parent, "Segmented", 6f, 6f, TextAnchor.MiddleCenter);
            var bg = row.gameObject.AddComponent<Image>();
            bg.sprite = UISprites.Rounded(UITheme.Radius); bg.type = Image.Type.Sliced; bg.color = UITheme.Sand; bg.raycastTarget = true;
            row.Size(-1f, height);
            var seg = row.gameObject.AddComponent<ShellSegmented>();
            seg.onChange = onChange;
            seg.buttons = new UIButton[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                UIButton b = UI.Button(row, labels[i], null, ButtonStyle.Ghost, () => seg.Pick(index), height - 12f);
                b.Size(-1f, -1f, 1f);
                b.ClickSound = Sfx.Tab;
                seg.buttons[i] = b;
            }
            seg.Set(selected);
            return seg;
        }

        void Pick(int index)
        {
            if (index == Index) return;
            Set(index);
            onChange?.Invoke(index);
        }

        /// <summary>Selects without notifying.</summary>
        public void Set(int index)
        {
            Index = Mathf.Clamp(index, 0, buttons.Length - 1);
            for (int i = 0; i < buttons.Length; i++) buttons[i].Selected = i == Index;
        }

        public void SetInteractable(bool on)
        {
            foreach (UIButton b in buttons) b.Interactable = on;
            if (on) Set(Index);
        }
    }

    /// <summary>A handful of softly twinkling dots for dark backdrops.</summary>
    public sealed class ShellStars : MonoBehaviour
    {
        Image[] stars; float[] phase, speed, baseAlpha;

        public static ShellStars Create(Transform parent, int count, int seed)
        {
            RectTransform rt = UI.Rect("Stars", parent).Stretch();
            var field = rt.gameObject.AddComponent<ShellStars>();
            var rng = new System.Random(seed);
            field.stars = new Image[count]; field.phase = new float[count]; field.speed = new float[count]; field.baseAlpha = new float[count];
            for (int i = 0; i < count; i++)
            {
                float size = 4f + (float)rng.NextDouble() * 8f;
                Color tint = rng.Next(5) == 0 ? UITheme.Sun : UITheme.White;
                Image dot = UI.Image(rt, "Star", UISprites.Circle, tint);
                var anchor = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble());
                dot.rectTransform.Pin(anchor, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
                field.stars[i] = dot;
                field.phase[i] = (float)rng.NextDouble() * 6.28f;
                field.speed[i] = 0.6f + (float)rng.NextDouble() * 1.6f;
                field.baseAlpha[i] = 0.35f + (float)rng.NextDouble() * 0.55f;
                dot.color = UITheme.WithAlpha(tint, field.baseAlpha[i] * 0.8f);
            }
            return field;
        }

        void Update()
        {
            if (App.Settings != null && App.Settings.ReduceMotion) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < stars.Length; i++)
            {
                Color c = stars[i].color;
                c.a = baseAlpha[i] * (0.6f + 0.4f * Mathf.Sin(phase[i] + t * speed[i]));
                stars[i].color = c;
            }
        }
    }

    /// <summary>
    /// Sits above the build and camera gesture handlers while a cinematic overlay (showcase, postcard mode)
    /// has claimed it. Taps and long presses are swallowed, so nothing gets selected or picked up behind the
    /// overlay, and reported; drags and pinches are reported and then left to the camera.
    /// One permanent instance: it never registers or unregisters mid-gesture, which the input router's
    /// handler loop would not survive.
    /// </summary>
    public sealed class ShellGestures : GestureHandler
    {
        public static ShellGestures Instance { get; private set; }

        object owner;
        Action tapped, moved;

        public override int Priority => 100;

        protected override void OnEnable() { base.OnEnable(); Instance = this; }

        public static void Claim(object owner, Action tapped, Action moved)
        {
            if (Instance == null) return;
            Instance.owner = owner; Instance.tapped = tapped; Instance.moved = moved;
        }

        public static void Release(object owner)
        {
            if (Instance == null || !ReferenceEquals(Instance.owner, owner)) return;
            Instance.owner = null; Instance.tapped = null; Instance.moved = null;
        }

        public override bool OnTap(Vector2 pos) { if (owner == null) return false; tapped?.Invoke(); return true; }
        public override bool OnLongPress(Vector2 pos) { if (owner == null) return false; tapped?.Invoke(); return true; }
        public override bool OnDragBegin(Vector2 startPos) { if (owner != null) moved?.Invoke(); return false; }
        public override bool OnTwoFinger(float pinch, float twistDegrees, Vector2 pan, Vector2 centre) { if (owner != null) moved?.Invoke(); return false; }
    }

    /// <summary>Small builders shared by the shell screens. Everything here is assembled from the UI kit.</summary>
    public static class ShellKit
    {
        public static bool Calm => App.Settings != null && App.Settings.ReduceMotion;

        /// <summary>A child of a full-screen rect that tracks the device safe area.</summary>
        public static RectTransform SafeRect(Transform parent, UIRoot root)
        {
            RectTransform rt = UI.Rect("Safe", parent).Stretch();
            rt.gameObject.AddComponent<ShellSafeArea>().Init(root);
            return rt;
        }

        /// <summary>
        /// Creates a kit screen. Modal and full-screen ones are hosted in the shell's top layer so they also cover the
        /// main menu and the showcase / postcard overlays (which live in 'Under', above the kit's overlay layer);
        /// within that layer, the most recently shown screen is on top.
        /// </summary>
        public static T CreateScreen<T>(UIRoot root) where T : UIScreen
        {
            T s = UIScreen.Create<T>(root);
            if (s.Kind != ScreenKind.Sheet && ShellLayers.ModalHost != null) s.transform.SetParent(ShellLayers.ModalHost, false);
            return s;
        }

        static void IgnoreLayout(Component c) { c.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; }

        /// <summary>
        /// Rounded surface with a soft shadow. Unlike UI.Panel the returned rect is the card itself, so it can
        /// carry its own layout group and size fitter; the background pieces ignore layout.
        /// </summary>
        public static RectTransform Card(Transform parent, Color color, float radius = UITheme.Radius)
        {
            RectTransform card = UI.Rect("Card", parent);
            Image shadow = UI.Image(card, "Shadow", UISprites.Shadow, new Color(0.05f, 0.07f, 0.16f, 0.5f));
            shadow.rectTransform.Stretch(-18f, -10f, -18f, -30f);
            IgnoreLayout(shadow);
            Image body = UI.Image(card, "Body", UISprites.Rounded(radius), color, true);
            body.rectTransform.Stretch();
            IgnoreLayout(body);
            return card;
        }

        /// <summary>Centred card inside a modal screen's content rect, kept within the safe area.</summary>
        public static RectTransform ModalCard(RectTransform content, UIRoot root, float maxWidth, float maxHeight, float margin = 40f)
        {
            RectTransform safe = SafeRect(content, root);
            RectTransform card = Card(safe, UITheme.Cream);
            var half = new Vector2(0.5f, 0.5f);
            card.Pin(half, half, Vector2.zero, new Vector2(maxWidth, maxHeight > 0f ? maxHeight : 400f));
            var sizer = safe.gameObject.AddComponent<ShellCardSizer>();
            sizer.Card = card; sizer.MaxWidth = maxWidth; sizer.MaxHeight = maxHeight; sizer.Margin = margin;
            sizer.Apply();
            return card;
        }

        /// <summary>Makes a card grow with its content: a padded vertical stack plus a height fitter.</summary>
        public static void StackCard(RectTransform card, float padding, float spacing)
        {
            var g = card.gameObject.AddComponent<VerticalLayoutGroup>();
            int p = (int)padding;
            g.padding = new RectOffset(p, p, p, p); g.spacing = spacing;
            g.childAlignment = TextAnchor.UpperCenter;
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = true; g.childForceExpandHeight = false;
            card.Fit(false, true);
        }

        public const float HeaderHeight = 124f;

        /// <summary>Title bar with a close button, docked to the top of a card.</summary>
        public static Text Header(RectTransform card, string title, Action onClose)
        {
            RectTransform header = UI.Rect("Header", card).Dock(1f, HeaderHeight);
            Text t = UI.Line(header, title, UITheme.H2, UITheme.Ink, true);
            t.rectTransform.Stretch(44f, 0f, 140f, 0f);
            UIButton close = UI.IconButton(header, "close", onClose, ButtonStyle.Ghost, 92f);
            close.Background.color = UITheme.Sand;
            close.ClickSound = null; // the screen plays its own close sound
            ((RectTransform)close.transform).Pin(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(92f, 92f));
            Image line = UI.Image(card, "Divider", UISprites.White, UITheme.Sand);
            line.rectTransform.Dock(1f, 3f, HeaderHeight, 36f);
            return t;
        }

        /// <summary>Scroll view filling a card below its header.</summary>
        public static ScrollRect BodyScroll(RectTransform card, out RectTransform content, float spacing = 20f, float padding = 32f)
        {
            ScrollRect scroll = UI.Scroll(card, "Scroll", true, out content, spacing, padding);
            ((RectTransform)scroll.transform).Stretch(0f, HeaderHeight + 4f, 0f, 22f);
            return scroll;
        }

        /// <summary>Padded vertical stack on a rounded background, for grouping rows inside a list.</summary>
        public static RectTransform Group(Transform parent, Color? color = null, float padding = 24f, float spacing = 12f)
        {
            RectTransform g = UI.VStack(parent, "Group", spacing, padding);
            var img = g.gameObject.AddComponent<Image>();
            img.sprite = UISprites.Rounded(UITheme.Radius); img.type = Image.Type.Sliced;
            img.color = color ?? UITheme.Paper; img.raycastTarget = false;
            return g;
        }

        /// <summary>Icon + heading used above each group of a settings-style list.</summary>
        public static Text SectionTitle(Transform parent, string title, string icon, Color? color = null)
        {
            RectTransform row = UI.HStack(parent, "Section " + title, 14f, 0f, TextAnchor.MiddleLeft);
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(8, 8, 12, 0);
            Color c = color ?? UITheme.Ink;
            UI.Icon(row, icon, 44, UITheme.TealDark).Size(44f, 44f);
            return UI.Line(row, title, UITheme.H3, c, true);
        }

        /// <summary>Small rounded tag that reports its own size to layout groups (no size fitter involved).</summary>
        public static RectTransform Tag(Transform parent, string text, Color background, Color? textColor = null, string icon = null)
        {
            RectTransform row = UI.HStack(parent, "Tag", 8f, 0f, TextAnchor.MiddleCenter);
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(18, 18, 6, 6);
            var bg = row.gameObject.AddComponent<Image>();
            bg.sprite = UISprites.Rounded(20f); bg.type = Image.Type.Sliced; bg.color = background; bg.raycastTarget = false;
            Color fg = textColor ?? UITheme.White;
            if (!string.IsNullOrEmpty(icon)) UI.Icon(row, icon, 28, fg).Size(28f, 28f);
            UI.Line(row, text, UITheme.Tiny, fg, true, TextAnchor.MiddleCenter);
            return row;
        }

        /// <summary>Quiet secondary button for cream surfaces: sand fill, ink label.</summary>
        public static UIButton SoftButton(Transform parent, string label, string icon, Action onClick, float height = UITheme.Touch)
        {
            UIButton b = UI.Button(parent, label, icon, ButtonStyle.Ghost, onClick, height);
            b.Background.color = UITheme.Sand;
            return b;
        }

        /// <summary>Text-only button in the warning colour, for destructive actions that sit behind a confirm.</summary>
        public static UIButton DangerLink(Transform parent, string label, string icon, Action onClick, float height = 84f)
        {
            UIButton b = UI.Button(parent, label, icon, ButtonStyle.Ghost, onClick, height);
            if (b.LabelText != null) b.LabelText.color = UITheme.Danger;
            if (b.IconText != null) b.IconText.color = UITheme.Danger;
            return b;
        }

        /// <summary>Label that keeps its design size regardless of the text-size setting (logos, postcard artwork).</summary>
        public static Text FixedText(Transform parent, string text, float size, Color color, bool bold, TextAnchor align = TextAnchor.MiddleCenter)
        {
            RectTransform rt = UI.Rect("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = bold ? UITheme.Bold : UITheme.Regular;
            t.text = text ?? "";
            t.fontSize = Mathf.Max(8, Mathf.RoundToInt(size));
            t.color = color; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; t.supportRichText = false;
            return t;
        }

        /// <summary>Drop shadow so light text stays readable over the live planet.</summary>
        public static T Shadowed<T>(T graphic, float distance = 3f, float alpha = 0.55f) where T : Graphic
        {
            var s = graphic.gameObject.AddComponent<Shadow>();
            s.effectColor = UITheme.WithAlpha(UITheme.Night, alpha);
            s.effectDistance = new Vector2(0f, -distance);
            return graphic;
        }

        /// <summary>Removes all children immediately as far as layout is concerned (they are destroyed at end of frame).</summary>
        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject go = t.GetChild(i).gameObject;
                go.SetActive(false);
                UnityEngine.Object.Destroy(go);
            }
        }

        /// <summary>Opaque night-sky background: deep navy, a soft glow rising from the horizon and a few stars.</summary>
        public static RectTransform Backdrop(Transform parent, int stars, int seed = 11)
        {
            Image bg = UI.Image(parent, "Backdrop", UISprites.White, UITheme.Night, true);
            bg.rectTransform.Stretch();
            Image glow = UI.Image(bg.transform, "Glow", UISprites.Gradient, UITheme.WithAlpha(UITheme.Hex("#3B3C8F"), 0.6f));
            glow.rectTransform.Stretch();
            Image horizon = UI.Image(bg.transform, "Horizon", UISprites.Gradient, UITheme.WithAlpha(UITheme.TealDark, 0.28f));
            horizon.rectTransform.anchorMin = Vector2.zero; horizon.rectTransform.anchorMax = new Vector2(1f, 0.38f);
            horizon.rectTransform.offsetMin = Vector2.zero; horizon.rectTransform.offsetMax = Vector2.zero;
            if (stars > 0) ShellStars.Create(bg.transform, stars, seed);
            return bg.rectTransform;
        }

        /// <summary>Vertical fade used to seat UI over the live planet. 'fromTop' puts the dark end at the top.</summary>
        public static Image Shade(Transform parent, float fromY, float toY, float alpha, bool fromTop)
        {
            Image img = UI.Image(parent, fromTop ? "Top Shade" : "Bottom Shade", UISprites.Gradient, UITheme.WithAlpha(UITheme.Night, alpha));
            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0f, fromY); rt.anchorMax = new Vector2(1f, toY);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            if (fromTop) rt.localScale = new Vector3(1f, -1f, 1f);
            return img;
        }

        public static Color Col(string hex, Color fallback)
        {
            return !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color c) ? c : fallback;
        }

        /// <summary>
        /// Runs an action after a real-time delay. (UITween's own delay collapses to zero when Reduce Motion is
        /// on, which is right for stagger but wrong for anything that has to stay readable for a while.)
        /// </summary>
        public static Coroutine After(float seconds, Action action)
        {
            UIRoot host = UIRoot.Instance;
            if (host == null || !host.isActiveAndEnabled) { action?.Invoke(); return null; }
            return host.StartCoroutine(AfterRoutine(seconds, action));
        }

        static IEnumerator AfterRoutine(float seconds, Action action)
        {
            if (seconds > 0f) yield return new WaitForSecondsRealtime(seconds);
            action?.Invoke();
        }

        public static string Plural(int n, string singular, string plural = null)
        {
            return n.ToString("N0") + " " + (n == 1 ? singular : plural ?? singular + "s");
        }

        public static string LevelLine(int level, string title, int guests)
        {
            string s = "Level " + level;
            if (!string.IsNullOrEmpty(title)) s += " · " + title;
            return s + " · " + Plural(guests, "guest");
        }
    }

    /// <summary>
    /// Brief, non-blocking message that works in every app state and above every screen. (The HUD has its
    /// own toasts for gameplay; these are for the menus, the shop and postcards.)
    /// </summary>
    public static class ShellToast
    {
        static RectTransform pill;
        static CanvasGroup group;
        static Text label, glyph;
        static int token;
        static Coroutine fade;

        static void Build()
        {
            pill = UI.HStack(ShellLayers.Toasts, "Shell Toast", 14f, 0f, TextAnchor.MiddleCenter);
            pill.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(30, 30, 20, 20);
            pill.Pin(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(600f, 84f));
            var bg = pill.gameObject.AddComponent<Image>();
            bg.sprite = UISprites.Rounded(UITheme.Radius); bg.type = Image.Type.Sliced;
            bg.color = UITheme.WithAlpha(UITheme.Night, 0.94f); bg.raycastTarget = false;
            pill.Fit(false, true);
            group = pill.Group();
            group.blocksRaycasts = false; group.interactable = false; group.alpha = 0f;
            glyph = UI.Icon(pill, "info", 40, UITheme.Sun);
            glyph.Size(40f, 40f);
            label = UI.Label(pill, "", UITheme.Small, UITheme.White, false, TextAnchor.MiddleCenter);
        }

        public static void Show(string text, string icon = null, float seconds = 2.8f)
        {
            if (ShellLayers.Toasts == null || string.IsNullOrEmpty(text)) return;
            if (pill == null) Build();
            label.text = text;
            bool hasIcon = !string.IsNullOrEmpty(icon);
            glyph.gameObject.SetActive(hasIcon);
            if (hasIcon) glyph.SetIcon(icon);
            float available = Mathf.Max(360f, ShellLayers.Toasts.rect.width - 72f);
            float wanted = label.preferredWidth + 60f + (hasIcon ? 54f : 0f) + 4f;
            pill.sizeDelta = new Vector2(Mathf.Min(Mathf.Min(960f, available), wanted), pill.sizeDelta.y);
            pill.gameObject.SetActive(true);
            pill.SetAsLastSibling();
            int mine = ++token;
            UITween.Stop(fade);
            fade = UITween.Fade(group, 1f, 0.18f);
            ShellKit.After(seconds, () =>
            {
                if (mine != token || pill == null) return;
                UITween.Stop(fade);
                fade = UITween.Fade(group, 0f, 0.3f, () => { if (mine == token && pill != null) pill.gameObject.SetActive(false); });
            });
        }

        /// <summary>Removes any toast at once (used just before a postcard is captured).</summary>
        public static void HideNow()
        {
            token++;
            if (pill == null) return;
            UITween.Stop(fade);
            group.alpha = 0f;
            pill.gameObject.SetActive(false);
        }
    }
}
