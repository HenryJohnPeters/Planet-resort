using System;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    public class SmokeTests
    {
        [Test] public void GridHasExpectedSize() { Assert.AreEqual(40962, GeoGrid.Get(6).VertexCount); }

        [Test]
        public void GridTrianglesFaceOutward()
        {
            GeoGrid g = GeoGrid.Get(3);
            for (int t = 0; t < g.Tris.Length; t += 3)
            {
                Vector3 a = g.Verts[g.Tris[t]], b = g.Verts[g.Tris[t + 1]], c = g.Verts[g.Tris[t + 2]];
                Assert.Greater(Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c), 0f);
            }
        }

        [Test]
        public void HeadlessResortRuns()
        {
            GameData data = TestData.Data;
            var sim = new ResortSim(data, data.Planets[0]);
            Vector3 site = sim.StartSite;
            string[] ids = { "landing_pad", "beach_bungalow", "burger_shack", "lagoon_pool", "souvenir_stand", "spin_o_tron", "beach_bungalow", "beach_bungalow" };
            int placed = 0;
            for (int k = 0; k < ids.Length; k++)
            {
                BuildingDef def = data.Building(ids[k]);
                // Spiral outwards until a valid spot is found.
                for (int tries = 0; tries < 200; tries++)
                {
                    float ang = tries * 0.9f, dist = (2f + tries * 0.25f) / sim.World.Radius;
                    SphereMath.Basis(site, out Vector3 e, out Vector3 n);
                    Vector3 dir = (site + (e * Mathf.Cos(ang) + n * Mathf.Sin(ang)) * dist).normalized;
                    PlacementResult r = Placement.Solve(sim.World, def, dir, 0f, SnapOptions.Free);
                    if (!r.valid) continue;
                    sim.Economy.Money += def.cost;
                    Assert.IsTrue(sim.Execute(new PlaceCommand { def = def, dir = r.dir, yaw = r.yaw, height = r.height, cost = def.cost }));
                    placed++;
                    break;
                }
            }
            Assert.AreEqual(ids.Length, placed);
            double start = sim.Economy.Money;
            for (int i = 0; i < 4 * 60 * 20; i++) { sim.Step(0.25f); sim.Flow.Process(4); }
            TouristSim t = sim.Tourists;
            Console.WriteLine($"day {sim.Clock.Day} pop {t.Population} happy {t.AvgHappy:F1} money {start:F0}->{sim.Economy.Money:F0} rating {sim.Progress.Rating:F2} ({sim.Progress.RatingCount}) level {sim.Progress.Level} xp {sim.Progress.Xp} served {sim.Progress.LifetimeGuests} fields {sim.Flow.Count}");
            Console.WriteLine("needs " + string.Join(",", Array.ConvertAll(t.AvgNeeds, f => f.ToString("F0"))) + " missing " + string.Join(",", Array.ConvertAll(t.Missing, f => f.ToString("F1"))));
            Console.WriteLine("income " + string.Join(",", Array.ConvertAll(sim.Economy.IncomeYesterday, f => f.ToString("F0"))) + " expense " + string.Join(",", Array.ConvertAll(sim.Economy.ExpenseYesterday, f => f.ToString("F0"))));
            Assert.Greater(t.Population, 5);
            Assert.Greater(sim.Progress.LifetimeGuests, 0);
        }
    }
}
