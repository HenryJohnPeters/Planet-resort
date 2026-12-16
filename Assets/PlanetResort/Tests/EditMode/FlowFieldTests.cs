using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>The flow-field cache: fields lead home, live destinations are not recomputed, recycling is safe.</summary>
    public class FlowFieldTests
    {
        static List<int> LandGoals(ResortSim sim, int count)
        {
            GeoGrid grid = sim.Terrain.Grid;
            NavGraph nav = sim.World.Nav;
            SphereMath.Basis(sim.StartSite, out Vector3 east, out Vector3 north);
            var goals = new List<int>();
            for (int k = 0; goals.Count < count && k < count * 40; k++)
            {
                float a = k * 2.39996323f, r = (3f + k * 0.15f) / sim.World.Radius;
                int v = grid.Nearest((sim.StartSite + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * r).normalized);
                if (nav.Walkable(v) && !nav.IsWater(v) && !goals.Contains(v)) goals.Add(v);
            }
            Assert.AreEqual(count, goals.Count, "not enough walkable land near the start site");
            return goals;
        }

        static FlowField Ready(FlowFieldCache cache, int goal)
        {
            FlowField f = cache.Get(goal);
            if (f == null) { cache.Process(64); f = cache.Get(goal); }
            Assert.NotNull(f, "no field for goal " + goal);
            return f;
        }

        /// <summary>Follows the field from vertices around the goal and checks every walk ends on it.</summary>
        static void AssertLeadsHome(ResortSim sim, FlowField f, int goal)
        {
            GeoGrid grid = sim.Terrain.Grid;
            Assert.AreEqual(goal, f.goal);
            Assert.AreEqual(FlowField.Arrived, f.next[goal]);
            int reached = 0;
            for (int s = 0; s < grid.VertexCount; s += 997)
            {
                if (!f.Reachable(s)) continue;
                int v = s, steps = 0;
                while (f.next[v] != FlowField.Arrived)
                {
                    Assert.Less(f.next[v], (byte)GeoGrid.MaxNeighbours, "walk from " + s + " hit an unreachable vertex");
                    v = grid.Nb[v * GeoGrid.MaxNeighbours + f.next[v]];
                    Assert.Less(++steps, grid.VertexCount, "walk from " + s + " loops");
                }
                Assert.AreEqual(goal, v);
                reached++;
            }
            Assert.Greater(reached, 5, "too few vertices can reach the goal");
        }

        [Test]
        public void FieldsLeadToTheirGoal()
        {
            GameData data = TestData.Data;
            var sim = new ResortSim(data, data.Planets[0]);
            try { foreach (int goal in LandGoals(sim, 4)) AssertLeadsHome(sim, Ready(sim.Flow, goal), goal); }
            finally { sim.Dispose(); }
        }

        [Test]
        public void LiveDestinationsAreComputedOnce()
        {
            // Regression: a busy resort has a couple of hundred live destinations. The cache used to hold 160, so
            // every new field evicted one still in use, which was requested again at once, and the worker never
            // stopped recomputing (a core kept busy and tens of MB of garbage a second at 4,000 guests).
            GameData data = TestData.Data;
            var sim = new ResortSim(data, data.Planets[0]);
            try
            {
                FlowFieldCache cache = sim.Flow;
                List<int> goals = LandGoals(sim, 220);
                int before = cache.Computed;
                for (int round = 0; round < 12; round++)
                {
                    foreach (int g in goals) cache.Get(g);
                    cache.Process(32);
                }
                Assert.AreEqual(goals.Count, cache.Computed - before, "fields for live destinations were recomputed");
                Assert.AreEqual(goals.Count, cache.Count);
            }
            finally { sim.Dispose(); }
        }

        [Test]
        public void RecyclingNeverOverwritesAFieldStillInHand()
        {
            GameData data = TestData.Data;
            var sim = new ResortSim(data, data.Planets[0]);
            try
            {
                FlowFieldCache cache = sim.Flow;
                List<int> g = LandGoals(sim, 5);
                cache.MaxFields = 2;
                FlowField a = Ready(cache, g[0]);
                byte[] buffer = a.next, snapshot = (byte[])a.next.Clone();

                // Two more goals push the first out of the cache; a fourth is computed straight away, too soon
                // after the eviction for the first one's buffer to be reused.
                cache.Get(g[1]); cache.Get(g[2]); cache.Process(8);
                FlowField d = Ready(cache, g[3]);
                Assert.AreNotSame(buffer, d.next);
                Assert.AreEqual(g[0], a.goal, "an evicted field was reused while it could still be in use");
                CollectionAssert.AreEqual(snapshot, a.next, "an evicted field was overwritten while it could still be in use");

                // Once the simulation has moved on, the buffer is recycled for the next goal, and is correct.
                for (int i = 0; i < 300; i++) cache.Get(g[3]);
                FlowField e = Ready(cache, g[4]);
                Assert.AreSame(buffer, e.next, "retired buffers should be recycled");
                AssertLeadsHome(sim, e, g[4]);
                AssertLeadsHome(sim, Ready(cache, g[3]), g[3]);
            }
            finally { sim.Dispose(); }
        }

        [Test]
        public void StaleFieldsAreReplacedAfterNavChanges()
        {
            GameData data = TestData.Data;
            var sim = new ResortSim(data, data.Planets[0]);
            try
            {
                FlowFieldCache cache = sim.Flow;
                int goal = LandGoals(sim, 1)[0];
                FlowField first = Ready(cache, goal);
                sim.World.Nav.RecomputeAll(); // bumps the version: every field is now stale
                Assert.AreSame(first, cache.Get(goal), "the stale field keeps being served while its replacement is made");
                cache.Process(4);
                FlowField second = cache.Get(goal);
                Assert.AreNotSame(first, second);
                Assert.AreEqual(sim.World.Nav.Version, second.version);
                AssertLeadsHome(sim, second, goal);
            }
            finally { sim.Dispose(); }
        }
    }
}
