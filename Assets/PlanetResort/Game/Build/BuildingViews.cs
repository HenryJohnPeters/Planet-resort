using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Meshes for every (building, colour scheme, theme, level) combination actually in use, built on demand.</summary>
    public sealed class ModelCache
    {
        public sealed class Entry
        {
            public Mesh mesh;
            public Mesh[] animMeshes;
            public AnimPart[] anims;
            public float height;
        }

        readonly GameData data;
        readonly Dictionary<long, Entry> entries = new Dictionary<long, Entry>();

        public ModelCache(GameData data) { this.data = data; }

        public Entry Get(BuildingDef def, int variant, int theme, int level)
        {
            if (!def.tint) { variant = 0; theme = 0; }
            long key = ((long)def.index << 32) | ((long)(variant & 0xFF) << 16) | ((long)(theme & 0xFF) << 8) | (uint)(level & 0xFF);
            if (entries.TryGetValue(key, out Entry e)) return e;
            VariantDef v = data.Variants.Length > 0 ? data.Variants[Mathf.Clamp(variant, 0, data.Variants.Length - 1)] : null;
            ThemeDef t = data.Themes.Length > 0 ? data.Themes[Mathf.Clamp(theme, 0, data.Themes.Length - 1)] : null;
            ModelData model = ModelBuilder.Build(def, v, t, level);
            e = new Entry { mesh = Gfx.ToMesh(model.mesh, null, def.id), height = model.height, anims = model.anims.ToArray() };
            e.animMeshes = new Mesh[e.anims.Length];
            for (int i = 0; i < e.anims.Length; i++) e.animMeshes[i] = Gfx.ToMesh(e.anims[i].mesh, null, def.id + " anim " + i);
            entries[key] = e;
            return e;
        }

        /// <summary>Forgets every model built with one colour scheme (its colours were edited).</summary>
        public void Invalidate(int variant)
        {
            var drop = new List<long>();
            foreach (KeyValuePair<long, Entry> kv in entries)
            {
                if (kv.Key < 0 || ((kv.Key >> 16) & 0xFF) != (variant & 0xFF)) continue;
                drop.Add(kv.Key);
            }
            foreach (long k in drop)
            {
                Entry e = entries[k];
                entries.Remove(k);
                // Views still show these meshes until they are rebuilt this frame; destroy at the end of it.
                if (e.mesh != null) Object.Destroy(e.mesh);
                foreach (Mesh m in e.animMeshes) if (m != null) Object.Destroy(m);
            }
        }

        public Mesh ShipMesh(ShipDef def, out float height)
        {
            long key = -1L - System.Array.IndexOf(data.Ships, def);
            if (!entries.TryGetValue(key, out Entry e))
            {
                var fake = new BuildingDef { id = "ship_" + def.id, cat = "deco", tint = false, parts = def.parts, shape = "circle", w = 2f };
                ModelData model = ModelBuilder.Build(fake, null, null, 3);
                var merged = model.mesh;
                foreach (AnimPart a in model.anims) merged.Append(a.mesh, a.pivot);
                e = new Entry { mesh = Gfx.ToMesh(merged, null, fake.id), height = model.height, anims = new AnimPart[0], animMeshes = new Mesh[0] };
                entries[key] = e;
            }
            height = e.height;
            return e.mesh;
        }

        public void Clear()
        {
            foreach (Entry e in entries.Values)
            {
                if (e.mesh != null) Object.Destroy(e.mesh);
                foreach (Mesh m in e.animMeshes) if (m != null) Object.Destroy(m);
            }
            entries.Clear();
        }
    }

    /// <summary>
    /// One GameObject per placed item, sharing meshes and a single instanced material. Handles the juicy
    /// bits: pop-in bounce when built, puff when removed, moving parts, selection pulse, and switching
    /// renderers off on the far side of the planet (which frustum culling alone cannot do).
    /// </summary>
    public sealed class BuildingViews : MonoBehaviour
    {
        sealed class View
        {
            public Placed placed;
            public GameObject root;
            public Transform model;
            public Transform[] parts;
            public AnimPart[] anims;
            public Vector3[] partBase;
            public float spawnT = 1f, phase;
            public bool visible = true;
            public int level, variant, theme;
        }

        public ModelCache Models { get; private set; }

        ResortSim sim;
        PlanetView planet;
        readonly Dictionary<int, View> views = new Dictionary<int, View>();
        readonly List<View> list = new List<View>();
        readonly List<View> dying = new List<View>();
        int cullCursor;
        int selectedUid, hiddenUid;
        float selectPulse;
        bool reduceMotion;

        public void Init(ResortSim sim, PlanetView planet, ModelCache models)
        {
            this.sim = sim; this.planet = planet; Models = models;
            foreach (Placed p in sim.World.Items) Create(p, false);
            sim.World.Added += OnAdded;
            sim.World.Removed += OnRemoved;
            sim.World.Changed += OnChanged;
        }

        void OnDestroy()
        {
            if (sim == null) return;
            sim.World.Added -= OnAdded; sim.World.Removed -= OnRemoved; sim.World.Changed -= OnChanged;
        }

        public void SetReduceMotion(bool on) { reduceMotion = on; }

        void OnAdded(Placed p) => Create(p, true);

        void Create(Placed p, bool animate)
        {
            var v = new View { placed = p, root = new GameObject(p.def.id) };
            v.root.transform.SetParent(transform, false);
            var modelGo = new GameObject("Model");
            v.model = modelGo.transform;
            v.model.SetParent(v.root.transform, false);
            v.phase = (p.uid * 0.618f) % 1f * 6.28f;
            Rebuild(v);
            Pose(v);
            if (animate && !reduceMotion) { v.spawnT = 0f; v.model.localScale = Vector3.one * 0.01f; }
            views[p.uid] = v; list.Add(v);
            if (p.uid == hiddenUid) v.root.SetActive(false);
        }

        void Rebuild(View v)
        {
            Placed p = v.placed;
            for (int i = v.model.childCount - 1; i >= 0; i--) Destroy(v.model.GetChild(i).gameObject);
            ModelCache.Entry e = Models.Get(p.def, p.variant, p.theme, p.level);
            Gfx.NewObject("Static", v.model, e.mesh, Gfx.Lit);
            v.anims = e.anims;
            v.parts = new Transform[e.anims.Length];
            v.partBase = new Vector3[e.anims.Length];
            for (int i = 0; i < e.anims.Length; i++)
            {
                GameObject part = Gfx.NewObject("Part " + i, v.model, e.animMeshes[i], Gfx.Lit);
                part.transform.localPosition = e.anims[i].pivot;
                v.parts[i] = part.transform; v.partBase[i] = e.anims[i].pivot;
            }
            v.level = p.level; v.variant = p.variant; v.theme = p.theme;
        }

        void Pose(View v)
        {
            Placed p = v.placed;
            v.root.transform.SetPositionAndRotation(p.dir * (planet.Radius + p.baseHeight), Gfx.SurfaceRotation(p.dir, p.yaw));
            v.root.transform.localScale = Vector3.one * p.scale;
        }

        /// <summary>Rebuilds every building wearing a colour scheme whose colours changed (no hop: it is a live edit).</summary>
        public void Repaint(int variant)
        {
            foreach (View v in list) if (v.placed.def.tint && v.placed.variant == variant) Rebuild(v);
        }

        void OnChanged(Placed p)
        {
            if (!views.TryGetValue(p.uid, out View v)) return;
            bool restyled = v.level != p.level || v.variant != p.variant || v.theme != p.theme;
            if (restyled)
            {
                Rebuild(v);
                if (!reduceMotion) v.spawnT = 0.55f; // a little hop to acknowledge the change
            }
            Pose(v);
        }

        void OnRemoved(Placed p)
        {
            if (!views.TryGetValue(p.uid, out View v)) return;
            views.Remove(p.uid); list.Remove(v);
            if (reduceMotion || !v.root.activeSelf) { Destroy(v.root); return; }
            v.spawnT = 0f;
            dying.Add(v);
        }

        /// <summary>Highlights one building with a gentle pulse (0 = none).</summary>
        public void SetSelected(int uid) { selectedUid = uid; selectPulse = 0f; }

        /// <summary>Hides a building's real model while its ghost is being repositioned.</summary>
        public void SetHidden(int uid)
        {
            if (hiddenUid != 0 && views.TryGetValue(hiddenUid, out View old)) old.root.SetActive(old.visible);
            hiddenUid = uid;
            if (uid != 0 && views.TryGetValue(uid, out View v)) v.root.SetActive(false);
        }

        public Transform TransformOf(int uid) => views.TryGetValue(uid, out View v) ? v.root.transform : null;

        static float Bounce(float t)
        {
            // Overshoot then settle: the heart of a satisfying placement.
            if (t >= 1f) return 1f;
            float s = 1f - t;
            return 1f + Mathf.Sin(t * Mathf.PI * 2.4f) * s * s * 0.42f - s * s * s;
        }

        void Update()
        {
            if (sim == null) return;
            float dt = Time.deltaTime;
            float time = Time.time;

            // Horizon culling, a slice per frame.
            float limit = planet.VisibleCos(0.12f);
            int n = Mathf.Min(list.Count, 96);
            for (int k = 0; k < n; k++)
            {
                cullCursor = (cullCursor + 1) % list.Count;
                View v = list[cullCursor];
                bool vis = Vector3.Dot(v.placed.dir, planet.CameraDir) >= limit;
                if (vis != v.visible)
                {
                    v.visible = vis;
                    if (v.placed.uid != hiddenUid) v.root.SetActive(vis);
                }
            }

            selectPulse += dt;
            for (int i = 0; i < list.Count; i++)
            {
                View v = list[i];
                if (!v.visible) continue;
                bool selected = v.placed.uid == selectedUid;
                if (v.spawnT < 1f)
                {
                    v.spawnT = Mathf.Min(1f, v.spawnT + dt * 2.4f);
                    float b = Bounce(v.spawnT);
                    // Squash and stretch: wide when short, slim when tall.
                    float y = Mathf.Max(0.01f, b), xz = Mathf.Max(0.01f, 1f + (1f - b) * 0.35f);
                    v.model.localScale = new Vector3(xz, y, xz);
                }
                else if (selected && !reduceMotion)
                {
                    float s = 1f + Mathf.Sin(selectPulse * 5f) * 0.018f + Mathf.Max(0f, 0.12f - selectPulse * 0.5f);
                    v.model.localScale = new Vector3(s, s, s);
                }
                else if (v.model.localScale.x != 1f) v.model.localScale = Vector3.one;

                if (v.parts.Length == 0 || reduceMotion) continue;
                for (int a = 0; a < v.parts.Length; a++)
                {
                    AnimPart ap = v.anims[a];
                    Transform tr = v.parts[a];
                    switch (ap.anim)
                    {
                        case "spin": tr.localRotation = Quaternion.AngleAxis((time * ap.speed + v.phase * 57f) % 360f, ap.axis); break;
                        case "bob": tr.localPosition = v.partBase[a] + ap.axis * (Mathf.Sin(time * ap.speed * 6.283f + v.phase) * ap.amp); break;
                        case "swing": tr.localRotation = Quaternion.AngleAxis(Mathf.Sin(time * ap.speed * 6.283f + v.phase) * ap.amp, ap.axis); break;
                        case "sway": tr.localRotation = Quaternion.AngleAxis(Mathf.Sin(time * ap.speed * 6.283f + v.phase) * ap.amp * 60f, Vector3.forward); break;
                        case "pulse": { float s = 1f + Mathf.Sin(time * ap.speed * 6.283f + v.phase) * ap.amp; tr.localScale = new Vector3(s, s, s); break; }
                    }
                }
            }

            for (int i = dying.Count - 1; i >= 0; i--)
            {
                View v = dying[i];
                v.spawnT += dt * 4f;
                float s = Mathf.Max(0f, 1f - v.spawnT);
                v.model.localScale = new Vector3(s * (1f + v.spawnT * 0.4f), s * s, s * (1f + v.spawnT * 0.4f));
                if (v.spawnT >= 1f) { Destroy(v.root); dying.RemoveAt(i); }
            }
        }
    }
}
