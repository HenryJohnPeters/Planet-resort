using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    public struct RadioEntry { public string text, stamp; }

    /// <summary>The resort radio: a speech bubble for each DJ line (or just a pulsing icon with captions off) and a short log.</summary>
    public sealed class RadioUI : HudPart
    {
        public const int MaxLog = 20;
        public readonly List<RadioEntry> Log = new List<RadioEntry>();
        /// <summary>Bumps whenever the log changes, so an open log view knows to refresh.</summary>
        public int LogVersion { get; private set; }

        GameObject bubble, mini;
        Text station, line;
        string current;
        float left;

        public void BuildView(RectTransform parent)
        {
            RectTransform b = HudKit.HCard(parent, "Radio", UITheme.Paper, 16f, 16f, 30f, true);
            HudKit.SetPadding(b, 16, 20, 14, 14);
            HudKit.Clickable(b, Dismiss);
            Image disc = HudKit.IconDisc(b, "radio", 72f, UITheme.Coral);
            disc.gameObject.AddComponent<HudPulse>();
            RectTransform col = UI.VStack(b, "Text", 2f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            station = UI.Line(col, "", UITheme.Tiny, UITheme.CoralDark, true);
            line = HudKit.Para(col, "", UITheme.Small, UITheme.Ink);
            HudKit.Ico(b, "close", 32, UITheme.Disabled);
            bubble = b.gameObject;

            RectTransform m = UI.HStack(parent, "Radio icon", 0f, 0f, hud.LeftHanded ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            m.Size(-1f, 84f);
            Image small = HudKit.IconDisc(m, "radio", 72f, UITheme.Coral);
            small.gameObject.AddComponent<HudPulse>().Amount = 0.14f;
            mini = m.gameObject;

            bubble.SetActive(false); mini.SetActive(false);
            if (Bound) station.text = StationName();
            if (left > 0f && current != null) Present(false);
        }

        string StationName() => sim != null ? "Radio " + sim.Planet.name : "Radio";

        protected override void OnBind()
        {
            Log.Clear(); LogVersion++;
            left = 0f; current = null;
            if (station != null) station.text = StationName();
            sim.Radio.Announce += OnAnnounce;
        }

        protected override void OnUnbind()
        {
            sim.Radio.Announce -= OnAnnounce;
            Hide();
        }

        void OnAnnounce(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            Log.Insert(0, new RadioEntry { text = text, stamp = "Day " + (sim.Clock.Day + 1) + ", " + GameClock.FormatHour(sim.Clock.LocalHour(sim.ResortCentre)) });
            if (Log.Count > MaxLog) Log.RemoveAt(Log.Count - 1);
            LogVersion++;
            if (!hud.Playing) return; // nobody is listening in the menus
            float spoken = Audio.SpeakRadio(text);
            left = Mathf.Max(spoken + 1.5f, 4.5f);
            current = text;
            Present(true);
        }

        void Present(bool animate)
        {
            if (bubble == null) return;
            bool captions = App.Settings == null || App.Settings.RadioCaptions;
            bubble.SetActive(captions);
            mini.SetActive(!captions);
            if (captions)
            {
                line.text = current;
                if (animate) UITween.Pop(bubble.transform, 0.9f, 0.3f);
            }
        }

        void Dismiss() { left = 0f; Hide(); }

        void Hide()
        {
            if (bubble != null) bubble.SetActive(false);
            if (mini != null) mini.SetActive(false);
        }

        public override void Frame(float dt)
        {
            if (left <= 0f) return;
            left -= dt;
            if (left <= 0f || !hud.Playing) { left = 0f; Hide(); }
        }
    }

    /// <summary>A short stack of problems, each one tap away from its fix.</summary>
    public sealed class AlertsUI : HudPart
    {
        const int MaxShown = 3;
        RectTransform column;
        readonly HashSet<string> known = new HashSet<string>();
        readonly List<Alert> sorted = new List<Alert>();
        readonly List<string> stale = new List<string>();
        string expanded;
        bool primed, hiddenForCoach;

        public void BuildView(RectTransform parent)
        {
            column = parent;
            Rebuild();
        }

        protected override void OnBind()
        {
            known.Clear(); primed = false; expanded = null;
            sim.Alerts.Changed += Rebuild;
            Rebuild();
        }

        protected override void OnUnbind()
        {
            sim.Alerts.Changed -= Rebuild;
            if (column != null) HudKit.Wipe(column);
        }

        public override void Tick()
        {
            // The coach covers the basics itself; alerts would only repeat it.
            bool coach = hud.Tutorial.Active;
            if (coach != hiddenForCoach) Rebuild();
        }

        public static string IconFor(string logical)
        {
            switch (logical)
            {
                case "rocket": return "rocket_launch";
                case "money": return "money_off";
                case "food": return "restaurant";
                case "fun": return "attractions";
                case "rest": return "hotel";
                case "relax": return "spa";
                case "shop": return "shopping_bag";
                case "queue": return "hourglass_top";
                case "price": return "sell";
                case "staff": return "engineering";
                case "sad": return "sentiment_dissatisfied";
                default: return Icons.Exists(logical) ? logical : "priority_high";
            }
        }

        static Color SeverityColor(int severity) => severity >= 2 ? UITheme.Danger : severity == 1 ? UITheme.SunDark : UITheme.Sky;

        void Rebuild()
        {
            if (column == null) return;
            HudKit.Wipe(column);
            if (sim == null) return;
            hiddenForCoach = hud.Tutorial.Active;

            sorted.Clear();
            sorted.AddRange(sim.Alerts.Active);
            sorted.Sort((a, b) => b.severity.CompareTo(a.severity));

            bool fresh = false, expandedAlive = false;
            foreach (Alert a in sorted)
            {
                if (known.Add(a.id)) fresh = true;
                if (a.id == expanded) expandedAlive = true;
            }
            stale.Clear();
            foreach (string id in known)
            {
                bool live = false;
                foreach (Alert a in sorted) if (a.id == id) { live = true; break; }
                if (!live) stale.Add(id);
            }
            foreach (string id in stale) known.Remove(id);
            if (!expandedAlive) expanded = null;
            if (fresh && primed && hud.Playing && !hiddenForCoach) { Audio.Play(Sfx.Alert, 0.8f); Haptics.Light(); }
            primed = true;
            if (hiddenForCoach) return;

            int shown = Mathf.Min(MaxShown, sorted.Count);
            for (int i = 0; i < shown; i++) AddChip(sorted[i]);
            if (sorted.Count > shown)
            {
                RectTransform more = HudKit.Pill(column, "More", null, 8f, 20);
                UI.Line(more, "+" + (sorted.Count - shown) + " more", UITheme.Tiny, HudKit.WhiteSoft, true);
            }
        }

        void AddChip(Alert a)
        {
            string id = a.id;
            bool open = id == expanded;
            RectTransform chip = HudKit.Pill(column, "Alert " + id, () => { expanded = expanded == id ? null : id; Rebuild(); }, 10f, 12);
            HudKit.IconDisc(chip, IconFor(a.icon), 60f, SeverityColor(a.severity));
            UI.Line(chip, a.title, UITheme.Small, UITheme.White, true);
            HudKit.Ico(chip, open ? "expand_less" : "expand_more", 32, HudKit.WhiteSoft);
            if (!open) return;

            RectTransform card = HudKit.VCard(column, "Alert body", UITheme.Paper, 20f, 12f, 28f, true);
            card.Size(Mathf.Min(470f, hud.Area.x - 2f * HudKit.Margin), -1f);
            HudKit.Para(card, a.body, UITheme.Small, UITheme.Ink);
            Placed target = a.focusUid != 0 ? sim.World.Get(a.focusUid) : null;
            if (target != null)
                UI.Button(card, "Show me", "my_location", ButtonStyle.Primary, () => { expanded = null; Rebuild(); hud.Focus(target); });
            if (!string.IsNullOrEmpty(a.buildCat))
            {
                string cat = a.buildCat;
                UI.Button(card, target != null ? "Build another" : "Open the build menu", UITheme.CategoryIcon(cat), target != null ? ButtonStyle.Secondary : ButtonStyle.Primary,
                    () => { expanded = null; Rebuild(); HudUI.OpenBuildMenu(cat); });
            }
            if (!string.IsNullOrEmpty(a.manage))
            {
                string tab = a.manage;
                string label = tab == "staff" ? "Sort out staffing" : tab == "prices" ? "Review prices" : "Check the books";
                UI.Button(card, label, "insights", ButtonStyle.Primary, () => { expanded = null; Rebuild(); HudUI.OpenManage(tab); });
            }
            if (target == null && string.IsNullOrEmpty(a.buildCat) && string.IsNullOrEmpty(a.manage))
                UI.Button(card, "Meet a guest", "directions_walk", ButtonStyle.Primary, () => { expanded = null; Rebuild(); hud.Bottom.TourGuest(); });
        }
    }

    /// <summary>Story events: a card for choices, a banner for things playing out live, and a card for how it ended.</summary>
    public sealed class EventsUI : HudPart
    {
        RectTransform parent;
        GameObject banner;
        Text title, detail;
        Image disc;
        UIButton action;
        ActiveEvent shown;
        int lastKey = int.MinValue;

        public void BuildView(RectTransform newsColumn)
        {
            parent = newsColumn;
            banner = null; shown = null; lastKey = int.MinValue;
        }

        protected override void OnBind()
        {
            sim.Events.Started += OnStarted;
            sim.Events.Resolved += OnResolved;
            shown = null; lastKey = int.MinValue;
        }

        protected override void OnUnbind()
        {
            sim.Events.Started -= OnStarted;
            sim.Events.Resolved -= OnResolved;
            HudKit.Kill(banner); banner = null; shown = null;
        }

        /// <summary>Story events open their question at once unless the player asked for fewer pop-ups.</summary>
        static bool Popups => App.Settings == null || App.Settings.EventPopups;

        /// <summary>Events the player answers (as opposed to ones that play out live on the planet).</summary>
        static bool IsChoice(EventDef d) =>
            d != null && d.kind != "celebrity" && d.kind != "escape" && d.kind != "inspector" && d.kind != "meteor" && d.kind != "weather";

        void OnStarted(ActiveEvent a)
        {
            if (!hud.Playing) return;
            if (a.awaitingChoice && Popups) QueueChoice(a);
            else { Audio.Play(Sfx.EventStart); Haptics.Light(); }
        }

        void QueueChoice(ActiveEvent a)
        {
            hud.EnqueueModal(() =>
            {
                // It may have timed out while another card was up.
                if (sim == null || sim.Events.Current != a || !a.awaitingChoice) return;
                hud.EventChoice.Open(sim, a);
            });
        }

        void OnResolved(EventOutcome o)
        {
            if (hud.EventChoice.IsOpen) hud.EventChoice.Hide();
            if (!hud.Playing || o == null || string.IsNullOrEmpty(o.text)) return;
            // An answer gets its result card straight away. Anything the player did not ask about (an ignored
            // question, or a live event with pop-ups off) arrives as a toast they can open if they are curious.
            bool answered = !o.auto && IsChoice(o.def);
            if (o.auto || (!answered && !Popups))
            {
                string money = o.money != 0 ? "  " + HudKit.Signed(o.money) : "";
                string text = (o.auto ? "You let it pass: " : "") + (o.def != null ? o.def.title : "Event") + money;
                HudUI.Toast(text, o.good ? "sentiment_satisfied" : "sentiment_dissatisfied", "Read", () => hud.EnqueueModal(() => hud.EventResult.Open(o)));
                return;
            }
            hud.EnqueueModal(() => hud.EventResult.Open(o));
        }

        /// <summary>Picks up an event that started while the player was in the menus or taking a postcard.</summary>
        public void EnterPlay()
        {
            ActiveEvent a = sim.Events.Current;
            if (a != null && a.awaitingChoice && Popups && !hud.EventChoice.IsOpen) QueueChoice(a);
        }

        public override void Tick()
        {
            if (parent == null) return;
            ActiveEvent a = sim.Events.Current;
            // A question waits in the banner whenever its card is not on screen (closed, queued or pop-ups off).
            if (a != null && a.awaitingChoice && hud.EventChoice.IsOpen) a = null;
            if (a != shown)
            {
                shown = a; lastKey = int.MinValue;
                HudKit.Kill(banner); banner = null;
                if (a != null) BuildBanner(a);
            }
            if (a != null) UpdateBanner(a);
        }

        void BuildBanner(ActiveEvent a)
        {
            RectTransform b = HudKit.HCard(parent, "Event", HudKit.GlassStrong, 12f, 14f, UITheme.Radius);
            b.SetAsFirstSibling();
            HudKit.SetPadding(b, 14, 14, 12, 12);
            disc = HudKit.IconDisc(b, Icons.Exists(a.def.icon) ? a.def.icon : "auto_awesome", 72f, UITheme.Grape);
            RectTransform col = UI.VStack(b, "Text", 2f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            title = UI.Label(col, a.def.title, UITheme.Small, UITheme.White, true);
            detail = HudKit.Para(col, "", UITheme.Tiny, HudKit.WhiteSoft);
            action = UI.Button(b, "Show me", null, ButtonStyle.Sun, OnAction);
            action.Hug(190f);
            action.gameObject.SetActive(false);
            banner = b.gameObject;
            UITween.Pop(b, 0.9f, 0.3f);
        }

        void UpdateBanner(ActiveEvent a)
        {
            int secs = Mathf.Max(0, Mathf.CeilToInt(a.timeLeft));
            if (a.awaitingChoice)
            {
                int key = 1000000 + secs;
                if (key == lastKey) return;
                lastKey = key;
                title.text = a.def.title;
                detail.text = "Your call  ·  " + (secs / 60) + ":" + (secs % 60).ToString("00") + " before it passes";
                detail.color = secs <= 10 ? UITheme.Coral : HudKit.WhiteSoft;
                SetAction("Decide", true);
                return;
            }
            switch (a.def.kind)
            {
                case "escape":
                {
                    int leftCount = sim.Events.EscapeesLeft;
                    int key = leftCount * 1000 + secs;
                    if (key == lastKey) return;
                    lastKey = key;
                    title.text = "Catch them! " + leftCount + " left";
                    detail.text = "Tap the runaways  ·  " + (secs / 60) + ":" + (secs % 60).ToString("00");
                    detail.color = secs <= 10 ? UITheme.Coral : HudKit.WhiteSoft;
                    SetAction("Show me", true);
                    break;
                }
                case "celebrity":
                {
                    bool here = a.vip >= 0 && sim.Tourists.Alive(a.vip, a.vipId);
                    int key = here ? 1 : 0;
                    if (key == lastKey) return;
                    lastKey = key;
                    title.text = here ? a.vipName + " is visiting" : a.def.title;
                    detail.text = here ? "Keep them happy and the whole galaxy hears about it." : "A very important guest is on the next ship in.";
                    SetAction("Follow", here);
                    break;
                }
                default:
                    if (lastKey == 0) return;
                    lastKey = 0;
                    title.text = a.def.title;
                    detail.text = a.def.text;
                    SetAction("Show me", a.located);
                    break;
            }
        }

        void SetAction(string label, bool on)
        {
            if (action.gameObject.activeSelf != on) action.gameObject.SetActive(on);
            if (on && action.LabelText != null && action.LabelText.text != label) { action.SetLabel(label); action.Hug(190f); }
        }

        void OnAction()
        {
            ActiveEvent a = sim != null ? sim.Events.Current : null;
            if (a == null || !hud.Playing) return;
            if (a.awaitingChoice)
            {
                if (!hud.EventChoice.IsOpen) hud.EventChoice.Open(sim, a);
                return;
            }
            if (a.def.kind == "celebrity")
            {
                if (a.vip >= 0 && sim.Tourists.Alive(a.vip, a.vipId)) hud.FollowGuest(a.vip);
                return;
            }
            Vector3 where = a.where;
            if (a.def.kind == "escape")
                foreach (Escapee e in sim.Events.Escapees) if (!e.caught) { where = e.pos; break; }
            session.Camera.FlyTo(where, 14f, 0.8f);
        }
    }

    /// <summary>
    /// "Something has happened, what do you do?" Closing it is fine: the question waits in a banner until it
    /// times out, and ignoring it counts as the last option.
    /// </summary>
    public sealed class EventChoiceCard : HudModal
    {
        ResortSim sim;
        ActiveEvent ev;
        UIBar timer;
        float timerTotal;
        bool urgent;
        int heldSpeed;  // the speed to hand back, or 0 if the clock was not slowed

        public void Open(ResortSim sim, ActiveEvent a)
        {
            this.sim = sim; ev = a;
            // The answer timer runs on the simulation clock: at triple speed the player would get a third of the
            // time to read the card. Drop to normal speed while it is up so the time limit is the same for everyone.
            if (!IsOpen) heldSpeed = 0;
            if (sim != null && sim.Clock.Speed > 1) { heldSpeed = sim.Clock.Speed; sim.Clock.Speed = 1; }
            Show();
            Audio.Play(Sfx.EventStart);
            Haptics.Medium();
        }

        protected override void Compose()
        {
            if (ev == null) return;
            RectTransform card = HudKit.ModalCard(Safe, "Event", CardWidth(920f));
            RectTransform head = UI.HStack(card, "Head", 20f, 0f, TextAnchor.MiddleLeft);
            HudKit.IconDisc(head, Icons.Exists(ev.def.icon) ? ev.def.icon : "campaign", 112f, UITheme.Grape);
            HudKit.Title(head, ev.def.title, UITheme.H3, 112f);
            UI.IconButton(head, "close", Hide, ButtonStyle.Ghost).ClickSound = Sfx.Back; // decide later, from the banner
            HudKit.Para(card, ev.def.text, UITheme.Body, UITheme.Ink);
            // The clock keeps running (at normal speed) while the card is up and silence picks the last answer, so show it.
            timerTotal = Mathf.Max(10f, ev.def.duration);
            timer = UI.Bar(card, UITheme.Teal, 14f);
            timer.Smooth = false;
            timer.Value = Mathf.Clamp01(ev.timeLeft / timerTotal);
            urgent = false;
            UI.Spacer(card, 0f, 4f);
            EventChoice[] choices = ev.def.choices;
            for (int i = 0; choices != null && i < choices.Length; i++)
            {
                int index = i;
                bool last = i == choices.Length - 1;
                ButtonStyle style = i == 0 ? ButtonStyle.Primary : last ? ButtonStyle.Ghost : ButtonStyle.Secondary;
                UIButton b = UI.Button(card, choices[i].label, null, style, () => Choose(index));
                HudKit.WrapLabel(b);
                if (last) { b.SetBackground(UITheme.Sand); }
            }
            UI.Label(card, "Time runs on while you decide. Close this and it waits in the corner; silence counts as the last answer.", UITheme.Tiny, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
        }

        void Choose(int index)
        {
            ResortSim s = sim; ActiveEvent a = ev;
            if (s != null && s.Events.Current == a) s.Events.Choose(index); // Resolved closes this card
            if (IsOpen) Hide();
        }

        void Update()
        {
            if (ev == null || timer == null) return;
            float k = Mathf.Clamp01(ev.timeLeft / timerTotal);
            timer.Value = k;
            bool nowUrgent = ev.timeLeft < 5f;
            if (nowUrgent != urgent)
            {
                urgent = nowUrgent;
                timer.Color = urgent ? UITheme.Coral : UITheme.Teal;
                if (urgent) { Haptics.Light(); UITween.Pop(timer.transform, 1.15f, 0.25f); }
            }
        }

        protected override void OnHide()
        {
            // Hand the speed back unless the player changed it meanwhile (or paused).
            if (heldSpeed > 0 && sim != null && App.Session != null && App.Session.Sim == sim && sim.Clock.Speed == 1) sim.Clock.Speed = heldSpeed;
            heldSpeed = 0;
            ev = null; sim = null; timer = null;
        }
    }

    /// <summary>How an event turned out, with what it did to the books, the reviews and the mood.</summary>
    public sealed class EventResultCard : HudModal
    {
        EventOutcome outcome;

        public void Open(EventOutcome o)
        {
            outcome = o;
            Show();
            Audio.Play(o.good ? Sfx.EventGood : Sfx.EventBad);
            if (o.good) Haptics.Success(); else Haptics.Warning();
        }

        protected override void Compose()
        {
            EventOutcome o = outcome;
            if (o == null) return;
            RectTransform card = HudKit.ModalCard(Safe, "Result", CardWidth(900f));
            RectTransform head = UI.HStack(card, "Head", 20f, 0f, TextAnchor.MiddleLeft);
            Image disc = HudKit.IconDisc(head, o.good ? "sentiment_very_satisfied" : "sentiment_dissatisfied", 112f, o.good ? UITheme.Teal : UITheme.Coral);
            UITween.Pop(disc.transform, 0.4f, 0.45f);
            RectTransform col = UI.VStack(head, "Titles", 0f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            UI.Line(col, o.good ? "THAT WENT WELL" : "THAT COULD HAVE GONE BETTER", UITheme.Tiny, o.good ? UITheme.TealDark : UITheme.CoralDark, true);
            Text t = UI.Label(col, o.def != null ? o.def.title : "", UITheme.H3, UITheme.Ink, true);
            t.BestFit(26);
            t.Size(-1f, 60f);
            HudKit.Para(card, o.text, UITheme.Body, UITheme.Ink);

            if (o.money != 0 || o.rep != 0f || o.happy != 0f)
            {
                RectTransform chips = UI.HStack(card, "Effects", 12f, 0f, TextAnchor.MiddleCenter);
                if (o.money != 0) Effect(chips, null, HudKit.Signed(o.money), o.money > 0);
                if (o.rep != 0f) Effect(chips, "star", (o.rep > 0f ? "+" : "-") + Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(o.rep))) + " reputation", o.rep > 0f);
                if (o.happy != 0f) Effect(chips, o.happy > 0f ? "sentiment_satisfied" : "sentiment_dissatisfied", (o.happy > 0f ? "+" : "-") + Mathf.Abs(o.happy).ToString("0.#") + " mood", o.happy > 0f);
            }
            UI.Button(card, o.good ? "Marvellous" : "Oh dear", null, o.good ? ButtonStyle.Secondary : ButtonStyle.Primary, Hide);
        }

        static void Effect(Transform parent, string icon, string text, bool good)
        {
            Color c = good ? UITheme.TealDark : UITheme.CoralDark;
            RectTransform chip = HudKit.HCard(parent, "Effect", UITheme.Paper, 0f, 8f, 28f);
            HudKit.SetPadding(chip, 18, 22, 10, 10);
            if (icon == null) HudKit.Coin(chip, 36f); else HudKit.Ico(chip, icon, 36, c);
            UI.Line(chip, text, UITheme.Small, c, true);
        }

        protected override void OnHide() { outcome = null; }
    }
}
