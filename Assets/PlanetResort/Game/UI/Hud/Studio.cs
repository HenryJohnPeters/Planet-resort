using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// The Colour Studio: design your own colour schemes. Opened from a building, it dresses that building in
    /// the design straight away, so every tweak shows on the planet as you make it (and on every other
    /// building wearing the same design). Pick a role (walls, trim, roof, accent), then a swatch or the hue,
    /// saturation and brightness sliders; "Inspire me" deals a fresh harmonious scheme with a name to match.
    /// Designs belong to the career, so a house style follows the player to every planet.
    /// </summary>
    public sealed class ColourStudioSheet : HudSheet
    {
        const float PushInterval = 0.12f;

        Placed target;
        int slot = -1, role = 2, mood = -1;
        CustomScheme design, original;
        bool dirty;
        float lastPush;
        Rng rng = new Rng((uint)Environment.TickCount);

        // Widgets (rebuilt by Compose).
        Text nameText, hexText;
        SchemePreview preview;
        readonly List<GameObject> slotRings = new List<GameObject>();
        readonly List<SchemeSwatch> slotSwatches = new List<SchemeSwatch>();
        readonly HudChip[] roleChips = new HudChip[4];
        readonly Image[] roleDots = new Image[4];
        readonly List<GameObject> swatchRings = new List<GameObject>();
        ColourSlider hue, sat, val;
        bool syncing;

        static Hud H => Hud.I;
        static Career C => App.Career;
        public Placed Target => target;
        protected override float LandscapeWidth => 820f;

        /// <summary>
        /// Opens the studio. With a building, it is dressed in the design being edited. 'wantSlot' picks the
        /// design (default: the one the building already wears, else the first free slot).
        /// </summary>
        public void Open(Placed building, int wantSlot = -1)
        {
            Career c = C;
            if (c == null || H == null || H.Session == null) return;
            target = building != null && building.def.tint && !building.def.IsDeco ? building : null;
            GameData data = H.Session.Sim.Data;
            int s = c.SlotOpen(wantSlot) ? wantSlot : -1;
            if (s < 0 && target != null)
            {
                VariantDef v = data.Variants[Mathf.Clamp(target.variant, 0, data.Variants.Length - 1)];
                if (v.custom && c.SchemeReady(v.slot)) s = v.slot;
            }
            if (s < 0) s = c.FreeSlot();
            if (s < 0) s = 0;
            slot = -1; design = null; role = 2;
            // Open first: restyling the building below raises a selection change, which must find the studio open.
            Show();
            if (!Load(s)) { Hide(); return; }
            Refresh();
            if (target != null) FrameTarget();
            c.MarkSeen("studio");
        }

        /// <summary>
        /// Flies to the building being dressed. In portrait the sheet covers the lower part of the screen, so the
        /// camera aims a little below the building to lift it into the clear space above the sheet.
        /// </summary>
        void FrameTarget()
        {
            PlanetCamera cam = H.Session.Camera;
            Vector3 dir = target.dir;
            if (!Landscape && cam.Cam != null)
            {
                Vector3 down = Vector3.ProjectOnPlane(-cam.Cam.transform.up, dir);
                if (down.sqrMagnitude > 1e-4f)
                    dir = (dir * H.Session.Sim.World.Radius + down.normalized * 2.4f).normalized;
            }
            cam.FlyTo(dir, 14f, 0.7f);
        }

        /// <summary>Makes 'slot' the design being edited, designing it first if it is empty.</summary>
        bool Load(int s)
        {
            Career c = C;
            if (!c.SlotOpen(s)) return false;
            Flush();
            slot = s; mood = -1;
            GameData data = H.Session.Sim.Data;
            if (!c.SchemeReady(s))
            {
                // A new design starts from the building's current look, so opening the studio changes nothing
                // until the player does; without a building it starts from a fresh idea.
                CustomScheme fresh;
                if (target != null)
                {
                    fresh = new CustomScheme();
                    fresh.CopyFrom(data.Variants[Mathf.Clamp(target.variant, 0, data.Variants.Length - 1)]);
                    fresh.name = Palettes.Name(ref rng, Palettes.MainHue(fresh));
                }
                else fresh = Palettes.Inspire(ref rng, out mood);
                c.SetScheme(s, fresh);
            }
            design = c.Schemes[s].Clone();
            original = design.Clone();
            if (target != null)
            {
                int vi = data.CustomVariantIndex(s);
                if (target.variant != vi) H.Session.Build.Restyle(target, vi, target.theme);
            }
            return true;
        }

        protected override void OnHide()
        {
            Flush();
            Placed t = target;
            target = null;
            Hud hud = H;
            // Hand back to the building's inspector if it is still the selection.
            if (t != null && hud != null && hud.Session != null && hud.Session.Build.Selected == t && hud.Playing) hud.Inspector.Open(t);
        }

        void OnDestroy() { DisposeSliders(); }

        void DisposeSliders()
        {
            hue?.Dispose(); sat?.Dispose(); val?.Dispose();
            hue = sat = val = null;
        }

        // ------------------------------------------------------------------ layout

        protected override void Compose()
        {
            DisposeSliders();
            slotRings.Clear(); slotSwatches.Clear(); swatchRings.Clear();
            Place(Landscape ? MaxHeight : MaxPortraitHeight);

            RectTransform col = UI.VStack(Panel, "Body", 6f, 0f);
            col.Stretch(20f, 12f, 20f, 14f);

            // Head: disc, title + design name, rename dice, close.
            RectTransform head = UI.HStack(col, "Head", 14f, 0f, TextAnchor.MiddleLeft);
            head.Size(-1f, UITheme.Touch);
            HudKit.IconDisc(head, "palette", 80f, UITheme.Grape, UITheme.White);
            RectTransform titles = UI.VStack(head, "Titles", 0f, 0f, TextAnchor.MiddleLeft);
            LayoutElement tl = titles.Size(-1f, -1f, 1f);
            tl.minWidth = 0f; tl.preferredWidth = 0f;
            UI.Line(titles, "COLOUR STUDIO", UITheme.Tiny, UITheme.Grape, true);
            nameText = UI.Label(titles, "", UITheme.H3, UITheme.Ink, true);
            nameText.BestFit(22);
            nameText.Size(-1f, 52f);
            UIButton dice = UI.IconButton(head, "casino", Rename, ButtonStyle.Light);
            dice.ClickSound = Sfx.Pop;
            UI.IconButton(head, "close", Hide, ButtonStyle.Ghost).ClickSound = null;

            ScrollRect scroll = UI.Scroll(col, "Details", true, out RectTransform list, 10f, 4f);
            LayoutElement sl = scroll.Size(-1f, -1f, -1f, 1f);
            sl.minHeight = 0f;

            // Your designs.
            RectTransform slots = HudStyle.Strip(list, "Slots", 10f);
            Career c = C;
            for (int i = 0; i < Career.MaxStudioSlots; i++)
            {
                int index = i;
                RectTransform cell = UI.Rect("Slot " + (i + 1), slots);
                cell.Size(96f, UITheme.Touch);
                HudKit.Clickable(cell, () => PickSlot(index), Sfx.Toggle);
                Image ring = UI.Image(cell, "Ring", UISprites.Circle, UITheme.Grape);
                ring.rectTransform.Pin(Mid, Mid, Vector2.zero, new Vector2(92f, 92f));
                slotRings.Add(ring.gameObject);
                slotSwatches.Add(new SchemeSwatch(cell));
            }

            // Preview and the four roles.
            RectTransform mid = UI.HStack(list, "Roles", 16f, 0f, TextAnchor.MiddleLeft);
            mid.Size(-1f, 214f);
            RectTransform frame = HudKit.VCard(mid, "Preview", UITheme.Paper, 0f, 0f);
            frame.Size(232f, 210f);
            preview = new SchemePreview(frame);
            RectTransform roles = UI.VStack(mid, "Grid", 10f, 0f, TextAnchor.MiddleCenter);
            LayoutElement rl = roles.Size(-1f, -1f, 1f);
            rl.minWidth = 0f; rl.preferredWidth = 0f;
            for (int r = 0; r < 2; r++)
            {
                RectTransform row = UI.HStack(roles, "Row", 10f, 0f, TextAnchor.MiddleCenter);
                row.Size(-1f, UITheme.Touch);
                for (int k = 0; k < 2; k++)
                {
                    int which = r * 2 + k;
                    HudChip chip = HudChip.Create(row, Palettes.SlotNames[which], null, () => PickRole(which), false, UITheme.Grape, UITheme.Small);
                    chip.Button.ClickSound = Sfx.Tab;
                    LayoutElement cl = chip.Rt.Size(-1f, -1f, 1f);
                    cl.minWidth = 0f;
                    Image dot = UI.Image(chip.Rt, "Colour", UISprites.Circle, Color.white);
                    dot.Size(40f, 40f);
                    dot.transform.SetSiblingIndex(1);
                    roleChips[which] = chip; roleDots[which] = dot;
                }
            }
            hexText = UI.Line(list, "", UITheme.Tiny, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
            hexText.Size(-1f, 36f);

            // Curated swatches.
            // Finger-wide cells with a real gap between them: the strip scrolls, so there is room.
            RectTransform swatches = HudStyle.Strip(list, "Swatches", 8f);
            foreach (string hex in Palettes.Swatches)
            {
                string h = hex;
                RectTransform cell = UI.Rect("Swatch " + hex, swatches);
                cell.Size(96f, UITheme.Touch);
                HudKit.Clickable(cell, () => SetColour(h), Sfx.Toggle);
                Image ring = UI.Image(cell, "Ring", UISprites.Circle, UITheme.Ink);
                ring.rectTransform.Pin(Mid, Mid, Vector2.zero, new Vector2(90f, 90f));
                swatchRings.Add(ring.gameObject);
                Image back = UI.Image(cell, "Edge", UISprites.Circle, UITheme.Sand);
                back.rectTransform.Pin(Mid, Mid, Vector2.zero, new Vector2(76f, 76f));
                Image dot = UI.Image(cell, "Colour", UISprites.Circle, HudKit.ParseHex(hex, Color.white));
                dot.rectTransform.Pin(Mid, Mid, Vector2.zero, new Vector2(70f, 70f));
            }

            // Fine tuning.
            RectTransform tune = HudKit.VCard(list, "Tune", UITheme.Paper, 14f, 16f); // room between the sliders: each touch area stops halfway
            tracksPainted = false;
            hue = new ColourSlider(tune, "Hue", v => OnSlider());
            sat = new ColourSlider(tune, "Colour", v => OnSlider());
            val = new ColourSlider(tune, "Light", v => OnSlider());

            HudKit.Para(list, "Your designs travel with you to every planet. Change one and every building wearing it changes too.", UITheme.Tiny, UITheme.InkSoft, TextAnchor.MiddleCenter);

            // Actions.
            RectTransform actions = UI.HStack(col, "Actions", 10f, 0f, TextAnchor.MiddleCenter);
            actions.Size(-1f, UITheme.Touch);
            UIButton inspire = UI.Button(actions, "Inspire me", "auto_awesome", ButtonStyle.Sun, Inspire);
            inspire.ClickSound = Sfx.Pop;
            inspire.Size(-1f, -1f, 1f);
            UIButton revert = UI.Button(actions, "Revert", "undo", ButtonStyle.Ghost, Revert);
            revert.Size(220f, -1f);
            UIButton done = UI.Button(actions, "Done", "check", ButtonStyle.Primary, Hide);
            done.ClickSound = null;
            done.Size(220f, -1f);
            if (H != null && H.LeftHanded) { done.transform.SetAsFirstSibling(); inspire.transform.SetAsLastSibling(); }
            if (H != null) H.SetTarget("studio", Panel);
        }

        protected override void Refresh()
        {
            if (design == null || nameText == null) return;
            Career c = C;
            nameText.text = string.IsNullOrEmpty(design.name) ? "My colours" : design.name;
            for (int i = 0; i < slotSwatches.Count; i++)
            {
                slotRings[i].SetActive(i == slot);
                if (i == slot) slotSwatches[i].Show(design);
                else if (c.SchemeReady(i)) slotSwatches[i].Show(c.Schemes[i]);
                else slotSwatches[i].Empty(c.SlotOpen(i));
            }
            preview.Set(design);
            for (int r = 0; r < 4; r++)
            {
                roleChips[r].Selected = r == role;
                roleDots[r].color = HudKit.ParseHex(design.Get(r), Color.white);
            }
            string current = Palettes.Normalise(design.Get(role));
            for (int i = 0; i < swatchRings.Count; i++) swatchRings[i].SetActive(Palettes.Swatches[i] == current);
            hexText.text = Palettes.SlotNames[role] + "  ·  " + current + (mood >= 0 ? "  ·  Inspired by " + Palettes.Moods[mood] : "");
            SyncSliders();
        }

        void SyncSliders()
        {
            if (hue == null) return;
            Hsv c = Hsv.FromHex(design.Get(role));
            syncing = true;
            hue.Slider.SetValueWithoutNotify(c.h);
            sat.Slider.SetValueWithoutNotify(c.s);
            val.Slider.SetValueWithoutNotify(c.v);
            syncing = false;
            PaintTracks(c);
        }

        Hsv painted;
        bool tracksPainted;

        void PaintTracks(Hsv c)
        {
            // Each track shows the other two values, so a drag only repaints (and re-uploads) the tracks it changes.
            bool all = !tracksPainted;
            if (all || c.s != painted.s || c.v != painted.v) hue.Paint(t => new Hsv(t, Mathf.Max(0.35f, c.s), Mathf.Max(0.55f, c.v)).ToColor32());
            if (all || c.h != painted.h || c.v != painted.v) sat.Paint(t => new Hsv(c.h, t, Mathf.Max(0.25f, c.v)).ToColor32());
            if (all || c.h != painted.h || c.s != painted.s) val.Paint(t => new Hsv(c.h, c.s, t).ToColor32());
            painted = c; tracksPainted = true;
            Color now = c.ToColor32();
            hue.Dot.color = sat.Dot.color = val.Dot.color = now;
        }

        // ------------------------------------------------------------------ editing

        void PickSlot(int s)
        {
            Career c = C;
            if (!c.SlotOpen(s))
            {
                Audio.Play(Sfx.Deny, 0.6f);
                HudUI.Toast("More studio slots come with Passport stamps.", "local_activity", "Passport", () => HudUI.OpenPassport("stamps"));
                return;
            }
            if (s == slot) return;
            if (Load(s)) Refresh();
        }

        void PickRole(int r)
        {
            role = r;
            Refresh();
        }

        void SetColour(string hex)
        {
            if (design == null) return;
            design.Set(role, Palettes.Normalise(hex));
            mood = -1;
            Changed();
            Haptics.Selection();
        }

        void OnSlider()
        {
            if (syncing || design == null || hue == null) return;
            var c = new Hsv(hue.Slider.value, sat.Slider.value, val.Slider.value);
            design.Set(role, c.ToHex());
            mood = -1;
            dirty = true;
            // Light refresh while dragging: no slider sync (that would fight the finger).
            preview.Set(design);
            roleDots[role].color = c.ToColor32();
            if (slot >= 0 && slot < slotSwatches.Count) slotSwatches[slot].Show(design);
            hexText.text = Palettes.SlotNames[role] + "  ·  " + design.Get(role);
            for (int i = 0; i < swatchRings.Count; i++) swatchRings[i].SetActive(false);
            PaintTracks(c);
        }

        void Rename()
        {
            if (design == null) return;
            design.name = Palettes.Name(ref rng, Palettes.MainHue(design), Palettes.Luminance(Palette.Hex(design.primary)) < 0.2f);
            Changed();
            UITween.Pop(nameText.transform, 1.15f, 0.25f);
        }

        void Inspire()
        {
            if (design == null) return;
            CustomScheme idea = Palettes.Inspire(ref rng, out mood);
            idea.used = true;
            design = idea;
            Changed();
            Haptics.Light();
            if (preview != null) UITween.Pop(preview.Root, 1.08f, 0.3f);
            if (target != null && Effects.Instance != null && H.Session.Planet.IsVisible(target.dir))
                Effects.Instance.Sparkle(H.Session.Planet.SurfacePoint(target.dir, 1.5f), target.dir, 12);
        }

        void Revert()
        {
            if (original == null || design == null) return;
            bool same = true;
            for (int i = 0; i < Palettes.SlotNames.Length; i++) same &= design.Get(i) == original.Get(i);
            if (same) return;
            // It sits between Inspire and Done, so a stray thumb must be able to take it back.
            CustomScheme before = design.Clone();
            int at = slot;
            design = original.Clone();
            mood = -1;
            Changed();
            HudUI.Toast("Back to how it was", "undo", "Undo", () =>
            {
                if (!IsOpen || slot != at) return;
                design = before;
                Changed();
            });
        }

        void Changed()
        {
            dirty = true;
            Refresh();
            Push();
        }

        void Push()
        {
            if (!dirty || design == null || slot < 0 || C == null) return;
            dirty = false;
            lastPush = Time.unscaledTime;
            C.SetScheme(slot, design);
        }

        /// <summary>Writes any pending edit through, so the planet catches up.</summary>
        void Flush() { if (dirty) Push(); }

        void Update()
        {
            // Slider drags are pushed a few times a second: rebuilding every wearer each frame would stutter.
            if (dirty && Time.unscaledTime - lastPush >= PushInterval) Push();
            // The building might have been demolished (or undone away) underneath us.
            if (target != null && H != null && H.Session != null && H.Session.Sim.World.Get(target.uid) != target) target = null;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
    }

    /// <summary>A small round swatch showing a scheme's roof, walls and accent (the same look as the scheme pickers).</summary>
    public sealed class SchemeSwatch
    {
        readonly Image roof, wall, accent;
        readonly Text icon;

        public SchemeSwatch(RectTransform cell, float size = 80f)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f);
            roof = UI.Image(cell, "Roof", UISprites.Circle, UITheme.Sand);
            roof.rectTransform.Pin(mid, mid, Vector2.zero, new Vector2(size, size));
            wall = UI.Image(cell, "Primary", UISprites.Circle, UITheme.Cream);
            wall.rectTransform.Pin(mid, mid, new Vector2(0f, -size * 0.09f), new Vector2(size * 0.72f, size * 0.72f));
            accent = UI.Image(cell, "Accent", UISprites.Circle, UITheme.Sun);
            accent.rectTransform.Pin(mid, mid, new Vector2(size * 0.27f, -size * 0.27f), new Vector2(size * 0.35f, size * 0.35f));
            icon = UI.Icon(cell, "add", 44, UITheme.InkSoft);
            icon.rectTransform.Pin(mid, mid, Vector2.zero, new Vector2(48f, 48f));
            icon.gameObject.SetActive(false);
        }

        public void Show(CustomScheme s) => Show(s.roof, s.primary, s.accent);

        public void Show(VariantDef v) => Show(v.roof, v.primary, v.accent);

        void Show(string roofHex, string wallHex, string accentHex)
        {
            roof.color = HudKit.ParseHex(roofHex, UITheme.Coral);
            wall.color = HudKit.ParseHex(wallHex, UITheme.Cream);
            accent.color = HudKit.ParseHex(accentHex, UITheme.Sun);
            wall.gameObject.SetActive(true); accent.gameObject.SetActive(true);
            icon.gameObject.SetActive(false);
        }

        /// <summary>An empty slot: a "+" if it can be designed, a padlock if it is still locked.</summary>
        public void Empty(bool open)
        {
            roof.color = open ? UITheme.Sand : UITheme.WithAlpha(UITheme.Night, 0.5f);
            wall.gameObject.SetActive(false); accent.gameObject.SetActive(false);
            icon.gameObject.SetActive(true);
            icon.SetIcon(open ? "add" : "lock");
            icon.color = open ? UITheme.InkSoft : UITheme.White;
        }
    }

    /// <summary>A flat little seaside house painted in a scheme, so a design can be judged at a glance.</summary>
    public sealed class SchemePreview
    {
        public readonly RectTransform Root;
        readonly Image body, roof, awning, door, windowL, windowR, flag;

        public SchemePreview(Transform parent)
        {
            Root = UI.Rect("House", parent);
            Root.Stretch();
            HudKit.Ignore(Root);
            Vector2 a = new Vector2(0.5f, 0f);
            Image sky = UI.Image(Root, "Sky", UISprites.Rounded(UITheme.RadiusSmall), UITheme.WithAlpha(UITheme.Sky, 0.18f));
            sky.type = Image.Type.Sliced;
            sky.rectTransform.Stretch(6f, 6f, 6f, 6f);
            Image ground = UI.Image(Root, "Ground", UISprites.Rounded(12), UITheme.Hex("#EBD9A8"));
            ground.type = Image.Type.Sliced;
            ground.rectTransform.Pin(a, a, new Vector2(0f, 12f), new Vector2(206f, 24f));
            Image pole = UI.Image(Root, "Pole", UISprites.White, UITheme.Ink);
            pole.rectTransform.Pin(a, a, new Vector2(58f, 150f), new Vector2(5f, 44f));
            flag = UI.Image(Root, "Flag", UISprites.Rounded(4), Color.white);
            flag.type = Image.Type.Sliced;
            flag.rectTransform.Pin(a, new Vector2(0f, 0f), new Vector2(60f, 176f), new Vector2(30f, 18f));
            body = UI.Image(Root, "Walls", UISprites.Rounded(10), Color.white);
            body.type = Image.Type.Sliced;
            body.rectTransform.Pin(a, a, new Vector2(0f, 22f), new Vector2(150f, 100f));
            roof = UI.Image(Root, "Roof", UISprites.Rounded(18), Color.white);
            roof.type = Image.Type.Sliced;
            roof.rectTransform.Pin(a, a, new Vector2(0f, 116f), new Vector2(184f, 46f));
            awning = UI.Image(Root, "Trim", UISprites.Rounded(6), Color.white);
            awning.type = Image.Type.Sliced;
            awning.rectTransform.Pin(a, a, new Vector2(0f, 104f), new Vector2(158f, 16f));
            door = UI.Image(Root, "Door", UISprites.Rounded(10), Color.white);
            door.type = Image.Type.Sliced;
            door.rectTransform.Pin(a, a, new Vector2(0f, 22f), new Vector2(38f, 58f));
            windowL = UI.Image(Root, "Window", UISprites.Circle, Color.white);
            windowL.rectTransform.Pin(a, a, new Vector2(-46f, 54f), new Vector2(32f, 32f));
            windowR = UI.Image(Root, "Window", UISprites.Circle, Color.white);
            windowR.rectTransform.Pin(a, a, new Vector2(46f, 54f), new Vector2(32f, 32f));
        }

        public void Set(CustomScheme s)
        {
            if (s == null) return;
            body.color = HudKit.ParseHex(s.primary, UITheme.Cream);
            roof.color = HudKit.ParseHex(s.roof, UITheme.Coral);
            awning.color = door.color = HudKit.ParseHex(s.secondary, UITheme.Teal);
            windowL.color = windowR.color = flag.color = HudKit.ParseHex(s.accent, UITheme.Sun);
        }
    }

    /// <summary>A labelled slider whose track shows the colours it will produce (hue rainbow, grey to vivid, dark to light).</summary>
    public sealed class ColourSlider
    {
        const int Steps = 64;
        public readonly Slider Slider;
        public readonly Image Dot;
        readonly Texture2D tex;
        readonly Color32[] pixels = new Color32[Steps];

        public ColourSlider(Transform parent, string label, Action<float> onChange)
        {
            RectTransform row = UI.HStack(parent, label, 12f, 0f, TextAnchor.MiddleLeft);
            row.Size(-1f, 76f);
            Text l = UI.Line(row, label, UITheme.Tiny, UITheme.InkSoft, true);
            l.Size(124f, 76f);
            Slider = UI.Slider(row, 0f, 1f, 0f, onChange, Color.clear);
            LayoutElement le = Slider.Size(-1f, 76f, 1f);
            le.minWidth = 0f; le.preferredWidth = 0f;

            // Replace the plain track with a masked gradient strip and hide the fill.
            Transform trackT = Slider.transform.Find("Track");
            Image track = trackT != null ? trackT.GetComponent<Image>() : null;
            tex = new Texture2D(Steps, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Studio " + label };
            if (track != null)
            {
                track.color = Color.white;
                track.rectTransform.sizeDelta = new Vector2(-40f, 34f);
                track.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var go = new GameObject("Gradient", typeof(RectTransform));
                var rt = (RectTransform)go.transform;
                rt.SetParent(track.transform, false);
                rt.Stretch();
                RawImage img = go.AddComponent<RawImage>();
                img.texture = tex;
                img.raycastTarget = false;
            }
            if (Slider.fillRect != null)
            {
                Image fill = Slider.fillRect.GetComponent<Image>();
                if (fill != null) fill.enabled = false;
            }
            Transform dot = Slider.handleRect != null ? Slider.handleRect.Find("Dot") : null;
            Dot = dot != null ? dot.GetComponent<Image>() : null;
            if (Dot == null && Slider.handleRect != null) Dot = Slider.handleRect.GetComponent<Image>();
        }

        public void Paint(Func<float, Color32> at)
        {
            for (int i = 0; i < Steps; i++) pixels[i] = at(i / (float)(Steps - 1));
            tex.SetPixels32(pixels);
            tex.Apply(false);
        }

        public void Dispose() { if (tex != null) UnityEngine.Object.Destroy(tex); }
    }
}
