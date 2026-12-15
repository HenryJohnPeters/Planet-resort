using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>
    /// Per-vertex walking cost over the planet grid. Paths are cheap, grass costs more, shallow water is a
    /// slow swim and building footprints are solid. Flow fields are derived from this.
    /// </summary>
    public sealed class NavGraph
    {
        public const float Blocked = float.PositiveInfinity;
        public const float PathCost = 1f, BeachCost = 2f, GrassCost = 2.4f, SwimCost = 6f, DeepSwimCost = 14f;

        public readonly float[] Cost;
        public readonly ushort[] BlockCount;
        public readonly ushort[] PathCount;
        /// <summary>Changes whenever any cost changes; flow fields compare against it to know they are stale.</summary>
        public int Version = 1;

        readonly PlanetTerrain terrain;
        readonly GeoGrid grid;
        readonly List<int> scratch = new List<int>();
        int terrainVersion = -1;

        public NavGraph(PlanetTerrain t)
        {
            terrain = t; grid = t.Grid;
            int n = grid.VertexCount;
            Cost = new float[n]; BlockCount = new ushort[n]; PathCount = new ushort[n];
            RecomputeAll();
        }

        public bool Walkable(int v) => !float.IsPositiveInfinity(Cost[v]);
        public bool IsWater(int v) => terrain.Height[v] < -0.03f;
        public bool OnPath(int v) => PathCount[v] > 0;

        public void RecomputeAll()
        {
            for (int v = 0; v < Cost.Length; v++) Cost[v] = Compute(v);
            terrainVersion = terrain.Version;
            Version++;
        }

        /// <summary>Picks up landscaping edits. Cheap enough to call every frame.</summary>
        public void SyncTerrain()
        {
            if (terrainVersion != terrain.Version) RecomputeAll();
        }

        float Compute(int v)
        {
            if (BlockCount[v] > 0) return Blocked;
            float h = terrain.Height[v];
            if (PathCount[v] > 0) return PathCost;
            if (h < PlanetTerrain.DeepWater) return DeepSwimCost;
            if (h < -0.03f) return SwimCost;
            float slope = terrain.Slope(v);
            float c = terrain.Biomes[v] == Biome.Beach ? BeachCost : GrassCost;
            if (terrain.Biomes[v] == Biome.Snow) c += 0.8f;
            return c + Mathf.Max(0f, slope - 0.12f) * 9f;
        }

        void Touch(List<int> verts)
        {
            for (int i = 0; i < verts.Count; i++) Cost[verts[i]] = Compute(verts[i]);
            Version++;
        }

        public void ApplyFootprint(Placed p, int sign, float radius)
        {
            if (p.def.IsDeco || p.def.wild) return;
            grid.Within(p.dir, (p.def.BoundRadius + 0.05f) / radius, scratch);
            for (int i = scratch.Count - 1; i >= 0; i--)
            {
                int v = scratch[i];
                Vector2 l = SphereMath.ToLocal(p.dir, p.yaw, grid.Verts[v], radius);
                bool inside = p.def.IsCircle ? l.magnitude <= p.def.HalfW : Mathf.Abs(l.x) <= p.def.HalfW && Mathf.Abs(l.y) <= p.def.HalfD;
                if (!inside) { scratch.RemoveAt(i); continue; }
                if (sign > 0) BlockCount[v]++; else if (BlockCount[v] > 0) BlockCount[v]--;
            }
            Touch(scratch);
        }

        public void ApplyPath(IList<Vector3> pts, float width, int sign, float radius)
        {
            float reach = Mathf.Max(width * 0.5f, grid.EdgeAngle * radius * 0.6f) / radius;
            int hint = -1;
            var touched = new List<int>();
            for (int i = 0; i < pts.Count; i++)
            {
                hint = grid.Nearest(pts[i], hint);
                grid.Within(pts[i], reach, scratch, hint);
                for (int k = 0; k < scratch.Count; k++)
                {
                    int v = scratch[k];
                    if (sign > 0) PathCount[v]++; else if (PathCount[v] > 0) PathCount[v]--;
                    touched.Add(v);
                }
            }
            Touch(touched);
        }

        /// <summary>Finds the walkable vertex nearest a building's front door.</summary>
        public void AssignEntrance(Placed p, float radius)
        {
            p.entranceDir = SphereMath.Offset(p.dir, p.yaw, 0f, p.def.HalfD + 0.35f, radius);
            if (p.def.IsDeco || p.def.wild) { p.entranceNode = grid.Nearest(p.dir); return; }
            int start = grid.Nearest(p.entranceDir);
            p.entranceNode = NearestWalkable(start, 64);
        }

        /// <summary>Breadth-first search outward for a vertex guests can stand on.</summary>
        public int NearestWalkable(int start, int maxVisits = 256)
        {
            if (Walkable(start) && Cost[start] < DeepSwimCost) return start;
            var queue = new List<int> { start };
            var seen = new HashSet<int> { start };
            for (int head = 0; head < queue.Count && head < maxVisits; head++)
            {
                int o = queue[head] * GeoGrid.MaxNeighbours;
                for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
                {
                    int nb = grid.Nb[o + i];
                    if (nb < 0) break;
                    if (!seen.Add(nb)) continue;
                    if (Walkable(nb) && Cost[nb] < DeepSwimCost) return nb;
                    queue.Add(nb);
                }
            }
            return start;
        }
    }
}
