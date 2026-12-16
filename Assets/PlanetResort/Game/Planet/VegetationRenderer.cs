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

        struct Item { public Matrix4x4 matrix; public Vector3 dir; public float rank; }
        // [def][chunk] → items
        List<Item>[][] buckets;
        Mesh[] meshes;
        Vector3[] chunkCentres;
        readonly Matrix4x4[] batch = new Matrix4x4[1023];
        float rebuildDelay;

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
            Rebuild();
        }

        void Rebuild()
        {
            builtVersion = veg.Version; builtTerrainVersion = sim.Terrain.Version;
            GeoGrid g = sim.Terrain.Grid;
            for (int d = 0; d < buckets.Length; d++)
                for (int c = 0; c < GeoGrid.ChunkCount; c++) buckets[d][c].Clear();
            float R = planet.Radius;
            for (int v = 0; v < g.VertexCount; v++)
            {
                if (!veg.Visible(v)) continue;
                int def = veg.Item[v];
                int tri = g.VertTris[v * GeoGrid.MaxNeighbours];
                if (tri < 0) continue;
                int chunk = g.ChunkOfTriangle(tri);
                Vector3 dir = veg.Dir[v];
                float h = sim.Terrain.SampleHeight(dir, v);
                if (h < 0.02f) continue;
                var m = Matrix4x4.TRS(dir * (R + h - 0.02f), Gfx.SurfaceRotation(dir, veg.Yaw[v]), Vector3.one * veg.Scale[v]);
                buckets[def][chunk].Add(new Item { matrix = m, dir = dir, rank = Rng.Hash01(v, 17) });
            }
        }

        void LateUpdate()
        {
            if (sim == null || meshes.Length == 0) return;
            if (veg.Version != builtVersion || sim.Terrain.Version != builtTerrainVersion)
            {
                // Debounce: sculpting and path drawing change things every frame.
                rebuildDelay += Time.unscaledDeltaTime;
                if (rebuildDelay > 0.15f) { rebuildDelay = 0f; Rebuild(); }
            }
            Submit();
        }

        /// <summary>Queues this frame's instanced draws. Also called before off-screen captures.</summary>
        public void Submit()
        {
            if (sim == null || meshes == null || meshes.Length == 0) return;

            float altitude = planet.CameraAltitude;
            // From orbit individual trees are sub-pixel: draw fewer of them.
            float keep = Mathf.Clamp01(Density) * Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(50f, 160f, altitude));
            float chunkLimit = Mathf.Cos(Mathf.Min(Mathf.PI, Mathf.Acos(planet.HorizonCos) + 0.5f));
            float itemLimit = planet.VisibleCos(0.05f);
            Vector3 camDir = planet.CameraDir;
            Material mat = Gfx.Lit;

            for (int d = 0; d < buckets.Length; d++)
            {
                int n = 0;
                Mesh mesh = meshes[d];
                for (int c = 0; c < GeoGrid.ChunkCount; c++)
                {
                    if (Vector3.Dot(chunkCentres[c], camDir) < chunkLimit) continue;
                    List<Item> items = buckets[d][c];
                    for (int i = 0; i < items.Count; i++)
                    {
                        Item it = items[i];
                        if (it.rank > keep || Vector3.Dot(it.dir, camDir) < itemLimit) continue;
                        batch[n++] = it.matrix;
                        if (n == 1023) { Draw(mesh, mat, n); n = 0; }
                    }
                }
                if (n > 0) Draw(mesh, mat, n);
            }
        }

        void Draw(Mesh mesh, Material mat, int count)
        {
            Graphics.DrawMeshInstanced(mesh, 0, mat, batch, count, null, UnityEngine.Rendering.ShadowCastingMode.Off, false, 0, null, UnityEngine.Rendering.LightProbeUsage.Off);
        }
    }
}
