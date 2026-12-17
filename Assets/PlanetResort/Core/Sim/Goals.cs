using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    // Longer-term goals on top of the objective chain: the planet's three stars, the Resort Awards at the end
    // of every season, and the optional challenges the board offers now and then. All three are in-game-time
    // only (no real-world timers), never take anything away, and are switched off in sandbox mode.

    [Serializable]
    public class AwardsSave
    {
        public int season;
        public double ratingSum; public int ratingCount;
        public double happySum; public int happySamples;
        public double cleanSum; public int cleanSamples;
        public double queueSum; public int queueSamples;
        public int servedStart;
        public double profit;
        public int goodEvents;
        /// <summary>Last season's average rating (stars x 10), or -1 before the first ceremony.</summary>
        public float lastRating = -1f;
        public int trophies, ceremonies;
        /// <summary>False in saves from before the awards existed (Unity fills missing objects with defaults).</summary>
        public bool started;

        public AwardsSave Clone() => (AwardsSave)MemberwiseClone();
    }

    [Serializable]
    public class ChallengeSave
    {
        public string id;
        public int target;
        public double start;
        public float left, offer, cooldown;
        public bool active;
        public int completed;
    }

    /// <summary>One category's result at a ceremony.</summary>
    public sealed class AwardResult
    {
        public AwardDef def;
        public bool won;
        public double value, target;
        /// <summary>Two rival resorts nominated alongside the player's.</summary>
        public string[] rivals;
        public int cash, xp;
        public string line;

        /// <summary>How the resort did, as a person would say it ("4.3 stars", "1,240 guests").</summary>
        public string ValueText => SeasonAwards.Format(def.stat, value);
        public string TargetText => SeasonAwards.Format(def.stat, target);
    }

    /// <summary>The end-of-season Resort Awards: every category, in the order they are read out.</summary>
    public sealed class AwardCeremony
    {
        public int season;
        public readonly List<AwardResult> results = new List<AwardResult>();
        public int cash, xp, wins;
        public string resort;
    }

    /// <summary>
    /// Every few in-game days the galaxy's tourism board holds the Resort Awards. Each category is judged on how
    /// the resort did that season against a target that grows with its level; winners take prize money and
    /// experience, and a booby prize (no money, all dignity) now and then makes the ceremony worth watching.
    /// </summary>
    public sealed class SeasonAwards
    {
        public const int SeasonDays = 5;
        const int MaxCategories = 4;

        public AwardsSave State = new AwardsSave();
        public event Action<AwardCeremony> Ceremony;

        readonly ResortSim sim;

        public SeasonAwards(ResortSim sim)
        {
            this.sim = sim;
            sim.Progress.Rated += stars => { State.ratingSum += stars; State.ratingCount++; };
            sim.Events.Resolved += o => { if (o != null && o.good) State.goodEvents++; };
        }

        public bool Enabled => !sim.Sandbox && sim.Data.Awards.Length > 0;
        public int Season => sim.Clock.Day / SeasonDays;
        /// <summary>In-game days left before the next ceremony (fractional).</summary>
        public float DaysLeft => (float)((Season + 1) * SeasonDays - sim.Clock.Time / GameClock.DayLength);

        /// <summary>Called when a new season starts without a ceremony (new resort or loaded save).</summary>
        internal void Begin()
        {
            State.started = true;
            State.season = Season;
            State.servedStart = sim.Progress.LifetimeGuests;
        }

        internal void Sample()
        {
            TouristSim t = sim.Tourists;
            if (t.Population >= 5) { State.happySum += t.AvgHappy; State.happySamples++; }
            float clean = 0f; int n = 0;
            foreach (Placed p in sim.World.Items) if (!p.def.IsDeco) { clean += p.cleanliness; n++; }
            if (n > 0) { State.cleanSum += clean / n; State.cleanSamples++; }
            if (t.Population >= 5) { State.queueSum += t.QueuePressure; State.queueSamples++; }
        }

        /// <summary>Called after the books close for the day; holds the ceremony when a season has ended.</summary>
        internal void DayEnded()
        {
            float spent = 0f;
            for (int i = 0; i < Ledger.ExpenseCount; i++) if (i != Ledger.Construction) spent += sim.Economy.ExpenseYesterday[i];
            State.profit += Economy.Sum(sim.Economy.IncomeYesterday) - spent;
            if (Season <= State.season) return;
            AwardCeremony c = Enabled ? Judge() : null;
            Reset();
            if (c == null) return;
            sim.Radio.Say(c.wins > 0 ? "awards.win" : "awards.none", null, null, 5f);
            Ceremony?.Invoke(c);
        }

        void Reset()
        {
            float rating = State.ratingCount >= 10 ? (float)(State.ratingSum / State.ratingCount * 10.0) : State.lastRating;
            int trophies = State.trophies, ceremonies = State.ceremonies;
            State = new AwardsSave { lastRating = rating, trophies = trophies, ceremonies = ceremonies };
            Begin();
        }

        /// <summary>Judges the season that just ended. Returns null if there was too little going on to judge.</summary>
        public AwardCeremony Judge()
        {
            int served = sim.Progress.LifetimeGuests - State.servedStart;
            if (served < 5 || sim.Progress.Level < 2) return null;
            int level = sim.Progress.Level;
            var rng = new Rng(Rng.Hash(sim.Planet.seed * 31 + 7, State.season * 977 + 11));
            var c = new AwardCeremony { season = State.season + 1, resort = sim.Planet.name };

            var pool = new List<AwardDef>();
            AwardDef overall = null;
            foreach (AwardDef d in sim.Data.Awards)
            {
                if (d == null || d.booby || level < d.minLevel) continue;
                if (d.stat == "overall") { overall = d; continue; }
                if (Measure(d.stat, out _)) pool.Add(d);
            }
            for (int i = pool.Count - 1; i > 0; i--) { int j = rng.Range(0, i + 1); AwardDef tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp; }
            if (pool.Count > MaxCategories) pool.RemoveRange(MaxCategories, pool.Count - MaxCategories);
            // Keep the categories in the order the content lists them, so ceremonies read the same way each time.
            pool.Sort((a, b) => Array.IndexOf(sim.Data.Awards, a).CompareTo(Array.IndexOf(sim.Data.Awards, b)));
            foreach (AwardDef d in pool) Add(c, d, level, ref rng);

            foreach (AwardDef d in sim.Data.Awards)
            {
                if (d == null || !d.booby || level < d.minLevel || !Measure(d.stat, out double v)) continue;
                if (!Passes(d, v, Target(d, level))) continue;
                Add(c, d, level, ref rng);
                break; // one joke a night is plenty
            }

            if (overall != null && pool.Count > 0) Add(c, overall, level, ref rng);
            if (c.results.Count == 0) return null;

            foreach (AwardResult r in c.results)
            {
                if (!r.won || r.def.booby) continue;
                c.wins++;
                if (r.cash > 0) sim.Economy.Earn(r.cash, Ledger.Other);
                int bonus = sim.Progress.AddXp(r.xp);
                if (bonus > 0) sim.Economy.Earn(bonus, Ledger.Other);
                c.cash += r.cash + bonus; c.xp += r.xp;
            }
            State.trophies += c.wins;
            State.ceremonies++;
            return c;
        }

        void Add(AwardCeremony c, AwardDef d, int level, ref Rng rng)
        {
            double value;
            if (d.stat == "overall")
            {
                int judged = 0, won = 0;
                foreach (AwardResult r in c.results) if (!r.def.booby) { judged++; if (r.won) won++; }
                value = judged == 0 ? 0.0 : 100.0 * won / judged;
            }
            else Measure(d.stat, out value);
            double target = Target(d, level);
            var r2 = new AwardResult { def = d, value = value, target = target, won = Passes(d, value, target), rivals = Rivals(ref rng) };
            if (r2.won && !d.booby)
            {
                r2.cash = PrizeCash(level, d.cash);
                r2.xp = d.xp + 5 * level;
            }
            string line = r2.won ? d.win : d.lose;
            r2.line = string.IsNullOrEmpty(line) ? "" : line.Replace("{0}", r2.rivals[0]).Replace("{1}", c.resort ?? "your resort");
            c.results.Add(r2);
        }

        static bool Passes(AwardDef d, double value, double target) => d.below ? value <= target : value >= target;

        string[] Rivals(ref Rng rng)
        {
            string[] all = sim.Data.Rivals;
            if (all == null || all.Length == 0) return new[] { "Club Meteor", "Hotel Nebula" };
            int a = rng.Range(0, all.Length), b = all.Length > 1 ? (a + 1 + rng.Range(0, all.Length - 1)) % all.Length : a;
            return new[] { all[a], all[b] };
        }

        /// <summary>Prize money for one category at a resort level.</summary>
        public static int PrizeCash(int level, float multiple) =>
            DailyPlan.Friendly((400f + 300f * Mathf.Pow(Mathf.Max(1, level), 1.2f)) * Mathf.Max(0.1f, multiple));

        public static double Target(AwardDef d, int level)
        {
            double t = d.amount + d.perLevel * Math.Pow(Mathf.Max(1, level), d.power <= 0f ? 1f : d.power);
            return Scaled(d.stat) ? DailyPlan.Friendly((float)t) : Math.Round(t);
        }

        /// <summary>Counts that grow with the resort get friendly round targets; ratings and percentages do not.</summary>
        static bool Scaled(string stat) => stat == "served" || stat == "profit" || stat == "deco" || stat == "events";

        /// <summary>This season's value for a statistic. False if there is not enough to judge it on yet.</summary>
        public bool Measure(string stat, out double value)
        {
            value = 0.0;
            AwardsSave s = State;
            switch (stat)
            {
                case "rating":
                    if (s.ratingCount < 10) return false;
                    value = Math.Round(s.ratingSum / s.ratingCount * 10.0); return true;
                case "improved":
                    if (s.ratingCount < 10 || s.lastRating < 0f) return false;
                    value = Math.Round(s.ratingSum / s.ratingCount * 10.0 - s.lastRating); return true;
                case "happy":
                    if (s.happySamples < 5) return false;
                    value = Math.Round(s.happySum / s.happySamples); return true;
                case "clean":
                    if (s.cleanSamples < 5) return false;
                    value = Math.Round(s.cleanSum / s.cleanSamples * 100.0); return true;
                case "queue":
                    if (s.queueSamples < 5) return false;
                    value = Math.Round(s.queueSum / s.queueSamples, 1); return true;
                case "served": value = Math.Max(0, sim.Progress.LifetimeGuests - s.servedStart); return true;
                case "profit": value = Math.Round(s.profit); return true;
                case "deco": value = sim.World.DecoCount; return true;
                case "events": value = s.goodEvents; return true;
            }
            return false;
        }

        public static string Format(string stat, double v)
        {
            switch (stat)
            {
                case "rating": return (v / 10.0).ToString("0.0") + " stars";
                case "improved": return (v >= 0 ? "+" : "") + (v / 10.0).ToString("0.0") + " stars";
                case "happy": return v.ToString("0") + "% happy";
                case "clean": return v.ToString("0") + "% clean";
                case "queue": return "queues " + v.ToString("0.0") + " deep";
                case "served": return v.ToString("N0") + " guests";
                case "profit": return Economy.Format(v) + " profit";
                case "deco": return v.ToString("N0") + " decorations";
                case "events": return v.ToString("N0") + " happy endings";
                case "overall": return v.ToString("0") + "% of categories";
            }
            return v.ToString("N0");
        }
    }

    /// <summary>
    /// A planet's three optional star goals. They stay on the planet card for good, so there is always a reason
    /// to go back to a world and make it better, and a stiff test for a resort that has outgrown its objectives.
    /// </summary>
    public sealed class PlanetStars
    {
        public readonly ObjectiveDef[] Goals;
        public int Mask;
        public event Action<int, ObjectiveDef> Earned;

        readonly ResortSim sim;

        public PlanetStars(ResortSim sim)
        {
            this.sim = sim;
            Goals = sim.Data.GoalsFor(sim.Planet.id);
        }

        public bool Has(int i) => i >= 0 && i < 31 && (Mask & (1 << i)) != 0;
        public int Count { get { int n = 0; for (int i = 0; i < Goals.Length; i++) if (Has(i)) n++; return n; } }

        public float Progress(int i, out int current)
        {
            current = 0;
            return i >= 0 && i < Goals.Length ? sim.ObjectiveProgress(Goals[i], out current) : 0f;
        }

        internal void Check()
        {
            if (sim.Sandbox) return;
            for (int i = 0; i < Goals.Length && i < 31; i++)
            {
                if (Has(i) || Goals[i] == null || Progress(i, out _) < 1f) continue;
                Mask |= 1 << i;
                ObjectiveDef g = Goals[i];
                if (g.reward > 0) sim.Economy.Earn(g.reward, Ledger.Other);
                int bonus = sim.Progress.AddXp(g.xp);
                if (bonus > 0) sim.Economy.Earn(bonus, Ledger.Other);
                sim.Radio.Say("star.earned", g.title, null, 5f);
                Earned?.Invoke(i, g);
            }
        }

        /// <summary>Stars a saved planet has (for the planet picker, without loading the planet).</summary>
        public static int CountIn(PlanetSave s, int goals)
        {
            if (s == null) return 0;
            int n = 0;
            for (int i = 0; i < goals && i < 31; i++) if ((s.stars & (1 << i)) != 0) n++;
            return n;
        }
    }

    /// <summary>
    /// Every so often the resort's board suggests a challenge: "wave off 120 guests by tomorrow evening". Taking it
    /// on is optional, the clock is in-game time only, success pays cash and experience, and running out of time
    /// costs nothing at all. Nothing is offered before level 3 or in sandbox mode.
    /// </summary>
    public sealed class ChallengeBoard
    {
        /// <summary>In-game seconds an offer waits for an answer.</summary>
        public const float OfferSeconds = 180f;

        public ChallengeDef Def { get; private set; }
        public int Target { get; private set; }
        public bool Active { get; private set; }
        public float TimeLeft { get; private set; }
        public float OfferLeft { get; private set; }
        public float Cooldown = 360f;
        public int Completed;
        /// <summary>Off (a player setting): nothing new is offered and a pending offer is withdrawn. A challenge already
        /// accepted runs to the end.</summary>
        public bool Enabled = true;
        double start;
        string lastId;

        public event Action<ChallengeDef> Offered, Accepted, Expired, Failed;
        /// <summary>A challenge was met: the def, the cash and the experience paid.</summary>
        public event Action<ChallengeDef, int, int> Done;

        readonly ResortSim sim;
        Rng rng;

        public ChallengeBoard(ResortSim sim, uint seed) { this.sim = sim; rng = new Rng(seed); }

        public bool Offering => Def != null && !Active;

        public double Current => Def == null ? 0.0 : Def.gain ? Math.Max(0.0, sim.Measure(Def.kind, Def.target) - start) : sim.Measure(Def.kind, Def.target);
        public float Progress01 => Def == null ? 0f : Mathf.Clamp01((float)(Current / Math.Max(1, Target)));
        public string Text => Def == null ? "" : Describe(Def, Target);

        /// <summary>The task with its target filled in (ratings read as stars, everything else as a count).</summary>
        public static string Describe(ChallengeDef d, int target) =>
            (d.text ?? "").Replace("{0}", d.kind == "rating" ? (target / 10f).ToString("0.0") : target.ToString("N0"));

        public int RewardCash => Def == null ? 0 : CashFor(Def, sim.Progress.Level);
        public int RewardXp => 20 + 5 * Mathf.Max(1, sim.Progress.Level);

        public static int CashFor(ChallengeDef d, int level) =>
            DailyPlan.Friendly((400f + 300f * Mathf.Pow(Mathf.Max(1, level), 1.2f)) * Mathf.Max(0.2f, d.reward));

        public static int TargetFor(ChallengeDef d, int level)
        {
            float t = d.amount + d.perLevel * Mathf.Pow(Mathf.Max(1, level), d.power <= 0f ? 1f : d.power);
            return d.gain ? DailyPlan.Friendly(t) : Mathf.Max(1, Mathf.RoundToInt(t));
        }

        internal void Tick(float dt)
        {
            if (sim.Sandbox) return;
            if (!Enabled && Offering) { Clear(Cooldown); return; }
            if (Def == null)
            {
                if (!Enabled) return;
                Cooldown -= dt;
                if (Cooldown > 0f) return;
                Cooldown = 120f; // try again shortly if nothing fits yet
                ChallengeDef d = Pick();
                if (d != null) Offer(d);
                return;
            }
            if (!Active)
            {
                OfferLeft -= dt;
                if (OfferLeft <= 0f) { ChallengeDef d = Def; Clear(rng.Range(420f, 720f)); Expired?.Invoke(d); }
                return;
            }
            TimeLeft -= dt;
            if (Current >= Target) Finish();
            else if (TimeLeft <= 0f) { ChallengeDef d = Def; Clear(rng.Range(600f, 960f)); Failed?.Invoke(d); }
        }

        ChallengeDef Pick()
        {
            int level = sim.Progress.Level;
            float total = 0f;
            ChallengeDef pick = null;
            foreach (ChallengeDef d in sim.Data.Challenges)
            {
                if (d == null || d.id == lastId || level < d.minLevel || !Possible(d, level)) continue;
                float w = Mathf.Max(0.01f, d.weight);
                total += w;
                if (rng.Value * total < w) pick = d;
            }
            return pick;
        }

        bool Possible(ChallengeDef d, int level)
        {
            if (d.kind == "build")
            {
                BuildingDef want = sim.Data.Building(d.target);
                if (want == null || !sim.IsUnlocked(want) || !sim.Offers(want)) return false;
            }
            if (d.kind == "buildCat")
            {
                bool any = false;
                foreach (BuildingDef b in sim.Data.Buildings) if (b.cat == d.target && sim.Offers(b) && sim.IsUnlocked(b)) { any = true; break; }
                if (!any) return false;
            }
            // A "reach" challenge that is already met is no challenge; nor is a mood test in an empty resort.
            if (!d.gain && sim.Measure(d.kind, d.target) >= TargetFor(d, level)) return false;
            if ((d.kind == "happiness" || d.kind == "rating") && sim.Tourists.Population < 15) return false;
            return true;
        }

        /// <summary>Offers a specific challenge (also used by tests).</summary>
        public void Offer(ChallengeDef d)
        {
            if (d == null) return;
            Def = d; Active = false; lastId = d.id;
            Target = TargetFor(d, sim.Progress.Level);
            OfferLeft = OfferSeconds;
            TimeLeft = Mathf.Max(30f, d.days * GameClock.DayLength);
            Offered?.Invoke(d);
        }

        public bool Accept()
        {
            if (!Offering) return false;
            Active = true;
            start = sim.Measure(Def.kind, Def.target);
            TimeLeft = Mathf.Max(30f, Def.days * GameClock.DayLength);
            sim.Radio.Say("challenge.accept", Def.title, null, 30f);
            Accepted?.Invoke(Def);
            return true;
        }

        /// <summary>"Not now": the offer goes away and the board waits a good while before asking again.</summary>
        public void Decline()
        {
            if (!Offering) return;
            Clear(rng.Range(720f, 1080f));
        }

        /// <summary>Gives up on an accepted challenge. No penalty, just a longer wait for the next.</summary>
        public void Abandon()
        {
            if (!Active) return;
            Clear(rng.Range(720f, 1080f));
        }

        void Finish()
        {
            ChallengeDef d = Def;
            int cash = RewardCash, xp = RewardXp;
            Clear(rng.Range(600f, 960f));
            Completed++;
            sim.Economy.Earn(cash, Ledger.Other);
            int bonus = sim.Progress.AddXp(xp);
            if (bonus > 0) sim.Economy.Earn(bonus, Ledger.Other);
            sim.Radio.Say("challenge.done", d.title, null, 5f);
            Done?.Invoke(d, cash + bonus, xp);
        }

        void Clear(float cooldown)
        {
            Def = null; Active = false; Target = 0; TimeLeft = 0f; OfferLeft = 0f; start = 0.0;
            Cooldown = cooldown;
        }

        public ChallengeSave ToSave() => new ChallengeSave
        {
            id = Def != null ? Def.id : null, target = Target, start = start, left = TimeLeft, offer = OfferLeft,
            cooldown = Cooldown, active = Active, completed = Completed
        };

        public void Restore(ChallengeSave s)
        {
            if (s == null) return;
            Completed = Math.Max(0, s.completed);
            Cooldown = s.cooldown > 0f ? s.cooldown : Cooldown;
            ChallengeDef d = sim.Data.Find(sim.Data.Challenges, c => c != null && c.id == s.id);
            if (d == null) return;
            Def = d; lastId = d.id; Target = Math.Max(1, s.target); start = s.start; Active = s.active;
            TimeLeft = s.left; OfferLeft = s.offer;
            if (!Active && OfferLeft <= 0f) Clear(Cooldown);
        }
    }
}
