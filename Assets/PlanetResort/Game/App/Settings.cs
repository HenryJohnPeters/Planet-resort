using System;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    public enum QualityTier { Auto = 0, Low = 1, Medium = 2, High = 3 }

    /// <summary>Which ways up the game may turn. Auto follows the phone; the others hold still (handy in bed).</summary>
    public enum RotationLock { Auto = 0, Portrait = 1, Landscape = 2 }

    /// <summary>Player preferences, stored in PlayerPrefs so they survive even if the save file is lost.</summary>
    public sealed class Settings
    {
        public float MasterVolume = 1f, MusicVolume = 0.7f, SfxVolume = 0.9f, AmbienceVolume = 0.8f;
        public QualityTier Quality = QualityTier.Auto;
        public int TargetFps = 60;
        /// <summary>30 fps, reduced resolution and thinner crowds to save power and heat.</summary>
        public bool BatterySaver;
        /// <summary>Switch battery saver on automatically below 20% charge.</summary>
        public bool AutoBatterySaver = true;
        /// <summary>
        /// Drop to 30 fps when nobody has touched the screen for a while, and let the screen sleep after a long
        /// idle spell. The first touch brings everything straight back.
        /// </summary>
        public bool IdleSaver = true;
        public RotationLock Rotation = RotationLock.Auto;
        public bool Haptics = true;
        // Accessibility
        public float TextScale = 1f;
        /// <summary>
        /// The player has set the text size themselves. Until then it follows the phone's own text size, read
        /// at every launch, so someone who reads everything large gets large text from the first screen.
        /// </summary>
        public bool TextScaleCustom;
        public bool ColourBlind;
        public bool ReduceMotion;
        public bool LeftHanded;
        public bool RadioCaptions = true;
        // Construction
        public bool SnapByDefault = true;
        public bool ConfirmDemolish;
        // Pace: how much the game asks for attention.
        /// <summary>Story events open their question straight away; off, they wait in a banner until tapped.</summary>
        public bool EventPopups = true;
        /// <summary>The resort board offers optional timed challenges now and then.</summary>
        public bool Challenges = true;

        public event Action Changed;

        const float SaveDelay = 0.6f;
        float saveDue = -1f;

        /// <summary>Writes changed settings to disk once they have settled. Called every frame by the app.</summary>
        public void SaveIfDue()
        {
            if (saveDue >= 0f && Time.unscaledTime >= saveDue) SaveNow();
        }

        /// <summary>Writes any unsaved change straight away (the app is going to the background or closing).</summary>
        public void SaveNow()
        {
            if (saveDue < 0f) return;
            saveDue = -1f;
            PlayerPrefs.Save();
        }

        const string Prefix = "pr.";

        public void Load()
        {
            MasterVolume = PlayerPrefs.GetFloat(Prefix + "vol.master", MasterVolume);
            MusicVolume = PlayerPrefs.GetFloat(Prefix + "vol.music", MusicVolume);
            SfxVolume = PlayerPrefs.GetFloat(Prefix + "vol.sfx", SfxVolume);
            AmbienceVolume = PlayerPrefs.GetFloat(Prefix + "vol.amb", AmbienceVolume);
            Quality = (QualityTier)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "quality", (int)Quality), 0, 3);
            TargetFps = PlayerPrefs.GetInt(Prefix + "fps", TargetFps) >= 60 ? 60 : 30;
            BatterySaver = PlayerPrefs.GetInt(Prefix + "battery", 0) == 1;
            AutoBatterySaver = PlayerPrefs.GetInt(Prefix + "autobattery", 1) == 1;
            IdleSaver = PlayerPrefs.GetInt(Prefix + "idlesaver", 1) == 1;
            Rotation = (RotationLock)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "rotation", 0), 0, 2);
            Haptics = PlayerPrefs.GetInt(Prefix + "haptics", 1) == 1;
            TextScale = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "textscale", TextScale), Ergonomics.TextScaleMin, Ergonomics.TextScaleMax);
            // Anyone who moved the slider before this setting existed keeps their choice.
            TextScaleCustom = PlayerPrefs.GetInt(Prefix + "textscale.custom", Mathf.Approximately(TextScale, 1f) ? 0 : 1) == 1;
            if (!TextScaleCustom) TextScale = Ergonomics.TextScaleFromSystem(DeviceInfo.SystemTextScale());
            ColourBlind = PlayerPrefs.GetInt(Prefix + "colourblind", 0) == 1;
            ReduceMotion = PlayerPrefs.GetInt(Prefix + "reducemotion", 0) == 1;
            LeftHanded = PlayerPrefs.GetInt(Prefix + "lefthanded", 0) == 1;
            RadioCaptions = PlayerPrefs.GetInt(Prefix + "captions", 1) == 1;
            SnapByDefault = PlayerPrefs.GetInt(Prefix + "snap", 1) == 1;
            ConfirmDemolish = PlayerPrefs.GetInt(Prefix + "confirmdemolish", 0) == 1;
            EventPopups = PlayerPrefs.GetInt(Prefix + "eventpopups", 1) == 1;
            Challenges = PlayerPrefs.GetInt(Prefix + "challenges", 1) == 1;
        }

        /// <summary>Persists and notifies listeners. Call after changing any field.</summary>
        public void Apply()
        {
            PlayerPrefs.SetFloat(Prefix + "vol.master", MasterVolume);
            PlayerPrefs.SetFloat(Prefix + "vol.music", MusicVolume);
            PlayerPrefs.SetFloat(Prefix + "vol.sfx", SfxVolume);
            PlayerPrefs.SetFloat(Prefix + "vol.amb", AmbienceVolume);
            PlayerPrefs.SetInt(Prefix + "quality", (int)Quality);
            PlayerPrefs.SetInt(Prefix + "fps", TargetFps);
            PlayerPrefs.SetInt(Prefix + "battery", BatterySaver ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "autobattery", AutoBatterySaver ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "idlesaver", IdleSaver ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "rotation", (int)Rotation);
            PlayerPrefs.SetInt(Prefix + "haptics", Haptics ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "textscale", TextScale);
            PlayerPrefs.SetInt(Prefix + "textscale.custom", TextScaleCustom ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "colourblind", ColourBlind ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "reducemotion", ReduceMotion ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "lefthanded", LeftHanded ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "captions", RadioCaptions ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "snap", SnapByDefault ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "confirmdemolish", ConfirmDemolish ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "eventpopups", EventPopups ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "challenges", Challenges ? 1 : 0);
            // Writing to disk waits until the settings have been left alone for a moment: one drag of a
            // slider is dozens of Apply calls, and each Save is a file write on the main thread.
            saveDue = Time.unscaledTime + SaveDelay;
            Audio.SetVolumes(MasterVolume, MusicVolume, SfxVolume, AmbienceVolume);
            Game.Haptics.Enabled = Haptics;
            Changed?.Invoke();
        }
    }
}
