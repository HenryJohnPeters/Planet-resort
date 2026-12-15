using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetResort.Game
{
    /// <summary>
    /// The postcard album: a grid of thumbnails, newest first. Thumbnails are loaded one per frame from small
    /// cached JPEGs (built on demand for older cards), the grid is capped, and every texture is released when
    /// the album closes, so a big collection cannot eat the device's memory.
    /// </summary>
    public sealed class PostcardGallery : UIScreen
    {
        public override ScreenKind Kind => ScreenKind.Fullscreen;

        const int MaxShown = 60;
        const float HeaderHeight = 120f, Padding = 28f, Spacing = 18f;

        sealed class Cell { public string path; public RawImage image; public AspectRatioFitter fit; public GameObject placeholder; }

        RectTransform safe, list, empty;
        ScrollRect scroll;
        Text count;
        UIButton takeOne;
        readonly List<Cell> cells = new List<Cell>();
        readonly List<Texture2D> textures = new List<Texture2D>();
        int generation;
        bool subscribed;

        protected override void Build()
        {
            ShellKit.Backdrop(Content, 22, 41);
            safe = ShellKit.SafeRect(Content, Root);

            RectTransform header = UI.Rect("Header", safe).Dock(1f, HeaderHeight);
            UIButton back = UI.IconButton(header, "arrow_back", Hide, ButtonStyle.Light, 96f);
            back.ClickSound = Sfx.Back;
            ((RectTransform)back.transform).Pin(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(96f, 96f));
            Text title = UI.Line(header, "Postcards", UITheme.H2, UITheme.White, true, TextAnchor.MiddleCenter);
            title.rectTransform.Stretch(150f, 0f, 150f, 0f);
            count = UI.Line(header, "", UITheme.Small, UITheme.WithAlpha(UITheme.Cream, 0.8f), true, TextAnchor.MiddleRight);
            count.rectTransform.Stretch(150f, 0f, 44f, 0f);

            scroll = UI.Scroll(safe, "Album", true, out list, Spacing, Padding);
            ((RectTransform)scroll.transform).Stretch(0f, HeaderHeight, 0f, 0f);

            // Empty state.
            empty = UI.VStack(safe, "Empty", 18f, 0f, TextAnchor.MiddleCenter, false);
            empty.anchorMin = new Vector2(0f, 0.5f); empty.anchorMax = new Vector2(1f, 0.5f); empty.pivot = new Vector2(0.5f, 0.5f);
            empty.sizeDelta = new Vector2(-120f, 0f); empty.anchoredPosition = Vector2.zero;
            empty.Fit(false, true);
            UI.Icon(empty, "photo_camera", 120, UITheme.WithAlpha(UITheme.Cream, 0.5f)).Size(120f, 120f);
            UI.Line(empty, "No postcards yet", UITheme.H3, UITheme.White, true, TextAnchor.MiddleCenter);
            UI.Label(empty, "Postcard mode lives in the pause menu. Frame your resort's best side, press the big button, and it lands here.",
                UITheme.Body, UITheme.WithAlpha(UITheme.Cream, 0.85f), false, TextAnchor.MiddleCenter).Size(760f);
            takeOne = UI.Button(empty, "Take one now", "photo_camera", ButtonStyle.Primary, OnTakeOne);
            takeOne.Size(460f);
        }

        protected override void OnShow()
        {
            if (!subscribed)
            {
                subscribed = true;
                Postcards.Changed += Rebuild;
                Root.LayoutChanged += Rebuild;
            }
            Rebuild();
        }

        protected override void OnHide()
        {
            Unsubscribe();
            generation++;
            StopAllCoroutines();
            ShellKit.Clear(list);
            cells.Clear();
            FreeTextures();
        }

        void OnDestroy()
        {
            Unsubscribe();
            FreeTextures();
        }

        void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            Postcards.Changed -= Rebuild;
            if (Root != null) Root.LayoutChanged -= Rebuild;
        }

        void FreeTextures()
        {
            foreach (Texture2D t in textures) if (t != null) Destroy(t);
            textures.Clear();
        }

        void OnTakeOne()
        {
            Hide();
            ShellUI.EnterPhotoMode();
        }

        void Rebuild()
        {
            if (!IsOpen) return;
            generation++;
            StopAllCoroutines();
            ShellKit.Clear(list);
            cells.Clear();
            FreeTextures();

            List<string> files = Postcards.List();
            bool none = files.Count == 0;
            empty.gameObject.SetActive(none);
            scroll.gameObject.SetActive(!none);
            count.text = none ? "" : files.Count.ToString();
            takeOne.Interactable = App.Session != null;
            if (none) return;

            bool wide = Root.Landscape;
            int columns = wide ? 5 : 3;
            float available = Mathf.Max(480f, safe.rect.width - Padding * 2f);
            float cellWidth = Mathf.Floor((available - Spacing * (columns - 1)) / columns);
            float cellHeight = Mathf.Round(cellWidth * (wide ? 0.82f : 1.28f));

            RectTransform gridRt = UI.Rect("Grid", list);
            var grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(cellWidth, cellHeight);
            grid.spacing = new Vector2(Spacing, Spacing);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft; grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = columns;

            int shown = Mathf.Min(files.Count, MaxShown);
            for (int i = 0; i < shown; i++) cells.Add(BuildCell(gridRt, files[i], cellHeight));

            if (files.Count > shown)
                UI.Label(list, "Showing your " + shown + " newest postcards. The older ones are still safe on this device.", UITheme.Small,
                    UITheme.WithAlpha(UITheme.Cream, 0.75f), false, TextAnchor.MiddleCenter);
            scroll.verticalNormalizedPosition = 1f;
            StartCoroutine(LoadThumbnails(generation));
        }

        Cell BuildCell(Transform parent, string path, float height)
        {
            UIButton b = UI.Button(parent, "", null, ButtonStyle.Dark, () => ShellUI.ViewPostcard(path), height);
            b.name = "Postcard";
            var cell = new Cell { path = path };
            Text icon = UI.Icon(b.transform, "image", 64, UITheme.WithAlpha(UITheme.White, 0.25f));
            icon.rectTransform.Pin(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            cell.placeholder = icon.gameObject;
            RectTransform holder = UI.Rect("Holder", b.transform).Stretch(10f, 10f, 10f, 10f);
            RectTransform img = UI.Rect("Image", holder);
            cell.image = img.gameObject.AddComponent<RawImage>();
            cell.image.raycastTarget = false;
            cell.image.enabled = false;
            cell.fit = img.gameObject.AddComponent<AspectRatioFitter>();
            cell.fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            return cell;
        }

        /// <summary>Fills the grid one thumbnail per frame; file reads happen on a worker thread.</summary>
        IEnumerator LoadThumbnails(int run)
        {
            var queue = new List<Cell>(cells);
            foreach (Cell cell in queue)
            {
                if (run != generation) yield break;
                if (cell.image == null) continue;
                string thumbPath = Postcards.ThumbPath(cell.path);
                bool cached = File.Exists(thumbPath);
                Task<byte[]> read = Postcards.ReadAsync(cached ? thumbPath : cell.path);
                while (!read.IsCompleted) yield return null;
                if (run != generation) yield break;
                byte[] bytes = read.Status == TaskStatus.RanToCompletion ? read.Result : null;
                if (bytes == null || cell.image == null) continue;

                var tex = new Texture2D(2, 2, TextureFormat.RGB24, !cached) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
                if (!tex.LoadImage(bytes, false)) { Destroy(tex); continue; }
                if (!cached)
                {
                    // An older postcard without a thumbnail: make one now and keep it for next time.
                    tex.filterMode = FilterMode.Trilinear;
                    Texture2D small = Postcards.Downscale(tex, Postcards.ThumbnailSize);
                    Destroy(tex);
                    tex = small;
                    Postcards.StoreThumbnail(cell.path, small.EncodeToJPG(82));
                }
                textures.Add(tex);
                cell.image.texture = tex;
                cell.fit.aspectRatio = tex.width / (float)Mathf.Max(1, tex.height);
                cell.image.enabled = true;
                if (cell.placeholder != null) cell.placeholder.SetActive(false);
                yield return null;
            }
        }
    }

    /// <summary>One postcard at full size, with Share and Delete.</summary>
    public sealed class PostcardViewer : UIScreen
    {
        public override ScreenKind Kind => ScreenKind.Fullscreen;

        RawImage image;
        AspectRatioFitter fit;
        Text date, loading;
        UIButton share, delete;
        string path;
        Texture2D texture;
        int generation;

        public void Open(string postcardPath)
        {
            path = postcardPath;
            Show();
        }

        protected override void Build()
        {
            Image bg = UI.Image(Content, "Backdrop", UISprites.White, UITheme.Night, true);
            bg.rectTransform.Stretch();
            RectTransform safe = ShellKit.SafeRect(Content, Root);

            RectTransform header = UI.Rect("Header", safe).Dock(1f, 120f);
            UIButton back = UI.IconButton(header, "arrow_back", Hide, ButtonStyle.Light, 96f);
            back.ClickSound = Sfx.Back;
            ((RectTransform)back.transform).Pin(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(96f, 96f));
            date = UI.Line(header, "", UITheme.Body, UITheme.Cream, true, TextAnchor.MiddleCenter);
            date.rectTransform.Stretch(150f, 0f, 150f, 0f);

            RectTransform holder = UI.Rect("Holder", safe).Stretch(36f, 132f, 36f, 176f);
            loading = UI.Line(holder, "Developing…", UITheme.Body, UITheme.WithAlpha(UITheme.Cream, 0.7f), false, TextAnchor.MiddleCenter);
            loading.rectTransform.Stretch();
            RectTransform img = UI.Rect("Image", holder);
            image = img.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            RectTransform actions = UI.HStack(safe, "Actions", UITheme.Gap, 0f, TextAnchor.MiddleCenter);
            actions.Dock(0f, UITheme.Touch, 36f, 36f);
            delete = UI.Button(actions, "Delete", "delete", ButtonStyle.Dark, ConfirmDelete);
            delete.Size(-1f, -1f, 1f);
            share = UI.Button(actions, "Share", "share", ButtonStyle.Primary, Share);
            share.Size(-1f, -1f, 2f);
        }

        protected override void OnShow()
        {
            generation++;
            Release();
            image.enabled = false;
            loading.text = "Developing…";
            loading.gameObject.SetActive(true);
            share.Interactable = false; delete.Interactable = false;
            date.text = Postcards.DateLabel(path);
            StartCoroutine(Load(generation, path));
        }

        protected override void OnHide()
        {
            generation++;
            StopAllCoroutines();
            Release();
        }

        void OnDestroy() { Release(); }

        void Release()
        {
            if (image != null) { image.texture = null; image.enabled = false; }
            if (texture != null) { Destroy(texture); texture = null; }
        }

        IEnumerator Load(int run, string file)
        {
            Task<byte[]> read = Postcards.ReadAsync(file);
            while (!read.IsCompleted) yield return null;
            if (run != generation) yield break;
            byte[] bytes = read.Status == TaskStatus.RanToCompletion ? read.Result : null;
            Texture2D tex = null;
            if (bytes != null)
            {
                tex = new Texture2D(2, 2, TextureFormat.RGB24, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
                // Non-readable: the pixels live on the GPU only, halving the memory of a full-size card.
                if (!tex.LoadImage(bytes, true)) { Destroy(tex); tex = null; }
            }
            if (tex == null)
            {
                loading.text = "This postcard could not be opened.";
                delete.Interactable = File.Exists(file);
                yield break;
            }
            texture = tex;
            image.texture = tex;
            fit.aspectRatio = tex.width / (float)Mathf.Max(1, tex.height);
            image.enabled = true;
            loading.gameObject.SetActive(false);
            share.Interactable = true; delete.Interactable = true;
        }

        void Share()
        {
            string planet = App.Session != null && App.Session.Sim != null ? App.Session.Sim.Planet.name : "my resort";
            Sharing.ShareImage(path, "Greetings from " + planet + "! #PlanetResort");
        }

        void ConfirmDelete()
        {
            string target = path;
            Dialogs.Confirm("Delete this postcard?",
                "It will be removed from your album for good. Copies you have already shared are not affected.",
                "Delete", () =>
                {
                    if (Postcards.Delete(target)) ShellToast.Show("Postcard deleted.", "delete");
                    else ShellToast.Show("That postcard would not budge. Try again in a moment.", "error_outline");
                    if (IsOpen) Hide();
                }, true, "Keep it", "delete");
        }
    }
}
