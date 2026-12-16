using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Shared pieces for planet stars, the Resort Awards and board challenges.</summary>
    public static class GoalsKit
    {
        /// <summary>A row of star icons: gold for earned, an outline for still to come.</summary>
        public static RectTransform StarRow(Transform parent, int earned, int total, int size, Color? empty = null)
        {
            RectTransform row = UI.HStack(parent, "Stars", 2f, 0f, TextAnchor.MiddleCenter);
            for (int i = 0; i < total; i++)
                HudKit.Ico(row, i < earned ? "star" : "star_border", size, i < earned ? UITheme.Trophy : empty ?? UITheme.Disabled);
            return row;
        }

        static string GoalCount(ObjectiveDef g, int current) => ObjectiveChip.Describe(g, Mathf.Min(current, g.amount));

        /// <summary>
        /// The planet's star goals with live progress, plus when the next Resort Awards are and how many trophies
        /// this resort has won (the Manage overview).
        /// </summary>
        public static void PlanetCard(Transform list, ResortSim sim, List<Action> live)
        {
            if (sim == null || sim.Sandbox) return;
            PlanetStars stars = sim.Stars;
            RectTransform card = HudKit.VCard(list, "Planet stars", UITheme.Paper, 20f, 8f);
            RectTransform head = UI.HStack(card, "Head", 14f, 0f, TextAnchor.MiddleLeft);
            HudKit.IconDisc(head, "star", 68f, UITheme.Trophy);
            Text title = UI.Label(head, sim.Planet.name + " stars", UITheme.Body, UITheme.Ink, true);
            title.BestFit(22);
            LayoutElement tl = title.Size(-1f, 68f, 1f);
            tl.minWidth = 0f; tl.preferredWidth = 0f;
            StarRow(head, stars.Count, stars.Goals.Length, 44);

            if (stars.Goals.Length == 0)
                HudKit.Para(card, "This planet has no star goals yet.", UITheme.Tiny, UITheme.InkSoft);
            for (int i = 0; i < stars.Goals.Length; i++)
            {
                ObjectiveDef g = stars.Goals[i];
                bool have = stars.Has(i);
                RectTransform row = HudKit.HCard(card, "Goal", have ? UITheme.WithAlpha(UITheme.Trophy, 0.12f) : UITheme.WithAlpha(UITheme.Sand, 0.5f), 14f, 12f);
                HudKit.Ico(row, have ? "star" : "star_border", 44, have ? UITheme.Trophy : UITheme.Disabled);
                RectTransform col = UI.VStack(row, "Text", 3f, 0f, TextAnchor.MiddleLeft);
                LayoutElement cl = col.Size(-1f, -1f, 1f);
                cl.minWidth = 0f; cl.preferredWidth = 0f;
                UI.Label(col, g.title, UITheme.Small, UITheme.Ink, true);
                HudKit.Para(col, g.desc, UITheme.Tiny, UITheme.InkSoft);
                if (!have)
                {
                    UIBar bar = UI.Bar(col, UITheme.Trophy, 14f);
                    Text count = UI.Line(col, "", UITheme.Tiny, UITheme.InkSoft, true);
                    int index = i, shown = int.MinValue;
                    live.Add(() =>
                    {
                        bar.Value = stars.Progress(index, out int cur);
                        if (cur == shown) return;
                        shown = cur;
                        string text = GoalCount(g, cur);
                        count.text = text;
                        count.gameObject.SetActive(text.Length > 0);
                    });
                    if (g.reward > 0) HudKit.Money(row, g.reward, UITheme.Tiny, UITheme.Ink);
                }
                else UI.Line(row, "Earned", UITheme.Tiny, UITheme.Trophy, true, TextAnchor.MiddleRight);
            }

            // The awards and the board, in one line each.
            RectTransform awards = UI.HStack(card, "Awards", 10f, 0f, TextAnchor.MiddleLeft);
            awards.Size(-1f, 48f);
            HudKit.Ico(awards, "emoji_events", 32, UITheme.Trophy);
            Text when = UI.Line(awards, "", UITheme.Tiny, UITheme.Ink, true);
            int shownHours = -1;
            live.Add(() =>
            {
                int hours = Mathf.CeilToInt(sim.Awards.DaysLeft * 24f);
                if (hours == shownHours) return;
                shownHours = hours;
                int t = sim.Awards.State.trophies;
                string trophies = t == 0 ? "no trophies yet" : t == 1 ? "1 trophy won here" : t + " trophies won here";
                when.text = "Resort Awards in " + HudKit.GameSpan(sim.Awards.DaysLeft * GameClock.DayLength) + "  ·  " + trophies;
            });
            if (sim.Challenges.Completed > 0)
            {
                RectTransform ch = UI.HStack(card, "Challenges", 10f, 0f, TextAnchor.MiddleLeft);
                ch.Size(-1f, 44f);
                HudKit.Ico(ch, "flag", 32, UITheme.Teal);
                UI.Line(ch, sim.Challenges.Completed == 1 ? "1 board challenge completed here" : sim.Challenges.Completed + " board challenges completed here", UITheme.Tiny, UITheme.Ink, true);
            }
        }

        /// <summary>A burst of confetti over the resort, if it is on screen.</summary>
        public static void Confetti(int count)
        {
            Hud hud = Hud.I;
            GameSession s = hud != null ? hud.Session : null;
            if (Effects.Instance == null || s == null || s.Planet == null) return;
            Vector3 centre = s.Sim.ResortCentre;
            if (s.Planet.IsVisible(centre)) Effects.Instance.ConfettiBurst(s.Planet.SurfacePoint(centre, 2.5f), centre, count);
        }
    }

    /// <summary>
    /// The HUD's side of the longer-term goals: the board's challenge banner in the news column (offer, then a
    /// progress strip once accepted), and queueing the awards ceremony and star celebrations as cards.
    /// </summary>
    public sealed class GoalsUI : HudPart
    {
        RectTransform parent;
        GameObject banner;
        ChallengeDef shownDef;
        bool shownActive;
        Text title, detail, count;
        UIBar bar;
        int lastKey = int.MinValue;

        public void BuildView(RectTransform newsColumn)
        {
            parent = newsColumn;
            banner = null; shownDef = null; lastKey = int.MinValue;
        }

        protected override void OnBind()
        {
            ChallengeBoard b = sim.Challenges;
            b.Offered += OnOffered;
            b.Done += OnDone;
            b.Failed += OnFailed;
            sim.Awards.Ceremony += OnCeremony;
            sim.Stars.Earned += OnStar;
            if (App.Settings != null)
            {
                App.Settings.Changed += OnSettings;
                b.Enabled = App.Settings.Challenges;
            }
            shownDef = null; lastKey = int.MinValue;
        }

        protected override void OnUnbind()
        {
            ChallengeBoard b = sim.Challenges;
            b.Offered -= OnOffered;
            b.Done -= OnDone;
            b.Failed -= OnFailed;
            sim.Awards.Ceremony -= OnCeremony;
            sim.Stars.Earned -= OnStar;
            if (App.Settings != null) App.Settings.Changed -= OnSettings;
            HudKit.Kill(banner); banner = null; shownDef = null;
        }

        void OnSettings() { if (sim != null && App.Settings != null) sim.Challenges.Enabled = App.Settings.Challenges; }

        void OnOffered(ChallengeDef d)
        {
            if (!hud.Playing || hud.Tutorial.Active) return;
            Audio.Play(Sfx.Pop);
            Haptics.Light();
        }

        void OnDone(ChallengeDef d, int cash, int xp)
        {
            if (!hud.Playing) return;
            Audio.Play(Sfx.CoinBig);
            Haptics.Success();
            GoalsKit.Confetti(28);
            HudUI.Toast("Challenge complete: " + d.title + "!  " + HudKit.Signed(cash) + ", +" + xp + " XP", "emoji_events");
        }

        void OnFailed(ChallengeDef d)
        {
            if (!hud.Playing) return;
            HudUI.Toast("Time's up on " + d.title + ". No harm done: the board will think of something else.", "hourglass_bottom");
        }

        void OnCeremony(AwardCeremony c)
        {
            if (c == null) return;
            hud.EnqueueModal(() => { if (sim != null) hud.Awards.Open(c); });
        }

        void OnStar(int index, ObjectiveDef goal)
        {
            ResortSim s = sim;
            hud.EnqueueModal(() => { if (sim == s && s != null) hud.StarCard.Open(s, index, goal); });
        }

        public override void Tick()
        {
            if (parent == null) return;
            ChallengeBoard b = sim.Challenges;
            ChallengeDef d = b.Def;
            // Offers wait until the tutorial is done; nothing important ever hides behind a challenge.
            if (d != null && !b.Active && hud.Tutorial.Active) d = null;
            if (d != shownDef || (d != null && b.Active != shownActive))
            {
                shownDef = d; shownActive = d != null && b.Active; lastKey = int.MinValue;
                HudKit.Kill(banner); banner = null;
                if (d != null) { if (b.Active) BuildActive(d); else BuildOffer(b, d); }
            }
            if (d != null) Update(b);
        }

        RectTransform Shell(string icon, float disc)
        {
            RectTransform card = HudKit.HCard(parent, "Challenge", HudKit.GlassStrong, 12f, 12f, UITheme.Radius);
            card.SetSiblingIndex(Mathf.Min(1, parent.childCount - 1));
            HudKit.SetPadding(card, 14, 10, 10, 10);
            HudKit.IconDisc(card, Icons.Exists(icon) ? icon : "flag", disc, UITheme.Trophy);
            banner = card.gameObject;
            return card;
        }

        static RectTransform TextColumn(Transform card)
        {
            RectTransform col = UI.VStack(card, "Text", 2f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            return col;
        }

        void BuildOffer(ChallengeBoard b, ChallengeDef d)
        {
            RectTransform card = Shell(d.icon, 72f);
            RectTransform col = TextColumn(card);
            title = UI.Label(col, "Board challenge: " + d.title, UITheme.Small, UITheme.White, true);
            title.BestFit(18);
            HudKit.Para(col, b.Text + ".  Reward " + Economy.Format(b.RewardCash) + " and " + b.RewardXp + " XP.", UITheme.Tiny, HudKit.WhiteSoft);
            detail = UI.Line(col, "", UITheme.Tiny, HudKit.WhiteSoft);
            UIButton accept = UI.Button(card, "Accept", null, ButtonStyle.Sun, OnAccept);
            accept.Hug(170f);
            UIButton later = UI.IconButton(card, "close", OnDecline, ButtonStyle.Dark, 84f);
            later.ClickSound = Sfx.Back;
            if (hud.LeftHanded) { later.transform.SetSiblingIndex(0); accept.transform.SetSiblingIndex(1); }
            UITween.Pop(card, 0.9f, 0.3f);
        }

        void BuildActive(ChallengeDef d)
        {
            RectTransform card = Shell(d.icon, 60f);
            RectTransform col = TextColumn(card);
            title = UI.Label(col, d.title, UITheme.Small, UITheme.White, true);
            title.BestFit(18);
            bar = UI.Bar(col, UITheme.Sun, 14f);
            RectTransform line = UI.HStack(col, "Line", 8f, 0f, TextAnchor.MiddleLeft);
            count = UI.Line(line, "", UITheme.Tiny, UITheme.White, true);
            detail = UI.Line(line, "", UITheme.Tiny, HudKit.WhiteSoft);
            UIButton quit = UI.IconButton(card, "close", OnGiveUp, ButtonStyle.Dark, 72f);
            quit.ClickSound = Sfx.Back;
            if (hud.LeftHanded) quit.transform.SetSiblingIndex(0);
            UITween.Pop(card, 0.92f, 0.25f);
        }

        void Update(ChallengeBoard b)
        {
            if (b.Active)
            {
                bar.Value = b.Progress01;
                int cur = (int)Math.Min(b.Target, Math.Floor(b.Current));
                int key = cur * 1000 + Mathf.CeilToInt(b.TimeLeft / (GameClock.DayLength / 24f));
                if (key == lastKey) return;
                lastKey = key;
                count.text = b.Def.kind == "rating" ? (cur / 10f).ToString("0.0") + " / " + (b.Target / 10f).ToString("0.0")
                    : b.Def.kind == "happiness" ? cur + "% / " + b.Target + "%"
                    : b.Def.kind == "earned" ? Economy.Format(cur) + " / " + Economy.Format(b.Target)
                    : cur.ToString("N0") + " / " + b.Target.ToString("N0");
                detail.text = HudKit.GameSpan(b.TimeLeft) + " left";
                detail.color = b.TimeLeft < GameClock.DayLength / 8f ? UITheme.Coral : HudKit.WhiteSoft;
            }
            else
            {
                int key = Mathf.CeilToInt(b.OfferLeft / (GameClock.DayLength / 24f));
                if (key == lastKey) return;
                lastKey = key;
                detail.text = "Offer open for " + HudKit.GameSpan(b.OfferLeft) + "  ·  you have " + HudKit.GameSpan(b.Def.days * GameClock.DayLength);
            }
        }

        void OnAccept()
        {
            if (sim == null || !sim.Challenges.Accept()) return;
            Audio.Play(Sfx.Objective);
            Haptics.Medium();
        }

        void OnDecline()
        {
            if (sim == null) return;
            sim.Challenges.Decline();
            HudUI.Toast("No problem. The board will ask again another time.", "thumb_up");
        }

        void OnGiveUp()
        {
            ResortSim s = sim;
            if (s == null || !s.Challenges.Active) return;
            hud.Confirm.Open("Give up this challenge?", "There's no penalty: the board will simply offer something else later.", "Give up", "Keep going",
                ButtonStyle.Danger, () => { if (s == sim) s.Challenges.Abandon(); });
        }
    }

    /// <summary>
    /// The Resort Awards, read out one category at a time: nominees, the winner, the quip and any prize. A booby
    /// prize (never a penalty) keeps it honest; "Resort of the Season" closes the night.
    /// </summary>
    public sealed class AwardsCard : HudModal
    {
        AwardCeremony ceremony;

        public void Open(AwardCeremony c)
        {
            ceremony = c;
            if (c == null) return;
            Show();
            Audio.Play(Sfx.Fanfare);
            Haptics.Medium();
        }

        protected override void OnHide() { ceremony = null; }

        protected override void Compose()
        {
            AwardCeremony c = ceremony;
            if (c == null) return;
            RectTransform card = HudKit.ModalCard(Safe, "Awards", CardWidth(960f), UITheme.Pad, UITheme.PadSmall);

            RectTransform art = HudKit.CentreRow(card);
            art.Size(-1f, Landscape ? 110f : 150f);
            Image trophy = HudKit.IconDisc(art, "emoji_events", Landscape ? 104f : 140f, UITheme.Trophy);
            UITween.Pop(trophy.transform, 0.4f, 0.5f);
            UI.Line(card, "THE RESORT AWARDS  ·  SEASON " + c.season, UITheme.Small, UITheme.Trophy, true, TextAnchor.MiddleCenter).Size(-1f, 40f);
            Text name = UI.Label(card, c.resort, UITheme.H2, UITheme.Ink, true, TextAnchor.MiddleCenter);
            name.BestFit(28);
            name.Size(-1f, 72f);
            HudKit.Para(card, "Live from the Galactic Tourism Board's gala dinner. Black tie. Antennae optional.", UITheme.Tiny, UITheme.InkSoft, TextAnchor.MiddleCenter);

            // The categories, revealed in turn. Long ceremonies scroll rather than run off the screen.
            float rowHeight = 150f;
            float room = Area.y - (Landscape ? 560f : 760f);
            RectTransform rows;
            if (c.results.Count * rowHeight > room)
            {
                ScrollRect sr = UI.Scroll(card, "Rows", true, out rows, 10f, 0f);
                sr.Size(-1f, Mathf.Max(rowHeight * 1.6f, room));
            }
            else rows = UI.VStack(card, "Rows", 10f, 0f);

            float delay = 0.5f;
            foreach (AwardResult r in c.results)
            {
                Row(rows, r, c.resort, delay);
                delay += r.def.stat == "overall" ? 0f : 0.75f;
            }

            RectTransform summary = HudKit.HCard(card, "Summary", UITheme.WithAlpha(UITheme.Sun, 0.3f), 14f, 10f);
            UI.Line(summary, c.wins == 0 ? "No trophies this time. The canapés were lovely, though." : c.wins == 1 ? "1 trophy for the cabinet" : c.wins + " trophies for the cabinet", UITheme.Small, UITheme.Ink, true);
            UI.Spacer(summary, 0f, 0f, true);
            if (c.cash > 0) HudKit.Money(summary, c.cash, UITheme.Body, UITheme.Ink);
            if (c.xp > 0) UI.Line(summary, "+" + c.xp + " XP", UITheme.Small, UITheme.TealDark, true);
            CanvasGroup sg = summary.Group();
            sg.alpha = 0f;
            UITween.Run(0.4f, t => { if (sg != null) sg.alpha = t; }, () =>
            {
                if (sg == null) return;
                if (c.wins > 0) { Audio.Play(Sfx.CoinBig); GoalsKit.Confetti(24 + 12 * c.wins); }
            }, Ease.OutCubic, delay + 0.4f);

            UI.Button(card, c.wins > 0 ? "Take a bow" : "Next season, then", null, c.wins > 0 ? ButtonStyle.Primary : ButtonStyle.Secondary, Hide);
        }

        static void Row(Transform parent, AwardResult r, string resort, float delay)
        {
            bool booby = r.def.booby;
            Color tone = booby ? UITheme.Coral : r.won ? UITheme.Trophy : UITheme.Disabled;
            RectTransform row = HudKit.HCard(parent, "Award", r.won && !booby ? UITheme.WithAlpha(UITheme.Trophy, 0.12f) : UITheme.Paper, 14f, 14f);
            Image disc = HudKit.IconDisc(row, Icons.Exists(r.def.icon) ? r.def.icon : "emoji_events", 76f, tone);
            RectTransform col = UI.VStack(row, "Text", 2f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            UI.Label(col, r.def.title, UITheme.Small, UITheme.Ink, true);
            string verdict = booby ? "Awarded to " + resort + " (no prize, no penalty, plenty of shame)"
                : r.won ? "Winner: " + resort + "  ·  beat " + r.rivals[0] + " and " + r.rivals[1]
                : "Winner: " + r.rivals[0] + "  ·  also nominated: " + resort;
            UI.Label(col, verdict, UITheme.Tiny, r.won && !booby ? UITheme.Ink : UITheme.InkSoft, true);
            if (!string.IsNullOrEmpty(r.line)) HudKit.Para(col, r.line, UITheme.Tiny, UITheme.InkSoft);
            if (r.def.stat != "overall")
                UI.Label(col, "You: " + r.ValueText + (booby ? "" : "  ·  needed " + r.TargetText), UITheme.Tiny, UITheme.InkSoft);
            if (r.cash > 0) HudKit.Money(row, r.cash, UITheme.Small, UITheme.Ink);

            CanvasGroup g = row.Group();
            g.alpha = 0f;
            bool announced = false;
            UITween.Run(0.35f, t =>
            {
                if (g == null) return;
                if (!announced)
                {
                    announced = true;
                    Audio.Play(booby ? Sfx.Deny : r.won ? Sfx.Star : Sfx.Pop);
                    if (r.won && !booby) { Haptics.Light(); UITween.Pop(disc.transform, 0.5f, 0.4f); }
                }
                g.alpha = t;
            }, null, Ease.OutCubic, delay);
        }
    }

    /// <summary>A planet star: which one, what it took, what it paid, and how many this planet has now.</summary>
    public sealed class StarCard : HudModal
    {
        ResortSim sim;
        ObjectiveDef goal;
        int index;

        public void Open(ResortSim s, int i, ObjectiveDef g)
        {
            sim = s; index = i; goal = g;
            if (s == null || g == null) return;
            Show();
            Audio.Play(Sfx.Fanfare);
            Haptics.Success();
            GoalsKit.Confetti(40);
        }

        protected override void OnHide() { sim = null; goal = null; }

        protected override void Compose()
        {
            if (sim == null || goal == null) return;
            RectTransform card = HudKit.ModalCard(Safe, "Star", CardWidth(880f), UITheme.Pad, UITheme.PadSmall);
            RectTransform art = HudKit.CentreRow(card, 10f);
            art.Size(-1f, 150f);
            int total = sim.Stars.Goals.Length;
            for (int i = 0; i < total; i++)
            {
                bool have = sim.Stars.Has(i);
                Text star = HudKit.Ico(art, have ? "star" : "star_border", i == index ? 150 : 104, have ? UITheme.Trophy : UITheme.Disabled);
                if (i == index) UITween.Pop(star.transform, 0.3f, 0.55f);
            }
            UI.Line(card, "PLANET STAR", UITheme.Small, UITheme.Trophy, true, TextAnchor.MiddleCenter).Size(-1f, 40f);
            Text title = UI.Label(card, goal.title, UITheme.H2, UITheme.Ink, true, TextAnchor.MiddleCenter);
            title.BestFit(28);
            title.Size(-1f, 80f);
            HudKit.Para(card, goal.desc, UITheme.Small, UITheme.InkSoft, TextAnchor.MiddleCenter);

            RectTransform chips = HudKit.CentreRow(card, 12f);
            chips.Size(-1f, 64f);
            if (goal.reward > 0)
            {
                RectTransform m = HudKit.HCard(chips, "Cash", UITheme.WithAlpha(UITheme.Sun, 0.35f), 0f, 8f, 28f);
                HudKit.SetPadding(m, 18, 22, 10, 10);
                HudKit.Money(m, goal.reward, UITheme.Small, UITheme.Ink);
            }
            if (goal.xp > 0)
            {
                RectTransform x = HudKit.HCard(chips, "Xp", UITheme.WithAlpha(UITheme.Teal, 0.2f), 0f, 8f, 28f);
                HudKit.SetPadding(x, 18, 22, 10, 10);
                UI.Line(x, "+" + goal.xp + " XP", UITheme.Small, UITheme.TealDark, true);
            }

            int have3 = sim.Stars.Count;
            HudKit.Para(card, have3 >= total ? "Every star on " + sim.Planet.name + ". Somebody alert the astronomers." : have3 + " of " + total + " stars on " + sim.Planet.name + ".", UITheme.Tiny, UITheme.InkSoft, TextAnchor.MiddleCenter);

            RectTransform buttons = UI.HStack(card, "Buttons", 12f, 0f, TextAnchor.MiddleCenter);
            buttons.Size(-1f, UITheme.Touch);
            UIButton ok = UI.Button(buttons, "Lovely", null, ButtonStyle.Ghost, Hide);
            ok.Size(240f, -1f);
            UIButton see = UI.Button(buttons, "See all goals", "star", ButtonStyle.Primary, () => { Hide(); if (Hud.I != null) Hud.I.OpenManage("overview"); });
            see.Size(-1f, -1f, 1f);
            if (Hud.I != null && Hud.I.LeftHanded) ok.transform.SetAsLastSibling();
        }
    }
}
