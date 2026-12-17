using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Transient messages just above the bottom bar. Two on screen at most; extras wait their turn (and
    /// hurry the oldest one along). A toast with an action is one big button: tap anywhere on it.
    /// </summary>
    public sealed class ToastsUI : HudPart
    {
        const int MaxVisible = 2;

        sealed class Toast
        {
            public GameObject go;
            public CanvasGroup group;
            public LayoutElement layout;
            public Request request;
            public string text;
            public float left, fade, height;
            public bool closing;
        }

        // After fading out, a closing toast folds its height away so the one above glides down instead of jumping.
        const float CollapseTime = 0.14f;

        struct Request { public string text, icon, actionLabel; public Action action; public bool danger; public float duration; }

        RectTransform layer, stack;
        readonly List<Toast> shown = new List<Toast>();
        readonly Queue<Request> queue = new Queue<Request>();
        float inset = 12f;
        bool landscape;

        public void BuildView(RectTransform toastLayer)
        {
            layer = toastLayer;
            Relayout();
        }

        /// <summary>Recreates the container for the current orientation. Anything on screen is carried over as a fresh toast.</summary>
        public void Relayout()
        {
            if (layer == null) return;
            // Rotating the phone (or changing text size) must not lose the Undo toast the player was about to tap.
            var carried = new List<Request>();
            foreach (Toast t in shown)
            {
                if (!t.closing && t.left > 0.3f) { Request r = t.request; r.duration = t.left; carried.Add(r); }
                HudKit.Kill(t.go);
            }
            shown.Clear();
            HudKit.Kill(stack);
            landscape = HudKit.IsLandscape;
            Vector2 area = HudKit.CanvasSize();
            stack = UI.VStack(layer, "Toast stack", 8f, 0f, TextAnchor.LowerCenter, false);
            if (!landscape) stack.Dock(0f, 100f, inset, 36f);
            else
            {
                // The dominant-hand corner belongs to the bar and toolbars, so toasts take the other one.
                bool left = App.Settings != null && App.Settings.LeftHanded;
                float ax = left ? 1f : 0f;
                float w = Mathf.Clamp(area.x - 960f, 520f, 920f);
                stack.Pin(new Vector2(ax, 0f), new Vector2(ax, 0f), new Vector2(left ? -16f : 16f, 16f), new Vector2(w, 100f));
            }
            stack.Fit(false, true);
            foreach (Request r in carried) Present(r);
        }

        public void Show(string text, string icon = null, string actionLabel = null, Action action = null, bool danger = false, float duration = 0f)
        {
            if (string.IsNullOrEmpty(text) || stack == null) return;
            // Saying the same thing twice just refreshes the first one.
            foreach (Toast t in shown)
                if (!t.closing && t.text == text) { t.left = Mathf.Max(t.left, 2f); UITween.Pop(t.go.transform, 0.94f, 0.2f); return; }
            foreach (Request r in queue) if (r.text == text) return;
            if (duration <= 0f) duration = actionLabel != null ? 5.5f : Mathf.Clamp(2.2f + text.Length * 0.045f, 2.8f, 6f);
            var req = new Request { text = text, icon = icon, actionLabel = actionLabel, action = action, danger = danger, duration = duration };
            if (Live() < MaxVisible) Present(req); else queue.Enqueue(req);
        }

        public void Clear()
        {
            foreach (Toast t in shown) HudKit.Kill(t.go);
            shown.Clear();
            queue.Clear();
        }

        int Live()
        {
            int n = 0;
            foreach (Toast t in shown) if (!t.closing) n++;
            return n;
        }

        void Present(Request r)
        {
            RectTransform rt = HudKit.HCard(stack, "Toast", r.danger ? UITheme.Danger : HudKit.GlassStrong, 12f, 14f, UITheme.Radius, true);
            HudKit.SetPadding(rt, 24, r.actionLabel != null ? 12 : 26, 12, 12);
            LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = UITheme.Touch - 8f;
            if (!string.IsNullOrEmpty(r.icon)) HudKit.Ico(rt, r.icon, 40, r.danger ? UITheme.White : UITheme.Sun);
            Text label = UI.Label(rt, r.text, UITheme.Small, UITheme.White, true);
            LayoutElement ll = label.gameObject.AddComponent<LayoutElement>();
            ll.minWidth = 0f;
            var toast = new Toast { go = rt.gameObject, group = rt.Group(), layout = le, request = r, text = r.text, left = r.duration };
            Action act = r.action;
            if (r.actionLabel != null)
            {
                RectTransform pill = HudKit.HCard(rt, "Action", UITheme.Sun, 0f, 0f, 30f);
                HudKit.SetPadding(pill, 26, 26, 14, 14);
                UI.Line(pill, r.actionLabel, UITheme.Small, UITheme.Ink, true, TextAnchor.MiddleCenter);
            }
            HudKit.Clickable(rt, () => { act?.Invoke(); Close(toast); }, act != null ? (Sfx?)null : Sfx.Tap);
            toast.group.alpha = 0f;
            shown.Add(toast);
            UITween.Pop(rt, 0.86f, 0.26f);
        }

        void Close(Toast t)
        {
            if (t.closing) return;
            t.closing = true; t.fade = 1f;
            t.group.blocksRaycasts = false;
            t.height = t.go != null ? ((RectTransform)t.go.transform).rect.height : 0f;
        }

        /// <summary>Runs timers and fades, and keeps the stack sitting just above whatever covers the bottom of the screen.</summary>
        public void Animate(float dt, float bottomInset)
        {
            if (stack == null) return;
            if (!landscape)
            {
                inset = Mathf.Lerp(inset, bottomInset, 1f - Mathf.Exp(-dt * 12f));
                if (Mathf.Abs(inset - bottomInset) < 0.5f) inset = bottomInset;
                Vector2 p = stack.anchoredPosition;
                if (p.y != inset) { p.y = inset; stack.anchoredPosition = p; }
            }
            if (shown.Count == 0) return;
            bool hurry = queue.Count > 0;
            for (int i = shown.Count - 1; i >= 0; i--)
            {
                Toast t = shown[i];
                if (t.go == null) { shown.RemoveAt(i); continue; }
                if (t.closing)
                {
                    t.fade -= dt * 6f;
                    t.group.alpha = Mathf.Clamp01(t.fade);
                    if (t.fade <= 0f && t.height > 1f)
                    {
                        // Fold away: fade covers 1 → 0, then the height shrinks over CollapseTime.
                        float k = Mathf.Clamp01(1f + t.fade / (6f * CollapseTime));
                        t.layout.minHeight = 0f;
                        t.layout.preferredHeight = t.height * k * k;
                        if (k > 0f) continue;
                    }
                    if (t.fade <= 0f) { HudKit.Kill(t.go); shown.RemoveAt(i); }
                    continue;
                }
                if (t.group.alpha < 1f) t.group.alpha = Mathf.Min(1f, t.group.alpha + dt * 8f);
                t.left -= dt;
                if (hurry && i == 0) t.left = Mathf.Min(t.left, 0.5f);
                if (t.left <= 0f) Close(t);
            }
            if (queue.Count > 0 && Live() < MaxVisible) Present(queue.Dequeue());
        }
    }

    /// <summary>
    /// Turns things that just happened into feedback: undo toasts after edits, refusals, level-ups,
    /// the welcome-back card, first-use tips for each tool and warnings when saving fails.
    /// </summary>
    public sealed class FeedbackUI : HudPart
    {
        const string TipPrefix = "pr.hud.tip.";
        int celebratedLevel;
        bool levelQueued, welcomed, saveWarned;
        float lastSaveWarning = -999f;

        protected override void OnBind()
        {
            celebratedLevel = sim.Progress.Level;
            levelQueued = false; welcomed = false;
            sim.LevelUp += OnLevelUp;
            sim.Toast += OnSimToast;
            session.Build.Did += OnDid;
            session.Build.Stepped += OnStepped;
            session.Build.Denied += OnDenied;
            session.Build.ModeChanged += OnModeChanged;
            session.Returned += OnReturned;
        }

        protected override void OnUnbind()
        {
            sim.LevelUp -= OnLevelUp;
            sim.Toast -= OnSimToast;
            session.Returned -= OnReturned;
            if (session.Build != null)
            {
                session.Build.Did -= OnDid;
                session.Build.Stepped -= OnStepped;
                session.Build.Denied -= OnDenied;
                session.Build.ModeChanged -= OnModeChanged;
            }
        }

        /// <summary>Away for less than this, a return is a quiet note rather than a card.</summary>
        const double BriefAbsenceSeconds = 15 * 60;

        /// <summary>
        /// Back from the background with takings to collect. A quick look at a message gets a small note; a
        /// proper break gets the welcome back card, now or when play next begins.
        /// </summary>
        void OnReturned()
        {
            // A welcome back card still on screen (not yet doubled) simply grows by the new takings.
            if (hud.Welcome.TryGrow(session, session.OfflineEarnings, session.SecondsAway)) { welcomed = true; return; }
            if (session.SecondsAway < BriefAbsenceSeconds && hud.Playing)
            {
                welcomed = true;
                HudUI.Toast("+" + Economy.Format(session.OfflineEarnings) + " banked while you were away", "beach_access");
                Audio.Play(Sfx.Coin, 0.7f);
                return;
            }
            welcomed = false;
            if (hud.Playing) EnterPlay();
        }

        /// <summary>Called once each time play begins on a planet (after the menu, a load or a planet switch).</summary>
        public void EnterPlay()
        {
            if (!welcomed)
            {
                welcomed = true;
                if (session.OfflineEarnings > 0 && !hud.Tutorial.Active)
                {
                    GameSession s = session;
                    // The card keeps its own sum: a second trip away before it shows adds to it, never replaces it.
                    hud.Welcome.Add(s, s.OfflineEarnings, s.SecondsAway);
                    hud.EnqueueModal(() => { if (hud.Session == s) hud.Welcome.OpenWaiting(s); });
                }
            }
            if (App.Saves != null && App.Saves.LastWriteFailed) SaveFailed();
        }

        void OnSimToast(string text) { if (hud.Playing) hud.Toasts.Show(text, "campaign"); }

        void OnDid(string text)
        {
            if (!hud.Playing) return;
            BuildController b = session.Build;
            hud.Toasts.Show(text, "undo", "Undo", () => { if (b != null) b.Undo(); });
        }

        // Undo and redo say what they changed, and offer the way back, so a mis-tap is never a mystery.
        void OnStepped(BuildCommand c, bool wasUndo)
        {
            if (!hud.Playing || c == null) return;
            BuildController b = session.Build;
            if (wasUndo) hud.Toasts.Show("Undone: " + c.Label, "undo", "Redo", () => { if (b != null) b.Redo(); });
            else hud.Toasts.Show("Redone: " + c.Label, "redo", "Undo", () => { if (b != null) b.Undo(); });
        }

        void OnDenied(string reason)
        {
            if (!hud.Playing || string.IsNullOrEmpty(reason)) return;
            hud.Toasts.Show(reason, "block", null, null, true, 2.4f);
        }

        // ------------------------------------------------------------------ first-use tips

        void OnModeChanged()
        {
            if (!hud.Playing || hud.Tutorial.Active) return;
            switch (session.Build.Mode)
            {
                case BuildMode.Path: Tip("path", "Paths join up by themselves. Start on a doorstep or an existing path and guests will find their way."); break;
                case BuildMode.Sculpt: Tip("terrain", "Press and hold to keep sculpting. Buildings flatten their own plot, so this is purely for showing off."); break;
                case BuildMode.Bulldoze: Tip("bulldoze", "You get most of the money back for anything you remove, and Undo takes back anything from the last couple of minutes."); break;
                case BuildMode.Move: Tip("move", "Moving is free. You can also press and hold any building to pick it up."); break;
            }
        }

        void Tip(string id, string text)
        {
            string key = TipPrefix + id;
            if (PlayerPrefs.GetInt(key, 0) == 1) return;
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
            hud.Toasts.Show(text, "lightbulb", "Got it", null, false, 10f);
        }

        // ------------------------------------------------------------------ level up

        void OnLevelUp(int level)
        {
            if (levelQueued) return; // one card covers every level gained since the last one
            levelQueued = true;
            GameSession s = session;
            hud.EnqueueModal(() =>
            {
                levelQueued = false;
                if (hud.Session != s) return;
                int from = celebratedLevel, to = s.Sim.Progress.Level;
                celebratedLevel = to;
                if (to > from) hud.LevelUp.Open(s, from, to);
            });
        }

        // ------------------------------------------------------------------ saving

        public void SaveFailed()
        {
            saveWarned = true;
            if (Time.unscaledTime - lastSaveWarning < 120f) return;
            lastSaveWarning = Time.unscaledTime;
            hud.Toasts.Show("Could not save your progress. Free up a little storage and we will keep trying.", "sd_card_alert", "Retry",
                () => { if (App.Saves != null) App.Saves.Capture(App.Session); }, true, 9f);
        }

        public void SaveRecovered()
        {
            if (!saveWarned) return;
            saveWarned = false; lastSaveWarning = -999f;
            hud.Toasts.Show("Saving is working again. Phew.", "save");
        }
    }

    /// <summary>The level-up celebration: new level and title, the reward, and everything that just unlocked.</summary>
    public sealed class LevelUpCard : HudModal
    {
        GameSession session;
        int from, to;
        string firstCategory;

        public void Open(GameSession s, int fromLevel, int toLevel)
        {
            session = s; from = fromLevel; to = toLevel;
            Show();
            Audio.Play(Sfx.LevelUp);
            Haptics.Success();
            if (Effects.Instance != null && s != null && s.Planet != null)
            {
                Vector3 centre = s.Sim.ResortCentre;
                if (s.Planet.IsVisible(centre)) Effects.Instance.ConfettiBurst(s.Planet.SurfacePoint(centre, 2.5f), centre, 50);
            }
        }

        protected override void OnHide() { session = null; }

        static int RewardFor(GameData data, int level)
        {
            int i = level - 2;
            return i >= 0 && i < data.Levels.Length ? data.Levels[i].reward : 2500 + level * 250;
        }

        protected override void Compose()
        {
            if (session == null || session.Sim == null) return;
            ResortSim sim = session.Sim;
            GameData data = sim.Data;
            RectTransform card = HudKit.ModalCard(Safe, "Level up", CardWidth(940f), UITheme.Pad, UITheme.PadSmall);

            RectTransform head = UI.HStack(card, "Head", 22f, 0f, TextAnchor.MiddleLeft);
            Image disc = UI.Image(head, "Disc", UISprites.Circle, UITheme.Sun);
            disc.Size(150f, 150f);
            Image ring = UI.Image(disc.transform, "Ring", UISprites.Ring, UITheme.SunDark);
            ring.rectTransform.Stretch(-10f, -10f, -10f, -10f);
            Text num = UI.Line(disc.transform, to.ToString(), UITheme.H1, UITheme.Ink, true, TextAnchor.MiddleCenter);
            num.rectTransform.Stretch();
            UITween.Pop(disc.transform, 0.2f, 0.6f);
            RectTransform titles = UI.VStack(head, "Titles", 0f, 0f, TextAnchor.MiddleLeft);
            LayoutElement tl = titles.Size(-1f, -1f, 1f);
            tl.minWidth = 0f; tl.preferredWidth = 0f;
            UI.Line(titles, "LEVEL UP", UITheme.Small, UITheme.CoralDark, true);
            Text title = UI.Label(titles, sim.Progress.LevelTitle, UITheme.H3, UITheme.Ink, true);
            title.BestFit(24);
            title.Size(-1f, 100f);

            int reward = 0;
            for (int l = from + 1; l <= to; l++) reward += RewardFor(data, l);
            if (reward > 0 && !sim.Sandbox)
            {
                RectTransform bonus = HudKit.HCard(card, "Bonus", UITheme.WithAlpha(UITheme.Sun, 0.35f), 14f, 10f);
                UI.Line(bonus, "A little something from head office:", UITheme.Small, UITheme.Ink);
                UI.Spacer(bonus, 0f, 0f, true);
                Text sumText = HudKit.Money(bonus, reward, UITheme.Body, UITheme.Ink);
                // Count the bonus up once the card has popped in; the width is fixed first so the row stays put.
                sumText.Size(Mathf.Ceil(sumText.preferredWidth) + 4f);
                UITween.Count(sumText, 0, reward, v => Economy.Format(v), 0.9f);
            }

            // Everything that needed a level in (from, to].
            var rows = new List<Action<Transform>>();
            firstCategory = null;
            // Buildings another planet already unlocked are old news here, and other planets' local specialities no news at all.
            int carried = sim.CarriedLevel;
            foreach (BuildingDef d in data.Buildings)
            {
                if (d.wild || d.unlock <= from || d.unlock > to || d.unlock <= carried || !sim.Offers(d)) continue;
                BuildingDef def = d;
                if (firstCategory == null) firstCategory = def.IsLocal ? BuildMenuSheet.LocalTab : def.cat;
                string what = def.IsLocal ? UITheme.CategoryName(def.cat) + " · only here" : UITheme.CategoryName(def.cat);
                rows.Add(p => Unlock(p, UITheme.CategoryIcon(def.cat), UITheme.CategoryColor(def.cat), def.name, what));
            }
            foreach (ThemeDef t in data.Themes)
                if (t.unlock > from && t.unlock <= to && string.IsNullOrEmpty(t.pack) && Earned(t.earn)) { ThemeDef th = t; rows.Add(p => Unlock(p, "palette", UITheme.Grape, th.name, "Building theme")); }
            foreach (PathStyleDef s in data.Paths)
                if (s.unlock > from && s.unlock <= to && Earned(s.earn)) { PathStyleDef ps = s; rows.Add(p => Unlock(p, "route", UITheme.Hex("#C9A26B"), ps.name, "Path")); }
            foreach (PackageDef k in data.Packages)
                if (k.unlock > from && k.unlock <= to) { PackageDef pk = k; rows.Add(p => Unlock(p, "luggage", UITheme.Coral, pk.name, "Holiday package")); }
            foreach (AdDef a in data.Ads)
                if (a.unlock > from && a.unlock <= to) { AdDef ad = a; rows.Add(p => Unlock(p, "campaign", UITheme.Grape, ad.name, "Advert")); }
            foreach (ShipDef s in data.Ships)
                if (s.unlock > from && s.unlock <= to) { ShipDef sh = s; rows.Add(p => Unlock(p, "rocket_launch", UITheme.Sky, sh.name, "Ship, " + sh.seats + " seats")); }
            foreach (SpeciesDef s in data.Species)
                if (s.unlock > from && s.unlock <= to) { SpeciesDef sp = s; rows.Add(p => Unlock(p, "emoji_people", UITheme.Teal, string.IsNullOrEmpty(sp.plural) ? sp.name : sp.plural, "New visitors")); }

            if (rows.Count > 0)
            {
                HudKit.Header(card, "Just unlocked");
                const float rowHeight = 84f;
                float room = Mathf.Max(rowHeight * 2f, Area.y - 760f);
                if (rows.Count * (rowHeight + 8f) <= room)
                {
                    RectTransform plain = UI.VStack(card, "Unlocks", 8f, 0f);
                    foreach (Action<Transform> r in rows) r(plain);
                }
                else
                {
                    ScrollRect scroll = UI.Scroll(card, "Unlocks", true, out RectTransform content, 8f, 0f);
                    scroll.Size(-1f, room);
                    foreach (Action<Transform> r in rows) r(content);
                }
            }
            else HudKit.Para(card, "Nothing new to build this time, just the warm glow of progress.", UITheme.Small, UITheme.InkSoft, TextAnchor.MiddleCenter);

            RectTransform buttons = UI.HStack(card, "Buttons", 12f, 0f, TextAnchor.MiddleCenter);
            buttons.Size(-1f, UITheme.Touch);
            UIButton ok = UI.Button(buttons, "Lovely", null, firstCategory != null ? ButtonStyle.Ghost : ButtonStyle.Primary, Hide);
            ok.Size(firstCategory != null ? 240f : -1f, -1f, firstCategory != null ? -1f : 1f);
            if (firstCategory != null)
            {
                string cat = firstCategory;
                UIButton see = UI.Button(buttons, "Show me", "construction", ButtonStyle.Primary, () => { Hide(); HudUI.OpenBuildMenu(cat); });
                see.Size(-1f, -1f, 1f);
                if (Hud.I != null && Hud.I.LeftHanded) ok.transform.SetAsLastSibling();
            }
        }

        /// <summary>Looks that also need a Passport stamp are only news once the stamp is in.</summary>
        static bool Earned(string earn) => App.Career == null || App.Career.Unlocked(earn);

        static void Unlock(Transform parent, string icon, Color color, string name, string kind)
        {
            RectTransform row = HudKit.HCard(parent, "Unlock", UITheme.Paper, 10f, 14f);
            row.Size(-1f, 84f);
            HudKit.IconDisc(row, icon, 60f, color, UITheme.Ink);
            Text n = UI.Label(row, name, UITheme.Small, UITheme.Ink, true);
            n.BestFit(20);
            LayoutElement nl = n.Size(-1f, 60f, 1f);
            nl.minWidth = 0f; nl.preferredWidth = 0f;
            UI.Line(row, kind, UITheme.Tiny, UITheme.InkSoft, false, TextAnchor.MiddleRight);
            UI.Spacer(row, 6f);
        }
    }

    /// <summary>"While you were away..." Shown once when a planet loads with offline earnings.</summary>
    public sealed class WelcomeBackCard : HudModal
    {
        /// <summary>How long away still earns: longer with First Class.</summary>
        static double CapSeconds => FirstClass.OfflineCapSeconds(App.Saves != null ? App.Saves.Game : null);
        GameSession session;
        bool doubled, busy, capped;
        int amount;
        double secondsAway;
        double shownAmount; // what the figure last counted up to
        // Takings waiting for the card to be shown (one or more trips away), and whose they are.
        GameSession waitingFor;
        int waitingAmount;
        double waitingSeconds;
        bool waitingCapped;

        /// <summary>Adds a trip away's takings to the card that will show next.</summary>
        public void Add(GameSession s, int earned, double seconds)
        {
            if (s == null || earned <= 0) return;
            if (waitingFor != s) { waitingFor = s; waitingAmount = 0; waitingSeconds = 0; waitingCapped = false; }
            waitingAmount += earned; waitingSeconds += seconds; waitingCapped |= seconds > CapSeconds + 60;
        }

        /// <summary>
        /// If this session's card is on screen and its bonus not yet taken (or being fetched), the new takings join
        /// it and the card redraws. Each amount is then offered for doubling exactly once.
        /// </summary>
        public bool TryGrow(GameSession s, int earned, double seconds)
        {
            if (earned <= 0 || !IsOpen || session != s || doubled || busy) return false;
            amount += earned; secondsAway += seconds; capped |= seconds > CapSeconds + 60;
            Recompose();
            Audio.Play(Sfx.Coin, 0.7f);
            return true;
        }

        /// <summary>Shows the card with everything waiting for this session (queued: does nothing if already shown).</summary>
        public void OpenWaiting(GameSession s)
        {
            if (waitingFor != s || waitingAmount <= 0) return;
            session = s; doubled = false; busy = false; shownAmount = 0;
            amount = waitingAmount; secondsAway = waitingSeconds; capped = waitingCapped;
            waitingFor = null; waitingAmount = 0; waitingSeconds = 0; waitingCapped = false;
            Show();
            Audio.Play(Sfx.CoinBig);
            Haptics.Success();
        }

        protected override void OnHide() { session = null; }

        protected override void Compose()
        {
            if (session == null) return;
            RectTransform card = HudKit.ModalCard(Safe, "Welcome back", CardWidth(860f));
            HudKit.IconDisc(HudKit.CentreRow(card), "beach_access", 132f, UITheme.Teal);
            UI.Label(card, "Welcome back!", UITheme.H2, UITheme.Ink, true, TextAnchor.MiddleCenter);
            string away = HudKit.Duration(Math.Min(secondsAway, CapSeconds));
            string lead = capped
                ? "The resort ran itself while you were gone. The staff banked the first " + away + " of takings:"
                : "The resort ran itself for " + away + " while you were gone, and nobody set fire to anything. Takings:";
            HudKit.Para(card, lead, UITheme.Small, UITheme.InkSoft, TextAnchor.MiddleCenter);

            RectTransform sum = UI.HStack(card, "Sum", 14f, 0f, TextAnchor.MiddleCenter);
            sum.Size(-1f, 96f);
            RectTransform coin = HudKit.Coin(sum, 72f);
            double total = doubled ? amount * 2.0 : amount;
            Text figure = UI.Line(sum, "+" + Economy.Format(total), UITheme.H1, UITheme.Ink, true);
            // Takings count up from what was shown before (zero, or the single amount once it is doubled).
            figure.Size(Mathf.Ceil(figure.preferredWidth) + 8f);
            if (shownAmount != total)
            {
                double from = shownAmount;
                shownAmount = total;
                UITween.Count(figure, from, total, v => "+" + Economy.Format(v), doubled ? 0.7f : 1.1f);
                UITween.Pop(coin, 1.3f, 0.35f);
            }

            if (!doubled && App.Store != null && App.Store.RewardedOffered)
            {
                bool free = App.Store.AdsRemoved;
                UIButton twice = UI.Button(card, free ? "Double it" : "Watch an ad to double it", free ? "auto_awesome" : "smart_display", ButtonStyle.Sun, DoubleIt);
                twice.Interactable = !busy;
            }
            UI.Button(card, doubled ? "Lovely" : "Collect", "check", ButtonStyle.Primary, Hide);

            // Free players who were away longer than the cap: say, once here, what First Class would have kept.
            if (capped && App.Store != null && !App.Store.HasFirstClass && App.Store.StoreAvailable)
            {
                HudKit.Para(card, "First Class keeps the tills open for " + FirstClass.OfflineHours + " hours instead of " + FirstClass.FreeOfflineHours + ".",
                    UITheme.Tiny, UITheme.InkSoft, TextAnchor.MiddleCenter);
                ShellKit.SoftButton(card, "About First Class", "workspace_premium", () =>
                {
                    Hide();
                    ShellUI.OpenFirstClass("Away for a while? First Class banks " + FirstClass.OfflineHours + " hours of takings while you are gone, not " + FirstClass.FreeOfflineHours + ".", "beach_access");
                }, 88f);
            }
        }

        void DoubleIt()
        {
            if (busy || doubled || session == null) return;
            busy = true;
            GameSession s = session;
            int bonus = amount; // what the card shows, not whatever the session earned most recently
            App.Store.ShowRewarded(ok =>
            {
                busy = false;
                if (!ok)
                {
                    HudUI.Toast("No advert turned up, so no bonus this time.", "smart_display");
                    return;
                }
                if (App.Session != s || s.Sim == null) return;
                s.Sim.Economy.Earn(bonus, Ledger.Other);
                doubled = true;
                Audio.Play(Sfx.CoinBig);
                Haptics.Success();
                if (IsOpen && session == s) Recompose();
            });
        }
    }
}
