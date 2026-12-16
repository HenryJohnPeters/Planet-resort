using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>Planet time. One in-game day lasts DayLength real seconds at 1x speed.</summary>
    public sealed class GameClock
    {
        public const float DayLength = 480f;
        public const float AxialTilt = 0.22f;

        public double Time;
        /// <summary>0 = paused, otherwise a multiplier (1, 2, 3).</summary>
        public int Speed = 1;

        public int Day => (int)(Time / DayLength);
        public float Day01 => (float)((Time / DayLength) % 1.0);

        /// <summary>Direction from the planet centre toward the sun. The sun circles the equator once per day.</summary>
        public Vector3 SunDir
        {
            get
            {
                float a = Day01 * Mathf.PI * 2f;
                return new Vector3(Mathf.Cos(a), AxialTilt, Mathf.Sin(a)).normalized;
            }
        }

        /// <summary>-1 (midnight) .. 1 (noon) at a point on the surface.</summary>
        public float Daylight(Vector3 dir) => Vector3.Dot(dir, SunDir);

        public bool IsNight(Vector3 dir) => Daylight(dir) < -0.08f;

        /// <summary>Local solar time in hours (0..24) at a point; noon is when the sun is overhead.</summary>
        public float LocalHour(Vector3 dir)
        {
            Vector3 s = SunDir;
            float d = Mathf.Atan2(dir.z, dir.x) - Mathf.Atan2(s.z, s.x);
            float h = 12f - d * 24f / (Mathf.PI * 2f);
            h %= 24f; if (h < 0f) h += 24f;
            return h;
        }

        public static string FormatHour(float hour)
        {
            int h = Mathf.FloorToInt(hour) % 24, m = Mathf.FloorToInt((hour - Mathf.Floor(hour)) * 60f);
            return h.ToString("00") + ":" + (m / 10 * 10).ToString("00");
        }
    }

    public static class Ledger
    {
        public const int Fares = 0, Stay = 1, Food = 2, Fun = 3, Relax = 4, Shop = 5, Night = 6, Other = 7, IncomeCount = 8;
        public const int Construction = 0, Upkeep = 1, Wages = 2, Advertising = 3, Misc = 4, ExpenseCount = 5;
        public static readonly string[] IncomeNames = { "Arrival fares", "Accommodation", "Food & drink", "Attractions", "Spas & pools", "Shops", "Nightlife", "Events & other" };
        public static readonly string[] ExpenseNames = { "Construction", "Upkeep", "Wages", "Advertising", "Other" };

        /// <summary>
        /// Running costs: what it takes to keep the doors open. Construction is an investment and Misc holds one-offs
        /// (event damage, buying a planet), so neither says anything about how well the resort trades.
        /// </summary>
        public static bool IsRunningCost(int expense) => expense == Upkeep || expense == Wages || expense == Advertising;

        public static int IncomeFor(string cat)
        {
            switch (cat)
            {
                case "stay": return Stay;
                case "food": return Food;
                case "pool": case "spa": return Relax;
                case "shop": return Shop;
                case "night": return Night;
                case "ride": case "future": case "landmark": return Fun;
                default: return Other;
            }
        }
    }

    /// <summary>Money and the daily books. Sandbox mode makes everything free without special-casing callers.</summary>
    public sealed class Economy
    {
        public double Money;
        public bool Sandbox;
        public readonly float[] IncomeToday = new float[Ledger.IncomeCount];
        public readonly float[] ExpenseToday = new float[Ledger.ExpenseCount];
        public readonly float[] IncomeYesterday = new float[Ledger.IncomeCount];
        public readonly float[] ExpenseYesterday = new float[Ledger.ExpenseCount];
        public double LifetimeIncome;
        /// <summary>
        /// Smoothed operating net income per in-game second (takings minus running costs), for the HUD trend arrow
        /// and offline earnings. Windfalls, rewards, construction and one-off costs are left out.
        /// </summary>
        public float NetRate;

        /// <summary>
        /// Operating books for today and yesterday: takings from guests, running costs, and the in-game seconds each
        /// day's figures cover. Unlike the ledgers these leave out rewards and windfalls, so they say what the resort
        /// actually earns while it runs.
        /// </summary>
        public float TakingsToday, TakingsYesterday, RunningCostToday, RunningCostYesterday, SecondsToday, SecondsYesterday;

        /// <summary>In-game seconds of trading the operating books cover (up to two days).</summary>
        public float OperatingSeconds => SecondsToday + SecondsYesterday;

        /// <summary>Operating net per in-game second over today and yesterday; 0 until a minute of trading is on the books.</summary>
        public float OperatingRate
        {
            get
            {
                float s = OperatingSeconds;
                return s < 60f ? 0f : (TakingsToday + TakingsYesterday - RunningCostToday - RunningCostYesterday) / s;
            }
        }

        public event Action<float, Vector3, bool> Earned; // amount, where, hasLocation
        public event Action MoneyChanged;

        float rateAccum, rateTime;

        public bool CanAfford(int cost) => Sandbox || cost <= 0 || Money >= cost;

        /// <summary>Books income. Anything in <see cref="Ledger.Other"/> counts as a windfall (see the overload).</summary>
        public void Earn(float amount, int category, Vector3 at = default, bool located = false)
            => Earn(amount, category, at, located, category != Ledger.Other);

        /// <summary>
        /// Books income. 'operating' marks takings from guests; one-off windfalls (rewards, event prizes, the offline
        /// bonus) are paid and booked but kept out of the income rate and the operating books, so they can never
        /// inflate the next offline payment or count as a day's takings.
        /// </summary>
        public void Earn(float amount, int category, Vector3 at, bool located, bool operating)
        {
            if (amount <= 0f) return;
            Money += amount; LifetimeIncome += amount;
            IncomeToday[category] += amount;
            if (operating) { rateAccum += amount; TakingsToday += amount; }
            Earned?.Invoke(amount, at, located);
            MoneyChanged?.Invoke();
        }

        /// <summary>Negative amounts are refunds and reduce the day's expense in the same category.</summary>
        public void Spend(float amount, int category)
        {
            if (amount == 0f) return;
            if (!Sandbox) Money -= amount;
            ExpenseToday[category] += amount;
            if (Ledger.IsRunningCost(category)) { rateAccum -= amount; RunningCostToday += amount; }
            MoneyChanged?.Invoke();
        }

        public void Tick(float dt)
        {
            SecondsToday += dt;
            rateTime += dt;
            if (rateTime >= 10f)
            {
                float r = rateAccum / rateTime;
                NetRate = NetRate == 0f ? r : Mathf.Lerp(NetRate, r, 0.3f);
                rateAccum = 0f; rateTime = 0f;
            }
        }

        public void EndDay()
        {
            Array.Copy(IncomeToday, IncomeYesterday, IncomeToday.Length);
            Array.Copy(ExpenseToday, ExpenseYesterday, ExpenseToday.Length);
            Array.Clear(IncomeToday, 0, IncomeToday.Length);
            Array.Clear(ExpenseToday, 0, ExpenseToday.Length);
            TakingsYesterday = TakingsToday; RunningCostYesterday = RunningCostToday; SecondsYesterday = SecondsToday;
            TakingsToday = RunningCostToday = SecondsToday = 0f;
        }

        public BooksSave SaveBooks() => new BooksSave
        {
            incomeToday = (float[])IncomeToday.Clone(), expenseToday = (float[])ExpenseToday.Clone(),
            incomeYesterday = (float[])IncomeYesterday.Clone(), expenseYesterday = (float[])ExpenseYesterday.Clone(),
            takingsToday = TakingsToday, takingsYesterday = TakingsYesterday,
            runningToday = RunningCostToday, runningYesterday = RunningCostYesterday,
            secondsToday = SecondsToday, secondsYesterday = SecondsYesterday
        };

        /// <summary>Restores the books from a save. Saves from before the books were kept leave them empty.</summary>
        public void RestoreBooks(BooksSave b)
        {
            if (b == null) return;
            CopyInto(b.incomeToday, IncomeToday); CopyInto(b.expenseToday, ExpenseToday);
            CopyInto(b.incomeYesterday, IncomeYesterday); CopyInto(b.expenseYesterday, ExpenseYesterday);
            TakingsToday = Finite(b.takingsToday); TakingsYesterday = Finite(b.takingsYesterday);
            RunningCostToday = Finite(b.runningToday); RunningCostYesterday = Finite(b.runningYesterday);
            SecondsToday = Mathf.Max(0f, Finite(b.secondsToday)); SecondsYesterday = Mathf.Max(0f, Finite(b.secondsYesterday));
        }

        static float Finite(float v) => float.IsNaN(v) || float.IsInfinity(v) ? 0f : v;

        static void CopyInto(float[] from, float[] to)
        {
            if (from == null) return;
            for (int i = 0; i < to.Length && i < from.Length; i++) to[i] = Finite(from[i]);
        }

        public static float Sum(float[] a) { float s = 0f; for (int i = 0; i < a.Length; i++) s += a[i]; return s; }

        public static string Format(double amount)
        {
            double a = Math.Abs(amount);
            string sign = amount < 0 ? "-" : "";
            if (a >= 1e9) return sign + (a / 1e9).ToString("0.##") + "B";
            if (a >= 1e6) return sign + (a / 1e6).ToString("0.##") + "M";
            if (a >= 1e4) return sign + (a / 1e3).ToString("0.#") + "K";
            return sign + Math.Floor(a).ToString("0");
        }
    }

    [Serializable]
    public class Review
    {
        public string author, species, text;
        public int stars;
        public int day;
    }

    /// <summary>Level, reputation, objectives and the review feed.</summary>
    public sealed class Progression
    {
        public int Level = 1;
        public int Xp;
        /// <summary>Average of recent reviews, 1..5 (0 until the first review).</summary>
        public float Rating;
        public int RatingCount;
        public int ObjectiveIndex;
        public int LifetimeGuests;
        public readonly List<Review> Reviews = new List<Review>();
        public const int MaxReviews = 40;
        /// <summary>The rating is the average of this many most recent reviews.</summary>
        public const int RatingWindow = 60;

        public event Action<int> LevelUp;
        public event Action<ObjectiveDef> ObjectiveDone;
        public event Action<Review> Reviewed;
        /// <summary>Every departing guest's star rating, written review or not.</summary>
        public event Action<int> Rated;

        readonly GameData data;
        readonly Queue<int> recentStars = new Queue<int>();
        /// <summary>Objectives already completed that sit later in the list (after content reorders them).</summary>
        readonly HashSet<string> doneAhead = new HashSet<string>();
        int starSum;

        public Progression(GameData data) { this.data = data; }

        public float Rating01 => RatingCount == 0 ? 0.35f : Mathf.Clamp01((Rating - 1f) / 4f);
        public int XpForNext => data.XpForLevel(Level + 1);
        public int XpForCurrent => data.XpForLevel(Level);
        public float LevelProgress => Mathf.Clamp01((Xp - XpForCurrent) / (float)Mathf.Max(1, XpForNext - XpForCurrent));
        public ObjectiveDef CurrentObjective => ObjectiveIndex < data.Objectives.Length ? data.Objectives[ObjectiveIndex] : null;
        public string LevelTitle => Level - 2 >= 0 && Level - 2 < data.Levels.Length ? data.Levels[Level - 2].title : (Level == 1 ? "Empty Rock" : "Galactic Legend");

        public bool Unlocked(int requiredLevel, bool sandbox) => sandbox || Level >= requiredLevel;

        /// <summary>Returns the money rewards earned by any level-ups.</summary>
        public int AddXp(int amount)
        {
            if (amount <= 0) return 0;
            Xp += amount;
            int reward = 0;
            while (Xp >= data.XpForLevel(Level + 1))
            {
                Level++;
                int i = Level - 2;
                reward += i < data.Levels.Length ? data.Levels[i].reward : 2500 + Level * 250;
                LevelUp?.Invoke(Level);
            }
            return reward;
        }

        public void AddReview(Review r)
        {
            recentStars.Enqueue(r.stars); starSum += r.stars;
            while (recentStars.Count > RatingWindow) starSum -= recentStars.Dequeue();
            Rating = starSum / (float)recentStars.Count;
            RatingCount++;
            Rated?.Invoke(r.stars);
            if (!string.IsNullOrEmpty(r.text))
            {
                Reviews.Insert(0, r);
                if (Reviews.Count > MaxReviews) Reviews.RemoveAt(Reviews.Count - 1);
                Reviewed?.Invoke(r);
            }
        }

        /// <summary>The reviews the rating currently averages, oldest first (for saving).</summary>
        public int[] RecentStars() => recentStars.ToArray();

        /// <summary>Restores rating state from a save that kept only the average.</summary>
        public void RestoreRating(float rating, int count) => RestoreRating(rating, count, null);

        /// <summary>
        /// Restores rating state from a save. With the saved window of recent reviews the rating carries on exactly
        /// where it was. Older saves kept only the average, so the window is rebuilt from whole stars, evenly mixed,
        /// that average to it: the rating neither snaps to a whole star on load nor lurches with the next review.
        /// </summary>
        public void RestoreRating(float rating, int count, int[] recent)
        {
            recentStars.Clear(); starSum = 0;
            RatingCount = Mathf.Max(0, count);
            if (recent != null && recent.Length > 0)
            {
                for (int i = Mathf.Max(0, recent.Length - RatingWindow); i < recent.Length; i++)
                {
                    int s = Mathf.Clamp(recent[i], 1, 5);
                    recentStars.Enqueue(s); starSum += s;
                }
                Rating = starSum / (float)recentStars.Count;
                RatingCount = Mathf.Max(RatingCount, recentStars.Count);
                return;
            }
            Rating = float.IsNaN(rating) || float.IsInfinity(rating) ? 0f : rating;
            int n = Mathf.Min(RatingCount, RatingWindow);
            if (n == 0 || Rating <= 0f) return;
            Rating = Mathf.Clamp(Rating, 1f, 5f);
            int lo = Mathf.Clamp(Mathf.FloorToInt(Rating), 1, 5);
            int high = lo >= 5 ? 0 : Mathf.Clamp(Mathf.RoundToInt((Rating - lo) * n), 0, n);
            for (int i = 0; i < n; i++)
            {
                int s = (i + 1) * high / n > i * high / n ? lo + 1 : lo;
                recentStars.Enqueue(s); starSum += s;
            }
        }

        public void CompleteObjective()
        {
            ObjectiveDef o = CurrentObjective;
            if (o == null) return;
            ObjectiveIndex++;
            ObjectiveDone?.Invoke(o);
            SkipDone();
        }

        /// <summary>True if objective i has been completed (including ones done ahead of the current one).</summary>
        public bool IsObjectiveDone(int i)
            => i >= 0 && i < data.Objectives.Length && (i < ObjectiveIndex || doneAhead.Contains(data.Objectives[i].id));

        /// <summary>Ids of every completed objective, for saving. Unlike an index this survives the list being reordered.</summary>
        public string[] ObjectivesDone()
        {
            var ids = new List<string>();
            for (int i = 0; i < data.Objectives.Length; i++) if (IsObjectiveDone(i)) ids.Add(data.Objectives[i].id);
            return ids.ToArray();
        }

        /// <summary>
        /// Restores objective progress from the ids completed. The current objective is the first one not done;
        /// any done further down the list are passed over quietly when reached, so nothing is asked or paid twice.
        /// Ids no longer in the content are ignored.
        /// </summary>
        public void RestoreObjectives(IEnumerable<string> done)
        {
            ObjectiveIndex = 0; doneAhead.Clear();
            if (done != null) foreach (string id in done) if (!string.IsNullOrEmpty(id)) doneAhead.Add(id);
            SkipDone();
        }

        void SkipDone()
        {
            while (CurrentObjective != null && doneAhead.Remove(CurrentObjective.id)) ObjectiveIndex++;
        }
    }

    /// <summary>
    /// Staff run themselves. The player picks one of three staffing policies; wages, service quality and
    /// how quickly buildings are cleaned all follow from it.
    /// </summary>
    public sealed class StaffManager
    {
        public static readonly string[] PolicyNames = { "Skeleton Crew", "Balanced", "Five-Star Service" };
        public static readonly string[] PolicyDesc =
        {
            "One pair of hands per nine guests. Cheap, but service is slow, floors get grubby and guests notice.",
            "One pair of hands per six guests. Everything ticks over nicely.",
            "One pair of hands per four guests. Quick, spotless and cheerful, and the wage bill shows it."
        };
        public const float WagePerStaffDay = 120f;

        /// <summary>0 lean, 1 balanced, 2 generous.</summary>
        public int Policy = 1;
        public int Required;
        public int Employed;

        public float PolicyMultiplier => Policy == 0 ? 0.65f : Policy == 1 ? 1f : 1.4f;
        public float ServiceQuality => Policy == 0 ? 0.75f : Policy == 1 ? 1f : 1.2f;
        public float WagesPerDay => Employed * WagePerStaffDay;

        /// <summary>Guests in the resort right now; the rota is sized to them (set by the simulation).</summary>
        public int Population;

        /// <summary>Guests one member of staff looks after: 6 when balanced, about 9 on a skeleton crew, 4 at five-star.</summary>
        public float GuestsPerStaff => 6f / PolicyMultiplier;

        /// <summary>
        /// Staff management runs itself: the rota follows the crowd, up to the positions the buildings offer.
        /// A quiet resort pays a small wage bill however much has been built, so building ahead of demand never
        /// traps a player in debt; the staffing policy sets how many hands each guest gets.
        /// </summary>
        /// <summary>How many staff a policy would employ for the current crowd and buildings (for the staff screen).</summary>
        public int EmployedFor(int policy)
        {
            if (Required == 0) return 0;
            float mult = policy <= 0 ? 0.65f : policy == 1 ? 1f : 1.4f;
            int positions = Mathf.Max(1, Mathf.RoundToInt(Required * mult));
            return Mathf.Clamp(Mathf.CeilToInt(Population / (6f / mult)), 1, positions);
        }

        public void Recount(World w)
        {
            int need = 0;
            foreach (Placed p in w.Items) need += p.def.staff * (1 + (p.level - 1) / 2);
            Required = need;
            if (need == 0) { Employed = 0; return; }
            int positions = Mathf.Max(1, Mathf.RoundToInt(need * PolicyMultiplier));
            int forCrowd = Mathf.CeilToInt(Population / GuestsPerStaff);
            Employed = Mathf.Clamp(forCrowd, 1, positions);
        }

        /// <summary>Visible staff members for one building under the current policy.</summary>
        public int VisibleStaff(Placed p) => p.def.staff <= 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(p.def.staff * PolicyMultiplier), Policy == 0 ? 0 : 1, 4);
    }

    /// <summary>A single wandering rain system: weather is local, so one beach can be sunny while another gets soaked.</summary>
    public sealed class Weather
    {
        public bool Raining;
        public Vector3 Centre = Vector3.up;
        /// <summary>Angular radius of the storm in radians.</summary>
        public float Size = 0.5f;
        public float Intensity;
        public float Cloudiness = 0.35f;

        public event Action<bool> RainChanged;

        float timer = 90f;
        Vector3 drift = Vector3.right;
        Rng rng;
        readonly float rainChance;

        public Weather(PlanetDef def, uint seed) { rng = new Rng(seed); rainChance = def.rainChance; }

        public void Tick(float dt, Vector3 resortCentre)
        {
            timer -= dt;
            float target = Raining ? 1f : 0f;
            Intensity = Mathf.MoveTowards(Intensity, target, dt / 12f);
            Cloudiness = Mathf.MoveTowards(Cloudiness, Raining ? 0.8f : 0.35f, dt / 30f);
            if (Raining || Intensity > 0f)
            {
                Centre = SphereMath.Rotate(Centre, drift, dt * 0.004f).normalized;
            }
            if (timer > 0f) return;
            if (Raining)
            {
                Raining = false; timer = rng.Range(150f, 320f);
                RainChanged?.Invoke(false);
            }
            else if (rng.Chance(rainChance))
            {
                Raining = true; timer = rng.Range(60f, 130f);
                // Storms form near the resort so the player actually sees them, then drift away.
                SphereMath.Basis(resortCentre, out Vector3 e, out Vector3 n);
                float a = rng.Range(0f, Mathf.PI * 2f);
                Centre = (resortCentre + (e * Mathf.Cos(a) + n * Mathf.Sin(a)) * rng.Range(0.05f, 0.35f)).normalized;
                drift = Vector3.Cross(Centre, e * Mathf.Sin(a) - n * Mathf.Cos(a)).normalized;
                if (drift.sqrMagnitude < 0.5f) drift = e;
                Size = rng.Range(0.35f, 0.6f);
                RainChanged?.Invoke(true);
            }
            else timer = rng.Range(80f, 200f);
        }

        /// <summary>0..1 rain strength at a point.</summary>
        public float RainAt(Vector3 dir)
        {
            if (Intensity <= 0f) return 0f;
            float a = SphereMath.Angle(dir, Centre);
            return Intensity * Mathf.Clamp01((Size - a) / (Size * 0.35f));
        }
    }
}
