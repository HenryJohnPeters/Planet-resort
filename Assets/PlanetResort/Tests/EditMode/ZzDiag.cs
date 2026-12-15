using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    [Category("Diag")]
    public class ZzDiag
    {
        [Test]
        public void Land()
        {
            foreach (PlanetDef def in TestData.Data.Planets)
            {
                var t = new PlanetTerrain(def);
                GeoGrid g = t.Grid;
                float per = 4f * Mathf.PI * t.Radius * t.Radius / g.VertexCount;
                foreach (float limit in new[] { 0.02f, PlanetTerrain.DeepWater })
                {
                    var comp = new int[g.VertexCount]; var sizes = new List<int> { 0 };
                    for (int v = 0; v < g.VertexCount; v++)
                    {
                        if (comp[v] != 0 || t.Height[v] < limit) continue;
                        int id = sizes.Count; sizes.Add(0);
                        var stack = new Stack<int>(); stack.Push(v); comp[v] = id;
                        while (stack.Count > 0)
                        {
                            int u = stack.Pop(); sizes[id]++;
                            for (int i = 0; i < 6; i++) { int nb = g.Nb[u * 6 + i]; if (nb < 0) break; if (comp[nb] == 0 && t.Height[nb] >= limit) { comp[nb] = id; stack.Push(nb); } }
                        }
                    }
                    int start = comp[g.Nearest(t.FindStartSite())];
                    var sorted = new List<int>(sizes); sorted.Sort(); sorted.Reverse();
                    int total = 0; foreach (int s in sizes) total += s;
                    Console.WriteLine($"{def.id} limit {limit}: {sizes.Count - 1} regions, total {total * per:F0} u2 ({100f * total / g.VertexCount:F0}%), largest {sorted[0] * per:F0} {sorted[1] * per:F0} {sorted[2] * per:F0}, start region {sizes[start] * per:F0} u2");
                }
                // how far inland can you get
                var dist = new int[g.VertexCount]; var q = new Queue<int>();
                for (int v = 0; v < g.VertexCount; v++) { if (t.Height[v] < PlanetTerrain.DeepWater) { dist[v] = 0; q.Enqueue(v); } else dist[v] = -1; }
                int far = 0;
                while (q.Count > 0) { int u = q.Dequeue(); for (int i = 0; i < 6; i++) { int nb = g.Nb[u * 6 + i]; if (nb < 0) break; if (dist[nb] < 0) { dist[nb] = dist[u] + 1; far = Mathf.Max(far, dist[nb]); q.Enqueue(nb); } } }
                Console.WriteLine($"  furthest from deep water: {far * g.EdgeAngle * t.Radius:F1} units; start site: {dist[g.Nearest(t.FindStartSite())] * g.EdgeAngle * t.Radius:F1}");
            }
        }
    }
}
