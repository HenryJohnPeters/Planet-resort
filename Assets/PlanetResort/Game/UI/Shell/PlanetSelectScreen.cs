using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Planet picker: one card per planet with a little abstract portrait built from its palette, saved
    /// progress and whatever the next step is (resume, visit, unlock, or why it is locked). A segmented
    /// control switches between the career resorts and their sandbox twins.
    /// </summary>
    public sealed class PlanetSelectScreen : UIScreen
    {
        public override ScreenKind Kind => ScreenKind.Fullscreen;

        const float HeaderHeight = 120f, TabsTop = 132f, NoteTop = 232f, ListTop = 324f;

        RectTransform safe, list, scrollRt;
        ScrollRect scroll;
        ShellSegmented tabs;
        Text note, money;
        bool sandbox;
        float moneyTimer;

        public void Open(bool sandboxTab)
        {
            sandbox = sandboxTab;
            Show();
        }

        protected override void Build()
        {
            ShellKit.Backdrop(Content, 26, 23);
            safe = ShellKit.SafeRect(Content, Root);

            RectTransform header = UI.Rect("Header", safe).Dock(1f, HeaderHeight);
            UIButton back = UI.IconButton(header, "arrow_back", Hide, ButtonStyle.Light, 96f);
            back.ClickSound = Sfx.Back;
            ((RectTransform)back.transform).Pin(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(96f, 96f));
            Text title = UI.Line(header, "Planets", UITheme.H2, UITheme.White, true, TextAnchor.MiddleCenter);
            title.rectTransform.Stretch(150f, 0f, 150f, 0f);

            RectTransform purse = UI.HStack(header, "Money", 10f, 0f, TextAnchor.MiddleCenter);
            purse.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(20, 24, 10, 10);
            var purseBg = purse.gameObject.AddComponent<Image>();
            purseBg.sprite = UISprites.Rounded(UITheme.Radius); purseBg.type = Image.Type.Sliced;
            purseBg.color = new Color(1f, 1f, 1f, 0.12f); purseBg.raycastTarget = false;
            UI.Icon(purse, "toll", 40, UITheme.Sun).Size(40f, 40f);
            money = UI.Line(purse, "", UITheme.Small, UITheme.White, true);
            purse.anchorMin = purse.anchorMax = purse.pivot = new Vector2(1f, 0.5f);
            purse.anchoredPosition = new Vector2(-36f, 0f);
            purse.Fit(true, true);

            tabs = ShellSegmented.Create(safe, new[] { "Career", "Sandbox" }, sandbox ? 1 : 0, OnTab);
            ((RectTransform)tabs.transform).Dock(1f, 88f, TabsTop, 36f);

            note = UI.Label(safe, "", UITheme.Small, UITheme.WithAlpha(UITheme.Cream, 0.9f), false, TextAnchor.MiddleCenter);
            note.rectTransform.Dock(1f, 84f, NoteTop, 48f);

            scroll = UI.Scroll(safe, "Planets", true, out list, 24f, 36f);
            scrollRt = (RectTransform)scroll.transform;
        }

        protected override void OnShow()
        {
            Unsubscribe();
            Root.LayoutChanged += Layout;
            if (App.Store != null) App.Store.Changed += OnStoreChanged;
            tabs.Set(sandbox ? 1 : 0);
            Layout();
            Rebuild();
        }

        protected override void OnHide() { Unsubscribe(); }

        void OnDestroy() { Unsubscribe(); }

        void Unsubscribe()
        {
            if (Root != null) Root.LayoutChanged -= Layout;
            if (App.Store != null) App.Store.Changed -= OnStoreChanged;
        }

        /// <summary>An expansion bought in the shop (opened from a card here) can unlock planets on the spot.</summary>
        void OnStoreChanged() { if (IsOpen) Rebuild(); }

        void Layout()
        {
            if (Root.Landscape)
            {
                // A comfortable reading column in the middle instead of very wide cards.
                float width = Mathf.Min(1240f, Mathf.Max(600f, safe.rect.width));
                scrollRt.anchorMin = new Vector2(0.5f, 0f); scrollRt.anchorMax = new Vector2(0.5f, 1f); scrollRt.pivot = new Vector2(0.5f, 0.5f);
                scrollRt.sizeDelta = new Vector2(width, -ListTop);
                scrollRt.anchoredPosition = new Vector2(0f, -ListTop * 0.5f);
            }
            else scrollRt.Stretch(0f, ListTop, 0f, 0f);
        }

        void OnTab(int index)
        {
            sandbox = index == 1;
            Rebuild();
        }

        void Update()
        {
            moneyTimer += Time.unscaledDeltaTime;
            if (moneyTimer < 1f) return;
            moneyTimer = 0f;
            RefreshMoney();
        }

        void RefreshMoney()
        {
            GameSession session = App.Session;
            if (session == null || session.Sim == null) money.text = "—";
            else money.text = session.Sandbox ? "Sandbox" : Economy.Format(session.Sim.Economy.Money);
        }

        // ------------------------------------------------------------------ list

        void Rebuild()
        {
            ShellKit.Clear(list);
            SaveGame save = App.Saves.Game;
            bool sandboxLocked = sandbox && !FirstClass.SandboxOpen(save);
            if (!sandbox) note.text = "Every planet is its own resort, with its own bank account.";
            else if (sandboxLocked) note.text = "Sandbox mode comes with First Class: unlimited money, everything unlocked, any planet.";
            else note.text = "Unlimited money, everything unlocked, no pressure.";
            RefreshMoney();

            if (sandboxLocked && App.Store != null && App.Store.StoreAvailable)
                UI.Button(list, "Fly First Class for Sandbox", "workspace_premium", ButtonStyle.Sun,
                    () => ShellUI.OpenFirstClass("Sandbox mode comes with First Class: unlimited money and every building unlocked, on any planet.", "all_inclusive"));

            foreach (PlanetDef def in App.Data.Planets) BuildCard(def, save, sandboxLocked);

            if (App.Data.Planets.Length <= 1)
            {
                Text more = UI.Label(list, "More worlds are being charted. The cartographers insist on doing it by hand.", UITheme.Small,
                    UITheme.WithAlpha(UITheme.Cream, 0.7f), false, TextAnchor.MiddleCenter);
                more.Size(-1f, 90f);
            }
            scroll.verticalNormalizedPosition = 1f;
        }

        void BuildCard(PlanetDef def, SaveGame save, bool sandboxLocked)
        {
            GameSession session = App.Session;
            PlanetGate gate = FirstClass.Gate(save, def);
            bool unlocked = sandbox ? FirstClass.SandboxPlanetOpen(save, def) : save.PlanetUnlocked(def.id) && gate == PlanetGate.Open;
            bool current = session != null && session.Sim != null && session.Sim.Planet.id == def.id && session.Sandbox == sandbox;
            PlanetSave ps = save.Find(def.id, sandbox);

            RectTransform card = ShellKit.Group(list, UITheme.Paper, 28f, 20f);
            RectTransform top = UI.HStack(card, "Top", 24f, 0f, TextAnchor.UpperLeft);
            Portrait(top, def, 196f, unlocked);

            RectTransform info = UI.VStack(top, "Info", 10f, 0f, TextAnchor.UpperLeft);
            info.Size(-1f, -1f, 1f);
            UI.Label(info, def.name, UITheme.H3, UITheme.Ink, true);
            if (!string.IsNullOrEmpty(def.desc)) UI.Label(info, def.desc, UITheme.Small, UITheme.InkSoft);
            Chips(info, def);
            Climate(info, def);
            LocalTeaser(info, def);
            if (!sandbox && unlocked)
            {
                // The planet's three optional star goals: a reason to come back to a world you have already built.
                int total = App.Data.GoalsFor(def.id).Length;
                if (total > 0)
                {
                    int stars = current ? session.Sim.Stars.Count : PlanetStars.CountIn(ps, total);
                    RectTransform row = UI.HStack(info, "Stars", 10f, 0f, TextAnchor.MiddleLeft);
                    row.Size(-1f, 48f);
                    GoalsKit.StarRow(row, stars, total, 40);
                    UI.Line(row, stars >= total ? "Every star earned" : stars + " of " + total + " stars", UITheme.Small, stars > 0 ? UITheme.Ink : UITheme.InkSoft, stars > 0);
                }
            }

            // Saved progress.
            string progress;
            if (current) progress = ShellKit.LevelLine(session.Sim.Progress.Level, null, session.Sim.Tourists.Population);
            else if (ps != null) progress = ShellKit.LevelLine(ps.level, null, ps.guests);
            else if (sandbox) progress = unlocked ? "No sandbox built here yet" : "";
            else progress = unlocked ? "Not visited yet" : "";
            RectTransform state = UI.HStack(card, "State", 14f, 0f, TextAnchor.MiddleLeft);
            if (current) ShellKit.Tag(state, "You are here", UITheme.Teal, null, "place");
            else if (!unlocked && (sandbox || gate == PlanetGate.FirstClass)) FirstClassUi.Pill(state);
            else if (!unlocked) ShellKit.Tag(state, "Locked", UITheme.InkSoft, null, "lock");
            else if (ps != null) ShellKit.Tag(state, sandbox ? "Sandbox" : "Open", sandbox ? UITheme.Grape : UITheme.Success);
            if (progress.Length > 0) UI.Label(state, progress, UITheme.Small, UITheme.Ink).Size(-1f, -1f, 1f);
            if (state.childCount == 0) state.gameObject.SetActive(false);

            if (sandbox) SandboxActions(card, def, unlocked, current, ps != null, sandboxLocked);
            else CareerActions(card, def, save, gate, unlocked, current);
        }

        void CareerActions(RectTransform card, PlanetDef def, SaveGame save, PlanetGate gate, bool unlocked, bool current)
        {
            if (current)
            {
                UI.Button(card, "Resume", "play_arrow", ButtonStyle.Primary, () => Visit(def, false));
                ShellKit.DangerLink(card, "Start this planet over", "restart_alt", () => ConfirmRestart(def));
                return;
            }
            if (unlocked)
            {
                UI.Button(card, "Visit", "flight_takeoff", ButtonStyle.Secondary, () => Visit(def, false));
                return;
            }
            bool canBuy = App.Store != null && App.Store.StoreAvailable;
            if (gate == PlanetGate.FirstClass)
            {
                UI.Label(card, "A First Class destination. First Class opens every planet, plus sandbox mode, and ends adverts for good.", UITheme.Small, UITheme.InkSoft);
                if (canBuy) UI.Button(card, "Fly First Class", "workspace_premium", ButtonStyle.Sun, () => ShellUI.OpenFirstClass(FirstClassUi.PlanetReason(def), "public"));
                return;
            }
            if (gate == PlanetGate.Expansion)
            {
                UI.Label(card, "This world is part of the Frontier Worlds expansion, which also comes with First Class.", UITheme.Small, UITheme.InkSoft);
                if (canBuy) UI.Button(card, "Fly First Class", "workspace_premium", ButtonStyle.Sun, () => ShellUI.OpenFirstClass(FirstClassUi.PlanetReason(def), "public"));
                ShellKit.SoftButton(card, "Just this expansion", "storefront", ShellUI.OpenShop);
                return;
            }
            if (save.bestLevel < def.unlock)
            {
                UIButton locked = UI.Button(card, "Reach level " + def.unlock + " to unlock", "lock", ButtonStyle.Primary, null);
                locked.Interactable = false;
                UI.Label(card, "Your best resort so far is level " + save.bestLevel + ".", UITheme.Small, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
                return;
            }
            string price = def.cost > 0 ? "Unlock · " + Economy.Format(def.cost) : "Unlock for free";
            UI.Button(card, price, "lock_open", ButtonStyle.Sun, () => TryUnlock(def));
            UI.Label(card, "Paid for with money from the resort you are running right now.", UITheme.Small, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
        }

        void SandboxActions(RectTransform card, PlanetDef def, bool unlocked, bool current, bool hasSave, bool sandboxLocked)
        {
            if (sandboxLocked || !unlocked)
            {
                string why = sandboxLocked
                    ? "Sandbox mode comes with First Class: unlimited money and every building unlocked, on any planet."
                    : "New sandbox resorts come with First Class. Your existing sandbox stays yours.";
                if (App.Store != null && App.Store.StoreAvailable)
                    UI.Button(card, "Sandbox with First Class", "workspace_premium", ButtonStyle.Sun, () => ShellUI.OpenFirstClass(why, "all_inclusive"));
                else
                {
                    UIButton locked = UI.Button(card, "Sandbox comes with First Class", "workspace_premium", ButtonStyle.Primary, null);
                    locked.Interactable = false;
                }
                return;
            }
            string label = current ? "Resume" : hasSave ? "Keep building" : "Start building";
            UI.Button(card, label, current ? "play_arrow" : "all_inclusive", current ? ButtonStyle.Primary : ButtonStyle.Secondary, () => Visit(def, true));
            if (current) ShellKit.DangerLink(card, "Start this sandbox over", "restart_alt", () => ConfirmRestart(def));
        }

        // ------------------------------------------------------------------ actions

        void Visit(PlanetDef def, bool asSandbox)
        {
            if (App.Instance == null) return;
            Hide();
            Audio.Play(Sfx.Whoosh);
            App.Instance.OpenPlanet(def.id, asSandbox);
        }

        void ConfirmRestart(PlanetDef def)
        {
            string what = sandbox ? "this sandbox" : def.name;
            Dialogs.Confirm("Start " + what + " over?",
                "Everything built here will be bulldozed and the guests sent home with a voucher. Your other planets are untouched.\n\nThis cannot be undone.",
                "Start over", () =>
                {
                    if (App.Instance == null) return;
                    Hide();
                    App.Instance.RestartPlanet();
                }, true, "Keep it", "restart_alt");
        }

        void TryUnlock(PlanetDef def)
        {
            GameSession session = App.Session;
            if (session == null || session.Sim == null || App.Instance == null) return;
            string here = session.Sim.Planet.name;
            if (session.Sandbox)
            {
                Dialogs.Info("Real money only, sorry",
                    "New planets are bought with money earned in Career, and sandbox money is entirely imaginary. Hop back to a career resort and unlock " + def.name + " from there.",
                    "Fair enough", null, "toll");
                return;
            }
            Economy economy = session.Sim.Economy;
            if (!economy.CanAfford(def.cost))
            {
                Audio.Play(Sfx.Deny, 0.7f);
                double missing = def.cost - economy.Money;
                Dialogs.Info("Not quite yet",
                    def.name + " costs " + Economy.Format(def.cost) + ". " + here + " has " + Economy.Format(economy.Money) + " in the bank, so you are " +
                    Economy.Format(System.Math.Ceiling(missing)) + " short.\n\nA few more happy guests should do it.",
                    "Back to work", null, "toll");
                return;
            }
            string body = def.cost > 0
                ? "This spends " + Economy.Format(def.cost) + " from " + here + ", leaving " + Economy.Format(economy.Money - def.cost) + ". The planet is yours for good."
                : "It is free, it is empty and it is yours for good.";
            Dialogs.Confirm("Unlock " + def.name + "?", body, "Unlock", () =>
            {
                if (App.Instance != null && App.Instance.UnlockPlanet(def))
                {
                    Audio.Play(Sfx.Unlock);
                    Haptics.Success();
                    ShellToast.Show(def.name + " is yours. Pack a bag!", "public");
                }
                else
                {
                    Audio.Play(Sfx.Error);
                    ShellToast.Show("That did not go through. Nothing was spent.", "error_outline");
                }
                if (IsOpen) Rebuild();
            }, false, "Not now", "lock_open");
        }

        // ------------------------------------------------------------------ portrait

        /// <summary>Abstract portrait: a disc of sea in the planet's own colours with a few continents dabbed on.</summary>
        static void Portrait(Transform parent, PlanetDef def, float size, bool unlocked)
        {
            RectTransform box = UI.Rect("Portrait", parent);
            box.Size(size, size);
            var half = new Vector2(0.5f, 0.5f);
            float d = size - 28f, radius = d * 0.5f;
            Color water = ShellKit.Col(def.water, UITheme.Sky), beach = ShellKit.Col(def.beach, UITheme.Sand);
            Color meadow = ShellKit.Col(def.meadow, UITheme.Success), forest = ShellKit.Col(def.forest, UITheme.TealDark);
            Color rock = ShellKit.Col(def.rock, UITheme.InkSoft), exotic = ShellKit.Col(def.exotic, UITheme.Grape);
            Color air = ShellKit.Col(def.atmosphere, UITheme.Sky);

            UI.Image(box, "Air", UISprites.Circle, UITheme.WithAlpha(air, 0.35f)).rectTransform.Pin(half, half, Vector2.zero, new Vector2(size, size));
            UI.Image(box, "Sea", UISprites.Circle, water).rectTransform.Pin(half, half, Vector2.zero, new Vector2(d, d));

            var rng = new System.Random(def.seed * 7919 + 17);
            for (int i = 0; i < 3; i++)
            {
                float w = d * Mathf.Lerp(0.26f, 0.42f, (float)rng.NextDouble()) * (i == 0 ? 1f : 0.8f);
                float h = w * Mathf.Lerp(0.6f, 0.85f, (float)rng.NextDouble());
                float angle = (i * 2.1f + (float)rng.NextDouble() * 1.2f);
                float reach = Mathf.Max(0f, radius - w * 0.5f - 6f) * Mathf.Lerp(0.55f, 1f, (float)rng.NextDouble());
                var pos = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
                float turn = (float)rng.NextDouble() * 180f;
                Dab(box, beach, pos, new Vector2(w, h), turn);
                Dab(box, meadow, pos, new Vector2(w * 0.76f, h * 0.7f), turn);
                Dab(box, i == 1 ? rock : forest, pos + new Vector2(w * 0.08f, h * 0.05f), new Vector2(w * 0.38f, h * 0.36f), turn);
                if (i == 2 || def.exoticAmount > 0.05f) Dab(box, exotic, pos - new Vector2(w * 0.16f, h * 0.1f), new Vector2(w * 0.16f, w * 0.16f), 0f);
            }
            if (def.snowLat < 0.95f)
                Dab(box, ShellKit.Col(def.snow, UITheme.White), new Vector2(0f, radius * 0.8f), new Vector2(d * 0.3f, d * 0.1f), 0f);

            Dab(box, new Color(1f, 1f, 1f, 0.24f), new Vector2(-d * 0.2f, d * 0.27f), new Vector2(d * 0.2f, d * 0.09f), 35f);
            Image shade = UI.Image(box, "Shade", UISprites.Ring, UITheme.WithAlpha(UITheme.Night, 0.2f));
            shade.rectTransform.Pin(half, half, Vector2.zero, new Vector2(d, d));
            shade.type = Image.Type.Filled; shade.fillMethod = Image.FillMethod.Radial360;
            shade.fillOrigin = (int)Image.Origin360.Bottom; shade.fillClockwise = false; shade.fillAmount = 0.42f;
            shade.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -28f);

            if (unlocked) return;
            UI.Image(box, "Veil", UISprites.Circle, UITheme.WithAlpha(UITheme.Night, 0.5f)).rectTransform.Pin(half, half, Vector2.zero, new Vector2(d, d));
            UI.Icon(box, "lock", 64, UITheme.White).rectTransform.Pin(half, half, Vector2.zero, new Vector2(64f, 64f));
        }

        static void Dab(Transform parent, Color color, Vector2 position, Vector2 size, float rotation)
        {
            Image img = UI.Image(parent, "Dab", UISprites.Circle, color);
            var half = new Vector2(0.5f, 0.5f);
            img.rectTransform.Pin(half, half, position, size);
            if (rotation != 0f) img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);
        }

        /// <summary>The planet's palette as a strip of chips: sea, sand, meadow, forest, rock and its signature colour.</summary>
        /// <summary>
        /// The planet's weather (always hot, snowy, stormy...), so picking a world is also picking a climate to build for.
        /// </summary>
        static void Climate(Transform parent, PlanetDef def)
        {
            GameData data = App.Data;
            if (data == null) return;
            ClimateDef c = data.ClimateFor(def);
            RectTransform row = UI.HStack(parent, "Climate", 10f, 0f, TextAnchor.MiddleLeft);
            Color tint = c.temp >= 32f ? UITheme.Coral : c.temp <= 0f ? UITheme.Sky : c.thunder >= 0.5f ? UITheme.Grape : UITheme.Teal;
            ShellKit.Tag(row, c.name + "  ·  " + Mathf.RoundToInt(c.temp) + "°", tint, null, c.icon);
            if (!string.IsNullOrEmpty(c.desc))
            {
                // Wraps beside the tag on a narrow phone instead of running off the card.
                LayoutElement le = UI.Label(row, c.desc, UITheme.Tiny, UITheme.InkSoft).Size(-1f, -1f, 1f);
                le.minWidth = 0f; le.preferredWidth = 0f;
            }
        }

        /// <summary>"Only here: …" — the planet's own local specialities, a reason to go there.</summary>
        static void LocalTeaser(Transform parent, PlanetDef def)
        {
            if (App.Data == null) return;
            var names = new System.Collections.Generic.List<string>();
            int count = 0;
            foreach (BuildingDef b in App.Data.Buildings)
            {
                if (b.wild || b.planet != def.id) continue;
                count++;
                if (!b.IsDeco && names.Count < 3) names.Add(b.name);
            }
            if (count == 0) return;
            RectTransform row = UI.HStack(parent, "Local", 10f, 0f, TextAnchor.UpperLeft);
            Color tint = UITheme.CategoryColor("local");
            UI.Icon(row, UITheme.CategoryIcon("local"), 36, tint).Size(36f, 36f);
            string text = "Only here: " + string.Join(", ", names) + (count > names.Count ? " and " + (count - names.Count) + " more" : "");
            UI.Label(row, text, UITheme.Small, UITheme.Ink).Size(-1f, -1f, 1f);
        }

        static void Chips(Transform parent, PlanetDef def)
        {
            RectTransform row = UI.HStack(parent, "Palette", 10f, 0f, TextAnchor.MiddleLeft);
            Color[] colours =
            {
                ShellKit.Col(def.water, UITheme.Sky), ShellKit.Col(def.beach, UITheme.Sand), ShellKit.Col(def.meadow, UITheme.Success),
                ShellKit.Col(def.forest, UITheme.TealDark), ShellKit.Col(def.rock, UITheme.InkSoft), ShellKit.Col(def.exotic, UITheme.Grape)
            };
            foreach (Color c in colours)
            {
                RectTransform chip = UI.Rect("Chip", row);
                chip.Size(40f, 40f);
                UI.Image(chip, "Rim", UISprites.Circle, UITheme.WithAlpha(UITheme.Ink, 0.16f)).rectTransform.Stretch();
                UI.Image(chip, "Colour", UISprites.Circle, c).rectTransform.Stretch(3f, 3f, 3f, 3f);
            }
        }
    }
}
