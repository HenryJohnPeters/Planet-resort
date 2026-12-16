using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetResort.Game
{
    /// <summary>
    /// The single canvas. Portrait-first with a 1080x1920 reference; in landscape it scales by height so
    /// controls keep their physical size. Content lives inside the device safe area, in fixed layers.
    /// On tablets and unfolded foldables the canvas gets more units across (see <see cref="ShortSideFor"/>),
    /// so buttons and text stay a comfortable physical size instead of growing with the glass.
    /// </summary>
    public sealed class UIRoot : MonoBehaviour
    {
        public static UIRoot Instance { get; private set; }

        public Canvas Canvas { get; private set; }
        public CanvasScaler Scaler { get; private set; }
        /// <summary>Full-screen rect (ignores notches): backgrounds, scrims, splash.</summary>
        public RectTransform Full { get; private set; }
        /// <summary>Safe-area rect: everything interactive goes under here.</summary>
        public RectTransform Safe { get; private set; }
        /// <summary>Floating world-anchored labels (money pops, speech bubbles). Not safe-area clipped.</summary>
        public RectTransform WorldLayer { get; private set; }
        public RectTransform HudLayer { get; private set; }
        public RectTransform PanelLayer { get; private set; }
        public RectTransform ModalLayer { get; private set; }
        public RectTransform ToastLayer { get; private set; }
        /// <summary>Splash, loading and full-screen menus. Full-screen (handles its own safe area).</summary>
        public RectTransform OverlayLayer { get; private set; }

        public bool Landscape { get; private set; }
        /// <summary>Raised when orientation, resolution or safe area changes.</summary>
        public event Action LayoutChanged;

        Rect lastSafe; int lastW, lastH;
        RectTransform safeTop;
        int modalDepth;
        readonly List<UIScreen> open = new List<UIScreen>();

        public static UIRoot Create(Transform parent)
        {
            var go = new GameObject("UI", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var root = go.AddComponent<UIRoot>();
            root.Build();
            return root;
        }

        void Build()
        {
            Instance = this;
            Canvas = gameObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            Canvas.pixelPerfect = false;
            Scaler = gameObject.AddComponent<CanvasScaler>();
            Scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            Scaler.referenceResolution = new Vector2(1080f, 1920f);
            Scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            gameObject.AddComponent<GraphicRaycaster>();

            Full = UI.Rect("Full", transform).Stretch();
            WorldLayer = UI.Rect("World", Full).Stretch();
            Safe = UI.Rect("Safe", Full).Stretch();
            HudLayer = UI.Rect("HUD", Safe).Stretch();
            PanelLayer = UI.Rect("Panels", Safe).Stretch();
            // Draw order, back to front: world labels, HUD, sheets, full-screen screens, modals, toasts.
            OverlayLayer = UI.Rect("Overlay", Full).Stretch();
            ModalLayer = UI.Rect("Modals", Full).Stretch();
            safeTop = UI.Rect("Safe (top)", Full).Stretch();
            ToastLayer = UI.Rect("Toasts", safeTop).Stretch();
            ApplyLayout();

            if (App.Settings != null)
            {
                appliedTextScale = App.Settings.TextScale;
                App.Settings.Changed += ApplyTextScale;
            }

            // The two halves of the interface register themselves here.
            ShellUI.Build(this);
            HudUI.Build(this);
        }

        void OnDestroy()
        {
            if (App.Settings != null) App.Settings.Changed -= ApplyTextScale;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH || Screen.safeArea != lastSafe) ApplyLayout();
        }

        void ApplyLayout()
        {
            lastW = Screen.width; lastH = Screen.height; lastSafe = Screen.safeArea;
            Landscape = Screen.width > Screen.height;
            // Portrait: scale with width. Landscape: scale with height, as if the phone were simply rotated.
            float shortSide = ShortSide(), k = shortSide / PhoneShortSide;
            Scaler.referenceResolution = Landscape ? new Vector2(1920f * k, shortSide) : new Vector2(shortSide, 1920f * k);
            Scaler.matchWidthOrHeight = Landscape ? 1f : 0f;
            Rect s = Screen.safeArea;
            if (s.width <= 0f || s.height <= 0f || lastW <= 0 || lastH <= 0) s = new Rect(0, 0, Mathf.Max(1, lastW), Mathf.Max(1, lastH));
            Safe.anchorMin = new Vector2(s.xMin / Mathf.Max(1, lastW), s.yMin / Mathf.Max(1, lastH));
            Safe.anchorMax = new Vector2(s.xMax / Mathf.Max(1, lastW), s.yMax / Mathf.Max(1, lastH));
            Safe.offsetMin = Vector2.zero; Safe.offsetMax = Vector2.zero;
            safeTop.anchorMin = Safe.anchorMin; safeTop.anchorMax = Safe.anchorMax;
            safeTop.offsetMin = Vector2.zero; safeTop.offsetMax = Vector2.zero;
            LayoutChanged?.Invoke();
        }

        /// <summary>Canvas units across the short side of a phone screen: what every layout is designed for.</summary>
        public const float PhoneShortSide = PlanetResort.Core.Ergonomics.PhoneShortSide;

        /// <summary>Canvas units across the short side of this screen, now.</summary>
        public static float ShortSide()
        {
            float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
            return ShortSideFor(Mathf.Min(w, h), Mathf.Max(w, h), Screen.dpi, Application.isMobilePlatform);
        }

        /// <summary>Canvas units across a screen's short side; see <see cref="PlanetResort.Core.Ergonomics.ShortSideUnits"/>.</summary>
        public static float ShortSideFor(float shortPx, float longPx, float dpi, bool trustDpi)
            => PlanetResort.Core.Ergonomics.ShortSideUnits(shortPx, longPx, dpi, trustDpi);

        float appliedTextScale = -1f;

        void ApplyTextScale()
        {
            // Settings.Changed fires for every setting (each step of a volume slider); walking the whole UI is
            // only needed when the text size itself changed. Labels created later read the scale themselves.
            float scale = App.Settings.TextScale;
            if (Mathf.Approximately(scale, appliedTextScale)) return;
            appliedTextScale = scale;
            foreach (ScaledText t in GetComponentsInChildren<ScaledText>(true)) t.Apply(scale);
        }

        /// <summary>Canvas units per screen pixel.</summary>
        public float PixelToCanvas => Canvas.scaleFactor > 0f ? 1f / Canvas.scaleFactor : 1f;

        /// <summary>Converts a screen position (pixels) to an anchoredPosition inside a full-stretch layer rect.</summary>
        public Vector2 ScreenToLayer(Vector2 screen, RectTransform layer)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out Vector2 local);
            return local;
        }

        // ------------------------------------------------------------------ modal bookkeeping

        /// <summary>World gestures are blocked while any modal is open.</summary>
        public void PushModal() { modalDepth++; TouchInput.Blocked = true; }

        public void PopModal()
        {
            modalDepth = Mathf.Max(0, modalDepth - 1);
            TouchInput.Blocked = modalDepth > 0;
        }

        public bool AnyModal => modalDepth > 0;

        internal void Track(UIScreen s, bool isOpen)
        {
            if (isOpen) { if (!open.Contains(s)) open.Add(s); } else open.Remove(s);
        }

        /// <summary>Closes the most recently opened closable screen (Android back button). Returns false if none.</summary>
        public bool Back()
        {
            for (int i = open.Count - 1; i >= 0; i--)
                if (open[i] != null && open[i].Closable) { open[i].Hide(); return true; }
            return false;
        }
    }

    public enum ScreenKind
    {
        /// <summary>Slides up from the bottom, world stays interactive around it (build menu, inspectors).</summary>
        Sheet,
        /// <summary>Centred card over a scrim; blocks the world (dialogs, settings, events).</summary>
        Modal,
        /// <summary>Covers the screen (main menu, planet select).</summary>
        Fullscreen
    }

    /// <summary>
    /// Base class for every panel. Subclasses build their widgets once in Build() and refresh in OnShow();
    /// showing, hiding, animation, scrim and input blocking are handled here.
    /// </summary>
    public abstract class UIScreen : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        public virtual ScreenKind Kind => ScreenKind.Sheet;
        /// <summary>Whether Back / tapping the scrim closes it.</summary>
        public virtual bool Closable => true;
        public event Action Shown, Hidden;

        protected UIRoot Root { get; private set; }
        protected RectTransform Rt { get; private set; }
        /// <summary>Parent your widgets to this.</summary>
        protected RectTransform Content { get; private set; }
        CanvasGroup group;
        Image scrim;
        bool built;
        Coroutine anim;

        /// <summary>Creates a hidden screen of the given type in the right layer.</summary>
        public static T Create<T>(UIRoot root) where T : UIScreen
        {
            var go = new GameObject(typeof(T).Name, typeof(RectTransform));
            var s = go.AddComponent<T>();
            s.Root = root;
            RectTransform layer = s.Kind == ScreenKind.Sheet ? root.PanelLayer : s.Kind == ScreenKind.Modal ? root.ModalLayer : root.OverlayLayer;
            s.Rt = (RectTransform)go.transform;
            s.Rt.SetParent(layer, false);
            s.Rt.Stretch();
            s.group = go.AddComponent<CanvasGroup>();
            if (s.Kind == ScreenKind.Modal)
            {
                s.scrim = UI.Image(s.Rt, "Scrim", UISprites.White, UITheme.Scrim, true);
                s.scrim.rectTransform.Stretch();
                var b = s.scrim.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { if (s.Closable) s.Hide(); });
            }
            s.Content = UI.Rect("Content", s.Rt).Stretch();
            go.SetActive(false);
            return s;
        }

        protected abstract void Build();
        protected virtual void OnShow() { }
        protected virtual void OnHide() { }

        public void Show()
        {
            if (IsOpen) { OnShow(); return; }
            if (!built) { built = true; Build(); }
            IsOpen = true;
            gameObject.SetActive(true);
            Rt.SetAsLastSibling();
            Root.Track(this, true);
            if (Kind != ScreenKind.Sheet) Root.PushModal();
            OnShow();
            UITween.Stop(anim);
            group.alpha = 0f; group.interactable = true; group.blocksRaycasts = true;
            Vector2 from = Kind == ScreenKind.Sheet ? new Vector2(0f, -120f) : Vector2.zero;
            Content.anchoredPosition = from;
            if (Kind == ScreenKind.Modal) Content.localScale = new Vector3(0.92f, 0.92f, 1f);
            anim = UITween.Run(0.22f, t =>
            {
                group.alpha = t;
                Content.anchoredPosition = Vector2.LerpUnclamped(from, Vector2.zero, t);
                if (Kind == ScreenKind.Modal) { float s = Mathf.LerpUnclamped(0.92f, 1f, t); Content.localScale = new Vector3(s, s, 1f); }
            }, null, Kind == ScreenKind.Modal ? Ease.OutBack : Ease.OutCubic);
            if (Kind != ScreenKind.Fullscreen) Audio.Play(Sfx.Open, 0.7f);
            Shown?.Invoke();
        }

        public void Hide()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Root.Track(this, false);
            if (Kind != ScreenKind.Sheet) Root.PopModal();
            OnHide();
            group.interactable = false; group.blocksRaycasts = false;
            UITween.Stop(anim);
            Vector2 to = Kind == ScreenKind.Sheet ? new Vector2(0f, -120f) : Vector2.zero;
            anim = UITween.Run(0.16f, t =>
            {
                group.alpha = 1f - t;
                Content.anchoredPosition = Vector2.LerpUnclamped(Vector2.zero, to, t);
            }, () => { if (!IsOpen) gameObject.SetActive(false); }, Ease.InCubic);
            if (Kind != ScreenKind.Fullscreen) Audio.Play(Sfx.Close, 0.6f);
            Hidden?.Invoke();
        }

        public void Toggle() { if (IsOpen) Hide(); else Show(); }
    }
}
