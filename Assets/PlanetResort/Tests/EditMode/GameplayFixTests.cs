using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>
    /// Regression tests for gameplay rules that used to reward the wrong thing: offline earnings that compounded,
    /// windfalls counted as takings, a rating that snapped on load, undo as free demolition, and so on.
    /// </summary>
    public class GameplayFixTests
    {
        static void Log(string s) { Console.WriteLine(s); TestContext.Progress.WriteLine(s); }

        static PlanetSave Reload(PlanetSave s)
        {
            // Through the real file encoding, so anything the serializer cannot carry shows up here.
            var game = new SaveGame();
            game.Put(s);
            Assert.IsTrue(SaveStore.TryDecode(SaveStore.Encode(game), out SaveGame back));
            return back.planets[0];
        }

        // ------------------------------------------------------------------ offline earnings and the books

        [Test]
        public void WindfallsDoNotFeedTheIncomeRate()
        {
            var e = new Economy { Money = 0 };
            e.Earn(5000f, Ledger.Other);                      // a reward
            e.Earn(5000f, Ledger.Food, default, false, false); // a windfall booked elsewhere
            e.Spend(800f, Ledger.Construction);
            e.Spend(300f, Ledger.Misc);                        // event damage, buying a planet
            e.Tick(10f);
            Assert.AreEqual(0f, e.NetRate, "windfalls, construction and one-offs are not trading");
            Assert.AreEqual(0f, e.TakingsToday); Assert.AreEqual(0f, e.RunningCostToday);
            Assert.AreEqual(5000f, e.IncomeToday[Ledger.Other], "windfalls are still booked and paid");
            Assert.AreEqual(8900.0, e.Money, 1e-3);

            e.Earn(300f, Ledger.Food);
            e.Earn(200f, Ledger.Other, default, false, true); // takings that happen to land in Other (the guest pool)
            e.Spend(100f, Ledger.Wages);
            e.Tick(10f);
            Assert.AreEqual(40f, e.NetRate, 1e-3f, "(300 + 200 - 100) over 10 s");
            Assert.AreEqual(500f, e.TakingsToday); Assert.AreEqual(100f, e.RunningCostToday);
            Assert.AreEqual(20f, e.OperatingSeconds);
            Assert.AreEqual(0f, e.OperatingRate, "too little trading on the books to judge");
            e.Tick(40f);
            Assert.AreEqual(400f / 60f, e.OperatingRate, 1e-3f, "operating books cover every window, quiet ones included");

            e.EndDay();
            Assert.AreEqual(500f, e.TakingsYesterday); Assert.AreEqual(0f, e.TakingsToday);
            Assert.AreEqual(60f, e.SecondsYesterday); Assert.AreEqual(0f, e.SecondsToday);
            Assert.AreEqual(400f / 60f, e.OperatingRate, 1e-3f, "yesterday still counts");
            e.Earn(1e6f, Ledger.Other); e.Tick(60f);
            Assert.AreEqual(400f / 120f, e.OperatingRate, 1e-3f, "a huge windfall changes nothing");
        }

        [Test]
        public void OfflineEarningsAreCappedAndDoNotCompound()
        {
            PlanetSave s1;
            float operating;
            using (var r = new TestResort(level: 2))
            {
                r.Build(14);
                r.RunDays(2f);
                operating = r.Sim.Economy.OperatingRate;
                Assert.Greater(operating, 0f, "a working resort makes money");
                Assert.Less(operating, r.Sim.GuestSpendCeiling() * 0.5f, "the guest ceiling must never bind in ordinary play");
                s1 = Reload(r.Sim.ToSave());
            }

            var pays = new List<int>();
            PlanetSave s = s1;
            for (int boot = 0; boot < 3; boot++)
            {
                using (var r = new TestResort(save: s))
                {
                    if (boot == 0) Assert.AreEqual(operating, r.Sim.Economy.OperatingRate, 1e-3f, "the books survive a reload");
                    float rate = r.Sim.OfflineRate;
                    int pay = r.Sim.ApplyOffline(boot == 2 ? 60 : 7200);
                    pays.Add(pay);
                    Assert.LessOrEqual(rate, r.Sim.Economy.OperatingRate + 1e-3f, "offline pays at most the operating rate");
                    r.Run(30f);
                    Assert.Less(r.Sim.Economy.NetRate, operating * 3f + 1f, "the payout must not leak into the income rate");
                    Assert.AreEqual(operating, r.Sim.Economy.OperatingRate, operating * 0.25f, "nor into the books");
                    s = Reload(r.Sim.ToSave());
                }
            }
            Log($"operating {operating:F2}/s; offline pays: 2h {pays[0]}, 2h again {pays[1]}, 60s {pays[2]}");
            double cap = ResortSim.OfflineCapSeconds * operating * ResortSim.OfflineShare;
            Assert.LessOrEqual(pays[0], cap + 1);
            Assert.LessOrEqual(pays[1], pays[0] * 1.25 + 100, "a second visit pays about the same, it does not compound");
            Assert.LessOrEqual(pays[2], 60 * operating * ResortSim.OfflineShare * 1.25 + 50, "a minute away pays a minute's share");
        }

        [Test]
        public void OfflineEarningsFromAnOldSaveAreBounded()
        {
            PlanetSave s;
            using (var r = new TestResort(level: 2))
            {
                r.Build(14);
                r.RunDays(1f);
                s = r.Sim.ToSave();
            }
            // What an older build wrote after a few welcome-back bonuses: a wildly inflated rate and no books.
            s.netRate = 9752f; s.books = null; s.recentStars = null;
            using (var r = new TestResort(save: Reload(s)))
            {
                float ceiling = r.Sim.GuestSpendCeiling();
                Assert.Greater(ceiling, 0f);
                Assert.LessOrEqual(r.Sim.Economy.NetRate, ceiling + 1e-3f, "the restored rate is reined in");
                int pay = r.Sim.ApplyOffline(7200);
                Log($"old save: guests {r.Tourists.Population}, ceiling {ceiling:F1}/s, paid {pay} (old code: {(int)(7200 * 9752f * 0.3f)})");
                Assert.LessOrEqual(pay, ResortSim.OfflineCapSeconds * ceiling * ResortSim.OfflineShare + 1);
            }
        }

        [Test]
        public void IncomeObjectiveCountsOnlyTakings()
        {
            using (var r = new TestResort())
            {
                ResortSim sim = r.Sim;
                ObjectiveDef o = Array.Find(sim.Data.Objectives, x => x.kind == "income");
                Assert.NotNull(o, "content has an income objective");
                sim.Economy.Earn(o.amount * 3f, Ledger.Other); // rewards, event prizes, the welcome-back bonus...
                Assert.Less(sim.ObjectiveProgress(o, out int current), 1f, "windfalls are not a day's takings");
                Assert.AreEqual(0, current);
                sim.Economy.Earn(o.amount * 0.6f, Ledger.Food);
                sim.Economy.Earn(o.amount * 0.4f, Ledger.Stay);
                Assert.AreEqual(1f, sim.ObjectiveProgress(o, out current));
                Assert.AreEqual(o.amount, current);
                // Yesterday's takings still count after the day rolls over, and survive a reload.
                sim.Economy.EndDay();
                Assert.AreEqual(1f, sim.ObjectiveProgress(o, out _));
                using (var back = new TestResort(save: Reload(sim.ToSave())))
                    Assert.AreEqual(1f, back.Sim.ObjectiveProgress(o, out _), "takings survive a reload");
            }
        }

        // ------------------------------------------------------------------ rating

        [Test]
        public void RatingCarriesOnExactlyAfterLoading()
        {
            using (var r = new TestResort(level: 2))
            {
                r.Build(14);
                r.RunDays(0.5f);
                Progression live = r.Sim.Progress;
                // A full window of mixed reviews, so the average is nowhere near a whole star.
                for (int i = 0; i < Progression.RatingWindow + 7; i++) live.AddReview(new Review { stars = i % 4 == 0 ? 2 : i % 5 == 0 ? 5 : 4 });
                Assert.AreNotEqual(Mathf.Round(live.Rating), live.Rating);
                using (var back = new TestResort(save: Reload(r.Sim.ToSave())))
                {
                    Progression loaded = back.Sim.Progress;
                    Assert.AreEqual(live.Rating, loaded.Rating, 1e-5f);
                    Assert.AreEqual(live.RatingCount, loaded.RatingCount);
                    foreach (int stars in new[] { 4, 1, 5, 3, 4, 2 })
                    {
                        live.AddReview(new Review { stars = stars });
                        loaded.AddReview(new Review { stars = stars });
                        Assert.AreEqual(live.Rating, loaded.Rating, 1e-5f, "the loaded rating moves exactly like the live one");
                    }
                }
            }
        }

        [Test]
        public void RatingFromAnOldSaveKeepsItsAverage()
        {
            foreach (float rating in new[] { 1f, 2.5f, 3.03f, 3.45f, 3.6f, 4.15f, 4.45f, 4.98f, 5f })
                foreach (int count in new[] { 1, 7, 59, 60, 500 })
                {
                    var p = new Progression(TestData.Data);
                    p.RestoreRating(rating, count);
                    Assert.AreEqual(rating, p.Rating, 1e-6f, "the saved rating shows unchanged");
                    Assert.AreEqual(count, p.RatingCount);
                    int n = Mathf.Min(count, Progression.RatingWindow);
                    int[] window = p.RecentStars();
                    Assert.AreEqual(n, window.Length);
                    float mean = 0f; foreach (int s in window) { Assert.IsTrue(s >= 1 && s <= 5); mean += s; }
                    mean /= n;
                    Assert.AreEqual(rating, mean, 0.5f / n + 1e-4f, "rebuilt reviews average to the saved rating");

                    // One more review moves it the way it would have moved before the reload.
                    p.AddReview(new Review { stars = 4 });
                    float expected = (rating * n + 4f - (n == Progression.RatingWindow ? window[0] : 0f)) / Mathf.Min(n + 1, Progression.RatingWindow);
                    Assert.AreEqual(expected, p.Rating, 0.5f / n + 0.02f, $"rating {rating} x{count}");
                }
            // A saved 4.45 used to come back as 4.0 after one 4-star review (it was rebuilt from 30 whole stars).
            var q = new Progression(TestData.Data);
            q.RestoreRating(4.45f, 500);
            q.AddReview(new Review { stars = 4 });
            Assert.Greater(q.Rating, 4.4f);
            q.RestoreRating(0f, 0);
            Assert.AreEqual(0f, q.Rating); Assert.AreEqual(0, q.RecentStars().Length);
        }

        // ------------------------------------------------------------------ loading on small devices

        [Test]
        public void LoadingRespectsTheDeviceGuestCap()
        {
            PlanetSave s;
            using (var r = new TestResort(level: 3)) { r.Build(30); r.Run(5f); s = r.Sim.ToSave(); }
            s.guests = 2500;
            GameData data = TestData.Data;
            var sim = new ResortSim(data, data.Planets[0], Reload(s), false, 4096, simCap: 1200);
            try
            {
                Assert.AreEqual(1200, sim.Tourists.SimCap);
                Assert.LessOrEqual(sim.Tourists.Count, 1200, "a low-end phone never simulates more guests than its cap");
                Assert.AreEqual(2500, sim.Tourists.Population, "the rest wait in the statistical pool");
                Assert.AreEqual(1300, sim.Tourists.AbstractGuests);
            }
            finally { sim.Dispose(); }

            // Without a cap (or with the old constructor) everything still loads individually.
            var full = new ResortSim(data, data.Planets[0], Reload(s), false, 4096);
            try { Assert.AreEqual(2500, full.Tourists.Count); Assert.AreEqual(4096, full.Tourists.SimCap); }
            finally { full.Dispose(); }
        }

        // ------------------------------------------------------------------ placement

        [Test]
        public void SnappingNeverMakesAUsableSpotUnusable()
        {
            using (var r = new TestResort(level: 6))
            {
                r.Build(60);
                var rng = new Rng(99u);
                int tried = 0, freeOk = 0, snapBad = 0, rescued = 0, snappedKept = 0;
                var defs = new List<BuildingDef>();
                foreach (BuildingDef d in r.Data.Buildings) if (!d.wild && !d.IsDeco && !d.water && d.unlock <= 6) defs.Add(d);
                var a = new PlacementResult(); var b = new PlacementResult();
                foreach (Placed p in new List<Placed>(r.World.Items))
                {
                    if (p.def.IsDeco) continue;
                    for (int k = 0; k < 40; k++)
                    {
                        BuildingDef d = defs[rng.Range(0, defs.Count)];
                        float ang = rng.Range(0f, 6.283f), dist = p.def.BoundRadius + d.BoundRadius + rng.Range(-0.3f, 1.8f);
                        Vector3 at = SphereMath.Offset(p.dir, ang, 0f, dist, r.World.Radius);
                        float yaw = rng.Range(0f, 6.283f);
                        Placement.Solve(r.World, d, at, yaw, SnapOptions.Free, 0, a);
                        Placement.Solve(r.World, d, at, yaw, SnapOptions.Assist, 0, b);
                        tried++;
                        bool snapped = b.snappedAngle || b.snappedToNeighbour || b.snappedToPath;
                        if (a.valid)
                        {
                            freeOk++;
                            if (!b.valid) snapBad++;
                            if (b.valid && !snapped)
                            {
                                MathTests.AssertVec(a.dir, b.dir, 1e-6f, "fallback places exactly where pointed");
                                Assert.AreEqual(a.yaw, b.yaw, 1e-5f);
                                Assert.IsFalse(b.hasGuide, "no alignment guide for a pose that was not snapped");
                            }
                        }
                        else if (b.valid) rescued++;
                        if (b.valid && snapped) snappedKept++;
                        // Whatever was chosen, the result describes the pose it reports.
                        var check = new PlacementResult { dir = b.dir, yaw = b.yaw };
                        Placement.Validate(r.World, d, check, 0);
                        Assert.AreEqual(check.valid, b.valid); Assert.AreEqual(check.issue, b.issue); Assert.AreSame(check.blocker, b.blocker);
                    }
                }
                Log($"poses {tried}: free-valid {freeOk}, snapping turned {snapBad} invalid, rescued {rescued}, snapped and valid {snappedKept}");
                Assert.Greater(freeOk, 20, "the probe should find usable spots");
                Assert.AreEqual(0, snapBad, "snapping must never turn a usable spot red");
                Assert.Greater(snappedKept, 0, "snapping still helps where it can");
            }
        }

        // ------------------------------------------------------------------ alerts

        [Test]
        public void NeedAlertsOpenATabWithSomethingToBuild()
        {
            GameData data = TestData.Data;
            using (var r = new TestResort())
            {
                ResortSim sim = r.Sim;
                for (int level = 1; level <= 20; level++)
                {
                    sim.Progress.Level = level;
                    for (int k = 0; k < Need.Count; k++)
                    {
                        string cat = AlertCenter.CategoryFor(sim, k);
                        Assert.IsFalse(string.IsNullOrEmpty(cat), "need " + k);
                        bool anyUnlocked = false, inTab = false; int firstUnlock = int.MaxValue;
                        foreach (BuildingDef d in data.Buildings)
                        {
                            if (d.wild || d.IsDeco || d.IsPort || d.needIndex != k || d.capacity <= 0 || !sim.Offers(d)) continue;
                            firstUnlock = Mathf.Min(firstUnlock, d.unlock);
                            if (!sim.IsUnlocked(d)) continue;
                            anyUnlocked = true;
                            if (d.cat == cat) inTab = true;
                        }
                        if (anyUnlocked) Assert.IsTrue(inTab, $"level {level}: the '{Need.Names[k]}' alert opens '{cat}', where nothing that helps can be built yet");
                        else
                        {
                            bool soonest = false;
                            foreach (BuildingDef d in data.Buildings) if (!d.wild && d.needIndex == k && d.cat == cat && d.unlock == firstUnlock && sim.Offers(d)) soonest = true;
                            Assert.IsTrue(soonest, $"level {level}: '{Need.Names[k]}' should open the tab of whatever unlocks first");
                        }
                    }
                }
                sim.Progress.Level = 1;
                Assert.AreEqual("pool", AlertCenter.CategoryFor(sim, Need.Relax), "at level 1 a pool is the answer, not a locked spa");
                Assert.AreEqual("stay", AlertCenter.CategoryFor(sim, Need.Rest));
                Assert.AreEqual("food", AlertCenter.CategoryFor(sim, Need.Food));
                sim.Progress.Level = 2;
                Assert.AreEqual("ride", AlertCenter.CategoryFor(sim, Need.Fun), "daytime boredom is cured by an attraction, not a night bar");
            }

            // The real alert carries it: after the tutorial build, guests soon want to unwind.
            using (var r = new TestResort())
            {
                r.Place(r.Cheapest("port"), false);
                r.Place(r.Cheapest("stay"), false);
                r.Place(r.AvailableForNeed(Need.Food)[0], false);
                r.ConnectToPort(4);
                Alert relax = null;
                for (int minute = 0; minute < 30 && relax == null; minute++)
                {
                    r.Run(60f);
                    relax = r.Sim.Alerts.Active.Find(a => a.id == "need" + Need.Relax);
                }
                Assert.NotNull(relax, "expected guests to want somewhere to relax");
                Assert.AreEqual("pool", relax.buildCat, "the alert's build button opens a tab with something to build");
            }
        }

        // ------------------------------------------------------------------ undo

        [Test]
        public void UndoExpiresAndKeepsMoneySymmetric()
        {
            using (var r = new TestResort(level: 3))
            {
                ResortSim sim = r.Sim;
                sim.Progress.ObjectiveIndex = sim.Data.Objectives.Length; // no objective rewards in the way (see below)
                r.Place(r.Cheapest("port"), true);
                BuildingDef def = r.Cheapest("stay");
                sim.Economy.Money = 50000;
                double start = sim.Economy.Money;
                Placed p = r.Place(def, false);
                Assert.NotNull(p);
                Assert.AreEqual(start - def.cost, sim.Economy.Money, 1e-3);

                // A quick change of mind is free.
                r.Run(BuildHistory.Window * 0.5f);
                double before = sim.Economy.Money;
                Assert.IsTrue(sim.History.CanUndo);
                Assert.Greater(sim.History.UndoTimeLeft, 0f);
                Assert.NotNull(sim.History.Undo());
                Assert.AreEqual(before + def.cost, sim.Economy.Money, 1e-3, "undo refunds what was charged");
                Assert.IsTrue(sim.History.CanRedo);
                Assert.NotNull(sim.History.Redo());
                Assert.AreEqual(before, sim.Economy.Money, 1e-3, "redo charges exactly the same again");

                // Later the building is settled: only demolishing gets (part of) the money back.
                r.Run(BuildHistory.Window + 1f);
                before = sim.Economy.Money;
                Assert.IsFalse(sim.History.CanUndo, "history expires");
                Assert.AreEqual("", sim.History.UndoLabel);
                Assert.IsNull(sim.History.Undo());
                Assert.AreEqual(before, sim.Economy.Money, "no late full refund");
                Assert.NotNull(sim.World.Get(p.uid), "and nothing was removed");

                // An undone action can be redone only while it is fresh as well.
                Placed q = r.Place(def, true);
                Assert.NotNull(sim.History.Undo());
                r.Run(BuildHistory.Window + 1f);
                Assert.IsFalse(sim.History.CanRedo);
                Assert.IsNull(sim.History.Redo());
                Assert.IsNull(sim.World.Get(q.uid));

                // Paused, the clock stops and so does the window.
                r.Place(def, true);
                sim.Clock.Speed = 0;
                for (int i = 0; i < 1000; i++) sim.Tick(0.5f);
                Assert.IsTrue(sim.History.CanUndo, "a paused game does not run out the undo window");
                sim.Clock.Speed = 1;
            }
        }

        [Test]
        public void UndoCannotFarmRewardsOrOutliveTheDay()
        {
            using (var r = new TestResort())
            {
                ResortSim sim = r.Sim;
                Assert.AreEqual("buildCat", sim.Progress.CurrentObjective.kind);
                Assert.AreEqual("port", sim.Progress.CurrentObjective.target);
                double before = sim.Economy.Money;
                BuildingDef pad = r.Cheapest("port");
                Assert.NotNull(r.Place(pad, false));
                int objective = sim.Progress.ObjectiveIndex;
                r.Run(3f); // objectives are checked every 1.5 s
                Assert.AreEqual(objective + 1, sim.Progress.ObjectiveIndex, "building the pad completes the objective");
                Assert.IsFalse(sim.History.CanUndo, "once the reward is paid the pad cannot be undone for a full refund");
                Assert.Greater(sim.Economy.Money, before - pad.cost, "the reward was paid");

                // Building work is settled at the end of the day, even if it was a moment ago.
                BuildingDef deco = null;
                foreach (BuildingDef d in sim.Data.Buildings) if (!d.wild && d.IsDeco && d.unlock <= 1) { deco = d; break; }
                r.Run(GameClock.DayLength - (float)(sim.Clock.Time % GameClock.DayLength) - 5f);
                Assert.NotNull(r.Place(deco, true));
                Assert.IsTrue(sim.History.CanUndo);
                r.Run(10f);
                Assert.IsFalse(sim.History.CanUndo, "a new day settles yesterday's building work");
            }

            // The sandbox has no money to protect: its history never expires.
            using (var sandbox = new TestResort(sandbox: true))
            {
                sandbox.Place(sandbox.Cheapest("port"), true);
                sandbox.RunDays(1.2f);
                Assert.IsTrue(sandbox.Sim.History.CanUndo);
            }
        }

        // ------------------------------------------------------------------ objectives

        [Test]
        public void FunAndRelaxationObjectivesComeEarly()
        {
            ObjectiveDef[] all = TestData.Data.Objectives;
            int ride = Array.FindIndex(all, o => o.kind == "buildCat" && o.target == "ride");
            int pool = Array.FindIndex(all, o => o.kind == "buildCat" && o.target == "pool");
            int guests = Array.FindIndex(all, o => o.kind == "guests");
            Assert.IsTrue(ride > 0 && pool > 0 && guests > 0);
            // Right after the tutorial's opening, before boredom sets in (fun needs fall fastest).
            Assert.LessOrEqual(ride, guests + 2, "an attraction is asked for straight after the opening");
            Assert.LessOrEqual(pool, guests + 2, "and somewhere to relax");
            // 4.2 stars needs happier guests than the 78% happiness goal: ask for it afterwards.
            int happy78 = Array.FindIndex(all, o => o.kind == "happiness" && o.amount >= 78);
            int rating42 = Array.FindIndex(all, o => o.kind == "rating" && o.amount == 42);
            Assert.Greater(rating42, happy78);
        }

        [Test]
        public void ObjectiveProgressSurvivesReorderingTheList()
        {
            GameData data = TestData.Data;
            PlanetSave fresh;
            using (var r = new TestResort()) fresh = r.Sim.ToSave();
            int completedEvents = 0;
            // Older saves stored only an index into the list as it was then (SaveMigration.ObjectiveOrderV1).
            string[] v1 = SaveMigration.ObjectiveOrderV1;
            CollectionAssert.AllItemsAreUnique(v1);
            for (int k = 0; k <= v1.Length; k++)
            {
                fresh.objective = k; fresh.objectivesDone = null;
                using (var r = new TestResort(save: Reload(fresh)))
                {
                    Progression p = r.Sim.Progress;
                    var done = new HashSet<string>();
                    for (int i = 0; i < k; i++) done.Add(v1[i]);
                    for (int i = 0; i < data.Objectives.Length; i++)
                        Assert.AreEqual(done.Contains(data.Objectives[i].id), p.IsObjectiveDone(i), $"old index {k}: '{data.Objectives[i].id}'");
                    // The player carries on with the first objective not yet done: none skipped, none repeated.
                    int first = Array.FindIndex(data.Objectives, o => !done.Contains(o.id));
                    Assert.AreEqual(first < 0 ? data.Objectives.Length : first, p.ObjectiveIndex, $"old index {k}");
                    CollectionAssert.AreEquivalent(done, p.ObjectivesDone(), "saved back by id");

                    // Working through the rest never asks for (or pays for) one already done.
                    p.ObjectiveDone += o => { completedEvents++; Assert.IsFalse(done.Contains(o.id), $"old index {k}: '{o.id}' completed twice"); };
                    int guard = 0;
                    while (p.CurrentObjective != null && guard++ < 100) p.CompleteObjective();
                    Assert.AreEqual(data.Objectives.Length, p.ObjectivesDone().Length);
                }
            }
            Assert.Greater(completedEvents, 0);

            // New saves round-trip by id.
            using (var r = new TestResort())
            {
                r.Sim.Progress.CompleteObjective(); r.Sim.Progress.CompleteObjective();
                PlanetSave s = Reload(r.Sim.ToSave());
                Assert.AreEqual(2, s.objectivesDone.Length);
                using (var back = new TestResort(save: s)) Assert.AreEqual(2, back.Sim.Progress.ObjectiveIndex);
            }
        }

        // ------------------------------------------------------------------ guests

        [Test]
        public void ARoughNightIsPaidForOnce()
        {
            using (var r = new TestResort())
            {
                ResortSim sim = r.Sim;
                Assert.NotNull(r.Place(r.Cheapest("port")));
                Assert.NotNull(r.Place(r.AvailableForNeed(Need.Food)[0]));
                // Day trippers arrive, then night falls with nowhere to sleep.
                r.RunDays(0.2f);
                for (int guard = 0; guard < 4000 && !sim.Clock.IsNight(sim.ResortCentre); guard++) r.Run(1f);
                Assert.IsTrue(sim.Clock.IsNight(sim.ResortCentre));
                TouristSim t = r.Tourists;
                Assert.Greater(t.Count, 3, "need some guests out at night");

                var id = new int[t.HighWater]; var stay = new float[t.HighWater];
                for (int i = 0; i < t.HighWater; i++) if (t.State[i] != TState.Free) { id[i] = t.Id[i]; stay[i] = t.Stay[i]; }
                const float span = 200f; // under the cooldown: at most one rough night each
                Assert.Less(span, TouristSim.RoughNightCooldown);
                r.Run(span);
                int tracked = 0; float worst = 0f;
                for (int i = 0; i < id.Length; i++)
                {
                    if (id[i] == 0 || t.State[i] == TState.Free || t.Id[i] != id[i]) continue;
                    tracked++;
                    float lost = stay[i] - t.Stay[i];
                    worst = Mathf.Max(worst, lost);
                    // Each simulated step costs at most dt of stay (4x dt on the far side, still dt overall).
                    Assert.LessOrEqual(lost, span + GameClock.DayLength * 0.25f + 2f, $"guest {id[i]} paid for more than one rough night");
                }
                Assert.Greater(tracked, 0, "a night without beds sent every guest home early");
                Log($"no beds at night: {tracked} guests tracked over {span}s, most holiday lost {worst:F0}s, happiness {t.AvgHappy:F0}");
                Assert.Greater(sim.Alerts.Active.FindIndex(a => a.id == "need" + Need.Rest), -1, "the player is still told to build beds");
            }
        }
    }
}
