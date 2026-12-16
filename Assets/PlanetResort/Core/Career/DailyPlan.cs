using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>
    /// Picks the three daily postcard tasks. The choice is seeded by the date, so everyone's day is stable
    /// across restarts, and the targets scale with the player's resort level so a task is a pleasant nudge
    /// for a beginner and still worth doing for a galactic magnate.
    /// </summary>
    public static class DailyPlan
    {
        public const string DateFormat = "yyyy-MM-dd";

        public static string Format(DateTime date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

        public static string Yesterday(string date)
        {
            if (!DateTime.TryParseExact(date, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d)) return null;
            return Format(d.AddDays(-1));
        }

        /// <summary>Whole days from one date to another (negative if 'to' is earlier); int.MaxValue if either is unreadable.</summary>
        public static int DaysBetween(string from, string to)
        {
            if (!DateTime.TryParseExact(from, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime a) ||
                !DateTime.TryParseExact(to, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime b)) return int.MaxValue;
            return (int)Math.Round((b - a).TotalDays);
        }

        public static DailyDef Def(GameData data, string id)
        {
            if (id == null) return null;
            foreach (DailyDef d in data.Daily) if (d != null && d.id == id) return d;
            return null;
        }

        /// <summary>Rounds to a number a person would write down: 7, 35, 140, 2,500, 48,000.</summary>
        public static int Friendly(float value)
        {
            if (value <= 1f) return 1;
            float step = value < 10f ? 1f : value < 50f ? 5f : value < 200f ? 10f : value < 1000f ? 50f
                : (float)Math.Pow(10.0, Math.Floor(Math.Log10(value)) - 1.0);
            return Mathf.Max(1, Mathf.RoundToInt(Mathf.Round(value / step) * step));
        }

        public static int TargetFor(DailyDef d, int level) => Friendly(d.amount + d.perLevel * Mathf.Max(1, level));

        static uint Seed(string date)
        {
            uint h = 2166136261u;
            if (date != null) foreach (char c in date) { h ^= c; h *= 16777619u; }
            return Rng.Hash(h);
        }

        static bool Eligible(DailyDef d, int level) => d != null && level >= d.minLevel && d.weight > 0f && CareerStats.IsTotal(d.stat);

        /// <summary>The day's tasks: distinct templates, weighted, from those the player's level allows.</summary>
        public static DailyTaskSave[] Generate(GameData data, string date, int level, Career career)
        {
            var rng = new Rng(Seed(date));
            var picked = new List<DailyDef>();
            var pool = new List<DailyDef>();
            foreach (DailyDef d in data.Daily) if (Eligible(d, level)) pool.Add(d);
            while (picked.Count < Career.TasksPerDay && pool.Count > 0)
            {
                DailyDef d = PickWeighted(pool, ref rng);
                pool.Remove(d);
                // Never two tasks measured by the same statistic on one day.
                bool clash = false;
                foreach (DailyDef p in picked) if (p.stat == d.stat) clash = true;
                if (!clash) picked.Add(d);
            }
            var tasks = new DailyTaskSave[picked.Count];
            for (int i = 0; i < picked.Count; i++) tasks[i] = Make(picked[i], level, career);
            return tasks;
        }

        /// <summary>A different task for slot 'index', avoiding today's other statistics. Null if there is none.</summary>
        public static DailyTaskSave Replacement(GameData data, DailySave day, int index, int level, Career career)
        {
            var used = new HashSet<string>();
            foreach (DailyTaskSave t in day.tasks) { DailyDef d = Def(data, t.id); if (d != null) used.Add(d.stat); used.Add(t.id); }
            var pool = new List<DailyDef>();
            foreach (DailyDef d in data.Daily) if (Eligible(d, level) && !used.Contains(d.id) && !used.Contains(d.stat)) pool.Add(d);
            if (pool.Count == 0) return null;
            var rng = new Rng(Seed(day.date) ^ (uint)(index * 7919 + day.swaps * 104729 + 17));
            return Make(PickWeighted(pool, ref rng), level, career);
        }

        static DailyTaskSave Make(DailyDef d, int level, Career career) => new DailyTaskSave
        {
            id = d.id, target = TargetFor(d, level), start = career != null ? career.Stat(d.stat) : 0.0
        };

        static DailyDef PickWeighted(List<DailyDef> pool, ref Rng rng)
        {
            float total = 0f;
            foreach (DailyDef d in pool) total += d.weight;
            float r = rng.Value * total;
            foreach (DailyDef d in pool) { r -= d.weight; if (r <= 0f) return d; }
            return pool[pool.Count - 1];
        }

        /// <summary>Task text with its target filled in ("Plant 12 decorations").</summary>
        public static string Describe(DailyDef d, int target)
        {
            if (d == null) return "";
            string amount = d.stat == CareerStats.Earned ? Economy.Format(target) : target.ToString("#,0", CultureInfo.InvariantCulture);
            return (d.text ?? "").Replace("{0}", amount);
        }
    }
}
