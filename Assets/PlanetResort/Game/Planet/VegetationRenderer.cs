using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Draws all wild vegetation with GPU instancing: a few draw calls for thousands of trees. Instances
    /// are bucketed by terrain chunk so far-side chunks are skipped wholesale, and density thins smoothly
    /// with distance and with the quality setting.
    /// </summary>
    public sealed class VegetationRenderer : MonoBehaviour
    {
        /// <summary>0..1 share of vegetation drawn; lowered by the adaptive quality system.</summary>
        public float Density = 1f;

        ResortSim sim;
        PlanetView planet;
        ModelCache models;
        Vegetation veg;
        int builtVersion = -1, builtTerrainVersion = -1;

        struct Item { public Matrix4x4 matrix; public Vector3 dir, pos; public float rank, radius; }
        // [def][chunk] → items
        List<Item>[][] buckets;
        Mesh[] meshes;
        Vector3[] chunkCentres;
        readonly Matrix4x4[] batch = new Matrix4x4[1023];
        float rebuildDelay;

        // Change tracking, so an edit re-places only the trees in the chunks it touched instead of every tree on
        // the planet (that full rebuild ran every 0.15 s while sculpting). What each vertex looked like when its
        // chunk was last built: the item drawn there (-1 for none) and the ground height.
        int[] vertexChunk;
        int[][] chunkVerts;
        short[] builtItem;
        float[] builtHeight;
        readonly bool[] dirtyChunk = new bool[GeoGrid.ChunkCount];

        // Frustum culling: the horizon test alone still sent every tree on the near hemisphere to the GPU.
        const float ChunkRadius = 0.40f; // angular radius of a terrain chunk (PlanetView.ChunkAngularRadius)
        readonly Plane[] planes = new Plane[6];
        readonly Vector4[] frustum = new Vector4[6];

        public void Init(ResortSim sim, PlanetView planet, ModelCache models)
        {
            this.sim = sim; this.planet = planet; this.models = models;
            veg = sim.World.Vegetation;
            int defs = veg.Defs.Count;
            meshes = new Mesh[defs];
            buckets = new List<Item>[defs][];
            for (int d = 0; d < defs; d++)
            {
                ModelCache.Entry e = models.Get(veg.Defs[d], 0, 0, 1);
                var merged = e.mesh; // wild items are static-only by convention
                meshes[d] = merged;
                buckets[d] = new List<Item>[GeoGrid.ChunkCount];
                for (int c = 0; c < GeoGrid.ChunkCount; c++) buckets[d][c] = new List<Item>();
            }
            chunkCentres = new Vector3[GeoGrid.ChunkCount];
            for (int c = 0; c < GeoGrid.ChunkCount; c++) chunkCentres[c] = TerrainMesher.ChunkCentre(sim.Terrain.Grid, c);

            GeoGrid g = sim.Terrain.Grid;
            int n = g.VertexCount;
            vertexChunk = new int[n];
            var counts = new int[GeoGrid.ChunkCount];
            for (int v = 0; v < n; v++)
            {
                int tri = g.VertTris[v * GeoGrid.MaxNeighbours];
                vertexChunk[v] = tri >= 0 ? g.ChunkOfTriangle(tri) : -1;
                if (vertexChunk[v] >= 0) counts[vertexChunk[v]]++;
            }
            chunkVerts = new int[GeoGrid.ChunkCount][];
            for (int c = 0; c < GeoGrid.ChunkCount; c++) { chunkVerts[c] = new int[counts[c]]; counts[c] = 0; }
            for (int v = 0; v < n; v++) { int c = vertexChunk[v]; if (c >= 0) chunkVerts[c][counts[c]++] = v; }
            builtItem = new short[n];
            builtHeight = new float[n];
            for (int c = 0; c < GeoGrid.ChunkCount; c++) dirtyChunk[c] = true;
            RebuildDirty();
        }

        /// <summary>Marks the chunks whose trees changed since they were built (a cheap pass over flat arrays).</summary>
        void FindChanges()
        {
            GeoGrid g = sim.Terrain.Grid;
            float[] height = sim.Terrain.Height;
            int[] nb = g.Nb;
            for (int v = 0; v < builtItem.Length; v++)
            {
                short item = veg.Visible(v) ? veg.Item[v] : (short)-1;
                if (item != builtItem[v]) { MarkChunk(vertexChunk[v]); }
                if (height[v] != builtHeight[v])
                {
                    // A tree stands on a triangle around its vertex, so its neighbours' heights matter too.
                    MarkChunk(vertexChunk[v]);
                    int o = v * GeoGrid.MaxNeighbours;
                    for (int i = 0; i < GeoGrid.MaxNeighbours; i++) { int u = nb[o + i]; if (u < 0) break; MarkChunk(vertexChunk[u]); }
                }
            }
        }

        void MarkChunk(int c) { if (c >= 0) dirtyChunk[c] = true; }

        void RebuildDirty()
        {
            builtVersion = veg.Version; builtTerrainVersion = sim.Terrain.Version;
            float R = planet.Radius;
            float[] height = sim.Terrain.Height;
            for (int c = 0; c < GeoGrid.ChunkCount; c++)
            {
                if (!dirtyChunk[c]) continue;
                dirtyChunk[c] = false;
                for (int d = 0; d < buckets.Length; d++) buckets[d][c].Clear();
                int[] verts = chunkVerts[c];
                for (int k = 0; k < verts.Length; k++)
                {
                    int v = verts[k];
                    builtHeight[v] = height[v];
                    builtItem[v] = -1;
                    if (!veg.Visible(v)) continue;
                    int def = veg.Item[v];
                    builtItem[v] = (short)def;
                    Vector3 dir = veg.Dir[v];
                    float h = sim.Terrain.SampleHeight(dir, v);
                    if (h < 0.02f) continue;
                    float scale = veg.Scale[v];
                    Vector3 pos = dir * (R + h - 0.02f);
                    var m = Matrix4x4.TRS(pos, Gfx.SurfaceRotation(dir, veg.Yaw[v]), Vector3.one * scale);
                    buckets[def][c].Add(new Item { matrix = m, dir = dir, pos = pos + dir * (1.2f * scale), radius = 2.4f * scale, rank = Rng.Hash01(v, 17) });
                }
            }
        }

        void LateUpdate()
        {
            if (sim == null || meshes.Length == 0) return;
            if (veg.Version != builtVersion || sim.Terrain.Version != builtTerrainVersion)
            {
                // Debounce: sculpting and path drawing change things every frame.
                rebuildDelay += Time.unscaledDeltaTime;
                if (rebuildDelay > 0.15f) { rebuildDelay = 0f; FindChanges(); RebuildDirty(); }
            }
            Submit();
        }

        /// <summary>
        /// Queues this frame's instanced draws. Also called before off-screen captures, which may use another
        /// aspect ratio: those skip the frustum test (cull: false).
        /// </summary>
        public void Submit() => Submit(true);

        public void Submit(bool cull)
        {
            if (sim == null || meshes == null || meshes.Length == 0) return;

            float altitude = planet.CameraAltitude;
            // From orbit individual trees are sub-pixel: draw fewer of them.
            float keep = Mathf.Clamp01(Density) * Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(50f, 160f, altitude));
            float chunkLimit = Mathf.Cos(Mathf.Min(Mathf.PI, Mathf.Acos(planet.HorizonCos) + 0.5f));
            float itemLimit = planet.VisibleCos(0.05f);
            Vector3 camDir = planet.CameraDir;
            Material mat = Gfx.Lit;
            float R = planet.Radius;
            Camera cam = planet.Cam;
            cull &= cam != null;
            if (cull)
            {
                GeometryUtility.CalculateFrustumPlanes(cam, planes);
                for (int i = 0; i < 6; i++) frustum[i] = new Vector4(planes[i].normal.x, planes[i].normal.y, planes[i].normal.z, planes[i].distance);
            }
            float chunkSphere = ChunkRadius * R + 6f;

            for (int d = 0; d < buckets.Length; d++)
            {
                int n = 0;
                Mesh mesh = meshes[d];
                for (int c = 0; c < GeoGrid.ChunkCount; c++)
                {
                    if (Vector3.Dot(chunkCentres[c], camDir) < chunkLimit) continue;
                    List<Item> items = buckets[d][c];
                    if (items.Count == 0) continue;
                    // 0 = outside the view, 1 = straddling its edge (test each tree), 2 = wholly inside.
                    int view = cull ? Classify(chunkCentres[c] * (R + 1f), chunkSphere) : 2;
                    if (view == 0) continue;
                    for (int i = 0; i < items.Count; i++)
                    {
                        Item it = items[i];
                        if (it.rank > keep || Vector3.Dot(it.dir, camDir) < itemLimit) continue;
                        if (view == 1 && Classify(it.pos, it.radius) == 0) continue;
                        batch[n++] = it.matrix;
                        if (n == 1023) { Draw(mesh, mat, n); n = 0; }
                    }
                }
                if (n > 0) Draw(mesh, mat, n);
            }
        }

        int Classify(Vector3 p, float radius)
        {
            int inside = 2;
            for (int i = 0; i < 6; i++)
            {
                Vector4 f = frustum[i];
                float dist = f.x * p.x + f.y * p.y + f.z * p.z + f.w;
                if (dist < -radius) return 0;
                if (dist < radius) inside = 1;
            }
            return inside;
        }

        void Draw(Mesh mesh, Material mat, int count)
        {
            Graphics.DrawMeshInstanced(mesh, 0, mat, batch, count, null, UnityEngine.Rendering.ShadowCastingMode.Off, false, 0, null, UnityEngine.Rendering.LightProbeUsage.Off);
        }
    }
}
