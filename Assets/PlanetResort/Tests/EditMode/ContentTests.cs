using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>Validates the JSON content itself: the things a typo in a data file would otherwise break at runtime.</summary>
    public class ContentTests
    {
        public static readonly string[] Categories = { "port", "stay", "food", "pool", "spa", "shop", "night", "ride", "future", "landmark", "deco", "nature" };
        /// <summary>Categories a species may love or hate.</summary>
        static readonly string[] TasteCategories = { "stay", "food", "pool", "spa", "shop", "night", "ride", "future", "landmark" };
        static readonly string[] Shapes = { "box", "cyl", "cone", "sphere", "dome", "torus", "roof", "disc", "pyramid" };
        static readonly string[] Anims = { "spin", "bob", "pulse", "sway", "swing" };
        static readonly string[] Bodies = { "human", "blob", "tall", "floaty", "bot", "alien", "slug" };
        static readonly string[] Activities = { "eat", "swim", "dance", "sleep", "ride", "shop", "relax", "watch" };
        static readonly string[] ObjectiveKinds = { "build", "buildCat", "guests", "money", "rating", "happiness", "paths", "deco", "level", "income", "served" };
        static readonly string[] EventKinds = { "choice", "celebrity", "wedding", "escape", "meteor", "weather", "inspector" };

        /// <summary>Thought ids the simulation looks up by name. All must sit in the first 32 slots (reviews use a 32-bit mask).</summary>
        public static readonly string[] RequiredThoughts =
        {
            "arrive", "no_food", "no_fun", "no_bed", "no_relax", "no_shop", "queue", "pricey", "bargain", "broke", "great_food", "great_fun",
            "slept_well", "great_relax", "great_shop", "scenery", "rain", "crowded", "dirty", "friend", "love", "rival", "celebrity", "swim",
            "long_walk", "night_fun", "district", "leaving_happy", "leaving_sad", "cold", "heat", "storm"
        };
        static readonly string[] PositiveThoughts = { "arrive", "bargain", "great_food", "great_fun", "slept_well", "great_relax", "great_shop", "scenery", "friend", "love", "celebrity", "swim", "night_fun", "district", "leaving_happy" };

        /// <summary>Radio keys the code emits without arguments, with one ({0}) and with two ({0}, {1}).</summary>
        static readonly string[] RadioNoArgs =
        {
            "idle", "idle.empty", "idle.rain", "idle.unhappy", "idle.night", "idle.swim", "idle.happy", "build.path", "deco.lots", "weather.rain", "weather.clear",
            "dusk", "dawn", "missing.food", "missing.fun", "missing.rest", "missing.relax", "missing.shop", "queue.long", "money.low",
            "awards.win", "awards.none",
            // Weather (see Weather.RadioKey and Weather.IdleKey) and climate moods (idle.<mood>).
            "weather.snow", "weather.dust", "weather.storm", "weather.clear.snow", "weather.clear.dust",
            "idle.snow", "idle.dust", "idle.storm", "idle.heat", "idle.cold"
        };
        static readonly string[] RadioOneArg = { "guests.milestone", "objective.done", "ad.start", "package.change", "star.earned", "challenge.accept", "challenge.done" };
        static readonly string[] RadioTwoArgs = { "ship.arrive", "ship.pickup", "level.up", "bond.love", "bond.rival", "review.good", "review.bad" };
        static readonly string[] GlobalTokens = { "planet", "guests", "money", "rating", "level", "happy", "time" };

        static GameData D => TestData.Data;

        static HashSet<string> icons;
        static HashSet<string> Icons
        {
            get
            {
                if (icons != null) return icons;
                const string rel = "MaterialIconsRound.codepoints.txt";
                var candidates = new List<string> { Path.Combine(TestData.ResourcesDir, "Fonts", rel) };
                if (TestData.RepoRoot != null) candidates.Add(Path.Combine(TestData.RepoRoot, "Assets", "PlanetResort", "Resources", "Fonts", rel));
                foreach (string path in candidates)
                {
                    if (!File.Exists(path)) continue;
                    icons = new HashSet<string>();
                    foreach (string line in File.ReadAllLines(path))
                    {
                        string name = line.Trim().Split(' ', '\t')[0];
                        if (name.Length > 0) icons.Add(name);
                    }
                    return icons;
                }
                Assert.Fail("icon codepoints table not found");
                return null;
            }
        }

        public static bool IsIcon(string name) => !string.IsNullOrEmpty(name) && Icons.Contains(name);

        static void AssertUnique<T>(IEnumerable<T> items, Func<T, string> id, string what)
        {
            var seen = new HashSet<string>();
            foreach (T item in items)
            {
                string key = id(item);
                Assert.IsFalse(string.IsNullOrEmpty(key), what + " with an empty id");
                Assert.IsTrue(seen.Add(key), "duplicate " + what + " id '" + key + "'");
            }
        }

        static float MaxWealth<T>(T[] items, Func<T, float> wealth)
        {
            float max = 0f;
            foreach (T item in items) max = Mathf.Max(max, wealth(item));
            return max;
        }

        static bool IsHex(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length != 7 || s[0] != '#') return false;
            for (int i = 1; i < 7; i++) if (!Uri.IsHexDigit(s[i])) return false;
            return true;
        }

        static void AssertHex(string value, string what, bool optional = false)
        {
            if (optional && string.IsNullOrEmpty(value)) return;
            Assert.IsTrue(IsHex(value), what + " is not a #RRGGBB colour: '" + value + "'");
        }

        /// <summary>Beyond plain ASCII, only accented letters and typographic punctuation the UI font is known to carry.</summary>
        const string ExtraGlyphs = "\u00E9\u00E8\u00EA\u00E0\u00E2\u00E7\u00F1\u00F6\u00FC\u00EF\u00C9\u2019\u2018\u201C\u201D\u2013\u2014\u2026\u00A3\u00D7\u00B0\u00BD";

        static void AssertPrintable(string text, string what, int maxLength = 0)
        {
            Assert.IsFalse(string.IsNullOrEmpty(text) || text.Trim().Length == 0, what + " is empty");
            Assert.AreEqual(text.Trim(), text, what + " has stray whitespace");
            foreach (char c in text)
                Assert.IsTrue((c >= 32 && c < 127) || ExtraGlyphs.IndexOf(c) >= 0, what + " contains '" + c + "' (U+" + ((int)c).ToString("X4") + "), which the UI font may not have: " + text);
            if (maxLength > 0) Assert.LessOrEqual(text.Length, maxLength, what + " is too long: " + text);
        }

        static IEnumerable<string> Tokens(string text)
        {
            foreach (Match m in Regex.Matches(text, @"\{([^}]*)\}")) yield return m.Groups[1].Value;
        }

        static void AssertBalancedBraces(string text, string what)
        {
            Assert.AreEqual(Regex.Replace(text, @"\{[^{}]*\}", "").IndexOfAny(new[] { '{', '}' }), -1, what + " has an unmatched brace: " + text);
        }

        // ------------------------------------------------------------------ loading

        [Test]
        public void EveryDocumentParsesAndIsNotEmpty()
        {
            var names = new List<string>(GameData.BuildingFiles) { GameData.StylesFile, GameData.PlanetsFile, GameData.PeopleFile, GameData.EconomyFile, GameData.EventsFile, GameData.ShipsFile };
            foreach (string name in names)
            {
                string json = TestData.Read(name);
                Assert.IsFalse(string.IsNullOrEmpty(json), name + ".json is missing or empty");
                string only = name;
                Assert.DoesNotThrow(() => GameData.Load(n => n == only ? json : null), name + ".json does not parse");
            }
            GameData d = TestData.Fresh();
            Assert.Greater(d.Buildings.Length, 0, "buildings"); Assert.Greater(d.Variants.Length, 0, "variants"); Assert.Greater(d.Themes.Length, 0, "themes");
            Assert.Greater(d.Paths.Length, 0, "path styles"); Assert.Greater(d.Planets.Length, 0, "planets"); Assert.Greater(d.Species.Length, 0, "species");
            Assert.Greater(d.Traits.Length, 0, "traits"); Assert.Greater(d.Thoughts.Length, 0, "thoughts"); Assert.Greater(d.Reviews.Length, 0, "reviews");
            Assert.Greater(d.Packages.Length, 0, "packages"); Assert.Greater(d.Ads.Length, 0, "ads"); Assert.Greater(d.Ships.Length, 0, "ships");
            Assert.Greater(d.Levels.Length, 0, "levels"); Assert.Greater(d.Objectives.Length, 0, "objectives"); Assert.Greater(d.Events.Length, 0, "events");
            Assert.Greater(d.Radio.Length, 0, "radio");
            Assert.LessOrEqual(d.Species.Length, 255, "species index is stored in a byte");
            Assert.LessOrEqual(d.Traits.Length, 255, "trait index is stored in a byte");
            Assert.LessOrEqual(d.Buildings.Length, short.MaxValue, "vegetation stores item indices as shorts");
        }

        [Test]
        public void IdsAreUnique()
        {
            AssertUnique(D.Buildings, b => b.id, "building");
            AssertUnique(D.Variants, v => v.id, "variant");
            AssertUnique(D.Themes, t => t.id, "theme");
            AssertUnique(D.Paths, p => p.id, "path style");
            AssertUnique(D.Planets, p => p.id, "planet");
            AssertUnique(D.Species, s => s.id, "species");
            AssertUnique(D.Traits, t => t.id, "trait");
            AssertUnique(D.Thoughts, t => t.id, "thought");
            AssertUnique(D.Packages, p => p.id, "package");
            AssertUnique(D.Ads, a => a.id, "ad");
            AssertUnique(D.Ships, s => s.id, "ship");
            AssertUnique(D.Events, e => e.id, "event");
            AssertUnique(D.Objectives, o => o.id, "objective");
            AssertUnique(D.Radio, r => r.on, "radio key");
            foreach (BuildingDef b in D.Buildings) Assert.AreSame(b, D.Building(b.id));
            Assert.IsNull(D.Building("no_such_building")); Assert.IsNull(D.Building(null));
        }

        // ------------------------------------------------------------------ buildings, styles, planets, ships

        static void CheckParts(PartDef[] parts, string owner)
        {
            Assert.IsNotNull(parts, owner + " has no parts");
            foreach (PartDef p in parts)
            {
                Assert.IsNotNull(p, owner + " has a null part");
                Assert.Contains(p.s, Shapes, owner + ": unknown shape '" + p.s + "'");
                Assert.IsTrue(ModelBuilder.IsKnownColor(p.c), owner + ": unknown colour slot '" + p.c + "'");
                Assert.IsTrue(string.IsNullOrEmpty(p.anim) || Array.IndexOf(Anims, p.anim) >= 0, owner + ": unknown animation '" + p.anim + "'");
                Assert.IsTrue(p.p == null || p.p.Length == 3, owner + ": part position needs 3 numbers");
                Assert.IsTrue(p.r == null || p.r.Length == 3, owner + ": part rotation needs 3 numbers");
                Assert.IsTrue(p.ax == null || p.ax.Length == 3, owner + ": part axis needs 3 numbers");
                Assert.IsTrue(p.pv == null || p.pv.Length == 3, owner + ": part pivot needs 3 numbers");
                if (p.sc != null)
                {
                    Assert.AreEqual(3, p.sc.Length, owner + ": part size needs 3 numbers");
                    foreach (float s in p.sc) Assert.Greater(s, 0f, owner + ": part with a zero or negative size (flips its winding)");
                }
                Assert.IsTrue(p.e >= 0f && p.e <= 1f, owner + ": glow out of range");
                Assert.IsTrue(p.taper >= 0f && p.taper <= 1f, owner + ": taper out of range");
                Assert.IsTrue(p.sway >= 0f && p.sway <= 1f, owner + ": sway out of range");
                Assert.IsTrue(p.lvl >= 0 && p.lvl <= Placed.MaxLevel, owner + ": part needs upgrade level " + p.lvl + " which does not exist");
                Assert.IsTrue(p.n >= 0 && p.n <= 64, owner + ": segment count");
            }
        }

        [Test]
        public void BuildingsAreWellFormed()
        {
            int top = D.MaxAuthoredLevel;
            foreach (BuildingDef b in D.Buildings)
            {
                string w = "building '" + b.id + "'";
                Assert.IsTrue(Regex.IsMatch(b.id, "^[a-z][a-z0-9_]*$"), w + ": ids are lower_snake_case");
                Assert.Contains(b.cat, Categories, w + ": unknown category '" + b.cat + "'");
                Assert.IsTrue(b.shape == "rect" || b.shape == "circle", w + ": unknown shape '" + b.shape + "'");
                Assert.IsTrue(b.w > 0.2f && b.w <= 12f && b.d > 0.2f && b.d <= 12f, w + ": implausible footprint " + b.w + " x " + b.d);
                Assert.IsTrue(b.unlock >= 1 && b.unlock <= top, w + ": unlock level " + b.unlock + " is outside 1.." + top);
                Assert.Greater(b.parts.Length, 0, w + " has no model parts");
                CheckParts(b.parts, w);
                Assert.GreaterOrEqual(b.cost, 0, w); Assert.GreaterOrEqual(b.upkeep, 0, w); Assert.GreaterOrEqual(b.staff, 0, w);
                Assert.GreaterOrEqual(b.price, 0, w); Assert.GreaterOrEqual(b.capacity, 0, w);
                Assert.IsTrue(string.IsNullOrEmpty(b.need) || b.needIndex >= 0, w + ": unknown need '" + b.need + "'");
                Assert.IsTrue(string.IsNullOrEmpty(b.activity) || Array.IndexOf(Activities, b.activity) >= 0, w + ": unknown activity '" + b.activity + "'");

                if (b.wild)
                {
                    Assert.IsTrue(b.IsDeco, w + ": wild scatter items must be deco/nature so they never block paths");
                    continue;
                }
                AssertPrintable(b.name, w + " name", 36);
                AssertPrintable(b.desc, w + " desc", 160);
                Assert.IsTrue(IsIcon(b.icon), w + ": icon '" + b.icon + "' is not in the icon font");
                Assert.Greater(b.cost, 0, w + " is free");

                if (b.IsDeco)
                {
                    Assert.AreEqual(0, b.capacity, w + ": decorations do not take guests");
                    Assert.AreEqual(0, b.staff, w + ": decorations do not need staff");
                    Assert.IsTrue(string.IsNullOrEmpty(b.need), w + ": decorations do not serve a need");
                    continue;
                }
                Assert.Greater(b.capacity, 0, w + " has no capacity");
                Assert.Greater(b.upkeep, 0, w + " has no running cost");
                if (b.IsPort) { Assert.IsTrue(string.IsNullOrEmpty(b.need), w + ": ports serve no need"); continue; }
                Assert.GreaterOrEqual(b.needIndex, 0, w + " serves no need, so no guest would ever visit it");
                Assert.Greater(b.price, 0, w + " is free to use");
                Assert.IsTrue(b.satisfy > 0f && b.satisfy <= 100f, w + ": satisfy " + b.satisfy);
                Assert.AreEqual(b.IsStay, b.needIndex == Need.Rest, w + ": only accommodation restores rest, and accommodation restores nothing else");
                if (!b.IsStay) Assert.IsTrue(b.visit >= 3f && b.visit <= 120f, w + ": visit time " + b.visit);
                // Even at premium pricing and full upgrade, the richest possible guest must be able to pay...
                float richest = TouristSim.CashMax * MaxWealth(D.Packages, p => p.wealth) * MaxWealth(D.Species, s => s.wealth);
                Assert.Less(b.price * Placed.PriceMultiplier(2) * 1.4f, richest, w + ": nobody could ever afford this");
                // ...and what the first levels offer must suit the poorest guest of the starting package.
                if (b.unlock <= 2) Assert.LessOrEqual(b.price, TouristSim.CashMin * D.Packages[0].wealth * 0.8f * 0.5f, w + ": too dear for a starter building");
                if (b.district > 0f) Assert.IsNotNull(D.Find(D.Themes, t => t.id == b.districtTheme), w + ": district theme '" + b.districtTheme + "' does not exist");
                CheckStandingArea(b, w);
            }
        }

        /// <summary>Visible guests must always end up on the building, never outside its footprint.</summary>
        static void CheckStandingArea(BuildingDef b, string w)
        {
            if (b.stand != null) Assert.IsTrue(b.stand.Length == 2 || b.stand.Length == 4, w + ": stand is [rIn, rOut] or [cx, cz, hw, hd]");
            if (b.stand != null && b.stand.Length == 2) Assert.IsTrue(b.stand[0] >= 0f && b.stand[1] > b.stand[0], w + ": stand ring radii");
            if (b.stand != null && b.stand.Length == 4) Assert.IsTrue(b.stand[2] > 0f && b.stand[3] > 0f, w + ": stand half-sizes");
            if (b.look != null) Assert.AreEqual(2, b.look.Length, w + ": look is [x, z]");
            if (!b.show) return;
            var rng = new Rng((uint)b.index + 1u);
            for (int k = 0; k < 400; k++)
            {
                Vector2 p = b.StandSpot(ref rng);
                bool inside = b.IsCircle ? p.magnitude <= b.HalfW - 0.1f : Mathf.Abs(p.x) <= b.HalfW - 0.1f && Mathf.Abs(p.y) <= b.HalfD - 0.1f;
                Assert.IsTrue(inside, w + ": guest spot " + p + " is outside the footprint");
            }
        }

        [Test]
        public void EveryPlanetSellsLocalSpecialitiesOfItsOwn()
        {
            var counts = new Dictionary<string, int[]>();
            foreach (BuildingDef b in D.Buildings)
            {
                if (!b.IsLocal) continue;
                string w = "local speciality '" + b.id + "'";
                PlanetDef home = D.Find(D.Planets, p => p.id == b.planet);
                Assert.IsNotNull(home, w + ": planet '" + b.planet + "' does not exist");
                Assert.IsFalse(b.wild, w + ": wild scatter is never sold, so it cannot be local");
                Assert.IsTrue(b.id.StartsWith(b.planet + "_"), w + ": local ids start with their planet's id");
                // Never during the tutorial, and never before anyone could have reached the planet.
                Assert.GreaterOrEqual(b.unlock, Mathf.Max(3, home.unlock), w + " unlocks too early");
                if (!counts.TryGetValue(b.planet, out int[] c)) counts[b.planet] = c = new int[2];
                c[b.IsDeco ? 1 : 0]++;
            }
            foreach (PlanetDef p in D.Planets)
            {
                Assert.IsTrue(counts.TryGetValue(p.id, out int[] c), "planet '" + p.id + "' sells nothing of its own");
                Assert.GreaterOrEqual(c[0], 3, "planet '" + p.id + "' needs at least three local facilities");
                Assert.GreaterOrEqual(c[1], 3, "planet '" + p.id + "' needs at least three local decorations or plants");
            }
            // One name, one thing: the catalogue is shared across planets, so a repeated name would read as a duplicate.
            var names = new HashSet<string>();
            foreach (BuildingDef b in D.Buildings) if (!b.wild) Assert.IsTrue(names.Add(b.name), "two buildings are called '" + b.name + "'");
        }

        [Test]
        public void EveryNeedCanBeMetEarly()
        {
            for (int k = 0; k < Need.Count; k++)
            {
                BuildingDef found = null;
                foreach (BuildingDef b in D.Buildings)
                    if (!b.wild && !b.IsDeco && !b.IsLocal && b.needIndex == k && b.capacity > 0 && b.unlock <= 2 && !b.water) { found = b; break; }
                Assert.IsNotNull(found, "no land building serves '" + Need.Names[k] + "' at level 2 or below");
            }
            Assert.IsNotNull(TestResort.AnyBuilding(D, b => b.IsPort && b.unlock == 1), "a landing pad must be available from the start");
            Assert.IsNotNull(TestResort.AnyBuilding(D, b => b.IsStay && b.unlock == 1 && !b.water), "accommodation must be available from the start");
            Assert.IsNotNull(TestResort.AnyBuilding(D, b => b.cat == "food" && b.unlock == 1), "food must be available from the start");
            Assert.IsNotNull(TestResort.AnyBuilding(D, b => b.IsDeco && b.unlock == 1), "decorations must be available from the start");

            // The starting cash buys the tutorial resort with change to spare.
            foreach (PlanetDef planet in D.Planets)
            {
                int cost = 0;
                foreach (string cat in new[] { "port", "stay", "food" })
                {
                    int cheapest = int.MaxValue;
                    foreach (BuildingDef b in D.Buildings) if (D.Sells(planet, b) && b.cat == cat && b.unlock == 1) cheapest = Mathf.Min(cheapest, b.cost);
                    cost += cheapest;
                }
                if (planet.unlock <= 1) Assert.Greater(planet.startMoney, cost * 2, "planet '" + planet.id + "' start money does not cover a basic resort");
            }
            // A pad every ship can use, and a first ship that fits the first pad.
            BuildingDef pad = TestResort.AnyBuilding(D, b => b.IsPort && b.unlock == 1);
            ShipDef firstShip = D.Find(D.Ships, s => s.unlock <= 1);
            Assert.IsNotNull(firstShip, "a ship must be available from the start");
            Assert.LessOrEqual(firstShip.seats, pad.capacity, "the starting ship does not fit the starting pad");
        }

        [Test]
        public void StylesAreWellFormed()
        {
            foreach (VariantDef v in D.Variants)
            {
                AssertPrintable(v.name, "variant '" + v.id + "' name", 28);
                AssertHex(v.primary, "variant " + v.id + " primary"); AssertHex(v.secondary, "variant " + v.id + " secondary");
                AssertHex(v.roof, "variant " + v.id + " roof"); AssertHex(v.accent, "variant " + v.id + " accent");
            }
            Assert.IsTrue(string.IsNullOrEmpty(D.Variants[0].pack), "the default colour scheme must be free");
            foreach (ThemeDef t in D.Themes)
            {
                string w = "theme '" + t.id + "'";
                AssertPrintable(t.name, w + " name", 28);
                Assert.IsTrue(t.unlock >= 1 && t.unlock <= D.MaxAuthoredLevel, w + " unlock");
                AssertHex(t.trim, w + " trim", true); AssertHex(t.wood, w + " wood", true); AssertHex(t.stone, w + " stone", true);
                AssertHex(t.metal, w + " metal", true); AssertHex(t.glass, w + " glass", true); AssertHex(t.light, w + " light", true);
                if (t.ornaments != null) CheckParts(t.ornaments, w);
            }
            Assert.AreEqual(1, D.Themes[0].unlock, "the default theme must be available from the start");
            Assert.IsTrue(string.IsNullOrEmpty(D.Themes[0].pack), "the default theme must be free");
            foreach (PathStyleDef p in D.Paths)
            {
                string w = "path style '" + p.id + "'";
                AssertPrintable(p.name, w + " name", 28);
                AssertHex(p.color, w + " colour"); AssertHex(p.edge, w + " edge");
                Assert.IsTrue(p.width >= 0.4f && p.width <= 2.5f, w + " width " + p.width);
                Assert.IsTrue(p.unlock >= 1 && p.unlock <= D.MaxAuthoredLevel, w + " unlock");
                Assert.GreaterOrEqual(p.cost, 0, w + " cost");
                Assert.Greater(p.speed, 0f, w + " speed");
            }
            Assert.AreEqual(1, D.Paths[0].unlock, "the default path must be available from the start");
        }

        [Test]
        public void PlanetsAndVegetationAreWellFormed()
        {
            foreach (PlanetDef p in D.Planets)
            {
                string w = "planet '" + p.id + "'";
                AssertPrintable(p.name, w + " name", 28); AssertPrintable(p.desc, w + " desc", 200);
                Assert.IsTrue(p.unlock >= 1 && p.unlock <= D.MaxAuthoredLevel, w + " unlock");
                Assert.IsTrue(p.radius >= 20f && p.radius <= 80f, w + " radius " + p.radius);
                Assert.Greater(p.startMoney, 0, w + " start money");
                Assert.IsTrue(p.rainChance >= 0f && p.rainChance <= 1f, w + " rain chance");
                foreach (string c in new[] { p.deep, p.shallow, p.beach, p.meadow, p.forest, p.dry, p.rock, p.snow, p.exotic, p.water, p.waterDeep, p.foam, p.atmosphere, p.skyDay, p.skyNight, p.sun, p.cloud })
                    AssertHex(c, w + " palette", true);
                Assert.IsNotNull(p.vegetation, w + " has no vegetation rules");
                foreach (VegRule rule in p.vegetation)
                {
                    Assert.GreaterOrEqual(Biome.Index(rule.biome), 0, w + ": unknown biome '" + rule.biome + "'");
                    Assert.IsTrue(rule.density > 0f && rule.density <= 1f, w + ": density " + rule.density);
                    Assert.IsTrue(rule.items != null && rule.items.Length > 0, w + ": vegetation rule without items");
                    foreach (string id in rule.items)
                    {
                        BuildingDef item = D.Building(id);
                        Assert.IsNotNull(item, w + ": vegetation item '" + id + "' does not exist");
                        Assert.IsTrue(item.wild, w + ": vegetation item '" + id + "' is not marked wild (it would also appear in the build menu)");
                    }
                }
                if (p.wildlife != null) foreach (string id in p.wildlife) Assert.IsFalse(string.IsNullOrEmpty(id), w + ": blank wildlife entry");

                // The planet must actually be playable: land, sea, a start site on dry flat ground, and some greenery.
                var t = new PlanetTerrain(p);
                int land = 0, sea = 0;
                for (int v = 0; v < t.Height.Length; v++) { if (t.Height[v] > 0.05f) land++; else if (t.Height[v] < -0.05f) sea++; }
                Assert.Greater(land, t.Height.Length / 10, w + " is almost all ocean");
                Assert.Greater(sea, t.Height.Length / 10, w + " has almost no ocean");
                Vector3 site = t.FindStartSite();
                float h = t.SampleHeight(site);
                Assert.IsTrue(h > 0.1f && h < 1.2f, w + ": start site height " + h);
                var veg = new Vegetation(t, D);
                int plants = 0;
                for (int v = 0; v < veg.Item.Length; v++) if (veg.Visible(v)) plants++;
                Assert.Greater(plants, 200, w + " is bare");
                Assert.Less(plants, land * 0.6f, w + " is so overgrown there is nowhere to build");
            }
            Assert.AreEqual(1, D.Planets[0].unlock, "the first planet must be available from the start");
        }

        [Test]
        public void ClimatesAreWellFormedAndEveryPlanetHasOne()
        {
            Assert.IsNotEmpty(D.Climates, "planets.json has no climates");
            var ids = new HashSet<string>();
            var buildingIds = new HashSet<string>();
            foreach (BuildingDef b in D.Buildings) if (!b.wild) buildingIds.Add(b.id);
            foreach (ClimateDef c in D.Climates)
            {
                string w = "climate '" + c.id + "'";
                Assert.IsTrue(ids.Add(c.id), w + " is listed twice");
                AssertPrintable(c.name, w + " name", 16); AssertPrintable(c.desc, w + " desc", 52);
                Assert.IsTrue(IsIcon(c.icon), w + ": icon '" + c.icon + "' is not in the icon font");
                Assert.Contains(c.precip, new[] { "rain", "snow", "dust" }, w + " precip");
                Assert.IsTrue(c.temp >= -40f && c.temp <= 60f, w + " temp " + c.temp);
                Assert.IsTrue(c.swing >= 0f && c.swing <= 20f, w + " swing " + c.swing);
                Assert.IsTrue(c.thunder >= 0f && c.thunder <= 1f, w + " thunder " + c.thunder);
                Assert.IsTrue(c.length >= 0.25f && c.length <= 4f && c.size >= 0.4f && c.size <= 2f, w + " front length/size");
                Assert.IsTrue(c.cloud >= 0f && c.cloud <= 1f && c.wind >= 0f && c.wind <= 3f, w + " cloud/wind");
                foreach (string[] list in new[] { c.loves, c.hates })
                    if (list != null)
                        foreach (string x in list) Assert.IsTrue(Array.IndexOf(Categories, x) >= 0 || buildingIds.Contains(x), w + ": '" + x + "' is neither a category nor a building");
                if (!string.IsNullOrEmpty(c.mood))
                {
                    Assert.Contains(c.mood, RequiredThoughts, w + " mood must be a thought the simulation knows");
                    Assert.IsNotNull(D.RadioFor("idle." + c.mood), w + " mood needs radio lines idle." + c.mood);
                }
            }
            Assert.IsNotNull(D.FindClimate("temperate"), "planets without a climate fall back to 'temperate'");

            // The worlds really do feel different: something always hot, something snowy and something stormy is in play.
            bool hot = false, snowy = false, stormy = false;
            foreach (PlanetDef p in D.Planets)
            {
                if (!string.IsNullOrEmpty(p.climate)) Assert.IsNotNull(D.FindClimate(p.climate), "planet '" + p.id + "' names unknown climate '" + p.climate + "'");
                ClimateDef c = D.ClimateFor(p);
                Assert.IsNotNull(c, p.id);
                hot |= c.temp >= 35f; snowy |= c.precip == "snow" && c.temp < 0f; stormy |= c.thunder >= 0.5f;
            }
            Assert.IsTrue(hot && snowy && stormy, "need an always-hot, a snowy and a stormy planet (hot " + hot + ", snowy " + snowy + ", stormy " + stormy + ")");
        }

        [Test]
        public void PlanetShopsVaryButNeverLeaveAGap()
        {
            // Earliest level at which each category can be built from the shared catalogue (local specialities aside).
            var earliest = new Dictionary<string, int>();
            foreach (BuildingDef b in D.Buildings)
            {
                if (b.wild || b.IsLocal) continue;
                earliest[b.cat] = earliest.TryGetValue(b.cat, out int e) ? Mathf.Min(e, b.unlock) : b.unlock;
            }
            int sharedCount = 0;
            foreach (BuildingDef b in D.Buildings) if (!b.wild && !b.IsLocal) sharedCount++;
            var absentAnywhere = new HashSet<string>();

            foreach (PlanetDef p in D.Planets)
            {
                string w = "planet '" + p.id + "'";
                if (p.absent != null)
                    foreach (string id in p.absent)
                    {
                        BuildingDef b = D.Building(id);
                        Assert.IsNotNull(b, w + " leaves out unknown building '" + id + "'");
                        Assert.IsFalse(b.wild, w + " leaves out wild scatter '" + id + "'");
                        Assert.IsFalse(b.IsLocal, w + " leaves out '" + id + "', a local speciality (those are sold on one planet already)");
                        absentAnywhere.Add(id);
                    }

                // Slight variety, not a different game: a few shared items missing, every category still there and never
                // arriving later than in the shared catalogue (objectives, the tutorial and challenges rely on it).
                int missing = p.absent != null ? p.absent.Length : 0;
                Assert.LessOrEqual(missing, Mathf.Max(3, sharedCount / 10), w + " drops too much of the catalogue");
                foreach (var kv in earliest)
                {
                    int best = int.MaxValue;
                    foreach (BuildingDef b in D.Buildings) if (b.cat == kv.Key && D.Sells(p, b)) best = Mathf.Min(best, b.unlock);
                    Assert.LessOrEqual(best, kv.Value, w + ": nothing in '" + kv.Key + "' at level " + kv.Value + " (earliest here: " + (best == int.MaxValue ? "never" : best.ToString()) + ")");
                }
                foreach (ObjectiveDef g in D.GoalsFor(p.id))
                {
                    if (g.kind == "build") Assert.IsTrue(D.Sells(p, D.Building(g.target)), w + " star goal wants '" + g.target + "', which it does not sell");
                    if (g.kind == "buildCat") Assert.IsTrue(earliest.ContainsKey(g.target), w + " star goal category '" + g.target + "'");
                }
            }
            // Objectives run on every planet, so they never ask for something a planet leaves out.
            foreach (ObjectiveDef o in D.Objectives)
                if (o.kind == "build") Assert.IsFalse(absentAnywhere.Contains(o.target), "objective '" + o.id + "' needs '" + o.target + "', which some planet does not sell");
        }

        [Test]
        public void ShipsAreWellFormed()
        {
            foreach (ShipDef s in D.Ships)
            {
                string w = "ship '" + s.id + "'";
                AssertPrintable(s.name, w + " name", 28); AssertPrintable(s.desc, w + " desc", 160);
                Assert.IsTrue(s.unlock >= 1 && s.unlock <= D.MaxAuthoredLevel, w + " unlock");
                Assert.IsTrue(s.seats >= 1 && s.seats <= 400, w + " seats " + s.seats);
                Assert.IsTrue(s.scale > 0.2f && s.scale < 6f, w + " scale");
                Assert.IsTrue(s.parts != null && s.parts.Length > 0, w + " has no model");
                CheckParts(s.parts, w);
            }
        }

        // ------------------------------------------------------------------ people

        [Test]
        public void SpeciesAndTraitsAreWellFormed()
        {
            Assert.AreEqual(7, D.Species.Length, "species count");
            Assert.AreEqual("human", D.Species[0].id); Assert.AreEqual(1, D.Species[0].unlock);
            Assert.AreEqual(new[] { 1, 1, 3, 5, 8, 11, 14 }, Array.ConvertAll(D.Species, s => s.unlock), "species unlock levels");
            foreach (SpeciesDef s in D.Species)
            {
                string w = "species '" + s.id + "'";
                AssertPrintable(s.name, w + " name", 20); AssertPrintable(s.plural, w + " plural", 22); AssertPrintable(s.desc, w + " desc", 140);
                Assert.Contains(s.body, Bodies, w + " body");
                Assert.IsTrue(s.colors != null && s.colors.Length >= 4 && s.colors.Length <= 6, w + " needs 4-6 tints");
                foreach (string c in s.colors) AssertHex(c, w + " tint");
                Assert.IsTrue(s.scale >= 0.8f && s.scale <= 1.3f, w + " scale"); Assert.IsTrue(s.speed >= 0.7f && s.speed <= 1.3f, w + " speed");
                Assert.IsTrue(s.wealth >= 0.6f && s.wealth <= 2f, w + " wealth");
                Assert.IsTrue(s.unlock >= 1 && s.unlock <= D.MaxAuthoredLevel, w + " unlock");
                Assert.IsTrue(s.likes != null && s.likes.Length == Need.Count, w + " likes");
                foreach (float l in s.likes) Assert.IsTrue(l >= 0.5f && l <= 1.8f, w + " like " + l);
                Assert.Contains(s.loves, TasteCategories, w + " loves"); Assert.Contains(s.hates, TasteCategories, w + " hates");
                Assert.AreNotEqual(s.loves, s.hates, w + " loves and hates the same thing");
                Assert.IsTrue(s.firstNames != null && s.firstNames.Length >= 12, w + " needs 12+ first names");
                Assert.IsTrue(s.lastNames != null && s.lastNames.Length >= 10, w + " needs 10+ last names");
                foreach (string n in s.firstNames) AssertPrintable(n, w + " first name", 16);
                foreach (string n in s.lastNames) AssertPrintable(n, w + " last name", 22);
                Assert.AreEqual(s.firstNames.Length, new HashSet<string>(s.firstNames).Count, w + " repeats a first name");
                Assert.AreEqual(s.lastNames.Length, new HashSet<string>(s.lastNames).Count, w + " repeats a last name");
            }

            Assert.AreEqual(12, D.Traits.Length, "trait count");
            foreach (TraitDef t in D.Traits)
            {
                string w = "trait '" + t.id + "'";
                AssertPrintable(t.name, w + " name", 22); AssertPrintable(t.desc, w + " desc", 110);
                Assert.IsTrue(t.likes != null && t.likes.Length == Need.Count, w + " likes");
                Assert.IsTrue(t.patience >= 0.5f && t.patience <= 2f, w + " patience");
                Assert.IsTrue(t.spend >= 0.6f && t.spend <= 1.8f, w + " spend");
                Assert.IsTrue(t.social >= 0.3f && t.social <= 2.5f, w + " social");
                // A guest only looks for a facility once (100 - need) x liking passes 34: below ~0.45 they would
                // let the need bottom out and be miserable about something they never try to fix.
                foreach (SpeciesDef s in D.Species)
                    for (int k = 0; k < Need.Count; k++)
                        Assert.GreaterOrEqual(s.likes[k] * t.likes[k], 0.45f, s.id + " + " + t.id + " would never bother with " + Need.Names[k]);
            }
        }

        [Test]
        public void ThoughtsCoverEverythingTheSimulationThinks()
        {
            Assert.LessOrEqual(D.Thoughts.Length, 32, "review eligibility is a 32-bit mask of thought indices");
            foreach (string id in RequiredThoughts)
            {
                int i = D.ThoughtIndex(id);
                Assert.GreaterOrEqual(i, 0, "thought '" + id + "' is used by the simulation but missing from people.json");
                Assert.Less(i, 32, "thought '" + id + "' must be among the first 32");
            }
            foreach (ThoughtDef t in D.Thoughts)
            {
                string w = "thought '" + t.id + "'";
                Assert.IsTrue(t.lines != null && t.lines.Length >= 6 && t.lines.Length <= 10, w + " needs 6-10 lines");
                Assert.AreEqual(t.lines.Length, new HashSet<string>(t.lines).Count, w + " repeats a line");
                foreach (string line in t.lines) { AssertPrintable(line, w, 90); Assert.IsFalse(line.Contains("{"), w + " lines take no tokens: " + line); }
                bool positive = Array.IndexOf(PositiveThoughts, t.id) >= 0;
                if (Array.IndexOf(RequiredThoughts, t.id) < 0) continue;
                if (positive) Assert.IsTrue(t.mood >= 1f && t.mood <= 5f, w + ": pleasant thoughts lift mood by 1..5, not " + t.mood);
                else Assert.IsTrue(t.mood <= -2f && t.mood >= -8f, w + ": unpleasant thoughts cost 2..8 mood, not " + t.mood);
            }
        }

        [Test]
        public void ReviewsCoverEveryExperienceAndRating()
        {
            var covered = new HashSet<string>();
            var generic = new bool[6];
            string[] allowed = { "planet", "building", "species", "partner" };
            foreach (ReviewTemplate r in D.Reviews)
            {
                string w = "review template '" + r.tag + "' " + r.minStars + "-" + r.maxStars;
                Assert.IsTrue(r.minStars >= 1 && r.maxStars <= 5 && r.minStars <= r.maxStars, w + " has a bad star range");
                Assert.IsTrue(r.lines != null && r.lines.Length >= 4 && r.lines.Length <= 10, w + " needs 4-10 lines");
                Assert.AreEqual(r.lines.Length, new HashSet<string>(r.lines).Count, w + " repeats a line");
                foreach (string line in r.lines)
                {
                    AssertPrintable(line, w, 110);
                    AssertBalancedBraces(line, w);
                    foreach (string token in Tokens(line)) Assert.Contains(token, allowed, w + " uses unknown token {" + token + "}: " + line);
                }
                if (r.tag == "generic") { for (int s = r.minStars; s <= r.maxStars; s++) generic[s] = true; continue; }
                int th = D.ThoughtIndex(r.tag);
                Assert.IsTrue(th >= 0 && th < 32, w + " is tagged with an unknown thought");
                covered.Add(r.tag);
                // A review about a lovely time should not be offered to a furious guest, and vice versa.
                bool positive = D.Thoughts[th].mood > 0f;
                // Weather is bittersweet: a storm or a snowfall can be the best or the worst thing about a trip.
                if (r.tag != "arrive" && r.tag != "love" && r.tag != "swim" && r.tag != "rival" && r.tag != "rain" && r.tag != "no_shop"
                    && r.tag != "cold" && r.tag != "heat" && r.tag != "storm")
                {
                    if (positive) Assert.GreaterOrEqual(r.minStars, 3, w + ": happy memory offered for a bad review");
                    else Assert.LessOrEqual(r.maxStars, 3, w + ": complaint offered for a glowing review");
                }
                if (r.tag == "leaving_happy") Assert.GreaterOrEqual(r.minStars, 3, w);
                if (r.tag == "leaving_sad") Assert.LessOrEqual(r.maxStars, 3, w);
            }
            for (int s = 1; s <= 5; s++) Assert.IsTrue(generic[s], "no generic review for " + s + " stars: such guests would leave no text at all");
            foreach (string id in RequiredThoughts) Assert.IsTrue(covered.Contains(id), "no review template talks about '" + id + "'");
        }

        // ------------------------------------------------------------------ economy

        [Test]
        public void PackagesAdsAndLevelsAreWellFormed()
        {
            Assert.AreEqual(6, D.Packages.Length, "package count");
            Assert.AreEqual(new[] { 1, 3, 5, 8, 11, 14 }, Array.ConvertAll(D.Packages, p => p.unlock), "package unlock levels");
            foreach (PackageDef p in D.Packages)
            {
                string w = "package '" + p.id + "'";
                AssertPrintable(p.name, w + " name", 26); AssertPrintable(p.desc, w + " desc", 140);
                Assert.IsTrue(IsIcon(p.icon), w + ": icon '" + p.icon + "' is not in the icon font");
                Assert.IsTrue(p.fare >= 0 && p.fare <= 1000, w + " fare"); Assert.IsTrue(p.stay >= 0.5f && p.stay <= 4f, w + " stay");
                Assert.IsTrue(p.wealth >= 0.5f && p.wealth <= 3.5f, w + " wealth"); Assert.IsTrue(p.demand >= 0.4f && p.demand <= 2f, w + " demand");
                Assert.IsTrue(p.needs != null && p.needs.Length == Need.Count, w + " needs five decay multipliers");
                foreach (float n in p.needs) Assert.IsTrue(n >= 0.4f && n <= 2f, w + " need multiplier " + n);
                Assert.AreEqual(p.species == null, p.weights == null, w + ": species and weights go together");
                if (p.species == null) continue;
                Assert.AreEqual(p.species.Length, p.weights.Length, w + ": one weight per species");
                foreach (string id in p.species) Assert.IsNotNull(D.Find(D.Species, s => s.id == id), w + ": unknown species '" + id + "'");
                foreach (float weight in p.weights) Assert.IsTrue(weight >= 0f && weight <= 10f, w + " weight " + weight);
            }

            Assert.AreEqual(5, D.Ads.Length, "ad count");
            Assert.AreEqual(1, D.Ads[0].unlock);
            for (int i = 0; i < D.Ads.Length; i++)
            {
                AdDef a = D.Ads[i];
                string w = "ad '" + a.id + "'";
                AssertPrintable(a.name, w + " name", 28); AssertPrintable(a.desc, w + " desc", 140);
                Assert.IsTrue(IsIcon(a.icon), w + ": icon '" + a.icon + "' is not in the icon font");
                Assert.IsTrue(a.unlock >= 1 && a.unlock <= 12, w + " unlock");
                Assert.Greater(a.cost, 0, w); Assert.Greater(a.days, 0f, w); Assert.IsTrue(a.boost > 0f && a.boost <= 1.5f, w + " boost");
                if (i > 0) { Assert.Greater(a.unlock, D.Ads[i - 1].unlock, w + " unlock order"); Assert.Greater(a.cost, D.Ads[i - 1].cost, w); Assert.Greater(a.boost, D.Ads[i - 1].boost, w); }
            }

            Assert.AreEqual(19, D.Levels.Length, "levels 2..20");
            Assert.AreEqual(20, D.MaxAuthoredLevel);
            var titles = new HashSet<string>();
            for (int i = 0; i < D.Levels.Length; i++)
            {
                LevelDef l = D.Levels[i];
                AssertPrintable(l.title, "level " + (i + 2) + " title", 36);
                Assert.IsTrue(titles.Add(l.title), "duplicate level title " + l.title);
                Assert.Greater(l.xp, i == 0 ? 0 : D.Levels[i - 1].xp, "level " + (i + 2) + " xp must increase");
                Assert.GreaterOrEqual(l.reward, i == 0 ? 1 : D.Levels[i - 1].reward, "level " + (i + 2) + " reward should not shrink");
                Assert.AreEqual(l.xp, D.XpForLevel(i + 2));
                // No single level should be a wall: each step is at most 2.2x the previous one.
                if (i > 0) Assert.Less(l.xp - D.Levels[i - 1].xp, (D.Levels[i - 1].xp - (i > 1 ? D.Levels[i - 2].xp : 0)) * 2.2f + 1f, "level " + (i + 2) + " is a grind wall");
            }
            Assert.AreEqual(0, D.XpForLevel(1));
            Assert.Greater(D.XpForLevel(21), D.XpForLevel(20), "progression continues past the authored table");
            Assert.Greater(D.XpForLevel(40), D.XpForLevel(39));
        }

        [Test]
        public void EveryUnlockLevelIsReachable()
        {
            int top = D.MaxAuthoredLevel;
            foreach (SpeciesDef s in D.Species) Assert.LessOrEqual(s.unlock, top, s.id);
            foreach (PackageDef p in D.Packages) Assert.LessOrEqual(p.unlock, top, p.id);
            foreach (AdDef a in D.Ads) Assert.LessOrEqual(a.unlock, top, a.id);
            foreach (ShipDef s in D.Ships) Assert.LessOrEqual(s.unlock, top, s.id);
            foreach (EventDef e in D.Events) Assert.LessOrEqual(e.unlock, top, e.id);
            foreach (BuildingDef b in D.Buildings) Assert.LessOrEqual(b.unlock, top, b.id);
            foreach (ThemeDef t in D.Themes) Assert.LessOrEqual(t.unlock, top, t.id);
            foreach (PathStyleDef p in D.Paths) Assert.LessOrEqual(p.unlock, top, p.id);
            foreach (PlanetDef p in D.Planets) Assert.LessOrEqual(p.unlock, top, p.id);
        }

        [Test]
        public void ObjectivesAreValidAndAchievableInOrder()
        {
            Assert.GreaterOrEqual(D.Objectives.Length, 25);
            // The opening mirrors the tutorial.
            string[] opening = { "buildCat:port", "buildCat:stay", "buildCat:food", "paths:", "deco:", "guests:" };
            for (int i = 0; i < opening.Length; i++)
                Assert.AreEqual(opening[i], D.Objectives[i].kind + ":" + (D.Objectives[i].target ?? ""), "objective " + i + " should follow the tutorial");
            Assert.AreEqual(20, D.Objectives[3].amount, "tutorial path length"); Assert.AreEqual(5, D.Objectives[4].amount, "tutorial decorations");
            Assert.AreEqual(20, D.Objectives[5].amount, "tutorial guest count");

            int gate = 2; // level the player can be assumed to have reached by this point in the list
            var best = new Dictionary<string, int>();
            foreach (ObjectiveDef o in D.Objectives)
            {
                string w = "objective '" + o.id + "'";
                AssertPrintable(o.title, w + " title", 34); AssertPrintable(o.desc, w + " desc", 130);
                Assert.Contains(o.kind, ObjectiveKinds, w + ": unknown kind");
                Assert.Greater(o.amount, 0, w + " amount"); Assert.GreaterOrEqual(o.reward, 0, w); Assert.GreaterOrEqual(o.xp, 0, w);
                Assert.Greater(o.reward + o.xp, 0, w + " gives nothing");
                switch (o.kind)
                {
                    case "build":
                        BuildingDef b = D.Building(o.target);
                        Assert.IsTrue(b != null && !b.wild, w + ": building '" + o.target + "' cannot be built");
                        Assert.IsFalse(b.IsLocal, w + ": objectives are for every planet, but '" + o.target + "' is only sold on " + b.planet);
                        Assert.LessOrEqual(b.unlock, gate, w + " asks for a building that unlocks at level " + b.unlock + " before any objective takes the player there");
                        break;
                    case "buildCat":
                        int min = int.MaxValue;
                        foreach (BuildingDef c in D.Buildings) if (!c.wild && !c.IsLocal && c.cat == o.target) min = Mathf.Min(min, c.unlock);
                        Assert.AreNotEqual(int.MaxValue, min, w + ": nothing can be built in category '" + o.target + "'");
                        Assert.LessOrEqual(min, gate, w + " asks for a '" + o.target + "' building, which first unlocks at level " + min + ", before any objective takes the player to that level");
                        break;
                    case "level":
                        Assert.LessOrEqual(o.amount, D.MaxAuthoredLevel, w);
                        gate = Mathf.Max(gate, o.amount);
                        break;
                    case "rating": Assert.IsTrue(o.amount >= 10 && o.amount <= 48, w + ": rating targets are stars x 10"); break;
                    case "happiness": Assert.IsTrue(o.amount >= 30 && o.amount <= 85, w + ": happiness target"); break;
                    default: Assert.IsTrue(string.IsNullOrEmpty(o.target), w + ": kind '" + o.kind + "' takes no target"); break;
                }
                // Repeating a kind must ask for more than last time, or it completes instantly.
                string key = o.kind + ":" + (o.target ?? "");
                if (best.TryGetValue(key, out int prev)) Assert.Greater(o.amount, prev, w + " asks for less than an earlier objective of the same kind");
                best[key] = o.amount;
            }
        }

        // ------------------------------------------------------------------ events and radio

        [Test]
        public void EventsHaveTheChoicesTheirKindNeeds()
        {
            var kinds = new Dictionary<string, int>();
            foreach (EventDef e in D.Events)
            {
                string w = "event '" + e.id + "'";
                Assert.Contains(e.kind, EventKinds, w + ": unknown kind");
                kinds[e.kind] = (kinds.TryGetValue(e.kind, out int c) ? c : 0) + 1;
                AssertPrintable(e.title, w + " title", 36); AssertPrintable(e.text, w + " text", 200);
                Assert.IsTrue(IsIcon(e.icon), w + ": icon '" + e.icon + "' is not in the icon font");
                Assert.IsTrue(e.unlock >= 1, w); Assert.Greater(e.weight, 0f, w); Assert.GreaterOrEqual(e.minGuests, 0, w);
                Assert.IsTrue(e.duration >= 10f && e.duration <= 240f, w + " duration");
                Assert.IsNotNull(D.RadioFor(e.radio), w + ": radio key '" + e.radio + "' has no lines");
                if (!string.IsNullOrEmpty(e.needsCat))
                {
                    Assert.Contains(e.needsCat, Categories, w + ": needsCat");
                    BuildingDef any = TestResort.AnyBuilding(D, b => b.cat == e.needsCat);
                    Assert.IsNotNull(any, w + " needs a '" + e.needsCat + "' building but none exists, so it could never fire");
                }
                int n = e.choices != null ? e.choices.Length : 0;
                switch (e.kind)
                {
                    case "choice": case "wedding": Assert.IsTrue(n >= 2 && n <= 3, w + " needs 2-3 choices"); break;
                    case "celebrity": case "escape": case "inspector": Assert.AreEqual(2, n, w + " needs exactly two outcomes (good, bad)"); break;
                    case "meteor": case "weather": Assert.AreEqual(0, n, w + " takes no choices"); break;
                }
                bool player = e.kind == "choice" || e.kind == "wedding";
                for (int i = 0; i < n; i++)
                {
                    EventChoice ch = e.choices[i];
                    string cw = w + " choice " + i;
                    AssertPrintable(ch.label, cw + " label", 44); AssertPrintable(ch.result, cw + " result", 170);
                    Assert.IsTrue(ch.risk >= 0f && ch.risk <= 0.6f, cw + " risk");
                    Assert.IsTrue(Mathf.Abs(ch.rep) <= 6f && Mathf.Abs(ch.altRep) <= 6f, cw + " reputation swing");
                    Assert.IsTrue(Mathf.Abs(ch.happy) <= 5f && Mathf.Abs(ch.altHappy) <= 5f, cw + " happiness swing");
                    Assert.IsTrue(Mathf.Abs(ch.money) <= 5000 && Mathf.Abs(ch.altMoney) <= 5000, cw + " money swing");
                    if (ch.risk > 0f)
                    {
                        Assert.IsTrue(player, cw + ": only player choices can backfire");
                        AssertPrintable(ch.altResult, cw + " altResult", 170);
                        // The backfire must actually be worse than the plan.
                        float main = ch.money / 300f + ch.rep + ch.happy, alt = ch.altMoney / 300f + ch.altRep + ch.altHappy;
                        Assert.Less(alt, main, cw + ": the backfire is no worse than the intended outcome");
                    }
                    else Assert.IsTrue(string.IsNullOrEmpty(ch.altResult), cw + " has an alternative outcome but no risk");
                    foreach (string text in new[] { ch.result, ch.altResult ?? "" })
                        foreach (string token in Tokens(text)) Assert.IsTrue(e.kind == "celebrity" && token == "vip", cw + " uses token {" + token + "}");
                }
                if (e.kind == "celebrity")
                {
                    Assert.IsTrue(e.choices[0].result.Contains("{vip}") && e.choices[1].result.Contains("{vip}"), w + " should name the VIP");
                    Assert.GreaterOrEqual(e.duration, 120f, w + ": the VIP needs time to land and look around");
                }
                if (e.kind == "celebrity" || e.kind == "escape" || e.kind == "inspector")
                {
                    Assert.Greater(e.choices[0].rep, 0f, w + ": the good outcome should help the reputation");
                    Assert.Less(e.choices[1].rep, 0f, w + ": the bad outcome should hurt the reputation");
                }
                if (e.kind == "escape") Assert.IsFalse(string.IsNullOrEmpty(e.needsCat), w + ": escapes start from a building, so needsCat is required");
            }
            int Count(string k) => kinds.TryGetValue(k, out int v) ? v : 0;
            Assert.GreaterOrEqual(D.Events.Length, 20, "event count");
            Assert.GreaterOrEqual(Count("wedding"), 3, "weddings"); Assert.GreaterOrEqual(Count("celebrity"), 2, "celebrities");
            Assert.GreaterOrEqual(Count("escape"), 2, "escapes"); Assert.GreaterOrEqual(Count("inspector"), 1, "inspector");
            Assert.GreaterOrEqual(Count("meteor"), 1, "meteor shower"); Assert.GreaterOrEqual(Count("choice"), 10, "choice events");
            // Something can always happen on day one.
            int early = 0;
            foreach (EventDef e in D.Events) if (e.unlock <= 1 && e.minGuests <= 10 && string.IsNullOrEmpty(e.needsCat)) early++;
            Assert.GreaterOrEqual(early, 3, "too few events available to a brand new resort");
        }

        /// <summary>String literals on lines that talk to the DJ, straight from the Core sources.</summary>
        static HashSet<string> RadioKeysInCode()
        {
            string root = TestData.RepoRoot;
            if (root == null) return null;
            string core = Path.Combine(root, "Assets", "PlanetResort", "Core");
            if (!Directory.Exists(core)) return null;
            var keys = new HashSet<string>();
            foreach (string file in Directory.GetFiles(core, "*.cs", SearchOption.AllDirectories))
                foreach (string line in File.ReadAllLines(file))
                {
                    const string literal = "\"([a-z][a-z_]*(?:\\.[a-z_]*)?)\"";
                    // Only the first argument of Say(...) is a key; it may be a ternary or a "prefix." + something.
                    foreach (Match call in Regex.Matches(line, @"\bSay\(([^,)]*)"))
                        foreach (Match m in Regex.Matches(call.Groups[1].Value, literal)) keys.Add(m.Groups[1].Value);
                    if (line.IndexOf("return \"idle", StringComparison.Ordinal) >= 0)
                        foreach (Match m in Regex.Matches(line, literal)) keys.Add(m.Groups[1].Value);
                }
            return keys;
        }

        [Test]
        public void RadioHasLinesForEveryKeyTheCodeEmits()
        {
            var expected = new HashSet<string>(RadioNoArgs);
            expected.UnionWith(RadioOneArg); expected.UnionWith(RadioTwoArgs);
            var cats = new HashSet<string>(Categories);
            foreach (BuildingDef b in D.Buildings) if (!b.wild) cats.Add(b.cat);
            foreach (string cat in cats) { expected.Add("first." + cat); expected.Add("build." + cat); }
            foreach (EventDef e in D.Events) if (!string.IsNullOrEmpty(e.radio)) expected.Add(e.radio);

            // Cross-check the list above against the source, so a new Radio.Say call cannot go unvoiced.
            HashSet<string> inCode = RadioKeysInCode();
            if (inCode != null)
            {
                Assert.Greater(inCode.Count, 15, "the source scan found suspiciously few radio keys");
                foreach (string key in inCode)
                {
                    if (key.EndsWith(".", StringComparison.Ordinal))
                    {
                        if (key == "missing.") foreach (string need in Need.Names) Assert.IsTrue(expected.Contains(key + need), "radio key " + key + need);
                        else if (key == "idle.")
                        {
                            foreach (ClimateDef c in D.Climates)
                                if (!string.IsNullOrEmpty(c.mood)) Assert.IsTrue(expected.Contains(key + c.mood), "climate '" + c.id + "' mood needs radio key " + key + c.mood);
                        }
                        else Assert.IsTrue(key == "first." || key == "build.", "the code builds radio keys from a new prefix '" + key + "': teach this test and events.json about it");
                    }
                    else Assert.IsTrue(expected.Contains(key), "the code says radio key '" + key + "' but this test does not know it: add lines to events.json and list it here");
                }
            }

            foreach (string key in expected)
            {
                RadioLine line = D.RadioFor(key);
                Assert.IsNotNull(line, "no radio lines for '" + key + "'");
                int min = key == "idle" ? 12 : 5;
                Assert.GreaterOrEqual(line.lines.Length, min, "radio key '" + key + "' needs at least " + min + " lines");
            }
            foreach (RadioLine r in D.Radio)
            {
                string w = "radio '" + r.on + "'";
                Assert.IsTrue(expected.Contains(r.on), w + " is never said by the game (typo in the key?)");
                Assert.AreEqual(r.lines.Length, new HashSet<string>(r.lines).Count, w + " repeats a line");
                int args = Array.IndexOf(RadioTwoArgs, r.on) >= 0 ? 2
                    : Array.IndexOf(RadioOneArg, r.on) >= 0 || r.on.StartsWith("first.", StringComparison.Ordinal) || r.on.StartsWith("event.", StringComparison.Ordinal)
                      || (r.on.StartsWith("build.", StringComparison.Ordinal) && r.on != "build.path") ? 1 : 0;
                foreach (string line in r.lines)
                {
                    AssertPrintable(line, w, 120);
                    AssertBalancedBraces(line, w);
                    foreach (string token in Tokens(line))
                    {
                        if (token == "0") Assert.GreaterOrEqual(args, 1, w + " uses {0} but the game passes nothing: " + line);
                        else if (token == "1") Assert.GreaterOrEqual(args, 2, w + " uses {1} but the game does not pass it: " + line);
                        else Assert.Contains(token, GlobalTokens, w + " uses unknown token {" + token + "}: " + line);
                    }
                    // Review text is far too long to read out; only the author is safe to quote.
                    if (r.on.StartsWith("review.", StringComparison.Ordinal)) Assert.IsFalse(line.Contains("{1}"), w + " must not quote the review text");
                }
                // First-of-a-kind and build lines only make sense if they mention what was built.
                if (r.on.StartsWith("first.", StringComparison.Ordinal))
                {
                    int named = 0;
                    foreach (string line in r.lines) if (line.Contains("{0}")) named++;
                    Assert.GreaterOrEqual(named, r.lines.Length / 2, w + " should usually name the building");
                }
            }
        }
    }
}
