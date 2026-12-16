using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Ribbon meshes for every path, re-draped whenever the ground beneath them is landscaped. Paths are merged
    /// into one mesh per terrain chunk (80 over the planet), so a resort with hundreds of path segments costs a
    /// handful of draw calls rather than one per segment; each segment's draped ribbon is kept so that a chunk
    /// can be re-merged without re-draping the paths that did not change.
    /// </summary>
    public sealed class PathViews : MonoBehaviour
    {
        /// <summary>One path segment: its draped ribbon and a bounding cap on the unit sphere.</summary>
        sealed class Segment
        {
            public PathEdge edge;
            public readonly MeshData mesh = new MeshData();
            public int chunk = -1;
            public Vector3 centre;
            public float radius;
        }

        /// <summary>The merged mesh of every segment whose centre lies in one terrain chunk.</summary>
        sealed class Chunk
        {
            public readonly List<Segment> segments = new List<Segment>();
            public GameObject go;
            public Mesh mesh;
            public MeshRenderer renderer;
            public Vector3 centre;
            public float radius;
            public bool dirty;
        }

        ResortSim sim;
        PlanetView planet;
        GeoGrid grid;
        readonly Dictionary<int, Segment> segments = new Dictionary<int, Segment>();
        readonly Chunk[] chunks = new Chunk[GeoGrid.ChunkCount];
        readonly List<int> dirtyChunks = new List<int>();
        readonly HashSet<PathEdge> dirty = new HashSet<PathEdge>();
        readonly List<PathEdge> done = new List<PathEdge>();
        readonly MeshData scratch = new MeshData(), merged = new MeshData();
        GameObject preview; Mesh previewMesh;
        static readonly Color32 Boardwalk = new Color32(176, 128, 86, 255);

        // Lower styles first: paths do not write depth, so where two meet the later one shows, and that should not
        // flip as the camera moves. Higher styles also sit higher (see Build), so this matches the depth test.
        static readonly System.Comparison<Segment> ByStyle = (a, b) => a.edge.style != b.edge.style ? a.edge.style.CompareTo(b.edge.style) : a.edge.id.CompareTo(b.edge.id);

        public void Init(ResortSim sim, PlanetView planet)
        {
            this.sim = sim; this.planet = planet; grid = sim.Terrain.Grid;
            foreach (PathEdge e in sim.World.Paths.Edges) Create(e);
            RebuildChunks();
            sim.World.Paths.Added += Create;
            sim.World.Paths.Removed += Remove;
            sim.World.Paths.Dirty += MarkDirty;
            previewMesh = new Mesh { name = "Path preview", hideFlags = HideFlags.DontSave };
            previewMesh.MarkDynamic();
            preview = Gfx.NewObject("Path preview", transform, previewMesh, Gfx.Path);
            preview.SetActive(false);
        }

        void OnDestroy()
        {
            if (sim == null) return;
            sim.World.Paths.Added -= Create; sim.World.Paths.Removed -= Remove; sim.World.Paths.Dirty -= MarkDirty;
            if (previewMesh != null) Destroy(previewMesh);
            foreach (Chunk c in chunks) if (c != null && c.mesh != null) Destroy(c.mesh);
        }

        void MarkDirty(PathEdge e) => dirty.Add(e);

        void Build(PathEdge e, MeshData into)
        {
            PathStyleDef style = sim.World.Paths.Style(e.style);
            Color32 col = Palette.Hex(style != null ? style.color : null, new Color32(235, 217, 168, 255));
            Color32 edge = Palette.Hex(style != null ? style.edge : null, Palette.Scale(col, 0.88f));
            TerrainMesher.BuildPath(sim.Terrain, e.pts, e.width, col, edge, Boardwalk, 0.035f + e.style * 0.004f, into);
        }

        void Create(PathEdge e)
        {
            if (segments.ContainsKey(e.id)) Remove(e);
            var s = new Segment { edge = e };
            segments[e.id] = s;
            Redrape(s);
        }

        /// <summary>Rebuilds one segment's ribbon and files it under the chunk its centre now lies in.</summary>
        void Redrape(Segment s)
        {
            PathEdge e = s.edge;
            Build(e, s.mesh);
            if (e.pts == null || e.pts.Count == 0) { s.centre = Vector3.up; s.radius = 0f; }
            else
            {
                Vector3 sum = Vector3.zero;
                foreach (Vector3 p in e.pts) sum += p;
                Vector3 c = sum.sqrMagnitude > 1e-12f ? sum.normalized : e.pts[0].normalized;
                float minDot = 1f;
                foreach (Vector3 p in e.pts) minDot = Mathf.Min(minDot, Vector3.Dot(c, p.normalized));
                s.centre = c;
                s.radius = Mathf.Acos(Mathf.Clamp(minDot, -1f, 1f)) + e.width / Mathf.Max(1f, planet.Radius);
            }
            int chunk = ChunkOf(s.centre);
            if (chunk != s.chunk)
            {
                if (s.chunk >= 0) { chunks[s.chunk].segments.Remove(s); MarkChunk(s.chunk); }
                s.chunk = chunk;
                Chunk ch = chunks[chunk] ?? (chunks[chunk] = NewChunk(chunk));
                ch.segments.Add(s);
            }
            MarkChunk(chunk);
        }

        int ChunkOf(Vector3 dir)
        {
            int v = grid.Nearest(dir);
            return Mathf.Clamp(grid.ChunkOfTriangle(grid.VertTris[v * GeoGrid.MaxNeighbours]), 0, GeoGrid.ChunkCount - 1);
        }

        Chunk NewChunk(int index)
        {
            var c = new Chunk { centre = TerrainMesher.ChunkCentre(grid, index).normalized };
            c.mesh = new Mesh { name = "Paths " + index, hideFlags = HideFlags.DontSave };
            c.go = Gfx.NewObject("Paths " + index, transform, c.mesh, Gfx.Path);
            c.renderer = c.go.GetComponent<MeshRenderer>();
            return c;
        }

        void MarkChunk(int index)
        {
            Chunk c = chunks[index];
            if (c == null || c.dirty) return;
            c.dirty = true;
            dirtyChunks.Add(index);
        }

        void Remove(PathEdge e)
        {
            dirty.Remove(e);
            if (!segments.TryGetValue(e.id, out Segment s)) return;
            segments.Remove(e.id);
            if (s.chunk >= 0) { chunks[s.chunk].segments.Remove(s); MarkChunk(s.chunk); }
        }

        /// <summary>
        /// Re-merges chunks whose segments changed (at most 'max', oldest first) and refits their bounding caps.
        /// A busy chunk holds thousands of vertices, so sculpting under many paths spreads the work over frames.
        /// </summary>
        void RebuildChunks(int max = int.MaxValue)
        {
            int n = Mathf.Min(max, dirtyChunks.Count);
            for (int i = 0; i < n; i++)
            {
                Chunk c = chunks[dirtyChunks[i]];
                c.dirty = false;
                if (c.segments.Count == 0) { c.mesh.Clear(); c.go.SetActive(false); continue; }
                c.segments.Sort(ByStyle);
                merged.Clear();
                float radius = 0f;
                foreach (Segment s in c.segments)
                {
                    merged.Append(s.mesh, Vector3.zero);
                    radius = Mathf.Max(radius, Mathf.Acos(Mathf.Clamp(Vector3.Dot(c.centre, s.centre), -1f, 1f)) + s.radius);
                }
                c.radius = radius;
                Gfx.ToMesh(merged, c.mesh);
                if (!c.go.activeSelf) c.go.SetActive(true);
            }
            dirtyChunks.RemoveRange(0, n);
        }

        /// <summary>Shows the path being drawn right now (not yet part of the world).</summary>
        public void ShowPreview(List<Vector3> pts, int style)
        {
            if (pts == null || pts.Count == 0) { preview.SetActive(false); return; }
            PathStyleDef def = sim.World.Paths.Style(style);
            var temp = new PathEdge { pts = pts, style = style, width = def != null ? def.width : 0.8f };
            Build(temp, scratch);
            Gfx.ToMesh(scratch, previewMesh);
            preview.SetActive(true);
        }

        public void HidePreview() => preview.SetActive(false);

        void LateUpdate()
        {
            if (sim == null) return;
            if (dirty.Count > 0)
            {
                // Re-drape a few per frame; sculpting can touch many paths at once.
                int budget = 3;
                done.Clear();
                foreach (PathEdge e in dirty)
                {
                    if (segments.TryGetValue(e.id, out Segment s)) Redrape(s);
                    done.Add(e);
                    if (--budget <= 0) break;
                }
                foreach (PathEdge e in done) dirty.Remove(e);
                done.Clear();
            }
            if (dirtyChunks.Count > 0) RebuildChunks(1);
            Cull();
        }

        /// <summary>Chunks over the horizon pass the frustum test but are hidden by the planet: skip drawing them.</summary>
        void Cull()
        {
            if (planet == null) return;
            float horizon = Mathf.Acos(Mathf.Clamp(planet.HorizonCos, -1f, 1f)) + 0.05f;
            Vector3 camDir = planet.CameraDir;
            for (int i = 0; i < chunks.Length; i++)
            {
                Chunk c = chunks[i];
                if (c == null || c.segments.Count == 0) continue;
                bool v = Vector3.Dot(c.centre, camDir) >= Mathf.Cos(Mathf.Min(Mathf.PI, horizon + c.radius));
                if (c.renderer.enabled != v) c.renderer.enabled = v;
            }
        }
    }
}
