using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Colour-scheme swatches and theme chips, shared by the placement toolbar and the building inspector.</summary>
    public static class HudStyle
    {
        /// <summary>
        /// Fills 'content' with one swatch per colour scheme: the player's own Colour Studio designs first, then
        /// everything they can use, then the ones still to unlock (stamp or pack) as a teaser. 'create', if
        /// given, adds a leading "design your own" cell. Returns a setter that moves the selection ring.
        /// </summary>
        public static Action<int> VariantRow(RectTransform content, GameData data, int selected, bool onDark, Action<int> pick, Action create = null)
        {
            var rings = new Dictionary<int, GameObject>();
            Career career = App.Career;
            if (create != null)
            {
                RectTransform cell = UI.Rect("Design", content);
                cell.Size(96f, UITheme.Touch);
                HudKit.Clickable(cell, create, Sfx.Open);
                Image disc = UI.Image(cell, "Disc", UISprites.Circle, UITheme.Grape);
                disc.rectTransform.Pin(Mid, Mid, Vector2.zero, new Vector2(80f, 80f));
                Text brush = UI.Icon(cell, "brush", 40, UITheme.White);
                brush.rectTransform.Pin(Mid, Mid, new Vector2(-4f, 2f), new Vector2(44f, 44f));
                Image plus = UI.Image(cell, "Plus", UISprites.Circle, UITheme.Sun);
                plus.rectTransform.Pin(Mid, Mid, new Vector2(26f, -26f), new Vector2(34f, 34f));
                Text p = UI.Icon(plus.transform, "add", 28, UITheme.Ink);
                p.rectTransform.Stretch();
            }

            var order = new List<int>();
            for (int i = data.AuthoredVariants; i < data.Variants.Length; i++)
            {
                VariantDef v = data.Variants[i];
                if (Looks.VariantLock(v) == Looks.Lock.None || i == selected) order.Add(i);
            }
            int authored = Mathf.Min(data.AuthoredVariants, data.Variants.Length);
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < authored; i++)
                {
                    Looks.Lock lk = Looks.VariantLock(data.Variants[i]);
                    int rank = lk == Looks.Lock.None ? 0 : lk == Looks.Lock.Stamp ? 1 : 2;
                    if (rank == pass) order.Add(i);
                }

            foreach (int i in order)
            {
                VariantDef v = data.Variants[i];
                int index = i;
                RectTransform cell = UI.Rect("Swatch " + v.id, content);
                cell.Size(96f, UITheme.Touch);
                Image ring = UI.Image(cell, "Ring", UISprites.Circle, onDark ? UITheme.White : UITheme.Ink);
                ring.rectTransform.Pin(Mid, Mid, Vector2.zero, new Vector2(92f, 92f));
                ring.gameObject.SetActive(i == selected);
                rings[i] = ring.gameObject;
                Image roof = UI.Image(cell, "Roof", UISprites.Circle, HudKit.ParseHex(v.roof, UITheme.Coral));
                roof.rectTransform.Pin(Mid, Mid, Vector2.zero, new Vector2(80f, 80f));
                Image wall = UI.Image(cell, "Primary", UISprites.Circle, HudKit.ParseHex(v.primary, UITheme.Cream));
                wall.rectTransform.Pin(Mid, Mid, new Vector2(0f, -7f), new Vector2(58f, 58f));
                Image accent = UI.Image(cell, "Accent", UISprites.Circle, HudKit.ParseHex(v.accent, UITheme.Teal));
                accent.rectTransform.Pin(Mid, Mid, new Vector2(22f, -22f), new Vector2(28f, 28f));

                Looks.Lock lk = Looks.VariantLock(v);
                if (v.custom)
                {
                    // The player's own: a little brush badge.
                    Image mark = UI.Image(cell, "Mine", UISprites.Circle, UITheme.Grape);
                    mark.rectTransform.Pin(Mid, Mid, new Vector2(-28f, 28f), new Vector2(32f, 32f));
                    Text m = UI.Icon(mark.transform, "brush", 22, UITheme.White);
                    m.rectTransform.Stretch();
                }
                else if (lk != Looks.Lock.None)
                {
                    Image veil = UI.Image(cell, "Locked", UISprites.Circle, UITheme.WithAlpha(UITheme.Night, 0.62f));
                    veil.rectTransform.Pin(Mid, Mid, Vector2.zero, new Vector2(80f, 80f));
                    bool firstClassOnly = lk == Looks.Lock.Pack && v.pack == FirstClass.Pack;
                    Text l = UI.Icon(cell, lk == Looks.Lock.Stamp ? "local_activity" : firstClassOnly ? "workspace_premium" : "lock", 40, firstClassOnly ? FirstClassUi.Gold : UITheme.White);
                    l.rectTransform.Pin(Mid, Mid, Vector2.zero, new Vector2(40f, 40f));
                }
                GameObject dot = null;
                if (Looks.IsNew(v))
                {
                    Image d = UI.Image(cell, "New", UISprites.Circle, UITheme.Coral);
                    d.rectTransform.Pin(Mid, Mid, new Vector2(30f, 30f), new Vector2(22f, 22f));
                    dot = d.gameObject;
                }

                HudKit.Clickable(cell, () =>
                {
                    switch (Looks.VariantLock(v))
                    {
                        case Looks.Lock.Pack: Looks.OpenPack(v.pack, v.name); return;
                        case Looks.Lock.Stamp: Looks.ExplainStamp(v.earn, v.name + " colours"); return;
                        case Looks.Lock.Empty: return;
                    }
                    if (career != null && !string.IsNullOrEmpty(v.earn)) career.MarkSeen(Looks.SeenKey(v));
                    if (dot != null) dot.SetActive(false);
                    pick(index);
                });
            }
            return sel => { foreach (KeyValuePair<int, GameObject> kv in rings) if (kv.Value != null) kv.Value.SetActive(kv.Key == sel); };
        }

        /// <summary>Fills 'content' with one chip per architectural theme. Returns a setter for the selected chip.</summary>
        public static Action<int> ThemeRow(RectTransform content, ResortSim sim, int selected, bool onDark, Action<int> pick)
        {
            var chips = new List<HudChip>();
            ThemeDef[] themes = sim.Data.Themes;
            Career career = App.Career;
            for (int i = 0; i < themes.Length; i++)
            {
                ThemeDef t = themes[i];
                int index = i;
                Looks.Lock lk = Looks.ThemeLock(t, sim);
                string label = lk == Looks.Lock.Pack ? t.name + "  ·  " + Looks.PackWord(t.pack) : lk == Looks.Lock.Level ? t.name + "  ·  Level " + t.unlock : lk == Looks.Lock.Stamp ? t.name + "  ·  Stamp" : t.name;
                GameObject dot = null;
                HudChip chip = HudChip.Create(content, label, null, () =>
                {
                    switch (Looks.ThemeLock(t, sim))
                    {
                        case Looks.Lock.Pack: Looks.OpenPack(t.pack, t.name); return;
                        case Looks.Lock.Level:
                            Audio.Play(Sfx.Deny, 0.6f);
                            HudUI.Toast(t.name + " unlocks at level " + t.unlock, "lock");
                            return;
                        case Looks.Lock.Stamp: Looks.ExplainStamp(t.earn, "the " + t.name + " theme"); return;
                    }
                    if (career != null && !string.IsNullOrEmpty(t.earn)) career.MarkSeen(Looks.SeenKey(t));
                    if (dot != null) dot.SetActive(false);
                    pick(index);
                }, onDark, onDark ? UITheme.Sun : UITheme.Ink);
                if (lk != Looks.Lock.None) chip.SetLocked(true);
                if (Looks.IsNew(t)) dot = NewDot(chip.Rt);
                chip.Selected = i == selected;
                chips.Add(chip);
            }
            return sel => { for (int i = 0; i < chips.Count; i++) if (chips[i].Rt != null) chips[i].Selected = i == sel; };
        }

        /// <summary>The little coral "new" dot on a chip's corner.</summary>
        public static GameObject NewDot(RectTransform chip)
        {
            Image d = UI.Image(chip, "New", UISprites.Circle, UITheme.Coral);
            HudKit.Ignore(d);
            d.rectTransform.Pin(new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-12f, -20f), new Vector2(22f, 22f));
            return d.gameObject;
        }

        /// <summary>A horizontal scroller one touch-row tall.</summary>
        public static RectTransform Strip(Transform parent, string name, float spacing = 6f)
        {
            ScrollRect s = UI.Scroll(parent, name, false, out RectTransform content, spacing, 0f);
            s.Size(-1f, UITheme.Touch);
            return content;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
    }

    /// <summary>
    /// The contextual toolbar that replaces the bottom bar while a construction tool is active:
    /// placing/moving a building, drawing paths, landscaping or bulldozing.
    /// </summary>
    public sealed class ToolBars : HudPart
    {
        static readonly Color Blocked = new Color(1f, 0.56f, 0.5f);
        const string PlaceHint = "Drag it into place  ·  tap it to build  ·  drag the ring to turn it  ·  drag elsewhere to look around";
        const string DecoHint = "Tap the ground to plant one";
        const string MoveHint = "Drag it to its new home  ·  tap it to set it down  ·  drag the ring to turn it";

        RectTransform stack;
        GameObject panel;
        string key;

        // Place / move
        Text status;
        HudCostButton confirm;
        UIButton snap;
        Action<int> selectVariant, selectTheme;
        PlaceIssue lastIssue = (PlaceIssue)(-1);
        bool lastCan, lastCanSet;

        // Path
        Text pathReadout;
        GameObject pathCoin;
        readonly List<HudChip> pathChips = new List<HudChip>();
        int lastPathCost = -1, lastPathLen = -1, lastPathStyle = -1;

        // Terrain
        readonly List<HudToolButton> brushButtons = new List<HudToolButton>();
        readonly List<GameObject> biomeRings = new List<GameObject>();
        GameObject biomeRow, sculptHint;

        static readonly BrushMode[] Brushes = { BrushMode.Raise, BrushMode.Lower, BrushMode.Smooth, BrushMode.Flatten, BrushMode.Paint, BrushMode.Erase };
        static readonly string[] BrushNames = { "Raise", "Lower", "Smooth", "Flatten", "Paint", "Erase" };
        static readonly string[] BrushIcons = { "vertical_align_top", "vertical_align_bottom", "blur_on", "horizontal_rule", "brush", "auto_fix_normal" };
        static readonly byte[] Biomes = { Biome.Beach, Biome.Meadow, Biome.Forest, Biome.Dry, Biome.Rock, Biome.Snow, Biome.Exotic };
        static readonly string[] BiomeNames = { "Sand", "Meadow", "Forest", "Scrub", "Rock", "Snow", "Exotic" };

        public void BuildView(RectTransform bottomStack)
        {
            stack = bottomStack;
            panel = null; key = null;
        }

        protected override void OnBind()
        {
            session.Build.PreviewChanged += OnPreview;
            Refresh();
        }

        protected override void OnUnbind()
        {
            if (session.Build != null) session.Build.PreviewChanged -= OnPreview;
            Clear();
        }

        void Clear()
        {
            HudKit.Kill(panel);
            panel = null; key = null;
            status = null; confirm = null; snap = null; selectVariant = selectTheme = null;
            pathReadout = null; pathCoin = null; pathChips.Clear();
            brushButtons.Clear(); biomeRings.Clear(); biomeRow = null; sculptHint = null;
        }

        /// <summary>Shows the toolbar for the controller's current mode, rebuilding only when the tool or item changed.</summary>
        public void Refresh()
        {
            if (stack == null) return;
            BuildController b = session != null ? session.Build : null;
            BuildMode mode = b != null ? b.Mode : BuildMode.None;
            string want = mode == BuildMode.None ? null
                : mode == BuildMode.Place || mode == BuildMode.Move ? mode + ":" + (b.Def != null ? b.Def.id : "") + (hud.LeftHanded ? "L" : "R")
                : mode.ToString();
            if (want != key)
            {
                Clear();
                key = want;
                if (want != null)
                {
                    RectTransform p = HudKit.VCard(stack, "Toolbar", HudKit.GlassStrong, 18f, 6f, UITheme.Radius);
                    panel = p.gameObject;
                    switch (mode)
                    {
                        case BuildMode.Place:
                        case BuildMode.Move: BuildPlacement(p, b); break;
                        case BuildMode.Path: BuildPath(p, b); break;
                        case BuildMode.Sculpt: BuildSculpt(p, b); break;
                        case BuildMode.Bulldoze: BuildBulldoze(p); break;
                    }
                    UITween.Pop(p, 0.96f, 0.2f);
                }
            }
            Sync();
        }

        void OnPreview() { Sync(); }

        public override void Tick() { Sync(); } // money moves, so affordability can change without a preview event

        void Sync()
        {
            if (panel == null || session == null) return;
            BuildController b = session.Build;
            switch (b.Mode)
            {
                case BuildMode.Place:
                case BuildMode.Move: SyncPlacement(b); break;
                case BuildMode.Path: SyncPath(b); break;
                case BuildMode.Sculpt: SyncSculpt(b); break;
            }
        }

        // ------------------------------------------------------------------ shared bits

        UIButton DoneButton(Transform row, string label = "Done")
        {
            UIButton done = UI.Button(row, label, "check", ButtonStyle.Secondary, () => { if (session != null) session.Build.Cancel(); });
            done.ClickSound = null; // Cancel plays the back sound
            done.Size(220f, -1f);
            hud.SetTarget("tool.done", (RectTransform)done.transform);
            return done;
        }

        RectTransform Head(Transform parent, string icon, Color discColor, string title, out RectTransform right)
        {
            RectTransform head = UI.HStack(parent, "Head", 14f, 0f, TextAnchor.MiddleLeft);
            head.Size(-1f, 76f);
            HudKit.IconDisc(head, icon, 64f, discColor);
            HudKit.Title(head, title, UITheme.Body, 60f, UITheme.White);
            right = UI.HStack(head, "Right", 8f, 0f, TextAnchor.MiddleRight);
            return head;
        }

        Text Hint(Transform parent, string text)
        {
            Text t = UI.Label(parent, text, UITheme.Tiny, HudKit.WhiteSoft);
            t.BestFit(18);
            t.Size(-1f, 62f);
            return t;
        }

        static void Arrange(params Transform[] order)
        {
            for (int i = 0; i < order.Length; i++) order[i].SetSiblingIndex(i);
        }

        /// <summary>Puts the confirming control under the dominant thumb.</summary>
        void Mirror(RectTransform row)
        {
            if (!hud.LeftHanded) return;
            int n = row.childCount;
            for (int i = 0; i < n; i++) row.GetChild(n - 1).SetSiblingIndex(i);
        }

        // ------------------------------------------------------------------ place / move

        void BuildPlacement(RectTransform p, BuildController b)
        {
            BuildingDef def = b.Def;
            bool moving = b.Mode == BuildMode.Move;
            Head(p, UITheme.CategoryIcon(def.cat), UITheme.CategoryColor(def.cat), moving ? "Moving " + def.name : def.name, out RectTransform right);
            if (!moving && !sim.Sandbox) HudKit.Money(right, def.cost, UITheme.Body, UITheme.White);

            status = Hint(p, "");
            lastIssue = (PlaceIssue)(-1); lastCanSet = false;

            if (!moving && def.tint)
            {
                if (sim.Data.Variants.Length > 1)
                {
                    RectTransform swatches = HudStyle.Strip(p, "Colours", 2f);
                    selectVariant = HudStyle.VariantRow(swatches, sim.Data, b.Variant, true, i => { b.SetVariant(i); if (selectVariant != null) selectVariant(b.Variant); });
                }
                if (sim.Data.Themes.Length > 1)
                {
                    RectTransform themes = HudStyle.Strip(p, "Themes", 8f);
                    selectTheme = HudStyle.ThemeRow(themes, sim, b.Theme, true, i => { b.SetTheme(i); if (selectTheme != null) selectTheme(b.Theme); });
                }
            }

            RectTransform row = UI.HStack(p, "Actions", 10f, 0f, TextAnchor.MiddleLeft);
            row.Size(-1f, UITheme.Touch);
            UIButton left = UI.IconButton(row, "rotate_left", () => b.RotateBy(-15f), ButtonStyle.Light);
            UIButton rightBtn = UI.IconButton(row, "rotate_right", () => b.RotateBy(15f), ButtonStyle.Light);
            left.ClickSound = null; rightBtn.ClickSound = null; // the controller ticks as it turns
            snap = UI.IconButton(row, "grid_on", ToggleSnap, ButtonStyle.Light);
            snap.ClickSound = Sfx.Toggle;
            UIButton cancel = UI.Button(row, moving ? "Cancel" : "Done", null, ButtonStyle.Dark, () => b.Cancel());
            cancel.ClickSound = null;
            cancel.Size(172f, -1f);
            confirm = HudCostButton.Create(row, moving ? "Move here" : "Build", null, ButtonStyle.Primary, () => b.Confirm());
            confirm.Button.ClickSound = null; // placing has its own satisfying thunk
            LayoutElement cl = confirm.Button.Size(-1f, -1f, 1f);
            cl.minWidth = 200f;
            confirm.SetCost(moving || sim.Sandbox ? 0 : def.cost);
            // The confirming control goes under the dominant thumb; rotate-left always stays left of rotate-right.
            if (hud.LeftHanded) Arrange(confirm.Button.transform, cancel.transform, snap.transform, left.transform, rightBtn.transform);

            hud.SetTarget("place.confirm", (RectTransform)confirm.Button.transform);
            hud.SetTarget("tool.done", (RectTransform)cancel.transform);
            PaintSnap(b.Snap);
        }

        void ToggleSnap()
        {
            if (session == null) return;
            session.Build.SetSnap(!session.Build.Snap);
            PaintSnap(session.Build.Snap);
            HudUI.Toast(session.Build.Snap ? "Snapping on: buildings line up with neighbours and paths" : "Snapping off: place things exactly where you like", session.Build.Snap ? "grid_on" : "grid_off");
        }

        void PaintSnap(bool on)
        {
            if (snap == null) return;
            snap.SetStyle(on ? ButtonStyle.Sun : ButtonStyle.Light);
            snap.SetIcon(on ? "grid_on" : "grid_off");
        }

        void SyncPlacement(BuildController b)
        {
            if (status == null || b.Def == null) return;
            PlaceIssue issue = b.Preview.issue;
            if (issue != lastIssue)
            {
                lastIssue = issue;
                if (issue != PlaceIssue.None)
                {
                    status.text = PlacementResult.Describe(issue);
                    status.color = Blocked;
                }
                else
                {
                    status.text = b.Mode == BuildMode.Move ? MoveHint : b.Def.IsDeco ? DecoHint : PlaceHint;
                    status.color = HudKit.WhiteSoft;
                }
            }
            bool can = b.CanConfirm;
            if (!lastCanSet || can != lastCan)
            {
                lastCanSet = true; lastCan = can;
                confirm.Interactable = can;
            }
        }

        // ------------------------------------------------------------------ paths

        void BuildPath(RectTransform p, BuildController b)
        {
            Head(p, "route", UITheme.Hex("#C9A26B"), "Paths", out RectTransform right);
            pathCoin = HudKit.Coin(right, 34f).gameObject;
            pathReadout = UI.Line(right, "", UITheme.Small, UITheme.White, true, TextAnchor.MiddleRight);
            Hint(p, "Draw with one finger  ·  two fingers move the view");

            RectTransform row = UI.HStack(p, "Actions", 10f, 0f, TextAnchor.MiddleLeft);
            row.Size(-1f, UITheme.Touch);
            ScrollRect scroll = UI.Scroll(row, "Styles", false, out RectTransform content, 8f, 0f);
            LayoutElement sl = scroll.Size(-1f, UITheme.Touch, 1f);
            sl.minWidth = 0f; sl.preferredWidth = 0f;
            PathStyleDef[] styles = sim.Data.Paths;
            pathChips.Clear();
            for (int i = 0; i < styles.Length; i++)
            {
                PathStyleDef s = styles[i];
                int index = i;
                Looks.Lock lk = Looks.PathLock(s, sim);
                bool locked = lk != Looks.Lock.None;
                string label = lk == Looks.Lock.Level ? s.name + "  ·  Level " + s.unlock : lk == Looks.Lock.Stamp ? s.name + "  ·  Stamp" : s.name;
                GameObject dot = null;
                HudChip chip = HudChip.Create(content, label, null, () =>
                {
                    switch (Looks.PathLock(s, sim))
                    {
                        case Looks.Lock.Level:
                            Audio.Play(Sfx.Deny, 0.6f);
                            HudUI.Toast(s.name + " unlocks at level " + s.unlock, "lock");
                            return;
                        case Looks.Lock.Stamp: Looks.ExplainStamp(s.earn, "the " + s.name); return;
                    }
                    if (App.Career != null && !string.IsNullOrEmpty(s.earn)) App.Career.MarkSeen(Looks.SeenKey(s));
                    if (dot != null) dot.SetActive(false);
                    b.BeginPath(index);
                }, true, UITheme.Sun);
                if (Looks.IsNew(s)) dot = HudStyle.NewDot(chip.Rt);
                if (locked) chip.SetLocked(true);
                else
                {
                    Image swatch = UI.Image(chip.Rt, "Colour", UISprites.Circle, HudKit.ParseHex(s.color, UITheme.Sand));
                    swatch.Size(34f, 34f);
                    swatch.transform.SetSiblingIndex(1);
                }
                pathChips.Add(chip);
            }
            DoneButton(row);
            Mirror(row);
            lastPathCost = lastPathLen = lastPathStyle = -1;
        }

        void SyncPath(BuildController b)
        {
            if (pathReadout == null) return;
            int len = Mathf.RoundToInt(b.PathLength), cost = b.PathCost, style = b.PathStyle;
            if (style != lastPathStyle)
            {
                for (int i = 0; i < pathChips.Count; i++) pathChips[i].Selected = i == style;
            }
            if (len == lastPathLen && cost == lastPathCost && style == lastPathStyle) return;
            lastPathLen = len; lastPathCost = cost; lastPathStyle = style;
            PathStyleDef def = sim.World.Paths.Style(style);
            if (len > 0)
            {
                pathReadout.text = len + " long  ·  " + Economy.Format(cost);
                pathReadout.color = sim.Economy.CanAfford(cost) ? UITheme.White : Blocked;
            }
            else
            {
                pathReadout.text = (def != null ? def.cost : 0) + " per step";
                pathReadout.color = HudKit.WhiteSoft;
            }
            bool showCoin = !sim.Sandbox;
            if (pathCoin.activeSelf != showCoin) pathCoin.SetActive(showCoin);
        }

        // ------------------------------------------------------------------ terrain

        void BuildSculpt(RectTransform p, BuildController b)
        {
            RectTransform brushes = UI.HStack(p, "Brushes", 2f, 0f, TextAnchor.MiddleCenter);
            brushButtons.Clear();
            for (int i = 0; i < Brushes.Length; i++)
            {
                BrushMode mode = Brushes[i];
                brushButtons.Add(HudToolButton.Create(brushes, BrushIcons[i], BrushNames[i], () => b.BeginSculpt(mode), true, 108f));
            }

            // How to use it, in the space the biome swatches take while painting.
            Text how = Hint(p, "Tap or drag across the land to shape it  ·  two fingers move the view");
            how.Size(-1f, UITheme.Touch);
            sculptHint = how.gameObject;

            RectTransform swatches = HudStyle.Strip(p, "Biomes", 2f);
            biomeRow = swatches.parent.parent.gameObject;
            biomeRings.Clear();
            PlanetDef planet = sim.Planet;
            string[] hex = { planet.beach, planet.meadow, planet.forest, planet.dry, planet.rock, planet.snow, planet.exotic };
            Color32[] fallback =
            {
                new Color32(244, 226, 170, 255), new Color32(134, 199, 92, 255), new Color32(84, 160, 88, 255), new Color32(222, 190, 120, 255),
                new Color32(150, 140, 135, 255), new Color32(245, 248, 255, 255), new Color32(214, 120, 200, 255)
            };
            Vector2 mid = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < Biomes.Length; i++)
            {
                byte biome = Biomes[i];
                RectTransform cell = UI.Rect("Biome " + BiomeNames[i], swatches);
                cell.Size(124f, UITheme.Touch);
                HudKit.Clickable(cell, () => { b.PaintBiome = biome; SyncSculpt(b); });
                Image ring = UI.Image(cell, "Ring", UISprites.Circle, UITheme.White);
                ring.rectTransform.Pin(mid, mid, new Vector2(0f, 14f), new Vector2(72f, 72f));
                biomeRings.Add(ring.gameObject);
                Image dot = UI.Image(cell, "Colour", UISprites.Circle, HudKit.ParseHex(hex[i], fallback[i]));
                dot.rectTransform.Pin(mid, mid, new Vector2(0f, 14f), new Vector2(60f, 60f));
                Text name = UI.Line(cell, BiomeNames[i], UITheme.Tiny, UITheme.White, true, TextAnchor.MiddleCenter);
                name.rectTransform.Pin(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(124f, 30f));
            }

            RectTransform row = UI.HStack(p, "Actions", 10f, 0f, TextAnchor.MiddleLeft);
            row.Size(-1f, UITheme.Touch);
            RectTransform size = UI.HStack(row, "Size", 6f, 0f, TextAnchor.MiddleLeft);
            LayoutElement zl = size.Size(-1f, UITheme.Touch, 1f);
            zl.minWidth = 0f; zl.preferredWidth = 0f;
            Image small = UI.Image(size, "Small", UISprites.Ring, HudKit.WhiteSoft);
            small.Size(30f, 30f);
            Slider slider = UI.Slider(size, 1.2f, 5f, Mathf.Clamp(b.BrushRadius, 1.2f, 5f), v => b.BrushRadius = v, UITheme.Sun);
            LayoutElement le = slider.Size(-1f, 72f, 1f);
            le.minWidth = 0f; le.preferredWidth = 0f;
            Image big = UI.Image(size, "Big", UISprites.Ring, HudKit.WhiteSoft);
            big.Size(56f, 56f);
            DoneButton(row);
            Mirror(row);
        }

        void SyncSculpt(BuildController b)
        {
            for (int i = 0; i < brushButtons.Count; i++) brushButtons[i].Selected = Brushes[i] == b.Brush;
            bool paint = b.Brush == BrushMode.Paint;
            if (biomeRow != null && biomeRow.activeSelf != paint) biomeRow.SetActive(paint);
            if (sculptHint != null && sculptHint.activeSelf == paint) sculptHint.SetActive(!paint);
            for (int i = 0; i < biomeRings.Count; i++)
            {
                bool on = Biomes[i] == b.PaintBiome;
                if (biomeRings[i].activeSelf != on) biomeRings[i].SetActive(on);
            }
        }

        // ------------------------------------------------------------------ bulldoze

        void BuildBulldoze(RectTransform p)
        {
            RectTransform row = UI.HStack(p, "Actions", 14f, 0f, TextAnchor.MiddleLeft);
            row.Size(-1f, UITheme.Touch);
            RectTransform info = UI.HStack(row, "Info", 14f, 0f, TextAnchor.MiddleLeft);
            LayoutElement il = info.Size(-1f, UITheme.Touch, 1f);
            il.minWidth = 0f; il.preferredWidth = 0f;
            HudKit.IconDisc(info, "delete", 64f, UITheme.Danger);
            Text t = UI.Label(info, "Tap a building or path to remove it  ·  drag across plants to clear them", UITheme.Small, UITheme.White);
            t.BestFit(20);
            LayoutElement tl = t.Size(-1f, 84f, 1f);
            tl.minWidth = 0f; tl.preferredWidth = 0f;
            DoneButton(row);
            Mirror(row);
        }
    }
}
