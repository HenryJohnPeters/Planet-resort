using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    public class MeshTests
    {
        // Triangle budgets per model (base mesh plus animated parts). Hundreds of buildings share one instanced
        // material on mobile, so a single runaway model costs more than it looks.
        public const int BuildingTriangleBudget = 3200, DecorationTriangleBudget = 900, WildTriangleBudget = 320, ShipTriangleBudget = 3200;

        static bool Finite(Vector3 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));

        /// <summary>Structural checks shared by every generated mesh. Returns the number of inside-out triangles.</summary>
        static int CheckMesh(MeshData m, string name, out int solid)
        {
            Assert.AreEqual(m.V.Count, m.N.Count, name + ": normals");
            Assert.AreEqual(m.V.Count, m.C.Count, name + ": colours");
            Assert.AreEqual(m.V.Count, m.UV.Count, name + ": uvs");
            Assert.AreEqual(0, m.T.Count % 3, name + ": index count");
            Assert.Less(m.V.Count, 65536, name + ": must fit a 16-bit index buffer");
            for (int i = 0; i < m.V.Count; i++)
            {
                Assert.IsTrue(Finite(m.V[i]), name + ": vertex " + i + " is not finite");
                Assert.IsTrue(Finite(m.N[i]), name + ": normal " + i + " is not finite");
                Assert.IsTrue(m.UV[i].x >= 0f && m.UV[i].x <= 1f, name + ": sway weight out of range");
            }
            int flipped = 0; solid = 0;
            for (int t = 0; t < m.T.Count; t += 3)
            {
                int a = m.T[t], b = m.T[t + 1], c = m.T[t + 2];
                Assert.IsTrue(a >= 0 && a < m.V.Count && b >= 0 && b < m.V.Count && c >= 0 && c < m.V.Count, name + ": index out of range");
                Vector3 face = Vector3.Cross(m.V[b] - m.V[a], m.V[c] - m.V[a]);
                if (face.magnitude < 1e-7f) continue; // degenerate sliver (pole of a sphere, tip of a cone)
                solid++;
                Vector3 avg = m.N[a] + m.N[b] + m.N[c];
                Assert.Greater(avg.magnitude, 0.5f, name + ": triangle " + t / 3 + " has no usable vertex normals");
                // Divide by hand: Vector3.normalized returns zero below 1e-5, which would count small triangles as flipped.
                if (Vector3.Dot(face, avg) / (face.magnitude * avg.magnitude) <= 0.05f) flipped++;
            }
            return flipped;
        }

        static IEnumerable<PartDef> Parts(PartDef[] parts) { if (parts != null) foreach (PartDef p in parts) if (p != null) yield return p; }

        // ------------------------------------------------------------------ primitives

        static readonly string[] Shapes = { "box", "cyl", "cone", "sphere", "dome", "torus", "roof", "disc", "pyramid" };

        [Test]
        public void EveryPrimitiveIsClosedOutwardAndInsideItsUnitBox()
        {
            foreach (string shape in Shapes)
                foreach (float taper in new[] { 0f, 0.4f, 1f })
                    foreach (int sides in new[] { 0, 3, 5, 8, 16, 40 })
                    {
                        var m = new MeshData();
                        var x = new MeshKit.Xf { pos = Vector3.zero, scale = Vector3.one, rot = Mat3.Identity, color = new Color32(1, 2, 3, 4), uv = Vector2.zero };
                        MeshKit.Add(m, shape, x, taper, sides);
                        string name = shape + " taper " + taper + " sides " + sides;
                        Assert.Greater(m.TriangleCount, 3, name);
                        Assert.AreEqual(0, CheckMesh(m, name, out int solid), name + ": inside-out triangles");
                        Assert.Greater(solid, 3, name);
                        m.Bounds(out Vector3 min, out Vector3 max);
                        Assert.GreaterOrEqual(min.x, -0.5001f, name); Assert.LessOrEqual(max.x, 0.5001f, name);
                        Assert.GreaterOrEqual(min.z, -0.5001f, name); Assert.LessOrEqual(max.z, 0.5001f, name);
                        Assert.GreaterOrEqual(min.y, -0.0001f, name); Assert.LessOrEqual(max.y, 1.0001f, name);
                        Assert.Less(min.y, shape == "torus" ? 0.1f : 0.001f, name + " should sit on its base");

                        // Outward-facing: every solid triangle looks away from the middle of the shape.
                        Vector3 centre = (min + max) * 0.5f;
                        int inward = 0;
                        for (int t = 0; t < m.T.Count; t += 3)
                        {
                            Vector3 a = m.V[m.T[t]], b = m.V[m.T[t + 1]], c = m.V[m.T[t + 2]];
                            Vector3 face = Vector3.Cross(b - a, c - a);
                            if (face.magnitude < 1e-7f) continue;
                            // A torus is not star-shaped, so judge it against the centre of its tube instead.
                            Vector3 mid = (a + b + c) / 3f, from = centre;
                            if (shape == "torus") { var ring = new Vector3(mid.x, 0f, mid.z); from = ring.normalized * 0.3f + new Vector3(0f, centre.y, 0f); }
                            if (Vector3.Dot(face, mid - from) < -1e-6f) inward++;
                        }
                        Assert.AreEqual(0, inward, name + ": triangles facing inward");
                    }
        }

        [Test]
        public void PrimitivesSurviveRotationAndNonUniformScale()
        {
            var rng = new Rng(41);
            foreach (string shape in Shapes)
                for (int i = 0; i < 12; i++)
                {
                    var x = new MeshKit.Xf
                    {
                        pos = new Vector3(rng.Range(-3f, 3f), rng.Range(0f, 3f), rng.Range(-3f, 3f)),
                        scale = new Vector3(rng.Range(0.1f, 4f), rng.Range(0.1f, 4f), rng.Range(0.1f, 4f)),
                        rot = Mat3.Euler(rng.Range(-180f, 180f), rng.Range(-180f, 180f), rng.Range(-180f, 180f)),
                        color = new Color32(9, 9, 9, 9), uv = new Vector2(0.5f, 0f)
                    };
                    float taper = rng.Range(0f, 1f);
                    var m = new MeshData();
                    MeshKit.Add(m, shape, x, taper, 0);
                    string name = shape + " #" + i;
                    CheckMesh(m, name, out _);
                    for (int v = 0; v < m.N.Count; v++) Assert.AreEqual(1f, m.N[v].magnitude, 0.02f, name + ": normal not unit length");
                    if (shape == "torus") continue; // its tube thickness depends on the scale, so there is no fixed reference shape

                    // Against the same primitive built untransformed: positions follow the transform, normals follow
                    // its inverse transpose (so squashed parts are still lit correctly), and the indices are untouched.
                    var reference = new MeshData();
                    MeshKit.Add(reference, shape, new MeshKit.Xf { scale = Vector3.one, rot = Mat3.Identity }, taper, 0);
                    Assert.AreEqual(reference.VertexCount, m.VertexCount, name);
                    CollectionAssert.AreEqual(reference.T, m.T, name + ": triangle order changed");
                    for (int v = 0; v < m.V.Count; v++)
                    {
                        MathTests.AssertVec(x.pos + x.rot.Mul(Vector3.Scale(reference.V[v], x.scale)), m.V[v], 1e-4f, name + " vertex");
                        Vector3 n = reference.N[v];
                        Vector3 expected = x.rot.Mul(new Vector3(n.x / x.scale.x, n.y / x.scale.y, n.z / x.scale.z)).normalized;
                        Assert.Greater(Vector3.Dot(expected, m.N[v]), 0.999f, name + ": normal " + v + " is not the transformed surface normal");
                    }
                }
        }

        [Test]
        public void AppendOffsetsVerticesAndIndices()
        {
            var a = new MeshData(); var b = new MeshData();
            var x = new MeshKit.Xf { scale = Vector3.one, rot = Mat3.Identity, color = new Color32(0, 0, 0, 0) };
            MeshKit.Box(a, x, 0f); MeshKit.Box(b, x, 1f);
            int va = a.VertexCount, ta = a.TriangleCount;
            a.Append(b, new Vector3(5f, 0f, 0f));
            Assert.AreEqual(va + b.VertexCount, a.VertexCount);
            Assert.AreEqual(ta + b.TriangleCount, a.TriangleCount);
            for (int i = ta * 3; i < a.T.Count; i++) Assert.GreaterOrEqual(a.T[i], va);
            a.Bounds(out _, out Vector3 max);
            Assert.AreEqual(5.5f, max.x, 1e-4f);
            a.Clear();
            Assert.AreEqual(0, a.VertexCount); Assert.AreEqual(0, a.TriangleCount);
        }

        // ------------------------------------------------------------------ every model in the real content

        static void CheckModel(ModelData model, string name, int budget, ref int worst, ref string worstName)
        {
            int tris = model.mesh.TriangleCount, flipped = CheckMesh(model.mesh, name, out int solid);
            foreach (AnimPart a in model.anims)
            {
                Assert.IsNotNull(a.mesh, name);
                flipped += CheckMesh(a.mesh, name + " (animated part)", out int s);
                solid += s; tris += a.mesh.TriangleCount;
                Assert.IsTrue(Finite(a.pivot) && Finite(a.axis), name + ": animation pivot/axis");
                Assert.Greater(a.mesh.TriangleCount, 0, name + ": empty animated part");
            }
            Assert.Greater(solid, 0, name + ": model has no geometry");
            // "Essentially all": a couple of slivers on a squashed part are tolerable, an inside-out part is not.
            Assert.LessOrEqual(flipped, Mathf.Max(2, solid / 200), name + ": " + flipped + " of " + solid + " triangles are inside out");
            Assert.LessOrEqual(tris, budget, name + ": " + tris + " triangles is over the budget of " + budget);
            Assert.IsTrue(model.height > 0f && model.height < 40f, name + ": height " + model.height);
            if (tris > worst) { worst = tris; worstName = name; }
        }

        [Test]
        public void EveryBuildingModelIsWellFormed()
        {
            GameData data = TestData.Fresh();
            var variants = new List<VariantDef> { null }; variants.AddRange(data.Variants);
            var themes = new List<ThemeDef> { null }; themes.AddRange(data.Themes);
            int worst = 0, models = 0; string worstName = "";
            foreach (BuildingDef def in data.Buildings)
            {
                int budget = def.wild ? WildTriangleBudget : def.IsDeco ? DecorationTriangleBudget : BuildingTriangleBudget;
                for (int level = 1; level <= Placed.MaxLevel; level++)
                {
                    // Every theme at every level with one colour scheme, plus every colour scheme once.
                    for (int t = 0; t < themes.Count; t++)
                    {
                        ModelData model = ModelBuilder.Build(def, variants[Mathf.Min(1, variants.Count - 1)], themes[t], level);
                        CheckModel(model, def.id + " L" + level + " theme " + (themes[t] != null ? themes[t].id : "none"), budget, ref worst, ref worstName);
                        models++;

                        model.mesh.Bounds(out Vector3 min, out Vector3 max);
                        foreach (AnimPart a in model.anims)
                        {
                            a.mesh.Bounds(out Vector3 amin, out Vector3 amax);
                            min = Vector3.Min(min, amin + a.pivot); max = Vector3.Max(max, amax + a.pivot);
                        }
                        // Stays roughly over its own plot (so neighbours do not clip) and never sinks out of sight.
                        float reach = Mathf.Max(Mathf.Max(Mathf.Abs(min.x), Mathf.Abs(max.x)), Mathf.Max(Mathf.Abs(min.z), Mathf.Abs(max.z)));
                        Assert.LessOrEqual(reach, def.BoundRadius * 1.6f + 1.2f, def.id + ": model spills " + reach.ToString("F2") + " units from its centre (footprint radius " + def.BoundRadius.ToString("F2") + ")");
                        Assert.GreaterOrEqual(min.y, -1.2f, def.id + ": geometry far below ground");
                        Assert.AreEqual(model.height, def.modelHeight, 1e-4f, def.id + ": modelHeight cache");
                    }
                    if (level == 1)
                        for (int v = 0; v < variants.Count; v++)
                        {
                            ModelData model = ModelBuilder.Build(def, variants[v], null, level);
                            CheckModel(model, def.id + " variant " + (variants[v] != null ? variants[v].id : "none"), budget, ref worst, ref worstName);
                            models++;
                        }
                }

                // Upgrades only ever add detail.
                int t1 = Total(ModelBuilder.Build(def, null, null, 1)), t3 = Total(ModelBuilder.Build(def, null, null, 3));
                Assert.GreaterOrEqual(t3, t1, def.id + ": upgraded model lost geometry");

                if (!def.IsDeco && !def.wild)
                {
                    // The foundation skirt must reach below ground on every side so nothing floats on a slope.
                    ModelBuilder.Build(def, null, null, 1).mesh.Bounds(out Vector3 min, out Vector3 max);
                    Assert.Less(min.y, def.water ? -0.3f : -0.5f, def.id + ": no foundation below ground level");
                    Assert.GreaterOrEqual(max.x - min.x, def.w - 0.01f, def.id + ": foundation narrower than the footprint");
                }
            }
            Console.WriteLine(models + " building models checked; heaviest is " + worstName + " at " + worst + " triangles");
        }

        static int Total(ModelData m) { int n = m.mesh.TriangleCount; foreach (AnimPart a in m.anims) n += a.mesh.TriangleCount; return n; }

        [Test]
        public void EveryShipModelIsWellFormed()
        {
            GameData data = TestData.Fresh();
            Assert.Greater(data.Ships.Length, 0, "no ships");
            int worst = 0; string worstName = "";
            foreach (ShipDef ship in data.Ships)
            {
                // Mirrors how the game turns a ship into a mesh.
                var fake = new BuildingDef { id = "ship_" + ship.id, cat = "deco", tint = false, parts = ship.parts ?? new PartDef[0], shape = "circle", w = 2f };
                ModelData model = ModelBuilder.Build(fake, null, null, 3);
                CheckModel(model, "ship " + ship.id, ShipTriangleBudget, ref worst, ref worstName);
                MeshData merged = model.mesh;
                foreach (AnimPart a in model.anims) merged.Append(a.mesh, a.pivot);
                Assert.LessOrEqual(CheckMesh(merged, "ship " + ship.id + " merged", out int solid), Mathf.Max(2, solid / 200));
            }
            Console.WriteLine(data.Ships.Length + " ships checked; heaviest is " + worstName + " at " + worst + " triangles");
        }

        [Test]
        public void ColourSlotsResolveThroughVariantsAndThemes()
        {
            var variant = new VariantDef { primary = "#102030", roof = "#405060" };
            var theme = new ThemeDef { wood = "#708090" };
            Color32 c = ModelBuilder.ResolveColor("primary", variant, theme);
            Assert.AreEqual(0x10, c.r); Assert.AreEqual(0x20, c.g); Assert.AreEqual(0x30, c.b);
            c = ModelBuilder.ResolveColor("wood", variant, theme);
            Assert.AreEqual(0x70, c.r);
            c = ModelBuilder.ResolveColor("#0A0B0C", variant, theme);
            Assert.AreEqual(0x0A, c.r); Assert.AreEqual(0x0C, c.b);
            // Slots the variant leaves blank fall back to the built-in palette, never to magenta.
            Color32 secondary = ModelBuilder.ResolveColor("secondary", variant, theme), fallback = ModelBuilder.ResolveColor("secondary", null, null);
            Assert.AreEqual(fallback.r, secondary.r); Assert.AreEqual(fallback.g, secondary.g);
            Color32 unknown = ModelBuilder.ResolveColor("no_such_slot", null, null);
            Assert.IsTrue(unknown.r == 255 && unknown.g == 0 && unknown.b == 255, "unknown slots are loud on purpose");
            Assert.IsTrue(ModelBuilder.IsKnownColor("primary")); Assert.IsTrue(ModelBuilder.IsKnownColor("#ABCDEF"));
            Assert.IsFalse(ModelBuilder.IsKnownColor("#ABC")); Assert.IsFalse(ModelBuilder.IsKnownColor("no_such_slot")); Assert.IsFalse(ModelBuilder.IsKnownColor(""));

            // Night glow is carried in vertex alpha; parts hidden behind an upgrade level are skipped.
            var def = new BuildingDef
            {
                id = "t", cat = "deco", parts = new[]
                {
                    new PartDef { s = "box", c = "glow", e = 0.5f },
                    new PartDef { s = "box", c = "primary", lvl = 3, p = new float[] { 0f, 2f, 0f } },
                    new PartDef { s = "cyl", c = "accent", anim = "spin", p = new float[] { 0f, 1f, 0f } }
                }
            };
            ModelData low = ModelBuilder.Build(def, null, null, 1), high = ModelBuilder.Build(def, null, null, 3);
            Assert.AreEqual(127, low.mesh.C[0].a, 1);
            Assert.Greater(high.mesh.TriangleCount, low.mesh.TriangleCount);
            Assert.AreEqual(1, low.anims.Count, "animated parts get their own mesh");
            Assert.AreEqual(AnimKind.Spin, low.anims[0].anim, "the data's anim name is parsed at build time");
            MathTests.AssertVec(new Vector3(0f, 1f, 0f), low.anims[0].pivot, 1e-5f, "pivot defaults to the part's base");
            Assert.AreEqual(3f, high.height, 1e-3f, "height includes upgrade parts");
        }

        // ------------------------------------------------------------------ planet geometry

        [Test]
        public void TerrainChunksAreSeamlessAndFaceOutward()
        {
            GameData data = TestData.Data;
            var terrain = new PlanetTerrain(data.Planets[0]);
            GeoGrid g = terrain.Grid;
            var m = new MeshData();
            int total = 0;
            var seen = new bool[g.VertexCount];
            for (int chunk = 0; chunk < GeoGrid.ChunkCount; chunk++)
            {
                TerrainMesher.BuildChunk(terrain, chunk, m);
                Assert.AreEqual(g.TrisPerChunk, m.TriangleCount, "chunk " + chunk);
                Assert.AreEqual(0, CheckMesh(m, "terrain chunk " + chunk, out int solid), "terrain chunk " + chunk + " has inside-out triangles");
                Assert.AreEqual(m.TriangleCount, solid, "terrain chunk " + chunk + " has degenerate triangles");
                total += m.TriangleCount;
                for (int t = 0; t < m.T.Count; t += 3)
                {
                    Vector3 a = m.V[m.T[t]], b = m.V[m.T[t + 1]], c = m.V[m.T[t + 2]];
                    Assert.Greater(Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c), 0f, "terrain triangle faces into the planet");
                }
                for (int v = 0; v < m.V.Count; v++)
                {
                    float r = m.V[v].magnitude;
                    Assert.IsTrue(r > terrain.Radius - 3.5f && r < terrain.Radius + 12f, "terrain vertex at implausible radius " + r);
                    Assert.Greater(Vector3.Dot(m.N[v], m.V[v].normalized), 0.05f, "terrain normal points inward");
                    Assert.AreEqual(255, m.C[v].a, "terrain colour alpha");
                    seen[g.Nearest(m.V[v].normalized)] = true;
                }
            }
            Assert.AreEqual(g.TriangleCount, total);
            for (int v = 0; v < seen.Length; v++) Assert.IsTrue(seen[v], "grid vertex " + v + " is in no chunk");

            // Vertices shared between chunks are identical on both sides, so no cracks can open.
            TerrainMesher.BuildChunk(terrain, 0, m);
            var first = new Dictionary<int, Vector3>();
            for (int v = 0; v < m.V.Count; v++) first[g.Nearest(m.V[v].normalized)] = m.V[v];
            int shared = 0;
            for (int chunk = 1; chunk < GeoGrid.ChunkCount; chunk++)
            {
                TerrainMesher.BuildChunk(terrain, chunk, m);
                for (int v = 0; v < m.V.Count; v++)
                    if (first.TryGetValue(g.Nearest(m.V[v].normalized), out Vector3 p)) { shared++; Assert.Less((p - m.V[v]).magnitude, 1e-5f, "crack between chunk 0 and chunk " + chunk); }
            }
            Assert.Greater(shared, 0, "chunk 0 should share border vertices with its neighbours");
        }

        [Test]
        public void OceanCoversTheSeaAtSeaLevel()
        {
            var terrain = new PlanetTerrain(TestData.Data.Planets[0]);
            var m = new MeshData();
            TerrainMesher.BuildOcean(terrain, m);
            Assert.Greater(m.TriangleCount, 100, "the planet should have a sea");
            Assert.AreEqual(0, CheckMesh(m, "ocean", out _));
            for (int v = 0; v < m.V.Count; v++)
            {
                Assert.AreEqual(terrain.Radius, m.V[v].magnitude, 1e-3f, "ocean vertex off sea level");
                Assert.Greater(Vector3.Dot(m.N[v], m.V[v]), 0f);
            }
            int dryTriangles = 0;
            for (int t = 0; t < m.T.Count; t += 3)
            {
                Vector3 a = m.V[m.T[t]], b = m.V[m.T[t + 1]], c = m.V[m.T[t + 2]];
                Assert.Greater(Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c), 0f, "ocean triangle faces down");
                if (terrain.SampleHeight(a.normalized) > 0.36f && terrain.SampleHeight(b.normalized) > 0.36f && terrain.SampleHeight(c.normalized) > 0.36f) dryTriangles++;
            }
            Assert.AreEqual(0, dryTriangles, "ocean triangles emitted under dry land");

            // Shallowness mask: opaque at the shoreline, clear over the deep.
            int deepest = 0;
            for (int v = 1; v < terrain.Height.Length; v++) if (terrain.Height[v] < terrain.Height[deepest]) deepest = v;
            Vector3 deepDir = terrain.Grid.Verts[deepest];
            int nearest = 0; float best = -2f;
            for (int v = 0; v < m.V.Count; v++) { float d = Vector3.Dot(m.V[v].normalized, deepDir); if (d > best) { best = d; nearest = v; } }
            Assert.Less(m.C[nearest].a, 40, "deep water should not get shore foam");
        }

        [Test]
        public void PathRibbonDrapesAndBridges()
        {
            using (var r = new TestResort())
            {
                PlanetTerrain t = r.World.Terrain;
                float R = t.Radius;
                var m = new MeshData();
                var colour = new Color32(200, 180, 120, 255);

                TerrainMesher.BuildPath(t, new List<Vector3>(), 0.8f, colour, colour, colour, 0.03f, m);
                Assert.AreEqual(0, m.VertexCount, "empty path");

                TerrainMesher.BuildPath(t, new List<Vector3> { r.Sim.StartSite }, 0.8f, colour, colour, colour, 0.03f, m);
                Assert.Greater(m.TriangleCount, 8, "a single point becomes a round plaza");
                Assert.AreEqual(0, CheckMesh(m, "path dot", out _));

                // A long curved stroke heading out to sea, so part of it becomes boardwalk.
                SphereMath.Basis(r.Sim.StartSite, out Vector3 e, out Vector3 n);
                foreach (float bearing in new[] { 0f, 1.1f, 2.3f, 3.6f, 5f })
                {
                    Vector3 h = e * Mathf.Cos(bearing) + n * Mathf.Sin(bearing);
                    var raw = new List<Vector3>();
                    for (int i = 0; i <= 24; i++)
                        raw.Add((r.Sim.StartSite * R + h * i * 0.9f + Vector3.Cross(r.Sim.StartSite, h) * Mathf.Sin(i * 0.5f) * 1.5f).normalized);
                    List<Vector3> pts = r.World.Paths.Process(raw, false, out _);
                    if (pts.Count < 2) continue;
                    // Overlays skip the cut along the terrain grid: three vertices per cross-section and two half-disc caps.
                    TerrainMesher.BuildPath(t, pts, 0.8f, colour, colour, colour, 0.03f, m, exact: false);
                    Assert.AreEqual(pts.Count * 3 + 2 * 10, m.VertexCount, "plain ribbon layout");
                    int plainFlipped = CheckMesh(m, "plain ribbon", out int plainSolid);
                    Assert.LessOrEqual(plainFlipped, plainSolid / 100, "plain ribbon has inside-out triangles");

                    TerrainMesher.BuildPath(t, pts, 0.8f, colour, colour, colour, 0.03f, m);
                    Assert.Greater(m.VertexCount, pts.Count * 3, "three vertices per cross-section plus end caps");
                    int flipped = CheckMesh(m, "path ribbon", out int solid);
                    Assert.LessOrEqual(flipped, solid / 100, "path ribbon has inside-out triangles");
                    int down = 0;
                    for (int k = 0; k < m.T.Count; k += 3)
                    {
                        Vector3 a = m.V[m.T[k]], b = m.V[m.T[k + 1]], c = m.V[m.T[k + 2]];
                        Vector3 face = Vector3.Cross(b - a, c - a);
                        if (face.magnitude < 1e-7f) continue;
                        if (Vector3.Dot(face, a + b + c) <= 0f) down++;
                    }
                    Assert.LessOrEqual(down, solid / 100, "path triangles face into the ground");
                    for (int v = 0; v < m.V.Count; v++)
                    {
                        // Never under water, never under the terrain it is draped on.
                        Assert.GreaterOrEqual(m.V[v].magnitude, R + 0.1f, "path vertex below the boardwalk height");
                        Assert.GreaterOrEqual(m.V[v].magnitude, R + t.SampleHeight(m.V[v].normalized) - 0.02f, "path vertex buried in the terrain");
                        Assert.AreEqual(0, m.C[v].a, "paths do not glow at night");
                    }
                }
            }
        }

        [Test]
        public void PathRibbonNeverDipsUnderTheTerrain()
        {
            // The rendered terrain is flat between grid vertices and folds along the grid edges. A ribbon draped only
            // at its own vertices cut beneath every ridge that fell between them, and the ground showed through the
            // path. Check inside every path triangle, not just at its corners, over the sharpest ground there is.
            var t = new PlanetTerrain(TestData.Data.Planets[0]);
            GeoGrid g = t.Grid;
            float R = t.Radius;
            var sites = new List<int>();
            var sharpness = new float[g.VertexCount];
            for (int v = 0; v < g.VertexCount; v++)
            {
                float sum = 0f; int count = 0;
                for (int i = 0; i < GeoGrid.MaxNeighbours && g.Nb[v * GeoGrid.MaxNeighbours + i] >= 0; i++) { sum += t.Height[g.Nb[v * GeoGrid.MaxNeighbours + i]]; count++; }
                sharpness[v] = t.Height[v] > 0.3f ? t.Height[v] - sum / count : float.MinValue;
            }
            for (int k = 0; k < 6; k++)
            {
                int best = 0;
                for (int v = 1; v < g.VertexCount; v++) if (sharpness[v] > sharpness[best] && !sites.Contains(v)) best = v;
                sites.Add(best);
            }
            // A landscaped mound on otherwise gentle ground.
            int mound = g.Nearest(t.FindStartSite());
            t.Height[mound] += 1.2f;
            sites.Add(mound);

            const float lift = 0.03f;
            var colour = new Color32(200, 180, 120, 255);
            var m = new MeshData();
            int tested = 0;
            foreach (int site in sites)
            {
                Vector3 centre = g.Verts[site];
                SphereMath.Basis(centre, out Vector3 e, out Vector3 n);
                for (int k = 0; k < 4; k++)
                {
                    // Straight paths over the crest, offset so that it falls between cross-sections.
                    float bearing = 0.2f + k * 0.83f;
                    Vector3 h = e * Mathf.Cos(bearing) + n * Mathf.Sin(bearing), across = Vector3.Cross(centre, h);
                    var pts = new List<Vector3>();
                    for (int i = -8; i <= 8; i++) pts.Add((centre * R + h * ((i + 0.37f) * PathNetwork.Spacing) + across * (0.13f * k)).normalized);
                    TerrainMesher.BuildPath(t, pts, 0.8f, colour, colour, colour, lift, m);
                    Assert.AreEqual(0, CheckMesh(m, "draped path", out _), "draped path has inside-out triangles");
                    // Cutting along the terrain grid multiplies the ribbon's vertices; keep it within a few times.
                    Assert.Less(m.VertexCount, pts.Count * 24, "draped path vertex budget");
                    for (int k3 = 0; k3 < m.T.Count; k3 += 3)
                    {
                        Vector3 a = m.V[m.T[k3]], b = m.V[m.T[k3 + 1]], c = m.V[m.T[k3 + 2]];
                        foreach (Vector3 q in new[] { (a + b + c) / 3f, (a + b) * 0.5f, (b + c) * 0.5f, (c + a) * 0.5f })
                        {
                            float gap = q.magnitude - RenderedGround(t, q.normalized);
                            Assert.GreaterOrEqual(gap, lift * 0.5f, "terrain shows through the path near vertex " + site);
                            tested++;
                        }
                    }
                }
            }
            Assert.Greater(tested, 1000);
        }

        /// <summary>Radius of the rendered terrain (flat triangles between grid vertices) along a direction.</summary>
        static float RenderedGround(PlanetTerrain t, Vector3 dir)
        {
            t.Grid.Locate(dir, t.Grid.Nearest(dir), out int a, out int b, out int c, out _, out _, out _);
            Vector3 pa = t.VertexPoint(a), pb = t.VertexPoint(b), pc = t.VertexPoint(c);
            Vector3 normal = Vector3.Cross(pb - pa, pc - pa);
            return Vector3.Dot(normal, pa) / Vector3.Dot(normal, dir);
        }
    }
}
