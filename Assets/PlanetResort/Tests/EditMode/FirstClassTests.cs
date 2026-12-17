using System;
using System.Collections.Generic;
using NUnit.Framework;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>What the free game includes, what First Class adds, and that nothing a player has is ever taken away.</summary>
    public class FirstClassTests
    {
        static GameData D => TestData.Data;

        [TearDown] public void ResetEdition() { FirstClass.Edition = false; }

        static SaveGame Free() => new SaveGame();

        static SaveGame Paid()
        {
            var g = new SaveGame();
            FirstClass.Grant(g);
            return g;
        }

        [Test]
        public void FreePlanetsExistAndAreTheFirstBaseGamePlanets()
        {
            var baseGame = new List<PlanetDef>();
            foreach (PlanetDef p in D.Planets) if (string.IsNullOrEmpty(p.pack)) baseGame.Add(p);
            baseGame.Sort((a, b) => a.unlock.CompareTo(b.unlock));
            Assert.AreEqual(6, FirstClass.FreePlanets.Length, "the free game has six planets");
            for (int i = 0; i < FirstClass.FreePlanets.Length; i++)
                Assert.AreEqual(baseGame[i].id, FirstClass.FreePlanets[i], "free planets must be the first ones a player reaches");
            Assert.Greater(baseGame.Count, FirstClass.FreePlanets.Length, "First Class must add base-game planets");
            Assert.IsTrue(FirstClass.IsFreePlanet(D.Planets[0].id), "the starting planet must be free");
        }

        [Test]
        public void FreeGameGatesPlanetsByFirstClassOrExpansion()
        {
            SaveGame g = Free();
            int firstClass = 0, expansion = 0;
            foreach (PlanetDef p in D.Planets)
            {
                PlanetGate gate = FirstClass.Gate(g, p);
                if (FirstClass.IsFreePlanet(p.id)) Assert.AreEqual(PlanetGate.Open, gate, p.id);
                else if (!string.IsNullOrEmpty(p.pack)) { Assert.AreEqual(PlanetGate.Expansion, gate, p.id); expansion++; }
                else { Assert.AreEqual(PlanetGate.FirstClass, gate, p.id); firstClass++; }
            }
            Assert.Greater(firstClass, 0); Assert.Greater(expansion, 0);
        }

        [Test]
        public void FirstClassOpensEveryPlanetAndEveryPack()
        {
            SaveGame g = Paid();
            foreach (PlanetDef p in D.Planets) Assert.AreEqual(PlanetGate.Open, FirstClass.Gate(g, p), p.id);
            foreach (VariantDef v in D.Variants) Assert.IsTrue(FirstClass.OwnsPack(g, v.pack), "variant " + v.id);
            foreach (ThemeDef t in D.Themes) Assert.IsTrue(FirstClass.OwnsPack(g, t.pack), "theme " + t.id);
            foreach (PlanetDef p in D.Planets) Assert.IsTrue(FirstClass.OwnsPack(g, p.pack), "planet " + p.id);
            Assert.IsTrue(FirstClass.SandboxOpen(g));
            foreach (PlanetDef p in D.Planets) Assert.IsTrue(FirstClass.SandboxPlanetOpen(g, p), "sandbox " + p.id);
        }

        [Test]
        public void ExpansionBoughtAloneOpensOnlyItsPlanets()
        {
            SaveGame g = Free();
            g.Grant("frontier");
            foreach (PlanetDef p in D.Planets)
            {
                PlanetGate gate = FirstClass.Gate(g, p);
                if (p.pack == "frontier" || FirstClass.IsFreePlanet(p.id)) Assert.AreEqual(PlanetGate.Open, gate, p.id);
                else Assert.AreEqual(PlanetGate.FirstClass, gate, p.id);
            }
            Assert.IsFalse(FirstClass.SandboxOpen(g), "an expansion is not the full game");
        }

        [Test]
        public void ThePlanetsAPlayerAlreadyHasAreNeverTakenAway()
        {
            SaveGame g = Free();
            PlanetDef locked = Array.Find(D.Planets, p => FirstClass.Gate(g, p) == PlanetGate.FirstClass);
            Assert.IsNotNull(locked);
            g.UnlockPlanet(locked.id);
            Assert.AreEqual(PlanetGate.Open, FirstClass.Gate(g, locked));

            Assert.IsFalse(FirstClass.SandboxOpen(g));
            g.Put(new PlanetSave { planetId = D.Planets[0].id, sandbox = true });
            Assert.IsTrue(FirstClass.SandboxOpen(g), "an existing sandbox resort stays playable");
            Assert.IsTrue(FirstClass.SandboxPlanetOpen(g, D.Planets[0]));
            Assert.IsFalse(FirstClass.SandboxPlanetOpen(g, D.Planets[1]), "but new sandbox resorts need First Class");
        }

        [Test]
        public void FirstClassHasItsOwnCollection()
        {
            int variants = 0, themes = 0;
            foreach (VariantDef v in D.Variants) if (v.pack == FirstClass.Pack) variants++;
            foreach (ThemeDef t in D.Themes) if (t.pack == FirstClass.Pack) themes++;
            Assert.GreaterOrEqual(variants, 3, "First Class colour schemes");
            Assert.GreaterOrEqual(themes, 1, "First Class theme");

            SaveGame g = Free();
            g.Grant("neon_nights"); g.Grant("crystal_coast"); g.Grant("frontier"); g.adsRemoved = true;
            Assert.IsFalse(FirstClass.OwnsPack(g, FirstClass.Pack), "the collection comes only with First Class");
            Assert.IsTrue(FirstClass.OwnsPack(Paid(), FirstClass.Pack));
        }

        [Test]
        public void AdvertsEndWithFirstClassOrTheSupporterPass()
        {
            Assert.IsFalse(FirstClass.AdsRemoved(Free()));
            Assert.IsTrue(FirstClass.AdsRemoved(Paid()));
            var supporter = Free(); supporter.adsRemoved = true;
            Assert.IsTrue(FirstClass.AdsRemoved(supporter));
            Assert.IsFalse(FirstClass.Has(supporter), "the Supporter Pass is not the full game");
        }

        [Test]
        public void SpeedCycleAddsFiveTimesForFirstClass()
        {
            SaveGame free = Free(), paid = Paid();
            int s = 0; var seen = new List<int>();
            for (int i = 0; i < 5; i++) { s = FirstClass.NextSpeed(s, free); seen.Add(s); }
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 0, 1 }, seen);
            s = 0; seen.Clear();
            for (int i = 0; i < 6; i++) { s = FirstClass.NextSpeed(s, paid); seen.Add(s); }
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 5, 0, 1 }, seen);
            Assert.AreEqual(0, FirstClass.NextSpeed(5, free), "a speed above the free top pauses rather than sticking");
        }

        [Test]
        public void TurboSpeedAdvancesTheSimulationFiveTimesAsFast()
        {
            using (var r = new TestResort())
            {
                ResortSim sim = r.Sim;
                sim.Clock.Speed = FirstClass.MaxSpeed;
                double t0 = sim.Clock.Time;
                for (int i = 0; i < 40; i++) sim.Tick(0.05f);
                Assert.AreEqual(40 * 0.05 * FirstClass.MaxSpeed, sim.Clock.Time - t0, 1e-3);
                double t1 = sim.Clock.Time;
                sim.Tick(5f); // a long hitch is capped, so turbo never fast-forwards a stall
                Assert.AreEqual(0.5 * FirstClass.MaxSpeed, sim.Clock.Time - t1, 1e-3);
            }
        }

        [Test]
        public void WelcomeBackEarningsCoverEightHoursWithFirstClass()
        {
            // A real working resort: offline pay follows its operating rate and the guests' spending ceiling.
            using (var r = new TestResort(level: 2))
            {
                r.Build(14);
                r.RunDays(1f);
                ResortSim sim = r.Sim;
                double tenHours = 10 * 3600;
                double before = sim.Economy.Money;

                float rateFree = sim.OfflineRate;
                Assert.Greater(rateFree, 0f, "a working resort earns while away");
                int free = sim.ApplyOffline(tenHours, FirstClass.OfflineCapSeconds(Free()));
                float ratePaid = sim.OfflineRate;
                int paid = sim.ApplyOffline(tenHours, FirstClass.OfflineCapSeconds(Paid()));
                float rateDefault = sim.OfflineRate;
                int byDefault = sim.ApplyOffline(tenHours);

                Assert.AreEqual((int)(FirstClass.FreeOfflineHours * 3600.0 * rateFree * ResortSim.OfflineShare), free, 1);
                Assert.AreEqual((int)(FirstClass.OfflineHours * 3600.0 * ratePaid * ResortSim.OfflineShare), paid, 1);
                Assert.AreEqual((int)(FirstClass.FreeOfflineHours * 3600.0 * rateDefault * ResortSim.OfflineShare), byDefault, 1, "the default cap is the free one");
                Assert.AreEqual(ResortSim.OfflineCapSeconds, FirstClass.FreeOfflineHours * 3600.0, "the two free caps agree");
                Assert.Greater(paid, free * 3, "First Class banks four times the hours");
                Assert.AreEqual(before + free + paid + byDefault, sim.Economy.Money, 1.0);
            }
        }

        [Test]
        public void GrantIsIdempotentAndTheGiftIsPaidOnceIntoACareerResort()
        {
            SaveGame g = Free();
            Assert.AreEqual(0, FirstClass.TakeGift(g, false), "nothing is due before buying");
            Assert.IsTrue(FirstClass.Grant(g));
            Assert.IsFalse(FirstClass.Grant(g), "restoring must not celebrate or pay twice");
            Assert.AreEqual(0, FirstClass.TakeGift(g, true), "sandbox money is unlimited: the gift waits");
            Assert.AreEqual(FirstClass.GrandOpeningGift, FirstClass.TakeGift(g, false));
            Assert.AreEqual(0, FirstClass.TakeGift(g, false));

            // A refund-then-restore (firstClass cleared, granted again) still never pays a second gift.
            g.firstClass = false;
            Assert.IsTrue(FirstClass.Grant(g));
            Assert.AreEqual(0, FirstClass.TakeGift(g, false));
        }

        [Test]
        public void FirstClassAndItsGiftSurviveASaveRoundTrip()
        {
            SaveGame g = Paid();
            Assert.IsTrue(SaveStore.TryDecode(SaveStore.Encode(g), out SaveGame back));
            Assert.IsTrue(FirstClass.Has(back));
            Assert.AreEqual(FirstClass.GrandOpeningGift, FirstClass.TakeGift(back, false));
            Assert.IsTrue(SaveStore.TryDecode(SaveStore.Encode(back), out SaveGame again));
            Assert.AreEqual(0, FirstClass.TakeGift(again, false));
        }

        [Test]
        public void PaidEditionIsFirstClassFromTheStart()
        {
            SaveGame g = Free();
            Assert.IsFalse(FirstClass.Has(g));
            FirstClass.Edition = true;
            Assert.IsTrue(FirstClass.Has(g));
            Assert.IsTrue(FirstClass.AdsRemoved(g));
            Assert.IsTrue(FirstClass.SandboxOpen(g));
            Assert.IsFalse(AdPacing.InterstitialDue(g, 10 * 3600));
        }

        [Test]
        public void InterstitialsArePacedAndOnlyForTheFreeGame()
        {
            SaveGame g = Free();
            double late = AdPacing.GraceSeconds + 1;
            Assert.IsFalse(AdPacing.InterstitialDue(g, late), "never before the tutorial is done");
            g.tutorialDone = true;
            Assert.IsFalse(AdPacing.InterstitialDue(g, AdPacing.GraceSeconds - 1), "never in the first quarter hour");
            Assert.IsTrue(AdPacing.InterstitialDue(g, late));
            AdPacing.InterstitialShown(g, late);
            Assert.IsFalse(AdPacing.InterstitialDue(g, late + AdPacing.GapSeconds - 1), "never back to back");
            Assert.IsTrue(AdPacing.InterstitialDue(g, late + AdPacing.GapSeconds));

            AdPacing.RewardedShown(g, late + AdPacing.GapSeconds);
            Assert.IsFalse(AdPacing.InterstitialDue(g, late + AdPacing.GapSeconds + 1), "a rewarded advert counts as the break");

            var supporter = Free(); supporter.tutorialDone = true; supporter.adsRemoved = true;
            var paid = Paid(); paid.tutorialDone = true;
            Assert.IsFalse(AdPacing.InterstitialDue(supporter, 10 * 3600));
            Assert.IsFalse(AdPacing.InterstitialDue(paid, 10 * 3600));
        }

        [Test]
        public void TheNudgeFollowsEveryThirdInterstitial()
        {
            SaveGame g = Free();
            var nudges = new List<bool>();
            for (int i = 1; i <= 6; i++) { AdPacing.InterstitialShown(g, i * 1000); nudges.Add(AdPacing.ShouldNudge(g)); }
            CollectionAssert.AreEqual(new[] { false, false, true, false, false, true }, nudges);
        }
    }
}
