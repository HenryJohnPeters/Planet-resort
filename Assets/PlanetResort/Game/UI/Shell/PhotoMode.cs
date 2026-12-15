using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Postcard mode. The world stays fully interactive (only the buttons catch touches) so the player frames
    /// the shot with the normal camera gestures, looking through a preview of the finished card.
    /// The shutter renders the world once at full device resolution, shows it behind the card artwork with
    /// every control hidden, reads that frame back, and saves the card area as a PNG.
    /// </summary>
    public sealed class PhotoMode : MonoBehaviour
    {
        static readonly string[] Captions =
        {
            "Greetings from {0}!",
            "Wish you were here. The aliens say hi.",
            "Weather: perfect. Gravity: optional.",
            "Having a lovely time on {0}. Send sunscreen.",
            "Built it myself. No big deal.",
            "Five moons out of five.",
            "The pool queue is visible from space.",
            "{0}: come for the sun, stay because the shuttle left.",
            "Nobody has complained about the volcano. Yet.",
            "Out of office. Out of orbit.",
        };

        const int Classic = 0, Polaroid = 1, Clean = 2;

        UIRoot root;
        CanvasGroup group, controls;
        RectTransform safe, frame;
        GameObject dims;
        readonly GameObject[] styles = new GameObject[3];
        RawImage worldShot;
        Image flash;

        Text classicCaption, classicCredit, stampLevel, stampDay, polaroidCaption, polaroidCredit;
        ShellSegmented styleTabs;
        UIButton closeButton, captionButton, galleryButton, shutter;
        Text title, hint;

        RectTransform savedCard;
        CanvasGroup savedGroup;
        RawImage savedThumb;
        AspectRatioFitter savedFit;
        string savedPath;
        Texture2D savedTexture, worldTexture;
        int savedToken;

        int style, caption;
        bool visible, busy;
        float refreshTimer;
        Coroutine fade;

        public static PhotoMode Create(UIRoot root)
        {
            RectTransform rt = UI.Rect("Postcard Mode", ShellLayers.Under).Stretch();
            var mode = rt.gameObject.AddComponent<PhotoMode>();
            mode.root = root;
            mode.Build();
            return mode;
        }

        // ------------------------------------------------------------------ construction

        void Build()
        {
            var rt = (RectTransform)transform;
            group = rt.Group();
            group.alpha = 0f;

            // Full-quality still of the world, shown for the single frame that is read back.
            RectTransform shot = UI.Rect("World Shot", rt).Stretch();
            worldShot = shot.gameObject.AddComponent<RawImage>();
            worldShot.raycastTarget = false;
            shot.gameObject.SetActive(false);

            safe = ShellKit.SafeRect(rt, root);
            frame = UI.Rect("Card", safe);

            BuildClassic();
            BuildPolaroid();
            BuildClean();
            BuildDims();
            BuildControls();
            BuildSavedCard();

            flash = UI.Image(rt, "Flash", UISprites.White, new Color(1f, 1f, 1f, 0f));
            flash.rectTransform.Stretch();

            root.LayoutChanged += Layout;
            Layout();
            SetStyle(Classic);
            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (root != null) root.LayoutChanged -= Layout;
            ShellGestures.Release(this);
            FreeTextures();
        }

        static RectTransform Edge(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size, Color color)
        {
            Image img = UI.Image(parent, name, UISprites.White, color);
            RectTransform r = img.rectTransform;
            r.anchorMin = min; r.anchorMax = max; r.pivot = pivot;
            r.sizeDelta = size; r.anchoredPosition = Vector2.zero;
            return r;
        }

        /// <summary>Four strips forming a card border; returns the bottom strip, where the caption goes.</summary>
        static RectTransform Border(Transform parent, float top, float side, float bottom, Color color)
        {
            Edge(parent, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top), color);
            Edge(parent, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(side, 0f), color);
            Edge(parent, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(side, 0f), color);
            return Edge(parent, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, bottom), color);
        }

        static Text CardText(Transform parent, float size, Color color, bool bold, TextAnchor align, int minSize)
        {
            Text t = ShellKit.FixedText(parent, "", size, color, bold, align);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (minSize > 0)
            {
                t.resizeTextForBestFit = true; t.resizeTextMinSize = minSize; t.resizeTextMaxSize = Mathf.RoundToInt(size);
                t.verticalOverflow = VerticalWrapMode.Truncate;
            }
            return t;
        }

        void BuildClassic()
        {
            RectTransform c = UI.Rect("Classic", frame).Stretch();
            styles[Classic] = c.gameObject;
            RectTransform bottom = Border(c, 26f, 26f, 170f, UITheme.Paper);
            classicCaption = CardText(bottom, 40f, UITheme.Ink, true, TextAnchor.MiddleLeft, 24);
            classicCaption.rectTransform.Stretch(36f, 12f, 230f, 52f);
            classicCredit = CardText(bottom, 24f, UITheme.InkSoft, false, TextAnchor.MiddleLeft, 0);
            classicCredit.horizontalOverflow = HorizontalWrapMode.Overflow;
            classicCredit.rectTransform.Stretch(36f, 122f, 230f, 14f);

            // Postmark: resort level and day, slightly askew like a real stamp.
            var half = new Vector2(0.5f, 0.5f);
            RectTransform stamp = UI.Rect("Stamp", c);
            stamp.Pin(new Vector2(1f, 0f), half, new Vector2(-126f, 150f), new Vector2(180f, 180f));
            stamp.localRotation = Quaternion.Euler(0f, 0f, 10f);
            UI.Image(stamp, "Paper", UISprites.Circle, UITheme.Paper).rectTransform.Stretch();
            UI.Image(stamp, "Ring", UISprites.Ring, UITheme.Coral).rectTransform.Stretch();
            Text top = ShellKit.FixedText(stamp, "LEVEL", 20f, UITheme.CoralDark, true);
            top.rectTransform.Pin(half, half, new Vector2(0f, 40f), new Vector2(120f, 26f));
            stampLevel = ShellKit.FixedText(stamp, "1", 60f, UITheme.Coral, true);
            stampLevel.rectTransform.Pin(half, half, new Vector2(0f, 2f), new Vector2(120f, 66f));
            stampDay = ShellKit.FixedText(stamp, "DAY 1", 20f, UITheme.CoralDark, true);
            stampDay.rectTransform.Pin(half, half, new Vector2(0f, -40f), new Vector2(120f, 26f));
        }

        void BuildPolaroid()
        {
            RectTransform p = UI.Rect("Polaroid", frame).Stretch();
            styles[Polaroid] = p.gameObject;
            RectTransform bottom = Border(p, 44f, 44f, 250f, UITheme.Paper);
            // "Handwritten": the regular face, slanted, in fountain-pen blue and not quite straight.
            polaroidCaption = CardText(bottom, 46f, UITheme.Hex("#2B3A67"), false, TextAnchor.MiddleCenter, 28);
            polaroidCaption.fontStyle = FontStyle.Italic;
            polaroidCaption.rectTransform.Stretch(60f, 30f, 60f, 80f);
            polaroidCaption.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
            polaroidCredit = CardText(bottom, 24f, UITheme.InkSoft, false, TextAnchor.MiddleCenter, 0);
            polaroidCredit.horizontalOverflow = HorizontalWrapMode.Overflow;
            polaroidCredit.rectTransform.Stretch(60f, 196f, 60f, 18f);
        }

        void BuildClean()
        {
            RectTransform c = UI.Rect("Clean", frame).Stretch();
            styles[Clean] = c.gameObject;
            RectTransform mark = BrandLogo.Wordmark(c, 38f);
            mark.anchorMin = mark.anchorMax = mark.pivot = new Vector2(1f, 0f);
            mark.anchoredPosition = new Vector2(-26f, 20f);
        }

        /// <summary>Darkens everything outside the card so the crop is obvious. Hidden while the picture is taken.</summary>
        void BuildDims()
        {
            RectTransform d = UI.Rect("Dims", frame).Stretch();
            dims = d.gameObject;
            Color shade = UITheme.WithAlpha(UITheme.Night, 0.5f);
            Edge(d, "Above", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 4000f), shade);
            Edge(d, "Below", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 4000f), shade);
            Edge(d, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0.5f), new Vector2(4000f, 8000f), shade);
            Edge(d, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(4000f, 8000f), shade);
            Image outline = UI.Image(d, "Outline", UISprites.Outline(10f, 3f), UITheme.WithAlpha(UITheme.White, 0.75f));
            outline.rectTransform.Stretch(-3f, -3f, -3f, -3f);
        }

        void BuildControls()
        {
            RectTransform c = UI.Rect("Controls", safe).Stretch();
            controls = c.Group();

            title = ShellKit.Shadowed(UI.Line(c, "Postcard mode", UITheme.H3, UITheme.White, true, TextAnchor.MiddleCenter), 3f, 0.7f);
            hint = ShellKit.Shadowed(UI.Line(c, "Drag, pinch and twist to frame your shot", UITheme.Tiny, UITheme.WithAlpha(UITheme.White, 0.85f), false, TextAnchor.MiddleCenter), 2f, 0.7f);

            closeButton = UI.IconButton(c, "close", Close, ButtonStyle.Dark);
            closeButton.ClickSound = Sfx.Back;
            styleTabs = ShellSegmented.Create(c, new[] { "Classic", "Polaroid", "Clean" }, 0, SetStyle);
            captionButton = UI.Button(c, "Caption", "edit_note", ButtonStyle.Dark, NextCaption, 96f);
            galleryButton = UI.Button(c, "Album", "collections", ButtonStyle.Dark, () => ShellUI.OpenGallery(), 96f);

            shutter = UI.IconButton(c, "photo_camera", Shoot, ButtonStyle.Primary, 168f);
            shutter.ClickSound = null; // the shutter has its own sound
            Image ring = UI.Image(shutter.transform, "Ring", UISprites.Ring, UITheme.White);
            ring.rectTransform.Stretch(-20f, -20f, -20f, -20f);
            ring.rectTransform.SetAsFirstSibling();
        }

        void BuildSavedCard()
        {
            savedCard = ShellKit.Card(safe, UITheme.Cream);
            savedCard.name = "Saved";
            savedGroup = savedCard.Group();
            var row = savedCard.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(20, 16, 16, 16); row.spacing = 16f; row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true; row.childControlHeight = true; row.childForceExpandWidth = false; row.childForceExpandHeight = false;

            RectTransform holder = UI.Rect("Thumb", savedCard);
            holder.Size(112f, 132f);
            RectTransform thumb = UI.Rect("Image", holder);
            savedThumb = thumb.gameObject.AddComponent<RawImage>();
            savedThumb.raycastTarget = false;
            savedFit = thumb.gameObject.AddComponent<AspectRatioFitter>();
            savedFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            RectTransform texts = UI.VStack(savedCard, "Texts", 2f, 0f, TextAnchor.MiddleLeft);
            texts.Size(-1f, -1f, 1f);
            UI.Line(texts, "Postcard saved", UITheme.Body, UITheme.Ink, true);
            UI.Label(texts, "Safe in your album.", UITheme.Small, UITheme.InkSoft);

            UI.Button(savedCard, "Share", "share", ButtonStyle.Primary, ShareSaved, 92f).Size(214f);
            UIButton view = UI.IconButton(savedCard, "open_in_full", ViewSaved, ButtonStyle.Ghost, 92f);
            view.Background.color = UITheme.Sand;
            UIButton dismiss = UI.IconButton(savedCard, "close", () => HideSaved(true), ButtonStyle.Ghost, 76f);
            dismiss.ClickSound = Sfx.Back;
            savedCard.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ layout

        void Layout()
        {
            bool wide = root.Landscape;
            var half = new Vector2(0.5f, 0.5f);
            title.gameObject.SetActive(!wide);
            hint.gameObject.SetActive(!wide);
            float safeWidth = Mathf.Max(600f, safe.rect.width);
            if (wide)
            {
                // Card on the left, one column of controls on the right.
                frame.Stretch(60f, 60f, 440f, 60f);
                var right = new Vector2(1f, 0.5f);
                ((RectTransform)closeButton.transform).Pin(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -24f), new Vector2(104f, 104f));
                ((RectTransform)styleTabs.transform).Pin(right, half, new Vector2(-220f, 250f), new Vector2(380f, 88f));
                ((RectTransform)captionButton.transform).Pin(right, half, new Vector2(-220f, 140f), new Vector2(320f, 96f));
                ((RectTransform)shutter.transform).Pin(right, half, new Vector2(-220f, -10f), new Vector2(168f, 168f));
                ((RectTransform)galleryButton.transform).Pin(right, half, new Vector2(-220f, -160f), new Vector2(320f, 96f));
                savedCard.Pin(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-190f, -84f), new Vector2(Mathf.Min(900f, safeWidth - 620f), 164f));
            }
            else
            {
                // Card on top, controls along the bottom within thumb reach.
                frame.Stretch(60f, 150f, 60f, 430f);
                ((RectTransform)closeButton.transform).Pin(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -24f), new Vector2(104f, 104f));
                RectTransform t = title.rectTransform;
                t.anchorMin = new Vector2(0f, 1f); t.anchorMax = new Vector2(1f, 1f); t.pivot = new Vector2(0.5f, 1f);
                t.sizeDelta = new Vector2(-320f, 56f); t.anchoredPosition = new Vector2(0f, -30f);
                RectTransform h = hint.rectTransform;
                h.anchorMin = new Vector2(0f, 1f); h.anchorMax = new Vector2(1f, 1f); h.pivot = new Vector2(0.5f, 1f);
                h.sizeDelta = new Vector2(-320f, 40f); h.anchoredPosition = new Vector2(0f, -90f);
                RectTransform tabs = (RectTransform)styleTabs.transform;
                tabs.anchorMin = new Vector2(0f, 0f); tabs.anchorMax = new Vector2(1f, 0f); tabs.pivot = new Vector2(0.5f, 0f);
                tabs.sizeDelta = new Vector2(-120f, 88f); tabs.anchoredPosition = new Vector2(0f, 300f);
                var bottom = new Vector2(0.5f, 0f);
                ((RectTransform)shutter.transform).Pin(bottom, bottom, new Vector2(0f, 70f), new Vector2(168f, 168f));
                ((RectTransform)captionButton.transform).Pin(bottom, new Vector2(1f, 0.5f), new Vector2(-130f, 154f), new Vector2(280f, 96f));
                ((RectTransform)galleryButton.transform).Pin(bottom, new Vector2(0f, 0.5f), new Vector2(130f, 154f), new Vector2(280f, 96f));
                savedCard.Pin(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(Mathf.Min(940f, safeWidth - 72f), 164f));
            }
        }

        // ------------------------------------------------------------------ show / hide

        public void SetVisible(bool on)
        {
            if (on == visible) return;
            visible = on;
            UITween.Stop(fade);
            if (on)
            {
                gameObject.SetActive(true);
                ResetCapture();
                Layout();
                RefreshText();
                ShellGestures.Claim(this, null, null);
                group.blocksRaycasts = true; group.interactable = true;
                fade = UITween.Fade(group, 1f, 0.25f);
                Audio.Play(Sfx.Camera, 0.7f);
            }
            else
            {
                ShellGestures.Release(this);
                StopAllCoroutines();
                ResetCapture();
                HideSaved(false);
                group.blocksRaycasts = false; group.interactable = false;
                fade = UITween.Fade(group, 0f, 0.2f, () =>
                {
                    if (this == null || visible) return;
                    FreeTextures();
                    gameObject.SetActive(false);
                });
            }
        }

        /// <summary>Back to the game.</summary>
        public void Close()
        {
            if (busy || App.Instance == null) return;
            App.Instance.SetPhotoMode(false);
        }

        void ResetCapture()
        {
            busy = false;
            controls.alpha = 1f; controls.blocksRaycasts = true;
            dims.SetActive(true);
            worldShot.gameObject.SetActive(false);
            worldShot.texture = null;
            if (worldTexture != null) { Destroy(worldTexture); worldTexture = null; }
            flash.color = new Color(1f, 1f, 1f, 0f);
        }

        void FreeTextures()
        {
            if (worldTexture != null) { Destroy(worldTexture); worldTexture = null; }
            if (savedThumb != null) savedThumb.texture = null;
            if (savedTexture != null) { Destroy(savedTexture); savedTexture = null; }
        }

        // ------------------------------------------------------------------ style and caption

        void SetStyle(int index)
        {
            style = Mathf.Clamp(index, 0, 2);
            for (int i = 0; i < styles.Length; i++) styles[i].SetActive(i == style);
            captionButton.Interactable = style != Clean;
            styleTabs.Set(style);
        }

        void NextCaption()
        {
            caption = (caption + 1) % Captions.Length;
            RefreshText();
        }

        string CaptionText()
        {
            GameSession session = App.Session;
            string planet = session != null && session.Sim != null ? session.Sim.Planet.name : "Planet Resort";
            return string.Format(Captions[caption], planet);
        }

        void RefreshText()
        {
            GameSession session = App.Session;
            if (session == null || session.Sim == null) return;
            ResortSim sim = session.Sim;
            int day = sim.Clock.Day + 1, level = sim.Progress.Level;
            string text = CaptionText();
            classicCaption.text = text;
            polaroidCaption.text = text;
            classicCredit.text = "Planet Resort · " + ShellKit.Plural(sim.Tourists.Population, "happy guest");
            polaroidCredit.text = sim.Planet.name + " · Day " + day + " · Level " + level;
            stampLevel.text = level.ToString();
            stampDay.text = "DAY " + day;
        }

        void Update()
        {
            if (!visible || busy) return;
            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer < 1f) return;
            refreshTimer = 0f;
            RefreshText();
        }

        // ------------------------------------------------------------------ capture

        void Shoot()
        {
            if (busy || !visible) return;
            StartCoroutine(Capture());
        }

        /// <summary>The card's rectangle in screen pixels (the canvas is a screen-space overlay, so world corners are pixels).</summary>
        RectInt CardPixels()
        {
            var corners = new Vector3[4];
            frame.GetWorldCorners(corners);
            int x0 = Mathf.Clamp(Mathf.RoundToInt(corners[0].x), 0, Screen.width), y0 = Mathf.Clamp(Mathf.RoundToInt(corners[0].y), 0, Screen.height);
            int x1 = Mathf.Clamp(Mathf.RoundToInt(corners[2].x), 0, Screen.width), y1 = Mathf.Clamp(Mathf.RoundToInt(corners[2].y), 0, Screen.height);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        IEnumerator Capture()
        {
            busy = true;
            Audio.Play(Sfx.Shutter);
            Haptics.Light();
            HideSaved(false);
            ShellToast.HideNow();
            RefreshText();

            // Everything that is not part of the card disappears for the frame that gets read back.
            controls.alpha = 0f; controls.blocksRaycasts = false;
            dims.SetActive(false);

            // The live view may be rendered below native resolution; postcards get a full-quality render.
            try
            {
                if (App.Compositor != null) worldTexture = App.Compositor.Capture(Screen.width, Screen.height);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Full-resolution world capture failed, using the live view: " + e.Message);
                worldTexture = null;
            }
            if (worldTexture != null)
            {
                worldShot.texture = worldTexture;
                worldShot.gameObject.SetActive(true);
            }

            yield return null;                    // let the canvas rebuild without the controls
            yield return new WaitForEndOfFrame(); // the finished frame is now in the back buffer

            RectInt area = CardPixels();
            Texture2D shot = null;
            if (area.width >= 16 && area.height >= 16)
            {
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = null;
                shot = new Texture2D(area.width, area.height, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                shot.ReadPixels(new Rect(area.x, area.y, area.width, area.height), 0, 0, false);
                shot.Apply(false, false);
                RenderTexture.active = previous;
            }

            // Controls back, then the flash (after the read-back, so it is never in the picture).
            controls.alpha = 1f; controls.blocksRaycasts = true;
            dims.SetActive(true);
            worldShot.gameObject.SetActive(false);
            worldShot.texture = null;
            if (worldTexture != null) { Destroy(worldTexture); worldTexture = null; }
            if (!ShellKit.Calm)
            {
                flash.color = new Color(1f, 1f, 1f, 0.9f);
                UITween.Run(0.4f, t => { if (flash != null) flash.color = new Color(1f, 1f, 1f, 0.9f * (1f - t)); });
            }

            if (shot == null)
            {
                busy = false;
                ShellToast.Show("The camera jammed. Try that again?", "error_outline");
                yield break;
            }

            Task<string> save = Postcards.Save(shot);
            while (!save.IsCompleted) yield return null;
            string path = save.Status == TaskStatus.RanToCompletion ? save.Result : null;
            if (string.IsNullOrEmpty(path)) path = Postcards.SaveBlocking(shot);
            busy = false;
            if (string.IsNullOrEmpty(path))
            {
                Destroy(shot);
                Audio.Play(Sfx.Error);
                ShellToast.Show("The postcard could not be saved. Is the device out of space?", "error_outline", 4f);
                yield break;
            }
            Postcards.NotifySaved();
            Haptics.Success();
            ShowSaved(path, shot);
        }

        // ------------------------------------------------------------------ "saved" confirmation

        void ShowSaved(string path, Texture2D picture)
        {
            if (savedTexture != null) Destroy(savedTexture);
            savedTexture = picture; savedPath = path;
            savedThumb.texture = picture;
            savedFit.aspectRatio = picture.width / (float)Mathf.Max(1, picture.height);
            savedCard.gameObject.SetActive(true);
            savedCard.SetAsLastSibling();
            savedGroup.alpha = 0f; savedGroup.blocksRaycasts = true;
            UITween.Fade(savedGroup, 1f, 0.2f);
            UITween.Pop(savedCard, 0.9f, 0.3f);
            int mine = ++savedToken;
            ShellKit.After(7f, () => { if (this != null && mine == savedToken) HideSaved(true); });
        }

        void HideSaved(bool animate)
        {
            savedToken++;
            if (savedCard == null || !savedCard.gameObject.activeSelf) return;
            savedGroup.blocksRaycasts = false;
            if (!animate) { savedCard.gameObject.SetActive(false); return; }
            int mine = savedToken;
            UITween.Fade(savedGroup, 0f, 0.2f, () => { if (this != null && mine == savedToken) savedCard.gameObject.SetActive(false); });
        }

        void ShareSaved()
        {
            if (string.IsNullOrEmpty(savedPath)) return;
            Sharing.ShareImage(savedPath, CaptionText() + " #PlanetResort");
        }

        void ViewSaved()
        {
            if (string.IsNullOrEmpty(savedPath)) return;
            string path = savedPath;
            HideSaved(false);
            ShellUI.OpenGallery(path);
        }
    }
}
