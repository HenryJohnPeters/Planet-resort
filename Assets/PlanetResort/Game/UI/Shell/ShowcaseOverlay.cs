using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Cinematic showcase: letterbox bars, a caption and nothing else. Any tap, drag or pinch returns to the
    /// game (a drag carries straight on as a normal camera drag). The one button starts a tourist's-eye tour
    /// that tags along behind a random guest and hops to another every so often.
    /// </summary>
    public sealed class ShowcaseOverlay : MonoBehaviour
    {
        const float HopSeconds = 15f, HintSeconds = 4.5f, FollowAltitude = 9f;

        UIRoot root;
        CanvasGroup group, captionGroup, hintGroup;
        RectTransform barTop, barBottom, captionBox, hintRt;
        Text title, subtitle;
        UIButton followButton;
        PlanetCamera cam;

        bool visible, exiting, exitRequested, following, repick;
        int guest = -1, guestId;
        float hopTimer, hiddenTimer, captionTimer, shownFor;
        float barHeight = 130f;
        Coroutine fade, slideTop, slideBottom, captionFade, hintFade;

        public static ShowcaseOverlay Create(UIRoot root)
        {
            RectTransform rt = UI.Rect("Showcase", ShellLayers.Under).Stretch();
            var overlay = rt.gameObject.AddComponent<ShowcaseOverlay>();
            overlay.root = root;
            overlay.Build();
            return overlay;
        }

        void Build()
        {
            var rt = (RectTransform)transform;
            group = rt.Group();
            group.alpha = 0f;

            // Full-bleed bars: they are meant to reach the physical edges, notch or not.
            barTop = UI.Image(rt, "Bar Top", UISprites.White, UITheme.Night).rectTransform;
            barBottom = UI.Image(rt, "Bar Bottom", UISprites.White, UITheme.Night).rectTransform;

            RectTransform safe = ShellKit.SafeRect(rt, root);
            captionBox = UI.VStack(safe, "Caption", 0f, 0f, TextAnchor.LowerLeft);
            captionBox.Fit(false, true);
            captionGroup = captionBox.Group();
            title = ShellKit.Shadowed(UI.Line(captionBox, "", UITheme.H2, UITheme.White, true), 4f, 0.7f);
            subtitle = ShellKit.Shadowed(UI.Line(captionBox, "", UITheme.Small, UITheme.WithAlpha(UITheme.White, 0.92f)), 3f, 0.7f);

            Text hint = UI.Line(safe, "Tap anywhere to return", UITheme.Small, UITheme.WithAlpha(UITheme.White, 0.8f), false, TextAnchor.MiddleCenter);
            hintRt = hint.rectTransform;
            hintGroup = hint.Group();

            followButton = UI.Button(safe, "Follow a guest", "directions_walk", ButtonStyle.Dark, ToggleFollow, 88f);

            root.LayoutChanged += Layout;
            Layout();
            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (root != null) root.LayoutChanged -= Layout;
            ShellGestures.Release(this);
            Unhook();
        }

        void Layout()
        {
            barHeight = root.Landscape ? 84f : 130f;
            barTop.anchorMin = new Vector2(0f, 1f); barTop.anchorMax = new Vector2(1f, 1f); barTop.pivot = new Vector2(0.5f, 1f);
            barTop.sizeDelta = new Vector2(0f, barHeight);
            barBottom.anchorMin = new Vector2(0f, 0f); barBottom.anchorMax = new Vector2(1f, 0f); barBottom.pivot = new Vector2(0.5f, 0f);
            barBottom.sizeDelta = new Vector2(0f, barHeight);
            if (visible) { barTop.anchoredPosition = Vector2.zero; barBottom.anchoredPosition = Vector2.zero; }

            captionBox.anchorMin = new Vector2(0f, 0f); captionBox.anchorMax = new Vector2(1f, 0f); captionBox.pivot = new Vector2(0.5f, 0f);
            captionBox.sizeDelta = new Vector2(-96f, captionBox.sizeDelta.y);
            captionBox.anchoredPosition = new Vector2(0f, barHeight + 28f);

            hintRt.Dock(0f, barHeight);

            bool left = App.Settings != null && App.Settings.LeftHanded;
            var corner = new Vector2(left ? 0f : 1f, 0f);
            var button = (RectTransform)followButton.transform;
            // In portrait the button sits above the caption so a long planet name never runs underneath it.
            float y = barHeight + (root.Landscape ? 28f : 190f);
            button.Pin(corner, corner, new Vector2(left ? 36f : -36f, y), new Vector2(360f, 88f));
        }

        // ------------------------------------------------------------------ show / hide

        public void SetVisible(bool on)
        {
            if (on == visible) return;
            visible = on;
            UITween.Stop(fade); UITween.Stop(slideTop); UITween.Stop(slideBottom); UITween.Stop(captionFade); UITween.Stop(hintFade);
            if (on)
            {
                gameObject.SetActive(true);
                exiting = false; exitRequested = false; following = false; repick = false; guest = -1; shownFor = 0f;
                Layout();
                Hook();
                ShellGestures.Claim(this, RequestExit, RequestExit);
                RefreshCaption();
                SetFollowLabel();
                group.alpha = 1f; group.blocksRaycasts = true;
                slideTop = UITween.Move(barTop, new Vector2(0f, barHeight), Vector2.zero, 0.45f);
                slideBottom = UITween.Move(barBottom, new Vector2(0f, -barHeight), Vector2.zero, 0.45f);
                captionGroup.alpha = 0f;
                captionFade = UITween.Run(0.7f, t => { if (captionGroup != null) captionGroup.alpha = t; }, null, Ease.OutCubic, 0.4f);
                hintGroup.alpha = 1f;
                Audio.Play(Sfx.Whoosh, 0.6f);
            }
            else
            {
                ShellGestures.Release(this);
                if (following && cam != null) { following = false; cam.StopFollow(); }
                following = false;
                Unhook();
                group.blocksRaycasts = false;
                slideTop = UITween.Move(barTop, barTop.anchoredPosition, new Vector2(0f, barHeight), 0.3f, Ease.InCubic);
                slideBottom = UITween.Move(barBottom, barBottom.anchoredPosition, new Vector2(0f, -barHeight), 0.3f, Ease.InCubic);
                fade = UITween.Fade(group, 0f, 0.3f, () => { if (this != null && !visible) gameObject.SetActive(false); });
            }
        }

        void Hook()
        {
            Unhook();
            cam = App.Session != null ? App.Session.Camera : null;
            if (cam == null) return;
            cam.ShowcaseEnded += OnCameraInterrupted;
            cam.UserMoved += OnCameraInterrupted;
            cam.FollowEnded += OnFollowEnded;
        }

        void Unhook()
        {
            if (cam == null) return;
            cam.ShowcaseEnded -= OnCameraInterrupted;
            cam.UserMoved -= OnCameraInterrupted;
            cam.FollowEnded -= OnFollowEnded;
            cam = null;
        }

        void OnCameraInterrupted() { RequestExit(); }

        /// <summary>
        /// Asks to leave showcase mode. Taps, the camera noticing a drag and the Back key can all ask in the same
        /// frame; the exit itself happens once, from Update, never from inside a gesture or camera callback.
        /// </summary>
        public void RequestExit() { if (visible && !exiting) exitRequested = true; }

        void Exit()
        {
            exitRequested = false;
            if (!visible || exiting || App.State != AppState.Showcase || App.Instance == null) return;
            exiting = true;
            if (following && cam != null) { following = false; cam.StopFollow(); }
            following = false;
            App.Instance.SetShowcase(false);
            // If the app refused (for example a planet is loading) stay usable rather than stuck.
            if (App.State == AppState.Showcase) exiting = false;
        }

        // ------------------------------------------------------------------ tourist's-eye tour

        void ToggleFollow()
        {
            if (exiting || cam == null || App.Session == null) return;
            if (following)
            {
                following = false; guest = -1;
                cam.SetShowcase(true, false, App.Session.PointOfInterest);
                SetFollowLabel();
                RefreshCaption();
                return;
            }
            if (!FollowSomeone())
                ShellToast.Show("Nobody is out and about just yet. Build a spaceport and they will come.", "directions_walk", 3.5f);
        }

        bool FollowSomeone()
        {
            GameSession session = App.Session;
            if (session == null || session.Sim == null || cam == null) return false;
            TouristSim tourists = session.Sim.Tourists;
            int pick = PickGuest(tourists, guest);
            if (pick < 0)
            {
                if (following)
                {
                    // The last guest in sight went indoors or home: back to the cinematic tour.
                    following = false; guest = -1;
                    cam.SetShowcase(true, false, session.PointOfInterest);
                    SetFollowLabel();
                    RefreshCaption();
                }
                return false;
            }
            int index = pick, id = tourists.Id[pick];
            PlanetView planet = session.Planet;
            guest = index; guestId = id;
            hopTimer = 0f; hiddenTimer = 0f;
            following = true;
            cam.Follow(() => planet.SurfacePoint(tourists.Pos[index], 0.15f), () => tourists.Alive(index, id), FollowAltitude);
            SetFollowLabel();
            RefreshCaption();
            return true;
        }

        /// <summary>A random guest who is outdoors, preferring anyone other than the current one.</summary>
        static int PickGuest(TouristSim tourists, int avoid)
        {
            int n = tourists.HighWater;
            if (n <= 0) return -1;
            int start = Random.Range(0, n), fallback = -1;
            for (int k = 0; k < n; k++)
            {
                int i = (start + k) % n;
                if (tourists.State[i] == TState.Free || tourists.Anim[i] == TAnim.Hidden) continue;
                if (i != avoid) return i;
                fallback = i;
            }
            return fallback;
        }

        void OnFollowEnded()
        {
            // Raised when the guest we were following left the planet. Choose another next frame (not from inside the camera's update).
            if (following && !exiting) repick = true;
        }

        void SetFollowLabel()
        {
            followButton.SetLabel(following ? "Back to the tour" : "Follow a guest");
            followButton.SetIcon(following ? "movie" : "directions_walk");
        }

        void RefreshCaption()
        {
            GameSession session = App.Session;
            if (session == null || session.Sim == null) return;
            ResortSim sim = session.Sim;
            title.text = sim.Planet.name;
            string day = "Day " + (sim.Clock.Day + 1);
            if (following && guest >= 0 && sim.Tourists.Alive(guest, guestId))
            {
                string doing = sim.Tourists.ActivityOf(guest);
                subtitle.text = "Tagging along with " + sim.Tourists.NameOf(guest) + (string.IsNullOrEmpty(doing) ? "" : " · " + doing);
            }
            else subtitle.text = day + " · " + ShellKit.Plural(sim.Tourists.Population, "guest");
        }

        void Update()
        {
            if (!visible) return;
            if (exitRequested) { Exit(); return; }
            float dt = Time.unscaledDeltaTime;
            shownFor += dt;
            if (hintGroup.alpha > 0f && shownFor > HintSeconds) hintGroup.alpha = Mathf.Max(0f, hintGroup.alpha - dt * 1.5f);

            captionTimer += dt;
            if (captionTimer >= 0.5f) { captionTimer = 0f; RefreshCaption(); }

            if (!following || exiting) return;
            GameSession session = App.Session;
            if (session == null || session.Sim == null) return;
            TouristSim tourists = session.Sim.Tourists;
            hopTimer += dt;
            bool gone = guest < 0 || !tourists.Alive(guest, guestId);
            if (!gone && tourists.Anim[guest] == TAnim.Hidden) hiddenTimer += dt; else hiddenTimer = 0f;
            if (repick || gone || hopTimer >= HopSeconds || hiddenTimer > 2.5f)
            {
                repick = false;
                FollowSomeone();
            }
        }
    }
}
