using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>
    /// The longer-term goals: planet stars, the end-of-season Resort Awards, the board's optional challenges,
    /// unlocks that carry over between planets and story events that pass quietly when ignored.
    /// </summary>
    public class GoalsTests
    {
        static readonly string[] AwardStats = { "rating", "happy", "served", "profit", "deco", "events", "improved", "clean", "queue", "overall" };

        // ------------------------------------------------------------------ content

        [Test]
        public void GoalsContentIsWellFormed()
        {
            GameData data = TestData.Fresh();
            var ids = new HashSet<string>();
            bool booby = false, overall = false;
            Assert.GreaterOrEqual(data.Awards.Length, 6, "a ceremony worth watching");
            foreach (AwardDef a in data.Awards)
            {
                string w = "award '" + a.id + "'";
                Assert.IsTrue(ids.Add(a.id), "duplicate " + w);
                Assert.Contains(a.stat, AwardStats, w + " stat");
                Assert.IsTrue(ContentTests.IsIcon(a.icon), w + " icon '" + a.icon + "'");
                Assert.IsFalse(string.IsNullOrEmpty(a.title) || a.title.Length > 28, w + " title length");
                Assert.IsFalse(string.IsNullOrEmpty(a.win), w + " needs a winning line");
                if (!a.booby) Assert.IsFalse(string.IsNullOrEmpty(a.lose), w + " needs a losing line");
                Assert.LessOrEqual((a.win ?? "").Length, 130, w + " win line too long");
                Assert.LessOrEqual((a.lose ?? "").Length, 130, w + " lose line too long");
                Assert.Greater(SeasonAwards.Target(a, 1), 0.0, w + " target");
                Assert.GreaterOrEqual(SeasonAwards.Target(a, 20), SeasonAwards.Target(a, 1), w + " gets easier with level");
                booby |= a.booby; overall |= a.stat == "overall";
            }
            Assert.IsTrue(booby, "no booby prize");
            Assert.IsTrue(overall, "no overall award");
            Assert.GreaterOrEqual(new HashSet<string>(data.Rivals).Count, 6, "too few rival resorts");

            ids.Clear();
            Assert.GreaterOrEqual(data.Challenges.Length, 6, "variety of challenges");
            foreach (ChallengeDef c in data.Challenges)
            {
                string w = "challenge '" + c.id + "'";
                Assert.IsTrue(ids.Add(c.id), "duplicate " + w);
                Assert.IsTrue(ResortSim.IsMeasure(c.kind), w + " kind '" + c.kind + "'");
                Assert.IsTrue(c.text != null && c.text.Contains("{0}"), w + " text needs {0}");
                Assert.IsTrue(ContentTests.IsIcon(c.icon), w + " icon '" + c.icon + "'");
                Assert.Greater(c.days, 0f, w + " days");
                Assert.GreaterOrEqual(c.minLevel, 2, w + " should not appear while the player is learning the ropes");
                Assert.LessOrEqual(ChallengeBoard.Describe(c, ChallengeBoard.TargetFor(c, 20)).Length, 64, w + " text too long");
                Assert.Greater(ChallengeBoard.TargetFor(c, c.minLevel), 0, w + " target");
                Assert.Greater(ChallengeBoard.CashFor(c, c.minLevel), 0, w + " pays nothing");
                if (c.kind == "buildCat") Assert.IsNotNull(TestResort.AnyBuilding(data, b => b.cat == c.target), w + " category");
                if (c.kind == "build") Assert.IsNotNull(data.Building(c.target), w + " building");
                if (c.kind == "build") Assert.IsFalse(data.Building(c.target).IsLocal, w + ": challenges run on every planet, so they cannot ask for a local speciality");
            }

            foreach (PlanetDef p in data.Planets)
            {
                ObjectiveDef[] goals = data.GoalsFor(p.id);
                Assert.AreEqual(3, goals.Length, p.id + " needs three star goals");
                int lastReward = 0;
                foreach (ObjectiveDef g in goals)
                {
                    string w = p.id + " goal '" + g.id + "'";
                    Assert.IsTrue(ResortSim.IsMeasure(g.kind), w + " kind '" + g.kind + "'");
                    Assert.Greater(g.amount, 0, w + " amount");
                    Assert.Greater(g.reward, lastReward, w + " rewards should climb");
                    lastReward = g.reward;
                    Assert.IsFalse(string.IsNullOrEmpty(g.title) || g.title.Length > 26, w + " title length");
                    Assert.IsFalse(string.IsNullOrEmpty(g.desc) || g.desc.Length > 70, w + " desc length");
                    if (g.kind == "buildCat") Assert.IsNotNull(TestResort.AnyBuilding(data, b => b.cat == g.target), w + " category");
                    if (g.kind == "rating") Assert.LessOrEqual(g.amount, 50, w + " rating is stars x 10");
                    if (g.kind == "happiness") Assert.LessOrEqual(g.amount, 100, w + " happiness is a percentage");
                }
            }
        }

        // ------------------------------------------------------------------ planet stars

        static GameData WithEasyStars(out PlanetDef planet)
        {
            GameData data = TestData.Fresh();
            planet = data.Planets[0];
            data.StarGoals = new[]
            {
                new PlanetGoals
                {
                    planet = planet.id,
                    goals = new[]
                    {
                        new ObjectiveDef { id = "s1", title = "Two flowers", kind = "deco", amount = 2, reward = 1000, xp = 5 },
                        new ObjectiveDef { id = "s2", title = "Level 30", kind = "level", amount = 30, reward = 2000, xp = 5 },
                        new ObjectiveDef { id = "s3", title = "Three flowers", kind = "deco", amount = 3, reward = 3000, xp = 5 },
                    }
                }
            };
            return data;
        }

        [Test]
        public void StarsAreEarnedOncePaidAndKept()
        {
            GameData data = WithEasyStars(out PlanetDef planet);
            PlanetSave save;
            using (var r = new TestResort(level: 3, data: data, planet: planet))
            {
                var earned = new List<int>();
                r.Sim.Stars.Earned += (i, g) => earned.Add(i);
                Assert.AreEqual(3, r.Sim.Stars.Goals.Length);
                Assert.AreEqual(0, r.Sim.Stars.Count);
                Assert.Greater(r.Decorate(3), 2, "could not place decorations");
                double money = r.Sim.Economy.Money;
                r.Run(4f);
                CollectionAssert.AreEquivalent(new[] { 0, 2 }, earned);
                Assert.IsTrue(r.Sim.Stars.Has(0) && !r.Sim.Stars.Has(1) && r.Sim.Stars.Has(2));
                Assert.GreaterOrEqual(r.Sim.Economy.Money - money, 4000.0 - 50.0, "star rewards paid (less a moment of running costs)");
                r.Run(4f);
                Assert.AreEqual(2, earned.Count, "each star is earned once");
                Assert.Greater(r.Sim.Stars.Progress(1, out int current), 0f);
                Assert.AreEqual(r.Sim.Progress.Level, current);
                save = r.Sim.ToSave();
            }
            Assert.AreEqual(2, PlanetStars.CountIn(save, 3));
            using (var r = new TestResort(data: data, save: save))
            {
                int again = 0;
                r.Sim.Stars.Earned += (i, g) => again++;
                r.Run(4f);
                Assert.AreEqual(2, r.Sim.Stars.Count, "stars survive a save");
                Assert.AreEqual(0, again, "and are not paid twice");
            }
        }

        [Test]
        public void SandboxEarnsNoStarsAwardsOrChallenges()
        {
            GameData data = WithEasyStars(out PlanetDef planet);
            using (var r = new TestResort(level: 8, data: data, planet: planet, sandbox: true))
            {
                r.Decorate(4);
                r.Sim.Challenges.Cooldown = 0f;
                int ceremonies = 0;
                r.Sim.Awards.Ceremony += c => ceremonies++;
                r.RunDays(SeasonAwards.SeasonDays + 0.05f);
                Assert.AreEqual(0, r.Sim.Stars.Count);
                Assert.IsNull(r.Sim.Challenges.Def);
                Assert.AreEqual(0, ceremonies);
            }
        }

        // ------------------------------------------------------------------ awards

        [Test]
        public void TheJudgesFollowTheRules()
        {
            using (var r = new TestResort(level: 8))
            {
                SeasonAwards a = r.Sim.Awards;
                r.Sim.Progress.LifetimeGuests = 20000;
                a.State.servedStart = 0;
                a.State.ratingCount = 40; a.State.ratingSum = 40 * 4.5;   // 45: a fine season
                a.State.happySamples = 20; a.State.happySum = 20 * 60.0;  // 60%: grumpy
                a.State.cleanSamples = 20; a.State.cleanSum = 20 * 0.2;   // 20% clean: Golden Mop territory
                a.State.queueSamples = 20; a.State.queueSum = 0.0;
                a.State.profit = 1e9;
                a.State.goodEvents = 0;
                a.State.lastRating = 30f;
                double money = r.Sim.Economy.Money;

                AwardCeremony c = a.Judge();
                Assert.IsNotNull(c);
                Assert.Greater(c.results.Count, 2);
                Assert.AreEqual("overall", c.results[c.results.Count - 1].def.stat, "the big one comes last");
                bool sawMop = false;
                int wins = 0, judged = 0, cash = 0;
                foreach (AwardResult res in c.results)
                {
                    Assert.AreEqual(2, res.rivals.Length);
                    Assert.IsFalse(string.IsNullOrEmpty(res.line), res.def.id + " has nothing to say");
                    Assert.IsFalse(res.line.Contains("{0}") || res.line.Contains("{1}"), res.def.id + " left a placeholder");
                    Assert.IsFalse(string.IsNullOrEmpty(res.ValueText));
                    if (res.def.booby)
                    {
                        sawMop |= res.def.stat == "clean";
                        Assert.IsTrue(res.won);
                        Assert.AreEqual(0, res.cash, "booby prizes never cost or pay");
                        continue;
                    }
                    bool expect = res.def.below ? res.value <= res.target : res.value >= res.target;
                    Assert.AreEqual(expect, res.won, res.def.id + " judged " + res.value + " against " + res.target);
                    if (res.def.stat != "overall") { judged++; if (res.won) wins++; }
                    if (res.def.stat == "rating") Assert.IsTrue(res.won, "4.5 stars beats a 4.0 target");
                    if (res.def.stat == "happy") Assert.IsFalse(res.won, "60% happy loses");
                    if (res.def.stat == "profit") Assert.IsTrue(res.won);
                    if (res.def.stat == "improved") Assert.IsTrue(res.won, "45 after 30 is an improvement");
                    if (res.won) { Assert.Greater(res.cash, 0); cash += res.cash; }
                    else Assert.AreEqual(0, res.cash);
                }
                AwardResult last = c.results[c.results.Count - 1];
                Assert.AreEqual(judged == 0 ? 0.0 : Math.Round(100.0 * wins / judged), Math.Round(last.value), "overall share");
                Assert.IsTrue(sawMop, "the Golden Mop goes to the stickiest floors");
                Assert.AreEqual(wins + (last.won ? 1 : 0), c.wins);
                Assert.GreaterOrEqual(r.Sim.Economy.Money - money, cash, "prize money paid");
                Assert.AreEqual(c.wins, a.State.trophies);
            }
        }

        [Test]
        public void AQuietSeasonHasNoCeremonyAndPrizesGrowWithLevel()
        {
            using (var r = new TestResort(level: 4))
            {
                r.Sim.Awards.State.servedStart = r.Sim.Progress.LifetimeGuests;
                Assert.IsNull(r.Sim.Awards.Judge(), "nothing to judge in an empty resort");
            }
            Assert.Greater(SeasonAwards.PrizeCash(10, 1f), SeasonAwards.PrizeCash(2, 1f));
            Assert.Greater(SeasonAwards.PrizeCash(5, 2f), SeasonAwards.PrizeCash(5, 1f));
        }

        [Test]
        public void ACeremonyEndsEachSeasonAndTheTallyStartsAgain()
        {
            AwardCeremony first = null;
            int ceremonies = 0, tallyAfter = -1, servedAfter = -1, guestsAfter = -2;
            PlanetSave save;
            using (var r = new TestResort(level: 5))
            {
                r.Build(beds: 24, pads: 1, decorations: 10);
                // The tally is read as the ceremony happens: guests keep reviewing afterwards, and those count for the new season.
                r.Sim.Awards.Ceremony += c =>
                {
                    ceremonies++; first = first ?? c;
                    tallyAfter = r.Sim.Awards.State.ratingCount; servedAfter = r.Sim.Awards.State.servedStart; guestsAfter = r.Sim.Progress.LifetimeGuests;
                };
                r.RunDays(SeasonAwards.SeasonDays - 0.5f);
                Assert.AreEqual(0, ceremonies, "not before the season is out");
                Assert.Greater(r.Sim.Awards.State.ratingCount, 0, "reviews are tallied");
                Assert.Greater(r.Sim.Awards.State.cleanSamples, 0, "cleanliness is sampled");
                save = r.Sim.ToSave();
                Assert.IsTrue(save.awards.started);
                r.RunDays(0.55f);
                Assert.AreEqual(1, ceremonies);
                Assert.IsNotNull(first);
                Assert.AreEqual(1, first.season);
                Assert.Greater(first.results.Count, 0);
                Assert.AreEqual(1, r.Sim.Awards.State.season, "the next season has begun");
                Assert.AreEqual(1, r.Sim.Awards.State.ceremonies);
                Assert.AreEqual(0, tallyAfter, "with a clean slate");
                Assert.AreEqual(guestsAfter, servedAfter);
            }
            // The tally survives a save: loading the mid-season save and finishing the season holds a ceremony too.
            int again = 0;
            using (var r = new TestResort(save: save))
            {
                Assert.AreEqual(save.awards.ratingCount, r.Sim.Awards.State.ratingCount);
                r.Sim.Awards.Ceremony += c => again++;
                r.RunDays(0.55f);
            }
            Assert.AreEqual(1, again);
        }

        [Test]
        public void SavesFromBeforeTheAwardsStartAFreshSeason()
        {
            PlanetSave save;
            using (var r = new TestResort(level: 5))
            {
                r.Build(beds: 12, pads: 1, decorations: 4);
                r.RunDays(0.6f);
                save = r.Sim.ToSave();
            }
            // Unity's JsonUtility fills a missing object with defaults rather than leaving it null.
            save.awards = new AwardsSave();
            save.challenge = new ChallengeSave();
            using (var r = new TestResort(save: save))
            {
                Assert.IsTrue(r.Sim.Awards.State.started);
                Assert.AreEqual(r.Sim.Progress.LifetimeGuests, r.Sim.Awards.State.servedStart, "old guests are not counted as this season's");
                Assert.IsNull(r.Sim.Challenges.Def);
            }
        }

        // ------------------------------------------------------------------ challenges

        static ChallengeDef Challenge(GameData data, string id)
        {
            ChallengeDef c = data.Find(data.Challenges, d => d.id == id);
            Assert.IsNotNull(c, "missing challenge " + id);
            return c;
        }

        [Test]
        public void AcceptedChallengesPayWhenMet()
        {
            GameData data = TestData.Fresh();
            using (var r = new TestResort(level: 5, data: data))
            {
                ChallengeBoard b = r.Sim.Challenges;
                ChallengeDef def = Challenge(data, "spruce_up");
                int done = 0, paid = 0;
                b.Done += (d, cash, xp) => { done++; paid = cash; };
                b.Offer(def);
                Assert.IsTrue(b.Offering);
                Assert.IsFalse(b.Active);
                Assert.AreEqual(ChallengeBoard.TargetFor(def, 5), b.Target);
                StringAssert.Contains(b.Target.ToString(), b.Text);
                r.Decorate(2);
                r.Run(3f);
                Assert.AreEqual(0, done, "nothing counts before it is accepted");
                Assert.IsTrue(b.Accept());
                Assert.AreEqual(0.0, b.Current, "progress starts from the moment it is accepted");
                double money = r.Sim.Economy.Money;
                Assert.GreaterOrEqual(r.Decorate(b.Target + 2), b.Target, "could not place decorations");
                r.Run(3f);
                Assert.AreEqual(1, done);
                Assert.GreaterOrEqual(paid, ChallengeBoard.CashFor(def, 5));
                Assert.Greater(r.Sim.Economy.Money, money - r.Sim.Economy.ExpenseToday[Ledger.Construction] + paid * 0.5);
                Assert.AreEqual(1, b.Completed);
                Assert.IsNull(b.Def);
                Assert.Greater(b.Cooldown, 0f, "the board takes a breather before the next");
            }
        }

        [Test]
        public void MissedDeclinedAndIgnoredChallengesCostNothing()
        {
            GameData data = TestData.Fresh();
            using (var r = new TestResort(level: 5, data: data))
            {
                ChallengeBoard b = r.Sim.Challenges;
                int failed = 0, expired = 0;
                b.Failed += d => failed++;
                b.Expired += d => expired++;

                // Ignored: the offer simply goes away.
                b.Offer(Challenge(data, "cash_rush"));
                r.Run(ChallengeBoard.OfferSeconds + 2f);
                Assert.AreEqual(1, expired);
                Assert.IsNull(b.Def);

                // Declined.
                b.Offer(Challenge(data, "cash_rush"));
                b.Decline();
                Assert.IsNull(b.Def);
                Assert.Greater(b.Cooldown, 600f, "a 'no' buys a long rest from offers");

                // Accepted but missed: an empty resort will not take any money.
                b.Offer(Challenge(data, "cash_rush"));
                Assert.IsTrue(b.Accept());
                double money = r.Sim.Economy.Money;
                r.RunDays(Challenge(data, "cash_rush").days + 0.02f);
                Assert.AreEqual(1, failed);
                Assert.AreEqual(money, r.Sim.Economy.Money, 1e-6, "failing a challenge costs nothing");
                Assert.AreEqual(0, b.Completed);

                // Switched off: pending offers are withdrawn and no new ones come.
                b.Offer(Challenge(data, "spruce_up"));
                b.Enabled = false;
                b.Cooldown = 0f;
                r.Run(400f);
                Assert.IsNull(b.Def);
            }
        }

        [Test]
        public void TheBoardWaitsForLevelThreeAndOffersSensibleChallenges()
        {
            GameData data = TestData.Fresh();
            using (var r = new TestResort(level: 1, data: data))
            {
                r.Sim.Challenges.Cooldown = 0f;
                r.Run(300f);
                Assert.IsNull(r.Sim.Challenges.Def, "nothing for a beginner");
            }
            using (var r = new TestResort(level: 6, data: data))
            {
                r.Build(beds: 12, pads: 1, decorations: 4);
                var seen = new HashSet<string>();
                r.Sim.Challenges.Offered += d => seen.Add(d.id);
                for (int i = 0; i < 12; i++)
                {
                    r.Sim.Challenges.Cooldown = 0f;
                    r.Run(3f);
                    ChallengeDef d = r.Sim.Challenges.Def;
                    Assert.IsNotNull(d, "an offer once the cooldown is up");
                    Assert.LessOrEqual(d.minLevel, 6);
                    if (!d.gain) Assert.Less(r.Sim.Measure(d.kind, d.target), r.Sim.Challenges.Target, d.id + " is already met");
                    r.Sim.Challenges.Decline();
                }
                Assert.GreaterOrEqual(seen.Count, 3, "some variety");
            }
        }

        [Test]
        public void AnAcceptedChallengeSurvivesASave()
        {
            GameData data = TestData.Fresh();
            PlanetSave save;
            ChallengeBoard before;
            using (var r = new TestResort(level: 5, data: data))
            {
                before = r.Sim.Challenges;
                before.Offer(Challenge(data, "spruce_up"));
                before.Accept();
                r.Run(10f);
                save = r.Sim.ToSave();
            }
            using (var r = new TestResort(data: data, save: save))
            {
                ChallengeBoard b = r.Sim.Challenges;
                Assert.IsTrue(b.Active);
                Assert.AreEqual("spruce_up", b.Def.id);
                Assert.AreEqual(save.challenge.target, b.Target);
                Assert.AreEqual(save.challenge.left, b.TimeLeft, 1e-3f);
                Assert.AreEqual(0.0, b.Current, "nothing planted since accepting");
            }
        }

        [Test]
        public void TheCareerCountsTrophiesStarsAndChallenges()
        {
            GameData data = WithEasyStars(out PlanetDef planet);
            var career = new Career(data);
            using (var r = new TestResort(level: 5, data: data, planet: planet))
            {
                career.Attach(r.Sim);
                r.Sim.Challenges.Offer(Challenge(data, "spruce_up"));
                r.Sim.Challenges.Accept();
                r.Decorate(r.Sim.Challenges.Target + 2);
                r.Run(4f);
                career.Tick("2026-12-16");
                Assert.AreEqual(1.0, career.Stat(CareerStats.Challenges));
                Assert.AreEqual(2.0, career.Stat(CareerStats.Stars));
                Assert.IsTrue(career.Has("go_getter"));
                Assert.IsTrue(career.Has("star_gazer"));
                career.Detach();
            }
            // Starting the planet over and earning the same stars again does not count them twice.
            var again = new Career(data, career.ToSave());
            using (var r = new TestResort(level: 5, data: data, planet: planet))
            {
                again.Attach(r.Sim);
                r.Decorate(4);
                r.Run(4f);
                Assert.AreEqual(2, r.Sim.Stars.Count);
                again.Tick("2026-12-16");
                Assert.AreEqual(2.0, again.Stat(CareerStats.Stars));
                again.Detach();
            }
        }

        // ------------------------------------------------------------------ carry-over and calmer events

        [Test]
        public void UnlocksCarryOverFromTheBestResort()
        {
            using (var r = new TestResort(level: 1))
            {
                BuildingDef later = TestResort.AnyBuilding(r.Data, b => b.unlock == 5 && !b.wild);
                Assert.IsNotNull(later);
                Assert.IsFalse(r.Sim.IsUnlocked(later));
                r.Sim.CarriedLevel = 5;
                Assert.IsTrue(r.Sim.IsUnlocked(later), "a level-5 resort elsewhere unlocks it here");
                Assert.IsTrue(r.Sim.IsCarried(later));
                Assert.AreEqual(1, r.Sim.Progress.Level, "the planet's own level is untouched");
                BuildingDef beyond = TestResort.AnyBuilding(r.Data, b => b.unlock > 5 && !b.wild);
                Assert.IsFalse(r.Sim.IsUnlocked(beyond));
                Assert.IsNotNull(TestResort.AnyBuilding(r.Data, b => b.unlock == 5 && !b.wild && r.Place(b) != null), "and it can be built");
            }
        }

        [Test]
        public void IgnoredEventsResolveQuietlyAndAnswersDoNot()
        {
            using (var r = new TestResort(level: 10))
            {
                EventDef choice = r.Data.Find(r.Data.Events, e => e.kind == "choice" && e.choices != null && e.choices.Length >= 2);
                Assert.IsNotNull(choice);
                var outcomes = new List<EventOutcome>();
                r.Sim.Events.Resolved += o => outcomes.Add(o);
                r.Sim.Events.Start(choice);
                r.Run(Mathf.Max(10f, choice.duration) + 2f);
                Assert.AreEqual(1, outcomes.Count);
                Assert.IsTrue(outcomes[0].auto, "left alone, it passes as 'ignored'");
                r.Sim.Events.Start(choice);
                r.Sim.Events.Choose(0);
                Assert.AreEqual(2, outcomes.Count);
                Assert.IsFalse(outcomes[1].auto);
            }
        }

        [Test]
        public void StreaksForgiveOneMissedDay()
        {
            Assert.IsTrue(Career.StreakAlive("2026-12-14", "2026-12-15"));
            Assert.IsTrue(Career.StreakAlive("2026-12-14", "2026-12-16"), "one day off is fine");
            Assert.IsFalse(Career.StreakAlive("2026-12-14", "2026-12-17"), "two in a row ends it");
            Assert.IsFalse(Career.StreakAlive("2026-12-16", "2026-12-14"), "the clock went backwards");
            Assert.IsFalse(Career.StreakAlive("garbage", "2026-12-14"));
            Assert.AreEqual(2, DailyPlan.DaysBetween("2026-12-31", "2027-01-02"));
            Assert.AreEqual(1, DailyPlan.DaysBetween("2028-02-28", "2028-02-29"));
        }
    }
}
