using UnityEngine;
using UnityEngine.UI;

namespace PlanetResort.Game
{
    /// <summary>
    /// The branded splash shown from the first frame, and the lighter overlay shown while switching planets.
    /// Both show the logo, a progress bar bound to App.LoadProgress and a rotating line of nonsense.
    /// </summary>
    public sealed class LoadingView : MonoBehaviour
    {
        public static readonly string[] Lines =
        {
            "Inflating palm trees…",
            "Polishing the ocean…",
            "Teaching aliens to queue…",
            "Ironing the beach towels…",
            "Untangling the fairy lights…",
            "Counting grains of sand. Twice.",
            "Warming the sea to 'just right'…",
            "Hiding the 'Wet Paint' signs…",
            "Calibrating sunsets…",
            "Briefing the seagulls…",
            "Refilling the volcano…",
            "Fluffing the clouds…",
            "Stocking tiny umbrellas…",
            "Convincing the tide to come back…",
            "Checking gravity is still on…",
            "Alphabetising the cocktail menu…",
        };

        const float LineSeconds = 1.9f;

        UIRoot root;
        bool splash, visible, chimed;
        CanvasGroup group;
        BrandLogo logo;
        Text line;
        UIBar bar;
        float lineTimer, lineFade = 1f;
        int lineIndex;
        Coroutine fade;

        public static LoadingView Create(UIRoot root, bool splash)
        {
            RectTransform rt = UI.Rect(splash ? "Splash" : "Loading", root.OverlayLayer).Stretch();
            var view = rt.gameObject.AddComponent<LoadingView>();
            view.root = root; view.splash = splash;
            view.Build();
            return view;
        }

        void Build()
        {
            var rt = (RectTransform)transform;
            group = rt.Group();
            if (splash) ShellKit.Backdrop(rt, 34, 7);
            else
            {
                Image scrim = UI.Image(rt, "Scrim", UISprites.White, UITheme.WithAlpha(UITheme.Night, 0.95f), true);
                scrim.rectTransform.Stretch();
            }
            RectTransform safe = ShellKit.SafeRect(rt, root);
            logo = BrandLogo.Create(safe, splash ? 300f : 190f, true, splash ? "Your own little holiday planet" : null);

            line = UI.Label(safe, "", UITheme.Body, UITheme.Cream, false, TextAnchor.MiddleCenter);
            RectTransform lr = line.rectTransform;
            lr.anchorMin = new Vector2(0f, 0.2f); lr.anchorMax = new Vector2(1f, 0.2f); lr.pivot = new Vector2(0.5f, 0.5f);
            lr.sizeDelta = new Vector2(-120f, 100f); lr.anchoredPosition = Vector2.zero;

            bar = UI.Bar(safe, UITheme.Sun, 14f);
            bar.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.16f);
            ((RectTransform)bar.transform).Pin(new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.5f), new Vector2(0f, -84f), new Vector2(460f, 14f));
            bar.Value = 0f;

            lineIndex = Random.Range(0, Lines.Length);
            line.text = Lines[lineIndex];
            root.LayoutChanged += Layout;
            Layout();

            visible = splash;
            if (!splash) { group.alpha = 0f; gameObject.SetActive(false); }
        }

        void OnDestroy() { if (root != null) root.LayoutChanged -= Layout; }

        void Start()
        {
            if (!splash) return;
            logo.PlayIntro(0.15f);
        }

        void Layout()
        {
            bool wide = root.Landscape;
            float scale = wide ? 0.8f : 1f;
            logo.Rt.Pin(new Vector2(0.5f, wide ? 0.63f : 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, logo.Size);
            logo.Rt.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>Fades the overlay in over whatever is on screen (planet switching).</summary>
        public void Show()
        {
            if (visible) return;
            visible = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            bar.Smooth = false; bar.Value = App.LoadProgress; bar.Smooth = true;
            NextLine();
            lineFade = 1f;
            group.blocksRaycasts = true;
            UITween.Stop(fade);
            fade = UITween.Fade(group, 1f, 0.2f);
        }

        public void Hide()
        {
            if (!visible) return;
            visible = false;
            group.blocksRaycasts = false;
            UITween.Stop(fade);
            fade = UITween.Fade(group, 0f, 0.35f, () => { if (this != null && !visible) gameObject.SetActive(false); });
        }

        /// <summary>Cross-fades the splash away for good.</summary>
        public void Dismiss()
        {
            visible = false;
            group.blocksRaycasts = false;
            bar.Value = 1f;
            UITween.Stop(fade);
            fade = UITween.Fade(group, 0f, 0.6f, () => { if (this != null) Destroy(gameObject); });
        }

        void NextLine()
        {
            lineIndex = (lineIndex + 1 + Random.Range(0, 3)) % Lines.Length;
            line.text = Lines[lineIndex];
            lineTimer = 0f;
            lineFade = ShellKit.Calm ? 1f : 0f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // The sound bank is synthesised in the background at startup; play the jingle once, as soon as it exists.
            if (splash && visible && !chimed && Audio.Ready)
            {
                chimed = true;
                Audio.Play(Sfx.Fanfare);
            }
            bar.Value = App.LoadProgress;
            lineTimer += dt;
            if (lineTimer >= LineSeconds) NextLine();
            if (lineFade < 1f)
            {
                lineFade = Mathf.Min(1f, lineFade + dt * 4f);
                line.color = UITheme.WithAlpha(UITheme.Cream, lineFade * 0.92f);
            }
        }
    }
}
