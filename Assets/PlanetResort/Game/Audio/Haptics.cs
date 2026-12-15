using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace PlanetResort.Game
{
    /// <summary>
    /// Short tactile feedback. Android: Vibrator / VibrationEffect over JNI (amplitude from API 26, predefined effects
    /// from API 29, plain Handheld.Vibrate only as a last resort for Heavy). iOS: UIFeedbackGenerator through
    /// Plugins/iOS/PRHaptics.mm. A no-op in the Editor and on every other platform.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled { get; set; } = true;

        const float MinGap = 0.03f;     // never buzz more often than this
        static float last = -1f;

        public static void Light() => Fire(Kind.Light);
        public static void Medium() => Fire(Kind.Medium);
        public static void Heavy() => Fire(Kind.Heavy);
        public static void Success() => Fire(Kind.Success);
        public static void Warning() => Fire(Kind.Warning);
        public static void Selection() => Fire(Kind.Selection);

        enum Kind { Light, Medium, Heavy, Success, Warning, Selection }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            last = -1f;
#if UNITY_ANDROID && !UNITY_EDITOR
            initialised = false; vibrator = null; effectClass = null;
#endif
        }

        static void Fire(Kind kind)
        {
            if (!Enabled) return;
            float now = Time.unscaledTime;
            if (now - last < MinGap && now >= last) return;
            last = now;
            try { Platform(kind); }
            catch (Exception e)
            {
                // Haptics must never take the game down; switch off after the first failure.
                Enabled = false;
                Debug.LogWarning("Haptics disabled: " + e.Message);
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static bool initialised, hasVibrator, hasAmplitude;
        static int sdk;
        static AndroidJavaObject vibrator;
        static AndroidJavaClass effectClass;

        // VibrationEffect constants.
        const int EffectClick = 0, EffectDoubleClick = 1, EffectTick = 2, EffectHeavyClick = 5;

        static void Init()
        {
            initialised = true;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (sdk >= 31)
                    {
                        using (var manager = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                            if (manager != null) vibrator = manager.Call<AndroidJavaObject>("getDefaultVibrator");
                    }
                    if (vibrator == null) vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                hasVibrator = vibrator != null && vibrator.Call<bool>("hasVibrator");
                hasAmplitude = hasVibrator && sdk >= 26 && vibrator.Call<bool>("hasAmplitudeControl");
                if (hasVibrator && sdk >= 26) effectClass = new AndroidJavaClass("android.os.VibrationEffect");
            }
            catch (Exception e)
            {
                vibrator = null; hasVibrator = false; effectClass = null;
                Debug.LogWarning("Haptics: vibrator service unavailable (" + e.Message + ")");
            }
        }

        static void Platform(Kind kind)
        {
            if (!initialised) Init();
            if (vibrator == null)
            {
                if (kind == Kind.Heavy) Handheld.Vibrate();     // coarse fallback, reserved for the one strong cue
                return;
            }
            if (!hasVibrator) return;

            if (sdk >= 29)
            {
                switch (kind)
                {
                    case Kind.Selection: Predefined(EffectTick); return;
                    case Kind.Light: if (hasAmplitude) OneShot(12, 70); else Predefined(EffectTick); return;
                    case Kind.Medium: Predefined(EffectClick); return;
                    case Kind.Heavy: Predefined(EffectHeavyClick); return;
                    case Kind.Warning: Predefined(EffectDoubleClick); return;
                    default: Waveform(new long[] { 0, 16, 70, 30 }, new[] { 0, 110, 0, 230 }); return;
                }
            }
            if (sdk >= 26)
            {
                switch (kind)
                {
                    case Kind.Selection: OneShot(8, 50); return;
                    case Kind.Light: OneShot(12, 80); return;
                    case Kind.Medium: OneShot(20, 150); return;
                    case Kind.Heavy: OneShot(35, 255); return;
                    case Kind.Warning: Waveform(new long[] { 0, 22, 60, 22 }, new[] { 0, 200, 0, 200 }); return;
                    default: Waveform(new long[] { 0, 16, 70, 30 }, new[] { 0, 110, 0, 230 }); return;
                }
            }
            // Before API 26 there is no amplitude: only duration. Old motors cannot render the tiny ticks, so skip those.
            switch (kind)
            {
                case Kind.Selection: return;
                case Kind.Light: vibrator.Call("vibrate", 10L); return;
                case Kind.Medium: vibrator.Call("vibrate", 20L); return;
                case Kind.Heavy: vibrator.Call("vibrate", 40L); return;
                case Kind.Warning: vibrator.Call("vibrate", new long[] { 0, 25, 60, 25 }, -1); return;
                default: vibrator.Call("vibrate", new long[] { 0, 15, 70, 30 }, -1); return;
            }
        }

        static void OneShot(long milliseconds, int amplitude)
        {
            // Amplitude must be 1..255, or -1 (DEFAULT_AMPLITUDE) on devices without amplitude control.
            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, hasAmplitude ? Mathf.Clamp(amplitude, 1, 255) : -1))
                vibrator.Call("vibrate", effect);
        }

        static void Predefined(int effectId)
        {
            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createPredefined", effectId))
                vibrator.Call("vibrate", effect);
        }

        static void Waveform(long[] timings, int[] amplitudes)
        {
            if (!hasAmplitude)
            {
                using (var effect = effectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, -1))
                    vibrator.Call("vibrate", effect);
                return;
            }
            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1))
                vibrator.Call("vibrate", effect);
        }
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void _PRHapticsImpact(int style);
        [DllImport("__Internal")] static extern void _PRHapticsNotification(int type);
        [DllImport("__Internal")] static extern void _PRHapticsSelection();

        static void Platform(Kind kind)
        {
            switch (kind)
            {
                case Kind.Light: _PRHapticsImpact(0); break;        // UIImpactFeedbackStyleLight
                case Kind.Medium: _PRHapticsImpact(1); break;       // UIImpactFeedbackStyleMedium
                case Kind.Heavy: _PRHapticsImpact(2); break;        // UIImpactFeedbackStyleHeavy
                case Kind.Success: _PRHapticsNotification(0); break; // UINotificationFeedbackTypeSuccess
                case Kind.Warning: _PRHapticsNotification(1); break; // UINotificationFeedbackTypeWarning
                default: _PRHapticsSelection(); break;
            }
        }
#else
        static void Platform(Kind kind) { }
#endif
    }
}
