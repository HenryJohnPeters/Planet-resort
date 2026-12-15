using UnityEngine;

namespace PlanetResort.Game
{
    /// <summary>
    /// Static front door for all sound. Everything is synthesised at runtime (see Dsp/), owned by one hidden
    /// AudioDirector object. Every call is safe before Init and before the clips are ready: it simply does nothing.
    /// </summary>
    public static class Audio
    {
        static AudioDirector director;

        // The scene and mode are kept here so they can be set before Init and survive a director rebuild.
        internal static AudioScene Scene = DefaultScene();
        internal static float SceneSetTime = -100f;
        internal static bool MenuModeExplicit, MenuMode;
        internal static float Master = 1f, Music = 1f, SfxVolume = 1f, Ambience = 1f;

        static AudioScene DefaultScene() => new AudioScene { zoom01 = 0.7f, ocean01 = 0.6f, wind01 = 0.2f };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            director = null;
            Scene = DefaultScene();
            SceneSetTime = -100f;
            MenuModeExplicit = false; MenuMode = false;
            Master = Music = SfxVolume = Ambience = 1f;
            pendingPause = false;
        }

        /// <summary>Creates the hidden AudioDirector object and starts generating clips in the background. Safe to call twice.</summary>
        public static void Init(Transform parent)
        {
            if (director != null) return;
            var go = new GameObject("AudioDirector") { hideFlags = HideFlags.HideInHierarchy };
            if (parent != null) go.transform.SetParent(parent, false);
            else if (Application.isPlaying) Object.DontDestroyOnLoad(go);
            director = go.AddComponent<AudioDirector>();
        }

        /// <summary>True once the whole sfx bank has been generated and uploaded.</summary>
        public static bool Ready => director != null && director.SfxReady;

        public static void Play(Sfx id, float volume = 1f, float pitch = 1f)
        {
            if (director != null) director.PlaySfx(id, volume, pitch, 0f);
        }

        /// <summary>Light positional playback: attenuated and panned from where the point sits relative to the main camera.</summary>
        public static void PlayAt(Sfx id, Vector3 worldPos, float volume = 1f)
        {
            if (director != null) director.PlaySfxAt(id, worldPos, volume);
        }

        /// <summary>Bus volumes 0..1. Changes glide over a fraction of a second, so sliders never zipper.</summary>
        public static void SetVolumes(float master, float music, float sfx, float ambience)
        {
            Master = Mathf.Clamp01(master); Music = Mathf.Clamp01(music);
            SfxVolume = Mathf.Clamp01(sfx); Ambience = Mathf.Clamp01(ambience);
        }

        /// <summary>Drives adaptive music + ambience every frame from the game.</summary>
        public static void SetScene(in AudioScene scene)
        {
            Scene = scene;
            SceneSetTime = Time.unscaledTime;
        }

        /// <summary>
        /// Plays the comedic "radio DJ voice": a jingle then pitched syllable blips paced to the text length.
        /// Returns duration in seconds (jingle + speech; 0 only when the text has nothing to say). The duration is
        /// reported even while audio is not ready or paused, so captions can always be timed from it.
        /// </summary>
        public static float SpeakRadio(string text)
        {
            if (director != null) return director.SpeakRadio(text);
            if (string.IsNullOrEmpty(text)) return 0f;
            RadioPlan plan = RadioVoiceSynth.Plan(text);
            return plan.count == 0 ? 0f : RadioVoiceSynth.JingleSeconds - AudioDirector.JingleOverlap + plan.seconds;
        }

        /// <summary>Main-menu theme vs in-game music. Until this is called once, menu mode is assumed while nobody feeds SetScene.</summary>
        public static void SetMenuMode(bool menu)
        {
            MenuModeExplicit = true;
            MenuMode = menu;
        }

        /// <summary>Hard pause of everything except interface sounds (pause menu, rewarded ad, ...). App backgrounding is handled automatically.</summary>
        public static void Pause(bool paused)
        {
            if (director != null) director.SetUserPaused(paused);
            else pendingPause = paused;
        }

        internal static bool pendingPause;
    }
}
