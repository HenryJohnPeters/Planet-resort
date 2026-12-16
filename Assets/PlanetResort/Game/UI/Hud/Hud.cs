using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Owner of the in-game HUD. It lays out the chrome (top pills, bottom bar, toolbars), owns the sheets
    /// and cards, binds everything to the current planet and unbinds it again when planets are switched.
    ///
    /// Layout in one paragraph: a top stack (status pills, objective, coach, then a row holding the event
    /// banner + radio on one side and alerts on the other) and a bottom stack (undo/redo floating above
    /// either the main bar or the active tool's toolbar). Portrait spans the width; landscape keeps the top
    /// stack but tucks the bottom stack into the dominant-hand corner. Left-handed mode mirrors every row.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        public static Hud I { get; private set; }

        public UIRoot Root { get; private set; }
        public GameSession Session { get; private set; }
        public bool Landscape { get; private set; }
        public bool LeftHanded { get; private set; }
        public Vector2 Area { get; private set; }
        /// <summary>True while the player is actually playing a loaded planet (the only time the HUD shows).</summary>
        public bool Playing => Session != null && App.State == AppState.Playing;

        // Parts (persist across layout rebuilds; only their widgets are recreated).
        public readonly TopBar Top = new TopBar();
        public readonly ObjectiveChip Objective = new ObjectiveChip();
        public readonly RadioUI Radio = new RadioUI();
        public readonly AlertsUI Alerts = new AlertsUI();
        public readonly EventsUI Events = new EventsUI();
        public readonly BottomBar Bottom = new BottomBar();
        public readonly ToolBars Tools = new ToolBars();
        public readonly TutorialUI Tutorial = new TutorialUI();
        public readonly FeedbackUI Feedback = new FeedbackUI();
        public readonly ToastsUI Toasts = new ToastsUI();
        public readonly WorldLabels Labels = new WorldLabels();
        public readonly Thumbnails Thumbs = new Thumbnails();
        public readonly PassportUI PassportButton = new PassportUI();
        public readonly GoalsUI Goals = new GoalsUI();
        HudPart[] parts;

        // Screens.
        public BuildMenuSheet BuildMenu { get; private set; }
        public BuildDetailsCard Details { get; private set; }
        public BuildingInspectorSheet Inspector { get; private set; }
        public GuestInspectorSheet Guest { get; private set; }
        public ManageScreen Manage { get; private set; }
        public HudCameraMenu CameraMenu { get; private set; }
        public EventChoiceCard EventChoice { get; private set; }
        public EventResultCard EventResult { get; private set; }
        public LevelUpCard LevelUp { get; private set; }
        public WelcomeBackCard Welcome { get; private set; }
        public HudConfirmCard Confirm { get; private set; }
        public ColourStudioSheet Studio { get; private set; }
        public PassportScreen Passport { get; private set; }
        public StampCard StampCard { get; private set; }
        public AwardsCard Awards { get; private set; }
        public StarCard StarCard { get; private set; }
        HudSheet[] sheets;
        HudModal[] modals;

        RectTransform chrome;
        CanvasGroup chromeGroup;
        RectTransform bottomStack;
        readonly Dictionary<string, RectTransform> targets = new Dictionary<string, RectTransform>();
        readonly Queue<Action> modalQueue = new Queue<Action>();
        float modalGap, tick, visibility, textScale = 1f, settingsDirtyAt = -1f;
        bool layoutDirty, enteredPlay;

        public static Hud Create(UIRoot root)
        {
            var go = new GameObject("HUD", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root.HudLayer, false);
            rt.Stretch();
            var h = go.AddComponent<Hud>();
            h.Init(root);
            return h;
        }

        void Init(UIRoot root)
        {
            I = this; Root = root;
            parts = new HudPart[] { Top, Objective, Radio, Alerts, Events, Bottom, Tools, Tutorial, Feedback, Toasts, Labels, PassportButton, Goals };
            foreach (HudPart p in parts) p.Attach(this);

            BuildMenu = UIScreen.Create<BuildMenuSheet>(root);
            Inspector = UIScreen.Create<BuildingInspectorSheet>(root);
            Guest = UIScreen.Create<GuestInspectorSheet>(root);
            CameraMenu = UIScreen.Create<HudCameraMenu>(root);
            Manage = UIScreen.Create<ManageScreen>(root);
            Details = UIScreen.Create<BuildDetailsCard>(root);
            EventChoice = UIScreen.Create<EventChoiceCard>(root);
            EventResult = UIScreen.Create<EventResultCard>(root);
            LevelUp = UIScreen.Create<LevelUpCard>(root);
            Welcome = UIScreen.Create<WelcomeBackCard>(root);
            Confirm = UIScreen.Create<HudConfirmCard>(root);
            Studio = UIScreen.Create<ColourStudioSheet>(root);
            Passport = UIScreen.Create<PassportScreen>(root);
            StampCard = UIScreen.Create<StampCard>(root);
            Awards = UIScreen.Create<AwardsCard>(root);
            StarCard = UIScreen.Create<StarCard>(root);
            sheets = new HudSheet[] { BuildMenu, Inspector, Guest, CameraMenu, Studio };
            modals = new HudModal[] { Manage, Details, EventChoice, EventResult, LevelUp, Welcome, Confirm, Passport, StampCard, Awards, StarCard };
            PassportButton.Listen(App.Career);

            Labels.BuildView(root.WorldLayer);
            Toasts.BuildView(root.ToastLayer);
            BuildChrome();

            root.LayoutChanged += MarkLayoutDirty;
            if (App.Settings != null) App.Settings.Changed += OnSettingsChanged;
            if (App.Saves != null) App.Saves.Saved += OnSaved;
            App.SessionReady += OnSessionReady;
            App.SessionClosing += OnSessionClosing;
            App.StateChanged += OnState;
            App.MemoryWarning += OnMemoryWarning;
            if (App.Session != null && App.Session.Ready) OnSessionReady(App.Session);
        }

        void OnDestroy()
        {
            if (Session != null) OnSessionClosing();
            if (Root != null) Root.LayoutChanged -= MarkLayoutDirty;
            if (App.Settings != null) App.Settings.Changed -= OnSettingsChanged;
            if (App.Saves != null) App.Saves.Saved -= OnSaved;
            App.SessionReady -= OnSessionReady;
            App.SessionClosing -= OnSessionClosing;
            App.StateChanged -= OnState;
            App.MemoryWarning -= OnMemoryWarning;
            PassportButton.Stop();
            Thumbs.Dispose();
            if (I == this) I = null;
        }

        void MarkLayoutDirty() { layoutDirty = true; }

        /// <summary>Building portraits are redrawn on demand, so free them when no sheet or card is showing one.</summary>
        void OnMemoryWarning()
        {
            if (Session == null) return;
            foreach (HudSheet s in sheets) if (s.IsOpen) return;
            foreach (HudModal m in modals) if (m.IsOpen) return;
            Thumbs.Bind(Session);
        }

        /// <summary>
        /// Only handedness and text size change the HUD's layout. Sliders fire continuously while dragged,
        /// so the rebuild waits until the setting has been left alone for a moment.
        /// </summary>
        void OnSettingsChanged()
        {
            Settings s = App.Settings;
            if (s.LeftHanded == LeftHanded && Mathf.Approximately(s.TextScale, textScale)) return;
            settingsDirtyAt = Time.unscaledTime + 0.3f;
        }

        // ------------------------------------------------------------------ chrome

        void BuildChrome()
        {
            Landscape = HudKit.IsLandscape;
            LeftHanded = App.Settings != null && App.Settings.LeftHanded;
            textScale = App.Settings != null ? App.Settings.TextScale : 1f;
            Area = HudKit.CanvasSize();
            targets.Clear();
            if (chrome != null) HudKit.Kill(chrome);

            chrome = UI.Rect("Chrome", transform).Stretch();
            chromeGroup = chrome.Group();
            chromeGroup.alpha = visibility;
            chromeGroup.blocksRaycasts = chromeGroup.interactable = visibility > 0.5f;

            TextAnchor near = LeftHanded ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;   // side the status pills hug
            TextAnchor far = LeftHanded ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;    // dominant-hand side

            // ---- top
            RectTransform top = UI.VStack(chrome, "Top", 0f, 0f, TextAnchor.UpperCenter);
            top.Dock(1f, 100f, 6f, HudKit.Margin);
            top.Fit(false, true);

            RectTransform row1 = UI.HStack(top, "Status", 8f, 0f, near);
            row1.Size(-1f, UITheme.Touch);
            RectTransform row2 = UI.HStack(top, "Second", 8f, 0f, Landscape ? near : far);
            if (!LeftHanded)
            {
                Top.BuildStatus(row1);
                if (Landscape) Top.BuildClock(row1);
                UI.Spacer(row1, 0f, 0f, true);
                if (Landscape) PassportButton.BuildView(row1);
                Top.BuildMenu(row1);
                Objective.BuildView(row2, Landscape ? 660f : -1f);
                if (!Landscape) { PassportButton.BuildView(row2); Top.BuildClock(row2); }
            }
            else
            {
                Top.BuildMenu(row1);
                if (Landscape) PassportButton.BuildView(row1);
                UI.Spacer(row1, 0f, 0f, true);
                if (Landscape) Top.BuildClock(row1);
                Top.BuildStatus(row1);
                if (!Landscape) { Top.BuildClock(row2); PassportButton.BuildView(row2); }
                Objective.BuildView(row2, Landscape ? 660f : -1f);
            }

            float column = Landscape ? Mathf.Min(780f, Area.x * 0.42f) : -1f;
            RectTransform coachRow = UI.HStack(top, "Coach", 0f, 0f, near);
            Tutorial.BuildView(coachRow, column, Root.ToastLayer);

            RectTransform mid = UI.HStack(top, "Mid", 12f, 0f, TextAnchor.UpperLeft);
            RectTransform news = UI.VStack(null, "News", 6f, 0f, LeftHanded ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
            RectTransform alerts = UI.VStack(null, "Alerts", 0f, 0f, LeftHanded ? TextAnchor.UpperLeft : TextAnchor.UpperRight, false);
            RectTransform gap = UI.Rect("Gap", null);
            if (column > 0f) { news.Size(column, -1f); gap.Size(-1f, -1f, 1f); }
            else { LayoutElement le = news.Size(-1f, -1f, 1f); le.minWidth = 0f; le.preferredWidth = 0f; gap.Size(0f, -1f); }
            if (!LeftHanded) { news.SetParent(mid, false); gap.SetParent(mid, false); alerts.SetParent(mid, false); }
            else { alerts.SetParent(mid, false); gap.SetParent(mid, false); news.SetParent(mid, false); }
            Events.BuildView(news);
            Goals.BuildView(news);
            Radio.BuildView(news);
            Alerts.BuildView(alerts);

            // ---- bottom
            bottomStack = UI.VStack(chrome, "Bottom", 8f, 0f, TextAnchor.LowerCenter);
            if (!Landscape) bottomStack.Dock(0f, 100f, 12f, 12f);
            else
            {
                float ax = LeftHanded ? 0f : 1f;
                bottomStack.Pin(new Vector2(ax, 0f), new Vector2(ax, 0f), new Vector2(LeftHanded ? 12f : -12f, 12f), new Vector2(Mathf.Min(900f, Area.x - 24f), 100f));
            }
            bottomStack.Fit(false, true);
            Bottom.BuildFloat(bottomStack);
            Bottom.BuildView(bottomStack);
            Tools.BuildView(bottomStack);

            Toasts.Relayout();
            RefreshMode();
        }

        void Relayout()
        {
            BuildChrome();
            foreach (HudSheet s in sheets) s.Relayout();
            foreach (HudModal m in modals) m.Relayout();
        }

        /// <summary>Named controls the tutorial can point at. Re-registered whenever the chrome is rebuilt.</summary>
        public void SetTarget(string key, RectTransform rt) { targets[key] = rt; }

        public RectTransform Target(string key)
        {
            if (key == null || !targets.TryGetValue(key, out RectTransform rt)) return null;
            return rt != null && rt.gameObject.activeInHierarchy ? rt : null;
        }

        // ------------------------------------------------------------------ session

        void OnSessionReady(GameSession s)
        {
            if (Session != null) OnSessionClosing();
            if (s == null || !s.Ready) return;
            Session = s;
            enteredPlay = false;
            Thumbs.Bind(s);
            foreach (HudPart p in parts) p.Bind(s);
            s.Build.ModeChanged += OnModeChanged;
            s.Build.SelectionChanged += OnSelectionChanged;
            RefreshMode();
            tick = 1f;
            if (App.State == AppState.Playing) enteredPlay = true;
        }

        void OnSessionClosing()
        {
            if (Session == null) return;
            CloseEverything();
            modalQueue.Clear();
            if (Session.Build != null)
            {
                Session.Build.ModeChanged -= OnModeChanged;
                Session.Build.SelectionChanged -= OnSelectionChanged;
            }
            foreach (HudPart p in parts) p.Unbind();
            Thumbs.Release();
            Session = null;
        }

        void OnState(AppState s)
        {
            if (Session == null) return;
            if (s == AppState.Playing) { enteredPlay = true; tick = 1f; return; }
            CloseEverything();
            if (Session.Build != null) Session.Build.Select(null);
        }

        void CloseEverything()
        {
            foreach (HudSheet s in sheets) if (s.IsOpen) s.Hide();
            foreach (HudModal m in modals) if (m.IsOpen) m.Hide();
            Toasts.Clear();
        }

        void OnModeChanged()
        {
            RefreshMode();
            if (Session.Build.Mode != BuildMode.None)
            {
                if (BuildMenu.IsOpen) BuildMenu.Hide();
                if (CameraMenu.IsOpen) CameraMenu.Hide();
                if (Studio.IsOpen) Studio.Hide();
            }
        }

        void RefreshMode()
        {
            BuildMode mode = Session != null && Session.Build != null ? Session.Build.Mode : BuildMode.None;
            Bottom.SetVisible(mode == BuildMode.None);
            Tools.Refresh();
        }

        void OnSelectionChanged()
        {
            BuildController b = Session.Build;
            bool playing = Playing;
            if (Studio.IsOpen)
            {
                // The studio restyles its own building as the player designs (which lands here): leave it be.
                // Picking anything else closes it and carries on as normal.
                if (b.SelectedTourist < 0 && b.Selected == Studio.Target) return;
                Studio.Hide();
            }
            if (b.Selected != null && playing)
            {
                if (BuildMenu.IsOpen) BuildMenu.Hide();
                if (CameraMenu.IsOpen) CameraMenu.Hide();
                if (Guest.IsOpen) Guest.Hide();
                Inspector.Open(b.Selected);
            }
            else if (Inspector.IsOpen) Inspector.Hide();

            if (b.SelectedTourist >= 0 && playing)
            {
                if (BuildMenu.IsOpen) BuildMenu.Hide();
                if (CameraMenu.IsOpen) CameraMenu.Hide();
                Guest.Open(b.SelectedTourist, b.SelectedTouristId);
            }
            else if (Guest.IsOpen) Guest.Hide();
        }

        void OnSaved()
        {
            if (App.Saves.LastWriteFailed) Feedback.SaveFailed();
            else Feedback.SaveRecovered();
        }

        // ------------------------------------------------------------------ commands

        public void OpenBuildMenu(string category = null)
        {
            if (!Playing) return;
            BuildController b = Session.Build;
            if (b.Mode != BuildMode.None) b.Cancel();
            b.Select(null);
            if (Manage.IsOpen) Manage.Hide();
            if (Passport.IsOpen) Passport.Hide();
            if (CameraMenu.IsOpen) CameraMenu.Hide();
            if (Studio.IsOpen) Studio.Hide();
            BuildMenu.Open(category ?? Tutorial.PreferredCategory);
        }

        public void OpenManage(string tab = null)
        {
            if (!Playing) return;
            if (BuildMenu.IsOpen) BuildMenu.Hide();
            if (CameraMenu.IsOpen) CameraMenu.Hide();
            if (Passport.IsOpen) Passport.Hide();
            Manage.Open(tab);
        }

        /// <summary>Opens the Resort Passport at a tab (today, stamps, looks), optionally showing one stamp.</summary>
        public void OpenPassport(string tab = null, string stampId = null)
        {
            if (!Playing || App.Career == null) return;
            if (BuildMenu.IsOpen) BuildMenu.Hide();
            if (CameraMenu.IsOpen) CameraMenu.Hide();
            if (Manage.IsOpen) Manage.Hide();
            Passport.Open(tab, stampId);
        }

        /// <summary>
        /// Opens the Colour Studio, dressing 'building' (if any) in the design being edited. The building's
        /// inspector steps aside for it and comes back when the studio closes.
        /// </summary>
        public void OpenStudio(Placed building, int slot = -1)
        {
            if (!Playing || App.Career == null) return;
            BuildController b = Session.Build;
            if (b.Mode != BuildMode.None) b.Cancel();
            if (BuildMenu.IsOpen) BuildMenu.Hide();
            if (CameraMenu.IsOpen) CameraMenu.Hide();
            if (Manage.IsOpen) Manage.Hide();
            if (Passport.IsOpen) Passport.Hide();
            if (Guest.IsOpen) Guest.Hide();
            // Only a building that takes colour schemes can wear the design; anything else just leaves the stage.
            if (building != null && (!building.def.tint || building.def.IsDeco)) building = null;
            if (building != null)
            {
                if (b.Selected != building) b.Select(building);
                Inspector.HandOff();
            }
            else if (b.Selected != null || b.SelectedTourist >= 0) b.Select(null);
            Studio.Open(building, slot);
        }

        /// <summary>Flies to a building and opens its inspector.</summary>
        public void Focus(Placed p)
        {
            if (!Playing || p == null) return;
            Session.Camera.FlyTo(p.dir, 16f, 0.9f);
            Session.Build.Select(p);
        }

        /// <summary>Starts following a guest with the camera and opens their card.</summary>
        public void FollowGuest(int index)
        {
            if (!Playing || index < 0) return;
            Session.Build.SelectTourist(index);
            Guest.StartFollow();
        }

        /// <summary>Queues a card so celebrations never stack on top of each other.</summary>
        public void EnqueueModal(Action show) { if (show != null) modalQueue.Enqueue(show); }

        public bool ModalsPending => modalQueue.Count > 0;

        // ------------------------------------------------------------------ frame loop

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (settingsDirtyAt >= 0f && Time.unscaledTime >= settingsDirtyAt) { settingsDirtyAt = -1f; layoutDirty = true; }
            if (layoutDirty) { layoutDirty = false; Relayout(); }

            bool playing = Playing;
            float want = playing ? 1f : 0f;
            if (visibility != want)
            {
                visibility = Mathf.MoveTowards(visibility, want, dt * 5f);
                chromeGroup.alpha = visibility;
                chromeGroup.blocksRaycasts = chromeGroup.interactable = playing;
                Labels.SetAlpha(visibility);
                Tutorial.SetAlpha(visibility);
            }

            Toasts.Animate(dt, BottomInset());
            if (Session == null) return;

            for (int i = 0; i < parts.Length; i++) parts[i].Frame(dt);
            Thumbs.Frame();
            if (!playing) return;

            if (enteredPlay && visibility > 0.9f)
            {
                enteredPlay = false;
                Feedback.EnterPlay();
                Events.EnterPlay();
                Tutorial.EnterPlay();
            }

            tick += dt;
            if (tick >= 0.2f)
            {
                tick = 0f;
                for (int i = 0; i < parts.Length; i++) parts[i].Tick();
                if (Inspector.IsOpen) Inspector.Tick();
                if (Guest.IsOpen) Guest.Tick();
                if (Manage.IsOpen) Manage.Tick();
                if (Passport.IsOpen) Passport.Tick();
            }

            // One celebration at a time, and never while a finger is busy on the planet.
            modalGap -= dt;
            if (modalQueue.Count > 0 && modalGap <= 0f && !Root.AnyModal && !TouchInput.AnyTouchDown)
            {
                modalGap = 0.35f;
                modalQueue.Dequeue()();
            }

            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        /// <summary>Android back / Escape: close the top screen, else leave the tool, else deselect, else pause.</summary>
        void Back()
        {
            if (Root.Back()) return;
            if (Root.AnyModal) return; // a card that insists on an answer is showing
            BuildController b = Session.Build;
            if (b.Mode != BuildMode.None) { b.Cancel(); return; }
            if (b.Selected != null || b.SelectedTourist >= 0) { b.Select(null); return; }
            ShellUI.OpenPause();
        }

        /// <summary>How much of the bottom of the safe area the bars and any open sheet cover, in canvas units.</summary>
        public float BottomInset()
        {
            if (Landscape || bottomStack == null) return 12f;
            float inset = Playing ? bottomStack.rect.height + 24f : 12f;
            for (int i = 0; i < sheets.Length; i++) inset = Mathf.Max(inset, sheets[i].Covered + 12f);
            return inset;
        }
    }
}
