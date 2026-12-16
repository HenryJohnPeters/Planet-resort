using System;
using UnityEngine;

namespace PlanetResort.Game
{
    /// <summary>
    /// Keeps the frame rate steady without making the planet look empty. Resolution is the first thing to
    /// give (the world renders into a scaled buffer while the UI stays crisp), then vegetation density and
    /// particle counts; crowd *numbers* are the last resort, and distant guests drop to cheaper impostors
    /// long before any are hidden. Runs automatically unless the player pins a tier.
    /// </summary>
    public sealed class QualityManager
    {
        public struct Profile
        {
            public float renderScale;       // 0.55..1 of native resolution for the 3D view
            public int msaa;                // 0, 2 or 4
            public int crowdDetailed;       // guests drawn with the animated mesh
            public int crowdTotal;          // guests drawn at all (the rest become impostor dots)
            public int simCap;              // guests simulated individually
            public float vegetation;        // 0..1
            public float particles;         // 0..1
            public bool glow;               // night-light halos
        }

        public static readonly Profile Low = new Profile { renderScale = 0.7f, msaa = 0, crowdDetailed = 250, crowdTotal = 1200, simCap = 1200, vegetation = 0.55f, particles = 0.5f, glow = false };
        public static readonly Profile Medium = new Profile { renderScale = 0.85f, msaa = 2, crowdDetailed = 600, crowdTotal = 2500, simCap = 2500, vegetation = 0.8f, particles = 0.8f, glow = true };
        public static readonly Profile High = new Profile { renderScale = 1f, msaa = 4, crowdDetailed = 1200, crowdTotal = 4000, simCap = 4000, vegetation = 1f, particles = 1f, glow = true };

        public Profile Current { get; private set; } = Medium;
        public QualityTier ActiveTier { get; private set; } = QualityTier.Medium;
        public int TargetFps { get; private set; } = 60;
        /// <summary>Nobody has touched the screen for a while, so frames are rationed (see <see cref="Settings.IdleSaver"/>).</summary>
        public bool Idle { get; private set; }
        /// <summary>The frame rate actually asked for right now. Idle, a resort ticking along needs no more than 30.</summary>
        public int FrameRate => PlanetResort.Core.Ergonomics.FrameRate(TargetFps, Idle);
        public float AverageFrameMs { get; private set; } = 16.6f;
        public bool BatterySaverActive { get; private set; }
        public event Action Changed;

        readonly Settings settings;
        float slowTime, fastTime, checkTimer;
        float dynamicScale = 1f;
        float batteryTimer;
        bool autoStarted;
        QualityTier deviceTier;
        // Back-off: an upgrade that has to be undone soon after makes the next attempt wait longer, so a phone
        // sitting right at the threshold does not flip resolution back and forth every few seconds.
        float fastNeeded = 12f, upgradedAt = -999f;

        public QualityManager(Settings settings)
        {
            this.settings = settings;
            QualitySettings.vSyncCount = 0;
            // MSAA lives on the world render target only (WorldCompositor): the native-resolution screen carries
            // just the UI, and changing the back buffer's MSAA at runtime can rebuild the display surface on
            // Android (a hitch or a black flash) every time the tier moves.
            QualitySettings.antiAliasing = 0;
            settings.Changed += Reconfigure;
            Reconfigure();
        }

        /// <summary>First guess for a device nobody has profiled yet.</summary>
        static QualityTier GuessTier()
        {
            int mem = SystemInfo.systemMemorySize, gpuMem = SystemInfo.graphicsMemorySize, cores = SystemInfo.processorCount;
            if (!Application.isMobilePlatform) return QualityTier.High;
            if (mem >= 7000 && cores >= 8 && gpuMem >= 3000) return QualityTier.High;
            if (mem >= 3500 && cores >= 6) return QualityTier.Medium;
            return QualityTier.Low;
        }

