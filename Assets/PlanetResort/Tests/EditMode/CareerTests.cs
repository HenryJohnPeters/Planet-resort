using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>
    /// The customisation and long-term progression layer: Colour Studio schemes, palette generation, batch
    /// restyling, saving looks by id, Passport stamps and the daily postcard tasks.
    /// </summary>
    public class CareerTests
    {
        static readonly string[] Chapters = { "builder", "host", "tycoon", "designer", "explorer", "postcards", "trophies" };

        // ------------------------------------------------------------------ colours

        [Test]
        public void HsvRoundTripsEveryCuratedSwatch()
        {
            foreach (string hex in Palettes.Swatches)
            {
                Assert.AreEqual(hex, Palettes.Normalise(hex), "swatch " + hex + " is not #RRGGBB upper case");
                Hsv h = Hsv.FromHex(hex);
                Color32 a = Palette.Hex(hex), b = h.ToColor32();
                Assert.LessOrEqual(Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b), 3, hex + " -> " + h + " -> " + Palettes.ToHex(b));
            }
            var unique = new HashSet<string>(Palettes.Swatches);
            Assert.AreEqual(Palettes.Swatches.Length, unique.Count, "duplicate swatches");
        }

        [Test]
        public void NormaliseRejectsNonColours()
        {
            Assert.AreEqual("#A1B2C3", Palettes.Normalise("a1b2c3"));
            Assert.AreEqual("#A1B2C3", Palettes.Normalise("#a1B2c3"));
            Assert.IsNull(Palettes.Normalise("#12345"));
            Assert.IsNull(Palettes.Normalise("#GG0000"));
            Assert.IsNull(Palettes.Normalise(null));
        }

        [Test]
        public void InspireMakesReadableDeterministicSchemes()
        {
            var moods = new int[Palettes.Moods.Length];
            var names = new HashSet<string>();
            for (uint seed = 1; seed <= 400; seed++)
            {
                var a = new Rng(seed); var b = new Rng(seed);
                CustomScheme s = Palettes.Inspire(ref a, out int mood);
                CustomScheme t = Palettes.Inspire(ref b, out _);
                Assert.IsTrue(s.SameColours(t) && s.name == t.name, "same seed, different scheme");
                moods[mood]++;
                names.Add(s.name);
                foreach (string hex in new[] { s.primary, s.secondary, s.roof, s.accent }) Assert.IsNotNull(Palettes.Normalise(hex), "bad colour " + hex);
                Assert.IsFalse(string.IsNullOrEmpty(s.name));
                Assert.LessOrEqual(s.name.Length, 28, s.name);
                Color32 wc = Palette.Hex(s.primary), rc = Palette.Hex(s.roof);
                float walls = Palettes.Luminance(wc);
                // Walls and roof must read as different surfaces from the default camera distance.
                float distance = Mathf.Sqrt((wc.r - rc.r) * (wc.r - rc.r) + (wc.g - rc.g) * (wc.g - rc.g) + (wc.b - rc.b) * (wc.b - rc.b));
                Assert.Greater(distance, 60f, "walls and roof too alike in seed " + seed + " (" + Palettes.Moods[mood] + "): " + s.primary + " / " + s.roof);
                if (mood != 3) Assert.Greater(walls, 0.6f, "light-walled moods should have light walls: " + s.primary);
                else Assert.Less(walls, 0.2f, "night luxe should have dark walls: " + s.primary);
            }
            foreach (int m in moods) Assert.Greater(m, 10, "every mood should come up");
            Assert.Greater(names.Count, 150, "names should vary");
        }

        // ------------------------------------------------------------------ Colour Studio

        [Test]
        public void StudioSlotsFollowTheAuthoredSchemes()
        {
            GameData data = TestData.Fresh();
            int authored = data.Variants.Length;
            var career = new Career(data);
            Assert.AreEqual(authored, data.AuthoredVariants);
            Assert.AreEqual(authored + Career.MaxStudioSlots, data.Variants.Length);
            new Career(data); // a second career on the same content does not add more slots
            Assert.AreEqual(authored + Career.MaxStudioSlots, data.Variants.Length);
            for (int i = 0; i < Career.MaxStudioSlots; i++)
            {
                VariantDef v = data.CustomVariant(i);
                Assert.IsTrue(v.custom); Assert.AreEqual(i, v.slot); Assert.AreEqual(GameData.CustomPrefix + (i + 1), v.id);
                Assert.AreEqual(authored + i, data.VariantIndex(v.id));
            }
            Assert.AreEqual(Career.BaseStudioSlots, career.StudioSlots);
            Assert.IsFalse(career.SchemeReady(0), "slots start empty");
        }

        [Test]
        public void DesigningASchemeRepaintsItsColourScheme()
        {
            GameData data = TestData.Fresh();
            var career = new Career(data);
            int changed = -1;
            career.SchemeChanged += s => changed = s;
            var design = new CustomScheme { name = "Mango Sorbet", primary = "#fff0e0", secondary = "#123456", roof = "#FF8800", accent = "#00ff00" };
            Assert.IsTrue(career.SetScheme(1, design));
            Assert.AreEqual(1, changed);
            VariantDef v = data.CustomVariant(1);
            Assert.AreEqual("#FFF0E0", v.primary); Assert.AreEqual("#FF8800", v.roof); Assert.AreEqual("Mango Sorbet", v.name);
            Assert.IsTrue(career.SchemeReady(1));
            Assert.AreEqual(1.0, career.Stat(CareerStats.Schemes));
            career.SetScheme(1, new CustomScheme { primary = "#000000", secondary = "#111111", roof = "#222222", accent = "#333333" });
            Assert.AreEqual(1.0, career.Stat(CareerStats.Schemes), "editing a design is not a new design");
            Assert.AreEqual("#222222", v.roof);
            Assert.IsFalse(career.SetScheme(Career.BaseStudioSlots, design), "a locked slot cannot be designed");
            Assert.AreEqual(0, career.FreeSlot());
            // Invalid colours keep the previous value instead of corrupting the scheme.
            career.SetScheme(1, new CustomScheme { primary = "nope", secondary = "#111111", roof = "#222222", accent = "#333333" });
            Assert.AreEqual("#000000", v.primary);
        }

        [Test]
        public void StampsGrantStudioSlots()
        {
            GameData data = TestData.Fresh();
            var career = new Career(data);
            int extra = 0;
            foreach (StampDef s in data.Stamps) extra += s.slots;
            Assert.GreaterOrEqual(Career.BaseStudioSlots + extra, Career.MaxStudioSlots, "the Passport should open every studio slot");
            foreach (StampDef s in data.Stamps) if (s.slots > 0) { career.Peak(s.stat, s.amount); career.Add(s.stat, s.amount); }
            career.Evaluate();
            Assert.AreEqual(Career.MaxStudioSlots, career.StudioSlots);
        }

        // ------------------------------------------------------------------ restyling and saving looks

        [Test]
        public void RestyleManyIsOneUndoStep()
        {
            using (var r = new TestResort(level: 20))
            {
                var placed = new List<Placed>();
                for (int i = 0; i < 6; i++) placed.Add(r.PlaceCat(i % 2 == 0 ? "food" : "shop"));
                placed.RemoveAll(p => p == null);
                Assert.GreaterOrEqual(placed.Count, 4);
                placed[0].variant = 3; placed[0].theme = 2;
                var cmd = new RestyleManyCommand { toVariant = 5, toTheme = 1 };
                foreach (Placed p in placed) cmd.Include(p);
                Assert.AreEqual(placed.Count, cmd.Count);
                int events = 0;
                r.World.Changed += p => events++;
                r.Sim.Execute(cmd);
                Assert.AreEqual(placed.Count, events, "one change notification per building");
                foreach (Placed p in placed) { Assert.AreEqual(5, p.variant); Assert.AreEqual(1, p.theme); }
                r.Sim.History.Undo();
                Assert.AreEqual(3, placed[0].variant); Assert.AreEqual(2, placed[0].theme);
                for (int i = 1; i < placed.Count; i++) { Assert.AreEqual(0, placed[i].variant); Assert.AreEqual(0, placed[i].theme); }
                r.Sim.History.Redo();
                foreach (Placed p in placed) Assert.AreEqual(5, p.variant);
                var again = new RestyleManyCommand { toVariant = 5, toTheme = 1 };
                foreach (Placed p in placed) again.Include(p);
                Assert.AreEqual(0, again.Count, "buildings already wearing the look are skipped");
            }
        }

        [Test]
        public void LooksAreSavedByIdAndSurviveReordering()
        {
            GameData data = TestData.Fresh();
            var career = new Career(data);
            career.SetScheme(2, new CustomScheme { name = "Test", primary = "#FFFFFF", secondary = "#00AA00", roof = "#AA0000", accent = "#0000AA" });
            PlanetSave save;
            int custom = data.CustomVariantIndex(2), zen = data.FindTheme("zen"), lagoon = data.VariantIndex("lagoon");
            Assert.Greater(zen, 0); Assert.Greater(lagoon, 0);
            using (var r = new TestResort(level: 20, data: data))
            {
                Placed a = r.PlaceCat("food"), b = r.PlaceCat("shop");
                a.variant = custom; a.theme = zen;
                b.variant = lagoon;
                save = r.Sim.ToSave();
            }
            ItemSave sa = Array.Find(save.items, i => i.vid == GameData.CustomPrefix + "3");
            Assert.IsNotNull(sa, "custom scheme saved by id");
            Assert.AreEqual("zen", sa.tid);

            // The same save against an update where a new scheme and theme were added at the front of the lists.
            GameData shifted = GameData.Load(name =>
            {
                string json = TestData.Read(name);
                if (name != GameData.StylesFile) return json;
                json = json.Replace("\"variants\": [", "\"variants\": [ { \"id\": \"inserted\", \"name\": \"Inserted\", \"primary\": \"#FFFFFF\", \"secondary\": \"#FFFFFF\", \"roof\": \"#FFFFFF\", \"accent\": \"#FFFFFF\" },");
                return json.Replace("\"themes\": [", "\"themes\": [ { \"id\": \"inserted_theme\", \"name\": \"Inserted\" },");
            });
            Assert.AreEqual("inserted", shifted.Variants[0].id);
            Assert.AreEqual("inserted_theme", shifted.Themes[0].id);
            new Career(shifted);
            using (var r = new TestResort(data: shifted, save: save))
            {
                bool sawCustom = false, sawLagoon = false;
                foreach (Placed p in r.World.Items)
                {
                    if (p.def.IsDeco) continue;
                    if (shifted.Variants[p.variant].id == GameData.CustomPrefix + "3") { sawCustom = true; Assert.AreEqual("zen", shifted.Themes[p.theme].id); }
                    if (shifted.Variants[p.variant].id == "lagoon") sawLagoon = true;
                }
                Assert.IsTrue(sawCustom, "custom scheme restored by id");
                Assert.IsTrue(sawLagoon, "authored scheme restored by id");
            }

            // Saves written before ids existed still load by index.
            foreach (ItemSave it in save.items) { it.vid = null; it.tid = null; }
            using (var r = new TestResort(data: data, save: save))
            {
                bool any = false;
                foreach (Placed p in r.World.Items) if (p.variant == lagoon) any = true;
                Assert.IsTrue(any, "index fallback");
            }
        }

        [Test]
        public void CareerSurvivesASaveRoundTrip()
        {
            GameData data = TestData.Fresh();
            var career = new Career(data);
            career.Add(CareerStats.Built, 12); career.Peak(CareerStats.PeakLevel, 7);
            career.SetScheme(0, new CustomScheme { name = "Lime Fizz", primary = "#F0FFF0", secondary = "#00AA00", roof = "#88CC00", accent = "#FFEE00" });
            career.Evaluate();
            career.MarkSeen("variant:brick");
            career.RefreshDaily("2026-12-16", 5);
            Assert.IsTrue(career.Has("grand_opening") && career.Has("busy_builder"));

            var game = new SaveGame { career = career.ToSave() };
            Assert.IsTrue(SaveStore.TryDecode(SaveStore.Encode(game), out SaveGame back));
            GameData fresh = TestData.Fresh();
            var restored = new Career(fresh, back.career);
            Assert.AreEqual(12.0, restored.Stat(CareerStats.Built));
            Assert.AreEqual(7.0, restored.Stat(CareerStats.PeakLevel));
            Assert.IsTrue(restored.Has("busy_builder"));
            Assert.AreEqual(career.StampCount, restored.StampCount);
            Assert.IsTrue(restored.SchemeReady(0));
            Assert.AreEqual("#88CC00", fresh.CustomVariant(0).roof, "designs repaint their colour scheme on load");
            Assert.AreEqual("Lime Fizz", fresh.CustomVariant(0).name);
            Assert.IsTrue(restored.Seen("variant:brick"));
            Assert.AreEqual("2026-12-16", restored.Daily.date);
            Assert.AreEqual(Career.TasksPerDay, restored.Daily.tasks.Length);
            Assert.IsFalse(restored.RefreshDaily("2026-12-16", 5), "same day keeps its tasks");

            // A save from before careers existed loads with an empty career.
            Assert.IsTrue(SaveStore.TryDecode(SaveStore.Encode(new SaveGame { career = null }), out SaveGame old));
            Assert.IsNotNull(old.career);
            var empty = new Career(TestData.Fresh(), old.career);
            Assert.AreEqual(0, empty.StampCount);
        }

        // ------------------------------------------------------------------ statistics and stamps

        [Test]
        public void ConstructionCountsAndUndoTakesItBack()
        {
            GameData data = TestData.Fresh();
            var career = new Career(data);
            using (var r = new TestResort(level: 20, data: data))
            {
                career.Attach(r.Sim);
                var earned = new List<string>();
                int cash = 0;
                career.StampEarned += s => { earned.Add(s.id); cash += s.cash; };
                Placed food = r.PlaceCat("food");
                Assert.IsNotNull(food);
                Assert.AreEqual(1.0, career.Stat(CareerStats.Built));
                Assert.AreEqual(3, r.Decorate(3));
                Assert.AreEqual(3.0, career.Stat(CareerStats.Deco));
                r.Sim.History.Undo();
                Assert.AreEqual(2.0, career.Stat(CareerStats.Deco), "undo takes a decoration back off");
                double money = r.Sim.Economy.Money;
                career.Tick(null);
                Assert.Contains("grand_opening", earned);
                Assert.GreaterOrEqual(cash, data.Stamp("grand_opening").cash);
                Assert.AreEqual(money + cash, r.Sim.Economy.Money, 0.5, "stamp cash is paid into the resort");

                r.Sim.Economy.Money += 1e6;
                Assert.IsTrue(r.Sim.Upgrade(food)); Assert.IsTrue(r.Sim.Upgrade(food));
                Assert.AreEqual(2.0, career.Stat(CareerStats.Upgrades));
                Assert.AreEqual(1.0, career.Stat(CareerStats.Maxed));
                r.Sim.History.Undo();
                Assert.AreEqual(1.0, career.Stat(CareerStats.Upgrades));
                Assert.AreEqual(0.0, career.Stat(CareerStats.Maxed));

                r.Sim.Execute(new RestyleCommand { uid = food.uid, fromVariant = food.variant, toVariant = 4, fromTheme = food.theme, toTheme = food.theme });
                Assert.AreEqual(1.0, career.Stat(CareerStats.Restyles));

                Vector3 a = r.Sim.StartSite;
                SphereMath.Basis(a, out Vector3 e, out _);
                r.Connect(a, (a + e * 0.25f).normalized);
                Assert.Greater(career.Stat(CareerStats.Paths), 5.0, "path metres counted");
                career.Detach();
                r.PlaceCat("shop");
                Assert.AreEqual(1.0, career.Stat(CareerStats.Built), "nothing counts once detached");
            }
        }

        [Test]
        public void SandboxOnlyCountsDesign()
        {
            GameData data = TestData.Fresh();
            var career = new Career(data);
            using (var r = new TestResort(level: 1, data: data, sandbox: true))
            {
                career.Attach(r.Sim);
                Assert.IsFalse(career.Tracking);
                Placed p = r.PlaceCat("food");
                Assert.AreEqual(0.0, career.Stat(CareerStats.Built), "sandbox building is free, so it does not count");
                r.Sim.Execute(new RestyleCommand { uid = p.uid, fromVariant = p.variant, toVariant = 2, fromTheme = p.theme, toTheme = p.theme });
                Assert.AreEqual(1.0, career.Stat(CareerStats.Restyles), "design still counts in sandbox");
                r.RunDays(0.2f);
                career.Tick(null);
                Assert.AreEqual(0.0, career.Stat(CareerStats.Served));
                Assert.AreEqual(0.0, career.Stat(CareerStats.Earned));
            }
        }

        [Test]
        public void ARealResortEarnsStampsAndTasksMoveAlong()
        {
            GameData data = TestData.Fresh();
            var career = new Career(data);
            using (var r = new TestResort(level: 1, data: data))
            {
                r.Build(beds: 24, pads: 1, decorations: 10);
                career.Attach(r.Sim);
                career.Tick("2026-12-16");
                Assert.AreEqual(Career.TasksPerDay, career.Daily.tasks.Length);
                r.RunDays(3f, () => career.Tick("2026-12-16"));
                career.Tick("2026-12-16");
                Assert.Greater(career.Stat(CareerStats.Served), 5.0, "guests waved off are counted");
                Assert.Greater(career.Stat(CareerStats.Earned), 1000.0, "takings are counted");
                Assert.GreaterOrEqual(career.Stat(CareerStats.Days), 1.0);
                Assert.Greater(career.Stat(CareerStats.PeakGuests), 5.0);
                Assert.IsTrue(career.Has("hello") || career.Stat(CareerStats.Served) < 100, "stamps follow the statistics");
                Assert.IsTrue(career.Has("settling_in") == career.Stat(CareerStats.Days) >= 10);
                TestContext.WriteLine("stamps after 3 days: " + string.Join(", ", career.EarnedInOrder) + "; served " + career.Stat(CareerStats.Served) + ", earned " + career.Stat(CareerStats.Earned));
            }
        }

        // ------------------------------------------------------------------ daily postcards

        [Test]
        public void DailyTasksAreStableDistinctAndLevelAppropriate()
        {
            GameData data = TestData.Fresh();
            for (int level = 1; level <= 20; level += 3)
            {
                for (int day = 1; day <= 28; day++)
                {
                    string date = "2026-02-" + day.ToString("00");
                    DailyTaskSave[] a = DailyPlan.Generate(data, date, level, null), b = DailyPlan.Generate(data, date, level, null);
                    Assert.AreEqual(Career.TasksPerDay, a.Length, "three tasks at level " + level);
                    var stats = new HashSet<string>();
                    for (int i = 0; i < a.Length; i++)
                    {
                        Assert.AreEqual(a[i].id, b[i].id, "same date, same tasks");
                        DailyDef d = DailyPlan.Def(data, a[i].id);
                        Assert.IsTrue(stats.Add(d.stat), "two tasks measure " + d.stat);
                        Assert.LessOrEqual(d.minLevel, level);
                        Assert.GreaterOrEqual(a[i].target, 1);
                    }
                }
            }
            var ids = new HashSet<string>();
            for (int day = 1; day <= 28; day++) foreach (DailyTaskSave t in DailyPlan.Generate(data, "2026-03-" + day.ToString("00"), 10, null)) ids.Add(t.id);
            Assert.Greater(ids.Count, data.Daily.Length / 2, "a month should show most kinds of task");
        }

        [Test]
        public void FriendlyNumbersAreRound()
        {
            Assert.AreEqual(7, DailyPlan.Friendly(7.2f));
            Assert.AreEqual(35, DailyPlan.Friendly(36.4f));
            Assert.AreEqual(140, DailyPlan.Friendly(137f));
            Assert.AreEqual(650, DailyPlan.Friendly(640f));
            Assert.AreEqual(4700, DailyPlan.Friendly(4730f));
            Assert.AreEqual(48000, DailyPlan.Friendly(48210f));
            Assert.AreEqual(1, DailyPlan.Friendly(0.2f));
        }

        [Test]
        public void ClaimingAllThreePostsTheDayAndBuildsAStreak()
        {
            GameData data = TestData.Fresh();
            var career = new Career(data);
            using (var r = new TestResort(level: 5, data: data))
            {
                career.Attach(r.Sim);
                string[] days = { "2026-12-14", "2026-12-15", "2026-12-16", "2026-12-18" };
                int[] expectStreak = { 1, 2, 3, 4 }; // the 17th was missed: one day of grace keeps it going
                for (int d = 0; d < days.Length; d++)
                {
                    career.Tick(days[d]);
                    Assert.AreEqual(days[d], career.Daily.date);
                    Assert.IsFalse(career.Claim(0, out _, out _), "unfinished tasks cannot be claimed");
                    var ready = new List<DailyTaskSave>();
                    Action<DailyTaskSave> onReady = t => ready.Add(t);
                    career.TaskReady += onReady;
                    // Finish each task by moving its statistic on.
                    foreach (DailyTaskSave t in career.Daily.tasks) career.Add(DailyPlan.Def(data, t.id).stat, t.target);
                    career.Tick(days[d]);
                    Assert.AreEqual(Career.TasksPerDay, ready.Count, "each finished task is announced once");
                    career.Tick(days[d]);
                    Assert.AreEqual(Career.TasksPerDay, ready.Count, "and only once");
                    Assert.AreEqual(Career.TasksPerDay, career.ClaimableTasks);
                    double money = r.Sim.Economy.Money;
                    bool posted = false;
                    for (int i = 0; i < Career.TasksPerDay; i++)
                    {
                        Assert.IsTrue(career.Claim(i, out int cash, out bool postcard));
                        Assert.Greater(cash, 0);
                        posted |= postcard;
                        Assert.AreEqual(i == Career.TasksPerDay - 1, postcard, "the postcard comes with the last task");
                    }
                    Assert.IsFalse(career.Claim(0, out _, out _), "no double claims");
                    Assert.Greater(r.Sim.Economy.Money, money);
                    Assert.IsTrue(posted);
                    Assert.AreEqual(expectStreak[d], career.Daily.streak, "streak on " + days[d]);
                    career.TaskReady -= onReady;
                }
                Assert.AreEqual(4.0, career.Stat(CareerStats.Postcards));
                Assert.AreEqual(4.0, career.Stat(CareerStats.BestStreak));
                Assert.IsTrue(career.Has("wish_you"));
                Assert.IsTrue(career.Has("on_a_roll"));
                Assert.Greater(career.StreakBonus, 1f);

                // One missed day is forgiven; two in a row reset the streak when the next tasks are handed out.
                career.Tick("2026-12-20");
                Assert.AreEqual(4, career.Daily.streak);
                Assert.IsTrue(career.StreakOnGrace("2026-12-20"));
                career.Tick("2026-12-21");
                Assert.AreEqual(0, career.Daily.streak);
            }
        }

        [Test]
        public void OneSwapADay()
        {
            GameData data = TestData.Fresh();
            var career = new Career(data);
            using (var r = new TestResort(level: 8, data: data))
            {
                career.Attach(r.Sim);
                career.Tick("2026-06-01");
                string before = career.Daily.tasks[1].id;
                var others = new HashSet<string> { DailyPlan.Def(data, career.Daily.tasks[0].id).stat, DailyPlan.Def(data, career.Daily.tasks[2].id).stat };
                Assert.IsTrue(career.Swap(1));
                Assert.AreNotEqual(before, career.Daily.tasks[1].id);
                Assert.IsFalse(others.Contains(DailyPlan.Def(data, career.Daily.tasks[1].id).stat), "the new task does not repeat another's statistic");
                Assert.IsFalse(career.Swap(0), "only one swap a day");
                career.Tick("2026-06-02");
                Assert.AreEqual(1, career.Daily.swaps, "a new day brings a new swap");
            }
        }

        [Test]
        public void SandboxCannotClaim()
        {
            GameData data = TestData.Fresh();
            var career = new Career(data);
            using (var r = new TestResort(level: 1, data: data, sandbox: true))
            {
                career.Attach(r.Sim);
                career.Tick("2026-06-01");
                foreach (DailyTaskSave t in career.Daily.tasks) career.Add(DailyPlan.Def(data, t.id).stat, t.target);
                Assert.IsFalse(career.Claim(0, out _, out _));
            }
        }

        // ------------------------------------------------------------------ content

        [Test]
        public void PassportContentIsWellFormed()
        {
            GameData data = TestData.Fresh();
            Assert.GreaterOrEqual(data.Stamps.Length, 30, "a Passport worth filling");
            var ids = new HashSet<string>();
            var rewards = new List<string>();
            var career = new Career(data);
            foreach (StampDef s in data.Stamps)
            {
                string w = "stamp '" + s.id + "'";
                Assert.IsTrue(ids.Add(s.id), "duplicate " + w);
                Assert.Contains(s.chapter, Chapters, w + " chapter");
                Assert.IsTrue(CareerStats.IsKnown(s.stat), w + " measures unknown statistic '" + s.stat + "'");
                Assert.Greater(s.amount, 0.0, w + " amount");
                Assert.IsTrue(ContentTests.IsIcon(s.icon), w + " icon '" + s.icon + "'");
                Assert.IsFalse(string.IsNullOrEmpty(s.title) || s.title.Length > 26, w + " title length");
                Assert.IsFalse(string.IsNullOrEmpty(s.desc) || s.desc.Length > 90, w + " desc length");
                if (s.secret) Assert.IsFalse(string.IsNullOrEmpty(s.hint), w + " is secret but has no hint");
                career.RewardsOf(s, rewards);
                Assert.Greater(rewards.Count, 0, w + " rewards nothing");
            }
            // Within a chapter and statistic, targets climb.
            foreach (string stat in CareerStats.Totals)
            {
                double last = 0;
                foreach (StampDef s in data.Stamps) if (s.stat == stat) { Assert.Greater(s.amount, last, "stamps on " + stat + " should be in rising order"); last = s.amount; }
            }
            foreach (VariantDef v in data.Variants) if (!string.IsNullOrEmpty(v.earn)) Assert.IsNotNull(data.Stamp(v.earn), "colour scheme '" + v.id + "' earned by unknown stamp '" + v.earn + "'");
            foreach (ThemeDef t in data.Themes) if (!string.IsNullOrEmpty(t.earn)) Assert.IsNotNull(data.Stamp(t.earn), "theme '" + t.id + "' earned by unknown stamp '" + t.earn + "'");
            foreach (PathStyleDef p in data.Paths) if (!string.IsNullOrEmpty(p.earn)) Assert.IsNotNull(data.Stamp(p.earn), "path '" + p.id + "' earned by unknown stamp '" + p.earn + "'");
            Assert.IsTrue(string.IsNullOrEmpty(data.Variants[0].earn) && string.IsNullOrEmpty(data.Themes[0].earn) && string.IsNullOrEmpty(data.Paths[0].earn), "defaults must be free");
            foreach (VariantDef v in data.Variants) Assert.IsFalse(v.id.StartsWith(GameData.CustomPrefix) && !v.custom, "authored scheme id '" + v.id + "' collides with Colour Studio ids");
        }

        [Test]
        public void DailyContentIsWellFormed()
        {
            GameData data = TestData.Fresh();
            var ids = new HashSet<string>();
            var level1Stats = new HashSet<string>();
            foreach (DailyDef d in data.Daily)
            {
                string w = "daily task '" + d.id + "'";
                Assert.IsTrue(ids.Add(d.id), "duplicate " + w);
                Assert.IsTrue(CareerStats.IsTotal(d.stat), w + " must measure a running total, not '" + d.stat + "'");
                Assert.IsTrue(d.text != null && d.text.Contains("{0}"), w + " text needs {0}");
                Assert.LessOrEqual(DailyPlan.Describe(d, DailyPlan.TargetFor(d, 20)).Length, 48, w + " text too long");
                Assert.IsTrue(ContentTests.IsIcon(d.icon), w + " icon '" + d.icon + "'");
                Assert.Greater(d.amount, 0f, w);
                Assert.Greater(Career.TaskCash(d, 1), 0, w + " pays nothing");
                if (d.minLevel <= 1) level1Stats.Add(d.stat);
            }
            Assert.GreaterOrEqual(level1Stats.Count, Career.TasksPerDay + 2, "a new player needs variety too");
        }
    }
}
