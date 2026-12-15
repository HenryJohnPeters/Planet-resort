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
        public void StuckWalkers()
        {
            using (var r = new TestResort(8))
            {
                r.Build(150, 2, 40, true);
                r.RunDays(2.5f);
                TouristSim t = r.Tourists;
                var before = (Vector3[])t.Pos.Clone();
                var ids = (int[])t.Id.Clone();
                r.Run(20f);
                int stuck = 0, moving = 0, printed = 0;
                GeoGrid g = r.World.Terrain.Grid;
                for (int i = 0; i < t.HighWater; i++)
                {
                    if (t.State[i] != TState.Walk && t.State[i] != TState.Leave) continue;
                    if (t.Id[i] != ids[i]) continue;
                    float d = SphereMath.Angle(before[i], t.Pos[i]) * r.World.Radius;
                    if (d < 0.05f)
                    {
                        stuck++;
                        if (printed++ < 8)
                        {
                            Placed dest = r.World.Get(t.Dest[i]);
                            FlowField f = r.Sim.Flow.Get(dest.entranceNode);
                            int node = t.Node[i];
                            int near = g.Nearest(t.Pos[i]);
                            string s = $"guest {i} state {t.State[i]} node {node} nearest {near} nearBlocked {!r.World.Nav.Walkable(near)} nodeBlocked {!r.World.Nav.Walkable(node)} field {(f == null ? "null" : f.Reachable(node) ? "reach" : "unreach")} distToGoal {SphereMath.Angle(t.Pos[i], dest.entranceDir) * r.World.Radius:F2} distNode {SphereMath.Angle(t.Pos[i], g.Verts[node]) * r.World.Radius:F2}";
                            if (f != null && f.Reachable(node)) { byte slot = f.next[node]; s += " slot " + slot; if (slot < 6) { int n1 = g.Nb[node * 6 + slot]; byte s2 = f.next[n1]; s += " n1 " + n1 + " s2 " + s2; if (s2 < 6) { int tv = g.Nb[n1 * 6 + s2]; s += " tv " + tv + " dist tv " + (SphereMath.Angle(t.Pos[i], g.Verts[tv]) * r.World.Radius).ToString("F2"); } } }
                            Console.WriteLine(s);
                        }
                    }
                    else moving++;
                }
                Console.WriteLine($"stuck {stuck} moving {moving} fields {r.Sim.Flow.Count} pending {r.Sim.Flow.PendingCount} items {r.World.Items.Count}");
                Console.WriteLine(r.Describe());
            }
        }
    }
}
