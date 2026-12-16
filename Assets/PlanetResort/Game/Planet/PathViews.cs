using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Ribbon meshes for every path, re-draped whenever the ground beneath them is landscaped.</summary>
    public sealed class PathViews : MonoBehaviour
    {
        ResortSim sim;
        PlanetView planet;
        readonly Dictionary<int, GameObject> views = new Dictionary<int, GameObject>();
        readonly HashSet<PathEdge> dirty = new HashSet<PathEdge>();
        readonly List<PathEdge> done = new List<PathEdge>();

        /// <summary>Per path: its renderer and a bounding cap on the sphere, for skipping paths over the horizon.</summary>
        struct Bound { public MeshRenderer renderer; public Vector3 centre; public float radius; }
        readonly List<Bound> bounds = new List<Bound>();
        readonly Dictionary<int, int> boundIndex = new Dictionary<int, int>();
        readonly MeshData scratch = new MeshData();
        GameObject preview; Mesh previewMesh;
        static readonly Color32 Boardwalk = new Color32(176, 128, 86, 255);

        public void Init(ResortSim sim, PlanetView planet)
        {
            this.sim = sim; this.planet = planet;
            foreach (PathEdge e in sim.World.Paths.Edges) Create(e);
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
            foreach (GameObject go in views.Values)
            {
                if (go == null) continue;
                MeshFilter f = go.GetComponent<MeshFilter>();
                if (f != null && f.sharedMesh != null) Destroy(f.sharedMesh);
            }
        }

        void MarkDirty(PathEdge e) => dirty.Add(e);

        void Build(PathEdge e, Mesh mesh, float alpha = 1f)
        {
            PathStyleDef style = sim.World.Paths.Style(e.style);
            Color32 col = Palette.Hex(style != null ? style.color : null, new Color32(235, 217, 168, 255));
            Color32 edge = Palette.Hex(style != null ? style.edge : null, Palette.Scale(col, 0.88f));
            TerrainMesher.BuildPath(sim.Terrain, e.pts, e.width, col, edge, Boardwalk, 0.035f + e.style * 0.004f, scratch);
            Gfx.ToMesh(scratch, mesh);
        }

        void Create(PathEdge e)
        {
            var mesh = new Mesh { name = "Path " + e.id, hideFlags = HideFlags.DontSave };
            Build(e, mesh);
            GameObject go = Gfx.NewObject("Path " + e.id, transform, mesh, Gfx.Path);
            views[e.id] = go;
            boundIndex[e.id] = bounds.Count;
            bounds.Add(new Bound { renderer = go.GetComponent<MeshRenderer>() });
            UpdateBound(e);
        }

        void UpdateBound(PathEdge e)
        {
            if (!boundIndex.TryGetValue(e.id, out int i) || e.pts == null || e.pts.Count == 0) return;
            Vector3 sum = Vector3.zero;
            foreach (Vector3 p in e.pts) sum += p;
            Vector3 c = sum.sqrMagnitude > 1e-12f ? sum.normalized : e.pts[0].normalized;
            float minDot = 1f;
            foreach (Vector3 p in e.pts) minDot = Mathf.Min(minDot, Vector3.Dot(c, p.normalized));
            Bound b = bounds[i];
            b.centre = c;
            b.radius = Mathf.Acos(Mathf.Clamp(minDot, -1f, 1f)) + e.width / Mathf.Max(1f, planet.Radius);
            bounds[i] = b;
        }

        void Remove(PathEdge e)
        {
            dirty.Remove(e);
            if (!views.TryGetValue(e.id, out GameObject go)) return;
            views.Remove(e.id);
            if (boundIndex.TryGetValue(e.id, out int i))
            {
                // Swap-remove, keeping the index map in step.
                int last = bounds.Count - 1;
                if (i != last)
                {
                    bounds[i] = bounds[last];
                    foreach (KeyValuePair<int, int> kv in boundIndex)
                        if (kv.Value == last) { boundIndex[kv.Key] = i; break; }
                }
                bounds.RemoveAt(last);
                boundIndex.Remove(e.id);
            }
            Destroy(go.GetComponent<MeshFilter>().sharedMesh);
            Destroy(go);
        }

        /// <summary>Shows the path being drawn right now (not yet part of the world).</summary>
        public void ShowPreview(List<Vector3> pts, int style)
        {
            if (pts == null || pts.Count == 0) { preview.SetActive(false); return; }
            PathStyleDef def = sim.World.Paths.Style(style);
            var temp = new PathEdge { pts = pts, style = style, width = def != null ? def.width : 0.8f };
            Build(temp, previewMesh);
            preview.SetActive(true);
        }

        public void HidePreview() => preview.SetActive(false);

        void LateUpdate()
        {
            Cull();
            if (dirty.Count == 0) return;
            // Re-drape a couple per frame; sculpting can touch many paths at once.
            int budget = 3;
            done.Clear();
            foreach (PathEdge e in dirty)
            {
                if (views.TryGetValue(e.id, out GameObject go)) { Build(e, go.GetComponent<MeshFilter>().sharedMesh); UpdateBound(e); }
                done.Add(e);
                if (--budget <= 0) break;
            }
            foreach (PathEdge e in done) dirty.Remove(e);
            done.Clear();
        }

        /// <summary>Paths over the horizon pass the frustum test but are hidden by the planet: skip drawing them.</summary>
        void Cull()
        {
            if (planet == null) return;
            float horizon = Mathf.Acos(Mathf.Clamp(planet.HorizonCos, -1f, 1f)) + 0.05f;
            Vector3 camDir = planet.CameraDir;
            for (int i = 0; i < bounds.Count; i++)
            {
                Bound b = bounds[i];
                if (b.renderer == null) continue;
                bool v = Vector3.Dot(b.centre, camDir) >= Mathf.Cos(Mathf.Min(Mathf.PI, horizon + b.radius));
                if (b.renderer.enabled != v) b.renderer.enabled = v;
            }
        }
    }
}
