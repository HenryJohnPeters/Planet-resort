using System;
using System.IO;
using System.Runtime.CompilerServices;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>Loads the real content JSON from Resources/Data, both inside Unity and under plain .NET.</summary>
    public static class TestData
    {
        static GameData cached;
        static string dataDir;

        /// <summary>Set PLANETRESORT_DATA to run the suite against another content folder (e.g. a frozen snapshot).</summary>
        public const string OverrideVariable = "PLANETRESORT_DATA";

        public static string DataDir
        {
            get
            {
                if (dataDir != null) return dataDir;
                string over = Environment.GetEnvironmentVariable(OverrideVariable);
                if (!string.IsNullOrEmpty(over) && Directory.Exists(over)) return dataDir = over;
                // Build output may live anywhere (CI artefact folders), so also walk up from this source file.
                string[] roots = { AppDomain.CurrentDomain.BaseDirectory, Directory.GetCurrentDirectory(), SourceDir() };
                foreach (string root in roots)
                {
                    string dir = root;
                    for (int i = 0; i < 12 && !string.IsNullOrEmpty(dir); i++)
                    {
                        string candidate = Path.Combine(dir, "Assets", "PlanetResort", "Resources", "Data");
                        if (Directory.Exists(candidate)) return dataDir = candidate;
                        dir = Path.GetDirectoryName(dir);
                    }
                }
                throw new DirectoryNotFoundException("Could not locate Assets/PlanetResort/Resources/Data");
            }
        }

        static string SourceDir([CallerFilePath] string file = "")
        {
            try { return string.IsNullOrEmpty(file) ? null : Path.GetDirectoryName(Path.GetFullPath(file)); }
            catch (Exception) { return null; }
        }

        /// <summary>Assets/PlanetResort/Resources, for tests that need non-JSON resources (icon font tables).</summary>
        public static string ResourcesDir => Path.GetDirectoryName(DataDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

        /// <summary>Repository root (the folder holding Assets/), or null when running against an override folder.</summary>
        public static string RepoRoot
        {
            get
            {
                string dir = SourceDir();
                for (int i = 0; i < 12 && !string.IsNullOrEmpty(dir); i++)
                {
                    if (Directory.Exists(Path.Combine(dir, "Assets", "PlanetResort", "Core"))) return dir;
                    dir = Path.GetDirectoryName(dir);
                }
                dir = Directory.GetCurrentDirectory();
                return Directory.Exists(Path.Combine(dir, "Assets", "PlanetResort", "Core")) ? dir : null;
            }
        }

        public static string Read(string name)
        {
            string path = Path.Combine(DataDir, name + ".json");
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        /// <summary>Shared, read-only content. Tests that mutate defs should call Fresh().</summary>
        public static GameData Data => cached ?? (cached = GameData.Load(Read));

        public static GameData Fresh() => GameData.Load(Read);
    }
}