        void Reconfigure()
        {
            bool saver = settings.BatterySaver || BatterySaverActive;
            if (settings.Quality != QualityTier.Auto) { ActiveTier = settings.Quality; dynamicScale = 1f; }
            else if (!autoStarted) { ActiveTier = deviceTier = GuessTier(); autoStarted = true; }
            QualityTier tier = ActiveTier;
            Profile p = For(tier);
            // Simulated guest numbers are gameplay, not a graphics knob: automatic tuning (thermal throttling, a
            // busy moment) must not quietly shrink the resort, so in Auto they follow the device, not the tier.
            p.simCap = For(settings.Quality != QualityTier.Auto ? settings.Quality : deviceTier).simCap;
            if (saver)
            {
                p.renderScale = Mathf.Min(p.renderScale, 0.75f);
                p.msaa = 0; p.particles *= 0.6f; p.vegetation *= 0.8f;
                p.crowdDetailed = Mathf.Min(p.crowdDetailed, 350);
            }
            p.renderScale = Mathf.Clamp(p.renderScale * dynamicScale, 0.55f, 1f);
            Current = p;
            TargetFps = saver ? 30 : settings.TargetFps;
            Application.targetFrameRate = FrameRate;
            Changed?.Invoke();
        }

        static Profile For(QualityTier tier) => tier == QualityTier.Low ? Low : tier == QualityTier.High ? High : Medium;

        /// <summary>Enters or leaves the idle frame rate. Timing history is reset so Auto quality does not mistake it for slowness.</summary>
        public void SetIdle(bool idle)
        {
            if (idle == Idle) return;
            Idle = idle;
            Application.targetFrameRate = FrameRate;
            AverageFrameMs = 1000f / FrameRate;
            slowTime = fastTime = 0f;
        }

        public void Tick(float unscaledDt)
        {
            if (unscaledDt <= 0f || unscaledDt > 0.5f) return; // ignore hitches from loading or app resume
            AverageFrameMs = Mathf.Lerp(AverageFrameMs, unscaledDt * 1000f, 0.05f);

            batteryTimer -= unscaledDt;
            if (batteryTimer <= 0f)
            {
                batteryTimer = 30f;
                bool lowBattery = SystemInfo.batteryStatus == BatteryStatus.Discharging && SystemInfo.batteryLevel >= 0f && SystemInfo.batteryLevel < 0.2f;
                // The phone's own power saver is the player asking every app to go easy: honour it too.
                bool low = settings.AutoBatterySaver && (lowBattery || DeviceInfo.PowerSaverOn());
                if (low != BatterySaverActive) { BatterySaverActive = low; Reconfigure(); }
            }

            if (settings.Quality != QualityTier.Auto) return;
            // At the idle frame rate every phone looks fast: tuning now would climb tiers the device cannot
            // hold, and the player would come back to stutter while Auto stepped down again.
            if (Idle) { slowTime = fastTime = 0f; return; }
            float target = 1000f / FrameRate;
            if (AverageFrameMs > target * 1.18f) { slowTime += unscaledDt; fastTime = 0f; }
            else if (AverageFrameMs < target * 1.03f) { fastTime += unscaledDt; slowTime = 0f; }
            else { slowTime = Mathf.Max(0f, slowTime - unscaledDt); fastTime = 0f; }

            checkTimer -= unscaledDt;
            if (checkTimer > 0f) return;
            checkTimer = 1f;
            if (slowTime > 2.5f)
            {
                slowTime = 0f;
                if (Time.unscaledTime - upgradedAt < 30f) fastNeeded = Mathf.Min(fastNeeded * 2f, 240f);
                // Resolution first; only then step the whole tier down.
                if (dynamicScale > 0.72f) dynamicScale -= 0.08f;
                else if (ActiveTier > QualityTier.Low) { ActiveTier--; dynamicScale = 0.92f; }
                Reconfigure();
            }
            else if (fastTime > fastNeeded)
            {
                fastTime = 0f;
                if (dynamicScale < 1f) { dynamicScale = Mathf.Min(1f, dynamicScale + 0.08f); upgradedAt = Time.unscaledTime; Reconfigure(); }
                else if (ActiveTier < QualityTier.High && ActiveTier < deviceTier + 1) { ActiveTier++; dynamicScale = 0.85f; upgradedAt = Time.unscaledTime; Reconfigure(); }
                else fastNeeded = 12f; // at the ceiling and comfortable: a fresh start for the next slowdown
            }
        }
    }
}
