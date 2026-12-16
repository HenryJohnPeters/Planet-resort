using System;
using System.IO;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Owns the save file: loading with backup recovery, autosave, and capturing the live session.</summary>
    public sealed class SaveService
    {
        public SaveGame Game { get; private set; } = new SaveGame();
        public LoadResult LastLoad { get; private set; } = LoadResult.None;
        public bool LastWriteFailed { get; private set; }
        public float SecondsSinceSave { get; private set; }
        public event Action Saved;
        /// <summary>Written into every save (account-wide progress lives outside the planets).</summary>
        public Career Career;

        public const float AutosaveInterval = 45f;
        readonly string path;
        double sessionStart;

        public SaveService()
        {
            path = Path.Combine(Application.persistentDataPath, "planet-resort.save");
        }

        public string FilePath => path;
        /// <summary>Total seconds of play including the current run, for advert pacing.</summary>
        public double PlaySecondsNow => Game.playSeconds + (Time.realtimeSinceStartupAsDouble - sessionStart);
        public bool HasProgress => Game.planets != null && Game.planets.Length > 0;

        public void Load(GameData data)
        {
            LastLoad = SaveStore.Load(path, out SaveGame loaded);
            if (loaded != null) Game = loaded;
            else
            {
                Game = new SaveGame();
                if (LastLoad == LoadResult.Corrupt)
                {
                    // Keep the unreadable file for support instead of silently overwriting it.
                    try { File.Copy(path, path + ".corrupt", true); } catch (Exception) { }
                }
            }
            if (data.Planets.Length > 0)
            {
                if (string.IsNullOrEmpty(Game.activePlanet) || data.Find(data.Planets, p => p.id == Game.activePlanet) == null) Game.activePlanet = data.Planets[0].id;
                Game.UnlockPlanet(data.Planets[0].id);
            }
            sessionStart = Time.realtimeSinceStartupAsDouble;
        }

        /// <summary>Seconds since the last save was written, for welcome-back earnings.</summary>
        public double SecondsAway()
        {
            if (Game.savedAtUnix <= 0) return 0;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return Math.Max(0, now - Game.savedAtUnix);
        }

        public void Tick(float unscaledDt, GameSession session)
        {
            SecondsSinceSave += unscaledDt;
            if (SecondsSinceSave >= AutosaveInterval && session != null && session.Ready) Capture(session);
        }

        /// <summary>Snapshots the running planet into the save and writes it.</summary>
        public void Capture(GameSession session)
        {
            if (session != null && session.Ready)
            {
                PlanetSave ps = session.Sim.ToSave();
                ps.camera = session.Camera.GetState();
                Game.Put(ps);
                Game.activePlanet = ps.planetId;
                Game.activeSandbox = ps.sandbox;
                if (!ps.sandbox) Game.bestLevel = Mathf.Max(Game.bestLevel, ps.level);
                if (Game.bestLevel >= 5) Game.sandboxUnlocked = true;
            }
            SaveNow();
        }

        public void SaveNow()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            Game.playSeconds += now - sessionStart; sessionStart = now;
            Game.savedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Game.version = SaveGame.CurrentVersion;
            if (Career != null) Game.career = Career.ToSave();
            LastWriteFailed = !SaveStore.Write(path, Game);
            SecondsSinceSave = 0f;
            Saved?.Invoke();
        }

        /// <summary>
        /// Copies a planet save that failed to load to its own file next to the save, so starting the planet
        /// afresh (which will autosave over it) never destroys the only copy.
        /// </summary>
        public void KeepBroken(PlanetSave broken)
        {
            if (broken == null) return;
            try
            {
                string file = path + "." + (broken.planetId ?? "planet") + (broken.sandbox ? ".sandbox" : "") + "." + DateTimeOffset.UtcNow.ToUnixTimeSeconds() + ".broken";
                File.WriteAllText(file, JsonUtility.ToJson(broken));
            }
            catch (Exception e) { Debug.LogWarning("Could not keep the broken planet save: " + e.Message); }
        }

        /// <summary>Deletes one planet's progress (used by "restart planet").</summary>
        public void Forget(string planetId, bool sandbox)
        {
            var list = new System.Collections.Generic.List<PlanetSave>();
            foreach (PlanetSave p in Game.planets) if (p != null && !(p.planetId == planetId && p.sandbox == sandbox)) list.Add(p);
            Game.planets = list.ToArray();
            SaveNow();
        }
    }
}
