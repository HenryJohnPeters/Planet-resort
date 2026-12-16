using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PlanetResort.Core
{
    [Serializable]
    public class ItemSave
    {
        public int uid; public string id; public float x, y, z, yaw, h; public int variant, theme, level = 1, price = 1;
        /// <summary>Colour scheme and theme ids (preferred over the indices, which content updates may shift).</summary>
        public string vid, tid;
    }
    [Serializable] public class PathSave { public int id, style; public float[] pts; }
    [Serializable] public class AdSave { public string id; public float left; }

    /// <summary>Today's and yesterday's books (see <see cref="Economy"/>), so the finance tab, the income
    /// objective and offline earnings carry on across a reload.</summary>
    [Serializable]
    public class BooksSave
    {
        public float[] incomeToday, expenseToday, incomeYesterday, expenseYesterday;
        public float takingsToday, takingsYesterday, runningToday, runningYesterday, secondsToday, secondsYesterday;
    }

    /// <summary>Everything needed to restore one planet.</summary>
    [Serializable]
    public class PlanetSave
    {
        public string planetId;
        public bool sandbox;
        public double money;
        public double time;
        public int level = 1, xp, objective;
        public float rating; public int ratingCount;
        public int lifetimeGuests; public double lifetimeIncome;
        public string package;
        public int staffPolicy = 1;
        public int guests;
        public ItemSave[] items;
        public PathSave[] paths;
        public int[] sculptV; public float[] sculptH;
        public int[] paintV; public int[] paintB;
        public int[] cleared;
        public Review[] reviews;
        public AdSave[] ads;
        public float[] camera; // dir xyz + distance
        public string[] seen;  // one-off radio/first-time flags
        public float netRate;
        // Added after release: older saves load without them (null or empty) and fall back gracefully.
        public int[] recentStars; // the reviews the rating averages, oldest first
        public BooksSave books;
        public string[] objectivesDone; // ids; 'objective' alone breaks when the list is reordered
        /// <summary>Planet stars earned (bit per goal), the season's awards tally and the board's challenge.</summary>
        public int stars;
        public AwardsSave awards;
        public ChallengeSave challenge;
    }

    /// <summary>What older saves need to be read correctly.</summary>
    public static class SaveMigration
    {
        /// <summary>
        /// The objective list as it stood when saves recorded only an index into it (before objectivesDone).
        /// Never edit: it translates those indices into the objectives the player had actually completed.
        /// </summary>
        public static readonly string[] ObjectiveOrderV1 =
        {
            "o_port", "o_stay", "o_food", "o_path", "o_deco", "o_guests20", "o_shop", "o_pool", "o_level3", "o_ride",
            "o_happy65", "o_served100", "o_rating35", "o_stay4", "o_income", "o_guests60", "o_deco30", "o_level5", "o_night", "o_path150",
            "o_money", "o_spa", "o_guests150", "o_rating42", "o_level8", "o_landmark", "o_income2", "o_served2000", "o_guests400", "o_level11",
            "o_future", "o_happy78", "o_deco120", "o_guests1000", "o_rating46", "o_level15", "o_guests2500", "o_level20"
        };

        /// <summary>Objectives a save has completed: its own list, or for older saves the first 'objective' of the old order.</summary>
        public static string[] ObjectivesDone(PlanetSave s)
        {
            if (s.objectivesDone != null && s.objectivesDone.Length > 0) return s.objectivesDone;
            int n = Math.Max(0, Math.Min(s.objective, ObjectiveOrderV1.Length));
            var done = new string[n];
            Array.Copy(ObjectiveOrderV1, done, n);
            return done;
        }
    }

    /// <summary>The whole save file: every planet plus account-wide progress.</summary>
    [Serializable]
    public class SaveGame
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public string activePlanet;
        public bool activeSandbox;
        public PlanetSave[] planets = new PlanetSave[0];
        public string[] unlockedPlanets = new string[0];
        public bool tutorialDone;
        public bool sandboxUnlocked;
        public int bestLevel = 1;
        public long savedAtUnix;
        public double playSeconds;
        // Purchases (restored from the store when available; cached here for offline play).
        public bool adsRemoved;
        public string[] ownedPacks = new string[0];
        /// <summary>The full game (see FirstClass). Its grand-opening gift is paid once, into a career resort.</summary>
        public bool firstClass, firstClassGiftPending, firstClassGiftPaid;
        // Interstitial pacing for the free game (see AdPacing), in seconds of play.
        public double lastAdPlaySeconds;
        public int interstitialsSeen;
        /// <summary>Account-wide career: Passport stamps, statistics, daily postcards, Colour Studio designs.</summary>
        public CareerSave career = new CareerSave();

        public PlanetSave Find(string planetId, bool sandbox)
        {
            foreach (PlanetSave p in planets) if (p != null && p.planetId == planetId && p.sandbox == sandbox) return p;
            return null;
        }

        public void Put(PlanetSave save)
        {
            for (int i = 0; i < planets.Length; i++)
                if (planets[i] != null && planets[i].planetId == save.planetId && planets[i].sandbox == save.sandbox) { planets[i] = save; return; }
            var list = new List<PlanetSave>(planets) { save };
            planets = list.ToArray();
        }

        public bool PlanetUnlocked(string id) => Array.IndexOf(unlockedPlanets, id) >= 0;

        public void UnlockPlanet(string id)
        {
            if (PlanetUnlocked(id)) return;
            var list = new List<string>(unlockedPlanets) { id };
            unlockedPlanets = list.ToArray();
        }

        public bool Owns(string pack) => Array.IndexOf(ownedPacks, pack) >= 0;

        public void Grant(string pack)
        {
            if (Owns(pack)) return;
            var list = new List<string>(ownedPacks) { pack };
            ownedPacks = list.ToArray();
        }
    }

    public enum LoadResult { None, Loaded, RecoveredFromBackup, Corrupt }

    /// <summary>
    /// Crash-safe persistence. Files carry a checksum; writes go to a temp file first and the previous two
    /// saves are kept as backups, so a kill mid-write or a corrupted file never costs more than a minute.
    /// </summary>
    public static class SaveStore
    {
        const string Magic = "PRSAVE1";

        public static string Encode(SaveGame save)
        {
            string json = JsonUtility.ToJson(save);
            return Magic + "|" + Crc32(json).ToString("x8") + "|" + json;
        }

        public static bool TryDecode(string text, out SaveGame save)
        {
            save = null;
            if (string.IsNullOrEmpty(text) || !text.StartsWith(Magic + "|", StringComparison.Ordinal)) return false;
            int a = Magic.Length + 1, b = text.IndexOf('|', a);
            if (b < 0) return false;
            string crc = text.Substring(a, b - a), json = text.Substring(b + 1);
            if (Crc32(json).ToString("x8") != crc) return false;
            try { save = JsonUtility.FromJson<SaveGame>(json); }
            catch (Exception) { save = null; }
            if (save == null) return false;
            if (save.planets == null) save.planets = new PlanetSave[0];
            if (save.unlockedPlanets == null) save.unlockedPlanets = new string[0];
            if (save.ownedPacks == null) save.ownedPacks = new string[0];
            if (save.career == null) save.career = new CareerSave();
            return true;
        }

        public static bool Write(string path, SaveGame save)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string tmp = path + ".tmp";
                string text = Encode(save);
                File.WriteAllText(tmp, text, Encoding.UTF8);
                // Verify what actually reached the disk before trusting it. Comparing it with what was written is
                // as strict as decoding it again and far cheaper: no second JSON parse on the main thread at
                // every autosave, which is a visible hitch on a phone once a resort is large.
                if (!string.Equals(File.ReadAllText(tmp, Encoding.UTF8), text, StringComparison.Ordinal)) { File.Delete(tmp); return false; }
                string b1 = path + ".bak1", b2 = path + ".bak2";
                if (File.Exists(path))
                {
                    if (File.Exists(b1)) { if (File.Exists(b2)) File.Delete(b2); File.Move(b1, b2); }
                    File.Move(path, b1);
                }
                File.Move(tmp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save failed: " + e.Message);
                return false;
            }
        }

        public static LoadResult Load(string path, out SaveGame save)
        {
            save = null;
            string[] candidates = { path, path + ".bak1", path + ".bak2", path + ".tmp" };
            bool anyFile = false;
            for (int i = 0; i < candidates.Length; i++)
            {
                try
                {
                    if (!File.Exists(candidates[i])) continue;
                    anyFile = true;
                    if (TryDecode(File.ReadAllText(candidates[i], Encoding.UTF8), out save))
                        return i == 0 ? LoadResult.Loaded : LoadResult.RecoveredFromBackup;
                }
                catch (Exception e) { Debug.LogWarning("Could not read " + candidates[i] + ": " + e.Message); }
            }
            return anyFile ? LoadResult.Corrupt : LoadResult.None;
        }

        /// <summary>Standard CRC-32 (IEEE), table driven: about eight times faster than bit by bit on a large save.</summary>
        public static uint Crc32(string s)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(s);
            uint[] table = CrcTable;
            uint crc = 0xFFFFFFFFu;
            for (int i = 0; i < bytes.Length; i++) crc = table[(crc ^ bytes[i]) & 0xFF] ^ (crc >> 8);
            return ~crc;
        }

        static uint[] crcTable;
        static uint[] CrcTable
        {
            get
            {
                if (crcTable != null) return crcTable;
                var t = new uint[256];
                for (uint n = 0; n < 256; n++)
                {
                    uint c = n;
                    for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? (c >> 1) ^ 0xEDB88320u : c >> 1;
                    t[n] = c;
                }
                return crcTable = t;
            }
        }
    }
}
