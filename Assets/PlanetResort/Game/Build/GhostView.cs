using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Everything the player sees while positioning something: the translucent model, a footprint outline
    /// that hugs the ground, an arrow marking the entrance, a rotate handle, alignment guides and the
    /// landscaping brush ring.
    /// </summary>
    public sealed class GhostView : MonoBehaviour
    {
        public static readonly Color Valid = new Color(0.36f, 0.95f, 0.62f, 0.72f);
        public static readonly Color Invalid = new Color(1f, 0.36f, 0.36f, 0.72f);
        /// <summary>Colour-blind friendly alternative pair (blue / orange), switched on from accessibility settings.</summary>
        public static readonly Color ValidAlt = new Color(0.3f, 0.66f, 1f, 0.72f);
        public static readonly Color InvalidAlt = new Color(1f, 0.62f, 0.1f, 0.72f);
        public bool ColourBlind;

        public Vector3 HandleWorld { get; private set; }
        public bool HandleVisible { get; private set; }

        PlanetView planet;
        ModelCache models;
        GameObject model, overlay, handle;
        MeshFilter modelFilter;
        readonly List<GameObject> partObjects = new List<GameObject>();
        Mesh overlayMesh, handleMesh;
        Material overlayMat, handleMat;
        readonly MeshData build = new MeshData(), scratch = new MeshData();
        readonly List<Vector3> pts = new List<Vector3>();
        static readonly Vector2[] poly = new Vector2[12];
        ModelCache.Entry shown;
        // The model glides to its pose instead of teleporting between snap points; the footprint outline stays
        // exact, so the player always sees precisely where it will land.
        Vector3 goalPos; Quaternion goalRot = Quaternion.identity; bool easing;

        public void Init(PlanetView planet, ModelCache models)
        {
            this.planet = planet; this.models = models;
            model = Gfx.NewObject("Ghost", transform, null, Gfx.GhostMat);
            modelFilter = model.GetComponent<MeshFilter>();
            overlayMesh = new Mesh { name = "Build overlay", hideFlags = HideFlags.DontSave };
            overlayMesh.MarkDynamic();
            overlayMat = Gfx.NewFx(null, false, false);
            overlayMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 40;
            overlay = Gfx.NewObject("Overlay", transform, overlayMesh, overlayMat);
            handleMat = Gfx.NewFx(Gfx.RingTex, false, false);
            handleMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 45;
            handleMesh = Gfx.Quad(1f);
            handle = Gfx.NewObject("Rotate handle", transform, handleMesh, handleMat);
            Hide();
        }

        void OnDestroy()
        {
            if (overlayMesh != null) Destroy(overlayMesh);
            if (handleMesh != null) Destroy(handleMesh);
            if (overlayMat != null) Destroy(overlayMat);
            if (handleMat != null) Destroy(handleMat);
        }

        void LateUpdate()
        {
            if (!easing || !model.activeSelf) return;
            Transform t = model.transform;
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 30f);
            t.SetPositionAndRotation(Vector3.Lerp(t.position, goalPos, k), Quaternion.Slerp(t.rotation, goalRot, k));
            if ((t.position - goalPos).sqrMagnitude < 1e-6f && Quaternion.Angle(t.rotation, goalRot) < 0.05f)
            {
                t.SetPositionAndRotation(goalPos, goalRot);
                easing = false;
            }
        }

        public void Hide()
        {
            model.SetActive(false); overlay.SetActive(false); handle.SetActive(false);
            HandleVisible = false; shown = null; easing = false;
        }

        Color Tint(bool valid) => ColourBlind ? (valid ? ValidAlt : InvalidAlt) : (valid ? Valid : Invalid);

        /// <summary>Shows the ghost for a placement preview.</summary>
        public void Show(BuildingDef def, int variant, int theme, int level, PlacementResult r, bool showHandle)
        {
            ModelCache.Entry e = models.Get(def, variant, theme, level);
            if (e != shown)
            {
                shown = e;
                modelFilter.sharedMesh = e.mesh;
                foreach (GameObject g in partObjects) Destroy(g);
                partObjects.Clear();
                for (int i = 0; i < e.anims.Length; i++)
                {
                    GameObject part = Gfx.NewObject("Part", model.transform, e.animMeshes[i], Gfx.GhostMat);
                    part.transform.localPosition = e.anims[i].pivot;
                    partObjects.Add(part);
                }
            }
            float R = planet.Radius;
            Color tint = Tint(r.valid);
            Gfx.GhostMat.SetColor(Gfx.ColorId, tint);
            Vector3 pos = r.dir * (R + r.height);
            Quaternion rot = Gfx.SurfaceRotation(r.dir, r.yaw);
            bool snap = !model.activeSelf || (App.Settings != null && App.Settings.ReduceMotion)
                || (model.transform.position - pos).sqrMagnitude > 36f;
            goalPos = pos; goalRot = rot; easing = !snap;
            if (snap) model.transform.SetPositionAndRotation(pos, rot);
            model.SetActive(true);

            // Ground overlay: footprint outline, entrance arrow, alignment guide.
            build.Clear();
            Color32 line = new Color(tint.r, tint.g, tint.b, 0.95f);
            int n = Placement.Corners(def, 0.06f, poly);
            pts.Clear();
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % n];
                int steps = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.35f));
                for (int s = 0; s < steps; s++)
                {
                    Vector2 p = Vector2.Lerp(a, b, s / (float)steps);
                    pts.Add(SphereMath.Offset(r.dir, r.yaw, p.x, p.y, R));
                }
            }
            pts.Add(pts[0]);
            AddLine(pts, 0.09f, line);

            if (!def.IsDeco)
            {
                // Entrance marker: a chevron in front of the door.
                float front = def.HalfD + 0.25f;
                pts.Clear();
                pts.Add(SphereMath.Offset(r.dir, r.yaw, -0.28f, front, R));
                pts.Add(SphereMath.Offset(r.dir, r.yaw, 0f, front + 0.32f, R));
                pts.Add(SphereMath.Offset(r.dir, r.yaw, 0.28f, front, R));
                AddLine(pts, 0.11f, new Color32(255, 255, 255, 240));
            }
            if (r.hasGuide)
            {
                pts.Clear();
                const int seg = 8;
                for (int i = 0; i <= seg; i++) pts.Add(SphereMath.Slerp(r.guideFrom, r.guideTo, i / (float)seg));
                AddLine(pts, 0.05f, new Color32(255, 255, 255, 170));
            }
            Gfx.ToMesh(build, overlayMesh);
            overlayMesh.bounds = new Bounds(r.dir * R, Vector3.one * 60f);
            overlay.SetActive(true);

            HandleVisible = showHandle && !def.IsDeco;
            handle.SetActive(HandleVisible);
            if (HandleVisible)
            {
                float size = Mathf.Clamp(planet.CameraAltitude * 0.075f, 0.7f, 6f);
                Vector3 hd = SphereMath.Offset(r.dir, r.yaw, 0f, def.HalfD + 0.6f + size * 0.6f, R);
                HandleWorld = hd * (R + Mathf.Max(0f, planet.Terrain.SampleHeight(hd)) + 0.25f);
                handle.transform.SetPositionAndRotation(HandleWorld, planet.Cam.transform.rotation);
                handle.transform.localScale = Vector3.one * size;
                handleMat.SetColor(Gfx.ColorId, new Color(1f, 1f, 1f, 0.95f));
            }
        }

        /// <summary>Ring showing the landscaping brush under the finger.</summary>
        public void ShowBrush(Vector3 dir, float radius, Color colour)
        {
            model.SetActive(false); handle.SetActive(false); HandleVisible = false;
            build.Clear();
            pts.Clear();
            const int seg = 40;
            SphereMath.Basis(dir, out Vector3 e, out Vector3 n);
            float R = planet.Radius;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                pts.Add((dir * R + (e * Mathf.Cos(a) + n * Mathf.Sin(a)) * radius).normalized);
            }
            AddLine(pts, 0.1f, colour);
            Gfx.ToMesh(build, overlayMesh);
            overlayMesh.bounds = new Bounds(dir * R, Vector3.one * 60f);
            overlay.SetActive(true);
        }

        void AddLine(List<Vector3> line, float width, Color32 colour)
        {
            // The overlay is drawn without a depth test, so the ground can never show through it: skip the exact drape.
            TerrainMesher.BuildPath(planet.Terrain, line, width, colour, colour, colour, 0.1f, scratch, exact: false);
            // BuildPath clears alpha (it is the emissive mask for lit meshes); overlays want real alpha.
            for (int i = 0; i < scratch.C.Count; i++) scratch.C[i] = colour;
            build.Append(scratch, Vector3.zero);
        }
    }
}
