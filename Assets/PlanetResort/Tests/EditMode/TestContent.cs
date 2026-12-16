using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>
    /// A tiny fixed catalogue with known footprints, used where a test needs exact geometry (overlap, snapping,
    /// flattening) and must not move when the real art content is rebalanced. People, economy and events still
    /// come from the real files.
    /// </summary>
    public static class TestContent
    {
        const string Part = "\"parts\": [ { \"s\": \"box\", \"sc\": [1, 1, 1], \"c\": \"primary\" } ]";

        static readonly string Buildings = @"{ ""buildings"": [
            { ""id"": ""t_pad"", ""name"": ""Test Pad"", ""cat"": ""port"", ""shape"": ""circle"", ""w"": 4, ""cost"": 1500, ""upkeep"": 40, ""capacity"": 8, ""staff"": 1, " + Part + @" },
            { ""id"": ""t_hut"", ""name"": ""Test Hut"", ""cat"": ""stay"", ""w"": 2, ""d"": 2, ""cost"": 800, ""upkeep"": 20, ""capacity"": 6, ""price"": 20, ""need"": ""rest"", ""satisfy"": 100, ""activity"": ""sleep"", ""staff"": 1, " + Part + @" },
            { ""id"": ""t_cafe"", ""name"": ""Test Cafe"", ""cat"": ""food"", ""w"": 3, ""d"": 2, ""cost"": 600, ""upkeep"": 18, ""capacity"": 8, ""visit"": 12, ""price"": 10, ""need"": ""food"", ""satisfy"": 65, ""activity"": ""eat"", ""staff"": 1, " + Part + @" },
            { ""id"": ""t_pool"", ""name"": ""Test Pool"", ""cat"": ""pool"", ""shape"": ""circle"", ""w"": 3, ""cost"": 1000, ""upkeep"": 25, ""capacity"": 12, ""visit"": 15, ""price"": 8, ""need"": ""relax"", ""satisfy"": 55, ""activity"": ""swim"", ""show"": true, ""outdoor"": true, ""appeal"": 2, ""staff"": 1, " + Part + @" },
            { ""id"": ""t_shop"", ""name"": ""Test Shop"", ""cat"": ""shop"", ""w"": 1.6, ""d"": 1.4, ""cost"": 500, ""upkeep"": 12, ""capacity"": 5, ""visit"": 8, ""price"": 10, ""need"": ""shop"", ""satisfy"": 70, ""activity"": ""shop"", ""staff"": 1, " + Part + @" },
            { ""id"": ""t_ride"", ""name"": ""Test Ride"", ""cat"": ""ride"", ""shape"": ""circle"", ""w"": 3, ""cost"": 1400, ""upkeep"": 35, ""capacity"": 10, ""visit"": 14, ""price"": 12, ""need"": ""fun"", ""satisfy"": 60, ""activity"": ""ride"", ""outdoor"": true, ""staff"": 2, " + Part + @" },
            { ""id"": ""t_club"", ""name"": ""Test Club"", ""cat"": ""night"", ""w"": 3, ""d"": 3, ""unlock"": 3, ""cost"": 3000, ""upkeep"": 80, ""capacity"": 16, ""visit"": 18, ""price"": 14, ""need"": ""fun"", ""satisfy"": 70, ""activity"": ""dance"", ""night"": true, ""show"": true, ""staff"": 2, " + Part + @" },
            { ""id"": ""t_pier"", ""name"": ""Test Pier"", ""cat"": ""food"", ""w"": 2, ""d"": 2, ""water"": true, ""cost"": 2000, ""upkeep"": 50, ""capacity"": 8, ""visit"": 12, ""price"": 12, ""need"": ""food"", ""satisfy"": 70, ""activity"": ""eat"", ""staff"": 1, " + Part + @" },
            { ""id"": ""t_lamp"", ""name"": ""Test Lamp"", ""cat"": ""deco"", ""shape"": ""circle"", ""w"": 0.4, ""cost"": 30, ""appeal"": 1, " + Part + @" },
            { ""id"": ""t_flower"", ""name"": ""Test Flowers"", ""cat"": ""deco"", ""shape"": ""circle"", ""w"": 0.8, ""cost"": 25, ""appeal"": 1.5, " + Part + @" },
            { ""id"": ""t_tree"", ""name"": ""Test Tree"", ""cat"": ""nature"", ""shape"": ""circle"", ""w"": 0.6, ""cost"": 40, ""appeal"": 1.2, " + Part + @" },
            { ""id"": ""t_wild"", ""name"": ""Wild Thing"", ""cat"": ""nature"", ""shape"": ""circle"", ""w"": 0.5, ""wild"": true, ""tint"": false, " + Part + @" }
        ] }";

        const string Styles = @"{
            ""variants"": [ { ""id"": ""a"", ""name"": ""A"", ""primary"": ""#FFFFFF"", ""secondary"": ""#00AAAA"", ""roof"": ""#FF7755"", ""accent"": ""#FFCC44"" },
                            { ""id"": ""b"", ""name"": ""B"", ""primary"": ""#EEEEFF"", ""secondary"": ""#FF9966"", ""roof"": ""#22CCBB"", ""accent"": ""#FFEE66"" } ],
            ""themes"": [ { ""id"": ""classic"", ""name"": ""Classic"", ""unlock"": 1 }, { ""id"": ""tiki"", ""name"": ""Tiki"", ""unlock"": 1, ""wood"": ""#885533"" } ],
            ""paths"": [ { ""id"": ""sand"", ""name"": ""Sand"", ""color"": ""#EBD9A8"", ""edge"": ""#D9C48C"", ""width"": 0.8, ""unlock"": 1, ""cost"": 4 },
                         { ""id"": ""wide"", ""name"": ""Wide"", ""color"": ""#CCCCCC"", ""edge"": ""#AAAAAA"", ""width"": 1.4, ""unlock"": 1, ""cost"": 9 } ]
        }";

        const string Planets = @"{ ""planets"": [ {
            ""id"": ""testia"", ""name"": ""Testia"", ""desc"": ""A planet for testing."", ""unlock"": 1, ""seed"": 7, ""radius"": 40, ""sea"": 0.04, ""continentFreq"": 1.15,
            ""mountain"": 3.0, ""roughness"": 1, ""snowLat"": 0.86, ""dryness"": 0.28, ""startMoney"": 12000, ""rainChance"": 0.25,
            ""vegetation"": [ { ""biome"": ""beach"", ""items"": [""t_wild""], ""density"": 0.1 }, { ""biome"": ""meadow"", ""items"": [""t_wild""], ""density"": 0.2 },
                              { ""biome"": ""forest"", ""items"": [""t_wild""], ""density"": 0.4 }, { ""biome"": ""dry"", ""items"": [""t_wild""], ""density"": 0.1 } ]
        } ] }";

        const string Ships = @"{ ""ships"": [ { ""id"": ""pod"", ""name"": ""Test Pod"", ""desc"": ""Seats eight."", ""unlock"": 1, ""seats"": 8, ""parts"": [ { ""s"": ""sphere"", ""c"": ""white"" } ] } ] }";

        static GameData cached;

        public static GameData Data => cached ?? (cached = Fresh());

        public static GameData Fresh() => GameData.Load(name =>
        {
            switch (name)
            {
                case "buildings": return Buildings;
                case "decorations": case "nature": return null;
                case GameData.StylesFile: return Styles;
                case GameData.PlanetsFile: return Planets;
                case GameData.ShipsFile: return Ships;
                default: return TestData.Read(name);
            }
        });

        public static TestResort Resort(int level = 1, int agentCapacity = 1024) => new TestResort(level, agentCapacity, Data);

        /// <summary>
        /// Grades a disc of ground to one height (blending out over three units), so geometry tests get a known
        /// flat site whatever the coastline is doing. Returns the centre for convenience.
        /// </summary>
        public static Vector3 Level(World w, Vector3 centre, float radius, float height)
        {
            PlanetTerrain t = w.Terrain;
            var near = new List<int>();
            const float blend = 3f;
            t.Grid.Within(centre, (radius + blend) / t.Radius, near);
            foreach (int v in near)
            {
                float d = SphereMath.Angle(t.Grid.Verts[v], centre) * t.Radius;
                float k = d <= radius ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (d - radius) / blend);
                t.Height[v] = Mathf.Lerp(t.Height[v], height, k);
            }
            t.Refresh(near);
            w.Nav.SyncTerrain();
            return centre;
        }

        /// <summary>
        /// A flat building site 14 units in radius on the equator, below the planet's start location. The geometry
        /// tests compare footprints placed with the same yaw; local north only points the same way at two nearby
        /// spots on the equator (elsewhere meridians converge), so the site is kept there.
        /// </summary>
        public static Vector3 Site(World w)
        {
            Vector3 start = w.Terrain.FindStartSite();
            var onEquator = new Vector3(start.x, 0f, start.z);
            return Level(w, onEquator.sqrMagnitude > 1e-6f ? onEquator.normalized : Vector3.right, 14f, 0.5f);
        }

        /// <summary>A direction over open sea of the wanted depth near 'around' (negative heights), or the zero vector.</summary>
        public static Vector3 FindWater(World w, Vector3 around, float minDepth, float maxDepth, float searchUnits = 60f)
        {
            PlanetTerrain t = w.Terrain;
            var near = new List<int>(); var ring = new List<int>();
            t.Grid.Within(around, searchUnits / t.Radius, near);
            Vector3 best = Vector3.zero; float bestDot = -2f;
            foreach (int v in near)
            {
                float h = t.Height[v];
                if (h > -minDepth || h < -maxDepth) continue;
                // Uniform depth all round, so a footprint placed here sees the same kind of water at every corner.
                t.Grid.Within(t.Grid.Verts[v], 3f / t.Radius, ring);
                bool uniform = true;
                foreach (int n in ring) if (t.Height[n] > -minDepth || t.Height[n] < -maxDepth) { uniform = false; break; }
                if (!uniform) continue;
                float d = Vector3.Dot(t.Grid.Verts[v], around);
                if (d > bestDot) { bestDot = d; best = t.Grid.Verts[v]; }
            }
            return best;
        }
    }
}
