using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Everything about one building: how it is doing right now, its prices, upgrades and looks, and the
    /// things you can do to it. Decorations get a short version. Closing the sheet deselects the building.
    /// </summary>
    public sealed class BuildingInspectorSheet : HudSheet
    {
        Placed target;
        string signature;
        RectTransform content;
        Text guests, queue, visits, income, upgradeNote;
        UIBar clean, scenery;
        GameObject districtTag;
        HudCostButton upgrade;
        readonly HudChip[] priceChips = new HudChip[3];
        Action<int> selectVariant, selectTheme;
        HudChip pasteChip;
        Image pasteDot;
        int lastGuests, lastQueue, lastVisits, lastIncome, lastTier, lastPaste = -2;
        bool lastDistrict;

        /// <summary>How far "Match nearby" reaches, in surface units (a building or two either side).</summary>
        const float NearbyRadius = 10f;

        static Hud H => Hud.I;

        public void Open(Placed p)
        {
            target = p;
            Show();
        }

        /// <summary>Steps aside for another sheet (the Colour Studio) without deselecting the building.</summary>
        public void HandOff()
        {
            target = null; signature = null;
            if (IsOpen) Hide();
        }

        /// <summary>Changes whenever the looks on offer change (a design made, a stamp earned), so the swatches are rebuilt.</summary>
        static string LooksVersion()
        {
            Career c = App.Career;
            if (c == null) return "";
            int mask = 0;
            for (int i = 0; i < Career.MaxStudioSlots; i++) if (c.SchemeReady(i)) mask |= 1 << i;
            return c.StampCount + "." + mask;
        }

        protected override void Compose()
        {
            content = UI.Rect("Content", Panel).Stretch();
            signature = null;
        }

        protected override void OnHide()
        {
            Placed p = target;
            target = null; signature = null;
            Hud hud = H;
            if (p != null && hud != null && hud.Session != null && hud.Session.Build.Selected == p) hud.Session.Build.Select(null);
        }

        protected override void Refresh()
        {
            Hud hud = H;
            if (target == null || hud == null || hud.Session == null || content == null) return;
            string sig = target.uid + ":" + target.level + ":" + target.def.id + ":" + LooksVersion();
            if (sig != signature)
            {
                signature = sig;
                HudKit.Wipe(content);
                selectVariant = selectTheme = null; upgrade = null; guests = queue = visits = income = upgradeNote = null;
                pasteChip = null; pasteDot = null; lastPaste = -2;
                clean = scenery = null; districtTag = null;
                for (int i = 0; i < priceChips.Length; i++) priceChips[i] = null;
                lastGuests = lastQueue = lastVisits = lastIncome = lastTier = int.MinValue;
                if (target.def.IsDeco) BuildDeco(hud, target); else BuildFull(hud, target);
            }
            if (selectVariant != null) selectVariant(target.variant);
            if (selectTheme != null) selectTheme(target.theme);
            Tick();
        }

        // ------------------------------------------------------------------ shared pieces

        RectTransform Head(Transform parent, Placed p)
        {
            BuildingDef def = p.def;
            RectTransform head = UI.HStack(parent, "Head", 16f, 0f, TextAnchor.MiddleLeft);
            head.Size(-1f, UITheme.Touch);
            HudKit.IconDisc(head, Icons.Exists(def.icon) ? def.icon : UITheme.CategoryIcon(def.cat), 84f, UITheme.CategoryColor(def.cat), UITheme.Ink);
            RectTransform col = UI.VStack(head, "Titles", 0f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            Text name = UI.Label(col, def.name, UITheme.H3, UITheme.Ink, true);
            name.BestFit(24);
            name.Size(-1f, 54f);
            RectTransform sub = UI.HStack(col, "Sub", 10f, 0f, TextAnchor.MiddleLeft);
            sub.Size(-1f, 40f);
            RectTransform chip = HudKit.HCard(sub, "Category", UITheme.WithAlpha(UITheme.CategoryColor(def.cat), 0.35f), 0f, 6f, 20f);
            HudKit.SetPadding(chip, 12, 14, 4, 4);
            UI.Line(chip, UITheme.CategoryName(def.cat), UITheme.Tiny, UITheme.Ink, true);
            if (!def.IsDeco)
            {
                RectTransform stars = UI.HStack(sub, "Level", 0f, 0f, TextAnchor.MiddleLeft);
                for (int i = 1; i <= Placed.MaxLevel; i++) HudKit.Ico(stars, i <= p.level ? "star" : "star_border", 32, i <= p.level ? UITheme.SunDark : UITheme.Disabled);
            }
            UI.IconButton(head, "close", Hide, ButtonStyle.Ghost).ClickSound = null;
            return head;
        }

        RectTransform Actions(Transform parent, Hud hud, Placed p, string removeWord)
        {
            RectTransform row = UI.HStack(parent, "Actions", 8f, 0f, TextAnchor.MiddleCenter);
            row.Size(-1f, 112f);
            BuildController b = hud.Session.Build;
            HudToolButton.Create(row, "open_with", "Move", () => b.BeginMove(p), false).Button.ClickSound = null;
            HudToolButton.Create(row, "content_copy", "Duplicate", () => b.Duplicate(p), false).Button.ClickSound = null;
            HudToolButton.Create(row, "my_location", "Find", () => hud.Session.Camera.FlyTo(p.dir, p.def.IsDeco ? 10f : 16f, 0.8f), false);
            // Removing sits apart from the everyday tools, at the far end, so a thumb reaching for Find cannot hit it.
            RectTransform gap = UI.Rect("Gap", row);
            LayoutElement gl = gap.Size(28f, -1f);
            gl.flexibleWidth = 1f;
            string label = hud.Session.Sandbox ? removeWord : removeWord + " +" + Economy.Format(p.SellValue);
            HudToolButton remove = HudToolButton.Create(row, "delete", label, () => Demolish(hud, p), false);
            remove.Tint(UITheme.Danger);
            remove.Button.ClickSound = null;
            if (hud.LeftHanded) { remove.Rt.SetAsFirstSibling(); gap.SetSiblingIndex(1); }
            return row;
        }

        void Demolish(Hud hud, Placed p)
        {
            BuildController b = hud.Session.Build;
            if (App.Settings != null && App.Settings.ConfirmDemolish)
            {
                string body = hud.Session.Sandbox ? "It will be gone for good (well, until you tap Undo)."
                    : "You will get " + Economy.Format(p.SellValue) + " back. Undo is there if you change your mind.";
                hud.Confirm.Open("Demolish " + p.def.name + "?", body, "Demolish", "Keep it", ButtonStyle.Danger, () => b.Demolish(p));
            }
            else b.Demolish(p);
        }

        // ------------------------------------------------------------------ decoration

        void BuildDeco(Hud hud, Placed p)
        {
            Place(Landscape ? 372f : Mathf.Min(MaxPortraitHeight, 372f));
            RectTransform col = UI.VStack(content, "Body", 8f, 0f);
            col.Stretch(20f, 12f, 20f, 16f);
            Head(col, p);
            RectTransform info = HudKit.VCard(col, "Info", UITheme.Paper, 16f, 0f);
            string appeal = p.def.appeal > 0f ? "+" + p.def.appeal.ToString("0.#") + " scenery" : p.def.appeal < 0f ? p.def.appeal.ToString("0.#") + " scenery" : "Just for looks";
            HudKit.StatRow(info, "local_florist", "Charm", appeal);
            UI.Spacer(col, 0f, 0f, true);
            Actions(col, hud, p, "Remove");
        }

        // ------------------------------------------------------------------ building

        void BuildFull(Hud hud, Placed p)
        {
            BuildingDef def = p.def;
            ResortSim sim = hud.Session.Sim;
            BuildController b = hud.Session.Build;
            Place(Landscape ? MaxHeight : Mathf.Min(MaxPortraitHeight, 900f));

            RectTransform col = UI.VStack(content, "Body", 6f, 0f);
            col.Stretch(20f, 12f, 20f, 14f);
            Head(col, p);

            ScrollRect scroll = UI.Scroll(col, "Details", true, out RectTransform list, 10f, 4f);
            LayoutElement sl = scroll.Size(-1f, -1f, -1f, 1f);
            sl.minHeight = 0f;

            if (!string.IsNullOrEmpty(def.desc)) HudKit.Para(list, def.desc, UITheme.Tiny, UITheme.InkSoft);

            // Live stats
            RectTransform stats = HudKit.VCard(list, "Stats", UITheme.Paper, 16f, 0f);
            if (def.capacity > 0)
            {
                guests = HudKit.StatRow(stats, "groups", def.IsPort ? "Ship size it can take" : "Guests inside", "");
                if (!def.IsPort) queue = HudKit.StatRow(stats, "hourglass_top", "Waiting outside", "");
            }
            if (!def.IsPort) visits = HudKit.StatRow(stats, "directions_walk", "Visits today", "");
            if (def.price > 0) income = HudKit.StatRow(stats, "payments", "Takings today", "");
            if (def.capacity > 0 && !def.IsPort) clean = HudKit.MeterRow(stats, "cleaning_services", "Cleanliness", UITheme.Teal);
            scenery = HudKit.MeterRow(stats, "local_florist", "Scenery here", UITheme.Success);
            RectTransform tag = HudKit.HCard(stats, "District", UITheme.WithAlpha(UITheme.Grape, 0.18f), 0f, 8f, 20f);
            HudKit.SetPadding(tag, 14, 14, 8, 8);
            HudKit.Ico(tag, "auto_awesome", 30, UITheme.Grape);
            UI.Line(tag, "District bonus: it matches the neighbourhood", UITheme.Tiny, UITheme.Grape, true);
            districtTag = tag.gameObject;
            districtTag.SetActive(false);

            // Pricing
            if (def.price > 0)
            {
                RectTransform price = HudKit.VCard(list, "Price", UITheme.Paper, 16f, 0f);
                HudKit.Header(price, def.IsStay ? "Price per night" : "Price per visit");
                RectTransform tiers = UI.HStack(price, "Tiers", 8f, 0f, TextAnchor.MiddleCenter);
                for (int i = 0; i < 3; i++)
                {
                    int tier = i;
                    int amount = Mathf.RoundToInt(def.price * Placed.PriceMultiplier(tier) * (1f + 0.2f * (p.level - 1)));
                    HudChip chip = HudChip.Create(tiers, Placed.PriceNames[i] + "  ·  " + Economy.Format(amount), null, () =>
                    {
                        sim.SetPrice(p, tier);
                        Haptics.Light();
                        Tick();
                    }, false, tier == 0 ? UITheme.Teal : tier == 1 ? UITheme.Ink : UITheme.Grape, UITheme.Tiny);
                    chip.Button.ClickSound = Sfx.Toggle;
                    chip.Rt.Size(-1f, -1f, 1f);
                    HudKit.SetPadding(chip.Rt, 8, 8, 0, 0);
                    priceChips[i] = chip;
                }
                HudKit.Para(price, "Cheap fills rooms and pleases everyone. Premium earns more per visit, but stings in an ordinary place and puts off bookings.", UITheme.Tiny);
            }

            // Upgrade
            if (p.level < Placed.MaxLevel)
            {
                RectTransform up = HudKit.VCard(list, "Upgrade", UITheme.Paper, 16f, 8f);
                upgrade = HudCostButton.Create(up, "Upgrade to level " + (p.level + 1), "upgrade", ButtonStyle.Secondary, () => b.Upgrade(p));
                upgrade.Button.ClickSound = null;
                upgrade.SetCost(sim.Sandbox ? 0 : p.UpgradeCost);
                // A greyed button that only buzzes leaves players guessing: say how far off they are.
                upgrade.Button.OnDeniedClick = () =>
                {
                    double shortBy = p.UpgradeCost - sim.Economy.Money;
                    if (shortBy > 0) HudUI.Toast("You need " + Economy.Format(shortBy) + " more for this upgrade.", "savings");
                };
                string gain = "";
                if (def.capacity > 0)
                {
                    int next = Mathf.RoundToInt(def.capacity * (1f + 0.5f * p.level));
                    gain = def.IsPort ? "Takes ships of " + next + " seats (now " + p.Capacity + ")" : "Room for " + next + " guests (now " + p.Capacity + ")";
                }
                if (def.price > 0) gain = gain.Length > 0 ? gain + "  ·  prices up a fifth" : "Prices up a fifth";
                gain = gain.Length > 0 ? gain + "  ·  a grander building" : "A grander building. Guests do notice.";
                upgradeNote = HudKit.Para(up, gain, UITheme.Tiny, UITheme.InkSoft, TextAnchor.MiddleCenter);
            }
            else
            {
                RectTransform max = HudKit.HCard(list, "Maxed", UITheme.WithAlpha(UITheme.Sun, 0.3f), 14f, 10f);
                HudKit.Ico(max, "emoji_events", 36, UITheme.SunDark);
                UI.Line(max, "Fully upgraded. It cannot get any fancier.", UITheme.Tiny, UITheme.Ink, true);
            }

            // Restyle
            if (def.tint && (sim.Data.Variants.Length > 1 || sim.Data.Themes.Length > 1))
            {
                RectTransform look = HudKit.VCard(list, "Look", UITheme.Paper, 16f, 0f);
                HudKit.Header(look, "Restyle");
                bool studio = App.Career != null;
                if (sim.Data.Variants.Length > 1)
                {
                    RectTransform swatches = HudStyle.Strip(look, "Colours", 2f);
                    selectVariant = HudStyle.VariantRow(swatches, sim.Data, p.variant, false, i => b.Restyle(p, i, p.theme), studio ? () => hud.OpenStudio(p) : (Action)null);
                }
                if (sim.Data.Themes.Length > 1)
                {
                    RectTransform themes = HudStyle.Strip(look, "Themes", 8f);
                    selectTheme = HudStyle.ThemeRow(themes, sim, p.theme, false, i => b.Restyle(p, p.variant, i));
                }

                // Style tools: design a scheme, carry a look from one building to another, or tidy up a street.
                RectTransform tools = HudStyle.Strip(look, "Tools", 8f);
                if (studio)
                {
                    HudChip design = HudChip.Create(tools, "Colour Studio", "palette", () => hud.OpenStudio(p), false, UITheme.Grape);
                    design.Button.ClickSound = Sfx.Open;
                }
                pasteChip = HudChip.Create(tools, "Paste look", "content_paste", () => b.PasteLook(p), false);
                pasteChip.Button.ClickSound = null;
                pasteDot = UI.Image(pasteChip.Rt, "Colour", UISprites.Circle, Color.white);
                pasteDot.Size(34f, 34f);
                pasteDot.transform.SetSiblingIndex(2);
                HudChip copy = HudChip.Create(tools, "Copy look", "content_copy", () => b.CopyLook(p), false);
                copy.Button.ClickSound = null;
                HudChip every = HudChip.Create(tools, "Every " + def.name, "select_all", () => b.MatchLook(p, true), false);
                every.Button.ClickSound = null;
                HudChip near = HudChip.Create(tools, "Match nearby", "blur_on", () => b.MatchLook(p, false, NearbyRadius), false);
                near.Button.ClickSound = null;
                HudKit.Para(look, "Copy a look, then paste it onto other buildings. Every / Nearby give matching buildings this look in one go (and one Undo).", UITheme.Tiny, UITheme.InkSoft);
            }

            Actions(col, hud, p, "Demolish");
        }

        /// <summary>Refreshes the live figures (called a few times a second while open).</summary>
        public void Tick()
        {
            Placed p = target;
            Hud hud = H;
            if (p == null || hud == null || hud.Session == null || signature == null) return;
            ResortSim sim = hud.Session.Sim;
            if (guests != null && p.occupants != lastGuests)
            {
                lastGuests = p.occupants;
                guests.text = p.def.IsPort ? p.Capacity + " seats" : p.occupants + " / " + p.Capacity;
            }
            if (queue != null && p.queue != lastQueue)
            {
                lastQueue = p.queue;
                queue.text = p.queue == 0 ? "Nobody" : HudKit.Int(p.queue);
                queue.color = p.queue > p.Capacity ? UITheme.CoralDark : UITheme.Ink;
            }
            if (visits != null && p.visitsToday != lastVisits) { lastVisits = p.visitsToday; visits.text = HudKit.Int(p.visitsToday); }
            int inc = Mathf.FloorToInt(p.incomeToday);
            if (income != null && inc != lastIncome) { lastIncome = inc; income.text = Economy.Format(inc); }
            if (clean != null) { clean.Value = p.cleanliness; clean.Color = HudKit.Meter(p.cleanliness); }
            if (scenery != null) scenery.Value = p.localAppeal;
            if (districtTag != null && p.districtBonus != lastDistrict || districtTag != null && lastTier == int.MinValue)
            {
                lastDistrict = p.districtBonus;
                districtTag.SetActive(p.districtBonus);
            }
            if (p.priceTier != lastTier)
            {
                lastTier = p.priceTier;
                for (int i = 0; i < priceChips.Length; i++) if (priceChips[i] != null) priceChips[i].Selected = i == p.priceTier;
            }
            if (upgrade != null) upgrade.Interactable = sim.Economy.CanAfford(p.UpgradeCost);
            SyncPaste(hud.Session.Build, p, sim.Data);
        }

        /// <summary>"Paste look" only shows while there is a copied look that differs from this building's, with a dot in its colours.</summary>
        void SyncPaste(BuildController b, Placed p, GameData data)
        {
            if (pasteChip == null) return;
            bool show = b.HasCopiedLook && (b.CopiedVariant != p.variant || b.CopiedTheme != p.theme);
            int key = show ? b.CopiedVariant * 64 + b.CopiedTheme : -1;
            if (key == lastPaste) return;
            lastPaste = key;
            pasteChip.Rt.gameObject.SetActive(show);
            if (show && b.CopiedVariant >= 0 && b.CopiedVariant < data.Variants.Length)
                pasteDot.color = HudKit.ParseHex(data.Variants[b.CopiedVariant].primary, UITheme.Cream);
        }
    }

    /// <summary>One guest, up close: who they are, how they feel, what they want and what they are muttering about.</summary>
    public sealed class GuestInspectorSheet : HudSheet
    {
        int index = -1, id;
        readonly TouristInfo info = new TouristInfo();
        Text nameText, sub, traitDesc, moodWord, activity, wallet, spent, stay, bond;
        Image faceDisc;
        Text faceIcon;
        UIBar mood;
        readonly UIBar[] needs = new UIBar[Need.Count];
        GameObject vip, bondRow;
        RectTransform thoughts;
        UIButton followButton;
        PlanetCamera cam;
        bool following;
        string thoughtKey;
        int lastBand = -1, lastCash = int.MinValue, lastSpent = int.MinValue, lastStay = int.MinValue;

        static Hud H => Hud.I;

        public void Open(int touristIndex, int touristId)
        {
            if (following && (touristIndex != index || touristId != id)) StopFollow();
            index = touristIndex; id = touristId;
            Show();
        }

        protected override void Compose()
        {
            Place(Landscape ? MaxHeight : Mathf.Min(MaxPortraitHeight, 880f));
            RectTransform col = UI.VStack(Panel, "Body", 6f, 0f);
            col.Stretch(20f, 12f, 20f, 14f);

            RectTransform head = UI.HStack(col, "Head", 16f, 0f, TextAnchor.MiddleLeft);
            head.Size(-1f, UITheme.Touch);
            faceDisc = HudKit.IconDisc(head, "sentiment_satisfied", 84f, UITheme.Success);
            faceIcon = HudKit.DiscIcon(faceDisc);
            RectTransform titles = UI.VStack(head, "Titles", 0f, 0f, TextAnchor.MiddleLeft);
            LayoutElement tl = titles.Size(-1f, -1f, 1f);
            tl.minWidth = 0f; tl.preferredWidth = 0f;
            nameText = UI.Label(titles, "", UITheme.H3, UITheme.Ink, true);
            nameText.BestFit(24);
            nameText.Size(-1f, 54f);
            RectTransform subRow = UI.HStack(titles, "Sub", 10f, 0f, TextAnchor.MiddleLeft);
            subRow.Size(-1f, 40f);
            Image badge = UI.Badge(subRow, "VIP", UITheme.Grape);
            vip = badge.gameObject;
            // The badge sizes itself; inside a layout row that job belongs to the row.
            ContentSizeFitter fitter = badge.GetComponent<ContentSizeFitter>();
            if (fitter != null) fitter.enabled = false;
            sub = UI.Line(subRow, "", UITheme.Tiny, UITheme.InkSoft, true);
            UI.IconButton(head, "close", Hide, ButtonStyle.Ghost).ClickSound = null;

            ScrollRect scroll = UI.Scroll(col, "Details", true, out RectTransform list, 10f, 4f);
            LayoutElement sl = scroll.Size(-1f, -1f, -1f, 1f);
            sl.minHeight = 0f;

            traitDesc = HudKit.Para(list, "", UITheme.Tiny, UITheme.InkSoft);

            RectTransform now = HudKit.HCard(list, "Activity", UITheme.WithAlpha(UITheme.Sky, 0.22f), 14f, 12f);
            HudKit.Ico(now, "directions_walk", 36, UITheme.Ink);
            activity = UI.Label(now, "", UITheme.Small, UITheme.Ink, true);
            LayoutElement al = activity.Size(-1f, -1f, 1f);
            al.minWidth = 0f;

            RectTransform feel = HudKit.VCard(list, "Feelings", UITheme.Paper, 16f, 0f);
            RectTransform moodRow = UI.HStack(feel, "Mood", 12f, 0f, TextAnchor.MiddleLeft);
            moodRow.Size(-1f, 52f);
            HudKit.Ico(moodRow, "favorite", 36, UITheme.InkSoft);
            moodWord = UI.Line(moodRow, "Happy", UITheme.Small, UITheme.Ink, true);
            moodWord.Size(250f, -1f);
            mood = UI.Bar(moodRow, UITheme.Success, 20f);
            mood.Size(-1f, 20f, 1f);
            for (int k = 0; k < Need.Count; k++) needs[k] = HudKit.MeterRow(feel, HudKit.NeedIcon(k), Need.Labels[k], UITheme.Teal);

            RectTransform facts = HudKit.VCard(list, "Facts", UITheme.Paper, 16f, 0f);
            wallet = HudKit.StatRow(facts, "account_balance_wallet", "Left in their wallet", "");
            spent = HudKit.StatRow(facts, "payments", "Spent so far", "");
            stay = HudKit.StatRow(facts, "schedule", "Holiday left", "");
            RectTransform br = UI.HStack(facts, "Bond", 12f, 0f, TextAnchor.MiddleLeft);
            br.Size(-1f, 52f);
            HudKit.Ico(br, "people", 36, UITheme.Coral);
            bond = UI.Label(br, "", UITheme.Small, UITheme.Ink);
            bond.BestFit(20);
            LayoutElement bl = bond.Size(-1f, 48f, 1f);
            bl.minWidth = 0f; bl.preferredWidth = 0f;
            bondRow = br.gameObject;

            thoughts = UI.VStack(list, "Thoughts", 8f, 0f, TextAnchor.UpperLeft);

            followButton = UI.Button(col, "Follow", "videocam", ButtonStyle.Primary, ToggleFollow);
            thoughtKey = null; lastBand = -1; lastCash = lastSpent = lastStay = int.MinValue;
            PaintFollow();
        }

        protected override void Refresh()
        {
            thoughtKey = null; lastBand = -1; lastCash = lastSpent = lastStay = int.MinValue;
            PaintFollow();
            Tick();
        }

        protected override void OnHide()
        {
            StopFollow();
            int was = index;
            index = -1;
            Hud hud = H;
            if (was >= 0 && hud != null && hud.Session != null && hud.Session.Build.SelectedTourist == was) hud.Session.Build.SelectTourist(-1);
        }

        // ------------------------------------------------------------------ follow

        void ToggleFollow() { if (following) StopFollow(); else StartFollow(); }

        public void StartFollow()
        {
            Hud hud = H;
            if (hud == null || hud.Session == null || index < 0) return;
            TouristSim t = hud.Session.Sim.Tourists;
            int i = index, guestId = id;
            if (!t.Alive(i, guestId)) return;
            if (cam != null) cam.FollowEnded -= OnFollowEnded;
            cam = hud.Session.Camera;
            cam.Follow(() => t.Pos[i], () => t.Alive(i, guestId), 9f);
            cam.FollowEnded += OnFollowEnded;
            following = true;
            Audio.Play(Sfx.Camera, 0.7f);
            PaintFollow();
        }

        void StopFollow()
        {
            PlanetCamera c = cam;
            bool was = following;
            following = false;
            if (c != null)
            {
                c.FollowEnded -= OnFollowEnded;
                if (was && c.Following) c.StopFollow();
            }
            cam = null;
            PaintFollow();
        }

        void OnFollowEnded()
        {
            // The player dragged the view away, or the guest went home.
            following = false;
            if (cam != null) cam.FollowEnded -= OnFollowEnded;
            cam = null;
            PaintFollow();
        }

        void PaintFollow()
        {
            if (followButton == null) return;
            followButton.SetStyle(following ? ButtonStyle.Dark : ButtonStyle.Primary);
            followButton.SetLabel(following ? "Stop following" : "Follow");
            followButton.SetIcon(following ? "videocam_off" : "videocam");
        }

        // ------------------------------------------------------------------ live data

        public void Tick()
        {
            Hud hud = H;
            if (index < 0 || hud == null || hud.Session == null || nameText == null) return;
            TouristSim t = hud.Session.Sim.Tourists;
            if (!t.Alive(index, id)) return; // the controller deselects and this sheet closes itself
            t.Describe(index, info);

            HudKit.SetText(nameText, info.name);
            HudKit.SetText(sub, string.IsNullOrEmpty(info.trait) ? info.species : info.species + "  ·  " + info.trait);
            HudKit.SetText(traitDesc, info.traitDesc ?? "");
            if (vip.activeSelf != info.vip) vip.SetActive(info.vip);
            HudKit.SetText(activity, info.activity);

            int band = HudKit.MoodBand(info.happy);
            if (band != lastBand)
            {
                lastBand = band;
                faceIcon.SetIcon(HudKit.MoodIcon(info.happy));
                faceDisc.color = HudKit.MoodColor(info.happy);
                moodWord.text = HudKit.MoodWord(info.happy);
                mood.Color = HudKit.MoodColor(info.happy);
            }
            mood.Value = info.happy / 100f;
            for (int k = 0; k < Need.Count; k++)
            {
                float v = Mathf.Clamp01(info.needs[k] / 100f);
                needs[k].Value = v;
                needs[k].Color = HudKit.Meter(v);
            }

            int cash = Mathf.FloorToInt(info.cash), sp = Mathf.FloorToInt(info.spent);
            if (cash != lastCash) { lastCash = cash; wallet.text = Economy.Format(cash); }
            if (sp != lastSpent) { lastSpent = sp; spent.text = Economy.Format(sp); }
            int stayKey = Mathf.RoundToInt(info.stayLeft / GameClock.DayLength * 24f);
            if (stayKey != lastStay) { lastStay = stayKey; stay.text = HudKit.GameSpan(info.stayLeft); }

            bool hasBond = !string.IsNullOrEmpty(info.partner) && !string.IsNullOrEmpty(info.bond);
            if (bondRow.activeSelf != hasBond) bondRow.SetActive(hasBond);
            if (hasBond) HudKit.SetText(bond, info.bond + ": " + info.partner);

            // Thought bubbles only change now and then; rebuild them when they do.
            string key = info.thoughts.Count == 0 ? "" : info.thoughts.Count + info.thoughts[0];
            if (key != thoughtKey)
            {
                thoughtKey = key;
                HudKit.Wipe(thoughts);
                if (info.thoughts.Count > 0) HudKit.Header(thoughts, "On their mind");
                for (int i = 0; i < info.thoughts.Count; i++)
                {
                    RectTransform bubble = HudKit.HCard(thoughts, "Thought", i == 0 ? UITheme.Paper : UITheme.WithAlpha(UITheme.Paper, 0.6f), 14f, 10f, 26f);
                    HudKit.Ico(bubble, "chat_bubble", 30, i == 0 ? UITheme.Coral : UITheme.Disabled);
                    Text line = HudKit.Para(bubble, "“" + info.thoughts[i] + "”", UITheme.Tiny, i == 0 ? UITheme.Ink : UITheme.InkSoft);
                    LayoutElement ll = line.Size(-1f, -1f, 1f);
                    ll.minWidth = 0f;
                }
            }
        }
    }

    /// <summary>"Are you sure?" for the few actions that deserve it.</summary>
    public sealed class HudConfirmCard : HudModal
    {
        string title, body, yes, no;
        ButtonStyle style;
        Action action;

        public void Open(string title, string body, string confirmLabel, string cancelLabel, ButtonStyle confirmStyle, Action onConfirm)
        {
            this.title = title; this.body = body; yes = confirmLabel; no = cancelLabel; style = confirmStyle; action = onConfirm;
            Show();
        }

        protected override void Compose()
        {
            if (title == null) return;
            RectTransform card = HudKit.ModalCard(Safe, "Confirm", CardWidth(820f));
            Text t = UI.Label(card, title, UITheme.H3, UITheme.Ink, true, TextAnchor.MiddleCenter);
            t.lineSpacing = 0.95f;
            if (!string.IsNullOrEmpty(body)) HudKit.Para(card, body, UITheme.Body, UITheme.InkSoft, TextAnchor.MiddleCenter);
            RectTransform row = UI.HStack(card, "Buttons", 12f, 0f, TextAnchor.MiddleCenter);
            row.Size(-1f, UITheme.Touch);
            UIButton cancel = UI.Button(row, no ?? "Cancel", null, ButtonStyle.Ghost, Hide);
            cancel.Size(-1f, -1f, 1f);
            cancel.ClickSound = Sfx.Back;
            Action act = action;
            UIButton ok = UI.Button(row, yes ?? "OK", null, style, () => { Hide(); act?.Invoke(); });
            ok.Size(-1f, -1f, 1f);
            if (Hud.I != null && Hud.I.LeftHanded) cancel.transform.SetAsLastSibling();
        }
    }
}
