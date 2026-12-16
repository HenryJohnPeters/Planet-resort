using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>One loaded planet: the simulation plus everything that draws and controls it.</summary>
    public sealed class GameSession : MonoBehaviour
    {
        public ResortSim Sim { get; private set; }
        public PlanetView Planet { get; private set; }
        public PlanetCamera Camera { get; private set; }
        public BuildController Build { get; private set; }
        public BuildingViews Buildings { get; private set; }
        public PathViews Paths { get; private set; }
        public VegetationRenderer Vegetation { get; private set; }
        public GhostView Ghost { get; private set; }
        public ModelCache Models { get; private set; }
        public Effects Fx { get; private set; }
        public LivingWorld Living { get; private set; }
        public bool Ready { get; private set; }
        /// <summary>The save could not be restored and the planet was started afresh instead.</summary>
        public bool RecoveredFresh { get; private set; }
        public bool Sandbox => Sim != null && Sim.Sandbox;
        /// <summary>Welcome-back money granted when this session was loaded (0 if none).</summary>
        public int OfflineEarnings { get; private set; }
        public double SecondsAway { get; private set; }

        /// <summary>Builds the session over several frames so the splash screen keeps animating.</summary>
        public IEnumerator Load(GameData data, PlanetDef planet, PlanetSave save, bool sandbox, Camera cam, double secondsAway, Action<float> progress)
        {
            progress?.Invoke(0.05f);
            int capacity = 4096;
            // The device's guest cap must apply while the save is restored, or a big resort loads every guest as
            // an individual agent on a phone that can only afford to simulate half of them.
            int simCap = App.Quality != null ? App.Quality.Current.simCap : 0;
            // Terrain generation and save restoration are pure C#: do them off the main thread.
            Task<ResortSim> task = Task.Run(() => new ResortSim(data, planet, save, sandbox, capacity, simCap: simCap));
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted)
            {
                Debug.LogException(task.Exception);
                // A damaged planet save must never lock the player out: fall back to a fresh planet.
                RecoveredFresh = save != null;
                save = null;
                task = Task.Run(() => new ResortSim(data, planet, null, sandbox, capacity, simCap: simCap));
                while (!task.IsCompleted) yield return null;
                if (task.IsFaulted) { Debug.LogException(task.Exception); yield break; }
            }
            Sim = task.Result;
            progress?.Invoke(0.45f);
            yield return null;

            Models = new ModelCache(data);
            Planet = new GameObject("Planet").AddComponent<PlanetView>();
            Planet.transform.SetParent(transform, false);
            Planet.Build(Sim, cam);
            progress?.Invoke(0.65f);
            yield return null;

            Camera = cam.gameObject.GetComponent<PlanetCamera>();
            if (Camera == null) Camera = cam.gameObject.AddComponent<PlanetCamera>();
            Camera.Init(cam, Planet);
            if (save != null && save.camera != null && save.camera.Length >= 4) Camera.SetState(save.camera);
            else Camera.SetView(Sim.ResortCentre, 55f);

            Fx = new GameObject("Effects").AddComponent<Effects>();
            Fx.transform.SetParent(transform, false);
            Buildings = new GameObject("Buildings").AddComponent<BuildingViews>();
            Buildings.transform.SetParent(transform, false);
            Buildings.Init(Sim, Planet, Models);
            Paths = new GameObject("Paths").AddComponent<PathViews>();
            Paths.transform.SetParent(transform, false);
            Paths.Init(Sim, Planet);
            progress?.Invoke(0.8f);
            yield return null;

            Vegetation = new GameObject("Vegetation").AddComponent<VegetationRenderer>();
            Vegetation.transform.SetParent(transform, false);
            Vegetation.Init(Sim, Planet, Models);
            Ghost = new GameObject("Ghost").AddComponent<GhostView>();
            Ghost.transform.SetParent(transform, false);
            Ghost.Init(Planet, Models);
            Build = new GameObject("Build").AddComponent<BuildController>();
            Build.transform.SetParent(transform, false);
            Build.Init(Sim, Planet, Camera, Buildings, Paths, Ghost);
            Build.Snap = App.Settings.SnapByDefault;
            progress?.Invoke(0.9f);
            yield return null;

            Living = new GameObject("Living world").AddComponent<LivingWorld>();
            Living.transform.SetParent(transform, false);
            Living.Init(this);

            if (App.Compositor != null) App.Compositor.BeforeCapture += SubmitDraws;
            Sim.Flow.StartWorker();
            SecondsAway = secondsAway;
            OfflineEarnings = save != null ? Sim.ApplyOffline(secondsAway, FirstClass.OfflineCapSeconds(App.Saves != null ? App.Saves.Game : null)) : 0;
            ApplyQuality();
            ApplyAccessibility();
            Ready = true;
            progress?.Invoke(1f);
        }

        /// <summary>
        /// Credits takings for time spent in the background: the simulation does not run there, so without this
        /// switching apps for an hour earned nothing while closing the game for an hour earned plenty.
        /// </summary>
        public int CreditAway(double seconds)
        {
            if (!Ready || Sim == null) return 0;
            int got = Sim.ApplyOffline(seconds, FirstClass.OfflineCapSeconds(App.Saves != null ? App.Saves.Game : null));
            if (got <= 0) return 0;
            SecondsAway = seconds;
            OfflineEarnings = got;
            return got;
        }

        public void ApplyQuality()
        {
            if (Sim == null) return;
            QualityManager.Profile p = App.Quality.Current;
            Sim.Tourists.SimCap = Mathf.Min(Sim.Tourists.Capacity, p.simCap);
            if (Vegetation != null) Vegetation.Density = p.vegetation;
            if (Fx != null) Fx.Amount = p.particles * (App.Settings.ReduceMotion ? 0.4f : 1f);
            if (Living != null) Living.ApplyQuality(p);
        }

        public void ApplyAccessibility()
        {
            if (Buildings != null) Buildings.SetReduceMotion(App.Settings.ReduceMotion);
            if (Camera != null) Camera.TiltScale = 1f;
            if (Fx != null) Fx.Amount = App.Quality.Current.particles * (App.Settings.ReduceMotion ? 0.4f : 1f);
        }

        /// <summary>Advances the simulation and feeds camera-driven level of detail back into it.</summary>
        public void Tick(float dt)
        {
            if (!Ready) return;
            Sim.Tourists.FocusDir = Planet.CameraDir;
            Sim.Tourists.FocusCos = Planet.VisibleCos(0.25f);
            Sim.Tick(dt);
        }

        /// <summary>A random interesting place for the cinematic camera: a busy building, or failing that the resort centre.</summary>
        public Vector3? PointOfInterest()
        {
            if (Sim == null) return null;
            var items = Sim.World.Items;
            for (int tries = 0; tries < 8 && items.Count > 0; tries++)
            {
                Placed p = items[UnityEngine.Random.Range(0, items.Count)];
                if (!p.def.IsDeco) return p.dir;
            }
            return Sim.ResortCentre;
        }

        void SubmitDraws()
        {
            if (!Ready) return;
            if (Vegetation != null) Vegetation.Submit(false); // a capture can have another aspect ratio: no frustum test
            if (Living != null) Living.SubmitNow();
            if (Buildings != null) Buildings.SubmitShadows();
        }

        void OnDestroy()
        {
            if (App.Compositor != null) App.Compositor.BeforeCapture -= SubmitDraws;
            if (Sim != null) Sim.Dispose();
            if (Models != null) Models.Clear();
        }
    }
}
