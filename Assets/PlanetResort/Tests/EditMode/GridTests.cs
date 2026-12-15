using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    public class GridTests
    {
        static int BruteNearest(GeoGrid g, Vector3 dir)
        {
            int best = 0; float bestDot = -2f;
            for (int i = 0; i < g.VertexCount; i++)
            {
                float d = Vector3.Dot(g.Verts[i], dir);
                if (d > bestDot) { bestDot = d; best = i; }
            }
            return best;
        }

        [Test]
        public void SubdivisionProducesTheExpectedCounts()
        {
            for (int level = 1; level <= 5; level++)
            {
                GeoGrid g = GeoGrid.Get(level);
                int f = 20 * (1 << (2 * level));
                Assert.AreEqual(f, g.TriangleCount, "triangles at level " + level);
                Assert.AreEqual(f / 2 + 2, g.VertexCount, "vertices at level " + level);
                Assert.AreSame(g, GeoGrid.Get(level), "grids are cached");
                foreach (Vector3 v in g.Verts) Assert.AreEqual(1f, v.magnitude, 1e-5f);
            }
        }

        [Test]
        public void NeighboursAreSymmetricWithTwelvePentagons()
        {
            foreach (int level in new[] { 2, 4, PlanetTerrain.GridLevel })
            {
                GeoGrid g = GeoGrid.Get(level);
                int pentagons = 0;
                for (int v = 0; v < g.VertexCount; v++)
                {
                    int count = 0;
                    for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
                    {
                        int nb = g.Nb[v * GeoGrid.MaxNeighbours + i];
                        if (nb < 0)
                        {
                            for (int k = i; k < GeoGrid.MaxNeighbours; k++) Assert.Less(g.Nb[v * GeoGrid.MaxNeighbours + k], 0, "padding must be contiguous");
                            break;
                        }
                        count++;
                        Assert.AreNotEqual(v, nb, "a vertex is not its own neighbour");
                        bool back = false;
                        for (int k = 0; k < GeoGrid.MaxNeighbours; k++) if (g.Nb[nb * GeoGrid.MaxNeighbours + k] == v) back = true;
                        Assert.IsTrue(back, "neighbour link " + v + "->" + nb + " is one-way");
                    }
                    Assert.IsTrue(count == 5 || count == 6, "vertex " + v + " has " + count + " neighbours");
                    if (count == 5) pentagons++;

                    int tris = 0;
                    for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
                    {
                        int tri = g.VertTris[v * GeoGrid.MaxNeighbours + i];
                        if (tri < 0) break;
                        tris++;
                        Assert.IsTrue(g.Tris[tri * 3] == v || g.Tris[tri * 3 + 1] == v || g.Tris[tri * 3 + 2] == v, "incident triangle does not contain its vertex");
                    }
                    Assert.AreEqual(count, tris, "a closed fan has as many triangles as neighbours");
                }
                Assert.AreEqual(12, pentagons, "level " + level);
            }
        }

        [Test]
        public void EdgesAreNearlyUniform()
        {
            GeoGrid g = GeoGrid.Get(PlanetTerrain.GridLevel);
            float min = float.MaxValue, max = 0f; double sum = 0; int n = 0;
            for (int v = 0; v < g.VertexCount; v++)
                for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
                {
                    int nb = g.Nb[v * GeoGrid.MaxNeighbours + i];
                    if (nb < 0) break;
                    float a = SphereMath.Angle(g.Verts[v], g.Verts[nb]);
                    min = Mathf.Min(min, a); max = Mathf.Max(max, a); sum += a; n++;
                }
            float mean = (float)(sum / n);
            Assert.Less(max / min, 1.45f, "edge lengths vary too much for even building density");
            Assert.AreEqual(mean, g.EdgeAngle, mean * 0.2f, "EdgeAngle should be representative");
        }

        [Test]
        public void NearestMatchesBruteForce()
        {
            var rng = new Rng(31);
            foreach (int level in new[] { 3, 5, PlanetTerrain.GridLevel })
            {
                GeoGrid g = GeoGrid.Get(level);
                int samples = level >= 6 ? 400 : 1500;
                for (int i = 0; i < samples; i++)
                {
                    Vector3 dir = MathTests.RandomDir(ref rng);
                    int brute = BruteNearest(g, dir);
                    float bestDot = Vector3.Dot(g.Verts[brute], dir);
                    int fast = g.Nearest(dir);
                    Assert.AreEqual(bestDot, Vector3.Dot(g.Verts[fast], dir), 1e-6f, "no hint, level " + level);
                    int hinted = g.Nearest(dir, rng.Range(0, g.VertexCount));
                    Assert.AreEqual(bestDot, Vector3.Dot(g.Verts[hinted], dir), 1e-6f, "random hint, level " + level);
                    Assert.AreEqual(bestDot, Vector3.Dot(g.Verts[g.Nearest(dir, brute)], dir), 1e-6f, "exact hint");
                    Assert.AreEqual(bestDot, Vector3.Dot(g.Verts[g.Nearest(dir, g.VertexCount + 5)], dir), 1e-6f, "out-of-range hint is ignored");
                }
                for (int v = 0; v < g.VertexCount; v += 37) Assert.AreEqual(v, g.Nearest(g.Verts[v]), "a vertex is nearest to itself");
            }
        }

        [Test]
        public void LocateReturnsBarycentricWeights()
        {
            GeoGrid g = GeoGrid.Get(PlanetTerrain.GridLevel);
            var rng = new Rng(32);
            for (int i = 0; i < 3000; i++)
            {
                Vector3 dir = MathTests.RandomDir(ref rng);
                int v = g.Nearest(dir);
                g.Locate(dir, v, out int a, out int b, out int c, out float wa, out float wb, out float wc);
                Assert.AreEqual(1f, wa + wb + wc, 1e-4f, "weights sum to one");
                Assert.IsTrue(wa >= 0f && wb >= 0f && wc >= 0f, "weights are non-negative");
                Assert.IsTrue(a == v || b == v || c == v, "the triangle touches the nearest vertex");
                Vector3 rebuilt = (g.Verts[a] * wa + g.Verts[b] * wb + g.Verts[c] * wc).normalized;
                Assert.Less(SphereMath.Angle(rebuilt, dir), g.EdgeAngle * 0.02f, "weights reconstruct the query point");
            }
            // Exactly on a vertex: that vertex takes all the weight.
            for (int v = 0; v < g.VertexCount; v += 997)
            {
                g.Locate(g.Verts[v], v, out int a, out int b, out int c, out float wa, out float wb, out float wc);
                float own = a == v ? wa : b == v ? wb : wc;
                Assert.AreEqual(1f, own, 1e-3f);
            }
        }

        [Test]
        public void WithinMatchesBruteForce()
        {
            GeoGrid g = GeoGrid.Get(4);
            var rng = new Rng(33);
            var found = new List<int>();
            for (int i = 0; i < 300; i++)
            {
                Vector3 dir = MathTests.RandomDir(ref rng);
                float angle = rng.Range(0f, 0.5f);
                g.Within(dir, angle, found);
                var set = new HashSet<int>(found);
                Assert.AreEqual(found.Count, set.Count, "no duplicates");
                int seed = g.Nearest(dir);
                float cos = Mathf.Cos(angle);
                for (int v = 0; v < g.VertexCount; v++)
                {
                    float d = Vector3.Dot(g.Verts[v], dir);
                    if (d >= cos + 1e-5f) Assert.IsTrue(set.Contains(v), "missed vertex " + v + " inside the radius");
                    else if (d < cos - 1e-3f && v != seed) Assert.IsFalse(set.Contains(v), "included vertex " + v + " outside the radius");
                }
                Assert.IsTrue(set.Contains(seed), "the nearest vertex is always returned");
            }
        }

        [Test]
        public void ChunksPartitionTheSphere()
        {
            GeoGrid g = GeoGrid.Get(PlanetTerrain.GridLevel);
            Assert.AreEqual(g.TriangleCount, g.TrisPerChunk * GeoGrid.ChunkCount, "every triangle belongs to exactly one chunk");
            Assert.AreEqual(0, g.ChunkOfTriangle(0));
            Assert.AreEqual(GeoGrid.ChunkCount - 1, g.ChunkOfTriangle(g.TriangleCount - 1));

            double area = 0;
            var centres = new Vector3[GeoGrid.ChunkCount];
            for (int chunk = 0; chunk < GeoGrid.ChunkCount; chunk++)
            {
                Vector3 centre = TerrainMesher.ChunkCentre(g, chunk);
                centres[chunk] = centre;
                Assert.AreEqual(1f, centre.magnitude, 1e-4f);
                int first = chunk * g.TrisPerChunk;
                float maxAngle = 0f; double chunkArea = 0;
                for (int t = first; t < first + g.TrisPerChunk; t++)
                {
                    Assert.AreEqual(chunk, g.ChunkOfTriangle(t));
                    Vector3 a = g.Verts[g.Tris[t * 3]], b = g.Verts[g.Tris[t * 3 + 1]], c = g.Verts[g.Tris[t * 3 + 2]];
                    maxAngle = Mathf.Max(maxAngle, Mathf.Max(SphereMath.Angle(centre, a), Mathf.Max(SphereMath.Angle(centre, b), SphereMath.Angle(centre, c))));
                    chunkArea += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                }
                // A chunk is one level-1 face: a compact patch, which is what horizon culling relies on.
                Assert.Less(maxAngle, 0.5f, "chunk " + chunk + " is not compact");
                Assert.AreEqual(4.0 * System.Math.PI / GeoGrid.ChunkCount, chunkArea, 0.03, "chunk " + chunk + " area");
                area += chunkArea;
            }
            Assert.AreEqual(4.0 * System.Math.PI, area, 0.05, "chunks cover the whole sphere");
            for (int i = 0; i < centres.Length; i++)
                for (int k = i + 1; k < centres.Length; k++)
                    Assert.Greater(SphereMath.Angle(centres[i], centres[k]), 0.2f, "chunks " + i + " and " + k + " share a centre");
        }

        [Test]
        public void TrianglesFaceOutwardAtEveryLevel()
        {
            foreach (int level in new[] { 1, 3, 5 })
            {
                GeoGrid g = GeoGrid.Get(level);
                for (int t = 0; t < g.Tris.Length; t += 3)
                {
                    Vector3 a = g.Verts[g.Tris[t]], b = g.Verts[g.Tris[t + 1]], c = g.Verts[g.Tris[t + 2]];
                    Assert.Greater(Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c), 0f);
                }
            }
        }
    }
}
