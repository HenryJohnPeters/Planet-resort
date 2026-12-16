using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>Names of the career statistics stamps and daily tasks are measured against.</summary>
    public static class CareerStats
    {
        // Running totals (only ever add up; undoing a construction takes its count back off).
        public const string Served = "served", FiveStar = "fiveStar", Earned = "earned", Built = "built", Deco = "deco",
            Upgrades = "upgrades", Maxed = "maxed", Restyles = "restyles", Paths = "paths", Sculpt = "sculpt",
            Events = "events", Celebs = "celebs", Weddings = "weddings", Romances = "romances", Caught = "caught",
            Ads = "ads", Days = "days", Schemes = "schemes", Postcards = "postcards", Dailies = "dailies",
            Trophies = "trophies", Stars = "stars", Challenges = "challenges";

        // Best-ever values (the highest seen in any resort).
        public const string PeakGuests = "peakGuests", PeakLevel = "peakLevel", PeakRating = "peakRating", PeakHappy = "peakHappy",
            PeakIncome = "peakIncome", Districts = "districts", ThemesUsed = "themesUsed", SchemesUsed = "schemesUsed",
            CustomUsed = "customUsed", Planets = "planets", BestStreak = "bestStreak", DecoNow = "decoNow";

        public static readonly string[] Totals = { Served, FiveStar, Earned, Built, Deco, Upgrades, Maxed, Restyles, Paths, Sculpt, Events, Celebs, Weddings, Romances, Caught, Ads, Days, Schemes, Postcards, Dailies, Trophies, Stars, Challenges };
        public static readonly string[] Peaks = { PeakGuests, PeakLevel, PeakRating, PeakHappy, PeakIncome, Districts, ThemesUsed, SchemesUsed, CustomUsed, Planets, BestStreak, DecoNow };

        /// <summary>Statistics that still count in sandbox mode (pure design, nothing money can buy).</summary>
        public static readonly string[] Creative = { Restyles, Schemes, ThemesUsed, SchemesUsed, CustomUsed };

        public static bool IsKnown(string key) => Array.IndexOf(Totals, key) >= 0 || Array.IndexOf(Peaks, key) >= 0;
        public static bool IsTotal(string key) => Array.IndexOf(Totals, key) >= 0;
    }

    [Serializable]
    public class DailyTaskSave
    {
        public string id;
        public int target;
        /// <summary>Value of the task's statistic when the task was handed out.</summary>
        public double start;
        public bool claimed;
    }

    [Serializable]
    public class DailySave
    {
        /// <summary>Local date the tasks belong to, yyyy-MM-dd.</summary>
        public string date;
        public DailyTaskSave[] tasks = new DailyTaskSave[0];
        /// <summary>Consecutive days on which all three tasks were completed, up to lastComplete.</summary>
        public int streak;
        public string lastComplete;
        public int swaps;
        /// <summary>The day's postcard (all three done) has been stamped.</summary>
        public bool posted;
    }

    /// <summary>Account-wide progress that outlives any one planet: statistics, stamps, daily postcards and the Colour Studio.</summary>
    [Serializable]
    public class CareerSave
    {
        public string[] statKeys = new string[0];
        public double[] statValues = new double[0];
        public string[] stamps = new string[0];
        public CustomScheme[] schemes = new CustomScheme[0];
        public DailySave daily = new DailySave();
        /// <summary>Rewards the player has already looked at (anything else shows a "new" dot).</summary>
        public string[] seen = new string[0];
        /// <summary>Planet star goals ever earned, so starting a planet over cannot count a star twice.</summary>
        public string[] starGoals = new string[0];
    }

    /// <summary>
    /// The player's career: what they have achieved across every planet, the Passport stamps that marks, the
    /// three daily postcard tasks, and the colour schemes they designed. Pure C#: the game attaches it to the
    /// running resort, which feeds it statistics; stamps and tasks pay their rewards into that resort.
    /// </summary>
    public sealed class Career
    {
        public const int MaxStudioSlots = 8, BaseStudioSlots = 3, TasksPerDay = 3;

        public readonly GameData Data;
        readonly Dictionary<string, double> stats = new Dictionary<string, double>();
        readonly HashSet<string> earned = new HashSet<string>();
        readonly List<string> earnedOrder = new List<string>();
        readonly HashSet<string> seen = new HashSet<string>();
        readonly HashSet<string> starGoals = new HashSet<string>();
        public readonly CustomScheme[] Schemes = new CustomScheme[MaxStudioSlots];
        public readonly DailySave Daily;

        /// <summary>Raised once per stamp, at the moment it is earned.</summary>
        public event Action<StampDef> StampEarned;
        /// <summary>A daily task has just reached its target (it can now be claimed).</summary>
        public event Action<DailyTaskSave> TaskReady;
        /// <summary>A new day's tasks were handed out.</summary>
        public event Action DailyRefreshed;
        /// <summary>A custom colour scheme changed (slot index).</summary>
        public event Action<int> SchemeChanged;

        ResortSim sim;
        bool tracking;
        int lastLifetimeGuests;
        double lastLifetimeIncome;
        readonly bool[] readyAnnounced = new bool[TasksPerDay];

        public Career(GameData data, CareerSave save = null)
        {
            Data = data;
            data.InstallCustomVariants(MaxStudioSlots);
            for (int i = 0; i < Schemes.Length; i++) Schemes[i] = new CustomScheme { name = "My colours " + (i + 1) };
            Daily = save != null && save.daily != null ? save.daily : new DailySave();
            if (Daily.tasks == null) Daily.tasks = new DailyTaskSave[0];
            if (save != null) Restore(save);
            SyncVariants();
        }

        // ------------------------------------------------------------------ statistics

        public double Stat(string key) => key != null && stats.TryGetValue(key, out double v) ? v : 0.0;

        /// <summary>Adds to a running total (negative amounts take it back, never below zero).</summary>
        public void Add(string key, double amount)
        {
            if (amount == 0.0 || string.IsNullOrEmpty(key)) return;
            stats[key] = Math.Max(0.0, Stat(key) + amount);
        }

        /// <summary>Raises a best-ever value.</summary>
        public void Peak(string key, double value)
        {
            if (value > Stat(key)) stats[key] = value;
        }

        /// <summary>True while attached to a resort that counts towards the career (any non-sandbox resort).</summary>
        public bool Tracking => sim != null && tracking;
        public ResortSim Sim => sim;

        // ------------------------------------------------------------------ stamps

        public bool Has(string stampId) => !string.IsNullOrEmpty(stampId) && earned.Contains(stampId);
        public int StampCount => earned.Count;
        public IReadOnlyList<string> EarnedInOrder => earnedOrder;

        /// <summary>An 'earn' requirement on a colour scheme, theme or path style is met (empty = no requirement).</summary>
        public bool Unlocked(string earn) => string.IsNullOrEmpty(earn) || earned.Contains(earn);

        public float StampProgress(StampDef s)
        {
            if (s == null) return 0f;
            if (Has(s.id)) return 1f;
            return Mathf.Clamp01((float)(Stat(s.stat) / Math.Max(1e-6, s.amount)));
        }

        /// <summary>Earns every stamp whose statistic has reached its target. Returns how many were earned.</summary>
        public int Evaluate()
        {
            int n = 0;
            foreach (StampDef s in Data.Stamps)
            {
                if (s == null || earned.Contains(s.id) || Stat(s.stat) < s.amount) continue;
                Earn(s);
                n++;
            }
            return n;
        }

        void Earn(StampDef s)
        {
            earned.Add(s.id);
            earnedOrder.Add(s.id);
            if (s.cash > 0 && sim != null && !sim.Sandbox) sim.Economy.Earn(s.cash, Ledger.Other);
            StampEarned?.Invoke(s);
        }

        /// <summary>Colour Studio slots available: three to start with, more from stamps.</summary>
        public int StudioSlots
        {
            get
            {
                int n = BaseStudioSlots;
                foreach (StampDef s in Data.Stamps) if (s != null && s.slots > 0 && earned.Contains(s.id)) n += s.slots;
                return Mathf.Clamp(n, 0, MaxStudioSlots);
            }
        }

        /// <summary>Colour schemes, themes and path styles a stamp unlocks.</summary>
        public void RewardsOf(StampDef s, List<string> names)
        {
            names.Clear();
            if (s == null) return;
            foreach (VariantDef v in Data.Variants) if (v.earn == s.id) names.Add(v.name + " colours");
            foreach (ThemeDef t in Data.Themes) if (t.earn == s.id) names.Add(t.name + " theme");
            foreach (PathStyleDef p in Data.Paths) if (p.earn == s.id) names.Add(p.name + " path");
            if (s.slots > 0) names.Add(s.slots == 1 ? "A Colour Studio slot" : s.slots + " Colour Studio slots");
            if (s.cash > 0) names.Add(Economy.Format(s.cash) + " gift");
        }

        // ------------------------------------------------------------------ "new" markers

        public bool Seen(string key) => seen.Contains(key);
        public void MarkSeen(string key) { if (!string.IsNullOrEmpty(key)) seen.Add(key); }

        // ------------------------------------------------------------------ Colour Studio

        /// <summary>Copies the designed schemes into the colour schemes the renderer reads.</summary>
        public void SyncVariants()
        {
            for (int i = 0; i < Schemes.Length; i++) SyncVariant(i);
        }

        void SyncVariant(int slot)
        {
            VariantDef v = Data.CustomVariant(slot);
            CustomScheme s = Schemes[slot];
            if (v == null || s == null) return;
            if (s.used) s.ApplyTo(v);
        }

        public bool SlotOpen(int slot) => slot >= 0 && slot < StudioSlots;

        /// <summary>A custom colour scheme can be worn: its slot is unlocked and has been designed.</summary>
        public bool SchemeReady(int slot) => SlotOpen(slot) && Schemes[slot].used;

        /// <summary>Stores a design in a slot and repaints everything wearing it.</summary>
        public bool SetScheme(int slot, CustomScheme design)
        {
            if (!SlotOpen(slot) || design == null) return false;
            CustomScheme s = Schemes[slot];
            bool first = !s.used;
            s.primary = Palettes.Normalise(design.primary) ?? s.primary ?? "#FFF7E8";
            s.secondary = Palettes.Normalise(design.secondary) ?? s.secondary ?? "#5EC4C9";
            s.roof = Palettes.Normalise(design.roof) ?? s.roof ?? "#FF7F66";
            s.accent = Palettes.Normalise(design.accent) ?? s.accent ?? "#FFC94A";
            if (!string.IsNullOrEmpty(design.name)) s.name = Trim(design.name, 28);
            s.used = true;
            if (first) Add(CareerStats.Schemes, 1);
            SyncVariant(slot);
            SchemeChanged?.Invoke(slot);
            return true;
        }

        static string Trim(string s, int max) { s = s.Trim(); return s.Length <= max ? s : s.Substring(0, max).TrimEnd(); }

        /// <summary>First slot that is unlocked but not designed yet, or -1.</summary>
        public int FreeSlot()
        {
            for (int i = 0; i < StudioSlots; i++) if (!Schemes[i].used) return i;
            return -1;
        }

        // ------------------------------------------------------------------ attaching to a resort

        /// <summary>
        /// Starts listening to a resort. Sandbox resorts only count towards the design statistics: anything
        /// money can buy is free there, so it would make the Passport meaningless.
        /// </summary>
        public void Attach(ResortSim s)
        {
            Detach();
            if (s == null) return;
            sim = s;
            tracking = !s.Sandbox;
            lastLifetimeGuests = s.Progress.LifetimeGuests;
            lastLifetimeIncome = s.Economy.LifetimeIncome;
            s.History.Applied += OnApplied;
            if (tracking)
            {
                s.Ships.VipLanded += OnVip;
                s.Events.Resolved += OnResolved;
                s.Events.AnimalCaught += OnCaught;
                s.Tourists.Bonded += OnBonded;
                s.Progress.Rated += OnRated;
                s.AdStarted += OnAd;
                s.DayEnded += OnDay;
                s.Awards.Ceremony += OnCeremony;
                s.Stars.Earned += OnStar;
                s.Challenges.Done += OnChallenge;
            }
            for (int i = 0; i < readyAnnounced.Length; i++) readyAnnounced[i] = TaskDone(i);
        }

        public void Detach()
        {
            if (sim == null) return;
            sim.History.Applied -= OnApplied;
            sim.Ships.VipLanded -= OnVip;
            sim.Events.Resolved -= OnResolved;
            sim.Events.AnimalCaught -= OnCaught;
            sim.Tourists.Bonded -= OnBonded;
            sim.Progress.Rated -= OnRated;
            sim.AdStarted -= OnAd;
            sim.DayEnded -= OnDay;
            sim.Awards.Ceremony -= OnCeremony;
            sim.Stars.Earned -= OnStar;
            sim.Challenges.Done -= OnChallenge;
            sim = null; tracking = false;
        }

        void OnApplied(BuildCommand c, bool undo)
        {
            int sign = undo ? -1 : 1;
            switch (c)
            {
                case RestyleCommand _: Add(CareerStats.Restyles, sign); break;
                case RestyleManyCommand m: Add(CareerStats.Restyles, sign * m.Count); break;
            }
            if (!tracking) return;
            switch (c)
            {
                case PlaceCommand p:
                    Add(p.def.IsDeco ? CareerStats.Deco : CareerStats.Built, sign);
                    break;
                case UpgradeCommand u:
                    Add(CareerStats.Upgrades, sign);
                    Placed placed = sim.World.Get(u.uid);
                    // After Do the level is the new one; after Undo it is the old one.
                    if (placed != null && placed.level == (undo ? Placed.MaxLevel - 1 : Placed.MaxLevel)) Add(CareerStats.Maxed, sign);
                    break;
                case PathAddCommand a:
                    Add(CareerStats.Paths, sign * PathLength(a.pts, sim.World.Radius));
                    break;
                case SculptCommand _:
                    Add(CareerStats.Sculpt, sign);
                    break;
            }
        }

        static double PathLength(List<Vector3> pts, float radius)
        {
            if (pts == null) return 0.0;
            double len = 0.0;
            for (int i = 1; i < pts.Count; i++) len += SphereMath.Angle(pts[i - 1], pts[i]) * radius;
            return len;
        }

        void OnVip(int tourist) => Add(CareerStats.Celebs, 1);
        void OnCaught() => Add(CareerStats.Caught, 1);
        void OnAd(AdDef ad) => Add(CareerStats.Ads, 1);
        void OnDay() => Add(CareerStats.Days, 1);
        void OnRated(int stars) { if (stars >= 5) Add(CareerStats.FiveStar, 1); }
        void OnBonded(int a, int b, byte bond) { if (bond == TBond.Love) Add(CareerStats.Romances, 1); }
        void OnCeremony(AwardCeremony c) { if (c.wins > 0) Add(CareerStats.Trophies, c.wins); }
        void OnStar(int index, ObjectiveDef goal) { if (goal != null && starGoals.Add(goal.id)) Add(CareerStats.Stars, 1); }
        void OnChallenge(ChallengeDef d, int cash, int xp) => Add(CareerStats.Challenges, 1);

        void OnResolved(EventOutcome o)
        {
            Add(CareerStats.Events, 1);
            if (o.def != null && o.def.kind == "wedding") Add(CareerStats.Weddings, 1);
        }

        /// <summary>
        /// Polls the attached resort for running totals and records, hands out a new day's tasks when the date
        /// changes, and earns any stamps now due. Call a few times a second at most; it is cheap.
        /// </summary>
        public void Tick(string today)
        {
            if (sim != null)
            {
                if (tracking)
                {
                    int g = sim.Progress.LifetimeGuests;
                    if (g > lastLifetimeGuests) Add(CareerStats.Served, g - lastLifetimeGuests);
                    lastLifetimeGuests = g;
                    double inc = sim.Economy.LifetimeIncome;
                    if (inc > lastLifetimeIncome) Add(CareerStats.Earned, inc - lastLifetimeIncome);
                    lastLifetimeIncome = inc;

                    Peak(CareerStats.PeakGuests, sim.Tourists.Population);
                    Peak(CareerStats.PeakLevel, sim.Progress.Level);
                    if (sim.Progress.RatingCount >= 20) Peak(CareerStats.PeakRating, Math.Round(sim.Progress.Rating * 10f));
                    if (sim.Tourists.Population >= 20) Peak(CareerStats.PeakHappy, Math.Round(sim.Tourists.AvgHappy));
                    Peak(CareerStats.PeakIncome, Math.Max(Economy.Sum(sim.Economy.IncomeToday), Economy.Sum(sim.Economy.IncomeYesterday)));
                    Peak(CareerStats.DecoNow, sim.World.DecoCount);
                    int districts = 0;
                    foreach (Placed p in sim.World.Items) if (p.districtBonus) districts++;
                    Peak(CareerStats.Districts, districts);
                }
                CountLooks();
            }
            if (!string.IsNullOrEmpty(today)) RefreshDaily(today, sim != null ? sim.Progress.Level : (int)Math.Max(1, Stat(CareerStats.PeakLevel)));
            Evaluate();
            for (int i = 0; i < Daily.tasks.Length && i < readyAnnounced.Length; i++)
            {
                bool done = TaskDone(i);
                if (done && !readyAnnounced[i] && !Daily.tasks[i].claimed) TaskReady?.Invoke(Daily.tasks[i]);
                readyAnnounced[i] = done;
            }
        }

        readonly HashSet<int> lookSet = new HashSet<int>();

        /// <summary>Distinct themes, colour schemes and custom schemes worn in the attached resort.</summary>
        void CountLooks()
        {
            int customs = 0;
            lookSet.Clear();
            foreach (Placed p in sim.World.Items) if (p.def.tint && !p.def.IsDeco) lookSet.Add(p.theme);
            Peak(CareerStats.ThemesUsed, lookSet.Count);
            lookSet.Clear();
            foreach (Placed p in sim.World.Items)
            {
                if (!p.def.tint || p.def.IsDeco) continue;
                lookSet.Add(p.variant);
            }
            foreach (int v in lookSet) if (v >= Data.AuthoredVariants) customs++;
            Peak(CareerStats.SchemesUsed, lookSet.Count);
            Peak(CareerStats.CustomUsed, customs);
        }

        // ------------------------------------------------------------------ daily postcards

        /// <summary>Hands out the day's three tasks if the date has changed (or none exist yet).</summary>
        public bool RefreshDaily(string today, int level)
        {
            if (Daily.date == today && Daily.tasks != null && Daily.tasks.Length == TasksPerDay) return false;
            // A streak forgives one day off: it only ends after two days in a row without a postcard.
            if (!string.IsNullOrEmpty(Daily.lastComplete) && !StreakAlive(Daily.lastComplete, today)) Daily.streak = 0;
            Daily.date = today;
            Daily.swaps = 1;
            Daily.posted = false;
            Daily.tasks = DailyPlan.Generate(Data, today, Math.Max(1, level), this);
            for (int i = 0; i < readyAnnounced.Length; i++) readyAnnounced[i] = false;
            DailyRefreshed?.Invoke();
            return true;
        }

        public double TaskProgress(int i, out int target)
        {
            target = 1;
            if (i < 0 || i >= Daily.tasks.Length) return 0.0;
            DailyTaskSave t = Daily.tasks[i];
            DailyDef d = DailyPlan.Def(Data, t.id);
            target = Math.Max(1, t.target);
            if (d == null) return 0.0;
            return Math.Max(0.0, Math.Min(target, Stat(d.stat) - t.start));
        }

        public bool TaskDone(int i) => i >= 0 && i < Daily.tasks.Length && TaskProgress(i, out int target) >= target;

        public int ClaimableTasks
        {
            get { int n = 0; for (int i = 0; i < Daily.tasks.Length; i++) if (!Daily.tasks[i].claimed && TaskDone(i)) n++; return n; }
        }

        public bool AllClaimed
        {
            get
            {
                if (Daily.tasks.Length == 0) return false;
                foreach (DailyTaskSave t in Daily.tasks) if (!t.claimed) return false;
                return true;
            }
        }

        /// <summary>Days of grace a streak allows: miss one day and it carries on; miss two and it starts again.</summary>
        public const int StreakGraceDays = 1;

        /// <summary>True if a streak last extended on 'last' can still be extended on 'today'.</summary>
        public static bool StreakAlive(string last, string today)
        {
            int gap = DailyPlan.DaysBetween(last, today);
            return gap >= 0 && gap <= 1 + StreakGraceDays;
        }

        /// <summary>True if the streak is only alive thanks to the day of grace (yesterday was missed).</summary>
        public bool StreakOnGrace(string today) =>
            Daily.streak > 0 && !string.IsNullOrEmpty(Daily.lastComplete) && DailyPlan.DaysBetween(Daily.lastComplete, today) == 1 + StreakGraceDays;

        /// <summary>Streak bonus on daily rewards: +10% per day of streak, up to +50%.</summary>
        public float StreakBonus => 1f + 0.1f * Mathf.Min(5, Daily.streak);

        /// <summary>Cash a task pays at the given resort level (before the streak bonus).</summary>
        public static int TaskCash(DailyDef d, int level)
        {
            float baseCash = 300f + 220f * Mathf.Pow(Mathf.Max(1, level), 1.18f);
            return DailyPlan.Friendly(baseCash * (d != null ? Mathf.Max(0.2f, d.reward) : 1f));
        }

        public static int TaskXp(int level) => 15 + 4 * Mathf.Max(1, level);

        /// <summary>
        /// Claims a finished task: pays cash and experience into the attached resort. If it was the last of the
        /// day's three, the day's postcard is stamped (and the streak extended). Returns false if not claimable.
        /// </summary>
        public bool Claim(int i, out int cash, out bool postcard)
        {
            cash = 0; postcard = false;
            if (sim == null || sim.Sandbox || i < 0 || i >= Daily.tasks.Length) return false;
            DailyTaskSave t = Daily.tasks[i];
            if (t.claimed || !TaskDone(i)) return false;
            t.claimed = true;
            cash = Mathf.RoundToInt(TaskCash(DailyPlan.Def(Data, t.id), sim.Progress.Level) * StreakBonus);
            sim.Economy.Earn(cash, Ledger.Other);
            int reward = sim.Progress.AddXp(TaskXp(sim.Progress.Level));
            if (reward > 0) sim.Economy.Earn(reward, Ledger.Other);
            Add(CareerStats.Dailies, 1);
            if (AllClaimed && !Daily.posted)
            {
                Daily.posted = true;
                postcard = true;
                Daily.streak = !string.IsNullOrEmpty(Daily.lastComplete) && StreakAlive(Daily.lastComplete, Daily.date) && Daily.lastComplete != Daily.date ? Daily.streak + 1 : 1;
                Daily.lastComplete = Daily.date;
                Add(CareerStats.Postcards, 1);
                Peak(CareerStats.BestStreak, Daily.streak);
            }
            Evaluate();
            return true;
        }

        /// <summary>Swaps one unfinished task for a different one (once a day).</summary>
        public bool Swap(int i)
        {
            if (Daily.swaps <= 0 || i < 0 || i >= Daily.tasks.Length) return false;
            DailyTaskSave t = Daily.tasks[i];
            if (t.claimed || TaskDone(i)) return false;
            int level = sim != null ? sim.Progress.Level : (int)Math.Max(1, Stat(CareerStats.PeakLevel));
            DailyTaskSave fresh = DailyPlan.Replacement(Data, Daily, i, level, this);
            if (fresh == null) return false;
            Daily.tasks[i] = fresh;
            Daily.swaps--;
            readyAnnounced[i] = false;
            return true;
        }

        // ------------------------------------------------------------------ persistence

        public CareerSave ToSave()
        {
            var keys = new List<string>(stats.Keys);
            keys.Sort(StringComparer.Ordinal);
            var values = new double[keys.Count];
            for (int i = 0; i < keys.Count; i++) values[i] = stats[keys[i]];
            var schemes = new CustomScheme[Schemes.Length];
            for (int i = 0; i < schemes.Length; i++) schemes[i] = Schemes[i].Clone();
            var seenList = new List<string>(seen);
            seenList.Sort(StringComparer.Ordinal);
            return new CareerSave
            {
                statKeys = keys.ToArray(), statValues = values, stamps = earnedOrder.ToArray(), schemes = schemes,
                daily = Daily, seen = seenList.ToArray(), starGoals = SortedArray(starGoals)
            };
        }

        static string[] SortedArray(HashSet<string> set)
        {
            var list = new List<string>(set);
            list.Sort(StringComparer.Ordinal);
            return list.ToArray();
        }

        void Restore(CareerSave s)
        {
            if (s.starGoals != null) foreach (string g in s.starGoals) if (!string.IsNullOrEmpty(g)) starGoals.Add(g);
            if (s.statKeys != null && s.statValues != null)
                for (int i = 0; i < s.statKeys.Length && i < s.statValues.Length; i++)
                    if (!string.IsNullOrEmpty(s.statKeys[i]) && !double.IsNaN(s.statValues[i]) && !double.IsInfinity(s.statValues[i])) stats[s.statKeys[i]] = Math.Max(0.0, s.statValues[i]);
            if (s.stamps != null)
                foreach (string id in s.stamps)
                    if (!string.IsNullOrEmpty(id) && earned.Add(id)) earnedOrder.Add(id);
            if (s.schemes != null)
                for (int i = 0; i < s.schemes.Length && i < Schemes.Length; i++)
                {
                    CustomScheme c = s.schemes[i];
                    if (c == null) continue;
                    if (c.used && (Palettes.Normalise(c.primary) == null || Palettes.Normalise(c.secondary) == null || Palettes.Normalise(c.roof) == null || Palettes.Normalise(c.accent) == null)) continue;
                    Schemes[i] = c.Clone();
                    if (string.IsNullOrEmpty(Schemes[i].name)) Schemes[i].name = "My colours " + (i + 1);
                }
            if (s.seen != null) foreach (string k in s.seen) if (!string.IsNullOrEmpty(k)) seen.Add(k);
        }
    }
}
