using System;
using System.IO;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>Loads the real content JSON from Resources/Data, both inside Unity and under plain .NET.</summary>
    public static class TestData
    {
        static GameData cached;

        public static string DataDir
        {
            get
            {
                string dir = AppDomain.CurrentDomain.BaseDirectory;
                for (int i = 0; i < 10 && dir != null; i++)
                {
                    string candidate = Path.Combine(dir, "Assets", "PlanetResort", "Resources", "Data");
                    if (Directory.Exists(candidate)) return candidate;
                    dir = Path.GetDirectoryName(dir);
                }
                string cwd = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "PlanetResort", "Resources", "Data");
                if (Directory.Exists(cwd)) return cwd;
                throw new DirectoryNotFoundException("Could not locate Assets/PlanetResort/Resources/Data");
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
