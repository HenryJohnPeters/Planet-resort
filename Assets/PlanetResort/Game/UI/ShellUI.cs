using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// The application shell: splash, main menu, planet select, settings, shop, pause, showcase and postcard
    /// mode, the loading overlay and the shared dialogs. Everything outside the in-game HUD.
    /// The static methods are the contract other systems (notably the HUD) call; the work is done by
    /// <see cref="ShellController"/> and the screens in UI/Shell.
    /// </summary>
    public static class ShellUI
    {
        static ShellController controller;

        public static void Build(UIRoot root)
        {
            ShellLayers.Build(root);
            controller = ShellLayers.Under.gameObject.AddComponent<ShellController>();
            controller.Init(root);
        }

        /// <summary>Pause menu. Only while playing; the simulation stops until it closes.</summary>
        public static void OpenPause() { if (controller != null) controller.OpenPause(); }
        public static void OpenSettings() { if (controller != null) controller.OpenSettings(); }
        public static void OpenShop() { if (controller != null) controller.OpenShop(); }
        /// <summary>
        /// The First Class offer. 'reason' is a headline about what the player just tried to use; 'then' runs if
        /// they buy (or restore) it from this screen, e.g. to open the planet they tapped.
        /// </summary>
        public static void OpenFirstClass(string reason = null, string icon = null, System.Action then = null) { if (controller != null) controller.OpenFirstClass(reason, icon, then); }
        /// <summary>Planet select on the Career tab.</summary>
        public static void OpenPlanets() { if (controller != null) controller.OpenPlanets(false); }
        /// <summary>Planet select on the Sandbox tab.</summary>
        public static void OpenSandbox() { if (controller != null) controller.OpenPlanets(true); }
        /// <summary>Postcard album; pass a file to open it straight away at full size.</summary>
        public static void OpenGallery(string viewPath = null) { if (controller != null) controller.OpenGallery(viewPath); }
        /// <summary>One postcard at full size.</summary>
        public static void ViewPostcard(string path) { if (controller != null) controller.ViewPostcard(path); }
        /// <summary>Postcard mode, from the game or (by starting play first) from the menu.</summary>
        public static void EnterPhotoMode() { if (controller != null) controller.EnterPhotoMode(); }
        /// <summary>Scrollable plain-text page (licences and the like).</summary>
        public static void ShowDocument(string title, string text) { if (controller != null) controller.ShowDocument(title, text); }
    }

    /// <summary>Owns the shell's screens and maps the app state onto what is visible.</summary>
    public sealed class ShellController : MonoBehaviour
    {
        UIRoot root;
        LoadingView splash, loading;
        MainMenu menu;
        ShowcaseOverlay showcase;
        PhotoMode photo;

        // Built on first use.
        PauseScreen pause;
        SettingsScreen settings;
        ShopScreen shop;
        FirstClassScreen firstClass;
        PlanetSelectScreen planets;
        PostcardGallery gallery;
        PostcardViewer viewer;
        DocumentScreen document;

        bool menuSeen, loadNoticeShown;

        public void Init(UIRoot uiRoot)
        {
            root = uiRoot;
            menu = MainMenu.Create(root);
            showcase = ShowcaseOverlay.Create(root);
            photo = PhotoMode.Create(root);
            loading = LoadingView.Create(root, false);
            splash = LoadingView.Create(root, true); // last, so it covers everything from the very first frame
            App.StateChanged += OnState;
            if (App.State != AppState.Boot && App.State != AppState.Splash) OnState(App.State);
        }

        void OnDestroy() { App.StateChanged -= OnState; }

        T Get<T>(ref T screen) where T : UIScreen
        {
            if (screen == null) screen = ShellKit.CreateScreen<T>(root);
            return screen;
        }

        static void Close(UIScreen screen) { if (screen != null && screen.IsOpen) screen.Hide(); }

        // ------------------------------------------------------------------ app flow

        void OnState(AppState state)
        {
            bool booting = state == AppState.Boot || state == AppState.Splash;
            if (!booting && splash != null)
            {
                splash.Dismiss();
                splash = null;
            }

            if (state == AppState.Loading)
            {
                // Switching planets: nothing of the old one should stay on screen.
                Close(pause); Close(planets); Close(settings); Close(shop); Close(firstClass); Close(viewer); Close(gallery); Close(document);
                Dialogs.CloseAll();
            }
            if (state != AppState.Playing) Close(pause);

            bool firstMenu = state == AppState.Menu && !menuSeen;
            if (state == AppState.Menu) menuSeen = true;
            menu.SetVisible(state == AppState.Menu, firstMenu);
            if (state == AppState.Loading) loading.Show(); else loading.Hide();
            showcase.SetVisible(state == AppState.Showcase);
            photo.SetVisible(state == AppState.Photo);

            if (firstMenu && !loadNoticeShown)
            {
                loadNoticeShown = true;
                ShellKit.After(1.1f, ShowLoadNotice);
            }
        }

        /// <summary>Tells the player, once, if their save needed rescuing at startup.</summary>
        void ShowLoadNotice()
        {
            if (App.Saves == null || App.State != AppState.Menu) return;
            switch (App.Saves.LastLoad)
            {
                case LoadResult.RecoveredFromBackup:
                    Dialogs.Info("Welcome back!",
                        "Your latest save could not be read, so we restored your resort from a backup save. You may be missing the last minute or so of play. Everything else is just where you left it.",
                        "Phew", null, "settings_backup_restore");
                    break;
                case LoadResult.Corrupt:
                    Dialogs.Info("We are really sorry",
                        "Your save file was damaged and none of its backups could be read, so a new resort has been started.\n\nThe damaged file has been kept on this device as planet-resort.save.corrupt, in case support can rescue it.",
                        "Start fresh", null, "error_outline");
                    break;
            }
        }

        void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            // While playing, the HUD owns the Back key. Everywhere else it is ours.
            switch (App.State)
            {
                case AppState.Menu:
                    if (root.Back()) Audio.Play(Sfx.Back, 0.7f);
                    else if (Application.platform == RuntimePlatform.Android)
                    {
                        // Back on the title screen: ask, then leave the way Android expects (the game is saved).
                        Dialogs.Confirm("Leave Planet Resort?", "Your resort is saved and will keep a little takings aside while you are away.",
                            "Leave", () =>
                            {
                                if (App.Session != null && App.Session.Ready && App.Saves != null) App.Saves.Capture(App.Session);
                                Application.Quit();
                            }, false, "Stay", "logout");
                    }
                    break;
                case AppState.Showcase:
                    if (!root.Back()) showcase.RequestExit();
                    break;
                case AppState.Photo:
                    if (!root.Back()) photo.Close();
                    break;
            }
        }

        // ------------------------------------------------------------------ commands

        public void OpenPause()
        {
            if (App.State != AppState.Playing || App.Session == null) return;
            Get(ref pause).Show();
        }

        public void OpenSettings() { Get(ref settings).Show(); }

        public void OpenShop() { Get(ref shop).Show(); }

        public void OpenFirstClass(string reason, string icon, System.Action then) { Get(ref firstClass).Open(reason, icon, then); }

        public void OpenPlanets(bool sandboxTab)
        {
            if (App.State != AppState.Menu && App.State != AppState.Playing) return;
            Close(pause);
            Get(ref planets).Open(sandboxTab);
        }

        public void OpenGallery(string viewPath)
        {
            if (App.State == AppState.Loading || App.State == AppState.Splash || App.State == AppState.Boot) return;
            PostcardGallery g = Get(ref gallery);
            if (!g.IsOpen) g.Show();
            if (!string.IsNullOrEmpty(viewPath)) ViewPostcard(viewPath);
        }

        public void ViewPostcard(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            Get(ref viewer).Open(path);
        }

        public void EnterPhotoMode()
        {
            if (App.Instance == null || App.Session == null) return;
            Close(pause); Close(viewer); Close(gallery);
            // From the menu the camera is on its slow autopilot; start play first so the player can frame the shot.
            if (App.State == AppState.Menu) App.Instance.Play();
            if (App.State == AppState.Showcase) App.Instance.SetShowcase(false);
            if (App.State == AppState.Playing) App.Instance.SetPhotoMode(true);
        }

        public void ShowDocument(string title, string text) { Get(ref document).Open(title, text); }
    }
}
