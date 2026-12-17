using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>
    /// Economy and progression read-out for designers. Prints a table for early, mid and late resorts built by
    /// the scripted player, and guards the broad shape of the economy so a content edit cannot silently turn
    /// the game into a money printer or a bankruptcy simulator.
    /// Run with: dotnet test --filter Category=Balance --logger "console;verbosity=detailed"
    /// </summary>
    [Category("Balance")]
    public class BalanceReport
    {
        public sealed class Row
        {
            public string name;
            public int level, beds, invested, staff;
            public DayStats avg;
            public float upkeep, wages, nextUnlockDays;
            public string nextUnlock;
            public int[] stars = new int[6];
            public string detail;
        }

        public static Row Measure(string name, int level, int beds, int pads, int decorations, bool newest, float warmDays, int measureDays, int skipNeed = -1, int package = 0, int staffPolicy = 1, int priceTier = 1)
        {
            using (var r = new TestResort(level, 4096))
            {
                r.Build(beds, pads, decorations, newest, skipNeed, 8, 1f, package);
                r.Sim.SetStaffPolicy(staffPolicy);
                if (priceTier != 1) foreach (Placed p in r.World.Items) r.Sim.SetPrice(p, priceTier);
                var row = new Row { name = name, level = level, beds = r.Beds, invested = r.Invested, staff = r.Sim.Staff.Employed };
                // Count every review's stars, including the statistical pool's.
                int[] stars = row.stars;
                r.Tourists.Departed += (i, rv) => stars[Mathf.Clamp(rv.stars, 1, 5)]++;
                r.RunDays(warmDays);
                r.ResetCounters();
                Array.Clear(stars, 0, stars.Length);
                r.RunDays(measureDays + 0.01f);
                row.detail = r.Describe();
                row.avg = r.Average(measureDays);
                row.upkeep = row.avg.expense[Ledger.Upkeep];
                row.wages = row.avg.expense[Ledger.Wages];

                // Cheapest thing the next unlock level offers, and how long current profits take to buy it.
                BuildingDef next = null;
                foreach (BuildingDef d in r.Data.Buildings)
                    if (!d.wild && !d.IsDeco && d.unlock > level && r.Sim.Offers(d) && (next == null || d.unlock < next.unlock || (d.unlock == next.unlock && d.cost < next.cost))) next = d;
                row.nextUnlock = next != null ? next.name + " (L" + next.unlock + ", " + next.cost + ")" : "-";
                row.nextUnlockDays = next != null && row.avg.Net > 1f ? next.cost / row.avg.Net : float.PositiveInfinity;
                return row;
            }
        }

        public static string Format(IList<Row> rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine("resort          | lvl | beds | guests | happy | rating | fares | stay  | food  | fun   | relax | shop  | night | other | income | upkeep | wages | net/day | xp/day | invested | next unlock (days)");
            foreach (Row w in rows)
            {
                DayStats a = w.avg;
                sb.AppendLine(string.Format("{0,-15} | {1,3} | {2,4} | {3,6} | {4,5:F0} | {5,6:F2} | {6,5:F0} | {7,5:F0} | {8,5:F0} | {9,5:F0} | {10,5:F0} | {11,5:F0} | {12,5:F0} | {13,5:F0} | {14,6:F0} | {15,6:F0} | {16,5:F0} | {17,7:F0} | {18,6} | {19,8} | {20} ({21:F1})",
                    w.name, w.level, w.beds, a.guests, a.happy, a.rating,
                    a.income[Ledger.Fares], a.income[Ledger.Stay], a.income[Ledger.Food], a.income[Ledger.Fun], a.income[Ledger.Relax], a.income[Ledger.Shop], a.income[Ledger.Night], a.income[Ledger.Other],
                    a.Income, w.upkeep, w.wages, a.Net, a.xpGained, w.invested, w.nextUnlock, w.nextUnlockDays));
            }
            sb.AppendLine();
            sb.AppendLine("review stars    |  1* |  2* |  3* |  4* |  5*");
            foreach (Row w in rows)
                sb.AppendLine(string.Format("{0,-15} | {1,3} | {2,3} | {3,3} | {4,3} | {5,3}", w.name, w.stars[1], w.stars[2], w.stars[3], w.stars[4], w.stars[5]));
            sb.AppendLine();
            foreach (Row w in rows) sb.AppendLine(w.name + ": " + w.detail);
            return sb.ToString();
        }

        /// <summary>
        /// A careful beginner plays from an empty planet. Prints when each level arrives so the XP curve can be
        /// checked against the pacing targets (level 5 after roughly 15-20 real minutes at normal speed).
        /// </summary>
        [Test]
        public void PrintProgressionTimeline()
        {
            const float days = 12f;
            using (var r = new TestResort(1, 2048))
            {
                var bot = new PlayerBot(r);
                var sb = new StringBuilder();
                sb.AppendLine("day | real min | level | guests | beds | happy | rating | money  | ops net | objective");
                double lowest = r.Sim.Economy.Money;
                int steps = Mathf.CeilToInt(days * GameClock.DayLength / TestResort.StepSize), reported = 0;
                for (int i = 0; i < steps; i++)
                {
                    if (i % 80 == 0) bot.Step();
                    r.Run(TestResort.StepSize);
                    lowest = Math.Min(lowest, r.Sim.Economy.Money);
                    if (r.Days.Count > reported)
                    {
                        DayStats d = r.Days[reported++];
                        ObjectiveDef o = r.Sim.Progress.CurrentObjective;
                        sb.AppendLine(string.Format("{0,3} | {1,8:F0} | {2,5} | {3,6} | {4,4} | {5,5:F0} | {6,6:F2} | {7,6:F0} | {8,7:F0} | {9}",
                            d.day + 1, (d.day + 1) * GameClock.DayLength / 60f, d.level, d.guests, r.Beds, d.happy, d.rating, r.Sim.Economy.Money, d.Net,
                            o != null ? r.Sim.Progress.ObjectiveIndex + " " + o.title : "all done"));
                    }
                }
                sb.AppendLine();
                sb.Append("level reached at (real minutes at 1x):");
                for (int level = 2; level < bot.LevelTime.Length; level++)
                    if (bot.LevelTime[level] > 0f) sb.Append("  L").Append(level).Append(' ').Append((bot.LevelTime[level] / 60f).ToString("F0"));
                sb.AppendLine();
                sb.AppendLine("built " + bot.Built + " things, lowest bank balance " + lowest.ToString("F0") + ", " + r.Describe());
                Console.WriteLine(sb.ToString());

                float level5 = bot.LevelTime[5] / 60f;
                Assert.Greater(level5, 0f, "a careful beginner should reach level 5 within " + days + " days");
                Assert.IsTrue(level5 >= 9f && level5 <= 30f, "level 5 should arrive after roughly 15-20 real minutes, not " + level5.ToString("F0"));
                Assert.Greater(lowest, -1500.0, "following the objectives should never bankrupt a careful player");
                Assert.GreaterOrEqual(r.Sim.Progress.ObjectiveIndex, 12, "the early objectives should all be achievable in the first hour and a half");
            }
        }

        [Test]
        public void PrintEconomyTable()
        {
            int top = TestData.Data.MaxAuthoredLevel;
            var rows = new List<Row>
            {
                Measure("starter", 2, 18, 1, 6, false, 2f, 3),
                Measure("starter/nofood", 2, 18, 1, 6, false, 2f, 3, Need.Food),
                Measure("starter/cheap", 2, 18, 1, 6, false, 2f, 3, -1, 0, 0, 0),
                Measure("starter/premium", 2, 18, 1, 30, false, 2f, 3, -1, 0, 2, 2),
                Measure("mid/classic", Mathf.Min(8, top), 150, 2, 40, true, 2.5f, 3),
                Measure("mid/family", Mathf.Min(8, top), 150, 2, 40, true, 2.5f, 3, -1, 2),
                Measure("late/party", Mathf.Min(16, top), 700, 6, 120, true, 3f, 3, -1, 3),
                Measure("late/luxury", Mathf.Min(16, top), 700, 6, 120, true, 3f, 3, -1, 5),
            };
            Console.WriteLine(Format(rows));

            Row starter = rows[0], hungry = rows[1], mid = rows[5], late = rows[6];
            Assert.Greater(starter.avg.guests, 8, "a starter resort should attract guests");
            Assert.Greater(starter.avg.Net, 0f, "a competent starter resort must not lose money");
            Assert.Less(starter.avg.Net, starter.invested * 0.5f, "a starter resort should not repay itself in two days");
            Assert.Greater(starter.avg.happy, 55f, "guests of a resort that covers every need should be content");
            Assert.Less(hungry.avg.happy, starter.avg.happy - 6f, "a missing need should visibly dent happiness");
            Assert.Greater(mid.avg.Net, starter.avg.Net, "growing the resort should grow the profit");
            Assert.Greater(late.avg.Net, mid.avg.Net, "growing the resort should grow the profit");
        }
    }
}
