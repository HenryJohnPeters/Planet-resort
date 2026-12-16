using System;
using UnityEngine;

namespace PlanetResort.Game
{
    public enum QualityTier { Auto = 0, Low = 1, Medium = 2, High = 3 }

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
        public bool Haptics = true;
        // Accessibility
        public float TextScale = 1f;
        public bool ColourBlind;
        public bool ReduceMotion;
        public bool LeftHanded;
        public bool RadioCaptions = true;
        // Construction
        public bool SnapByDefault = true;
        public bool ConfirmDemolish;

        public event Action Changed;

        const string Prefix = "pr.";
        float saveIn = -1f;

        /// <summary>Writes pending changes to disk once they have settled. Called every frame by App.</summary>
        public void Tick(float dt)
        {
            if (saveIn < 0f) return;
            saveIn -= dt;
            if (saveIn < 0f) PlayerPrefs.Save();
        }

        /// <summary>Writes pending changes now (pause, quit).</summary>
        public void Flush()
        {
            if (saveIn < 0f) return;
            saveIn = -1f;
            PlayerPrefs.Save();
        }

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
            Haptics = PlayerPrefs.GetInt(Prefix + "haptics", 1) == 1;
            TextScale = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "textscale", TextScale), 0.85f, 1.35f);
            ColourBlind = PlayerPrefs.GetInt(Prefix + "colourblind", 0) == 1;
            ReduceMotion = PlayerPrefs.GetInt(Prefix + "reducemotion", 0) == 1;
            LeftHanded = PlayerPrefs.GetInt(Prefix + "lefthanded", 0) == 1;
            RadioCaptions = PlayerPrefs.GetInt(Prefix + "captions", 1) == 1;
            SnapByDefault = PlayerPrefs.GetInt(Prefix + "snap", 1) == 1;
            ConfirmDemolish = PlayerPrefs.GetInt(Prefix + "confirmdemolish", 0) == 1;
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
            PlayerPrefs.SetInt(Prefix + "haptics", Haptics ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "textscale", TextScale);
            PlayerPrefs.SetInt(Prefix + "colourblind", ColourBlind ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "reducemotion", ReduceMotion ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "lefthanded", LeftHanded ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "captions", RadioCaptions ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "snap", SnapByDefault ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "confirmdemolish", ConfirmDemolish ? 1 : 0);
            // Writing PlayerPrefs to disk is slow on phones and Apply runs on every step of a slider drag, so
            // the write waits until changes have stopped for a moment (or the app is paused or quits).
            saveIn = 0.75f;
            Audio.SetVolumes(MasterVolume, MusicVolume, SfxVolume, AmbienceVolume);
            Game.Haptics.Enabled = Haptics;
            Changed?.Invoke();
        }
    }
}
