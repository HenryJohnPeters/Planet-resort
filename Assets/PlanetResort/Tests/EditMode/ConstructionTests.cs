using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    public class ConstructionTests
    {
        [Test]
        public void LocalSpecialitiesAreSoldOnlyOnTheirOwnPlanet()
        {
            GameData data = TestData.Data;
            PlanetDef home = data.Planet("leonis"), away = data.Planet("paradiso");
            Assert.AreEqual("leonis", home.id); Assert.AreEqual("paradiso", away.id);
            BuildingDef lodge = TestResort.AnyBuilding(data, b => b.planet == home.id && !b.IsDeco && !b.water);
            Assert.IsNotNull(lodge, "Leonis needs a local facility for this test");

            using (var r = new TestResort(20, planet: home))
            {
                Assert.IsTrue(r.Sim.Offers(lodge) && r.Sim.IsUnlocked(lodge), "sold at home");
                Assert.Contains(lodge, r.Available(lodge.cat));
                Assert.IsNotNull(r.Place(lodge), "and can be built there");
            }
            using (var r = new TestResort(20, planet: away))
            {
                r.Sim.CarriedLevel = 20;
                Assert.IsFalse(r.Sim.Offers(lodge), "not sold on another planet");
                Assert.IsFalse(r.Sim.IsUnlocked(lodge), "whatever the level");
                CollectionAssert.DoesNotContain(r.Available(lodge.cat), lodge);
                // Everything else is sold, bar wild scatter and anything this planet's climate leaves out (PlanetDef.absent).
                foreach (BuildingDef d in data.Buildings)
                    if (!d.IsLocal && !d.wild && (away.absent == null || System.Array.IndexOf(away.absent, d.id) < 0))
                        Assert.IsTrue(r.Sim.Offers(d), d.id + " is sold everywhere");
            }
            using (var r = new TestResort(1, planet: away, sandbox: true))
                Assert.IsFalse(r.Sim.IsUnlocked(lodge), "not even in sandbox, where everything else is free");
        }

        TestResort r;
        ResortSim sim;
        World w;
        GameData data;
        Vector3 site;
        float R;
        BuildingDef pad, hut, cafe, pool, shop, ride, pier, lamp, flower, tree;

        [SetUp]
        public void SetUp()
        {
            r = TestContent.Resort();
            sim = r.Sim; w = sim.World; data = sim.Data; R = w.Radius;
            site = TestContent.Site(w);
            pad = data.Building("t_pad"); hut = data.Building("t_hut"); cafe = data.Building("t_cafe"); pool = data.Building("t_pool");
            shop = data.Building("t_shop"); ride = data.Building("t_ride"); pier = data.Building("t_pier");
            lamp = data.Building("t_lamp"); flower = data.Building("t_flower"); tree = data.Building("t_tree");
            sim.Economy.Money = 1000000;
        }

        [TearDown]
        public void TearDown() { r.Dispose(); }

        Vector3 At(float x, float z) => SphereMath.Offset(site, 0f, x, z, R);

        PlacementResult Solve(BuildingDef def, Vector3 dir, float yaw = 0f, bool assist = false, int ignore = 0)
            => Placement.Solve(w, def, dir, yaw, assist ? SnapOptions.Assist : SnapOptions.Free, ignore);

        Placed Build(BuildingDef def, Vector3 dir, float yaw = 0f, int variant = 0, int theme = 0)
        {
            PlacementResult res = Solve(def, dir, yaw);
            Assert.IsTrue(res.valid, "expected to be able to build " + def.id + ": " + res.issue);
            var cmd = new PlaceCommand { def = def, dir = res.dir, yaw = res.yaw, height = res.height, cost = def.cost, variant = variant, theme = theme };
            Assert.IsTrue(sim.Execute(cmd));
            return cmd.Result;
        }

        // ------------------------------------------------------------------ world snapshots for undo/redo

        sealed class Snapshot
        {
            public double money;
            public string items, paths;
            public float[] height, navCost;
            public byte[] paint;
            public ushort[] block, pathCount, covered;
            public bool[] cleared;
            public float pathLength; public int deco;
            public string counts;
        }

        Snapshot Capture()
        {
            w.Nav.SyncTerrain();
            var s = new Snapshot
            {
                money = sim.Economy.Money, height = (float[])w.Terrain.Height.Clone(), paint = (byte[])w.Terrain.Paint.Clone(), navCost = (float[])w.Nav.Cost.Clone(),
                block = (ushort[])w.Nav.BlockCount.Clone(), pathCount = (ushort[])w.Nav.PathCount.Clone(), covered = (ushort[])w.Vegetation.Covered.Clone(),
                cleared = (bool[])w.Vegetation.Cleared.Clone(), pathLength = w.Paths.TotalLength, deco = w.DecoCount
            };
            var items = new List<string>();
            foreach (Placed p in w.Items)
                items.Add(p.uid + ":" + p.def.id + ":" + p.dir.x.ToString("R") + "," + p.dir.y.ToString("R") + "," + p.dir.z.ToString("R") + ":" + p.yaw.ToString("R") + ":" + p.baseHeight.ToString("R")
                    + ":" + p.variant + ":" + p.theme + ":" + p.level + ":" + p.priceTier + ":" + p.entranceNode);
            items.Sort(string.CompareOrdinal);
            s.items = string.Join("|", items.ToArray());
            var paths = new List<string>();
            foreach (PathEdge e in w.Paths.Edges)
            {
                string line = e.id + ":" + e.style + ":" + e.pts.Count;
                foreach (Vector3 v in e.pts) line += ";" + v.x.ToString("R") + "," + v.y.ToString("R") + "," + v.z.ToString("R");
                paths.Add(line);
            }
            paths.Sort(string.CompareOrdinal);
            s.paths = string.Join("|", paths.ToArray());
            var counts = new List<string>();
            foreach (string cat in ContentTests.Categories) counts.Add(cat + "=" + w.CountOf(cat));
            for (int k = 0; k < Need.Count; k++) counts.Add("need" + k + "=" + w.ByNeed[k].Count);
            counts.Add("ports=" + w.Ports.Count); counts.Add("stays=" + w.Stays.Count);
            s.counts = string.Join(",", counts.ToArray());
            return s;
        }

        static void AssertSame(Snapshot a, Snapshot b, string what)
        {
            Assert.AreEqual(a.money, b.money, what + ": money");
            Assert.AreEqual(a.items, b.items, what + ": items");
            Assert.AreEqual(a.paths, b.paths, what + ": paths");
            Assert.AreEqual(a.counts, b.counts, what + ": category counts");
            Assert.AreEqual(a.deco, b.deco, what + ": decoration count");
            Assert.AreEqual(a.pathLength, b.pathLength, 1e-3f, what + ": path length");
            for (int i = 0; i < a.height.Length; i++)
            {
                if (a.height[i] != b.height[i]) Assert.Fail(what + ": terrain height differs at vertex " + i + " (" + a.height[i] + " vs " + b.height[i] + ")");
                if (a.paint[i] != b.paint[i]) Assert.Fail(what + ": terrain paint differs at vertex " + i);
                if (a.block[i] != b.block[i]) Assert.Fail(what + ": footprint blocking differs at vertex " + i);
                if (a.pathCount[i] != b.pathCount[i]) Assert.Fail(what + ": path coverage differs at vertex " + i);
                if (a.covered[i] != b.covered[i]) Assert.Fail(what + ": vegetation cover differs at vertex " + i);
                if (a.cleared[i] != b.cleared[i]) Assert.Fail(what + ": cleared vegetation differs at vertex " + i);
                if (a.navCost[i] != b.navCost[i] && !(float.IsPositiveInfinity(a.navCost[i]) && float.IsPositiveInfinity(b.navCost[i])))
                    Assert.Fail(what + ": walking cost differs at vertex " + i + " (" + a.navCost[i] + " vs " + b.navCost[i] + ")");
            }
        }

        // ------------------------------------------------------------------ validity and overlap

        [Test]
        public void RectanglesOverlapOnlyWhenTheyReallyDo()
        {
            Placed a = Build(cafe, site); // 3 x 2
            Assert.IsFalse(Solve(cafe, site).valid, "same spot");
            Assert.AreEqual(PlaceIssue.Overlap, Solve(cafe, site).issue);
            Assert.AreSame(a, Solve(cafe, site).blocker);

            Assert.IsFalse(Solve(cafe, At(2.9f, 0f)).valid, "side by side but 0.1 short");
            Assert.IsTrue(Solve(cafe, At(3.1f, 0f)).valid, "side by side with a 0.1 gap");
            Assert.IsFalse(Solve(cafe, At(0f, 1.9f)).valid, "front to back but 0.1 short");
            Assert.IsTrue(Solve(cafe, At(0f, 2.1f)).valid, "front to back with a 0.1 gap");
            Assert.IsTrue(Solve(cafe, At(3.1f, 2.1f)).valid, "diagonal neighbours only share a corner region");

            // Turned a quarter, the 3 x 2 needs 1.5 + 1 = 2.5 sideways instead of 3.
            float quarter = Mathf.PI * 0.5f;
            Assert.IsFalse(Solve(cafe, At(2.4f, 0f), quarter).valid, "quarter turn, overlapping");
            Assert.IsTrue(Solve(cafe, At(2.62f, 0f), quarter).valid, "quarter turn, clear");

            // A 45 degree turn pokes a corner in where the axis-aligned test would pass.
            float diag = Mathf.PI * 0.25f;
            Assert.IsFalse(Solve(hut, At(2.6f, 0f), diag).valid, "rotated corner intrudes"); // hut half-diagonal 1.41 > 2.6 - 1.5
            Assert.IsTrue(Solve(hut, At(3.05f, 0f), diag).valid, "rotated corner clears");
            Assert.IsTrue(Solve(hut, At(2.6f, 0f), 0f).valid, "same spot unrotated is fine (needs 1.5 + 1)");

            // Moving a building ignores itself.
            Assert.IsTrue(Solve(cafe, At(0.5f, 0f), 0f, false, a.uid).valid, "a building never blocks its own move");
        }

        [Test]
        public void CirclesOverlapByDistance()
        {
            Build(pool, site); // diameter 3
            Assert.IsFalse(Solve(ride, At(2.9f, 0f)).valid, "circle-circle 0.1 short");
            Assert.IsTrue(Solve(ride, At(3.1f, 0f)).valid, "circle-circle with a 0.1 gap");
            Vector3 diag = At(2.2f, 2.2f); // 3.11 away
            Assert.IsTrue(Solve(ride, diag).valid, "distance is what matters for circles, in any direction");
            Assert.IsFalse(Solve(ride, At(2.05f, 2.05f)).valid, "2.9 away on the diagonal");

            // Circle against a rectangle's corner: the gap to the corner decides, not the bounding boxes.
            // (Circles are tested as a circumscribed decagon, so allow for its corners: never under-reports.)
            Assert.IsTrue(Solve(cafe, At(3.2f, 0f)).valid, "rect beside circle");
            Assert.IsFalse(Solve(cafe, At(2.8f, 0f)).valid, "rect into circle");
            // Corner of a 2x2 hut at (1.9, 1.9): its nearest corner (0.9, 0.9) is 1.27 from the pool centre -> inside (radius 1.5).
            Assert.IsFalse(Solve(hut, At(1.9f, 1.9f)).valid, "corner inside the circle");
            // At (2.3, 2.3) the nearest corner (1.3, 1.3) is 1.84 away -> clear, even though the bounding boxes overlap.
            Assert.IsTrue(Solve(hut, At(2.3f, 2.3f)).valid, "corner clear of the circle");
        }

        [Test]
        public void DecorationsGoAlmostAnywhere()
        {
            Placed a = Build(cafe, site);
            Assert.IsFalse(Solve(lamp, site).valid, "not inside a building");
            Assert.AreSame(a, Solve(lamp, site).blocker);
            Assert.IsTrue(Solve(lamp, At(1.8f, 0f)).valid, "right up against the wall");

            Vector3 spot = At(5f, 5f);
            Placed first = Build(lamp, spot);
            Assert.IsFalse(Solve(lamp, spot).valid, "not two identical decorations on the very same spot");
            Assert.IsTrue(Solve(flower, spot).valid, "different decorations may share a spot");
            Assert.IsTrue(Solve(lamp, At(5.2f, 5f)).valid, "identical decorations may overlap when nudged");
            Assert.IsTrue(Solve(tree, At(5.1f, 5.1f)).valid);
            Assert.AreEqual(0, Solve(flower, spot).displaced.Count, "decorations never displace anything");

            // A building may be dropped onto decorations: they are listed for clearing, not treated as blockers.
            PlacementResult over = Solve(hut, At(5.3f, 5.2f));
            Assert.IsTrue(over.valid);
            Assert.AreEqual(1, over.displaced.Count);
            Assert.AreSame(first, over.displaced[0]);
            Assert.AreEqual(0, Solve(hut, At(9f, -6f)).displaced.Count, "nothing to displace far away");
        }

        [Test]
        public void WaterRulesAreTheOnlyTerrainRules()
        {
            Vector3 deep = TestContent.FindWater(w, site, 1.2f, 3f);
            Assert.AreNotEqual(Vector3.zero, deep, "test planet should have deep sea");
            // A knee-deep lagoon, dug well away from the building site.
            Vector3 shallow = TestContent.Level(w, At(24f, 0f), 4f, -0.3f);

            PlacementResult res = Solve(cafe, deep);
            Assert.IsFalse(res.valid); Assert.AreEqual(PlaceIssue.DeepWater, res.issue);
            Assert.IsFalse(Solve(lamp, deep).valid, "decorations cannot go in the deep sea either");
            Assert.AreEqual("The water is too deep here", PlacementResult.Describe(res.issue));

            Assert.IsTrue(Solve(cafe, shallow).valid, "shallows are reclaimed automatically");
            Assert.GreaterOrEqual(Solve(cafe, shallow).height, 0.12f, "reclaimed land sits above the waterline");

            res = Solve(pier, site);
            Assert.IsFalse(res.valid, "floating buildings need water"); Assert.AreEqual(PlaceIssue.NeedsWater, res.issue);
            res = Solve(pier, shallow);
            Assert.IsTrue(res.valid, "floating building on the shallows: " + res.issue);
            Assert.AreEqual(0f, res.height, "floating buildings sit at sea level");
            Assert.IsTrue(Solve(pier, deep).valid, "floating buildings do not mind deep water");

            // Steep ground is never a reason to refuse: the highest peak is still buildable.
            int peak = 0;
            for (int v = 1; v < w.Terrain.Height.Length; v++) if (w.Terrain.Height[v] > w.Terrain.Height[peak]) peak = v;
            Assert.IsTrue(Solve(cafe, w.Terrain.Grid.Verts[peak]).valid, "mountains are buildable");
            foreach (PlaceIssue issue in Enum.GetValues(typeof(PlaceIssue)))
                Assert.AreEqual(issue == PlaceIssue.None, PlacementResult.Describe(issue).Length == 0, "every refusal explains itself");
        }

        // ------------------------------------------------------------------ snapping

        [Test]
        public void FreePlacementChangesNothing()
        {
            Build(cafe, site, 0.3f);
            Vector3 raw = At(3.4f, 0.3f);
            PlacementResult res = Solve(cafe, raw, 0.47f);
            MathTests.AssertVec(raw, res.dir, 1e-6f, "position untouched");
            Assert.AreEqual(0.47f, res.yaw, 1e-6f);
            Assert.IsFalse(res.snappedAngle || res.snappedToNeighbour || res.snappedToPath || res.hasGuide);
            // Any angle at all is allowed.
            for (float yaw = -3.1f; yaw < 3.1f; yaw += 0.173f) Assert.AreEqual(yaw, Solve(hut, At(-8f, 3f), yaw).yaw, 1e-5f);
        }

        [Test]
        public void AngleSnapsToFifteenDegreesOnOpenGround()
        {
            PlacementResult res = Solve(cafe, site, 0.3f, true);
            Assert.IsTrue(res.snappedAngle);
            Assert.AreEqual(15f * Mathf.Deg2Rad, res.yaw, 1e-4f, "17.2 degrees snaps to 15");
            Assert.IsFalse(res.snappedToNeighbour || res.snappedToPath);
            MathTests.AssertVec(site, res.dir, 1e-6f, "angle snapping never moves the building");
            res = Solve(cafe, site, 45f * Mathf.Deg2Rad, true);
            Assert.IsFalse(res.snappedAngle, "already on a step");
            // Decorations are never snapped: flowers want to be scattered.
            res = Solve(lamp, site, 0.3f, true);
            Assert.AreEqual(0.3f, res.yaw, 1e-6f);
            // A custom step.
            res = Placement.Solve(w, cafe, site, 0.3f, new SnapOptions { enabled = true, angleStepDeg = 45f });
            Assert.AreEqual(0f, res.yaw, 1e-4f);
        }

        [Test]
        public void SnappingToANeighbourSitsFlushAlignedAndClear()
        {
            const float gap = 0.12f; // twice the placement gap
            foreach (float baseYaw in new[] { 0f, 0.3f, -2.2f })
                foreach (int side in new[] { -1, 1 })
                {
                    using (TestResort fresh = TestContent.Resort())
                    {
                        World world = fresh.World;
                        fresh.Sim.Economy.Money = 100000;
                        Vector3 origin = TestContent.Site(world);
                        PlacementResult first = Placement.Solve(world, cafe, origin, baseYaw, SnapOptions.Free);
                        var cmd = new PlaceCommand { def = cafe, dir = first.dir, yaw = first.yaw, height = first.height, cost = cafe.cost };
                        Assert.IsTrue(fresh.Sim.Execute(cmd));
                        Placed a = cmd.Result;

                        // Dropped roughly beside it: 0.4 away, 0.3 out of line and 10 degrees askew.
                        Vector3 raw = SphereMath.Offset(a.dir, a.yaw, side * (3f + 0.4f), 0.3f, R);
                        float rawYaw = SphereMath.TransportYaw(a.dir, a.yaw, raw) + 10f * Mathf.Deg2Rad;
                        PlacementResult res = Placement.Solve(world, cafe, raw, rawYaw, SnapOptions.Assist);
                        string ctx = "yaw " + baseYaw + " side " + side;
                        Assert.IsTrue(res.snappedToNeighbour, ctx);
                        Assert.IsTrue(res.valid, ctx + ": snapped pose must be buildable, got " + res.issue);
                        Assert.IsTrue(res.hasGuide, ctx);
                        MathTests.AssertVec(a.dir, res.guideFrom, 1e-6f, ctx + " guide starts at the neighbour");
                        Vector2 l = SphereMath.ToLocal(a.dir, a.yaw, res.dir, R);
                        Assert.AreEqual(side * (3f + gap), l.x, 5e-3f, ctx + ": flush against the side");
                        Assert.AreEqual(0f, l.y, 5e-3f, ctx + ": centres lined up");
                        float rel = SphereMath.WrapAngle(res.yaw - SphereMath.TransportYaw(a.dir, a.yaw, res.dir));
                        Assert.AreEqual(0f, rel, 2e-3f, ctx + ": same rotation as the neighbour");
                        Assert.IsFalse(Placement.Overlaps(cafe, res.dir, res.yaw, a, R, 0f), ctx + ": must not overlap");
                        Assert.IsTrue(Placement.Overlaps(cafe, res.dir, res.yaw, a, R, 0.3f), ctx + ": but it should be nearly touching");

                        // Dropped in front, a quarter turn round (85 degrees): the 3 x 2 presents its short side.
                        raw = SphereMath.Offset(a.dir, a.yaw, 0.25f, side * (1f + 1.5f + 0.5f), R);
                        rawYaw = SphereMath.TransportYaw(a.dir, a.yaw, raw) + 85f * Mathf.Deg2Rad;
                        res = Placement.Solve(world, cafe, raw, rawYaw, SnapOptions.Assist);
                        Assert.IsTrue(res.snappedToNeighbour && res.valid, ctx + " quarter turn: " + res.issue);
                        l = SphereMath.ToLocal(a.dir, a.yaw, res.dir, R);
                        Assert.AreEqual(0f, l.x, 5e-3f, ctx + " quarter turn: centred");
                        Assert.AreEqual(side * (1f + 1.5f + gap), l.y, 5e-3f, ctx + " quarter turn: flush front/back");
                        rel = SphereMath.WrapAngle(res.yaw - SphereMath.TransportYaw(a.dir, a.yaw, res.dir));
                        Assert.AreEqual(Mathf.PI * 0.5f, rel, 2e-3f, ctx + " quarter turn: exactly 90 degrees");
                        Assert.IsFalse(Placement.Overlaps(cafe, res.dir, res.yaw, a, R, 0f), ctx + " quarter turn: must not overlap");
                    }
                }
        }

        [Test]
        public void NeighbourSnapLeavesDeliberatePlacementsAlone()
        {
            Placed a = Build(cafe, site);
            // Clearly askew (40 degrees off) and not close to a tidy spot: left exactly where the player put it.
            Vector3 raw = At(5.2f, 1.4f);
            float yaw = 40f * Mathf.Deg2Rad;
            PlacementResult res = Solve(cafe, raw, yaw, true);
            Assert.IsFalse(res.snappedToNeighbour);
            MathTests.AssertVec(raw, res.dir, 1e-6f, "position untouched");
            // Too far away for the neighbour to matter at all: ordinary angle snapping applies.
            res = Solve(cafe, At(12f, 0f), 0.3f, true);
            Assert.IsFalse(res.snappedToNeighbour);
            Assert.IsTrue(res.snappedAngle);
            // Moving a building does not snap it to its own old position.
            res = Solve(cafe, At(0.3f, 0.2f), 0.05f, true, a.uid);
            Assert.IsFalse(res.snappedToNeighbour, "a building is not its own neighbour");
        }

        [Test]
        public void SnappingToAPathFacesThePath()
        {
            // A straight path running "north" through the site.
            var raw = new List<Vector3>();
            for (int i = -10; i <= 10; i++) raw.Add(At(0f, i));
            List<Vector3> pts = w.Paths.Process(raw, false, out _);
            PathEdge edge = w.Paths.Add(0, pts);
            float want = cafe.HalfD + edge.width * 0.5f + 0.12f;

            foreach (float side in new[] { -1f, 1f })
                foreach (float rawYaw in new[] { 0f, 1.3f, -2.7f })
                {
                    Vector3 drop = At(side * (want + 0.6f), 2.2f);
                    PlacementResult res = Solve(cafe, drop, rawYaw, true);
                    string ctx = "side " + side + " yaw " + rawYaw;
                    Assert.IsTrue(res.snappedToPath, ctx);
                    Assert.IsTrue(res.valid, ctx + ": " + res.issue);
                    Assert.IsTrue(w.Paths.Nearest(res.dir, 6f, out Vector3 nearest, out _, out _), ctx);
                    // The front door looks straight at the path...
                    Vector3 forward = SphereMath.Forward(res.dir, res.yaw);
                    Assert.Greater(Vector3.Dot(forward, SphereMath.Heading(res.dir, nearest)), 0.99f, ctx + ": door should face the path");
                    // ...and the building stands at the kerb: door on the path edge, body clear of it.
                    Assert.AreEqual(want, SphereMath.Angle(res.dir, nearest) * R, 0.25f, ctx + ": distance from the path");
                    Vector2 l = SphereMath.ToLocal(site, 0f, res.dir, R);
                    Assert.Greater(Mathf.Abs(l.x) - cafe.HalfD, edge.width * 0.5f - 0.01f, ctx + ": building must not sit on the path");
                    Assert.AreEqual(Mathf.Sign(side), Mathf.Sign(l.x), ctx + ": stays on the side it was dropped");
                    Vector3 door = w.EntrancePoint(new Placed { def = cafe, dir = res.dir, yaw = res.yaw });
                    Assert.Less(Mathf.Abs(SphereMath.ToLocal(site, 0f, door, R).x), edge.width * 0.5f + 0.15f, ctx + ": the doorstep should land on the path");
                }

            // Too far from any path: untouched by path snapping.
            Assert.IsFalse(Solve(cafe, At(9f, 0f), 0.3f, true).snappedToPath);
        }

        // ------------------------------------------------------------------ commands

        [Test]
        public void BuildingOverDecorationsClearsThemAndUndoBringsThemBack()
        {
            Placed l1 = Build(lamp, At(0.3f, 0.2f), 1f, 1, 1), f1 = Build(flower, At(-0.5f, 0.4f), 2f), t1 = Build(tree, At(0.1f, -0.6f), 3f);
            Placed far = Build(flower, At(6f, 6f));
            int[] uids = { l1.uid, f1.uid, t1.uid };
            Vector3[] dirs = { l1.dir, f1.dir, t1.dir };
            Snapshot before = Capture();
            Assert.AreEqual(4, w.DecoCount);

            PlacementResult res = Solve(cafe, site);
            Assert.AreEqual(3, res.displaced.Count);
            var cmd = new PlaceCommand { def = cafe, dir = res.dir, yaw = res.yaw, height = res.height, cost = cafe.cost };
            Assert.IsTrue(sim.Execute(cmd));
            Assert.AreEqual(before.money - cafe.cost, sim.Economy.Money, "charged once");
            foreach (int uid in uids) Assert.IsNull(w.Get(uid), "decoration under the footprint should be gone");
            Assert.IsNotNull(w.Get(far.uid), "decorations elsewhere are untouched");
            Assert.AreEqual(1, w.DecoCount);
            Snapshot built = Capture();

            Assert.AreSame(cmd, sim.History.Undo());
            AssertSame(before, Capture(), "undo of a build over decorations");
            for (int i = 0; i < uids.Length; i++)
            {
                Placed back = w.Get(uids[i]);
                Assert.IsNotNull(back, "decoration should be restored with its old id");
                MathTests.AssertVec(dirs[i], back.dir, 1e-7f, "restored position");
            }
            Assert.AreEqual(1, w.Get(l1.uid).variant); Assert.AreEqual(1, w.Get(l1.uid).theme); Assert.AreEqual(1f, w.Get(l1.uid).yaw, 1e-6f);

            Assert.AreSame(cmd, sim.History.Redo());
            AssertSame(built, Capture(), "redo of a build over decorations");
            Assert.AreEqual(cmd.uid, cmd.Result.uid, "redo keeps the building's id so later commands still find it");
        }

        [Test]
        public void GroundIsLevelledUnderTheFootprint()
        {
            // Rough the ground up first so there is something to level.
            var stroke = new SculptDelta();
            Landscaping.Brush(w, At(1.2f, 0.4f), 3f, BrushMode.Raise, 1.5f, 0, stroke);
            Landscaping.Brush(w, At(-1.5f, -0.8f), 2.5f, BrushMode.Lower, 0.6f, 0, stroke);
            Assert.IsFalse(stroke.IsEmpty);
            float[] rough = (float[])w.Terrain.Height.Clone();

            foreach (BuildingDef def in new[] { cafe, pool })
            {
                float yaw = def == cafe ? 0.6f : 0f;
                PlacementResult res = Solve(def, site, yaw);
                Assert.IsTrue(res.valid);
                var cmd = new PlaceCommand { def = def, dir = res.dir, yaw = res.yaw, height = res.height, cost = def.cost };
                Assert.IsTrue(sim.Execute(cmd));
                Assert.AreEqual(res.height, cmd.Result.baseHeight, 1e-6f, "the building stands at the solved height");

                var near = new List<int>();
                GeoGrid g = w.Terrain.Grid;
                g.Within(site, (def.BoundRadius + 4f) / R, near);
                int under = 0, changed = 0;
                foreach (int v in near)
                {
                    Vector2 l = SphereMath.ToLocal(res.dir, res.yaw, g.Verts[v], R);
                    bool inside = def.IsCircle ? l.magnitude <= def.HalfW : Mathf.Abs(l.x) <= def.HalfW && Mathf.Abs(l.y) <= def.HalfD;
                    if (inside) { under++; Assert.AreEqual(res.height, w.Terrain.Height[v], 0.0021f, def.id + ": vertex under the footprint is not level"); }
                    if (w.Terrain.Height[v] != rough[v]) changed++;
                }
                Assert.Greater(under, 3, "footprint should cover several grid vertices");
                Assert.Greater(changed, under, "the surroundings are blended in, not left as a cliff");

                // No floating corners and nothing poking through the floor, anywhere along the walls.
                var poly = new Vector2[12];
                int n = Placement.Corners(def, 0f, poly);
                for (int i = 0; i < n; i++)
                    for (float t = 0f; t < 1f; t += 0.25f)
                    {
                        Vector2 edge = Vector2.Lerp(poly[i], poly[(i + 1) % n], t);
                        if (def.IsCircle) edge = edge.normalized * def.HalfW;
                        float h = w.Terrain.SampleHeight(SphereMath.Offset(res.dir, res.yaw, edge.x, edge.y, R));
                        Assert.AreEqual(res.height, h, 0.01f, def.id + ": ground at the wall is not at floor height");
                    }
                Assert.AreEqual(res.height, w.Terrain.SampleHeight(res.dir), 0.005f);

                sim.History.Undo();
                for (int v = 0; v < rough.Length; v++) if (w.Terrain.Height[v] != rough[v]) Assert.Fail("undo did not restore the terrain at vertex " + v);
            }
        }

        [Test]
        public void NewBuildingsNeverDigUnderTheirNeighbours()
        {
            Placed a = Build(cafe, site);
            float floor = a.baseHeight;
            // Build a neighbour at a very different height right next door.
            PlacementResult res = Solve(hut, At(2.7f, 0f));
            Assert.IsTrue(res.valid);
            var cmd = new PlaceCommand { def = hut, dir = res.dir, yaw = res.yaw, height = floor + 1.5f, cost = hut.cost };
            Assert.IsTrue(sim.Execute(cmd));
            var near = new List<int>();
            w.Terrain.Grid.Within(a.dir, cafe.BoundRadius / R, near);
            foreach (int v in near)
            {
                Vector2 l = SphereMath.ToLocal(a.dir, a.yaw, w.Terrain.Grid.Verts[v], R);
                if (Mathf.Abs(l.x) <= cafe.HalfW && Mathf.Abs(l.y) <= cafe.HalfD)
                    Assert.AreEqual(floor, w.Terrain.Height[v], 0.0021f, "the neighbour's floor was disturbed");
            }
        }

        [Test]
        public void EveryCommandUndoesAndRedoesExactly()
        {
            // A spot with wild vegetation to clear, found before anything is built.
            int wild = -1;
            var around = new List<int>();
            w.Terrain.Grid.Within(site, 60f / R, around);
            foreach (int v in around) if (w.Vegetation.Visible(v) && SphereMath.Angle(w.Terrain.Grid.Verts[v], site) * R > 13f) { wild = v; break; }
            Assert.GreaterOrEqual(wild, 0, "test planet should have vegetation somewhere near the site");

            var states = new List<Snapshot> { Capture() };
            var labels = new List<string>();
            void Do(BuildCommand cmd, string label)
            {
                Assert.IsTrue(sim.Execute(cmd), label);
                states.Add(Capture()); labels.Add(label);
                Assert.AreEqual(states[states.Count - 2].money - cmd.cost, sim.Economy.Money, label + ": cost");
            }

            PlacementResult p = Solve(cafe, site, 0.4f);
            var placeA = new PlaceCommand { def = cafe, dir = p.dir, yaw = p.yaw, height = p.height, cost = cafe.cost };
            Do(placeA, "place cafe");
            p = Solve(pool, At(5f, 1f));
            var placeB = new PlaceCommand { def = pool, dir = p.dir, yaw = p.yaw, height = p.height, cost = pool.cost, variant = 1, theme = 1 };
            Do(placeB, "place pool");
            Do(new PlaceCommand { def = flower, dir = At(-3f, 2f), yaw = 1f, height = Solve(flower, At(-3f, 2f)).height, cost = flower.cost }, "place flowers");

            Placed a = placeA.Result;
            p = Solve(cafe, At(-4f, -3f), 1.9f, false, a.uid);
            Assert.IsTrue(p.valid);
            Do(new MoveCommand { uid = a.uid, fromDir = a.dir, fromYaw = a.yaw, fromHeight = a.baseHeight, toDir = p.dir, toYaw = p.yaw, toHeight = p.height }, "move cafe");
            Do(new RestyleCommand { uid = a.uid, fromVariant = a.variant, toVariant = 1, fromTheme = a.theme, toTheme = 1, cost = 0 }, "restyle cafe");
            Do(new UpgradeCommand { uid = a.uid, cost = a.UpgradeCost }, "upgrade cafe");
            Assert.AreEqual(2, w.Get(a.uid).level);
            Do(new UpgradeCommand { uid = a.uid, cost = w.Get(a.uid).UpgradeCost }, "upgrade cafe again");

            var raw = new List<Vector3> { At(-4f, -1.5f), At(-1f, 1f), At(2f, 0f), At(5f, 3f) };
            List<Vector3> pts = w.Paths.Process(raw, true, out _);
            var pathCmd = new PathAddCommand { style = 1, pts = pts, cost = Mathf.RoundToInt(PathNetwork.Length(pts, R) * w.Paths.Style(1).cost) };
            Do(pathCmd, "lay path");
            List<Vector3> pts2 = w.Paths.Process(new List<Vector3> { At(2f, 0f), At(2f, -6f) }, true, out _);
            var path2 = new PathAddCommand { style = 0, pts = pts2, cost = 30 };
            Do(path2, "lay second path");
            Do(new PathRemoveCommand(w.Paths.Get(pathCmd.id)) { cost = -10 }, "remove first path");

            var stroke = new SculptDelta();
            Vector3 hill = At(8f, -5f);
            for (int i = 0; i < 4; i++) Landscaping.Brush(w, hill, 3f, BrushMode.Raise, 0.3f, 0, stroke);
            Landscaping.Brush(w, hill, 2f, BrushMode.Paint, 1f, Biome.Dry, stroke);
            Landscaping.Brush(w, At(7f, -4f), 2f, BrushMode.Smooth, 0.4f, 0, stroke);
            Landscaping.Brush(w, At(9f, -6f), 2f, BrushMode.Flatten, 0.3f, 0, stroke, 0.8f);
            Landscaping.Brush(w, At(8f, -7f), 1.5f, BrushMode.Lower, 0.2f, 0, stroke);
            Assert.IsFalse(stroke.IsEmpty);
            Do(new SculptCommand(stroke, hill), "landscaping");

            Vector3 wildDir = w.Terrain.Grid.Verts[wild];
            List<int> cleared = w.Vegetation.Clear(wildDir, 2.5f, R);
            Assert.Greater(cleared.Count, 0);
            Assert.IsFalse(w.Vegetation.Visible(wild));
            Do(new ClearWildCommand(cleared, wildDir), "clear vegetation");

            Do(new RemoveCommand(placeB.Result), "demolish pool");
            Assert.AreEqual(-placeB.Result.SellValue, -Mathf.RoundToInt(pool.cost * 0.6f), "demolition refunds 60%");

            // Undo everything, checking each intermediate state, then redo everything.
            for (int i = labels.Count - 1; i >= 0; i--)
            {
                Assert.IsTrue(sim.History.CanUndo);
                Assert.IsNotNull(sim.History.Undo());
                AssertSame(states[i], Capture(), "after undoing '" + labels[i] + "'");
            }
            Assert.IsFalse(sim.History.CanUndo);
            Assert.IsNull(sim.History.Undo());
            Assert.AreEqual(0, w.Items.Count); Assert.AreEqual(0, w.Paths.Edges.Count);
            Assert.IsTrue(w.Vegetation.Visible(wild), "cleared vegetation grows back on undo");
            for (int i = 0; i < labels.Count; i++)
            {
                Assert.IsTrue(sim.History.CanRedo);
                Assert.IsNotNull(sim.History.Redo());
                AssertSame(states[i + 1], Capture(), "after redoing '" + labels[i] + "'");
            }
            Assert.IsFalse(sim.History.CanRedo);
            Assert.IsNull(sim.History.Redo());

            // A fresh action after an undo discards the redo branch.
            sim.History.Undo();
            Assert.IsTrue(sim.History.CanRedo);
            Assert.IsTrue(sim.Execute(new PlaceCommand { def = lamp, dir = At(-8f, 8f), height = 0.5f, cost = lamp.cost }));
            Assert.IsFalse(sim.History.CanRedo);
            Assert.AreEqual("Build " + lamp.name, sim.History.UndoLabel);
        }

        [Test]
        public void MovingABuildingMovesItsFootprintAndDoor()
        {
            Placed a = Build(cafe, site);
            int oldDoor = a.entranceNode;
            var under = new List<int>();
            for (int v = 0; v < w.Nav.BlockCount.Length; v++) if (w.Nav.BlockCount[v] > 0) under.Add(v);
            Assert.Greater(under.Count, 3);

            PlacementResult res = Solve(cafe, At(7f, 2f), 1.2f, false, a.uid);
            Assert.IsTrue(sim.Execute(new MoveCommand { uid = a.uid, fromDir = a.dir, fromYaw = a.yaw, fromHeight = a.baseHeight, toDir = res.dir, toYaw = res.yaw, toHeight = res.height }));
            foreach (int v in under) Assert.AreEqual(0, w.Nav.BlockCount[v], "old footprint should be walkable again");
            Assert.IsTrue(w.Nav.Walkable(under[0]));
            MathTests.AssertVec(res.dir, a.dir, 1e-6f, "moved");
            Assert.AreNotEqual(oldDoor, a.entranceNode, "the door moves with the building");
            MathTests.AssertVec(w.EntrancePoint(a), a.entranceDir, 1e-6f, "door position");
            Assert.IsTrue(w.Nav.Walkable(a.entranceNode), "the door opens onto walkable ground");
            Assert.AreSame(a, w.Pick(res.dir), "it can be picked at its new position");
            Assert.IsNull(w.Pick(site), "and no longer at the old one");
            Assert.AreEqual(1, w.CountOf("food")); Assert.AreEqual(1, w.ByNeed[Need.Food].Count);

            sim.History.Undo();
            MathTests.AssertVec(site, a.dir, 1e-6f, "undo moves it back");
            Assert.AreEqual(oldDoor, a.entranceNode);
            foreach (int v in under) Assert.AreEqual(1, w.Nav.BlockCount[v]);
        }

        [Test]
        public void UpgradesAndPricesChangeTheNumbers()
        {
            Placed a = Build(cafe, site);
            Assert.AreEqual(8, a.Capacity); Assert.AreEqual(10, a.Price);
            Assert.AreEqual(Mathf.RoundToInt(cafe.cost * 1.0f), a.UpgradeCost);
            double money = sim.Economy.Money;
            Assert.IsTrue(sim.Upgrade(a));
            Assert.AreEqual(2, a.level); Assert.AreEqual(12, a.Capacity); Assert.AreEqual(12, a.Price);
            Assert.AreEqual(money - cafe.cost, sim.Economy.Money);
            Assert.IsTrue(sim.Upgrade(a));
            Assert.AreEqual(3, a.level); Assert.AreEqual(16, a.Capacity); Assert.AreEqual(14, a.Price);
            Assert.IsFalse(sim.Upgrade(a), "no fourth level"); Assert.AreEqual(0, a.UpgradeCost);
            Assert.AreEqual(2, sim.Staff.Required, "a fully upgraded building needs double the staff");

            Assert.IsTrue(sim.SetPrice(a, 0)); Assert.AreEqual(Mathf.RoundToInt(10 * 0.7f * 1.4f), a.Price);
            Assert.IsTrue(sim.SetPrice(a, 2)); Assert.AreEqual(Mathf.RoundToInt(10 * 1.45f * 1.4f), a.Price);
            Assert.IsTrue(sim.SetPrice(a, 9)); Assert.AreEqual(2, a.priceTier, "tier is clamped");
            Assert.IsFalse(sim.SetPrice(null, 1)); Assert.IsFalse(sim.Upgrade(null));

            sim.History.Undo(); sim.History.Undo();
            Assert.AreEqual(1, a.level); Assert.AreEqual(money, sim.Economy.Money, "both upgrades refunded");
            Assert.AreEqual(1, sim.Staff.Required);
        }

        [Test]
        public void ConstructionIsRefusedWhenBrokeAndFreeInSandbox()
        {
            sim.Economy.Money = 100;
            PlacementResult res = Solve(cafe, site);
            var cmd = new PlaceCommand { def = cafe, dir = res.dir, yaw = res.yaw, height = res.height, cost = cafe.cost };
            float[] heights = (float[])w.Terrain.Height.Clone();
            Assert.IsFalse(sim.Execute(cmd), "cannot afford it");
            Assert.AreEqual(0, w.Items.Count); Assert.AreEqual(100, sim.Economy.Money); Assert.IsFalse(sim.History.CanUndo);
            for (int v = 0; v < heights.Length; v++) if (heights[v] != w.Terrain.Height[v]) Assert.Fail("a refused build still flattened the ground");

            using (var sandbox = new TestResort(1, 256, TestContent.Data, null, true))
            {
                sandbox.Sim.Economy.Money = 0;
                Assert.IsTrue(sandbox.Sim.Sandbox);
                var free = new PlaceCommand { def = cafe, dir = site, height = 0.5f, cost = cafe.cost };
                Assert.IsTrue(sandbox.Sim.Execute(free), "sandbox ignores cost");
                Assert.AreEqual(0, sandbox.Sim.Economy.Money, "sandbox never charges");
                Assert.IsTrue(sandbox.Sim.IsUnlocked(sandbox.Data.Building("t_club")), "sandbox unlocks everything");
            }
            Assert.IsFalse(sim.IsUnlocked(data.Building("t_club")), "level 3 building at level 1");
        }

        [Test]
        public void HistoryIsBounded()
        {
            for (int i = 0; i < BuildHistory.Limit + 15; i++)
                Assert.IsTrue(sim.Execute(new PlaceCommand { def = lamp, dir = At(-8f + i * 0.25f, 6f), height = 0.5f, cost = lamp.cost }));
            int undone = 0;
            while (sim.History.CanUndo) { sim.History.Undo(); undone++; }
            Assert.AreEqual(BuildHistory.Limit, undone);
            Assert.AreEqual(15, w.Items.Count, "the oldest actions are permanent");
            sim.History.Clear();
            Assert.IsFalse(sim.History.CanRedo);
        }

        [Test]
        public void QueryAndPickFindWhatIsThere()
        {
            Placed a = Build(cafe, site, 0.5f), b = Build(pool, At(6f, 0f)), l = Build(lamp, At(2.2f, 0f));
            var found = new List<Placed>();
            w.Query(site, 0.1f, found);
            CollectionAssert.Contains(found, a); CollectionAssert.DoesNotContain(found, b);
            w.Query(site, 20f, found);
            Assert.AreEqual(3, found.Count);
            Assert.AreSame(a, w.Pick(site));
            Assert.AreSame(b, w.Pick(At(6.8f, 0.5f)), "inside the pool's circle");
            Assert.IsNull(w.Pick(At(6f + 1.9f, 0f)), "just outside the pool's circle");
            Assert.AreSame(l, w.Pick(At(2.25f, 0.05f)), "small decorations are still tappable");
            Assert.IsNull(w.Pick(At(-9f, -9f)));
            Assert.AreSame(a, w.Get(a.uid)); Assert.IsNull(w.Get(9999));
            Assert.AreEqual(1, w.CountOfId("t_cafe")); Assert.AreEqual(0, w.CountOfId("t_hut")); Assert.AreEqual(1, w.DecoCount);
        }

        // ------------------------------------------------------------------ paths

        [Test]
        public void StrokesBecomeEvenSmoothPaths()
        {
            // A jittery zig-zag with right-angle corners, as a finger would draw it.
            var rng = new Rng(51);
            var raw = new List<Vector3>();
            Vector2[] corners = { new Vector2(-8, -6), new Vector2(-8, 2), new Vector2(0, 2), new Vector2(0, -5), new Vector2(7, -5), new Vector2(7, 6) };
            for (int c = 0; c < corners.Length - 1; c++)
                for (float t = 0f; t < 1f; t += 0.07f)
                {
                    Vector2 p = Vector2.Lerp(corners[c], corners[c + 1], t);
                    raw.Add(At(p.x + rng.Range(-0.08f, 0.08f), p.y + rng.Range(-0.08f, 0.08f)));
                }
            raw.Add(At(7f, 6f));

            List<Vector3> pts = w.Paths.Process(raw, false, out bool truncated);
            Assert.IsFalse(truncated);
            Assert.Greater(pts.Count, 40);
            MathTests.AssertVec(raw[0], pts[0], 1e-6f, "starts where the finger started");
            MathTests.AssertVec(raw[raw.Count - 1], pts[pts.Count - 1], 1e-6f, "ends where the finger ended");
            float maxTurn = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                Assert.AreEqual(1f, pts[i].magnitude, 1e-4f);
                if (i == 0) continue;
                float d = SphereMath.Angle(pts[i - 1], pts[i]) * R;
                if (i < pts.Count - 1) Assert.AreEqual(PathNetwork.Spacing, d, 0.04f, "segment " + i + " is not evenly spaced");
                else Assert.IsTrue(d > 0.01f && d <= PathNetwork.Spacing + 0.13f, "last segment length " + d);
                if (i < pts.Count - 1)
                {
                    float turn = SphereMath.Angle(SphereMath.Heading(pts[i], pts[i + 1]), -SphereMath.Heading(pts[i], pts[i - 1]));
                    maxTurn = Mathf.Max(maxTurn, turn);
                }
            }
            Assert.Less(maxTurn * Mathf.Rad2Deg, 80f, "right-angle corners should be rounded off, sharpest turn was " + maxTurn * Mathf.Rad2Deg);
            Assert.Less(PathNetwork.Length(pts, R), PathNetwork.Length(raw, R), "smoothing shortens a zig-zag");
            Assert.Greater(PathNetwork.Length(pts, R), 30f);
            // Every part of the stroke is still roughly followed (corners are cut by at most a couple of units).
            foreach (Vector2 c in corners)
            {
                float best = float.MaxValue;
                foreach (Vector3 p in pts) best = Mathf.Min(best, SphereMath.Angle(p, At(c.x, c.y)) * R);
                Assert.Less(best, 1.6f, "path wandered away from the stroke");
            }

            // A sweeping curve stays a sweeping curve: no kinks at all.
            var arc = new List<Vector3>();
            for (float a = 0f; a < 2.6f; a += 0.06f) arc.Add(At(Mathf.Cos(a) * 7f + rng.Range(-0.05f, 0.05f), Mathf.Sin(a) * 7f + rng.Range(-0.05f, 0.05f)));
            List<Vector3> curve = w.Paths.Process(arc, false, out _);
            for (int i = 1; i < curve.Count - 2; i++)
            {
                float turn = SphereMath.Angle(SphereMath.Heading(curve[i], curve[i + 1]), -SphereMath.Heading(curve[i], curve[i - 1])) * Mathf.Rad2Deg;
                Assert.Less(turn, 14f, "kink of " + turn + " degrees in a smooth curve at point " + i);
                Assert.AreEqual(7f, SphereMath.Angle(curve[i], site) * R, 0.35f, "curve drifted off the stroke");
            }

            // Degenerate strokes.
            Assert.AreEqual(0, w.Paths.Process(null, true, out _).Count);
            Assert.AreEqual(0, w.Paths.Process(new List<Vector3>(), true, out _).Count);
            Assert.AreEqual(1, w.Paths.Process(new List<Vector3> { site }, false, out _).Count, "a tap is a single point");
            List<Vector3> two = w.Paths.Process(new List<Vector3> { At(0, 0), At(0, 3f) }, false, out _);
            Assert.AreEqual(3f, PathNetwork.Length(two, R), 0.01f);
        }

        [Test]
        public void StrokesStopAtDeepWater()
        {
            Vector3 deep = TestContent.FindWater(w, site, 1.5f, 3f);
            var raw = new List<Vector3>();
            for (int i = 0; i <= 40; i++) raw.Add(SphereMath.Slerp(site, deep, i / 40f));
            List<Vector3> pts = w.Paths.Process(raw, false, out bool truncated);
            Assert.IsTrue(truncated, "a stroke into the deep sea is cut short");
            Assert.Greater(pts.Count, 2);
            foreach (Vector3 p in pts) Assert.GreaterOrEqual(w.Terrain.SampleHeight(p), PlanetTerrain.DeepWater - 0.25f, "path continues into deep water");
            Assert.Less(PathNetwork.Length(pts, R), PathNetwork.Length(raw, R));
        }

        [Test]
        public void StrokeEndsSnapToPathsAndDoors()
        {
            Placed a = Build(cafe, site);
            // Near the cafe's door: the end lands exactly on the doorstep.
            Vector3 nearDoor = SphereMath.Offset(a.entranceDir, 0f, 0.6f, 0.5f, R);
            List<Vector3> pts = w.Paths.Process(new List<Vector3> { At(6f, 6f), nearDoor }, true, out _);
            MathTests.AssertVec(a.entranceDir, pts[pts.Count - 1], 1e-6f, "end should snap to the door");
            MathTests.AssertVec(At(6f, 6f), pts[0], 1e-6f, "the free end stays put");
            PathEdge first = w.Paths.Add(0, pts);

            // Near that path: the new stroke joins it at one of its points, so networks connect themselves.
            Vector3 mid = first.pts[first.pts.Count / 2];
            Vector3 nearPath = SphereMath.Offset(mid, 0f, 0.5f, 0.4f, R);
            List<Vector3> second = w.Paths.Process(new List<Vector3> { nearPath, At(-7f, 7f) }, true, out _);
            bool onPath = false;
            foreach (Vector3 p in first.pts) if ((p - second[0]).sqrMagnitude < 1e-12f) onPath = true;
            Assert.IsTrue(onPath, "start should snap onto the existing path");
            Assert.IsTrue(w.Paths.SnapPoint(nearPath, out bool snapped) == second[0] && snapped);

            // Without snapping, or far from anything, ends are left alone.
            List<Vector3> free = w.Paths.Process(new List<Vector3> { nearPath, At(-7f, 7f) }, false, out _);
            MathTests.AssertVec(nearPath, free[0], 1e-6f, "snapping off");
            w.Paths.SnapPoint(At(-9f, -9f), out snapped);
            Assert.IsFalse(snapped);
        }

        [Test]
        public void PathsChangeWalkingCostsAndRemovalRestoresThem()
        {
            Placed a = Build(cafe, At(0f, 4f));
            float[] cost = (float[])w.Nav.Cost.Clone();
            ushort[] covered = (ushort[])w.Vegetation.Covered.Clone();
            int version = w.Nav.Version, vegVersion = w.Vegetation.Version;
            int added = 0, removed = 0, dirty = 0;
            w.Paths.Added += e => added++; w.Paths.Removed += e => removed++; w.Paths.Dirty += e => dirty++;

            var raw = new List<Vector3>();
            for (int i = -8; i <= 8; i++) raw.Add(At(i, 0f));
            List<Vector3> pts = w.Paths.Process(raw, false, out _);
            var cmd = new PathAddCommand { style = 1, pts = pts, cost = 100 };
            Assert.IsTrue(sim.Execute(cmd));
            PathEdge e1 = w.Paths.Get(cmd.id);
            Assert.AreEqual(1, added);
            Assert.AreEqual(PathNetwork.Length(raw, R), e1.length, 0.05f); Assert.AreEqual(e1.length, w.Paths.TotalLength, 1e-4f);
            Assert.AreEqual(2f * Mathf.Atan2(8f, R) * R, e1.length, 0.05f, "sixteen units across the tangent plane, a touch less along the ground");
            Assert.AreEqual(1.4f, e1.width, 1e-5f, "width comes from the style");
            Assert.Greater(w.Nav.Version, version, "flow fields must be told the costs changed");
            Assert.Greater(w.Vegetation.Version, vegVersion);

            // Every point of the path has a cheap vertex under it, and nothing far from the path changed.
            int cheap = 0;
            GeoGrid g = w.Terrain.Grid;
            foreach (Vector3 p in pts)
            {
                int v = g.Nearest(p);
                Assert.IsTrue(w.Nav.OnPath(v), "vertex under the path is not marked as path");
                Assert.AreEqual(NavGraph.PathCost, w.Nav.Cost[v], "path vertices are the cheapest to walk");
            }
            for (int v = 0; v < cost.Length; v++)
            {
                if (w.Nav.Cost[v] == cost[v]) continue;
                cheap++;
                Assert.Less(Mathf.Abs(SphereMath.ToLocal(site, 0f, g.Verts[v], R).y), 0.7f + g.EdgeAngle * R, "a vertex far from the path changed cost");
            }
            Assert.Greater(cheap, 20);
            Assert.IsTrue(w.Paths.Nearest(At(3f, 0.5f), 1f, out Vector3 nearest, out PathEdge hit, out int index));
            Assert.AreSame(e1, hit); Assert.Less(SphereMath.Angle(nearest, pts[index]), 1e-6f);
            Assert.IsFalse(w.Paths.Nearest(At(3f, 5f), 1f, out _, out _, out _));

            // Landscaping near a path asks views to re-drape it.
            var stroke = new SculptDelta();
            Landscaping.Brush(w, At(2f, 1f), 2f, BrushMode.Raise, 0.2f, 0, stroke);
            Assert.GreaterOrEqual(dirty, 1);
            stroke.Apply(w.Terrain, true);
            w.Nav.SyncTerrain();

            // A crossing path, then remove the first: shared vertices stay path until both are gone.
            List<Vector3> cross = w.Paths.Process(new List<Vector3> { At(0f, -5f), At(0f, 2f) }, false, out _);
            PathEdge e2 = w.Paths.Add(0, cross);
            int centre = g.Nearest(site);
            Assert.Greater(w.Nav.PathCount[centre], 0);
            Assert.IsTrue(sim.Execute(new PathRemoveCommand(e1)));
            Assert.AreEqual(1, removed);
            Assert.IsTrue(w.Nav.OnPath(centre), "the crossing path still covers the junction");
            Assert.IsFalse(w.Nav.OnPath(g.Nearest(At(6f, 0f))));
            Assert.IsTrue(w.Paths.Remove(e2.id));
            Assert.IsFalse(w.Paths.Remove(e2.id), "removing twice is harmless");
            Assert.AreEqual(0f, w.Paths.TotalLength, 1e-3f);
            w.Nav.SyncTerrain();
            for (int v = 0; v < cost.Length; v++)
            {
                Assert.AreEqual(0, w.Nav.PathCount[v]);
                if (w.Nav.Cost[v] != cost[v] && !(float.IsPositiveInfinity(cost[v]) && float.IsPositiveInfinity(w.Nav.Cost[v]))) Assert.Fail("walking cost not restored at vertex " + v);
                if (w.Vegetation.Covered[v] != covered[v]) Assert.Fail("vegetation cover not restored at vertex " + v);
            }
            Assert.IsNotNull(a);
        }

        // ------------------------------------------------------------------ landscaping

        [Test]
        public void BrushesShapeTheLandWithinLimits()
        {
            GeoGrid g = w.Terrain.Grid;
            int centre = g.Nearest(site);
            float h0 = w.Terrain.Height[centre];
            var delta = new SculptDelta();
            Landscaping.Brush(w, g.Verts[centre], 3f, BrushMode.Raise, 0.5f, 0, delta);
            Assert.AreEqual(h0 + 0.5f, w.Terrain.Height[centre], 1e-4f, "full strength at the centre");
            var near = new List<int>();
            g.Within(g.Verts[centre], 6f / R, near);
            foreach (int v in near)
            {
                float d = SphereMath.Angle(g.Verts[v], g.Verts[centre]) * R;
                int i = delta.verts.IndexOf(v);
                if (d > 3f) Assert.Less(i, 0, "vertex outside the brush was touched");
                else if (i >= 0) Assert.LessOrEqual(delta.after[i] - delta.before[i], 0.5f + 1e-4f);
            }
            Assert.IsTrue(w.Terrain.AnyDirty, "edited chunks are flagged for re-meshing");

            Landscaping.Brush(w, g.Verts[centre], 3f, BrushMode.Lower, 0.2f, 0, delta);
            Assert.AreEqual(h0 + 0.3f, w.Terrain.Height[centre], 1e-4f);
            for (int i = 0; i < 80; i++) Landscaping.Brush(w, g.Verts[centre], 3f, BrushMode.Raise, 0.5f, 0, delta);
            Assert.AreEqual(Landscaping.MaxHeight, w.Terrain.Height[centre], 1e-4f, "height is capped");
            for (int i = 0; i < 80; i++) Landscaping.Brush(w, g.Verts[centre], 3f, BrushMode.Lower, 0.5f, 0, delta);
            Assert.AreEqual(Landscaping.MinHeight, w.Terrain.Height[centre], 1e-4f, "depth is capped");
            Assert.AreEqual(Biome.Deep, w.Terrain.Biomes[centre], "dug below the waterline it becomes sea");
            w.Nav.SyncTerrain();
            Assert.IsTrue(w.Nav.IsWater(centre));
            Assert.AreEqual(NavGraph.DeepSwimCost, w.Nav.Cost[centre]);

            for (int i = 0; i < 12; i++) Landscaping.Brush(w, g.Verts[centre], 3f, BrushMode.Flatten, 1f, 0, delta, 0.6f);
            Assert.AreEqual(0.6f, w.Terrain.Height[centre], 0.01f, "flatten converges on the target");
            float spread = 0f;
            foreach (int v in near) if (SphereMath.Angle(g.Verts[v], g.Verts[centre]) * R < 2.9f) spread = Mathf.Max(spread, Mathf.Abs(w.Terrain.Height[v] - 0.6f));
            Assert.Less(spread, 0.05f, "the whole brush area is level");

            Landscaping.Brush(w, g.Verts[centre], 3f, BrushMode.Paint, 1f, Biome.Exotic, delta);
            Assert.AreEqual(Biome.Exotic, w.Terrain.Biomes[centre]); Assert.AreEqual(Biome.Exotic + 1, w.Terrain.Paint[centre]);
            Landscaping.Brush(w, g.Verts[centre], 3f, BrushMode.Erase, 1f, 0, delta);
            Assert.AreEqual(0, w.Terrain.Paint[centre]);

            // One delta covers the whole stroke and undoes it in one go.
            delta.Apply(w.Terrain, true);
            Assert.AreEqual(h0, w.Terrain.Height[centre], "undo restores the exact original height");
            delta.Apply(w.Terrain, false);
            Assert.AreEqual(0.6f, w.Terrain.Height[centre], 0.01f);
            delta.Apply(w.Terrain, true);

            // Ground under a building is protected from brushes.
            Placed a = Build(cafe, site);
            float floor = w.Terrain.Height[centre];
            var second = new SculptDelta();
            Landscaping.Brush(w, site, 4f, BrushMode.Raise, 1f, 0, second);
            Assert.AreEqual(floor, w.Terrain.Height[centre], "the ground under a building stays put");
            Assert.IsFalse(second.IsEmpty, "but the ground around it moves");
            Assert.IsNotNull(a);
        }

        [Test]
        public void VegetationHidesUnderBuildingsAndReturns()
        {
            Vegetation veg = w.Vegetation;
            int plants = 0, target = -1;
            for (int v = 0; v < veg.Item.Length; v++)
            {
                if (!veg.Visible(v)) continue;
                plants++;
                if (target < 0 && w.Terrain.Height[v] > 0.3f) target = v;
                Assert.Less(SphereMath.Angle(veg.Dir[v], w.Terrain.Grid.Verts[v]), w.Terrain.Grid.EdgeAngle, "plants stay near their own vertex");
                Assert.IsTrue(veg.Scale[v] >= 0.75f && veg.Scale[v] <= 1.3f);
            }
            Assert.Greater(plants, 500);
            // Same seed, same forest.
            var again = new Vegetation(new PlanetTerrain(w.Terrain.Def), data);
            for (int v = 0; v < veg.Item.Length; v += 13) Assert.AreEqual(veg.Item[v], again.Item[v], "vegetation must be deterministic (it is not saved)");

            Vector3 at = w.Terrain.Grid.Verts[target];
            Assert.AreEqual(target, veg.Pick(veg.Dir[target], 0.5f, R));
            PlacementResult res = Solve(cafe, at);
            var cmd = new PlaceCommand { def = cafe, dir = res.dir, yaw = res.yaw, height = res.height, cost = cafe.cost };
            sim.Execute(cmd);
            Assert.IsFalse(veg.Visible(target), "no trees growing through the cafe");
            sim.History.Undo();
            Assert.IsTrue(veg.Visible(target), "the tree returns when the cafe goes");

            List<int> cleared = veg.Clear(at, 3f, R);
            CollectionAssert.Contains(cleared, target);
            Assert.IsFalse(veg.Visible(target));
            Assert.AreEqual(0, veg.Clear(at, 3f, R).Count, "clearing twice finds nothing new");
            CollectionAssert.AreEquivalent(cleared, veg.ClearedList());
            veg.SetCleared(cleared, false);
            Assert.IsTrue(veg.Visible(target));
            veg.SetCleared(new List<int> { -5, veg.Item.Length + 3 }, true); // out-of-range ids from an old save are ignored
        }
    }
}
