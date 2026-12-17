using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// The build catalogue: category tabs across the top and a grid of cards with 3D portraits. Portrait
    /// shows two rows that scroll sideways; landscape docks to the side and scrolls vertically.
    /// Tap a card to start placing it; hold it (or tap the little "i") for the details. The first tab, "Local",
    /// gathers the planet's own specialities, which no other planet sells; elsewhere they carry an "Only here" tag.
    /// </summary>
    public sealed class BuildMenuSheet : HudSheet
    {
        static readonly string[] Order = { "port", "stay", "food", "pool", "spa", "shop", "night", "ride", "future", "landmark", "deco", "nature" };
        const string SeenKey = "pr.hud.seen";
        /// <summary>The tab of this planet's local specialities (they also appear under their own category).</summary>
        public const string LocalTab = "local";

        readonly List<string> categories = new List<string>();
        readonly Dictionary<string, HudChip> tabs = new Dictionary<string, HudChip>();
        readonly Dictionary<string, GameObject> tabDots = new Dictionary<string, GameObject>();
        readonly List<BuildingDef> items = new List<BuildingDef>();
        // Price labels on the cards, so affordability can follow the money while the menu is open.
        readonly List<Text> costLabels = new List<Text>();
        readonly List<int> costs = new List<int>();
        float costTimer;
        HashSet<string> seen;
        string category, wanted;
        RectTransform gridContent;
        ScrollRect gridScroll, tabScroll;
        float gridHeight, gridWidth;

        static Hud H => Hud.I;
        static ResortSim Sim => Hud.I != null && Hud.I.Session != null ? Hud.I.Session.Sim : null;

        public string Category => category;

        public void Open(string cat = null)
        {
            wanted = cat;
            Show();
        }

        // ------------------------------------------------------------------ "new" tracking

        void LoadSeen()
        {
            if (seen != null) return;
            seen = new HashSet<string>();
            if (PlayerPrefs.HasKey(SeenKey))
            {
                foreach (string id in PlayerPrefs.GetString(SeenKey, "").Split(',')) if (id.Length > 0) seen.Add(id);
            }
            else if (App.Data != null)
            {
                // First run: the starting catalogue is not news (local specialities unlock later, so they always are).
                foreach (BuildingDef d in App.Data.Buildings) if (d.unlock <= 1) seen.Add(d.id);
                SaveSeen();
            }
        }

        void SaveSeen()
        {
            PlayerPrefs.SetString(SeenKey, string.Join(",", seen));
            PlayerPrefs.Save();
        }

        bool IsNew(ResortSim sim, BuildingDef d) => !d.wild && !sim.Sandbox && sim.IsUnlocked(d) && !seen.Contains(d.id);

        /// <summary>True when something has been unlocked that the player has not looked at yet.</summary>
        public bool AnyNew(ResortSim sim)
        {
            if (sim == null || sim.Sandbox) return false;
            LoadSeen();
            foreach (BuildingDef d in sim.Data.Buildings) if (IsNew(sim, d)) return true;
            return false;
        }

        static bool InTab(BuildingDef d, string tab) => !d.wild && (tab == LocalTab ? d.IsLocal : d.cat == tab);

        bool AnyNewIn(ResortSim sim, string cat)
        {
            foreach (BuildingDef d in sim.Data.Buildings) if (InTab(d, cat) && IsNew(sim, d)) return true;
            return false;
        }

        /// <summary>True when this planet sells anything of its own.</summary>
        static bool HasLocal(ResortSim sim)
        {
            foreach (BuildingDef d in sim.Data.Buildings) if (d.IsLocal && !d.wild && sim.Offers(d)) return true;
            return false;
        }

        void MarkSeen(ResortSim sim, string cat)
        {
            if (sim.Sandbox) return;
            bool changed = false;
            foreach (BuildingDef d in sim.Data.Buildings)
                if (InTab(d, cat) && sim.IsUnlocked(d) && seen.Add(d.id)) changed = true;
            if (changed) SaveSeen();
        }

        // ------------------------------------------------------------------ layout

        protected override void Compose()
        {
            LoadSeen();
            float height = Landscape ? MaxHeight : Mathf.Min(MaxPortraitHeight, 830f);
            Place(height);
            float panelH = Mathf.Min(height, MaxHeight), panelW = Landscape ? Mathf.Min(LandscapeWidth, Area.x * 0.46f) : Area.x - 24f;

            RectTransform body = UI.VStack(Panel, "Body", 4f, 0f);
            body.Stretch(12f, 8f, 12f, 12f);

            RectTransform head = UI.HStack(body, "Head", 4f, 0f, TextAnchor.MiddleLeft);
            head.Size(-1f, UITheme.Touch);
            tabScroll = UI.Scroll(head, "Tabs", false, out RectTransform tabContent, 6f, 0f);
            LayoutElement tl = tabScroll.Size(-1f, UITheme.Touch, 1f);
            tl.minWidth = 0f; tl.preferredWidth = 0f;
            UI.IconButton(head, "close", Hide, ButtonStyle.Ghost).ClickSound = null;

            gridScroll = UI.Scroll(body, "Grid", Landscape, out gridContent, 12f, 10f);
            LayoutElement gl = gridScroll.Size(-1f, -1f, -1f, 1f);
            gl.minHeight = 0f;
            gridHeight = panelH - 20f - UITheme.Touch - 4f;
            gridWidth = panelW - 24f;

            categories.Clear(); tabs.Clear(); tabDots.Clear();
            GameData data = App.Data;
            if (data == null) return;
            // The local tab is always built; Refresh hides it on a planet with nothing of its own.
            foreach (BuildingDef d in data.Buildings) if (d.IsLocal && !d.wild) { categories.Add(LocalTab); break; }
            foreach (string c in Order) if (HasItems(data, c)) categories.Add(c);
            foreach (BuildingDef d in data.Buildings) if (!d.wild && !string.IsNullOrEmpty(d.cat) && !categories.Contains(d.cat)) categories.Add(d.cat);
            foreach (string c in categories)
            {
                string cat = c;
                HudChip chip = HudChip.Create(tabContent, UITheme.CategoryName(cat), UITheme.CategoryIcon(cat), () => Select(cat, true), false, UITheme.CategoryColor(cat));
                chip.Button.ClickSound = Sfx.Tab;
                Image dot = UI.Image(chip.Rt, "New", UISprites.Circle, UITheme.Coral);
                HudKit.Ignore(dot);
                dot.rectTransform.Pin(new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-14f, -18f), new Vector2(24f, 24f));
                dot.gameObject.SetActive(false);
                tabs[cat] = chip; tabDots[cat] = dot.gameObject;
                if (H != null) H.SetTarget("tab." + cat, chip.Rt);
            }
        }

        static bool HasItems(GameData data, string cat)
        {
            foreach (BuildingDef d in data.Buildings) if (d.cat == cat && !d.wild) return true;
            return false;
        }

        protected override void Refresh()
        {
            ResortSim sim = Sim;
            if (sim == null || categories.Count == 0) return;
            bool local = HasLocal(sim);
            if (tabs.TryGetValue(LocalTab, out HudChip localChip)) localChip.Rt.gameObject.SetActive(local);
            string pick = wanted != null && TabVisible(wanted, local) ? wanted : category;
            wanted = null;
            if (pick == null || !TabVisible(pick, local))
            {
                pick = null;
                // Open where there is news (the local tab first, so a new planet shows off its own things);
                // otherwise on the first ordinary tab, which is where the tutorial starts.
                foreach (string c in categories) if (TabVisible(c, local) && AnyNewIn(sim, c)) { pick = c; break; }
                if (pick == null) foreach (string c in categories) if (c != LocalTab && TabVisible(c, local)) { pick = c; break; }
            }
            if (pick != null) Select(pick, false);
        }

        bool TabVisible(string cat, bool local) => categories.Contains(cat) && (cat != LocalTab || local);

        protected override void OnHide()
        {
            // Whatever was on show has now been seen.
            ResortSim sim = Sim;
            if (sim != null && category != null && seen != null) MarkSeen(sim, category);
        }

        void Select(string cat, bool byHand)
        {
            ResortSim sim = Sim;
            if (sim == null || gridContent == null) return;
            if (byHand && category != null && category != cat) MarkSeen(sim, category);
            category = cat;
            foreach (var kv in tabs) kv.Value.Selected = kv.Key == cat;
            foreach (var kv in tabDots) kv.Value.SetActive(kv.Key != cat && AnyNewIn(sim, kv.Key));
            BuildGrid(sim);
            if (!byHand) RevealTab(cat);
        }

        /// <summary>Scrolls the tab strip so the chosen category is on screen when the menu was opened at it.</summary>
        void RevealTab(string cat)
        {
            int index = categories.IndexOf(cat);
            if (index < 0 || categories.Count < 2 || tabScroll == null) return;
            UnityEngine.Canvas.ForceUpdateCanvases();
            float overflow = tabScroll.content.rect.width - tabScroll.viewport.rect.width;
            if (overflow <= 0f) return;
            RectTransform chip = tabs[cat].Rt;
            float centre = chip.anchoredPosition.x + chip.rect.width * (0.5f - chip.pivot.x);
            tabScroll.horizontalNormalizedPosition = Mathf.Clamp01((centre - tabScroll.viewport.rect.width * 0.5f) / overflow);
        }

        // ------------------------------------------------------------------ cards

        void BuildGrid(ResortSim sim)
        {
            HudKit.Wipe(gridContent);
            gridContent.anchoredPosition = Vector2.zero;
            gridScroll.StopMovement();

            items.Clear();
            costLabels.Clear(); costs.Clear();
            // Only what this planet's shop sells: its own local specialities, and nothing its climate leaves out.
            foreach (BuildingDef d in sim.Data.Buildings) if (InTab(d, category) && sim.Offers(d)) items.Add(d);
            items.Sort((a, b) => a.unlock != b.unlock ? a.unlock.CompareTo(b.unlock) : a.cost.CompareTo(b.cost));

            if (!Landscape)
            {
                const float w = 252f;
                float h = Mathf.Clamp((gridHeight - 20f - 12f) * 0.5f, 200f, 340f);
                RectTransform column = null;
                for (int i = 0; i < items.Count; i++)
                {
                    if (i % 2 == 0)
                    {
                        column = UI.VStack(gridContent, "Column", 12f, 0f, TextAnchor.UpperCenter);
                        column.Size(w, -1f);
                    }
                    Appear(Card(column, sim, items[i], w, h), i);
                }
            }
            else
            {
                int perRow = gridWidth >= 700f ? 3 : 2;
                float w = Mathf.Floor((gridWidth - 20f - 12f * (perRow - 1)) / perRow), h = 300f;
                RectTransform row = null;
                for (int i = 0; i < items.Count; i++)
                {
                    if (i % perRow == 0) row = UI.HStack(gridContent, "Row", 12f, 0f, TextAnchor.UpperLeft);
                    Appear(Card(row, sim, items[i], w, h), i);
                }
            }
        }

        /// <summary>Cards arrive in a quick ripple when a category opens, instead of the grid blinking into place.</summary>
        static void Appear(RectTransform card, int index)
        {
            if (App.Settings != null && App.Settings.ReduceMotion) return;
            CanvasGroup g = card.Group();
            g.alpha = 0f;
            card.localScale = new Vector3(0.88f, 0.88f, 1f);
            UITween.Run(0.26f, t =>
            {
                if (card == null) return;
                float sc = Mathf.LerpUnclamped(0.88f, 1f, t);
                card.localScale = new Vector3(sc, sc, 1f);
                g.alpha = Mathf.Clamp01(t * 1.6f);
            }, null, Ease.OutBack, Mathf.Min(index, 8) * 0.03f);
        }

        void Update()
        {
            // Money moves while the menu is open (guests keep paying): keep the red "can't afford" prices honest.
            if (!IsOpen || costLabels.Count == 0) return;
            costTimer -= Time.unscaledDeltaTime;
            if (costTimer > 0f) return;
            costTimer = 0.25f;
            ResortSim sim = Sim;
            if (sim == null || sim.Sandbox) return;
            for (int i = 0; i < costLabels.Count; i++)
            {
                Text t = costLabels[i];
                if (t == null) continue;
                Color c = sim.Economy.CanAfford(costs[i]) ? UITheme.Ink : UITheme.CoralDark;
                if (t.color != c) t.color = c;
            }
        }

        RectTransform Card(Transform parent, ResortSim sim, BuildingDef def, float w, float h)
        {
            bool unlocked = sim.IsUnlocked(def);
            Color tint = UITheme.CategoryColor(def.cat);
            Vector2 top = new Vector2(0.5f, 1f), bottom = new Vector2(0.5f, 0f), mid = new Vector2(0.5f, 0.5f);

            RectTransform card = UI.Rect("Card " + def.id, parent);
            card.Size(w, h);
            Image bg = card.gameObject.AddComponent<Image>();
            bg.sprite = UISprites.Rounded(UITheme.RadiusSmall); bg.type = Image.Type.Sliced; bg.color = UITheme.Paper; bg.raycastTarget = true;

            float thumb = Mathf.Clamp(h - 124f, 84f, 190f);
            Image tile = UI.Image(card, "Tile", UISprites.Rounded(16f), UITheme.WithAlpha(tint, 0.2f));
            tile.rectTransform.Pin(top, top, new Vector2(0f, -10f), new Vector2(w - 20f, thumb));
            Text placeholder = UI.Icon(tile.transform, UITheme.CategoryIcon(def.cat), Mathf.RoundToInt(thumb * 0.5f), UITheme.WithAlpha(tint, 0.85f));
            placeholder.rectTransform.Pin(mid, mid, Vector2.zero, new Vector2(thumb, thumb));
            RectTransform rawRt = UI.Rect("Portrait", tile.transform);
            rawRt.Pin(mid, mid, Vector2.zero, new Vector2(thumb, thumb));
            RawImage raw = rawRt.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            if (H != null) H.Thumbs.Request(def, raw, placeholder.gameObject);

            Text name = UI.Label(card, def.name, UITheme.Small, UITheme.Ink, true, TextAnchor.MiddleCenter);
            name.BestFit(18);
            name.rectTransform.Pin(bottom, bottom, new Vector2(0f, 50f), new Vector2(w - 16f, 60f));

            RectTransform cost = UI.HStack(card, "Cost", 6f, 0f, TextAnchor.MiddleCenter);
            cost.Pin(bottom, bottom, new Vector2(0f, 10f), new Vector2(w - 16f, 38f));
            if (sim.Sandbox) UI.Line(cost, "Free", UITheme.Tiny, UITheme.TealDark, true);
            else
            {
                HudKit.Coin(cost, 28f);
                costLabels.Add(UI.Line(cost, Economy.Format(def.cost), UITheme.Tiny, sim.Economy.CanAfford(def.cost) ? UITheme.Ink : UITheme.CoralDark, true));
                costs.Add(def.cost);
            }

            if (!unlocked)
            {
                Image veil = UI.Image(card, "Locked", UISprites.Rounded(UITheme.RadiusSmall), UITheme.WithAlpha(UITheme.Cream, 0.7f));
                veil.rectTransform.Stretch();
                RectTransform tag = HudKit.HCard(card, "Level", UITheme.Ink, 0f, 6f, 24f);
                HudKit.SetPadding(tag, 14, 18, 8, 8);
                HudKit.Ico(tag, "lock", 30, UITheme.White);
                UI.Line(tag, "Level " + def.unlock, UITheme.Tiny, UITheme.White, true);
                tag.Fit(true, true);
                tag.anchorMin = tag.anchorMax = top; tag.pivot = mid;
                tag.anchoredPosition = new Vector2(0f, -10f - thumb * 0.5f);
            }
            else if (IsNew(sim, def))
            {
                Image badge = UI.Badge(card, "NEW", UITheme.Coral);
                RectTransform brt = badge.rectTransform;
                brt.anchorMin = brt.anchorMax = new Vector2(0f, 1f); brt.pivot = new Vector2(0f, 1f);
                brt.anchoredPosition = new Vector2(8f, -8f);
            }

            if (def.IsLocal && category != LocalTab)
            {
                // A local speciality seen under its ordinary category: a tag in the portrait's corner says it is this planet's own.
                RectTransform here = HudKit.HCard(card, "Only here", UITheme.CategoryColor(LocalTab), 0f, 6f, 24f);
                HudKit.SetPadding(here, 12, 16, 6, 6);
                HudKit.Ico(here, UITheme.CategoryIcon(LocalTab), 28, UITheme.White);
                UI.Line(here, "Only here", UITheme.Tiny, UITheme.White, true);
                here.Fit(true, true);
                here.anchorMin = here.anchorMax = new Vector2(0f, 1f); here.pivot = Vector2.zero;
                here.anchoredPosition = new Vector2(18f, -2f - thumb);
            }

            // Details: a quiet "i" in the corner, or simply hold the card.
            RectTransform info = UI.Rect("Info", card);
            info.Pin(new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(UITheme.Touch, UITheme.Touch));
            Image idisc = UI.Image(info, "Disc", UISprites.Circle, UITheme.WithAlpha(UITheme.Paper, 0.92f));
            idisc.rectTransform.Pin(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f), new Vector2(46f, 46f));
            Text iicon = UI.Icon(idisc.transform, "info", 40, UITheme.InkSoft);
            iicon.rectTransform.Stretch();
            HudKit.Clickable(info, () => OpenDetails(def));

            HudLongPress hold = card.gameObject.AddComponent<HudLongPress>();
            hold.OnLongPress = () => OpenDetails(def);
            UIButton click = HudKit.Clickable(card, null);
            click.OnClick = () => { if (!hold.Consume()) Pick(def); };

            if (H != null) H.SetTarget("card." + def.id, card);
            return card;
        }

        void OpenDetails(BuildingDef def)
        {
            if (H != null) H.Details.Open(def);
        }

        /// <summary>Starts placing an item (also used by the details card).</summary>
        public void Pick(BuildingDef def)
        {
            ResortSim sim = Sim;
            if (sim == null || H == null || H.Session == null) return;
            if (!sim.Offers(def))
            {
                Audio.Play(Sfx.Deny, 0.6f);
                Haptics.Warning();
                HudUI.Toast(def.name + " is not sold on " + sim.Planet.name, "public_off");
                return;
            }
            if (!sim.IsUnlocked(def))
            {
                Audio.Play(Sfx.Deny, 0.6f);
                Haptics.Warning();
                HudUI.Toast(def.name + " unlocks at level " + def.unlock, "lock");
                return;
            }
            H.Session.Build.BeginPlace(def);
            if (IsOpen) Hide();
        }
    }

    /// <summary>Everything about one catalogue item, and a button to build it.</summary>
    public sealed class BuildDetailsCard : HudModal
    {
        BuildingDef def;

        public void Open(BuildingDef d)
        {
            def = d;
            Show();
        }

        protected override void Compose()
        {
            Hud hud = Hud.I;
            ResortSim sim = hud != null && hud.Session != null ? hud.Session.Sim : null;
            if (def == null || sim == null) return;
            Color tint = UITheme.CategoryColor(def.cat);
            Vector2 mid = new Vector2(0.5f, 0.5f);

            // Portrait stacks everything; landscape puts the facts beside the description so the card stays short.
            RectTransform card = HudKit.ModalCard(Safe, "Details", CardWidth(Landscape ? 1480f : 960f), UITheme.Pad, UITheme.PadSmall);
            Transform main = card, side = card;
            if (Landscape)
            {
                RectTransform cols = UI.HStack(card, "Columns", UITheme.Pad, 0f, TextAnchor.UpperLeft);
                RectTransform left = UI.VStack(cols, "Main", UITheme.PadSmall, 0f, TextAnchor.UpperLeft);
                LayoutElement ll = left.Size(-1f, -1f, 1f);
                ll.minWidth = 0f; ll.preferredWidth = 0f;
                RectTransform right = UI.VStack(cols, "Facts", UITheme.PadSmall, 0f, TextAnchor.UpperLeft);
                right.Size(Mathf.Min(620f, CardWidth(1480f) * 0.44f), -1f);
                main = left; side = right;
            }

            RectTransform head = UI.HStack(main, "Head", 20f, 0f, TextAnchor.MiddleLeft);
            Image tile = UI.Image(head, "Tile", UISprites.Rounded(24f), UITheme.WithAlpha(tint, 0.22f));
            tile.Size(200f, 200f);
            Text placeholder = UI.Icon(tile.transform, UITheme.CategoryIcon(def.cat), 96, UITheme.WithAlpha(tint, 0.85f));
            placeholder.rectTransform.Pin(mid, mid, Vector2.zero, new Vector2(180f, 180f));
            RectTransform rawRt = UI.Rect("Portrait", tile.transform);
            rawRt.Stretch(6f, 6f, 6f, 6f);
            RawImage raw = rawRt.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            hud.Thumbs.Request(def, raw, placeholder.gameObject);

            RectTransform col = UI.VStack(head, "Titles", 8f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            Text name = UI.Label(col, def.name, UITheme.H3, UITheme.Ink, true);
            name.BestFit(26);
            name.Size(-1f, 96f);
            RectTransform chipRow = UI.HStack(col, "Category row", 0f, 0f, TextAnchor.MiddleLeft);
            RectTransform chip = HudKit.HCard(chipRow, "Category", tint, 0f, 8f, 26f);
            HudKit.SetPadding(chip, 16, 20, 8, 8);
            HudKit.Ico(chip, UITheme.CategoryIcon(def.cat), 32, UITheme.Ink);
            UI.Line(chip, UITheme.CategoryName(def.cat), UITheme.Tiny, UITheme.Ink, true);

            if (!string.IsNullOrEmpty(def.desc)) HudKit.Para(main, def.desc, UITheme.Small, UITheme.Ink);

            RectTransform stats = HudKit.VCard(side, "Stats", UITheme.Paper, 20f, 2f);
            HudKit.StatRow(stats, "payments", "Cost", sim.Sandbox ? "Free" : Economy.Format(def.cost));
            if (def.upkeep > 0) HudKit.StatRow(stats, "receipt_long", "Running costs", Economy.Format(def.upkeep) + " a day");
            if (def.capacity > 0) HudKit.StatRow(stats, "groups", def.IsPort ? "Ship size it can take" : "Room for", def.capacity + (def.IsPort ? " seats" : " guests"));
            if (def.price > 0) HudKit.StatRow(stats, "sell", "Price", Economy.Format(def.price) + (def.IsStay ? " a night" : " a visit"));
            if (def.needIndex >= 0) HudKit.StatRow(stats, HudKit.NeedIcon(def.needIndex), "Good for", Need.Labels[def.needIndex]);
            if (def.staff > 0) HudKit.StatRow(stats, "engineering", "Staff", def.staff.ToString());
            if (def.appeal != 0f) HudKit.StatRow(stats, "local_florist", "Scenery", (def.appeal > 0f ? "+" : "") + def.appeal.ToString("0.#"));
            HudKit.StatRow(stats, "square_foot", "Footprint", def.IsCircle ? def.w.ToString("0.#") + " across" : def.w.ToString("0.#") + " × " + def.d.ToString("0.#"));

            string notes = "";
            if (def.IsLocal)
            {
                PlanetDef home = sim.Data.Planet(def.planet);
                notes = home != null && home.id == def.planet ? "Sold only on " + home.name : "Sold only on its home planet";
            }
            float liking = sim.ClimateLiking(def);
            if (liking > 0f) notes = Join(notes, "Popular in " + sim.Planet.name + "'s climate");
            else if (liking < 0f) notes = Join(notes, "Less popular in " + sim.Planet.name + "'s climate");
            if (def.water) notes = Join(notes, "Floats on water");
            if (def.night) notes = Join(notes, "Comes alive after dark");
            if (def.outdoor) notes = Join(notes, "Open-air, so quieter in the rain");
            if (def.district > 0f) notes = Join(notes, "Boosts matching-theme buildings nearby");
            if (notes.Length > 0) HudKit.Para(main, notes, UITheme.Tiny, UITheme.InkSoft);

            RectTransform row = UI.HStack(card, "Buttons", 12f, 0f, TextAnchor.MiddleCenter);
            row.Size(-1f, UITheme.Touch);
            UIButton close = UI.Button(row, "Close", null, ButtonStyle.Ghost, Hide);
            close.Size(220f, -1f);
            bool sold = sim.Offers(def), unlocked = sold && sim.IsUnlocked(def);
            BuildingDef d = def;
            string label = !sold ? "Not sold on " + sim.Planet.name : unlocked ? "Build this" : "Unlocks at level " + def.unlock;
            UIButton build = UI.Button(row, label, unlocked ? "construction" : sold ? "lock" : "public_off", ButtonStyle.Primary, () =>
            {
                Hide();
                if (Hud.I != null) Hud.I.BuildMenu.Pick(d);
            });
            build.Size(-1f, -1f, 1f);
            build.Interactable = unlocked;
            if (hud.LeftHanded) close.transform.SetAsLastSibling();
        }

        static string Join(string a, string b) => a.Length == 0 ? b : a + "  ·  " + b;
    }
}
