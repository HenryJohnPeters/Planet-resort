using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Little 3D portraits of buildings for menus. Each is rendered once with a private off-screen camera,
    /// copied into a small texture and kept in an LRU cache. Work is spread out: at most two per frame.
    /// The copy stays on the GPU where the device allows it (Graphics.CopyTexture); reading pixels back to the
    /// CPU stalls the whole pipeline, which used to hitch the frame every time the build menu opened.
    ///
    /// The Lit shader lights by position on the planet ("up" is the direction from the origin, and it is
    /// day where that faces the sun), so the photo studio is parked far out along the current sun
    /// direction with the model's +Y pointing at the sun: thumbnails are always taken at high noon.
    /// </summary>
    public sealed class Thumbnails
    {
        public const int Size = 192;
        const int MaxCached = 80, PerFrame = 2;
        const float StudioDistance = 2000f;

        sealed class Entry
        {
            public BuildingDef def;
            public Texture2D tex;
            public int lastUsed;
            public bool queued;
            public readonly List<RawImage> users = new List<RawImage>();
            public readonly List<GameObject> placeholders = new List<GameObject>();
        }

        readonly Dictionary<int, Entry> entries = new Dictionary<int, Entry>();
        readonly Queue<Entry> pending = new Queue<Entry>();
        readonly List<MeshFilter> slots = new List<MeshFilter>();
        readonly Vector3[] corners = new Vector3[8];
        GameSession session;
        Camera cam;
        Transform studio;
        int clock;

        public void Bind(GameSession s)
        {
            Release();
            session = s;
        }

        /// <summary>Frees every texture. Called when the planet closes (models and palettes belong to the session).</summary>
        public void Release()
        {
            foreach (Entry e in entries.Values) if (e.tex != null) Object.Destroy(e.tex);
            entries.Clear();
            pending.Clear();
            for (int i = 0; i < slots.Count; i++) if (slots[i] != null) { slots[i].sharedMesh = null; slots[i].gameObject.SetActive(false); }
            session = null;
        }

        public void Dispose()
        {
            Release();
            if (studio != null) Object.Destroy(studio.gameObject);
            if (cam != null) Object.Destroy(cam.gameObject);
            slots.Clear();
        }

        /// <summary>
        /// Shows the portrait of 'def' in 'target' as soon as it exists. Until then the image stays hidden and
        /// 'placeholder' (optional) stays visible.
        /// </summary>
        public void Request(BuildingDef def, RawImage target, GameObject placeholder = null)
        {
            if (def == null || target == null) return;
            if (session == null) { target.enabled = false; return; }
            if (!entries.TryGetValue(def.index, out Entry e))
            {
                e = new Entry { def = def };
                entries[def.index] = e;
            }
            e.lastUsed = ++clock;
            Prune(e.users);
            e.users.Add(target);
            if (e.tex != null)
            {
                target.texture = e.tex; target.enabled = true;
                if (placeholder != null) placeholder.SetActive(false);
                return;
            }
            target.enabled = false;
            if (placeholder != null) { placeholder.SetActive(true); e.placeholders.Add(placeholder); }
            if (!e.queued) { e.queued = true; pending.Enqueue(e); }
        }

        /// <summary>A freshly rendered portrait fades in over its placeholder icon instead of swapping abruptly.</summary>
        static void FadeIn(RawImage img)
        {
            Color c = img.color;
            c.a = 0f; img.color = c;
            UITween.Run(0.2f, t => { if (img != null) { Color k = img.color; k.a = t; img.color = k; } });
        }

        static void Prune(List<RawImage> list)
        {
            for (int i = list.Count - 1; i >= 0; i--) if (list[i] == null) list.RemoveAt(i);
        }

        /// <summary>Call once per frame: renders a couple of queued portraits.</summary>
        public void Frame()
        {
            if (session == null || pending.Count == 0 || session.Planet == null || session.Models == null) return;
            for (int n = 0; n < PerFrame && pending.Count > 0; n++)
            {
                Entry e = pending.Dequeue();
                e.queued = false;
                Prune(e.users);
                if (e.users.Count == 0) { e.placeholders.Clear(); continue; } // nobody is waiting any more
                Render(e);
                for (int i = 0; i < e.users.Count; i++) { e.users[i].texture = e.tex; e.users[i].enabled = true; FadeIn(e.users[i]); }
                for (int i = 0; i < e.placeholders.Count; i++) if (e.placeholders[i] != null) e.placeholders[i].SetActive(false);
                e.placeholders.Clear();
            }
            if (entries.Count > MaxCached) Evict();
        }

        void Evict()
        {
            // Drop the least recently requested portraits that nothing on screen is showing.
            while (entries.Count > MaxCached)
            {
                Entry oldest = null;
                foreach (Entry e in entries.Values)
                {
                    if (e.queued) continue;
                    Prune(e.users);
                    bool visible = false;
                    for (int i = 0; i < e.users.Count; i++) if (e.users[i].gameObject.activeInHierarchy) { visible = true; break; }
                    if (visible) continue;
                    if (oldest == null || e.lastUsed < oldest.lastUsed) oldest = e;
                }
                if (oldest == null) return;
                for (int i = 0; i < oldest.users.Count; i++) { oldest.users[i].texture = null; oldest.users[i].enabled = false; }
                if (oldest.tex != null) Object.Destroy(oldest.tex);
                entries.Remove(oldest.def.index);
            }
        }

        void EnsureStudio()
        {
            if (cam != null) return;
            Transform host = App.Instance != null ? App.Instance.transform : null;
            var studioGo = new GameObject("Thumbnail Studio");
            studioGo.transform.SetParent(host, false);
            studio = studioGo.transform;

            var camGo = new GameObject("Thumbnail Camera");
            camGo.transform.SetParent(host, false);
            cam = camGo.AddComponent<Camera>();
            cam.enabled = false; // rendered by hand, never by the player loop
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            // Transparent, but with the card colour underneath so anti-aliased edges do not pick up a dark fringe.
            cam.backgroundColor = new Color(UITheme.Paper.r, UITheme.Paper.g, UITheme.Paper.b, 0f);
            cam.cullingMask = 1 << App.ThumbnailLayer;
            cam.allowHDR = false; cam.allowMSAA = true; cam.useOcclusionCulling = false;
            cam.nearClipPlane = 0.05f;
            cam.aspect = 1f;
            cam.depth = -100;
        }

        MeshFilter Slot(int i)
        {
            while (slots.Count <= i)
            {
                GameObject go = Gfx.NewObject("Part " + slots.Count, studio, null, Gfx.Lit);
                go.layer = App.ThumbnailLayer;
                slots.Add(go.GetComponent<MeshFilter>());
            }
            return slots[i];
        }

        void Render(Entry e)
        {
            EnsureStudio();
            BuildingDef def = e.def;
            ModelCache.Entry model = session.Models.Get(def, 0, 0, 1);

            Vector3 sun = session.Planet.SunDir;
            if (sun.sqrMagnitude < 0.5f) sun = Vector3.right;
            sun.Normalize();
            Quaternion upright = Quaternion.FromToRotation(Vector3.up, sun);
            studio.SetPositionAndRotation(sun * StudioDistance, upright);

            // Lay the model out exactly as BuildingViews does: one static mesh plus animated parts at their pivots.
            int used = 0;
            MeshFilter body = Slot(used++);
            body.sharedMesh = model.mesh;
            body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
            body.gameObject.SetActive(true);
            Bounds bounds = model.mesh != null ? model.mesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            for (int i = 0; i < model.animMeshes.Length; i++)
            {
                Mesh m = model.animMeshes[i];
                if (m == null) continue;
                MeshFilter part = Slot(used++);
                part.sharedMesh = m;
                part.transform.localPosition = model.anims[i].pivot; part.transform.localRotation = Quaternion.identity;
                part.gameObject.SetActive(true);
                Bounds pb = m.bounds;
                pb.center += model.anims[i].pivot;
                bounds.Encapsulate(pb);
            }
            for (int i = used; i < slots.Count; i++) slots[i].gameObject.SetActive(false);

            // Three-quarter view from the front right, looking slightly down. The entrance (+Z) faces the camera.
            Vector3 view = new Vector3(0.6f, 0.62f, 0.72f).normalized;
            Quaternion look = Quaternion.LookRotation(-view, Vector3.up);
            Vector3 right = look * Vector3.right, up = look * Vector3.up;
            Vector3 c = bounds.center, x = bounds.extents;
            int k = 0;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        corners[k++] = new Vector3(x.x * sx, x.y * sy, x.z * sz);
            float halfW = 0.1f, halfH = 0.1f;
            for (int i = 0; i < 8; i++)
            {
                halfW = Mathf.Max(halfW, Mathf.Abs(Vector3.Dot(corners[i], right)));
                halfH = Mathf.Max(halfH, Mathf.Abs(Vector3.Dot(corners[i], up)));
            }
            float reach = x.magnitude + 4f;
            cam.orthographicSize = Mathf.Max(halfW, halfH) * 1.08f;
            cam.farClipPlane = reach * 2f + 2f;
            cam.transform.SetPositionAndRotation(studio.TransformPoint(c + view * reach), upright * look);

            RenderTexture rt = RenderTexture.GetTemporary(Size, Size, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            RenderTexture previous = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            if ((SystemInfo.copyTextureSupport & CopyTextureSupport.RTToTexture) != 0)
            {
                // GPU-only: resolve the anti-aliased render, then copy it into a texture of the identical format.
                RenderTexture resolved = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 1);
                Graphics.Blit(rt, resolved);
                if (e.tex != null && e.tex.graphicsFormat != resolved.graphicsFormat) { Object.Destroy(e.tex); e.tex = null; }
                if (e.tex == null)
                    e.tex = new Texture2D(Size, Size, resolved.graphicsFormat, TextureCreationFlags.None) { name = "Thumb " + def.id, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                Graphics.CopyTexture(resolved, e.tex);
                RenderTexture.active = previous; // Blit leaves its destination active
                RenderTexture.ReleaseTemporary(resolved);
            }
            else
            {
                RenderTexture.active = rt;
                if (e.tex == null)
                    e.tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "Thumb " + def.id, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                e.tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                e.tex.Apply(false, true);
                RenderTexture.active = previous;
            }
            RenderTexture.ReleaseTemporary(rt);

            for (int i = 0; i < used; i++) { slots[i].sharedMesh = null; slots[i].gameObject.SetActive(false); }
        }
    }
}
