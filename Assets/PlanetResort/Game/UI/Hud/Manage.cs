using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// The resort office: one card, seven tabs. Everything a manager might want to look at, nothing they
    /// have to babysit. Tabs: overview, finance, packages, ads, staff, reviews, radio.
    /// </summary>
    public sealed class ManageScreen : HudModal
    {
        static readonly string[] TabIds = { "overview", "finance", "packages", "ads", "staff", "reviews", "radio" };
        static readonly string[] TabNames = { "Overview", "Finance", "Packages", "Adverts", "Staff", "Reviews", "Radio" };
        static readonly string[] TabIcons = { "dashboard", "payments", "luggage", "campaign", "engineering", "reviews", "radio" };

        string tab = "overview";
        RectTransform list;
        ScrollRect scroll;
        readonly List<HudChip> chips = new List<HudChip>();
        readonly List<Action> live = new List<Action>();
        float cardWidth;
        int ticks, reviewCount = -1, radioVersion = -1, adCount = -1;

        static Hud H => Hud.I;
        static ResortSim Sim => Hud.I != null && Hud.I.Session != null ? Hud.I.Session.Sim : null;

        public void Open(string which = null)
        {
            if (which == "prices") which = "finance";
            if (which != null && Array.IndexOf(TabIds, which) >= 0) tab = which;
            Show();
        }

        protected override void Compose()
        {
            cardWidth = Landscape ? Mathf.Min(1500f, Area.x - 96f) : Area.x - 40f;
            float height = Landscape ? Area.y - 60f : Mathf.Min(Area.y - 150f, 1760f);
            RectTransform card = HudKit.Surface(Safe, "Office", UITheme.Cream);
            card.Pin(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cardWidth, height));
            // A tall card's close button is a long reach for a thumb: pulling the card down also closes it.
            SheetSwipe.Attach(card, Hide);

            RectTransform body = UI.VStack(card, "Body", 6f, 0f);
            body.Stretch(20f, 14f, 20f, 16f);

            RectTransform head = UI.HStack(body, "Head", 14f, 0f, TextAnchor.MiddleLeft);
            head.Size(-1f, UITheme.Touch);
            HudKit.IconDisc(head, "insights", 76f, UITheme.Coral);
            HudKit.Title(head, "Resort Office", UITheme.H3, 60f);
            UI.IconButton(head, "close", Hide, ButtonStyle.Ghost).ClickSound = null;

            RectTransform strip = HudStyle.Strip(body, "Tabs", 6f);
            chips.Clear();
            for (int i = 0; i < TabIds.Length; i++)
            {
                string id = TabIds[i];
                HudChip chip = HudChip.Create(strip, TabNames[i], TabIcons[i], () => SelectTab(id), false, UITheme.Coral);
                chip.Button.ClickSound = Sfx.Tab;
                chips.Add(chip);
            }

            scroll = UI.Scroll(body, "List", true, out list, 12f, 4f);
            LayoutElement sl = scroll.Size(-1f, -1f, -1f, 1f);
            sl.minHeight = 0f;
            Fill();
            if (H != null) H.SetTarget("manage.card", card);
        }

        void SelectTab(string id)
        {
            if (tab == id) return;
            tab = id;
            list.anchoredPosition = Vector2.zero;
            scroll.StopMovement();
            Fill();
        }

        /// <summary>Rebuilds the current tab's content.</summary>
        void Fill()
        {
            if (list == null) return;
            HudKit.Wipe(list);
            live.Clear();
            for (int i = 0; i < chips.Count; i++) chips[i].Selected = TabIds[i] == tab;
            ResortSim sim = Sim;
            if (sim == null) return;
            reviewCount = sim.Progress.Reviews.Count;
            radioVersion = H.Radio.LogVersion;
            adCount = sim.Ads.Count;
            switch (tab)
            {
                case "finance": Finance(sim); break;
                case "packages": Packages(sim); break;
                case "ads": Adverts(sim); break;
                case "staff": Staff(sim); break;
                case "reviews": Reviews(sim); break;
                case "radio": RadioLog(); break;
                default: Overview(sim); break;
            }
            RunLive();
        }

        void RunLive() { for (int i = 0; i < live.Count; i++) live[i](); }

        /// <summary>Keeps the visible figures current (about once a second) without rebuilding anything under the player's finger.</summary>
        public void Tick()
        {
            if (++ticks % 5 != 0 || list == null) return;
            ResortSim sim = Sim;
            if (sim == null) return;
            bool stale = (tab == "reviews" && sim.Progress.Reviews.Count != reviewCount)
                || (tab == "radio" && H.Radio.LogVersion != radioVersion)
                || (tab == "ads" && sim.Ads.Count != adCount);
            if (stale && !TouchInput.AnyTouchDown && Input.touchCount == 0 && !Input.GetMouseButton(0)) { Fill(); return; }
            RunLive();
        }

        // ------------------------------------------------------------------ building blocks

        RectTransform Card(string name, float padding = 20f, float spacing = 6f) => HudKit.VCard(list, name, UITheme.Paper, padding, spacing);

        static RectTransform CardHead(Transform card, string icon, Color disc, string title, out RectTransform right)
        {
            RectTransform head = UI.HStack(card, "Head", 14f, 0f, TextAnchor.MiddleLeft);
            HudKit.IconDisc(head, Icons.Exists(icon) ? icon : "label", 68f, disc);
            Text t = UI.Label(head, title, UITheme.Body, UITheme.Ink, true);
            t.BestFit(22);
            LayoutElement le = t.Size(-1f, 68f, 1f);
            le.minWidth = 0f; le.preferredWidth = 0f;
            right = UI.HStack(head, "Right", 8f, 0f, TextAnchor.MiddleRight);
            return head;
        }

        static void Tag(Transform parent, string text, Color color)
        {
            RectTransform tag = HudKit.HCard(parent, "Tag", color, 0f, 6f, 20f);
            HudKit.SetPadding(tag, 14, 14, 6, 6);
            UI.Line(tag, text, UITheme.Tiny, UITheme.White, true);
        }

        static RectTransform Facts(Transform parent)
        {
            RectTransform row = UI.HStack(parent, "Facts", 22f, 0f, TextAnchor.MiddleLeft);
            row.Size(-1f, 48f);
            return row;
        }

        static Text Fact(Transform row, string icon, string text)
        {
            RectTransform f = UI.HStack(row, "Fact", 8f, 0f, TextAnchor.MiddleLeft);
            if (icon == null) HudKit.Coin(f, 32f); else HudKit.Ico(f, icon, 32, UITheme.InkSoft);
            return UI.Line(f, text, UITheme.Tiny, UITheme.Ink, true);
        }

        void Empty(string icon, string text)
        {
            RectTransform box = UI.VStack(list, "Empty", 12f, 40f, TextAnchor.MiddleCenter, false);
            HudKit.Ico(box, icon, 96, UITheme.Disabled);
            Text t = UI.Label(box, text, UITheme.Small, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
            t.Size(Mathf.Min(700f, cardWidth - 140f), -1f);
        }

        // ------------------------------------------------------------------ overview

        void Overview(ResortSim sim)
        {
            Progression pr = sim.Progress;

            RectTransform lv = Card("Level");
            RectTransform row = UI.HStack(lv, "Row", 18f, 0f, TextAnchor.MiddleLeft);
            Image disc = UI.Image(row, "Disc", UISprites.Circle, UITheme.Teal);
            disc.Size(104f, 104f);
            Text num = UI.Line(disc.transform, "", UITheme.H2, UITheme.White, true, TextAnchor.MiddleCenter);
            num.rectTransform.Stretch();
            RectTransform col = UI.VStack(row, "Text", 6f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            Text title = UI.Label(col, "", UITheme.Body, UITheme.Ink, true);
            UIBar xp = UI.Bar(col, UITheme.Teal, 22f);
            Text xpText = UI.Line(col, "", UITheme.Tiny, UITheme.InkSoft);
            int shownLevel = -1, shownXp = -1;
            live.Add(() =>
            {
                if (pr.Level != shownLevel)
                {
                    shownLevel = pr.Level;
                    num.text = HudKit.Int(pr.Level);
                    title.text = "Level " + pr.Level + "  ·  " + pr.LevelTitle;
                }
                xp.Value = pr.LevelProgress;
                if (pr.Xp != shownXp)
                {
                    shownXp = pr.Xp;
                    xpText.text = (pr.Xp - pr.XpForCurrent) + " / " + Mathf.Max(1, pr.XpForNext - pr.XpForCurrent) + " XP towards level " + (pr.Level + 1);
                }
            });

            RectTransform rep = Card("Reputation");
            RectTransform rrow = UI.HStack(rep, "Row", 14f, 0f, TextAnchor.MiddleLeft);
            rrow.Size(-1f, 60f);
            if (pr.RatingCount > 0)
            {
                HudKit.Stars(rrow, pr.Rating, 48);
                UI.Line(rrow, pr.Rating.ToString("0.0"), UITheme.Body, UITheme.Ink, true);
                UI.Line(rrow, pr.RatingCount == 1 ? "from 1 review" : "from " + pr.RatingCount + " reviews", UITheme.Tiny, UITheme.InkSoft);
            }
            else
            {
                HudKit.Stars(rrow, 0f, 48);
                UI.Line(rrow, "No reviews yet. The galaxy holds its breath.", UITheme.Tiny, UITheme.InkSoft);
            }

            // The planet's three star goals, the next Resort Awards and the board's tally.
            GoalsKit.PlanetCard(list, sim, live);

            RectTransform guests = Card("Guests", 20f, 0f);
            Text now = HudKit.StatRow(guests, "groups", "Guests on the planet", "");
            Text ever = HudKit.StatRow(guests, "flight_land", "Welcomed so far", "");
            UIBar happy = HudKit.MeterRow(guests, "sentiment_satisfied", "Average mood", UITheme.Success, 300f);
            var needBars = new UIBar[Need.Count];
            for (int k = 0; k < Need.Count; k++) needBars[k] = HudKit.MeterRow(guests, HudKit.NeedIcon(k), Need.Labels[k], UITheme.Teal, 300f);
            int shownPop = -1, shownEver = -1;
            live.Add(() =>
            {
                TouristSim t = sim.Tourists;
                if (t.Population != shownPop) { shownPop = t.Population; now.text = t.Population.ToString(); }
                if (pr.LifetimeGuests != shownEver) { shownEver = pr.LifetimeGuests; ever.text = pr.LifetimeGuests.ToString(); }
                float h = t.Population > 0 ? t.AvgHappy / 100f : 0f;
                happy.Value = h; happy.Color = HudKit.MoodColor(h * 100f);
                for (int k = 0; k < Need.Count; k++)
                {
                    float v = t.Population > 0 ? Mathf.Clamp01(t.AvgNeeds[k] / 100f) : 0f;
                    needBars[k].Value = v; needBars[k].Color = HudKit.Meter(v);
                }
            });

            // Objectives: done, current, still to come.
            HudKit.Header(list, "Objectives");
            ObjectiveDef[] all = sim.Data.Objectives;
            for (int i = 0; i < all.Length; i++)
            {
                ObjectiveDef o = all[i];
                // Saves from before the objectives were reordered can have some done further down the list.
                bool done = pr.IsObjectiveDone(i), current = i == pr.ObjectiveIndex;
                RectTransform card = HudKit.HCard(list, "Objective", current ? UITheme.Paper : UITheme.WithAlpha(UITheme.Paper, 0.55f), 16f, 14f);
                HudKit.Ico(card, done ? "check_circle" : current ? "flag" : "radio_button_unchecked", 44, done ? UITheme.Teal : current ? UITheme.SunDark : UITheme.Disabled);
                RectTransform oc = UI.VStack(card, "Text", 4f, 0f, TextAnchor.MiddleLeft);
                LayoutElement ol = oc.Size(-1f, -1f, 1f);
                ol.minWidth = 0f; ol.preferredWidth = 0f;
                UI.Label(oc, o.title, UITheme.Small, current ? UITheme.Ink : UITheme.InkSoft, true);
                if (current)
                {
                    HudKit.Para(oc, o.desc, UITheme.Tiny, UITheme.InkSoft);
                    UIBar bar = UI.Bar(oc, UITheme.Sun, 16f);
                    Text count = UI.Line(oc, "", UITheme.Tiny, UITheme.InkSoft, true);
                    int shown = int.MinValue;
                    live.Add(() =>
                    {
                        bar.Value = sim.ObjectiveProgress(o, out int cur);
                        cur = Mathf.Min(cur, o.amount);
                        if (cur == shown) return;
                        shown = cur;
                        string text = ObjectiveChip.Describe(o, cur);
                        count.text = text;
                        count.gameObject.SetActive(text.Length > 0);
                    });
                }
                if (o.reward > 0 && !done) HudKit.Money(card, o.reward, UITheme.Tiny, current ? UITheme.Ink : UITheme.InkSoft);
            }
            if (pr.ObjectiveIndex >= all.Length && all.Length > 0)
                UI.Label(list, "Every objective complete. Frankly, we are running out of things to ask of you.", UITheme.Tiny, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
        }

        // ------------------------------------------------------------------ finance

        void Finance(ResortSim sim)
        {
            Economy eco = sim.Economy;

            RectTransform sum = Card("Summary", 20f, 0f);
            Text balance = HudKit.StatRow(sum, "account_balance_wallet", "In the bank", "");
            Text today = HudKit.StatRow(sum, "today", "Today so far", "");
            Text yday = HudKit.StatRow(sum, "history", "Yesterday", "");
            live.Add(() =>
            {
                balance.text = sim.Sandbox ? "Unlimited" : Economy.Format(eco.Money);
                balance.color = eco.Money < 0 && !sim.Sandbox ? UITheme.Danger : UITheme.Ink;
                float t = Economy.Sum(eco.IncomeToday) - Economy.Sum(eco.ExpenseToday);
                float y = Economy.Sum(eco.IncomeYesterday) - Economy.Sum(eco.ExpenseYesterday);
                today.text = HudKit.Signed(t); today.color = t < 0f ? UITheme.CoralDark : UITheme.TealDark;
                yday.text = HudKit.Signed(y); yday.color = y < 0f ? UITheme.CoralDark : UITheme.TealDark;
            });

            // One switch for every till on the planet.
            int priced = 0;
            foreach (Placed p in sim.World.Items) if (p.def.price > 0) priced++;
            if (priced > 0)
            {
                RectTransform prices = Card("Prices", 20f, 0f);
                HudKit.Header(prices, "House prices");
                HudKit.Para(prices, "Set every venue at once. Cheap keeps the crowds sweet; premium keeps the accountant sweet.", UITheme.Tiny);
                RectTransform tiers = UI.HStack(prices, "Tiers", 8f, 0f, TextAnchor.MiddleCenter);
                var tierChips = new HudChip[3];
                for (int i = 0; i < 3; i++)
                {
                    int tier = i;
                    tierChips[i] = HudChip.Create(tiers, Placed.PriceNames[i], null, () =>
                    {
                        foreach (Placed p in sim.World.Items) if (p.def.price > 0 && p.priceTier != tier) sim.SetPrice(p, tier);
                        Haptics.Light();
                        RunLive();
                    }, false, tier == 0 ? UITheme.Teal : tier == 1 ? UITheme.Ink : UITheme.Grape);
                    tierChips[i].Button.ClickSound = Sfx.Toggle;
                    tierChips[i].Rt.Size(-1f, -1f, 1f);
                }
                live.Add(() =>
                {
                    int common = -1; bool mixed = false;
                    foreach (Placed p in sim.World.Items)
                    {
                        if (p.def.price <= 0) continue;
                        if (common < 0) common = p.priceTier; else if (common != p.priceTier) mixed = true;
                    }
                    for (int i = 0; i < 3; i++) tierChips[i].Selected = !mixed && common == i;
                });
            }

            Ledgers("Income", Ledger.IncomeNames, eco.IncomeToday, eco.IncomeYesterday, UITheme.Teal);
            Ledgers("Costs", Ledger.ExpenseNames, eco.ExpenseToday, eco.ExpenseYesterday, UITheme.Coral);
        }

        void Ledgers(string title, string[] names, float[] today, float[] yesterday, Color color)
        {
            RectTransform card = Card(title, 20f, 2f);
            RectTransform head = UI.HStack(card, "Head", 8f, 0f, TextAnchor.MiddleLeft);
            head.Size(-1f, 44f);
            Text h = UI.Line(head, title.ToUpperInvariant(), UITheme.Tiny, UITheme.InkSoft, true);
            h.Size(-1f, -1f, 1f);
            UI.Line(head, "today", UITheme.Tiny, UITheme.InkSoft, true, TextAnchor.MiddleRight).Size(130f, -1f);
            UI.Line(head, "yesterday", UITheme.Tiny, UITheme.InkSoft, false, TextAnchor.MiddleRight).Size(140f, -1f);

            int n = Mathf.Min(names.Length, today.Length);
            var bars = new UIBar[n]; var ghosts = new UIBar[n];
            var now = new Text[n]; var then = new Text[n];
            var shownNow = new int[n]; var shownThen = new int[n];
            float labelWidth = Mathf.Clamp(cardWidth * 0.3f, 220f, 330f);
            for (int i = 0; i < n; i++)
            {
                RectTransform row = UI.HStack(card, names[i], 12f, 0f, TextAnchor.MiddleLeft);
                row.Size(-1f, 52f);
                Text l = UI.Label(row, names[i], UITheme.Tiny, UITheme.Ink);
                l.BestFit(18);
                l.Size(labelWidth, 48f);
                RectTransform pair = UI.VStack(row, "Bars", 4f, 0f, TextAnchor.MiddleLeft);
                LayoutElement pl = pair.Size(-1f, -1f, 1f);
                pl.minWidth = 0f; pl.preferredWidth = 0f;
                bars[i] = UI.Bar(pair, color, 18f);
                ghosts[i] = UI.Bar(pair, UITheme.Disabled, 8f);
                now[i] = UI.Line(row, "", UITheme.Tiny, UITheme.Ink, true, TextAnchor.MiddleRight);
                now[i].Size(130f, -1f);
                then[i] = UI.Line(row, "", UITheme.Tiny, UITheme.InkSoft, false, TextAnchor.MiddleRight);
                then[i].Size(140f, -1f);
                shownNow[i] = shownThen[i] = int.MinValue;
            }
            UI.Divider(card);
            Text totalNow, totalThen;
            {
                RectTransform row = UI.HStack(card, "Total", 12f, 0f, TextAnchor.MiddleLeft);
                row.Size(-1f, 52f);
                Text l = UI.Line(row, "Total", UITheme.Tiny, UITheme.Ink, true);
                l.Size(-1f, -1f, 1f);
                totalNow = UI.Line(row, "", UITheme.Tiny, UITheme.Ink, true, TextAnchor.MiddleRight);
                totalNow.Size(130f, -1f);
                totalThen = UI.Line(row, "", UITheme.Tiny, UITheme.InkSoft, false, TextAnchor.MiddleRight);
                totalThen.Size(140f, -1f);
            }
            int shownTotalNow = int.MinValue, shownTotalThen = int.MinValue;
            live.Add(() =>
            {
                float max = 1f;
                for (int i = 0; i < n; i++) max = Mathf.Max(max, Mathf.Max(today[i], yesterday[i]));
                for (int i = 0; i < n; i++)
                {
                    bars[i].Value = Mathf.Max(0f, today[i]) / max;
                    ghosts[i].Value = Mathf.Max(0f, yesterday[i]) / max;
                    int a = Mathf.RoundToInt(today[i]), b = Mathf.RoundToInt(yesterday[i]);
                    if (a != shownNow[i]) { shownNow[i] = a; now[i].text = Economy.Format(a); }
                    if (b != shownThen[i]) { shownThen[i] = b; then[i].text = Economy.Format(b); }
                }
                int ta = Mathf.RoundToInt(Economy.Sum(today)), tb = Mathf.RoundToInt(Economy.Sum(yesterday));
                if (ta != shownTotalNow) { shownTotalNow = ta; totalNow.text = Economy.Format(ta); }
                if (tb != shownTotalThen) { shownTotalThen = tb; totalThen.text = Economy.Format(tb); }
            });
        }

        // ------------------------------------------------------------------ packages

        void Packages(ResortSim sim)
        {
            HudKit.Para(list, "The holiday you sell decides who turns up, how long they stay and what they pay on the way in.", UITheme.Tiny);
            PackageDef[] all = sim.Data.Packages;
            for (int i = 0; i < all.Length; i++)
            {
                PackageDef p = all[i];
                int index = i;
                bool current = sim.Package == p;
                bool unlocked = sim.Progress.Unlocked(p.unlock, sim.Sandbox);
                RectTransform card = Card("Package " + p.id);
                if (current) HudKit.CardBody(card).color = Color.Lerp(UITheme.Paper, UITheme.Teal, 0.18f);
                CardHead(card, p.icon, unlocked ? UITheme.Coral : UITheme.Disabled, p.name, out RectTransform right);
                if (current) Tag(right, "On sale", UITheme.Teal);
                if (!string.IsNullOrEmpty(p.desc)) HudKit.Para(card, p.desc, UITheme.Tiny);
                RectTransform facts = Facts(card);
                Fact(facts, null, Economy.Format(p.fare) + " a head");
                Fact(facts, "schedule", "Stay " + HudKit.Days(p.stay));
                if (p.wealth > 1.15f) Fact(facts, "diamond", "Big spenders"); else if (p.wealth < 0.85f) Fact(facts, "savings", "Careful spenders");
                if (current) continue;
                UIButton b = UI.Button(card, unlocked ? "Sell this holiday" : "Unlocks at level " + p.unlock, unlocked ? "luggage" : "lock", ButtonStyle.Secondary, () =>
                {
                    if (!sim.SetPackage(index)) { Audio.Play(Sfx.Deny, 0.6f); return; }
                    Haptics.Success();
                    HudUI.Toast("Now selling: " + p.name, "luggage");
                    Fill();
                });
                b.Interactable = unlocked;
            }
        }

        // ------------------------------------------------------------------ adverts

        void Adverts(ResortSim sim)
        {
            HudKit.Para(list, "A campaign brings more ships for a few days. Make sure there are beds for the people on them.", UITheme.Tiny);
            foreach (AdDef def in sim.Data.Ads)
            {
                AdDef ad = def;
                bool unlocked = sim.Progress.Unlocked(ad.unlock, sim.Sandbox);
                ActiveAd running = null;
                foreach (ActiveAd a in sim.Ads) if (a.def == ad) running = a;
                RectTransform card = Card("Ad " + ad.id);
                CardHead(card, ad.icon, unlocked ? UITheme.Grape : UITheme.Disabled, ad.name, out RectTransform right);
                if (running != null) Tag(right, "Running", UITheme.Grape);
                if (!string.IsNullOrEmpty(ad.desc)) HudKit.Para(card, ad.desc, UITheme.Tiny);
                RectTransform facts = Facts(card);
                if (!sim.Sandbox) Fact(facts, null, Economy.Format(ad.cost));
                Fact(facts, "schedule", "Runs " + HudKit.Days(ad.days));
                Fact(facts, "rocket_launch", "+" + Mathf.RoundToInt(ad.boost * 100f) + "% arrivals");

                if (running != null)
                {
                    UIBar bar = UI.Bar(card, UITheme.Grape, 18f);
                    Text leftText = UI.Line(card, "", UITheme.Tiny, UITheme.InkSoft, true);
                    int shown = -1;
                    float total = Mathf.Max(1f, ad.days * GameClock.DayLength);
                    live.Add(() =>
                    {
                        bar.Value = Mathf.Clamp01(running.left / total);
                        int key = Mathf.RoundToInt(running.left / GameClock.DayLength * 24f);
                        if (key == shown) return;
                        shown = key;
                        leftText.text = HudKit.GameSpan(running.left) + " left";
                    });
                    continue;
                }
                if (!unlocked)
                {
                    UI.Button(card, "Unlocks at level " + ad.unlock, "lock", ButtonStyle.Secondary).Interactable = false;
                    continue;
                }
                HudCostButton launch = HudCostButton.Create(card, "Launch campaign", "campaign", ButtonStyle.Secondary, () =>
                {
                    if (!sim.StartAd(ad))
                    {
                        Audio.Play(Sfx.Deny, 0.6f);
                        HudUI.Toast("Not enough money for " + ad.name, "money_off");
                        return;
                    }
                    Audio.Play(Sfx.Whoosh);
                    Haptics.Success();
                    Fill();
                });
                launch.SetCost(sim.Sandbox ? 0 : ad.cost);
                live.Add(() => launch.Interactable = sim.Economy.CanAfford(ad.cost));
            }
        }

        // ------------------------------------------------------------------ staff

        void Staff(ResortSim sim)
        {
            StaffManager staff = sim.Staff;
            HudKit.Para(list, "Staff hire, rota and sack themselves, and the rota follows the crowd: a quiet resort pays a small wage bill. All you choose is how many hands each guest gets.", UITheme.Tiny);

            RectTransform sum = Card("Payroll", 20f, 0f);
            Text employed = HudKit.StatRow(sum, "badge", "On the payroll", "");
            Text needed = HudKit.StatRow(sum, "assignment", "Jobs to cover", "");
            Text wages = HudKit.StatRow(sum, "payments", "Wages", "");
            int shownEmployed = -1, shownNeeded = -1;
            live.Add(() =>
            {
                if (staff.Employed == shownEmployed && staff.Required == shownNeeded) return;
                shownEmployed = staff.Employed; shownNeeded = staff.Required;
                employed.text = staff.Employed.ToString();
                needed.text = staff.Required.ToString();
                wages.text = Economy.Format(staff.WagesPerDay) + " a day";
            });

            string[] icons = { "person", "people", "groups" };
            for (int i = 0; i < StaffManager.PolicyNames.Length && i < 3; i++)
            {
                int policy = i;
                bool current = staff.Policy == i;
                RectTransform card = Card("Policy " + i);
                if (current) HudKit.CardBody(card).color = Color.Lerp(UITheme.Paper, UITheme.Teal, 0.18f);
                CardHead(card, icons[i], current ? UITheme.Teal : UITheme.InkSoft, StaffManager.PolicyNames[i], out RectTransform right);
                if (current) Tag(right, "Current", UITheme.Teal);
                HudKit.Para(card, StaffManager.PolicyDesc[i], UITheme.Tiny);
                int would = staff.EmployedFor(i);
                RectTransform facts = Facts(card);
                Fact(facts, "badge", would + " staff");
                Fact(facts, null, Economy.Format(would * StaffManager.WagePerStaffDay) + " a day");
                if (current) continue;
                UI.Button(card, "Switch to this", "check", ButtonStyle.Secondary, () =>
                {
                    sim.SetStaffPolicy(policy);
                    Haptics.Success();
                    Fill();
                });
            }
        }

        // ------------------------------------------------------------------ reviews

        void Reviews(ResortSim sim)
        {
            List<Review> reviews = sim.Progress.Reviews;
            if (reviews.Count == 0)
            {
                Empty("rate_review", "No reviews yet. Guests write one on the way home, and they do not hold back.");
                return;
            }
            for (int i = 0; i < reviews.Count; i++)
            {
                Review r = reviews[i];
                if (r == null) continue;
                RectTransform card = Card("Review");
                RectTransform head = UI.HStack(card, "Head", 12f, 0f, TextAnchor.MiddleLeft);
                head.Size(-1f, 44f);
                HudKit.Stars(head, r.stars, 36);
                UI.Spacer(head, 0f, 0f, true);
                UI.Line(head, "Day " + (r.day + 1), UITheme.Tiny, UITheme.InkSoft, false, TextAnchor.MiddleRight);
                HudKit.Para(card, "“" + r.text + "”", UITheme.Small, UITheme.Ink);
                string by = string.IsNullOrEmpty(r.species) ? r.author : r.author + "  ·  " + r.species;
                UI.Line(card, by ?? "", UITheme.Tiny, UITheme.InkSoft, true);
            }
        }

        // ------------------------------------------------------------------ radio log

        void RadioLog()
        {
            List<RadioEntry> log = H.Radio.Log;
            if (log.Count == 0)
            {
                Empty("radio", "Nothing on the airwaves yet. The DJ is still finding the microphone.");
                return;
            }
            for (int i = 0; i < log.Count; i++)
            {
                RectTransform card = HudKit.HCard(list, "Line", UITheme.Paper, 16f, 14f);
                HudKit.IconDisc(card, "radio", 56f, i == 0 ? UITheme.Coral : UITheme.Disabled);
                RectTransform col = UI.VStack(card, "Text", 2f, 0f, TextAnchor.MiddleLeft);
                LayoutElement cl = col.Size(-1f, -1f, 1f);
                cl.minWidth = 0f; cl.preferredWidth = 0f;
                UI.Line(col, log[i].stamp, UITheme.Tiny, UITheme.InkSoft, true);
                HudKit.Para(col, log[i].text, UITheme.Small, UITheme.Ink);
            }
        }
    }
}
