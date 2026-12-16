using System;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Main menu, floating over the player's own planet as it turns. The middle of the screen is left clear
    /// for the planet: logo at the top, one card and a row of round buttons at the bottom (portrait), or
    /// logo top-left and the same controls in a column on the right (landscape).
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        const float LogoDiameter = 230f;

        UIRoot root;
        CanvasGroup group;
        RectTransform bottom;
        BrandLogo logo;
        Text planetName, status, version;
        RectTransform sandboxTag, firstClassTag;
        UIButton play, sandboxButton, firstClassButton;
        RectTransform shimmer;
        bool visible;
        float refreshTimer, shimmerTime;
        Coroutine fade;

        public bool Visible => visible;

        public static MainMenu Create(UIRoot root)
        {
            RectTransform rt = UI.Rect("Main Menu", ShellLayers.Under).Stretch();
            var menu = rt.gameObject.AddComponent<MainMenu>();
            menu.root = root;
            menu.Build();
            return menu;
        }

        void Build()
        {
            var rt = (RectTransform)transform;
            group = rt.Group();

            // Swallows touches so nothing on the planet reacts while the menu is up.
            Image catcher = UI.Image(rt, "Catcher", null, new Color(0f, 0f, 0f, 0f), true);
            catcher.rectTransform.Stretch();
            ShellKit.Shade(rt, 0.6f, 1f, 0.78f, true);
            ShellKit.Shade(rt, 0f, 0.46f, 0.82f, false);

            RectTransform safe = ShellKit.SafeRect(rt, root);
            logo = BrandLogo.Create(safe, LogoDiameter, true, "Your own little holiday planet");

            bottom = UI.VStack(safe, "Bottom", 22f, 0f, TextAnchor.LowerCenter);
            bottom.Fit(false, true);

            // Current planet + the one big button.
            RectTransform card = ShellKit.Group(bottom, UITheme.Cream, 28f, 22f);
            RectTransform info = UI.HStack(card, "Planet", 20f, 0f, TextAnchor.MiddleLeft);
            RectTransform dot = UI.Rect("Dot", info);
            dot.Size(92f, 92f);
            UI.Image(dot, "Circle", UISprites.Circle, UITheme.Teal).rectTransform.Stretch();
            Text globe = UI.Icon(dot, "public", 56, UITheme.White);
            globe.rectTransform.Pin(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            RectTransform texts = UI.VStack(info, "Texts", 2f, 0f, TextAnchor.MiddleLeft);
            texts.Size(-1f, -1f, 1f);
            planetName = UI.Line(texts, "", UITheme.H3, UITheme.Ink, true);
            status = UI.Label(texts, "", UITheme.Small, UITheme.InkSoft);
            sandboxTag = ShellKit.Tag(info, "SANDBOX", UITheme.Grape);
            firstClassTag = FirstClassUi.Pill(info, "1st");

            play = UI.Button(card, "Play", "play_arrow", ButtonStyle.Primary, OnPlay, 132f);
            play.ClickSound = Sfx.Whoosh;
            play.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Image glint = UI.Image(play.transform, "Shimmer", UISprites.White, new Color(1f, 1f, 1f, 0.22f));
            shimmer = glint.rectTransform;
            shimmer.Pin(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-200f, 0f), new Vector2(70f, 320f));
            shimmer.localRotation = Quaternion.Euler(0f, 0f, -22f);
            shimmer.SetAsFirstSibling();

            // The full game, for players on the free one (hidden when no store is connected).
            firstClassButton = UI.Button(bottom, "Fly First Class", "workspace_premium", ButtonStyle.Sun, () => ShellUI.OpenFirstClass(), 96f);

            // Everything else.
            RectTransform tiles = UI.HStack(bottom, "Tiles", 0f, 0f, TextAnchor.UpperCenter);
            Tile(tiles, "public", "Planets", ShellUI.OpenPlanets, out _);
            sandboxButton = Tile(tiles, "all_inclusive", "Sandbox", OnSandbox, out _);
            Tile(tiles, "collections", "Postcards", () => ShellUI.OpenGallery(), out _);
            Tile(tiles, "storefront", "Shop", ShellUI.OpenShop, out _);
            Tile(tiles, "settings", "Settings", ShellUI.OpenSettings, out _);

            version = UI.Line(bottom, "Version " + Application.version, UITheme.Tiny, UITheme.WithAlpha(UITheme.White, 0.6f), false, TextAnchor.MiddleCenter);

            root.LayoutChanged += Layout;
            App.SessionReady += OnSession;
            Layout();
            group.alpha = 0f;
            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (root != null) root.LayoutChanged -= Layout;
            App.SessionReady -= OnSession;
        }

        static UIButton Tile(Transform parent, string icon, string caption, Action onClick, out Text captionText)
        {
            RectTransform tile = UI.VStack(parent, "Tile " + caption, 8f, 0f, TextAnchor.UpperCenter, false);
            tile.Size(-1f, -1f, 1f);
            UIButton b = UI.IconButton(tile, icon, onClick, ButtonStyle.Light, 108f);
            captionText = ShellKit.Shadowed(UI.Line(tile, caption, UITheme.Tiny, UITheme.White, true, TextAnchor.MiddleCenter), 2f, 0.7f);
            return b;
        }

        void Layout()
        {
            bool wide = root.Landscape;
            if (wide)
            {
                bottom.anchorMin = bottom.anchorMax = bottom.pivot = new Vector2(1f, 0f);
                bottom.sizeDelta = new Vector2(680f, bottom.sizeDelta.y);
                bottom.anchoredPosition = new Vector2(-40f, 28f);
                logo.Rt.Pin(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -28f), logo.Size);
                logo.Rt.localScale = new Vector3(0.74f, 0.74f, 1f);
            }
            else
            {
                bottom.anchorMin = new Vector2(0f, 0f); bottom.anchorMax = new Vector2(1f, 0f); bottom.pivot = new Vector2(0.5f, 0f);
                bottom.sizeDelta = new Vector2(-72f, bottom.sizeDelta.y);
                bottom.anchoredPosition = new Vector2(0f, 28f);
                logo.Rt.Pin(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), logo.Size);
                logo.Rt.localScale = Vector3.one;
            }
        }

        public void SetVisible(bool on, bool withIntro = false)
        {
            if (on == visible) return;
            visible = on;
            UITween.Stop(fade);
            if (on)
            {
                gameObject.SetActive(true);
                group.blocksRaycasts = true; group.interactable = true;
                Refresh();
                refreshTimer = 0f; shimmerTime = -1.2f;
                fade = UITween.Fade(group, 1f, withIntro ? 0.7f : 0.3f);
                if (withIntro) logo.PlayIntro(0.2f);
            }
            else
            {
                group.blocksRaycasts = false; group.interactable = false;
                fade = UITween.Fade(group, 0f, 0.25f, () => { if (this != null && !visible) gameObject.SetActive(false); });
            }
        }

        void OnSession(GameSession session) { if (visible) Refresh(); }

        void Refresh()
        {
            GameSession session = App.Session;
            bool sandboxOpen = App.Saves != null && FirstClass.SandboxOpen(App.Saves.Game);
            sandboxButton.SetIcon(sandboxOpen ? "all_inclusive" : "workspace_premium");
            Monetisation store = App.Store;
            bool firstClass = store != null && store.HasFirstClass;
            firstClassTag.gameObject.SetActive(firstClass);
            bool offer = store != null && !firstClass && store.StoreAvailable;
            firstClassButton.gameObject.SetActive(offer);
            if (offer)
            {
                string price = store.PriceOf(FirstClass.ProductId);
                firstClassButton.SetLabel(string.IsNullOrEmpty(price) ? "Fly First Class" : "Fly First Class · " + price);
            }
            if (session == null || session.Sim == null)
            {
                planetName.text = "Planet Resort";
                status.text = "Warming up the planet…";
                sandboxTag.gameObject.SetActive(false);
                play.Interactable = false;
                return;
            }
            ResortSim sim = session.Sim;
            bool fresh = sim.World.Items.Count == 0 && sim.Progress.Level <= 1 && sim.Progress.LifetimeGuests == 0;
            planetName.text = sim.Planet.name;
            status.text = fresh ? "A blank canvas awaits" : ShellKit.LevelLine(sim.Progress.Level, sim.Progress.LevelTitle, sim.Tourists.Population);
            sandboxTag.gameObject.SetActive(session.Sandbox);
            play.Interactable = true;
            play.SetLabel(fresh ? "Play" : "Continue");
        }

        void OnPlay()
        {
            if (App.Instance != null) App.Instance.Play();
        }

        void OnSandbox()
        {
            if (FirstClass.SandboxOpen(App.Saves.Game)) { ShellUI.OpenSandbox(); return; }
            if (App.Store != null && App.Store.StoreAvailable)
            {
                ShellUI.OpenFirstClass("Sandbox mode comes with First Class: unlimited money and every building unlocked, on any planet.", "all_inclusive", ShellUI.OpenSandbox);
                return;
            }
            Dialogs.Info("Sandbox is a First Class lounge",
                "Sandbox mode, with unlimited money and everything unlocked, comes with First Class. The store is not available right now; your career resorts are all yours in the meantime.",
                "Got it", null, "workspace_premium");
        }

        void Update()
        {
            if (!visible) return;
            float dt = Time.unscaledDeltaTime;
            refreshTimer += dt;
            if (refreshTimer >= 1f) { refreshTimer = 0f; Refresh(); }

            // A slow glint across the Play button every few seconds.
            if (ShellKit.Calm || !play.Interactable) { shimmer.gameObject.SetActive(false); return; }
            shimmerTime += dt;
            if (shimmerTime > 4.2f) shimmerTime = 0f;
            bool sweeping = shimmerTime >= 0f && shimmerTime < 0.9f;
            if (shimmer.gameObject.activeSelf != sweeping) shimmer.gameObject.SetActive(sweeping);
            if (sweeping)
            {
                float width = ((RectTransform)play.transform).rect.width;
                shimmer.anchoredPosition = new Vector2(Mathf.Lerp(-120f, width + 120f, shimmerTime / 0.9f), 0f);
            }
        }
    }
}
