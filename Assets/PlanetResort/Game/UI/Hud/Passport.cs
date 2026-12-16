using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Little pieces the Passport screen, the stamp card and the HUD button share.</summary>
    public static class PassportKit
    {
        public static readonly string[] Chapters = { "builder", "host", "tycoon", "designer", "explorer", "postcards", "trophies" };
        static readonly string[] ChapterNames = { "Builder", "Host", "Tycoon", "Designer", "Explorer", "Postcards", "Trophies" };
        static readonly string[] ChapterIcons = { "construction", "room_service", "payments", "palette", "travel_explore", "mail", "emoji_events" };

        public static string ChapterName(string chapter)
        {
            int i = Array.IndexOf(Chapters, chapter);
            return i >= 0 ? ChapterNames[i] : "Other";
        }

        public static string ChapterIcon(string chapter)
        {
            int i = Array.IndexOf(Chapters, chapter);
            return i >= 0 ? ChapterIcons[i] : "local_activity";
        }

        public static Color ChapterColor(string chapter)
        {
            switch (chapter)
            {
                case "builder": return UITheme.Sky;
                case "host": return UITheme.Coral;
                case "tycoon": return UITheme.SunDark;
                case "designer": return UITheme.Grape;
                case "explorer": return UITheme.Teal;
                case "postcards": return UITheme.CoralDark;
                case "trophies": return UITheme.Trophy;
                default: return UITheme.InkSoft;
            }
        }

        /// <summary>A statistic as a player reads it: money as money, ratings as stars, the rest as counts.</summary>
        public static string StatValue(string stat, double v)
        {
            switch (stat)
            {
                case CareerStats.Earned:
                case CareerStats.PeakIncome: return Economy.Format(v);
                case CareerStats.PeakRating: return (v / 10.0).ToString("0.0") + " stars";
                case CareerStats.PeakHappy: return Math.Round(v) + "%";
                case CareerStats.Paths: return Math.Floor(v).ToString("N0") + " m";
                default: return Math.Floor(v).ToString("N0");
            }
        }

        /// <summary>"340 / 1,000" for a stamp not yet earned.</summary>
        public static string ProgressText(StampDef s, Career c)
        {
            double have = Math.Min(c.Stat(s.stat), s.amount);
            return StatValue(s.stat, have) + "  /  " + StatValue(s.stat, s.amount);
        }

        /// <summary>
        /// A stamp as an inked rubber stamp: a coloured disc with a dashed-looking ring, set at a jaunty angle once
        /// earned; a pale outline while still to come; a question mark if it is a secret.
        /// </summary>
        public static RectTransform StampArt(Transform parent, StampDef s, bool earned, float size)
        {
            RectTransform rt = UI.Rect("Stamp", parent);
            rt.sizeDelta = new Vector2(size, size);
            rt.Size(size, size);
            Color ink = ChapterColor(s.chapter);
            bool hidden = s.secret && !earned;
            Image disc = UI.Image(rt, "Ink", UISprites.Circle, earned ? ink : UITheme.Sand);
            disc.rectTransform.Stretch();
            Image ring = UI.Image(rt, "Ring", UISprites.Ring, earned ? UITheme.WithAlpha(Color.white, 0.55f) : UITheme.WithAlpha(UITheme.InkSoft, 0.35f));
            float inset = size * 0.08f;
            ring.rectTransform.Stretch(inset, inset, inset, inset);
            string icon = hidden ? "help_outline" : Icons.Exists(s.icon) ? s.icon : ChapterIcon(s.chapter);
            Text t = UI.Icon(rt, icon, Mathf.RoundToInt(size * 0.5f), earned ? UITheme.White : UITheme.WithAlpha(UITheme.InkSoft, 0.7f));
            t.rectTransform.Stretch();
            if (earned) rt.localRotation = Quaternion.Euler(0f, 0f, StampTilt(s.id));
            return rt;
        }

        /// <summary>Each stamp leans its own way, as if pressed by hand.</summary>
        static float StampTilt(string id)
        {
            int h = 17;
            foreach (char ch in id) h = h * 31 + ch;
            return ((h & 0xFF) / 255f - 0.5f) * 22f;
        }

        public static void Tag(Transform parent, string text, Color color, string icon = null)
        {
            RectTransform tag = HudKit.HCard(parent, "Tag", color, 0f, 6f, 20f);
            HudKit.SetPadding(tag, 14, 14, 6, 6);
            if (icon != null) HudKit.Ico(tag, icon, 28, UITheme.White);
            UI.Line(tag, text, UITheme.Tiny, UITheme.White, true);
        }

        /// <summary>Seconds until the local midnight that hands out new tasks.</summary>
        public static double SecondsToNewDay()
        {
            DateTime now = DateTime.Now;
            return Math.Max(1.0, (now.Date.AddDays(1) - now).TotalSeconds);
        }
    }

    /// <summary>
    /// The Resort Passport: the player's account-wide scrapbook. Three tabs:
    ///   Today  - the day's three postcard tasks, the streak and the postcard they add up to;
    ///   Stamps - fifty stamps in six chapters, what each unlocks and how close the next ones are;
    ///   Looks  - every colour scheme, theme and path style, and the player's own Colour Studio designs.
    /// </summary>
    public sealed class PassportScreen : HudModal
    {
        static readonly string[] TabIds = { "today", "stamps", "looks" };
        static readonly string[] TabNames = { "Today", "Stamps", "Looks" };
        static readonly string[] TabIcons = { "mail", "local_activity", "palette" };
        const float CellW = 150f, CellH = 176f;

        string tab = "today", focus;
        RectTransform list;
        ScrollRect scroll;
        Text subtitle;
        float cardWidth;
        int ticks;
        string state;
        readonly List<HudChip> chips = new List<HudChip>();
        readonly List<GameObject> tabDots = new List<GameObject>();
        readonly List<Action> live = new List<Action>();
        readonly List<string> names = new List<string>();

        static Hud H => Hud.I;
        static Career C => App.Career;
        static ResortSim Sim => Hud.I != null && Hud.I.Session != null ? Hud.I.Session.Sim : null;

        /// <summary>Opens at a tab (today, stamps, looks), optionally showing one stamp first.</summary>
        public void Open(string which = null, string stampId = null)
        {
            if (which == "postcards" || which == "daily" || which == "tasks") which = "today";
            if (which == "collection") which = "looks";
            if (which != null && Array.IndexOf(TabIds, which) >= 0) tab = which;
            focus = stampId;
            if (IsOpen) { ResetScroll(); Fill(); }
            else Show();
        }

        protected override void Compose()
        {
            cardWidth = Landscape ? Mathf.Min(1240f, Area.x - 96f) : Area.x - 40f;
            float height = Landscape ? Area.y - 60f : Mathf.Min(Area.y - 150f, 1760f);
            RectTransform card = HudKit.Surface(Safe, "Passport", UITheme.Cream);
            card.Pin(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cardWidth, height));
            // A tall card's close button is a long reach for a thumb: pulling the card down also closes it.
            SheetSwipe.Attach(card, Hide);

            RectTransform body = UI.VStack(card, "Body", 6f, 0f);
            body.Stretch(20f, 14f, 20f, 16f);

            RectTransform head = UI.HStack(body, "Head", 14f, 0f, TextAnchor.MiddleLeft);
            head.Size(-1f, UITheme.Touch);
            HudKit.IconDisc(head, "auto_stories", 80f, UITheme.Teal);
            RectTransform titles = UI.VStack(head, "Titles", 0f, 0f, TextAnchor.MiddleLeft);
            LayoutElement tl = titles.Size(-1f, -1f, 1f);
            tl.minWidth = 0f; tl.preferredWidth = 0f;
            Text title = UI.Line(titles, "Resort Passport", UITheme.H3, UITheme.Ink, true);
            title.Size(-1f, 54f);
            subtitle = UI.Line(titles, "", UITheme.Tiny, UITheme.InkSoft, true);
            subtitle.Size(-1f, 34f);
            UI.IconButton(head, "close", Hide, ButtonStyle.Ghost).ClickSound = null;

            RectTransform strip = HudStyle.Strip(body, "Tabs", 6f);
            chips.Clear(); tabDots.Clear();
            for (int i = 0; i < TabIds.Length; i++)
            {
                string id = TabIds[i];
                HudChip chip = HudChip.Create(strip, TabNames[i], TabIcons[i], () => SelectTab(id), false, UITheme.Teal);
                chip.Button.ClickSound = Sfx.Tab;
                Image dot = UI.Image(chip.Rt, "Dot", UISprites.Circle, UITheme.Coral);
                HudKit.Ignore(dot);
                dot.rectTransform.Pin(new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-14f, -22f), new Vector2(22f, 22f));
                dot.gameObject.SetActive(false);
                chips.Add(chip); tabDots.Add(dot.gameObject);
            }

            scroll = UI.Scroll(body, "List", true, out list, 12f, 4f);
            LayoutElement sl = scroll.Size(-1f, -1f, -1f, 1f);
            sl.minHeight = 0f;
            Fill();
            if (H != null) H.SetTarget("passport.card", card);
        }

        protected override void OnHide() { focus = null; live.Clear(); }

        void SelectTab(string id)
        {
            if (tab == id) return;
            tab = id;
            focus = null;
            ResetScroll();
            Fill();
        }

        void ResetScroll()
        {
            if (list == null) return;
            list.anchoredPosition = Vector2.zero;
            if (scroll != null) scroll.StopMovement();
        }

        void Fill()
        {
            if (list == null) return;
            HudKit.Wipe(list);
            live.Clear();
            for (int i = 0; i < chips.Count; i++) chips[i].Selected = TabIds[i] == tab;
            Career c = C;
            ResortSim sim = Sim;
            if (c == null || sim == null) return;
            state = StateKey(c);
            switch (tab)
            {
                case "stamps": Stamps(c, sim); break;
                case "looks": LooksTab(c, sim); break;
                default: Today(c, sim); break;
            }
            Header(c);
            RunLive();
        }

        void Header(Career c)
        {
            if (subtitle != null)
            {
                string s = c.StampCount + " of " + c.Data.Stamps.Length + " stamps";
                if (c.Daily.streak > 0) s += "  ·  " + c.Daily.streak + "-day streak";
                subtitle.text = s;
            }
            if (tabDots.Count == TabIds.Length)
            {
                tabDots[0].SetActive(c.ClaimableTasks > 0);
                tabDots[2].SetActive(AnyNewLook(c));
            }
        }

        void RunLive() { for (int i = 0; i < live.Count; i++) live[i](); }

        /// <summary>Everything that would change the layout (rather than just a number) of the visible tab.</summary>
        string StateKey(Career c)
        {
            var sb = new System.Text.StringBuilder(32);
            sb.Append(c.Daily.date).Append(':').Append(c.Daily.swaps).Append(':').Append(c.Daily.streak).Append(':').Append(c.StampCount);
            for (int i = 0; i < c.Daily.tasks.Length; i++) sb.Append(c.Daily.tasks[i].claimed ? 'c' : c.TaskDone(i) ? 'd' : 'o').Append(c.Daily.tasks[i].id);
            return sb.ToString();
        }

        /// <summary>About once a second: keeps progress bars current and rebuilds when a task finishes or a stamp lands.</summary>
        public void Tick()
        {
            if (++ticks % 5 != 0 || list == null) return;
            Career c = C;
            if (c == null || Sim == null) return;
            if (StateKey(c) != state && !TouchInput.AnyTouchDown && Input.touchCount == 0 && !Input.GetMouseButton(0)) { Fill(); return; }
            RunLive();
        }

        RectTransform Card(string name, Color? color = null, float padding = 20f, float spacing = 8f) => HudKit.VCard(list, name, color ?? UITheme.Paper, padding, spacing);

        static RectTransform CardHead(Transform card, string icon, Color disc, string title, out RectTransform right, float discSize = 68f)
        {
            RectTransform head = UI.HStack(card, "Head", 14f, 0f, TextAnchor.MiddleLeft);
            HudKit.IconDisc(head, Icons.Exists(icon) ? icon : "label", discSize, disc);
            Text t = UI.Label(head, title, UITheme.Body, UITheme.Ink, true);
            t.BestFit(22);
            LayoutElement le = t.Size(-1f, discSize, 1f);
            le.minWidth = 0f; le.preferredWidth = 0f;
            right = UI.HStack(head, "Right", 8f, 0f, TextAnchor.MiddleRight);
            return head;
        }

        // ------------------------------------------------------------------ today

        void Today(Career c, ResortSim sim)
        {
            GameData data = c.Data;
            int level = sim.Progress.Level;

            // Streak and the clock to the next set of tasks.
            RectTransform top = Card("Streak", UITheme.WithAlpha(UITheme.Coral, 0.14f), 18f, 4f);
            RectTransform head = UI.HStack(top, "Head", 16f, 0f, TextAnchor.MiddleLeft);
            Image fire = HudKit.IconDisc(head, "local_fire_department", 84f, c.Daily.streak > 0 ? UITheme.Coral : UITheme.Disabled);
            if (c.Daily.streak > 0) fire.gameObject.AddComponent<HudPulse>().Amount = 0.05f;
            RectTransform col = UI.VStack(head, "Text", 0f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            Text st = UI.Line(col, c.Daily.streak > 0 ? c.Daily.streak + "-day streak" : "Start a streak", UITheme.Body, UITheme.Ink, true);
            st.Size(-1f, 50f);
            int bonus = Mathf.RoundToInt((c.StreakBonus - 1f) * 100f);
            string subText = c.StreakOnGrace(c.Daily.date) ? "You missed yesterday, so today keeps the streak alive. One day off is always fine."
                : bonus > 0 ? "Task rewards +" + bonus + "% while it lasts. Missing one day won't break it."
                : "Finish all three tasks on most days for up to +50% rewards. One day off never breaks a streak.";
            // Explanations wrap and grow the card rather than shrinking to fit a fixed box.
            Text sub = UI.Label(col, subText, UITheme.Tiny, UITheme.InkSoft);
            sub.Size(-1f, -1f).minHeight = 40f;
            RectTransform clock = UI.VStack(head, "Clock", 0f, 0f, TextAnchor.MiddleRight);
            clock.Size(190f, 84f);
            UI.Line(clock, "New tasks in", UITheme.Tiny, UITheme.InkSoft, false, TextAnchor.MiddleRight).Size(-1f, 34f);
            Text timer = UI.Line(clock, "", UITheme.Small, UITheme.Ink, true, TextAnchor.MiddleRight);
            timer.Size(-1f, 44f);
            live.Add(() => timer.text = HudKit.Duration(PassportKit.SecondsToNewDay()));

            if (sim.Sandbox)
            {
                RectTransform note = Card("Sandbox", UITheme.WithAlpha(UITheme.Sky, 0.16f), 16f, 0f);
                HudKit.Para(note, "Sandbox planets are for playing about. Tasks tick along everywhere, but rewards are claimed in a real resort.", UITheme.Tiny, UITheme.Ink);
            }

            DailyTaskSave[] tasks = c.Daily.tasks;
            if (tasks.Length == 0)
            {
                HudKit.Para(list, "Today's tasks are on their way. Check back in a moment.", UITheme.Small, UITheme.InkSoft, TextAnchor.MiddleCenter);
                return;
            }

            for (int i = 0; i < tasks.Length; i++)
            {
                DailyTaskSave t = tasks[i];
                DailyDef d = DailyPlan.Def(data, t.id);
                if (d == null) continue;
                TaskCard(c, sim, i, t, d, level);
            }

            PostcardCard(c);
            HudKit.Para(list, "Tasks follow you to every planet, and a new set arrives each day.", UITheme.Tiny, UITheme.InkSoft, TextAnchor.MiddleCenter);
        }

        void TaskCard(Career c, ResortSim sim, int index, DailyTaskSave t, DailyDef d, int level)
        {
            bool done = c.TaskDone(index);
            Color tint = t.claimed ? Color.Lerp(UITheme.Paper, UITheme.Teal, 0.12f) : done ? Color.Lerp(UITheme.Paper, UITheme.Sun, 0.28f) : UITheme.Paper;
            RectTransform card = Card("Task " + (index + 1), tint, 18f, 10f);

            RectTransform row = UI.HStack(card, "Row", 16f, 0f, TextAnchor.MiddleLeft);
            Image disc = HudKit.IconDisc(row, t.claimed ? "check" : Icons.Exists(d.icon) ? d.icon : "task_alt", 84f, t.claimed ? UITheme.Teal : done ? UITheme.Sun : UITheme.Sky, done && !t.claimed ? UITheme.Ink : UITheme.White);
            if (done && !t.claimed) UITween.Pop(disc.transform, 0.7f, 0.35f);
            RectTransform col = UI.VStack(row, "Text", 6f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            Text what = UI.Label(col, DailyPlan.Describe(d, t.target), UITheme.Small, UITheme.Ink, true);
            what.BestFit(20);
            what.Size(-1f, 60f);
            RectTransform prog = UI.HStack(col, "Progress", 12f, 0f, TextAnchor.MiddleLeft);
            prog.Size(-1f, 36f);
            UIBar bar = UI.Bar(prog, t.claimed ? UITheme.Teal : UITheme.Sun, 18f);
            LayoutElement bl = bar.Size(-1f, 18f, 1f);
            bl.minWidth = 0f;
            Text count = UI.Line(prog, "", UITheme.Tiny, UITheme.InkSoft, true, TextAnchor.MiddleRight);
            count.Size(170f, 36f);
            int i = index;
            bool money = d.stat == CareerStats.Earned;
            live.Add(() =>
            {
                double have = c.TaskProgress(i, out int target);
                bar.Value = (float)(have / Math.Max(1, target));
                count.text = money ? Economy.Format(have) + " / " + Economy.Format(target) : Math.Floor(have).ToString("N0") + " / " + target.ToString("N0");
            });

            // Reward and action.
            RectTransform foot = UI.HStack(card, "Reward", 14f, 0f, TextAnchor.MiddleLeft);
            foot.Size(-1f, UITheme.Touch);
            int cash = Mathf.RoundToInt(Career.TaskCash(d, level) * c.StreakBonus);
            RectTransform reward = UI.HStack(foot, "Pays", 14f, 0f, TextAnchor.MiddleLeft);
            LayoutElement rl = reward.Size(-1f, -1f, 1f);
            rl.minWidth = 0f;
            if (!sim.Sandbox) HudKit.Money(reward, cash, UITheme.Small, UITheme.Ink);
            RectTransform xp = HudKit.HCard(reward, "Xp", UITheme.WithAlpha(UITheme.Grape, 0.16f), 0f, 6f, 20f);
            HudKit.SetPadding(xp, 12, 14, 4, 4);
            HudKit.Ico(xp, "bolt", 28, UITheme.Grape);
            UI.Line(xp, "+" + Career.TaskXp(level) + " XP", UITheme.Tiny, UITheme.Grape, true);

            if (t.claimed)
            {
                PassportKit.Tag(foot, "Claimed", UITheme.Teal, "check");
            }
            else if (done)
            {
                if (sim.Sandbox) PassportKit.Tag(foot, "Claim in a resort", UITheme.InkSoft);
                else
                {
                    UIButton claim = UI.Button(foot, "Claim", "redeem", ButtonStyle.Sun, () => Claim(i));
                    claim.ClickSound = null;
                    claim.Size(240f, -1f);
                    claim.gameObject.AddComponent<HudPulse>().Amount = 0.05f;
                }
            }
            else if (c.Daily.swaps > 0)
            {
                UIButton swap = UI.Button(foot, "Swap", "swap_horiz", ButtonStyle.Ghost, () => Swap(i));
                swap.ClickSound = Sfx.Pop;
                swap.Size(200f, -1f);
            }
        }

        void PostcardCard(Career c)
        {
            bool posted = c.Daily.posted;
            RectTransform card = Card("Postcard", posted ? UITheme.WithAlpha(UITheme.Sun, 0.3f) : UITheme.Paper, 18f, 8f);
            RectTransform row = UI.HStack(card, "Row", 16f, 0f, TextAnchor.MiddleLeft);
            RectTransform slots = UI.HStack(row, "Stamps", 6f, 0f, TextAnchor.MiddleLeft);
            for (int i = 0; i < c.Daily.tasks.Length; i++)
            {
                bool claimed = c.Daily.tasks[i].claimed;
                Image s = HudKit.IconDisc(slots, claimed ? "check" : "mail", 58f, claimed ? UITheme.Teal : UITheme.Sand, claimed ? UITheme.White : UITheme.WithAlpha(UITheme.InkSoft, 0.6f));
                if (claimed) s.transform.localRotation = Quaternion.Euler(0f, 0f, -8f + 8f * i);
            }
            RectTransform col = UI.VStack(row, "Text", 2f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            Text title = UI.Line(col, posted ? "Postcard sent!" : "Today's postcard", UITheme.Small, UITheme.Ink, true);
            title.Size(-1f, 44f);
            Text body = UI.Label(col, posted ? "On its way home. A fresh set of tasks arrives tomorrow." : "Claim all three tasks to send it home and keep your streak going.", UITheme.Tiny, UITheme.InkSoft);
            body.Size(-1f, -1f).minHeight = 40f;

            // What the next postcards lead to.
            StampDef next = null;
            foreach (StampDef s in c.Data.Stamps)
            {
                if (s == null || s.chapter != "postcards" || c.Has(s.id)) continue;
                if (next == null || c.StampProgress(s) > c.StampProgress(next)) next = s;
            }
            if (next != null)
            {
                RectTransform hint = HudKit.HCard(card, "Next", UITheme.WithAlpha(UITheme.Grape, 0.1f), 10f, 10f);
                HudKit.Ico(hint, "local_activity", 30, UITheme.Grape);
                Text h = UI.Label(hint, "Next stamp: " + next.title + " (" + PassportKit.ProgressText(next, c) + ")", UITheme.Tiny, UITheme.Grape, true);
                LayoutElement hl = h.Size(-1f, -1f, 1f);
                hl.minHeight = 64f;
                hl.minWidth = 0f; hl.preferredWidth = 0f;
                StampDef target = next;
                HudKit.Clickable(hint, () => Open("stamps", target.id), Sfx.Tab);
            }
        }

        void Claim(int index)
        {
            Career c = C;
            ResortSim sim = Sim;
            if (c == null || sim == null) return;
            if (!c.Claim(index, out int cash, out bool postcard)) { Audio.Play(Sfx.Deny, 0.6f); return; }
            Audio.Play(Sfx.CoinBig);
            Haptics.Success();
            HudUI.Toast("+" + Economy.Format(cash) + "  ·  +" + Career.TaskXp(sim.Progress.Level) + " XP", "redeem");
            if (postcard)
            {
                Audio.Play(Sfx.Fanfare);
                GameSession s = H != null ? H.Session : null;
                if (Effects.Instance != null && s != null && s.Planet != null)
                {
                    Vector3 centre = sim.ResortCentre;
                    if (s.Planet.IsVisible(centre)) Effects.Instance.ConfettiBurst(s.Planet.SurfacePoint(centre, 2.5f), centre, 40);
                }
                HudUI.Toast(c.Daily.streak > 1 ? "Postcard sent! " + c.Daily.streak + " days in a row." : "Postcard sent! Come back tomorrow to start a streak.", "local_fire_department");
            }
            Fill();
        }

        void Swap(int index)
        {
            Career c = C;
            if (c == null) return;
            if (!c.Swap(index)) { Audio.Play(Sfx.Deny, 0.6f); HudUI.Toast("One swap a day, and that one has gone.", "swap_horiz"); return; }
            Haptics.Light();
            Fill();
        }

        // ------------------------------------------------------------------ stamps

        void Stamps(Career c, ResortSim sim)
        {
            StampDef[] all = c.Data.Stamps;

            // Summary.
            RectTransform sum = Card("Summary", null, 18f, 8f);
            CardHead(sum, "local_activity", UITheme.Teal, c.StampCount + " of " + all.Length + " stamps", out RectTransform right);
            PassportKit.Tag(right, c.StudioSlots + "/" + Career.MaxStudioSlots + " studio slots", UITheme.Grape, "palette");
            UIBar total = UI.Bar(sum, UITheme.Teal, 18f);
            total.Smooth = false;
            total.Value = all.Length > 0 ? c.StampCount / (float)all.Length : 0f;
            HudKit.Para(sum, "Stamps come from playing: building, hosting, earning, designing and exploring. Every one unlocks something, from new colours and themes to Colour Studio slots.", UITheme.Tiny);

            // The stamp the player asked about.
            StampDef asked = !string.IsNullOrEmpty(focus) ? c.Data.Stamp(focus) : null;
            if (asked != null)
            {
                HudKit.Header(list, "You asked about");
                StampRow(list, asked, c, true);
            }

            // The nearest few, to keep something in reach.
            var close = new List<StampDef>();
            foreach (StampDef s in all)
            {
                if (s == null || s.secret || c.Has(s.id) || s == asked || c.StampProgress(s) <= 0f) continue;
                close.Add(s);
            }
            close.Sort((a, b) => c.StampProgress(b).CompareTo(c.StampProgress(a)));
            if (close.Count > 0)
            {
                HudKit.Header(list, "Almost there");
                for (int i = 0; i < close.Count && i < 3; i++) StampRow(list, close[i], c, false);
            }

            // Every chapter.
            foreach (string chapter in PassportKit.Chapters)
            {
                int have = 0, count = 0;
                foreach (StampDef s in all) if (s != null && s.chapter == chapter) { count++; if (c.Has(s.id)) have++; }
                if (count == 0) continue;
                RectTransform head = UI.HStack(list, "Chapter " + chapter, 12f, 0f, TextAnchor.MiddleLeft);
                head.Size(-1f, 64f);
                HudKit.Ico(head, PassportKit.ChapterIcon(chapter), 40, PassportKit.ChapterColor(chapter));
                Text n = UI.Line(head, PassportKit.ChapterName(chapter).ToUpperInvariant(), UITheme.Tiny, UITheme.Ink, true);
                LayoutElement nl = n.Size(-1f, 64f, 1f);
                nl.minWidth = 0f;
                UI.Line(head, have + " / " + count, UITheme.Tiny, have == count ? UITheme.TealDark : UITheme.InkSoft, true, TextAnchor.MiddleRight);
                foreach (StampDef s in all) if (s != null && s.chapter == chapter) StampRow(list, s, c, false);
            }
        }

        void StampRow(Transform parent, StampDef s, Career c, bool highlight)
        {
            bool has = c.Has(s.id);
            bool hidden = s.secret && !has;
            Color tint = highlight ? Color.Lerp(UITheme.Paper, UITheme.Sun, 0.3f) : has ? Color.Lerp(UITheme.Paper, PassportKit.ChapterColor(s.chapter), 0.08f) : UITheme.Paper;
            RectTransform card = HudKit.VCard(parent, "Stamp " + s.id, tint, 16f, 6f);
            RectTransform row = UI.HStack(card, "Row", 16f, 0f, TextAnchor.MiddleLeft);
            PassportKit.StampArt(row, s, has, 92f);
            RectTransform col = UI.VStack(row, "Text", 2f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            RectTransform top = UI.HStack(col, "Title", 10f, 0f, TextAnchor.MiddleLeft);
            top.Size(-1f, 46f);
            Text title = UI.Label(top, hidden ? "Secret stamp" : s.title, UITheme.Small, UITheme.Ink, true);
            title.BestFit(18);
            LayoutElement tl = title.Size(-1f, 46f, 1f);
            tl.minWidth = 0f; tl.preferredWidth = 0f;
            if (has) PassportKit.Tag(top, "Earned", PassportKit.ChapterColor(s.chapter), "check");
            string desc = hidden ? (string.IsNullOrEmpty(s.hint) ? "Keep playing to find this one." : s.hint) : s.desc;
            Text d = UI.Label(col, desc, UITheme.Tiny, UITheme.InkSoft);
            d.Size(-1f, -1f).minHeight = 36f;

            if (!has && !hidden)
            {
                RectTransform prog = UI.HStack(card, "Progress", 12f, 0f, TextAnchor.MiddleLeft);
                prog.Size(-1f, 34f);
                UIBar bar = UI.Bar(prog, PassportKit.ChapterColor(s.chapter), 16f);
                bar.Smooth = false;
                LayoutElement bl = bar.Size(-1f, 16f, 1f);
                bl.minWidth = 0f;
                Text count = UI.Line(prog, "", UITheme.Tiny, UITheme.InkSoft, true, TextAnchor.MiddleRight);
                LayoutElement nl = count.Size(-1f, 34f);
                nl.minWidth = 220f;
                StampDef stamp = s;
                live.Add(() => { bar.Value = c.StampProgress(stamp); count.text = PassportKit.ProgressText(stamp, c); });
            }

            c.RewardsOf(s, names);
            if (names.Count > 0)
            {
                RectTransform rewards = HudKit.HCard(card, "Rewards", UITheme.WithAlpha(UITheme.Grape, has ? 0.06f : 0.1f), 10f, 10f);
                HudKit.Ico(rewards, has ? "lock_open" : "redeem", 30, UITheme.Grape);
                Text r = UI.Label(rewards, string.Join("  ·  ", names), UITheme.Tiny, UITheme.Grape, true);
                LayoutElement rl = r.Size(-1f, -1f, 1f);
                rl.minHeight = 40f;
                rl.minWidth = 0f; rl.preferredWidth = 0f;
            }
        }

        // ------------------------------------------------------------------ looks

        void LooksTab(Career c, ResortSim sim)
        {
            GameData data = c.Data;
            int columns = Mathf.Max(3, Mathf.FloorToInt((cardWidth - 40f - 40f - 8f) / (CellW + 8f)));
            int all = 0, open = 0;

            // The player's own designs.
            int designed = 0;
            for (int i = 0; i < Career.MaxStudioSlots; i++) if (c.SchemeReady(i)) designed++;
            RectTransform mine = Card("Mine", Color.Lerp(UITheme.Paper, UITheme.Grape, 0.08f), 18f, 8f);
            CardHead(mine, "brush", UITheme.Grape, "My colour schemes", out RectTransform mr);
            PassportKit.Tag(mr, designed + " / " + c.StudioSlots, UITheme.Grape);
            HudKit.Para(mine, designed == 0 ? "Design your own in the Colour Studio: pick walls, trim, roof and accent, and watch a building change as you go."
                : "Tap one to change it. Every building wearing a design changes with it, on every planet.", UITheme.Tiny);
            RectTransform slots = HudStyle.Strip(mine, "Slots", 10f);
            for (int i = 0; i < Career.MaxStudioSlots; i++)
            {
                int slot = i;
                RectTransform cell = UI.Rect("Slot " + (i + 1), slots);
                cell.Size(96f, UITheme.Touch);
                var sw = new SchemeSwatch(cell);
                if (c.SchemeReady(i)) sw.Show(c.Schemes[i]); else sw.Empty(c.SlotOpen(i));
                HudKit.Clickable(cell, () => DesignSlot(slot), Sfx.Toggle);
            }

            // Colour schemes.
            var schemes = new List<int>();
            for (int i = 0; i < data.AuthoredVariants && i < data.Variants.Length; i++) schemes.Add(i);
            int schemeOpen = 0;
            foreach (int i in schemes) if (Looks.VariantLock(data.Variants[i]) == Looks.Lock.None) schemeOpen++;
            RectTransform sc = Card("Schemes", null, 18f, 8f);
            CardHead(sc, "format_paint", UITheme.Coral, "Colour schemes", out RectTransform sr);
            PassportKit.Tag(sr, schemeOpen + " / " + schemes.Count, UITheme.Coral);
            RectTransform grid = null;
            for (int k = 0; k < schemes.Count; k++)
            {
                if (k % columns == 0) grid = GridRow(sc);
                VariantDef v = data.Variants[schemes[k]];
                Looks.Lock lk = Looks.VariantLock(v);
                RectTransform art = LookCell(grid, v.name, LockWord(lk, v.earn, v.pack), lk != Looks.Lock.None, Looks.IsNew(v), () => TapLook(lk, v.earn, v.name + " colours", Looks.SeenKey(v), null, v.pack));
                var sw = new SchemeSwatch(art, 92f);
                sw.Show(v);
                Veil(art, lk != Looks.Lock.None);
                all++; if (lk == Looks.Lock.None) open++;
            }

            // Themes.
            RectTransform th = Card("Themes", null, 18f, 8f);
            int themeOpen = 0;
            foreach (ThemeDef t in data.Themes) if (Looks.ThemeLock(t, sim) == Looks.Lock.None) themeOpen++;
            CardHead(th, "holiday_village", UITheme.Teal, "Building themes", out RectTransform tr);
            PassportKit.Tag(tr, themeOpen + " / " + data.Themes.Length, UITheme.Teal);
            grid = null;
            for (int k = 0; k < data.Themes.Length; k++)
            {
                if (k % columns == 0) grid = GridRow(th);
                ThemeDef t = data.Themes[k];
                Looks.Lock lk = Looks.ThemeLock(t, sim);
                string sub = lk == Looks.Lock.Level ? "Level " + t.unlock : LockWord(lk, t.earn, t.pack);
                RectTransform art = LookCell(grid, t.name, sub, lk != Looks.Lock.None, Looks.IsNew(t), () => TapLook(lk, t.earn, t.name + " theme", Looks.SeenKey(t), "Reach level " + t.unlock + " to use " + t.name + ".", t.pack));
                Image disc = UI.Image(art, "Trim", UISprites.Circle, HudKit.ParseHex(t.trim, UITheme.Sand));
                disc.rectTransform.Stretch(4f, 4f, 4f, 4f);
                Image ring = UI.Image(art, "Ring", UISprites.Ring, HudKit.ParseHex(t.stone, UITheme.InkSoft));
                ring.rectTransform.Stretch(4f, 4f, 4f, 4f);
                Text ico = UI.Icon(art, "villa", 50, Luma(HudKit.ParseHex(t.trim, UITheme.Sand)) > 0.6f ? UITheme.Ink : UITheme.White);
                ico.rectTransform.Stretch();
                Veil(art, lk != Looks.Lock.None);
                all++; if (lk == Looks.Lock.None) open++;
            }

            // Path styles.
            RectTransform pa = Card("Paths", null, 18f, 8f);
            int pathOpen = 0;
            foreach (PathStyleDef p in data.Paths) if (Looks.PathLock(p, sim) == Looks.Lock.None) pathOpen++;
            CardHead(pa, "route", UITheme.Hex("#C9A26B"), "Path styles", out RectTransform pr);
            PassportKit.Tag(pr, pathOpen + " / " + data.Paths.Length, UITheme.Hex("#B08850"));
            grid = null;
            for (int k = 0; k < data.Paths.Length; k++)
            {
                if (k % columns == 0) grid = GridRow(pa);
                PathStyleDef p = data.Paths[k];
                Looks.Lock lk = Looks.PathLock(p, sim);
                string sub = lk == Looks.Lock.Level ? "Level " + p.unlock : LockWord(lk, p.earn);
                RectTransform art = LookCell(grid, p.name, sub, lk != Looks.Lock.None, Looks.IsNew(p), () => TapLook(lk, p.earn, p.name, Looks.SeenKey(p), "Reach level " + p.unlock + " to lay " + p.name + "."));
                Image edge = UI.Image(art, "Edge", UISprites.Circle, HudKit.ParseHex(p.edge, UITheme.SunDark));
                edge.rectTransform.Stretch(4f, 4f, 4f, 4f);
                Image fill = UI.Image(art, "Surface", UISprites.Circle, HudKit.ParseHex(p.color, UITheme.Sand));
                fill.rectTransform.Stretch(16f, 16f, 16f, 16f);
                Veil(art, lk != Looks.Lock.None);
                all++; if (lk == Looks.Lock.None) open++;
            }

            HudKit.Para(list, open + " of " + all + " looks unlocked. Locked ones come from levels, Passport stamps or packs.", UITheme.Tiny, UITheme.InkSoft, TextAnchor.MiddleCenter);

            // Having looked, nothing here is "new" any more (the dots stay up until the tab is next opened).
            foreach (VariantDef v in data.Variants) if (Looks.IsNew(v)) c.MarkSeen(Looks.SeenKey(v));
            foreach (ThemeDef t in data.Themes) if (Looks.IsNew(t)) c.MarkSeen(Looks.SeenKey(t));
            foreach (PathStyleDef p in data.Paths) if (Looks.IsNew(p)) c.MarkSeen(Looks.SeenKey(p));
        }

        static float Luma(Color c) => c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;

        static string LockWord(Looks.Lock lk, string earn, string pack = null)
        {
            switch (lk)
            {
                case Looks.Lock.Pack: return Looks.PackWord(pack);
                case Looks.Lock.Stamp:
                    StampDef s = App.Data != null ? App.Data.Stamp(earn) : null;
                    return s == null ? "Stamp" : s.secret && (App.Career == null || !App.Career.Has(s.id)) ? "Secret stamp" : s.title;
                default: return null;
            }
        }

        RectTransform GridRow(Transform card)
        {
            RectTransform row = UI.HStack(card, "Row", 8f, 0f, TextAnchor.UpperLeft);
            row.Size(-1f, CellH);
            return row;
        }

        /// <summary>A look in the collection: artwork, name, and what it needs if it is locked. Returns the artwork rect to draw into.</summary>
        static RectTransform LookCell(Transform row, string name, string sub, bool locked, bool isNew, Action onTap)
        {
            RectTransform cell = UI.Rect("Look " + name, row);
            cell.Size(CellW, CellH);
            HudKit.Clickable(cell, onTap, Sfx.Tap);
            RectTransform art = UI.Rect("Art", cell);
            art.Pin(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(100f, 100f));
            Text n = UI.Label(cell, name, UITheme.Tiny, locked ? UITheme.InkSoft : UITheme.Ink, true, TextAnchor.UpperCenter);
            n.BestFit(14);
            n.verticalOverflow = VerticalWrapMode.Truncate;
            n.rectTransform.Pin(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(CellW, 40f));
            if (!string.IsNullOrEmpty(sub))
            {
                Text s = UI.Line(cell, sub, 22, UITheme.InkSoft, false, TextAnchor.UpperCenter);
                s.BestFit(16);
                s.horizontalOverflow = HorizontalWrapMode.Wrap;
                s.rectTransform.Pin(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -146f), new Vector2(CellW, 30f));
            }
            if (isNew)
            {
                Image dot = UI.Image(cell, "New", UISprites.Circle, UITheme.Coral);
                dot.rectTransform.Pin(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(42f, -14f), new Vector2(24f, 24f));
            }
            return art;
        }

        /// <summary>Puts a padlock veil over a locked look's artwork, once the artwork is drawn.</summary>
        static void Veil(RectTransform art, bool locked)
        {
            if (!locked) return;
            Image veil = UI.Image(art, "Veil", UISprites.Circle, UITheme.WithAlpha(UITheme.Night, 0.55f));
            veil.rectTransform.Stretch(4f, 4f, 4f, 4f);
            Text l = UI.Icon(art, "lock", 40, UITheme.White);
            l.rectTransform.Stretch();
        }

        void TapLook(Looks.Lock lk, string earn, string what, string seenKey, string levelText = null, string pack = null)
        {
            Career c = C;
            switch (lk)
            {
                case Looks.Lock.None:
                    if (c != null) c.MarkSeen(seenKey);
                    HudUI.Toast(what + " is yours. Find it in the Restyle card of any building.", "check_circle");
                    break;
                case Looks.Lock.Pack:
                    Looks.OpenPack(pack, what);
                    break;
                case Looks.Lock.Level:
                    Audio.Play(Sfx.Deny, 0.6f);
                    HudUI.Toast(levelText ?? "Unlocks with resort level.", "lock");
                    break;
                case Looks.Lock.Stamp:
                    Audio.Play(Sfx.Tab);
                    Open("stamps", earn);
                    break;
            }
        }

        void DesignSlot(int slot)
        {
            Career c = C;
            if (c == null) return;
            if (!c.SlotOpen(slot))
            {
                Audio.Play(Sfx.Deny, 0.6f);
                HudUI.Toast("More studio slots come with Passport stamps.", "local_activity");
                return;
            }
            Hud hud = H;
            if (hud == null) return;
            Placed p = hud.Session != null ? hud.Session.Build.Selected : null;
            Hide();
            hud.OpenStudio(p, slot);
        }

        bool AnyNewLook(Career c)
        {
            GameData data = c.Data;
            foreach (VariantDef v in data.Variants) if (Looks.IsNew(v)) return true;
            foreach (ThemeDef t in data.Themes) if (Looks.IsNew(t)) return true;
            foreach (PathStyleDef p in data.Paths) if (Looks.IsNew(p)) return true;
            return false;
        }
    }

    /// <summary>Celebrates newly earned stamps (several at once if they landed together) and what they unlock.</summary>
    public sealed class StampCard : HudModal
    {
        readonly List<StampDef> stamps = new List<StampDef>();
        readonly List<string> names = new List<string>();

        public void Open(IList<StampDef> earned)
        {
            stamps.Clear();
            if (earned != null) foreach (StampDef s in earned) if (s != null) stamps.Add(s);
            if (stamps.Count == 0) return;
            Show();
            Audio.Play(Sfx.Fanfare);
            Haptics.Success();
            Hud hud = Hud.I;
            GameSession s0 = hud != null ? hud.Session : null;
            if (Effects.Instance != null && s0 != null && s0.Planet != null)
            {
                Vector3 centre = s0.Sim.ResortCentre;
                if (s0.Planet.IsVisible(centre)) Effects.Instance.ConfettiBurst(s0.Planet.SurfacePoint(centre, 2.5f), centre, 36);
            }
        }

        protected override void OnHide() { stamps.Clear(); }

        protected override void Compose()
        {
            if (stamps.Count == 0 || App.Career == null) return;
            Career c = App.Career;
            StampDef first = stamps[0];
            RectTransform card = HudKit.ModalCard(Safe, "Stamp", CardWidth(900f), UITheme.Pad, UITheme.PadSmall);

            RectTransform art = HudKit.CentreRow(card);
            art.Size(-1f, 200f);
            RectTransform stamp = PassportKit.StampArt(art, first, true, 180f);
            UITween.Pop(stamp, 1.6f, 0.45f);

            UI.Line(card, stamps.Count == 1 ? "PASSPORT STAMP" : stamps.Count + " NEW PASSPORT STAMPS", UITheme.Small, PassportKit.ChapterColor(first.chapter), true, TextAnchor.MiddleCenter).Size(-1f, 44f);
            Text title = UI.Label(card, first.title, UITheme.H2, UITheme.Ink, true, TextAnchor.MiddleCenter);
            title.BestFit(30);
            title.Size(-1f, 84f);
            HudKit.Para(card, first.desc, UITheme.Small, UITheme.InkSoft, TextAnchor.MiddleCenter);

            // Everything unlocked by everything earned.
            var rewards = new List<string>();
            foreach (StampDef s in stamps) { c.RewardsOf(s, names); rewards.AddRange(names); }
            if (rewards.Count > 0)
            {
                RectTransform box = HudKit.VCard(card, "Rewards", UITheme.WithAlpha(UITheme.Grape, 0.1f), 16f, 4f);
                HudKit.Header(box, "Unlocked");
                for (int i = 0; i < rewards.Count && i < 6; i++)
                {
                    RectTransform row = UI.HStack(box, "Reward", 10f, 0f, TextAnchor.MiddleLeft);
                    row.Size(-1f, 46f);
                    HudKit.Ico(row, RewardIcon(rewards[i]), 32, UITheme.Grape);
                    UI.Line(row, rewards[i], UITheme.Small, UITheme.Ink, true);
                }
                if (rewards.Count > 6) UI.Line(box, "and " + (rewards.Count - 6) + " more", UITheme.Tiny, UITheme.InkSoft);
            }

            // The rest of a batch, small.
            if (stamps.Count > 1)
            {
                RectTransform more = HudKit.CentreRow(card, 14f);
                more.Size(-1f, 96f);
                for (int i = 1; i < stamps.Count && i < 7; i++) PassportKit.StampArt(more, stamps[i], true, 84f);
                var others = new List<string>();
                for (int i = 1; i < stamps.Count; i++) others.Add(stamps[i].title);
                HudKit.Para(card, "Also: " + string.Join(", ", others), UITheme.Tiny, UITheme.InkSoft, TextAnchor.MiddleCenter);
            }

            HudKit.Para(card, c.StampCount + " of " + c.Data.Stamps.Length + " stamps collected", UITheme.Tiny, UITheme.InkSoft, TextAnchor.MiddleCenter);

            RectTransform buttons = UI.HStack(card, "Buttons", 12f, 0f, TextAnchor.MiddleCenter);
            buttons.Size(-1f, UITheme.Touch);
            UIButton ok = UI.Button(buttons, "Lovely", null, ButtonStyle.Ghost, Hide);
            ok.Size(240f, -1f);
            string id = first.id;
            UIButton see = UI.Button(buttons, "Open Passport", "auto_stories", ButtonStyle.Primary, () => { Hide(); HudUI.OpenPassport("stamps", id); });
            see.Size(-1f, -1f, 1f);
            if (Hud.I != null && Hud.I.LeftHanded) ok.transform.SetAsLastSibling();
        }

        static string RewardIcon(string reward)
        {
            if (reward.EndsWith(" colours")) return "format_paint";
            if (reward.EndsWith(" theme")) return "holiday_village";
            if (reward.EndsWith(" path")) return "route";
            if (reward.Contains("Studio")) return "palette";
            return "redeem";
        }
    }

    /// <summary>
    /// The Passport button in the top bar (today's task count, a badge when something can be claimed) and the
    /// HUD's ears for the career: it queues stamp celebrations and mentions finished tasks and a new day's set.
    /// </summary>
    public sealed class PassportUI : HudPart
    {
        RectTransform pill;
        Image badge;
        Text badgeText, label, icon;
        HudPulse pulse;
        readonly List<StampDef> pending = new List<StampDef>();
        Career career;
        bool newDay;
        string lastKey;

        /// <summary>Hooks into the career for the HUD's lifetime (stamps can land between planets too).</summary>
        public void Listen(Career c)
        {
            if (career != null) Stop();
            career = c;
            if (c == null) return;
            c.StampEarned += OnStamp;
            c.TaskReady += OnTaskReady;
            c.DailyRefreshed += OnNewDay;
        }

        public void Stop()
        {
            if (career == null) return;
            career.StampEarned -= OnStamp;
            career.TaskReady -= OnTaskReady;
            career.DailyRefreshed -= OnNewDay;
            career = null;
        }

        public void BuildView(RectTransform row)
        {
            pill = HudKit.Pill(row, "Passport", () => HudUI.OpenPassport(), 8f, 18);
            icon = HudKit.Ico(pill, "auto_stories", 42, UITheme.Sun);
            label = UI.Line(pill, "", UITheme.Small, UITheme.White, true);
            badge = UI.Image(pill, "Badge", UISprites.Circle, UITheme.Coral);
            HudKit.Ignore(badge);
            badge.rectTransform.Pin(new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-6f, -18f), new Vector2(40f, 40f));
            badgeText = UI.Line(badge.transform, "", UITheme.Tiny, UITheme.White, true, TextAnchor.MiddleCenter);
            badgeText.rectTransform.Stretch();
            badge.gameObject.SetActive(false);
            pulse = pill.gameObject.AddComponent<HudPulse>();
            pulse.Amount = 0.06f;
            pulse.enabled = false;
            hud.SetTarget("passport", pill);
            lastKey = null;
            Refresh();
        }

        protected override void OnBind() { lastKey = null; Refresh(); }

        void OnStamp(StampDef s) { if (s != null) pending.Add(s); }

        void OnTaskReady(DailyTaskSave t)
        {
            Hud h = hud;
            // The badge on the Passport button says it anyway; no need to talk over the coach or the Passport itself.
            if (h == null || !h.Playing || career == null || h.Passport.IsOpen || h.Tutorial.Active) return;
            DailyDef d = DailyPlan.Def(career.Data, t.id);
            string what = d != null ? DailyPlan.Describe(d, t.target) : "A task";
            Audio.Play(Sfx.Objective, 0.8f);
            h.Toasts.Show("Task done: " + what, "task_alt", "Claim", () => HudUI.OpenPassport("today"));
        }

        void OnNewDay() { newDay = true; }

        public override void Tick()
        {
            Refresh();
            Hud h = hud;
            // Celebrations wait for the first-play coach to finish, then arrive together as a graduation present.
            if (h == null || !h.Playing || career == null || h.Tutorial.Active) return;
            if (pending.Count > 0 && !h.Root.AnyModal && !h.ModalsPending)
            {
                var batch = new List<StampDef>(pending);
                pending.Clear();
                h.EnqueueModal(() => h.StampCard.Open(batch));
            }
            if (newDay && !h.Root.AnyModal)
            {
                newDay = false;
                h.Toasts.Show("Today's postcard tasks are in", "mail", "See", () => HudUI.OpenPassport("today"));
            }
        }

        void Refresh()
        {
            Career c = career;
            if (pill == null || c == null) return;
            int claimable = c.ClaimableTasks;
            int claimed = 0;
            foreach (DailyTaskSave t in c.Daily.tasks) if (t.claimed) claimed++;
            bool posted = c.Daily.posted;
            string key = claimable + ":" + claimed + ":" + posted + ":" + c.Daily.streak + ":" + c.Daily.tasks.Length;
            if (key == lastKey) return;
            lastKey = key;
            if (posted)
            {
                icon.SetIcon("local_fire_department");
                icon.color = UITheme.Coral;
                label.text = HudKit.Int(Mathf.Max(1, c.Daily.streak));
            }
            else
            {
                icon.SetIcon("auto_stories");
                icon.color = UITheme.Sun;
                label.text = claimed + "/" + Mathf.Max(1, c.Daily.tasks.Length);
            }
            badge.gameObject.SetActive(claimable > 0);
            badgeText.text = HudKit.Int(claimable);
            pulse.enabled = claimable > 0;
            if (claimable == 0) pill.localScale = Vector3.one;
        }
    }
}
