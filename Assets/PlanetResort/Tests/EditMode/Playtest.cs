using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>
    /// Automated play-testing of the game rules. Each persona plays the real simulation the way a certain kind of
    /// player would, for many in-game days, while an observer records everything a human tester would notice
    /// as broken or frustrating. Long-running, so explicit: run with
    ///   dotnet test --filter "TestCategory=Playtest" --logger "console;verbosity=detailed"
    /// This tests rules and pacing only; it cannot judge how the game looks, sounds or feels in the hand.
    /// </summary>
    [Explicit, Category("Playtest")]
    public partial class Playtest
    {
        const float Days = 12f;

        internal sealed class Observer
        {
            readonly ResortSim sim;
            readonly string persona;
            public readonly List<string> Findings = new List<string>();
            public readonly List<string> Radio = new List<string>();
            public readonly List<Review> Reviews = new List<Review>();
            public readonly Dictionary<string, int> EventsStarted = new Dictionary<string, int>();
            public readonly Dictionary<string, int> EventsResolved = new Dictionary<string, int>();
            public readonly Dictionary<string, float> AlertSeconds = new Dictionary<string, float>();
            public readonly StringBuilder Timeline = new StringBuilder();
            readonly float[] walkSeconds; readonly int[] walkDest; readonly float[] waitSeconds;
            readonly HashSet<int> stuckWalkers = new HashSet<int>(), stuckWaiters = new HashSet<int>();
            readonly Dictionary<int, float> shipLanded = new Dictionary<int, float>();
            public float NegativeMoneySeconds, LongestNegative, CurrentNegative;
            public int ObjectiveIndexAtStart; float objectiveSince; int lastObjective = -1;
            public float LongestObjectiveWait; public string LongestObjectiveTitle;
            public int StuckWalkers => stuckWalkers.Count;
            public int StuckWaiters => stuckWaiters.Count;
            public int ShipsArrived, LevelUps;
            public float MinHappy = 100f;
            int lastDay = -1;

            public Observer(ResortSim sim, string persona)
            {
                this.sim = sim; this.persona = persona;
                int n = sim.Tourists.Capacity;
                walkSeconds = new float[n]; walkDest = new int[n]; waitSeconds = new float[n];
                sim.Radio.Announce += line => Radio.Add(line);
                sim.Progress.Reviewed += r => Reviews.Add(r);
                sim.Events.Started += a => Bump(EventsStarted, a.def.id);
                sim.Events.Resolved += o => Bump(EventsResolved, o.def.id);
                sim.Ships.Landed += s => ShipsArrived++;
                sim.LevelUp += l => LevelUps++;
            }

            static void Bump(Dictionary<string, int> d, string k) => d[k] = (d.TryGetValue(k, out int v) ? v : 0) + 1;

            void Find(string what)
            {
                string line = $"day {sim.Clock.Time / GameClock.DayLength:F1}: {what}";
                if (!Findings.Contains(line)) Findings.Add(line);
            }

            /// <summary>Called once per simulated minute.</summary>
            public void Minute()
            {
                const float dt = 60f;
                TouristSim t = sim.Tourists;
                for (int i = 0; i < t.HighWater; i++)
                {
                    byte st = t.State[i];
                    if ((st == TState.Walk || st == TState.Leave) && t.Dest[i] == walkDest[i]) walkSeconds[i] += dt; else walkSeconds[i] = 0f;
                    walkDest[i] = t.Dest[i];
                    if (walkSeconds[i] > 300f) stuckWalkers.Add(t.Id[i]);
                    if (st == TState.Wait) waitSeconds[i] += dt; else waitSeconds[i] = 0f;
                    if (waitSeconds[i] > 200f) stuckWaiters.Add(t.Id[i]);
                }
                foreach (Ship s in sim.Ships.Ships)
                {
                    if (s.phase != ShipPhase.Landed) continue;
                    float since = shipLanded.TryGetValue(s.id, out float v) ? v + dt : 0f;
                    shipLanded[s.id] = since;
                    if (since > 180f) Find($"ship {s.def.name} has sat on its pad for {since:F0}s");
                }

                if (sim.Economy.Money < 0) { NegativeMoneySeconds += dt; CurrentNegative += dt; LongestNegative = Mathf.Max(LongestNegative, CurrentNegative); }
                else CurrentNegative = 0f;

                int oi = sim.Progress.ObjectiveIndex;
                if (oi != lastObjective) { lastObjective = oi; objectiveSince = 0f; }
                else
                {
                    objectiveSince += dt;
                    ObjectiveDef o = sim.Progress.CurrentObjective;
                    if (o != null && objectiveSince > LongestObjectiveWait) { LongestObjectiveWait = objectiveSince; LongestObjectiveTitle = $"#{oi} {o.title} ({o.kind} {o.target} {o.amount})"; }
                }

                foreach (Alert a in sim.Alerts.Active) AlertSeconds[a.id] = (AlertSeconds.TryGetValue(a.id, out float s) ? s : 0f) + dt;
                if (t.Population >= 10) MinHappy = Mathf.Min(MinHappy, t.AvgHappy);

                ActiveEvent ev = sim.Events.Current;
                if (ev != null && ev.timeLeft < -30f) Find($"event '{ev.def.id}' is overdue by {-ev.timeLeft:F0}s and never resolved");

                int day = (int)(sim.Clock.Time / GameClock.DayLength);
                if (day != lastDay)
                {
                    lastDay = day;
                    ObjectiveDef o = sim.Progress.CurrentObjective;
                    Timeline.AppendLine($"  day {day,2} | lvl {sim.Progress.Level,2} | guests {t.Population,4} | happy {t.AvgHappy,3:F0} | rating {sim.Progress.Rating:F1} | money {sim.Economy.Money,8:F0} (in {Economy.Sum(sim.Economy.IncomeYesterday),6:F0} / out {Economy.Sum(sim.Economy.ExpenseYesterday) - sim.Economy.ExpenseYesterday[Ledger.Construction],5:F0}) | built {sim.World.Items.Count,3} | alerts {string.Join(",", sim.Alerts.Active.Select(a => a.id))} | objective {(o != null ? oi + " " + o.title : "all done")}");
                }
            }

            public void Finish(StringBuilder report)
            {
                foreach (string line in Radio) if (line.Contains("{") || line.Contains("}")) Find("radio line with an unfilled token: " + line);
                foreach (Review r in Reviews) if (r.text != null && (r.text.Contains("{") || r.text.Contains("}"))) Find("review with an unfilled token: " + r.text);
                foreach (var kv in EventsStarted)
                {
                    int resolved = EventsResolved.TryGetValue(kv.Key, out int v) ? v : 0;
                    bool live = sim.Events.Current != null && sim.Events.Current.def.id == kv.Key;
                    EventDef def = sim.Data.Find(sim.Data.Events, e => e.id == kv.Key);
                    bool selfEnding = def != null && (def.kind == "meteor" || def.kind == "weather");
                    if (!selfEnding && resolved + (live ? 1 : 0) < kv.Value) Find($"event '{kv.Key}' started {kv.Value}x but resolved {resolved}x");
                }
                if (StuckWalkers > 0) Find($"{StuckWalkers} guests spent over 5 minutes walking to one place without arriving");
                if (StuckWaiters > 0) Find($"{StuckWaiters} guests waited over 200s for a ship home");
                if (LongestNegative > GameClock.DayLength) Find($"money stayed below zero for {LongestNegative / GameClock.DayLength:F1} days in a row");
                if (LongestObjectiveWait > GameClock.DayLength * 2f) Find($"stuck on objective {LongestObjectiveTitle} for {LongestObjectiveWait / GameClock.DayLength:F1} days");

                TouristSim t = sim.Tourists;
                report.AppendLine($"=== {persona}");
                report.Append(Timeline);
                report.AppendLine($"  end: level {sim.Progress.Level} ({sim.Progress.LevelTitle}), guests {t.Population}, happiness {t.AvgHappy:F0} (lowest {MinHappy:F0}), rating {sim.Progress.Rating:F2}, money {sim.Economy.Money:F0}, served {sim.Progress.LifetimeGuests}, ships landed {ShipsArrived}");
                report.AppendLine($"  objectives done {sim.Progress.ObjectiveIndex - ObjectiveIndexAtStart}/{sim.Data.Objectives.Length}; longest wait {LongestObjectiveWait / GameClock.DayLength:F1} days on {LongestObjectiveTitle}");
                report.AppendLine("  alert time (min): " + string.Join(", ", AlertSeconds.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value / 60f:F0}")));
                report.AppendLine("  events: " + string.Join(", ", EventsStarted.Select(k => $"{k.Key} {k.Value}/{(EventsResolved.TryGetValue(k.Key, out int v) ? v : 0)}")));
                report.AppendLine($"  findings ({Findings.Count}):");
                foreach (string f in Findings) report.AppendLine("    - " + f);
            }
        }

        // ------------------------------------------------------------------ player behaviours

        /// <summary>What an attentive player does with the HUD: answer events, chase runaways, tap alert fixes.</summary>
        internal static void Attentive(TestResort r, Rng rng, bool answersEvents = true, bool fixesAlerts = true)
        {
            ResortSim sim = r.Sim;
            ActiveEvent ev = sim.Events.Current;
            if (answersEvents && ev != null && ev.awaitingChoice && ev.def.choices != null && ev.def.choices.Length > 0)
                sim.Events.Choose(rng.Range(0, ev.def.choices.Length));
            if (answersEvents)
                foreach (Escapee e in new List<Escapee>(sim.Events.Escapees))
                    if (!e.caught && rng.Chance(0.5f)) sim.Events.Catch(e.pos, 0.6f);
            if (!fixesAlerts) return;
            foreach (Alert a in new List<Alert>(sim.Alerts.Active))
            {
                if (a.buildCat != null && sim.Economy.Money > 2000)
                {
                    // The departures alert asks for "a bigger spaceport": take it at its word when affordable.
                    // ...and otherwise save up for it rather than scattering small pads.
                    BuildingDef d = a.id == "departures" ? r.Priciest(a.buildCat) : r.Cheapest(a.buildCat);
                    if (d != null && sim.Economy.Money > d.cost + 500) { r.Place(d, false); return; }
                }
                if (a.manage == "staff") sim.SetStaffPolicy(Mathf.Min(2, sim.Staff.Policy + 1));
                if (a.manage == "prices") foreach (Placed p in sim.World.Items) if (p.priceTier > 0) sim.SetPrice(p, p.priceTier - 1);
                if (a.manage == "ads" && sim.Ads.Count == 0) foreach (AdDef ad in sim.Data.Ads) if (sim.StartAd(ad)) break;
            }
        }

        /// <summary>The numbers a run ended on, for tables that compare runs.</summary>
        internal sealed class Summary
        {
            public string Persona, Text;
            public int Level, Guests, Objectives, Built, Skipped, StuckWalkers, StuckWaiters;
            public float Happy, MinHappy, Rating, NetPerDay, LongestNegativeDays, LongestObjectiveDays;
            public double Money;
            public List<string> Findings;
        }

        /// <param name="step">Called every 20 simulated seconds with one bot player that lives for the whole game.</param>
        internal static Summary PlayRun(string persona, Action<TestResort, Observer, Rng> setup, Action<TestResort, PlayerBot, Rng, int> step, float days = Days,
            Func<TestResort> make = null, uint rngSeed = 1234u, bool samples = false)
        {
            using (TestResort r = make != null ? make() : new TestResort())
            {
                var obs = new Observer(r.Sim, persona);
                var rng = new Rng(rngSeed);
                var bot = new PlayerBot(r);
                setup?.Invoke(r, obs, rng);
                int tick = 0;
                r.RunDays(days, () =>
                {
                    obs.Minute();
                    for (int k = 0; k < 3; k++) step?.Invoke(r, bot, rng, tick++);
                });
                var sb = new StringBuilder();
                obs.Finish(sb);
                if (samples)
                {
                    sb.AppendLine("  sample of the radio:");
                    foreach (string l in obs.Radio.Where((x, i) => i % Math.Max(1, obs.Radio.Count / 12) == 0).Take(12)) sb.AppendLine("    > " + l);
                    sb.AppendLine("  sample of written reviews:");
                    foreach (Review rv in obs.Reviews.Where(x => x.text != null).Take(8)) sb.AppendLine($"    {rv.stars}* {rv.author}: {rv.text}");
                }
                Economy e = r.Sim.Economy;
                return new Summary
                {
                    Persona = persona, Text = sb.ToString(), Level = r.Sim.Progress.Level, Guests = r.Tourists.Population,
                    Objectives = r.Sim.Progress.ObjectiveIndex, Built = r.World.Items.Count, Skipped = bot.Skipped,
                    StuckWalkers = obs.StuckWalkers, StuckWaiters = obs.StuckWaiters, Happy = r.Tourists.AvgHappy, MinHappy = obs.MinHappy,
                    Rating = r.Sim.Progress.Rating, Money = e.Money, Findings = obs.Findings,
                    NetPerDay = Economy.Sum(e.IncomeYesterday) - (Economy.Sum(e.ExpenseYesterday) - e.ExpenseYesterday[Ledger.Construction]),
                    LongestNegativeDays = obs.LongestNegative / GameClock.DayLength, LongestObjectiveDays = obs.LongestObjectiveWait / GameClock.DayLength
                };
            }
        }

        static string Play(string persona, Action<TestResort, Observer, Rng> setup, Action<TestResort, PlayerBot, Rng, int> step, float days = Days)
            => PlayRun(persona, setup, step, days, null, 1234u, persona.StartsWith("Careful")).Text;

        internal static void Report(string text) { Console.WriteLine(text); TestContext.Progress.WriteLine(text); }

        [Test]
        public void CarefulBeginner()
        {
            Report(Play("Careful beginner: follows objectives, answers events, fixes alerts", null, (r, bot, rng, tick) =>
            {
                Attentive(r, rng);
                bot.Step();
            }));
        }

        [Test]
        public void TutorialThenIdle()
        {
            Report(Play("Tutorial then idle: does the tutorial build, then leaves it running at full speed", (r, o, rng) =>
            {
                r.Place(r.Cheapest("port"), false);
                r.Place(r.Cheapest("stay"), false);
                r.Place(r.AvailableForNeed(Need.Food)[0], false);
                r.ConnectToPort(4);
                r.Decorate(5);
            }, null));
        }

        [Test]
        public void Overbuilder()
        {
            Report(Play("Overbuilder: spends everything on beds, later only reacts to alerts", (r, o, rng) =>
            {
                r.Place(r.Cheapest("port"), false);
                while (r.Sim.Economy.Money > r.Cheapest("stay").cost) if (r.Place(r.Cheapest("stay"), false) == null) break;
            }, (r, bot, rng, tick) => { if (r.Sim.Clock.Time > GameClock.DayLength * 3f) Attentive(r, rng); }));
        }

        [Test]
        public void PriceGouger()
        {
            Report(Play("Price gouger: careful build, every price Premium and a skeleton crew; switches back on day 6", null, (r, bot, rng, tick) =>
            {
                bot.Step();
                bool gouging = r.Sim.Clock.Time < GameClock.DayLength * 6f;
                if (gouging)
                {
                    r.Sim.SetStaffPolicy(0);
                    foreach (Placed p in r.World.Items) if (p.priceTier != 2) r.Sim.SetPrice(p, 2);
                }
                else Attentive(r, rng);
            }));
        }

        [Test]
        public void Spendthrift()
        {
            Report(Play("Spendthrift: pad, bed and food, then blows the rest on decorations and plays on", (r, o, rng) =>
            {
                r.Place(r.Cheapest("port"), false);
                r.Place(r.Cheapest("stay"), false);
                r.Place(r.AvailableForNeed(Need.Food)[0], false);
                var decos = r.Data.Buildings.Where(d => d.IsDeco && r.Sim.Offers(d) && d.unlock <= 1).OrderByDescending(d => d.cost).ToList();
                for (int i = 0; r.Sim.Economy.Money > 50 && i < 400; i++) r.Place(decos[i % decos.Count], false);
            }, (r, bot, rng, tick) => { if (r.Sim.Economy.Money > 900) bot.Step(); Attentive(r, rng); }));
        }

        /// <summary>
        /// Controlled comparison: the same sensible player and seed, varying only the price level and staffing
        /// policy. A healthy design has no setting that wins on every count.
        /// </summary>
        [Test]
        public void PricingAndStaffingGrid()
        {
            var sb = new StringBuilder("=== Pricing x staffing grid (10 days, same player and seed)\n  price    staff     | money end | net/day | guests | happy | rating | clean | lvl\n");
            for (int price = 0; price <= 2; price++)
                for (int staff = 0; staff <= 2; staff++)
                {
                    using (var r = new TestResort())
                    {
                        float clean = 0f; int samples = 0;
                        var bot = new PlayerBot(r);
                        r.RunDays(10f, () =>
                        {
                            for (int k = 0; k < 3; k++) bot.Step();
                            r.Sim.SetStaffPolicy(staff);
                            foreach (Placed p in r.World.Items) if (p.def.price > 0 && p.priceTier != price) r.Sim.SetPrice(p, price);
                            foreach (Placed p in r.World.Items) if (!p.def.IsDeco && p.def.capacity > 0) { clean += p.cleanliness; samples++; }
                        });
                        Economy e = r.Sim.Economy;
                        TouristSim tt = r.Tourists; float spent = 0f, budget = 0f;
                        for (int i = 0; i < tt.HighWater; i++) if (tt.State[i] != TState.Free && tt.Stay[i] < GameClock.DayLength * 0.2f) { spent += tt.Spent[i]; budget += tt.Spent[i] + tt.Cash[i]; }
                        int venues = 0; long visits = 0; foreach (Placed p in r.World.Items) if (!p.def.IsDeco && p.def.capacity > 0 && !p.def.IsStay && !p.def.IsPort) { venues++; visits += p.visitsTotal; }
                        float net = Economy.Sum(e.IncomeYesterday) - (Economy.Sum(e.ExpenseYesterday) - e.ExpenseYesterday[Ledger.Construction]);
                        sb.AppendLine($"  {Placed.PriceNames[price],-8} {StaffManager.PolicyNames[staff],-17} | {e.Money,9:F0} | {net,7:F0} | {r.Tourists.Population,6} | {r.Tourists.AvgHappy,5:F0} | {r.Sim.Progress.Rating,6:F2} | {clean / Mathf.Max(1, samples),5:F2} | {r.Sim.Progress.Level,3} | budget used {100f * spent / Mathf.Max(1f, budget),3:F0}% | visits/venue/min {visits / Mathf.Max(1f, venues) / (10f * GameClock.DayLength / 60f):F1}");
                    }
                }
            Report(sb.ToString());
        }

        [Test]
        public void ChasesFiveStars()
        {
            float best = 0f;
            Report(Play("Chases five stars: careful build, then from day 5 upgrades, decorates, cheap prices and generous staff (16 days)", null, (r, bot, rng, tick) =>
            {
                ResortSim sim = r.Sim;
                if (sim.Clock.Time < GameClock.DayLength * 5f) { bot.Step(); Attentive(r, rng); return; }
                sim.SetStaffPolicy(2);
                foreach (Placed p in r.World.Items) if (p.def.price > 0 && p.priceTier != 0) sim.SetPrice(p, 0);
                foreach (Placed p in new List<Placed>(r.World.Items))
                    if (!p.def.IsDeco && p.level < Placed.MaxLevel && sim.Economy.Money > p.UpgradeCost + 3000) { sim.Upgrade(p); return; }
                if (sim.Economy.Money > 4000 && tick % 2 == 0) r.Decorate(2);
                else bot.Step();
                Attentive(r, rng);
                if (sim.Clock.Time > GameClock.DayLength * 8f) best = Mathf.Max(best, sim.Progress.Rating);
            }, 16f) + $"  best rating after day 8: {best:F2}\n");
        }

        [Test]
        public void IgnoresEverything()
        {
            Report(Play("Ignores events and alerts: careful build but never answers anything", null, (r, bot, rng, tick) => bot.Step()));
        }
    }
}
