using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace PlanetResort.Game
{
    /// <summary>
    /// What the phone itself says about power and reading comfort: whether its power saver (Android) or Low
    /// Power Mode (iOS) is on, and the text size the player chose for the whole phone. Android is read over
    /// JNI, iOS through Plugins/iOS/PRDevice.mm. Everywhere else, and if anything goes wrong, the answers are
    /// "no power saving" and "standard text".
    /// </summary>
    public static class DeviceInfo
    {
        /// <summary>True while the phone is saving power on the player's say-so.</summary>
        public static bool PowerSaverOn()
        {
            try { return Platform.PowerSaver(); }
            catch (Exception e) { Debug.LogWarning("Power saver state unavailable: " + e.Message); return false; }
        }

        /// <summary>The phone's text size as a multiple of its default (1 = standard).</summary>
        public static float SystemTextScale()
        {
            try
            {
                float s = Platform.TextScale();
                return s > 0.3f && s < 5f ? s : 1f;
            }
            catch (Exception e) { Debug.LogWarning("System text size unavailable: " + e.Message); return 1f; }
        }

        static class Platform
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            static AndroidJavaObject Activity()
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    return player.GetStatic<AndroidJavaObject>("currentActivity");
            }

            public static bool PowerSaver()
            {
                using (AndroidJavaObject activity = Activity())
                using (AndroidJavaObject power = activity.Call<AndroidJavaObject>("getSystemService", "power"))
                    return power != null && power.Call<bool>("isPowerSaveMode");
            }

            public static float TextScale()
            {
                using (AndroidJavaObject activity = Activity())
                using (AndroidJavaObject resources = activity.Call<AndroidJavaObject>("getResources"))
                using (AndroidJavaObject config = resources.Call<AndroidJavaObject>("getConfiguration"))
                    return config.Get<float>("fontScale");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            [DllImport("__Internal")] static extern int _PRLowPowerMode();
            [DllImport("__Internal")] static extern float _PRTextScale();

            public static bool PowerSaver() => _PRLowPowerMode() != 0;
            public static float TextScale() => _PRTextScale();
#else
            public static bool PowerSaver() => false;
            public static float TextScale() => 1f;
#endif
        }
    }
}
