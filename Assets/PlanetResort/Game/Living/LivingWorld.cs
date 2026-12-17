using System;
using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Everything on the planet that moves on its own: the crowd, staff, spaceships and sky traffic,
    /// wildlife, clouds, rain, meteors, night-time glow, and the description of the scene that the audio
    /// mix follows. One MonoBehaviour owning plain subsystems; each frame it gathers the camera state once,
    /// starts the crowd build on worker threads, lets the lighter systems run while that is in flight, then
    /// collects the crowd and submits every instanced batch.
    ///
    /// Runs after the camera and the planet view (execution order) so nothing here lags the view by a frame.
    /// Draws are issued in LateUpdate with a null camera, so any camera that renders this frame after
    /// LateUpdate — including a postcard capture — sees the living world.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class LivingWorld : MonoBehaviour
    {
        /// <summary>Number of guests drawn this frame (bodies plus impostors).</summary>
        public int VisibleGuests => crowd != null ? crowd.VisibleGuests : 0;
        /// <summary>Guests drawn with their full animated body this frame.</summary>
        public int DetailedGuests => crowd != null ? crowd.DetailedGuests : 0;
        /// <summary>0..1: how crowded it is around the point the camera is looking at.</summary>
        public float CrowdDensityNearFocus => crowd != null ? crowd.DensityNearFocus : 0f;
        public int VisibleStaff => staff != null ? staff.Drawn : 0;
        public int NightGlows => glow != null ? glow.Drawn : 0;
        public int WildlifeDrawn => wildlife != null ? wildlife.Drawn : 0;
        public int CloudsDrawn => weather != null ? weather.CloudsDrawn : 0;

        /// <summary>Burst job (true) or the identical main-thread loop (false) for the crowd build.</summary>
        public bool UseJobs
        {
            get => crowd == null || crowd.UseJobs;
            set { if (crowd != null) crowd.UseJobs = value; }
        }

        /// <summary>
        /// Widest aspect ratio any camera will render this frame's draws at (0 = just the live camera).
        /// Culling uses the larger of this and the live camera's aspect, so a capture that is wider than
        /// the screen is still fully populated. Set it before the frame in which the capture happens.
        /// </summary>
        public float CaptureAspect;

        /// <summary>The last scene description sent to the audio mix (also handy for debug overlays).</summary>
        public AudioScene Scene => scene;

        GameSession session;
        ResortSim sim;
        readonly LivingFrame frame = new LivingFrame();
        CrowdRenderer crowd;
        StaffCrowd staff;
        Markers markers;
        ShipViews ships;
        Wildlife wildlife;
        WeatherFx weather;
        NightGlow glow;
        Mesh glowQuad;
        bool ready;
        float crowdTime;
        int submittedFrame = -1;

        // Audio scene.
        AudioScene scene;
        readonly List<Placed> nightVenues = new List<Placed>();
        int venueVersion = -1;
        float ocean01, nightlife01;
        Action<int, int, byte> onBonded;

        public void Init(GameSession session)
        {
            this.session = session;
            sim = session.Sim;
            frame.Session = session; frame.Sim = sim; frame.Planet = session.Planet; frame.Camera = session.Camera;
            frame.Terrain = sim.Terrain; frame.Radius = sim.Terrain.Radius;
            frame.Cam = session.Planet != null && session.Planet.Cam != null ? session.Planet.Cam : App.WorldCamera;
            frame.Profile = App.Quality != null ? App.Quality.Current : QualityManager.Medium;
            frame.Focus = sim.ResortCentre; frame.CamDir = sim.ResortCentre;

            glowQuad = Gfx.Quad(1f);
            frame.Glow = new TintBatch(glowQuad, Gfx.FxGlow, Gfx.ColorId);

            crowd = new CrowdRenderer(); crowd.Init(frame);
            staff = new StaffCrowd(); staff.Init(frame);
            markers = new Markers(); markers.Init(frame);
            ships = new ShipViews(); ships.Init(frame);
            wildlife = new Wildlife(); wildlife.Init(frame, crowd.Material);
            weather = new WeatherFx(); weather.Init(frame, transform);
            glow = new NightGlow(); glow.Init(frame);
            weather.SetParticleScale(frame.Profile.particles);

            onBonded = OnBonded;
            sim.Tourists.Bonded += onBonded;
            ready = true;
        }

        public void ApplyQuality(QualityManager.Profile profile)
        {
            frame.Profile = profile;
            if (weather != null) weather.SetParticleScale(profile.particles);
        }

        /// <summary>World position of a guest's feet, terrain height included. Safe for any index.</summary>
        public Vector3 GuestWorldPosition(int index)
        {
            return crowd != null ? crowd.WorldPosition(index) : Vector3.zero;
        }

        void OnDestroy()
        {
            ready = false;
            if (sim != null && onBonded != null) sim.Tourists.Bonded -= onBonded;
            if (crowd != null) crowd.Dispose();
            if (markers != null) markers.Dispose();
            if (ships != null) ships.Dispose();
            if (wildlife != null) wildlife.Dispose();
            if (weather != null) weather.Dispose();
            LivingGfx.Destroy(glowQuad);
            crowd = null; markers = null; ships = null; wildlife = null; weather = null; staff = null; glow = null;
        }

        // ------------------------------------------------------------------ simulation events

        void OnBonded(int a, int b, byte bond)
        {
            if (!ready || markers == null) return;
            Vector3 pa = crowd.WorldPosition(a), pb = crowd.WorldPosition(b);
            if (pa.sqrMagnitude < 1f) return;
            Vector3 mid = pb.sqrMagnitude < 1f ? pa : (pa + pb) * 0.5f;
            Vector3 up = mid.normalized;
            if (!frame.Visible(up)) return;
            if (bond == TBond.Love)
            {
                markers.PopHeart(mid, up);
                Audio.PlayAt(Sfx.Pop, mid, 0.7f);
            }
            else if (bond == TBond.Friend && Effects.Instance != null && frame.Altitude < 60f) Effects.Instance.Sparkle(mid + up * 0.25f, up, 5);
        }

        // ------------------------------------------------------------------ frame

        void LateUpdate() { SubmitNow(); }

        /// <summary>
        /// Builds and queues this frame's draws. Normally called from LateUpdate; call it yourself first if
        /// you are about to render the world camera by hand earlier in the frame (Graphics.DrawMesh-style
        /// draws only exist for cameras that render after they were queued). Runs at most once per frame.
        /// </summary>
        public void SubmitNow()
        {
            if (!ready || sim == null || frame.Planet == null) return;
            if (submittedFrame == Time.frameCount) return;
            if (frame.Cam == null) { frame.Cam = App.WorldCamera; if (frame.Cam == null) return; }
            submittedFrame = Time.frameCount;
            UpdateFrame();

            BuildController build = session.Build;
            int selected = -1;
            if (build != null && build.SelectedTourist >= 0 && sim.Tourists.Alive(build.SelectedTourist, build.SelectedTouristId)) selected = build.SelectedTourist;
            bool building = build != null && build.Mode != BuildMode.None;

            // Crowd build runs on worker threads while the main thread does everything else.
            crowd.Begin(frame, selected);
            ships.Tick(frame);
            wildlife.Tick(frame, markers);
            weather.Tick(frame, building);
            if (frame.Profile.glow) glow.Tick(frame);
            crowd.End(frame, markers);
            staff.Tick(frame, crowd);
            crowd.Flush();
            markers.Tick(frame);
            frame.Glow.Flush();
            frame.Glow.ResetStats();

            FeedAudio(building);
        }

        void UpdateFrame()
        {
            LivingFrame f = frame;
            f.FrameIndex++;
            f.Dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            f.Paused = sim.Clock.Speed <= 0;
            f.LifeDt = f.Paused ? 0f : f.Dt;
            f.LifeTime += f.LifeDt;
            f.ReduceMotion = App.Settings != null && App.Settings.ReduceMotion;
            f.Motion = f.ReduceMotion ? 0.45f : 1f;

            // Guests move at the simulation's speed, so their legs keep up at 2x and 3x and stop when paused.
            int speed = sim.Clock.Speed;
            crowdTime += f.Dt * (speed <= 0 ? 0f : 1f + 0.35f * (speed - 1));
            if (crowdTime > 4096f) crowdTime -= 4096f;
            Shader.SetGlobalFloat(LivingGfx.CrowdTime, crowdTime);

            Transform ct = f.Cam.transform;
            f.CamPos = ct.position; f.CamRight = ct.right; f.CamUp = ct.up; f.CamForward = ct.forward;
            float d = f.CamPos.magnitude;
            f.CamDir = d > 1e-3f ? f.CamPos / d : Vector3.up;
            f.Altitude = d - f.Radius;
            f.Focus = f.Camera != null ? f.Camera.Focus : f.CamDir;
            if (f.Focus.sqrMagnitude < 0.25f) f.Focus = f.CamDir;
            f.FocusDaylight = sim.Clock.Daylight(f.Focus);
            f.BuildPlanes(CaptureAspect, 1.12f);
        }

        // ------------------------------------------------------------------ audio scene

        void FeedAudio(bool building)
        {
            LivingFrame f = frame;
            float night = Mathf.Clamp01(Mathf.InverseLerp(0.2f, -0.2f, f.FocusDaylight));
            // Only rain patters: snow falls silent and a dust storm is all wind. Breezy climates blow harder all the time.
            Weather w = sim.Weather;
            float front = w.RainAt(f.Focus);
            float rain = w.Kind == Precip.Rain ? front : 0f;
            float gust = (w.Kind == Precip.Dust ? 0.75f : w.Kind == Precip.Snow ? 0.35f : 0.15f) * front + 0.12f * Mathf.Max(0f, w.Wind - 1f);

            // The slower measurements are refreshed a few times a second and eased in between.
            if ((f.FrameIndex & 7) == 0)
            {
                ocean01 = Mathf.Lerp(ocean01, MeasureOcean(f), 0.5f);
                nightlife01 = Mathf.Lerp(nightlife01, MeasureNightlife(f) * night, 0.5f);
            }

            scene.night01 = night;
            scene.zoom01 = f.Camera != null ? f.Camera.Zoom01 : Mathf.InverseLerp(5f, 190f, f.Altitude);
            scene.crowd01 = crowd.DensityNearFocus;
            scene.ocean01 = ocean01;
            scene.rain01 = rain;
            scene.wind01 = Mathf.Clamp01(Mathf.InverseLerp(15f, 140f, f.Altitude) * 0.85f + gust);
            scene.nightlife01 = nightlife01;
            scene.building = building;
            scene.paused = f.Paused;
            Audio.SetScene(scene);
        }

        /// <summary>Share of the ground around the focus that is under water (13 samples, nearer ones count double).</summary>
        float MeasureOcean(LivingFrame f)
        {
            PlanetTerrain terrain = f.Terrain;
            GeoGrid grid = terrain.Grid;
            float R = f.Radius;
            SphereMath.Basis(f.Focus, out Vector3 east, out Vector3 north);
            int hint = grid.Nearest(f.Focus);
            float wet = terrain.Height[hint] < 0f ? 2f : 0f, total = 2f;
            float r1 = 3f + f.Altitude * 0.15f;
            for (int ring = 1; ring <= 2; ring++)
            {
                float r = r1 * ring, weight = ring == 1 ? 2f : 1f;
                for (int k = 0; k < 6; k++)
                {
                    float a = k * (Mathf.PI / 3f) + ring * 0.5f;
                    Vector3 dir = (f.Focus * R + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * r).normalized;
                    int v = grid.Nearest(dir, hint);
                    if (terrain.Height[v] < 0f) wet += weight;
                    total += weight;
                }
            }
            return wet / total;
        }

        /// <summary>0..1: how much open, occupied nightlife is close to the focus (before the night factor).</summary>
        float MeasureNightlife(LivingFrame f)
        {
            World w = sim.World;
            if (w.Version != venueVersion)
            {
                venueVersion = w.Version;
                nightVenues.Clear();
                for (int i = 0; i < w.Items.Count; i++)
                {
                    Placed p = w.Items[i];
                    if (p.def.cat == "night" || p.def.night) nightVenues.Add(p);
                }
            }
            if (nightVenues.Count == 0) return 0f;
            float reach = Mathf.Cos(Mathf.Min(1.2f, (10f + f.Altitude * 0.25f) / f.Radius));
            float sum = 0f;
            for (int i = 0; i < nightVenues.Count; i++)
            {
                Placed p = nightVenues[i];
                if (Vector3.Dot(p.dir, f.Focus) < reach) continue;
                int cap = Mathf.Max(1, p.Capacity);
                sum += p.occupants > 0 ? 0.35f + 0.65f * Mathf.Min(1f, p.occupants / (float)cap) : 0.1f;
            }
            return Mathf.Clamp01(sum / 2.5f);
        }
    }
}
