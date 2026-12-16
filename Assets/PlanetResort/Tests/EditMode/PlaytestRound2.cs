using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>
    /// Second round of automated play-testing: every planet, every holiday package, a long campaign to the end of
    /// the objectives, save/load in the middle of a game, whether adverts and upgrades pay for themselves, a
    /// thousands-of-guests stress test with the statistical pool, and several random seeds.
    /// </summary>
    public partial class Playtest
    {
        /// <summary>The careful beginner from round one: builds with the bot, answers events, taps alert fixes.</summary>
        static void Careful(TestResort r, PlayerBot bot, Rng rng, int tick) { Attentive(r, rng); bot.Step(); }

        static string Row(Summary s, string name) =>
            $"  {name,-22} | lvl {s.Level,2} | guests {s.Guests,4} | happy {s.Happy,3:F0} (min {Mathf.Min(s.MinHappy, s.Happy),3:F0}) | rating {s.Rating:F2} | money {s.Money,8:F0} | net/day {s.NetPerDay,7:F0} | objectives {s.Objectives,2} | built {s.Built,3} | no room {s.Skipped,3} | findings {s.Findings.Count}";

        static void Findings(StringBuilder sb, Summary s, string name)
        {
            foreach (string f in s.Findings) sb.AppendLine($"    - {name}: {f}");
        }

        // ------------------------------------------------------------------ every planet

        [Test]
        public void EveryPlanet()
        {
            GameData data = TestData.Data;
            var sb = new StringBuilder("=== Every planet: careful beginner for 8 days from a fresh start\n");
            var notes = new StringBuilder();
            foreach (PlanetDef planet in data.Planets)
            {
                PlanetDef p = planet;
                Summary s = PlayRun("planet " + p.id, null, Careful, 8f, () => new TestResort(planet: p));
                sb.AppendLine(Row(s, p.name));
                Findings(notes, s, p.name);

                // How much room is there to build around the start site the camera opens on?
                var terrain = new PlanetTerrain(p);
                Vector3 start = terrain.FindStartSite();
                var near = new List<int>(); terrain.Grid.Within(start, 15f / terrain.Radius, near);
                int buildable = near.Count(v => terrain.Height[v] > 0.05f && terrain.Height[v] < 1.2f && terrain.Slope(v) < 0.25f);
                notes.AppendLine($"    . {p.name}: start money {p.startMoney}, buildable ground within 15 units of the start site {100f * buildable / near.Count:F0}%, latitude {Mathf.Asin(Mathf.Abs(start.y)) * Mathf.Rad2Deg:F0} degrees, biome there {Biome.Names[terrain.Biomes[terrain.Grid.Nearest(start)]]}");
            }
            Report(sb.Append(notes).ToString());
        }

        // ------------------------------------------------------------------ every package

        [Test]
        public void EveryPackage()
        {
            GameData data = TestData.Data;
            var sb = new StringBuilder("=== Every holiday package: careful beginner, switching to the package as soon as it unlocks (10 days)\n");
            var notes = new StringBuilder();
            for (int k = 0; k < data.Packages.Length; k++)
            {
                int pkg = k; float switchedAt = -1f;
                var species = new Dictionary<string, int>();
                Summary s = PlayRun("package " + data.Packages[k].id, null, (r, bot, rng, tick) =>
                {
                    if (r.Sim.PackageIndex != pkg && r.Sim.SetPackage(pkg) && switchedAt < 0f) switchedAt = (float)(r.Sim.Clock.Time / GameClock.DayLength);
                    Careful(r, bot, rng, tick);
                    if (tick % 60 == 59 && r.Sim.Clock.Time > GameClock.DayLength * 6f)
                    {
                        TouristSim t = r.Tourists;
                        for (int i = 0; i < t.HighWater; i++) if (t.State[i] != TState.Free) { string id = data.Species[t.Species[i]].id; species[id] = (species.TryGetValue(id, out int c) ? c : 0) + 1; }
                    }
                }, 10f);
                PackageDef d = data.Packages[k];
                sb.AppendLine(Row(s, d.name) + $" | on sale from day {(switchedAt < 0f ? "never" : switchedAt.ToString("F1"))} (unlock L{d.unlock})");
                int total = Math.Max(1, species.Values.Sum());
                notes.AppendLine($"    . {d.name}: fare {d.fare}, stay {d.stay} days, wealth {d.wealth}, demand {d.demand}; guests seen: " + string.Join(", ", species.OrderByDescending(x => x.Value).Take(4).Select(x => $"{x.Key} {100 * x.Value / total}%")));
                Findings(notes, s, d.name);
            }
            Report(sb.Append(notes).ToString());
        }

        // ------------------------------------------------------------------ long campaign

        /// <summary>
        /// A committed player over 40 in-game days (about five hours at normal speed): builds with the bot, answers
        /// everything, and spends spare money the way the objectives and alerts suggest.
        /// </summary>
        /// <summary>Campaign length in in-game days; override with the PR_CAMPAIGN_DAYS environment variable.</summary>
        static float LongDays => float.TryParse(Environment.GetEnvironmentVariable("PR_CAMPAIGN_DAYS"), out float d) && d > 0f ? d : 40f;

        [Test]
        public void LongCampaign()
        {
            var levelDay = new SortedDictionary<int, float>();
            var objectiveDay = new List<string>();
            int lastObjective = 0;
            double peakMoney = 0;
            var sb = new StringBuilder($"=== Long campaign: committed player for {LongDays} in-game days\n");
            var portLog = new StringBuilder(); double lastPortReport = 0;
            // The longer-term goals: this player takes every challenge the board offers.
            var goalsLog = new StringBuilder(); ResortSim hooked = null;
            Summary s = PlayRun("Long campaign", null, (r, bot, rng, tick) =>
            {
                ResortSim sim = r.Sim;
                if (hooked != sim)
                {
                    hooked = sim;
                    float Day() => (float)(sim.Clock.Time / GameClock.DayLength);
                    sim.Awards.Ceremony += c => goalsLog.AppendLine($"    day {Day(),4:F1}: awards season {c.season}: {c.wins} won, +{c.cash} cash, +{c.xp} xp | " +
                        string.Join(", ", c.results.Select(x => $"{x.def.id} {(x.won ? "WON" : "lost")} ({x.ValueText} vs {x.TargetText})")));
                    sim.Challenges.Offered += d => { sim.Challenges.Accept(); goalsLog.AppendLine($"    day {Day(),4:F1}: challenge '{d.title}': {sim.Challenges.Text}"); };
                    sim.Challenges.Done += (d, cash, xp) => goalsLog.AppendLine($"    day {Day(),4:F1}: challenge '{d.title}' done, +{cash} cash");
                    sim.Challenges.Failed += d => goalsLog.AppendLine($"    day {Day(),4:F1}: challenge '{d.title}' missed");
                    sim.Stars.Earned += (i, g) => goalsLog.AppendLine($"    day {Day(),4:F1}: planet star {i + 1} '{g.title}'");
                }
                float day = (float)(sim.Clock.Time / GameClock.DayLength);
                if (!levelDay.ContainsKey(sim.Progress.Level)) levelDay[sim.Progress.Level] = day;
                while (lastObjective < sim.Progress.ObjectiveIndex)
                {
                    ObjectiveDef done = sim.Data.Objectives[lastObjective++];
                    objectiveDay.Add($"{day,5:F1}  #{lastObjective - 1} {done.title}");
                }
                peakMoney = Math.Max(peakMoney, sim.Economy.Money);
                Careful(r, bot, rng, tick);
                ObjectiveDef o = sim.Progress.CurrentObjective;
                // Act on what the current objective asks when the bot would not on its own.
                if (o != null && o.kind == "deco" && sim.Economy.Money > 1500) r.Decorate(1);
                if (o != null && o.kind == "rating")
                {
                    if (sim.Staff.Policy < 2) sim.SetStaffPolicy(2);
                    foreach (Placed p in r.World.Items) if (p.def.price > 0 && p.priceTier > 0) sim.SetPrice(p, 0);
                }
                if (o != null && o.kind == "money") return; // save up instead of spending
                // Spare cash: upgrade the busiest places.
                if (sim.Economy.Money > 25000 && tick % 5 == 0)
                {
                    Placed best = null;
                    foreach (Placed p in r.World.Items) if (!p.def.IsDeco && p.level < Placed.MaxLevel && (best == null || p.visitsTotal > best.visitsTotal)) best = p;
                    if (best != null && sim.Economy.Money > best.UpgradeCost + 15000) sim.Upgrade(best);
                }
                if (tick % 3 == 0 && sim.Clock.Time > lastPortReport + GameClock.DayLength * 2.5f)
                {
                    lastPortReport = sim.Clock.Time;
                    var waitAt = new Dictionary<int, int>();
                    TouristSim t = r.Tourists; int walkingHome = 0;
                    for (int i = 0; i < t.HighWater; i++)
                    {
                        if (t.State[i] == TState.Wait) waitAt[t.Dest[i]] = (waitAt.TryGetValue(t.Dest[i], out int c) ? c : 0) + 1;
                        if (t.State[i] == TState.Leave) walkingHome++;
                    }
                    var ports = string.Join(", ", r.World.Ports.GroupBy(p => p.def.name).Select(g => $"{g.Count()}x {g.Key}"));
                    int worst = waitAt.Count == 0 ? 0 : waitAt.Values.Max();
                    portLog.AppendLine($"    day {day,4:F1}: {t.Population} guests ({t.AbstractGuests} statistical), ports {ports}; waiting {sim.Ships.WaitingTotal} (longest {sim.Ships.LongestWait:F0}s, worst pad {worst}), walking home {walkingHome}, ships flying {sim.Ships.Ships.Count}, arrivals queued {sim.Ships.Pending:F0}");
                }
            }, LongDays);
            sb.Append(s.Text);
            sb.AppendLine("  ports and departures:"); sb.Append(portLog);
            sb.AppendLine("  stars, awards and challenges:"); sb.Append(goalsLog);
            sb.AppendLine("  level reached on day: " + string.Join("  ", levelDay.Select(kv => $"L{kv.Key} {kv.Value:F1}")));
            sb.AppendLine($"  peak money {peakMoney:F0}");
            sb.AppendLine("  objectives completed (day, #, title):");
            foreach (string line in objectiveDay) sb.AppendLine("    " + line);
            GameData data = TestData.Data;
            int maxUnlock = data.Buildings.Where(b => !b.wild).Max(b => b.unlock);
            sb.AppendLine($"  last building unlocks at level {maxUnlock}; authored levels go to {data.MaxAuthoredLevel}; planet unlocks: " +
                string.Join(", ", data.Planets.Select(p => $"{p.id} L{p.unlock} {p.cost}")));
            Report(sb.ToString());
        }

        // ------------------------------------------------------------------ save and load mid-game

        [Test]
        public void SaveLoadContinuity()
        {
            var sb = new StringBuilder("=== Save and load in the middle of a game\n");
            using (var original = new TestResort())
            {
                var bot = new PlayerBot(original); var rng = new Rng(77u); int tick = 0;
                original.RunDays(5f, () => { for (int k = 0; k < 3; k++) Careful(original, bot, rng, tick++); });

                PlanetSave save = original.Sim.ToSave();
                string file = SaveStore.Encode(new SaveGame { planets = new[] { save } });
                Assert.IsTrue(SaveStore.TryDecode(file, out SaveGame decoded), "the save did not decode");
                PlanetSave loadedSave = decoded.planets[0];
                sb.AppendLine($"  save size {file.Length / 1024} KB");

                using (var loaded = new TestResort(save: loadedSave))
                {
                    ResortSim a = original.Sim, b = loaded.Sim;
                    sb.AppendLine($"  {"",16} | {"before save",12} | {"after load",12}");
                    void Cmp(string what, object x, object y) => sb.AppendLine($"  {what,-16} | {x,12} | {y,12}{(Equals(x, y) ? "" : "   <- differs")}");
                    Cmp("money", Math.Round(a.Economy.Money), Math.Round(b.Economy.Money));
                    Cmp("level", a.Progress.Level, b.Progress.Level);
                    Cmp("xp", a.Progress.Xp, b.Progress.Xp);
                    Cmp("objective", a.Progress.ObjectiveIndex, b.Progress.ObjectiveIndex);
                    Cmp("buildings", a.World.Items.Count, b.World.Items.Count);
                    Cmp("paths", a.World.Paths.Edges.Count, b.World.Paths.Edges.Count);
                    Cmp("population", a.Tourists.Population, b.Tourists.Population);
                    Cmp("rating", a.Progress.Rating.ToString("F2"), b.Progress.Rating.ToString("F2"));
                    Cmp("staff policy", a.Staff.Policy, b.Staff.Policy);
                    Cmp("package", a.PackageIndex, b.PackageIndex);
                    Cmp("time of day", GameClock.FormatHour(a.Clock.Day01 * 24f), GameClock.FormatHour(b.Clock.Day01 * 24f));

                    // Carry on both for five more days with the same behaviour and compare where they end up.
                    var obs = new Observer(b, "after load");
                    var botA = new PlayerBot(original); var botB = new PlayerBot(loaded);
                    var rngA = new Rng(5u); var rngB = new Rng(5u); int ta = 0, tb = 0;
                    original.RunDays(5f, () => { for (int k = 0; k < 3; k++) Careful(original, botA, rngA, ta++); });
                    loaded.RunDays(5f, () => { obs.Minute(); for (int k = 0; k < 3; k++) Careful(loaded, botB, rngB, tb++); });
                    sb.AppendLine("  five days later (kept playing vs saved, loaded and kept playing):");
                    sb.AppendLine($"    level {a.Progress.Level} vs {b.Progress.Level}, guests {a.Tourists.Population} vs {b.Tourists.Population}, money {a.Economy.Money:F0} vs {b.Economy.Money:F0}, happiness {a.Tourists.AvgHappy:F0} vs {b.Tourists.AvgHappy:F0}, rating {a.Progress.Rating:F2} vs {b.Progress.Rating:F2}");
                    var tail = new StringBuilder(); obs.Finish(tail);
                    foreach (string f in obs.Findings) sb.AppendLine("    - after load: " + f);
                }
            }
            Report(sb.ToString());
        }

        // ------------------------------------------------------------------ do adverts and upgrades pay?

        [Test]
        public void InvestmentPayback()
        {
            var sb = new StringBuilder("=== Do adverts and upgrades pay for themselves? (branch a day-5 resort, no other building, 3 days)\n");
            PlanetSave snapshot;
            using (var r = new TestResort())
            {
                var bot = new PlayerBot(r); var rng = new Rng(9u); int tick = 0;
                r.RunDays(5f, () => { for (int k = 0; k < 3; k++) Careful(r, bot, rng, tick++); });
                snapshot = r.Sim.ToSave();
                sb.AppendLine($"  starting point: level {r.Sim.Progress.Level}, guests {r.Tourists.Population}, beds {r.Beds}, rating {r.Sim.Progress.Rating:F2}");
            }

            // Each branch: optionally add spare beds (so extra demand has somewhere to go), then make one investment.
            (double gain, int guests, float happy, float rating) Branch(int spareBeds, Action<TestResort> invest, out int spent)
            {
                using (var r = new TestResort(save: snapshot))
                {
                    if (spareBeds > 0) { int target = r.Beds + spareBeds; BuildingDef bed = r.Available("stay")[0]; while (r.Beds < target && r.Place(bed) != null) { } }
                    r.Sim.Economy.Money = 1_000_000;
                    double before = r.Sim.Economy.Money;
                    invest?.Invoke(r);
                    spent = (int)(before - r.Sim.Economy.Money);
                    double afterInvest = r.Sim.Economy.Money;
                    r.RunDays(3f);
                    return (r.Sim.Economy.Money - afterInvest, r.Tourists.Population, r.Tourists.AvgHappy, r.Sim.Progress.Rating);
                }
            }

            foreach (int spare in new[] { 0, 60 })
            {
                var baseRun = Branch(spare, null, out _);
                sb.AppendLine($"  with {spare} spare beds: doing nothing earns {baseRun.gain:F0} over 3 days ({baseRun.guests} guests, happiness {baseRun.happy:F0})");
                foreach (AdDef ad in TestData.Data.Ads)
                {
                    AdDef a = ad;
                    if (a.unlock > snapshot.level) { sb.AppendLine($"    advert {a.name,-24} not unlocked yet (level {a.unlock})"); continue; }
                    var run = Branch(spare, r => r.Sim.StartAd(a), out int cost);
                    double extra = run.gain - baseRun.gain;
                    sb.AppendLine($"    advert {a.name,-24} costs {cost,6}, runs {a.days} days, +{a.boost * 100:F0}% demand: extra earnings {extra,7:F0} => {(cost > 0 ? (extra + 0.0) / cost : 0):P0} of its cost back in 3 days, guests {run.guests}");
                }
            }
            var noUp = Branch(0, null, out _);
            var up = Branch(0, r => { foreach (Placed p in new List<Placed>(r.World.Items)) if (!p.def.IsDeco && !p.def.IsPort) r.Sim.Upgrade(p); }, out int upCost);
            double upExtra = up.gain - noUp.gain;
            sb.AppendLine($"  upgrading every venue once: costs {upCost}, extra earnings over 3 days {upExtra:F0} ({upExtra / Math.Max(1, upCost):P0} back), happiness {noUp.happy:F0} -> {up.happy:F0}, rating {noUp.rating:F2} -> {up.rating:F2}");
            Report(sb.ToString());
        }

        // ------------------------------------------------------------------ stress: thousands of guests

        /// <summary>
        /// A huge sandbox resort with the agent cap of each device tier. The statistical pool must keep head-count
        /// and income close to the fully simulated run, or low-end phones would play a different game.
        /// </summary>
        [Test]
        public void ThousandsOfGuests()
        {
            var sb = new StringBuilder("=== Thousands of guests: sandbox mega-resort pre-filled to ~3,300 guests at each device tier's agent cap (1 day)\n");
            foreach (int cap in new[] { 4000, 2500, 1200 })
            {
                using (var r = new TestResort(level: 20, sandbox: true))
                {
                    var build = Stopwatch.StartNew();
                    r.Build(beds: 3600, pads: 8, decorations: 60, newest: true, paths: 12);
                    build.Stop();
                    r.Tourists.SimCap = cap;
                    // Pre-fill to roughly what the ships would bring over a few days, then let it settle.
                    int seeded = r.Seed(3300);
                    var obs = new Observer(r.Sim, "cap " + cap);
                    double worst = 0, flowMs = 0;
                    var stepTimer = new Stopwatch();
                    r.RunDays(1f, () => obs.Minute());
                    // Time a further simulated minute. In the game path-finding runs on a worker thread, so the
                    // main-thread cost is Step alone; flow-field work is timed separately.
                    for (int i = 0; i < 240; i++)
                    {
                        stepTimer.Restart();
                        r.Sim.Step(TestResort.StepSize);
                        stepTimer.Stop();
                        worst = Math.Max(worst, stepTimer.Elapsed.TotalMilliseconds);
                        var f = Stopwatch.StartNew(); r.Sim.Flow.Process(4); f.Stop(); flowMs += f.Elapsed.TotalMilliseconds;
                    }
                    var avg = Stopwatch.StartNew(); for (int i = 0; i < 240; i++) r.Sim.Step(TestResort.StepSize); avg.Stop();
                    r.Sim.Flow.Process(64);
                    TouristSim t = r.Tourists; Economy e = r.Sim.Economy;
                    float income = Economy.Sum(e.IncomeToday) / Mathf.Max(0.05f, r.Sim.Clock.Day01);
                    sb.AppendLine($"  cap {cap,4}: beds {r.Beds}, population {t.Population} ({t.Count} simulated + {t.AbstractGuests} statistical), target {r.Sim.Ships.TargetPopulation}, happiness {t.AvgHappy:F0}, income today (per-day rate) {income:F0}, main-thread step {avg.Elapsed.TotalMilliseconds / 240:F2} ms avg / {worst:F1} ms worst (one step = 0.25 s of game time), path-finding {flowMs / 240:F2} ms per step on the worker, pre-filled {seeded}, pads {r.World.Ports.Count} ({r.World.Ports[0].def.name}), waiting for a ship home {r.Sim.Ships.WaitingTotal} (longest {r.Sim.Ships.LongestWait:F0}s)");
                    var tail = new StringBuilder(); obs.Finish(tail);
                    foreach (string f in obs.Findings) sb.AppendLine("    - " + f);
                }
            }
            Report(sb.ToString());
        }

        /// <summary>A big resort with small landing pads and big spaceports: do guests spread out to the ports that can take them?</summary>
        [Test]
        public void MixedPortsShareTheLoad()
        {
            var sb = new StringBuilder("=== Mixed ports: 3 small landing pads and 2 spaceports serving ~2,000 guests (1 day)\n");
            using (var r = new TestResort(level: 20, sandbox: true))
            {
                r.Place(r.Cheapest("port")); r.Place(r.Priciest("port")); r.Place(r.Cheapest("port")); r.Place(r.Priciest("port")); r.Place(r.Cheapest("port"));
                r.Build(beds: 2100, pads: 0, decorations: 20, newest: true, paths: 6);
                r.Seed(2000);
                float longest = 0f; int peakWaiting = 0;
                r.RunDays(1f, () => { longest = Mathf.Max(longest, r.Sim.Ships.LongestWait); peakWaiting = Math.Max(peakWaiting, r.Sim.Ships.WaitingTotal); });
                TouristSim t = r.Tourists;
                var byPort = new Dictionary<int, int>();
                foreach (Placed p in r.World.Ports) byPort[p.uid] = 0;
                for (int i = 0; i < t.HighWater; i++) if (t.State[i] == TState.Wait && byPort.ContainsKey(t.Dest[i])) byPort[t.Dest[i]]++;
                sb.AppendLine($"  guests {t.Population}, peak waiting {peakWaiting}, longest wait {longest:F0}s");
                foreach (Placed p in r.World.Ports) sb.AppendLine($"    {p.def.name,-16} seats {p.Capacity,3}: waiting now {byPort[p.uid],4}");
            }
            Report(sb.ToString());
        }

        // ------------------------------------------------------------------ luck of the draw

        [Test]
        public void SeedVariance()
        {
            var sb = new StringBuilder("=== Luck of the draw: careful beginner with five different random seeds (10 days)\n");
            var notes = new StringBuilder();
            for (uint seed = 1; seed <= 5; seed++)
            {
                uint sd = seed;
                Summary s = PlayRun("seed " + seed, null, Careful, 10f, () => new TestResort(seedSalt: sd), 1000u + sd);
                sb.AppendLine(Row(s, "seed " + seed));
                Findings(notes, s, "seed " + seed);
            }
            Report(sb.Append(notes).ToString());
        }
    }
}
