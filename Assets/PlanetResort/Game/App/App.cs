using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    public enum AppState { Boot, Splash, Loading, Menu, Playing, Showcase, Photo }

    /// <summary>
    /// Application root. Created automatically at startup (no scene setup required), it loads content and
    /// the save, owns the long-lived services and drives the top-level flow:
    /// splash → main menu (floating over the player's living planet) → play.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public static App Instance { get; private set; }
        public static GameData Data { get; private set; }
        public static Settings Settings { get; private set; }
        public static SaveService Saves { get; private set; }
        public static QualityManager Quality { get; private set; }
        public static Monetisation Store { get; private set; }
        /// <summary>Account-wide progress: Passport stamps, daily postcards and Colour Studio designs.</summary>
        public static Career Career { get; private set; }
        public static GameSession Session { get; private set; }
        public static AppState State { get; private set; } = AppState.Boot;
        /// <summary>0..1 while a planet is loading.</summary>
        public static float LoadProgress { get; private set; }
        public static Camera WorldCamera { get; private set; }
        public static WorldCompositor Compositor => Instance != null ? Instance.compositor : null;
        /// <summary>Layer reserved for off-screen thumbnail rendering; the world camera never draws it.</summary>
        public const int ThumbnailLayer = 31;

        public static event Action<AppState> StateChanged;
        /// <summary>Raised after a planet finishes loading (also after switching planets).</summary>
        public static event Action<GameSession> SessionReady;
        public static event Action SessionClosing;

        WorldCompositor compositor;
        bool loading;
        static readonly System.Collections.Concurrent.ConcurrentQueue<Action> mainThread = new System.Collections.Concurrent.ConcurrentQueue<Action>();

        /// <summary>
        /// Runs an action on Unity's main thread at the next frame. For callbacks that platform code may raise
        /// on its own threads (Android permission results, store and ad SDK callbacks).
        /// </summary>
        public static void RunOnMainThread(Action action) { if (action != null) mainThread.Enqueue(action); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("Planet Resort");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        void Awake()
        {
            Instance = this;
#if PLANETRESORT_PREMIUM_EDITION
            FirstClass.Edition = true; // the paid edition: First Class from the first launch, no advert SDK
#endif
            Application.runInBackground = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = true;

            // The game builds its own camera, listener and lighting; clear out anything the open scene contains.
            foreach (Camera c in Camera.allCameras) c.gameObject.SetActive(false);
            foreach (Light l in UnityEngine.Object.FindObjectsOfType<Light>()) l.enabled = false;
            foreach (AudioListener l in UnityEngine.Object.FindObjectsOfType<AudioListener>()) l.enabled = false;
            RenderSettings.fog = false;
            RenderSettings.ambientLight = Color.white;

            Settings = new Settings();
            Settings.Load();
            Quality = new QualityManager(Settings);
            Data = GameData.Load(name =>
            {
                TextAsset t = Resources.Load<TextAsset>("Data/" + name);
                return t != null ? t.text : null;
            });
            Saves = new SaveService();
            Saves.Load(Data);
            Store = new Monetisation(Saves);
            Career = new Career(Data, Saves.Game.career);
            Saves.Career = Career;
            Career.SchemeChanged += OnSchemeChanged;
            CountPlanets();
            if (FirstClass.Edition && FirstClass.Grant(Saves.Game)) Saves.SaveNow();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Simulated flows until a real adapter registers (see Game/Monetisation and docs/MONETISATION.md).
            Store.Register(new SimulatedAds(), new SimulatedStore());
#endif
            Store.FirstClassGranted += OnFirstClassGranted;
            Store.InterstitialNudge += () => ShellToast.Show("Fly First Class and the adverts stop for good.", "workspace_premium", 3.5f);

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                var system = es.AddComponent<EventSystem>();
                // The default 10 px is about half a millimetre on a modern phone: the smallest wobble turned a tap
                // on a card inside a scroll list into a drag and swallowed the click. Match the world's gesture
                // threshold (TouchInput.DragThreshold) instead.
                system.pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt((Screen.dpi > 0f ? Screen.dpi : 160f) * 0.07f));
                es.AddComponent<StandaloneInputModule>();
            }

            // Deliberately NOT tagged MainCamera: Unity redirects Graphics.Blit(null) to Camera.main's target texture.
            var camGo = new GameObject("World Camera");
            camGo.transform.SetParent(transform, false);
            WorldCamera = camGo.AddComponent<Camera>();
            WorldCamera.clearFlags = CameraClearFlags.SolidColor;
            WorldCamera.backgroundColor = new Color(0.03f, 0.04f, 0.1f);
            WorldCamera.cullingMask = ~(1 << ThumbnailLayer);
            WorldCamera.transform.position = new Vector3(0, 0, -200f);
            camGo.AddComponent<AudioListener>();
            compositor = camGo.AddComponent<WorldCompositor>();
            compositor.Init(WorldCamera);

            gameObject.AddComponent<TouchInput>();
            Audio.Init(transform);
            Audio.SetVolumes(Settings.MasterVolume, Settings.MusicVolume, Settings.SfxVolume, Settings.AmbienceVolume);
            Haptics.Enabled = Settings.Haptics;
            Audio.SetMenuMode(true);

            Quality.Changed += OnQualityChanged;
            Settings.Changed += OnSettingsChanged;
            OnQualityChanged();
            ApplyRotation();
            Application.lowMemory += OnLowMemory;

            UIRoot.Create(transform);
            SetState(AppState.Splash);
            StartCoroutine(LoadPlanet(Saves.Game.activePlanet, Saves.Game.activeSandbox, AppState.Menu, true));
        }

        /// <summary>A Colour Studio design changed: repaint everything wearing it.</summary>
        static void OnSchemeChanged(int slot)
        {
            if (Session != null && Session.Ready) Session.RepaintScheme(Data.CustomVariantIndex(slot));
        }

        /// <summary>Planets with a resort of their own (not sandbox) count towards the explorer stamps.</summary>
        static void CountPlanets()
        {
            if (Career == null || Saves == null) return;
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (PlanetSave p in Saves.Game.planets) if (p != null && !p.sandbox && p.items != null && p.items.Length > 0) ids.Add(p.planetId);
            if (Session != null && Session.Ready && !Session.Sandbox && Session.Sim.World.Items.Count > 0) ids.Add(Session.Sim.Planet.id);
            Career.Peak(CareerStats.Planets, ids.Count);
        }

        float careerTimer;

        void OnQualityChanged()
        {
            compositor.SetScale(Quality.Current.renderScale);
            if (Session != null) Session.ApplyQuality();
        }

        void OnSettingsChanged()
        {
            if (Session != null) Session.ApplyAccessibility();
            if (Settings.Rotation != appliedRotation) ApplyRotation();
        }

        // ------------------------------------------------------------------ rotation, idle and battery

        RotationLock appliedRotation = (RotationLock)(-1);
        bool markInputNextFrame;
        Coroutine rotationRoutine;
        bool sleepAllowed;

        /// <summary>Holds the screen to the orientations the player allows (Settings, Controls).</summary>
        void ApplyRotation()
        {
            appliedRotation = Settings.Rotation;
            if (!Application.isMobilePlatform) return;
            if (rotationRoutine != null) { StopCoroutine(rotationRoutine); rotationRoutine = null; }
            bool portrait = appliedRotation != RotationLock.Landscape, landscape = appliedRotation != RotationLock.Portrait;
            Screen.autorotateToPortrait = portrait;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = landscape;
            Screen.autorotateToLandscapeRight = landscape;
            if (appliedRotation == RotationLock.Portrait) Screen.orientation = ScreenOrientation.Portrait;
            else if (appliedRotation == RotationLock.Landscape && Screen.width < Screen.height)
                rotationRoutine = StartCoroutine(TurnThenFollow(ScreenOrientation.LandscapeLeft));
            else Screen.orientation = ScreenOrientation.AutoRotation;
        }

        /// <summary>Turns the screen now, then lets it follow the phone between the allowed sides.</summary>
        IEnumerator TurnThenFollow(ScreenOrientation first)
        {
            Screen.orientation = first;
            yield return null;
            yield return null;
            Screen.orientation = ScreenOrientation.AutoRotation;
            rotationRoutine = null;
        }

        /// <summary>
        /// Rations frames when nobody is touching the screen, and after a long quiet spell lets the screen sleep
        /// like any other app. Showcase and postcard modes are for watching, so they never count as idle.
        /// </summary>
        void UpdateIdle()
        {
            float quiet = Time.unscaledTime - TouchInput.LastInputTime;
            bool watching = loading || State == AppState.Showcase || State == AppState.Photo || State == AppState.Splash || State == AppState.Loading;
            Quality.SetIdle(Ergonomics.Idle(quiet, Settings.IdleSaver, watching));
            bool sleep = Ergonomics.MaySleep(quiet, Settings.IdleSaver, watching);
            if (sleep == sleepAllowed) return;
            sleepAllowed = sleep;
            Screen.sleepTimeout = sleep ? SleepTimeout.SystemSetting : SleepTimeout.NeverSleep;
        }

        static void SetState(AppState s)
        {
            if (State == s) return;
            State = s;
            StateChanged?.Invoke(s);
        }

        // ------------------------------------------------------------------ planet loading

        IEnumerator LoadPlanet(string planetId, bool sandbox, AppState then, bool firstBoot)
        {
            if (loading) yield break;
            loading = true;
            LoadProgress = 0f;
            if (!firstBoot) SetState(AppState.Loading);
            PlanetCamera rig = WorldCamera.GetComponent<PlanetCamera>();
            if (rig != null) rig.InputEnabled = false;
            if (Session != null)
            {
                Saves.Capture(Session);
                SessionClosing?.Invoke();
                Career.Detach();
                Destroy(Session.gameObject);
                Session = null;
                yield return null;
            }
            PlanetDef def = Data.Planet(planetId);
            PlanetSave save = Saves.Game.Find(def.id, sandbox);
            double away = save != null && firstBoot ? Saves.SecondsAway() : 0;
            var session = new GameObject("Session " + def.id).AddComponent<GameSession>();
            session.transform.SetParent(transform, false);
            bool recovered = false;
            yield return RunGuarded(session.Load(Data, def, save, sandbox, WorldCamera, away, p => LoadProgress = p));
            if (!session.Ready && save != null)
            {
                // The planet's save broke something on load. Keep it aside, then start the planet afresh rather
                // than leaving the player stuck on a loading screen.
                Debug.LogError("Planet failed to load from its save, starting it fresh: " + def.id);
                Destroy(session.gameObject);
                yield return null;
                Saves.KeepBroken(save);
                recovered = true;
                session = new GameObject("Session " + def.id).AddComponent<GameSession>();
                session.transform.SetParent(transform, false);
                yield return RunGuarded(session.Load(Data, def, null, sandbox, WorldCamera, 0, p => LoadProgress = p));
            }
            if (!session.Ready && def != Data.Planets[0])
            {
                Debug.LogError("Planet failed to load, returning to the first planet: " + def.id);
                Destroy(session.gameObject);
                yield return null;
                def = Data.Planets[0]; sandbox = false;
                save = Saves.Game.Find(def.id, false);
                session = new GameObject("Session " + def.id).AddComponent<GameSession>();
                session.transform.SetParent(transform, false);
                yield return RunGuarded(session.Load(Data, def, save, false, WorldCamera, 0, p => LoadProgress = p));
            }
            if (!session.Ready)
            {
                Debug.LogError("Planet failed to load: " + def.id);
                Destroy(session.gameObject);
                loading = false;
                Dialogs.Info("Something went wrong", "Planet Resort could not load a planet. Please restart the app; your saves have been kept.", null, null, "error");
                yield break;
            }
            recovered |= session.RecoveredFresh;
            if (session.RecoveredFresh && save != null) Saves.KeepBroken(save);
            Session = session;
            session.Camera.InputEnabled = true;
            Saves.Game.activePlanet = def.id; Saves.Game.activeSandbox = sandbox;
            loading = false;
            Career.Attach(session.Sim);
            CountPlanets();
            SessionReady?.Invoke(session);
            if (firstBoot)
            {
                // Give the splash its moment, but never hold the player up for long.
                float wait = Mathf.Max(0f, 2.2f - Time.realtimeSinceStartup);
                if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
            }
            Enter(then);
            PayFirstClassGift();
            if (recovered)
                Dialogs.Info("A fresh start", "This planet's save could not be read, so it starts again from scratch. The damaged save was kept in case support can recover it.", null, null, "restart_alt");
        }

        /// <summary>
        /// Steps a loading routine, catching exceptions so a failure is reported back here instead of silently
        /// ending the whole loading coroutine (which would leave the splash on screen forever).
        /// </summary>
        static IEnumerator RunGuarded(IEnumerator routine)
        {
            while (true)
            {
                object current;
                try
                {
                    if (!routine.MoveNext()) yield break;
                    current = routine.Current;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    yield break;
                }
                yield return current;
            }
        }

        void Enter(AppState s)
        {
            if (Session == null) return;
            PlanetCamera cam = Session.Camera;
            switch (s)
            {
                case AppState.Menu:
                    Session.Sim.Clock.Speed = 1;
                    Session.Build.Cancel();
                    cam.SetShowcase(true, true);
                    Audio.SetMenuMode(true);
                    break;
                case AppState.Playing:
                    bool fromMenu = State == AppState.Menu || State == AppState.Loading || State == AppState.Splash;
                    cam.SetShowcase(false);
                    Audio.SetMenuMode(false);
                    if (fromMenu) cam.FlyTo(Session.Sim.ResortCentre, Session.Sim.World.Items.Count == 0 ? 42f : 30f, 1.6f);
                    break;
                case AppState.Showcase:
                    Session.Build.Cancel();
                    cam.SetShowcase(true, false, Session.PointOfInterest);
                    break;
                case AppState.Photo:
                    Session.Build.Cancel();
                    break;
            }
            SetState(s);
        }

        // ------------------------------------------------------------------ flow commands used by the UI

        /// <summary>Main menu → game.</summary>
        public void Play()
        {
            if (Session == null || loading) return;
            Enter(AppState.Playing);
        }

        public void ReturnToMenu()
        {
            if (Session == null || loading) return;
            Saves.Capture(Session);
            Enter(AppState.Menu);
            Store.MaybeInterstitial(null);
        }

        // ------------------------------------------------------------------ First Class

        void OnFirstClassGranted()
        {
            if (!PayFirstClassGift())
                ShellToast.Show("Welcome to First Class! Every planet, sandbox and style is yours.", "workspace_premium", 4f);
        }

        /// <summary>Pays the one-time grand-opening gift into the career resort that is open, if one is. Returns true when paid.</summary>
        bool PayFirstClassGift()
        {
            if (Session == null || Session.Sim == null) return false;
            int gift = FirstClass.TakeGift(Saves.Game, Session.Sandbox);
            if (gift <= 0) return false;
            Session.Sim.Economy.Earn(gift, Ledger.Other);
            Saves.Capture(Session);
            Audio.Play(Sfx.CoinBig);
            ShellToast.Show("First Class grand-opening gift: " + Economy.Format(gift) + " for " + Session.Sim.Planet.name + "!", "redeem", 4f);
            return true;
        }

        public void SetShowcase(bool on)
        {
            if (Session == null || loading) return;
            Enter(on ? AppState.Showcase : AppState.Playing);
        }

        public void SetPhotoMode(bool on)
        {
            if (Session == null || loading) return;
            Enter(on ? AppState.Photo : AppState.Playing);
        }

        public bool PlanetAvailable(PlanetDef def, out string reason)
        {
            reason = null;
            switch (FirstClass.Gate(Saves.Game, def))
            {
                case PlanetGate.FirstClass: reason = "First Class"; return false;
                case PlanetGate.Expansion: reason = "Part of an expansion"; return false;
            }
            if (Saves.Game.PlanetUnlocked(def.id)) return true;
            if (Saves.Game.bestLevel < def.unlock) { reason = "Reach level " + def.unlock; return false; }
            reason = "Costs " + Economy.Format(def.cost);
            return false;
        }

        /// <summary>Buys a new planet with money from the current resort.</summary>
        public bool UnlockPlanet(PlanetDef def)
        {
            if (Saves.Game.PlanetUnlocked(def.id)) return true;
            if (FirstClass.Gate(Saves.Game, def) != PlanetGate.Open || Saves.Game.bestLevel < def.unlock || Session == null) return false;
            if (Session.Sandbox) return false; // sandbox money is unlimited and must not buy career unlocks
            if (!Session.Sim.Economy.CanAfford(def.cost)) return false;
            Session.Sim.Economy.Spend(def.cost, Ledger.Misc);
            Saves.Game.UnlockPlanet(def.id);
            Saves.Capture(Session);
            return true;
        }

        /// <summary>Switches to another planet (or the sandbox version of one) and starts playing.</summary>
        public void OpenPlanet(string planetId, bool sandbox, bool startPlaying = true)
        {
            if (loading) return;
            if (Session != null && Session.Sim.Planet.id == planetId && Session.Sandbox == sandbox) { if (startPlaying) Play(); return; }
            PlanetDef def = Data.Planet(planetId);
            if (sandbox ? !FirstClass.SandboxPlanetOpen(Saves.Game, def) : FirstClass.Gate(Saves.Game, def) != PlanetGate.Open) return;
            // Switching planets is a natural break: the free game may show an advert first (see AdPacing).
            Store.MaybeInterstitial(() =>
            {
                if (!loading) StartCoroutine(LoadPlanet(planetId, sandbox, startPlaying ? AppState.Playing : AppState.Menu, false));
            });
        }

        /// <summary>Wipes the current planet and starts it afresh.</summary>
        public void RestartPlanet()
        {
            if (Session == null || loading) return;
            string id = Session.Sim.Planet.id; bool sandbox = Session.Sandbox;
            SessionClosing?.Invoke();
            Career.Detach();
            Destroy(Session.gameObject);
            Session = null;
            Saves.Forget(id, sandbox);
            StartCoroutine(LoadPlanet(id, sandbox, AppState.Playing, false));
        }

        // ------------------------------------------------------------------ frame loop and lifecycle

        void Update()
        {
            while (mainThread.TryDequeue(out Action a))
            {
                try { a(); } catch (Exception e) { Debug.LogException(e); }
            }
            float udt = Time.unscaledDeltaTime;
            Settings.SaveIfDue();
            if (markInputNextFrame)
            {
                // The first frame after a resume, once the clock has caught up with the time spent away.
                markInputNextFrame = false;
                TouchInput.MarkInput();
            }
            UpdateIdle();
            Quality.Tick(udt);
            if (Session == null || !Session.Ready) return;
            if (State == AppState.Menu || State == AppState.Playing || State == AppState.Showcase || State == AppState.Photo)
            {
                Session.Tick(Time.deltaTime);
                if (State != AppState.Menu) Saves.Tick(udt, Session);
            }
            careerTimer += udt;
            if (careerTimer >= 0.5f)
            {
                careerTimer = 0f;
                try
                {
                    Career.Tick(DailyPlan.Format(DateTime.Now));
                    if (Career.Stat(CareerStats.Planets) < 1 && Session.Sim.World.Items.Count > 0) CountPlanets();
                }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>Raised after a low-memory warning, once the game has saved and trimmed its own caches.</summary>
        public static event Action MemoryWarning;
        float lastMemoryWarning = -999f;

        /// <summary>
        /// iOS and Android warn before they close a game for memory. Save first, so the worst case is a quick
        /// reload with nothing lost, then hand back everything that can be rebuilt when needed.
        /// </summary>
        void OnLowMemory()
        {
            if (Time.unscaledTime - lastMemoryWarning < 10f) return; // warnings come in bursts
            lastMemoryWarning = Time.unscaledTime;
            try
            {
                if (Session != null && Session.Ready && !loading)
                {
                    Saves.Capture(Session);
                    Session.TrimMemory();
                }
                MemoryWarning?.Invoke();
            }
            catch (Exception e) { Debug.LogException(e); }
            Resources.UnloadUnusedAssets();
            GC.Collect();
        }

        /// <summary>When the app went into the background (Unix seconds), so takings can be paid on return. 0 = not away.</summary>
        long backgroundedAt;

        void OnApplicationPause(bool paused)
        {
            // An ad keeps the game's audio paused until it closes, even if the app is resumed underneath it.
            if (paused || !Monetisation.AdShowing) Audio.Pause(paused);
            if (paused)
            {
                Settings.SaveNow();
                if (Session != null && Session.Ready) Saves.Capture(Session);
                // An advert or the share sheet also pauses the app; only a real trip away earns takings.
                backgroundedAt = Monetisation.AdShowing ? 0 : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                return;
            }
            ReturnFromBackground();
        }

        /// <summary>
        /// Phones keep a backgrounded game in memory far more often than they close it, and nothing runs while
        /// it waits. Pay the same takings a cold start would, show the welcome back card, and save at once so
        /// a later cold start does not pay for the same hours again.
        /// </summary>
        void ReturnFromBackground()
        {
            long at = backgroundedAt;
            backgroundedAt = 0;
            // Coming back counts as attention: full frame rate, screen stays on. Marked again next frame, because
            // the unscaled clock may only jump forward by the time away then, which would read as one long idle.
            TouchInput.MarkInput();
            markInputNextFrame = true;
            if (at <= 0 || loading || Session == null || !Session.Ready) return;
            double away = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - at;
            if (Session.Resume(away) > 0) Saves.Capture(Session);
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && Session != null && Session.Ready && Saves.SecondsSinceSave > 5f) Saves.Capture(Session);
        }

        void OnApplicationQuit()
        {
            Settings.SaveNow();
            if (Session != null && Session.Ready) Saves.Capture(Session);
        }
    }

    /// <summary>
    /// Renders the 3D world into an off-screen buffer at a fraction of native resolution and presents it
    /// behind the UI. The interface therefore stays pin-sharp while the expensive part scales with the device.
    /// </summary>
    public sealed class WorldCompositor : MonoBehaviour
    {
        Camera cam;
        RenderTexture target;
        float scale = 1f;
        int lastW, lastH, lastAa;

        public RenderTexture Target => target;
        public float Scale => scale;
        public event Action<RenderTexture> TargetChanged;
        /// <summary>Raised just before an off-screen capture renders; immediate-mode renderers should submit their draws.</summary>
        public event Action BeforeCapture;
        Camera presentCam;
        WorldPresenter presenter;

        public void Init(Camera camera)
        {
            cam = camera;
            // A camera that draws nothing itself and simply copies the world buffer to the screen.
            var go = new GameObject("World Presenter");
            go.transform.SetParent(transform.parent, false);
            presentCam = go.AddComponent<Camera>();
            presentCam.cullingMask = 0; presentCam.clearFlags = CameraClearFlags.SolidColor; presentCam.backgroundColor = Color.black;
            presentCam.depth = 50; presentCam.allowHDR = false; presentCam.allowMSAA = false; presentCam.useOcclusionCulling = false;
            presenter = go.AddComponent<WorldPresenter>();
            presentCam.enabled = false;
            Refresh();
        }

        /// <summary>
        /// Renders the world (no UI) into a fresh texture of any size: used for postcards, which deserve
        /// full quality regardless of the live render scale. Caller owns the returned texture.
        /// </summary>
        public Texture2D Capture(int width, int height)
        {
            // Instanced draws (crowd, vegetation, clouds) are queued per frame in LateUpdate; a capture taken
            // earlier in the frame would miss them, so renderers re-submit on request.
            BeforeCapture?.Invoke();
            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.Default, RenderTextureReadWrite.Default, 4);
            RenderTexture prevTarget = cam.targetTexture, prevActive = RenderTexture.active;
            cam.targetTexture = rt; cam.aspect = (float)width / height;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply(false);
            RenderTexture.active = prevActive;
            cam.targetTexture = prevTarget;
            cam.ResetAspect();
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        public void SetScale(float s)
        {
            s = Mathf.Clamp(s, 0.5f, 1f);
            if (Mathf.Abs(s - scale) < 0.01f) return;
            scale = s;
            Refresh();
        }

        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH || Msaa != lastAa) Refresh();
        }

        static int Msaa => App.Quality != null && App.Quality.Current.msaa > 1 ? App.Quality.Current.msaa : 1;

        void Refresh()
        {
            if (cam == null) return;
            lastW = Screen.width; lastH = Screen.height; lastAa = Msaa;
            if (scale >= 0.99f && lastAa <= 1)
            {
                // Native resolution: render straight to the screen, no extra blit.
                if (target != null) { cam.targetTexture = null; target.Release(); Destroy(target); target = null; TargetChanged?.Invoke(null); }
                if (presentCam != null) { presentCam.enabled = false; presenter.Source = null; }
                PlanetCamera pc = cam.GetComponent<PlanetCamera>();
                if (pc != null) pc.RecomputeLimits();
                return;
            }
            int w = Mathf.Max(64, Mathf.RoundToInt(Screen.width * scale)), h = Mathf.Max(64, Mathf.RoundToInt(Screen.height * scale));
            if (target != null && target.width == w && target.height == h && target.antiAliasing == lastAa) return;
            if (target != null) { cam.targetTexture = null; target.Release(); Destroy(target); }
            target = new RenderTexture(w, h, 24, RenderTextureFormat.Default)
            {
                name = "World", antiAliasing = lastAa, filterMode = FilterMode.Bilinear, useMipMap = false, hideFlags = HideFlags.DontSave,
                // The multisampled surface only needs to exist on chip while the world draws (Metal / Vulkan tilers).
                memorylessMode = lastAa > 1 ? RenderTextureMemoryless.MSAA : RenderTextureMemoryless.None
            };
            cam.targetTexture = target;
            if (presentCam != null) { presenter.Source = target; presentCam.enabled = true; }
            PlanetCamera pcam = cam.GetComponent<PlanetCamera>();
            if (pcam != null) pcam.RecomputeLimits();
            TargetChanged?.Invoke(target);
        }

        void OnDestroy()
        {
            if (target != null) { if (cam != null) cam.targetTexture = null; target.Release(); Destroy(target); }
        }
    }

    public sealed class WorldPresenter : MonoBehaviour
    {
        public RenderTexture Source;
        void OnPostRender() { if (Source != null) Graphics.Blit(Source, (RenderTexture)null); }
    }
}
