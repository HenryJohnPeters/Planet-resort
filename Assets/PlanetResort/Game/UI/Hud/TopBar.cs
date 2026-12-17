using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>The status pills along the top: money, mood, rating + level, guests, clock + speed, and the menu button.</summary>
    public sealed class TopBar : HudPart
    {
        HudNumber money, guests, mood;
        Text moneyText, infinity, trend, face, happy, rating, level, clock, day, speedIcon, speedLabel, guestText, sky;
        Image xpRing, speedBody;
        GameObject coin;
        RectTransform guestPill;
        GrowOnlyWidth moneyWidth, moodWidth, guestWidth;
        int lastTrend = -9, lastFace = -9, lastHappy = -9, lastRating = -9, lastLevel = -9, lastClock = -9, lastDay = -9, lastSpeed = -9;
        int lastPop = -1, lastTemp = int.MinValue;
        string lastSky;
        float lastXp = -1f, xpShown, coinCooldown, spendFlash;
        double lastMoney = double.NaN;
        bool inDebt;
        static bool turboHinted;
        HudLongPress clockHold;
        int resumeSpeed = 1;
        const string HoldTipKey = "pr.tip.holdclock";

        public void BuildStatus(RectTransform row)
        {
            // Money
            RectTransform m = HudKit.Pill(row, "Money", () => HudUI.OpenManage("finance"));
            coin = HudKit.Coin(m, 42f).gameObject;
            infinity = HudKit.Ico(m, "all_inclusive", 44, UITheme.Sun);
            infinity.gameObject.SetActive(false);
            moneyText = UI.Line(m, "0", UITheme.Body, UITheme.White, true);
            trend = HudKit.Ico(m, "trending_flat", 34, HudKit.WhiteSoft);
            money = new HudNumber(moneyText, true);
            moneyWidth = new GrowOnlyWidth(moneyText);
            hud.SetTarget("money", m);

            // Mood
            RectTransform h = HudKit.Pill(row, "Mood", () => HudUI.OpenManage("overview"), 8f, 18);
            face = HudKit.Ico(h, "sentiment_satisfied", 46, UITheme.Success);
            happy = UI.Line(h, "", UITheme.Small, UITheme.White, true);
            mood = new HudNumber(happy, false, "%");
            moodWidth = new GrowOnlyWidth(happy);

            // Rating + level
            RectTransform r = HudKit.Pill(row, "Rating", () => HudUI.OpenManage("overview"), 6f, 18);
            HudKit.Ico(r, "star", 40, UITheme.Sun);
            rating = UI.Line(r, "", UITheme.Small, UITheme.White, true);
            UI.Spacer(r, 4f);
            RectTransform badge = UI.Rect("Level", r);
            badge.Size(60f, 60f);
            Image track = UI.Image(badge, "Track", UISprites.Ring, HudKit.WhiteFaint);
            track.rectTransform.Stretch();
            xpRing = UI.Image(badge, "Progress", UISprites.Ring, UITheme.Teal);
            xpRing.rectTransform.Stretch();
            xpRing.type = Image.Type.Filled; xpRing.fillMethod = Image.FillMethod.Radial360;
            xpRing.fillOrigin = (int)Image.Origin360.Top; xpRing.fillClockwise = true; xpRing.fillAmount = 0f;
            level = UI.Line(badge, "1", UITheme.Tiny, UITheme.White, true, TextAnchor.MiddleCenter);
            level.rectTransform.Stretch();

            // Guests
            RectTransform g = HudKit.Pill(row, "Guests", () => HudUI.OpenManage("overview"), 8f, 18);
            HudKit.Ico(g, "groups", 42, UITheme.Sky);
            guestText = UI.Line(g, "0", UITheme.Small, UITheme.White, true);
            guests = new HudNumber(guestText);
            guestWidth = new GrowOnlyWidth(guestText);
            guestPill = g;

            ResetCache();
        }

        public void BuildClock(RectTransform row)
        {
            RectTransform c = HudKit.Pill(row, "Clock", CycleSpeed, 12f, 18);
            // Tap steps through the speeds; hold pauses (or carries on) in one go.
            clockHold = c.gameObject.AddComponent<HudLongPress>();
            clockHold.OnLongPress = TogglePause;
            // The weather over the resort: sun, rain, snow, dust or thunder, with the temperature under the time.
            sky = HudKit.Ico(c, "wb_sunny", 38, UITheme.White);
            RectTransform col = UI.VStack(c, "Time", -4f, 0f, TextAnchor.MiddleCenter, false);
            clock = UI.Line(col, "12:00", UITheme.Small, UITheme.White, true, TextAnchor.MiddleCenter);
            day = UI.Line(col, "Day 1", UITheme.Tiny, HudKit.WhiteSoft, false, TextAnchor.MiddleCenter);
            RectTransform speed = UI.HStack(c, "Speed", 2f, 0f, TextAnchor.MiddleCenter);
            HudKit.SetPadding(speed, 12, 16, 0, 0);
            speed.Size(-1f, 60f);
            speedBody = HudKit.Backdrop(speed, HudKit.WhiteFaint, 30f);
            speedBody.raycastTarget = false;
            speedIcon = HudKit.Ico(speed, "play_arrow", 36, UITheme.White);
            speedLabel = UI.Line(speed, "1×", UITheme.Small, UITheme.White, true);
            hud.SetTarget("clock", c);
            lastClock = lastDay = lastSpeed = -9; lastTemp = int.MinValue; lastSky = null;
            RefreshClock();
        }

        public void BuildMenu(RectTransform row)
        {
            UIButton b = UI.IconButton(row, "menu", ShellUI.OpenPause, ButtonStyle.Dark);
            hud.SetTarget("menu", (RectTransform)b.transform);
        }

        void ResetCache()
        {
            lastTrend = lastFace = lastHappy = lastRating = lastLevel = -9;
            lastXp = -1f; lastPop = -1; lastMoney = double.NaN; spendFlash = 0f;
            if (Bound) Refresh(true);
            moneyWidth?.Reset(); moodWidth?.Reset(); guestWidth?.Reset();
        }

        protected override void OnBind() { ResetCache(); lastClock = lastDay = lastSpeed = -9; lastTemp = int.MinValue; lastSky = null; }

        void CycleSpeed()
        {
            if (sim == null) return;
            if (clockHold != null && clockHold.Consume()) return; // that press was a hold, already handled
            SaveGame save = App.Saves != null ? App.Saves.Game : null;
            int before = sim.Clock.Speed;
            int s = FirstClass.NextSpeed(before, save);
            SetSpeed(s);
            // Once per run, a free player topping out at 3x hears that First Class goes to 5x.
            if (before == FirstClass.FreeMaxSpeed && s == 0 && !FirstClass.Has(save) && !turboHinted && App.Store != null && App.Store.StoreAvailable)
            {
                turboHinted = true;
                HudUI.Toast(FirstClass.MaxSpeed + "× speed comes with First Class.", "fast_forward", "See", () => ShellUI.OpenFirstClass("Watch your resort boom at " + FirstClass.MaxSpeed + "× speed with First Class.", "fast_forward"));
            }
            else if (s == 0 && PlayerPrefs.GetInt(HoldTipKey, 0) == 0)
            {
                PlayerPrefs.SetInt(HoldTipKey, 1);
                HudUI.Toast("Tip: hold the clock to pause, and hold it again to carry on", "touch_app");
            }
        }

        void TogglePause()
        {
            if (sim == null) return;
            int top = FirstClass.TopSpeed(App.Saves != null ? App.Saves.Game : null);
            if (sim.Clock.Speed == 0) SetSpeed(Mathf.Clamp(resumeSpeed, 1, top));
            else SetSpeed(0);
        }

        void SetSpeed(int s)
        {
            if (sim.Clock.Speed > 0) resumeSpeed = sim.Clock.Speed;
            sim.Clock.Speed = s;
            if (s == 0) Haptics.Light();
            RefreshClock();
        }

        public override void Tick() { Refresh(false); }

        public override void Frame(float dt)
        {
            if (money != null) { money.Frame(dt); moneyWidth.Track(); }
            if (guests != null) { guests.Frame(dt); guestWidth.Track(); }
            if (mood != null) { mood.Frame(dt); moodWidth.Track(); }
            if (coinCooldown > 0f) coinCooldown -= dt;

            // Spending flashes the figure coral for a moment; debt keeps it coral.
            if (moneyText != null && spendFlash > 0f)
            {
                spendFlash = Mathf.Max(0f, spendFlash - dt * 2.5f);
                moneyText.color = inDebt ? UITheme.Coral : Color.Lerp(UITheme.White, UITheme.Coral, spendFlash);
            }

            // The level ring fills smoothly instead of ticking five times a second.
            if (xpRing != null && lastXp >= 0f && xpShown != lastXp)
            {
                xpShown = Mathf.Lerp(xpShown, lastXp, 1f - Mathf.Exp(-dt * 6f));
                if (Mathf.Abs(xpShown - lastXp) < 0.002f) xpShown = lastXp;
                xpRing.fillAmount = xpShown;
            }
        }

        /// <summary>Money went up or down by 'delta' since the last refresh: a coin pop for income, a flash for spending.</summary>
        void ReactToMoney(double delta, double now)
        {
            if (delta > 0.5 && coinCooldown <= 0f && delta >= System.Math.Max(10.0, System.Math.Abs(now) * 0.003))
            {
                coinCooldown = 1f;
                UITween.Pop(coin.transform, 1.35f, 0.3f);
            }
            else if (delta <= -1.0 && !(App.Settings != null && App.Settings.ReduceMotion)) spendFlash = 1f;
        }

        void Refresh(bool instant)
        {
            if (sim == null || moneyText == null) return;
            bool sandbox = sim.Sandbox;
            if (coin.activeSelf == sandbox)
            {
                coin.SetActive(!sandbox); moneyText.gameObject.SetActive(!sandbox); trend.gameObject.SetActive(!sandbox);
                infinity.gameObject.SetActive(sandbox);
            }
            if (!sandbox)
            {
                double now = sim.Economy.Money;
                if (!instant && !double.IsNaN(lastMoney) && now != lastMoney) ReactToMoney(now - lastMoney, now);
                lastMoney = now;
                money.Set(now, instant);
                bool debt = now < 0;
                if (debt != inDebt || instant) { inDebt = debt; if (spendFlash <= 0f) moneyText.color = debt ? UITheme.Coral : UITheme.White; }
                float rate = sim.Economy.NetRate;
                int t = rate > 0.05f ? 1 : rate < -0.05f ? -1 : 0;
                if (t != lastTrend)
                {
                    lastTrend = t;
                    trend.SetIcon(t > 0 ? "trending_up" : t < 0 ? "trending_down" : "trending_flat");
                    trend.color = t > 0 ? UITheme.Success : t < 0 ? UITheme.Coral : HudKit.WhiteSoft;
                }
            }

            int pop = sim.Tourists.Population;
            // A ship unloading is worth a nod.
            if (!instant && lastPop >= 0 && pop >= lastPop + 5 && guestPill != null) UITween.Pop(guestPill, 1.08f, 0.3f);
            lastPop = pop;
            guests.Set(pop, instant);

            int band = pop > 0 ? HudKit.MoodBand(sim.Tourists.AvgHappy) : 3;
            if (band != lastFace)
            {
                if (lastFace != -9 && !instant) UITween.Pop(face.transform, 1.35f, 0.32f);
                lastFace = band;
                face.SetIcon(HudKit.MoodIcon(pop > 0 ? sim.Tourists.AvgHappy : 60f));
                face.color = pop > 0 ? HudKit.MoodColor(sim.Tourists.AvgHappy) : HudKit.WhiteSoft;
            }
            int hp = pop > 0 ? Mathf.RoundToInt(sim.Tourists.AvgHappy) : -1;
            if (hp != lastHappy)
            {
                if (hp < 0) { happy.text = "—"; mood.Invalidate(); }
                else mood.Set(hp, instant || lastHappy < 0);
                lastHappy = hp;
            }

            int r10 = sim.Progress.RatingCount > 0 ? Mathf.RoundToInt(sim.Progress.Rating * 10f) : -1;
            if (r10 != lastRating)
            {
                if (lastRating != -9 && !instant) UITween.Pop(rating.transform, 1.3f, 0.3f);
                lastRating = r10;
                rating.text = r10 < 0 ? "New" : (r10 / 10f).ToString("0.0");
            }

            if (sim.Progress.Level != lastLevel)
            {
                bool rose = lastLevel > 0 && sim.Progress.Level > lastLevel;
                lastLevel = sim.Progress.Level;
                level.text = HudKit.Int(lastLevel);
                if (rose) UITween.Pop(level.transform.parent, 1.5f, 0.5f);
            }
            float xp = sim.Progress.LevelProgress;
            if (Mathf.Abs(xp - lastXp) > 0.004f)
            {
                // Snap on a new level (or first sight) so the ring never winds backwards; otherwise Frame eases it.
                if (instant || lastXp < 0f || xp < lastXp || (App.Settings != null && App.Settings.ReduceMotion)) { xpShown = xp; xpRing.fillAmount = xp; }
                lastXp = xp;
            }

            RefreshClock();
        }

        void RefreshClock()
        {
            if (sim == null || clock == null) return;
            float hour = sim.Clock.LocalHour(sim.ResortCentre);
            int key = Mathf.FloorToInt(hour * 6f);
            if (key != lastClock) { lastClock = key; clock.text = GameClock.FormatHour(hour); }
            int d = sim.Clock.Day + 1;
            int temp = Mathf.RoundToInt(sim.Temperature);
            if (d != lastDay || temp != lastTemp) { lastDay = d; lastTemp = temp; day.text = "Day " + HudKit.Int(d) + "  ·  " + temp + "°"; }
            RefreshSky(temp);
            int s = sim.Clock.Speed;
            if (s != lastSpeed)
            {
                lastSpeed = s;
                speedIcon.SetIcon(s == 0 ? "pause" : s == 1 ? "play_arrow" : s > FirstClass.FreeMaxSpeed ? "keyboard_double_arrow_right" : "fast_forward");
                speedLabel.text = s == 0 ? "Paused" : s + "×";
                speedBody.color = s == 0 ? UITheme.Sun : s > FirstClass.FreeMaxSpeed ? UITheme.WithAlpha(FirstClassUi.Gold, 0.95f) : s >= 2 ? UITheme.WithAlpha(UITheme.Teal, 0.9f) : HudKit.WhiteFaint;
                speedIcon.color = speedLabel.color = s == 0 ? UITheme.Ink : UITheme.White;
            }
        }

        /// <summary>Weather glyph for the resort: what is falling, else sun or moon; tinted hot, cold or stormy.</summary>
        void RefreshSky(int temp)
        {
            if (sky == null) return;
            Weather w = sim.Weather;
            bool front = w.RainAt(sim.ResortCentre) > 0.25f;
            string icon;
            if (front) icon = w.Kind == Precip.Snow ? "ac_unit" : w.Kind == Precip.Dust ? "air" : w.Thunder ? "thunderstorm" : "umbrella";
            else if (sim.Clock.IsNight(sim.ResortCentre)) icon = "bedtime";
            else icon = w.Cloudiness > 0.6f ? "wb_cloudy" : "wb_sunny";
            string key = icon + (temp >= 32 ? "+" : temp <= 0 ? "-" : "");
            if (key == lastSky) return;
            lastSky = key;
            sky.SetIcon(icon);
            sky.color = front && w.Thunder ? UITheme.Sun : temp >= 32 ? HotTint : temp <= 0 ? ColdTint : UITheme.White;
        }

        static readonly Color HotTint = new Color(1f, 0.72f, 0.42f), ColdTint = new Color(0.68f, 0.88f, 1f);
    }

    /// <summary>
    /// The current objective, always in view: title, progress bar and count. Tap for the full description.
    /// Completing one plays a little celebration before the next slides in.
    /// </summary>
    public sealed class ObjectiveChip : HudPart
    {
        RectTransform root;
        Image body;
        Text icon, title, count, desc, chevron;
        UIBar bar;
        GameObject descRow;
        ObjectiveDef shown;
        bool expanded, hasShown;
        int lastCurrent = int.MinValue;
        float celebrate;
        readonly Queue<ObjectiveDef> finished = new Queue<ObjectiveDef>();

        public void BuildView(RectTransform row, float width)
        {
            root = UI.VStack(row, "Objective", 0f, 0f, TextAnchor.UpperLeft);
            if (width > 0f) root.Size(width, -1f);
            else { LayoutElement le = root.Size(-1f, -1f, 1f); le.minWidth = 0f; le.preferredWidth = 0f; }
            body = UI.Image(root, "Bg", UISprites.Rounded(UITheme.Radius), HudKit.Glass);
            HudKit.Ignore(body);
            body.rectTransform.Stretch(0f, HudKit.HitPad, 0f, HudKit.HitPad);
            HudKit.Clickable(root, Toggle);

            RectTransform head = UI.HStack(root, "Head", 12f, 0f, TextAnchor.MiddleLeft);
            HudKit.SetPadding(head, 20, 14, 0, 0);
            head.Size(-1f, UITheme.Touch);
            icon = HudKit.Ico(head, "flag", 40, UITheme.Sun);
            RectTransform col = UI.VStack(head, "Text", 4f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            title = UI.Label(col, "", UITheme.Small, UITheme.White, true);
            title.BestFit(20);
            title.Size(-1f, 38f);
            bar = UI.Bar(col, UITheme.Sun, 12f);
            Image track = bar.GetComponent<Image>();
            if (track != null) track.color = HudKit.WhiteFaint;
            count = UI.Line(head, "", UITheme.Tiny, HudKit.WhiteSoft, true, TextAnchor.MiddleRight);
            chevron = HudKit.Ico(head, "expand_more", 36, HudKit.WhiteSoft);

            RectTransform d = UI.HStack(root, "Desc", 0f, 0f, TextAnchor.UpperLeft);
            HudKit.SetPadding(d, 22, 22, 0, 26);
            desc = HudKit.Para(d, "", UITheme.Tiny, new Color(1f, 1f, 1f, 0.9f));
            LayoutElement dl = desc.Size(-1f, -1f, 1f);
            dl.minWidth = 0f;
            descRow = d.gameObject;
            descRow.SetActive(expanded);

            hud.SetTarget("objective", root);
            shown = null; hasShown = false; lastCurrent = int.MinValue;
            if (Bound) Show(Current(), false);
        }

        protected override void OnBind()
        {
            finished.Clear(); celebrate = 0f; expanded = false;
            sim.ObjectiveDone += OnDone;
            shown = null; hasShown = false; lastCurrent = int.MinValue;
            if (descRow != null) descRow.SetActive(false);
            if (root != null) Show(Current(), false);
        }

        protected override void OnUnbind() { sim.ObjectiveDone -= OnDone; }

        void Toggle()
        {
            if (celebrate > 0f || descRow == null) return;
            expanded = !expanded;
            descRow.SetActive(expanded);
            chevron.SetIcon(expanded ? "expand_less" : "expand_more");
        }

        void OnDone(ObjectiveDef o)
        {
            if (!hud.Playing) return; // caught up silently on the next tick
            finished.Enqueue(o);
        }

        public override void Frame(float dt)
        {
            if (root == null) return;
            if (celebrate > 0f)
            {
                celebrate -= dt;
                if (celebrate <= 0f)
                {
                    body.color = HudKit.Glass;
                    icon.color = UITheme.Sun; title.color = UITheme.White; count.color = HudKit.WhiteSoft;
                    if (finished.Count == 0) Show(Current(), true);
                }
            }
            if (celebrate <= 0f && finished.Count > 0) Celebrate(finished.Dequeue());
        }

        void Celebrate(ObjectiveDef o)
        {
            celebrate = 2.6f;
            if (expanded) Toggle2Closed();
            root.gameObject.SetActive(true);
            body.color = UITheme.Teal;
            icon.SetIcon("check_circle"); icon.color = UITheme.White;
            title.text = "Done! " + o.title;
            title.color = UITheme.White;
            count.text = o.reward > 0 ? "+" + Economy.Format(o.reward) : "";
            count.color = UITheme.White;
            bar.Value = 1f;
            UITween.Pop(root, 0.9f, 0.4f);
            UITween.Pop(icon.transform, 0.3f, 0.5f);
            Audio.Play(Sfx.Objective);
            Haptics.Success();
            shown = null; hasShown = false;
        }

        void Toggle2Closed()
        {
            expanded = false;
            descRow.SetActive(false);
            chevron.SetIcon("expand_more");
        }

        public override void Tick()
        {
            if (root == null || celebrate > 0f || finished.Count > 0) return;
            ObjectiveDef o = Current();
            if (!hasShown || o != shown) { Show(o, hasShown); return; }
            UpdateProgress();
        }

        /// <summary>The objective chain first; once it is finished, the planet's next star goal.</summary>
        ObjectiveDef Current()
        {
            ObjectiveDef o = sim.Progress.CurrentObjective;
            if (o != null || sim.Sandbox) return o;
            PlanetStars stars = sim.Stars;
            for (int i = 0; i < stars.Goals.Length; i++) if (!stars.Has(i)) return stars.Goals[i];
            return null;
        }

        bool IsStar(ObjectiveDef o) => o != null && Array.IndexOf(sim.Stars.Goals, o) >= 0;

        void Show(ObjectiveDef o, bool animate)
        {
            if (root == null || sim == null) return;
            shown = o; hasShown = true; lastCurrent = int.MinValue;
            bool visible = !sim.Sandbox;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            if (o == null)
            {
                icon.SetIcon("emoji_events"); icon.color = UITheme.Sun;
                title.text = sim.Stars.Goals.Length > 0 ? "Every objective and star complete" : "Every objective complete";
                desc.text = "There is nothing left to tick off. The planet is yours: make it ridiculous.";
                count.text = "";
                bar.Value = 1f;
            }
            else if (IsStar(o))
            {
                // Past the objective chain, the chip keeps pointing somewhere: the planet's star goals.
                icon.SetIcon("star"); icon.color = UITheme.Trophy;
                title.text = "Planet star: " + o.title;
                desc.text = o.desc + (o.reward > 0 ? "  Reward: " + Economy.Format(o.reward) + "." : "") + " Stars stay on the planet card for good.";
                UpdateProgress();
            }
            else
            {
                icon.SetIcon("flag"); icon.color = UITheme.Sun;
                title.text = o.title;
                desc.text = o.reward > 0 ? o.desc + "  Reward: " + Economy.Format(o.reward) + "." : o.desc;
                UpdateProgress();
            }
            if (animate) UITween.Pop(root, 0.92f, 0.3f);
        }

        void UpdateProgress()
        {
            if (shown == null) return;
            float p = sim.ObjectiveProgress(shown, out int current);
            bar.Value = p;
            current = Mathf.Min(current, shown.amount);
            if (current == lastCurrent) return;
            lastCurrent = current;
            count.text = Describe(shown, current);
        }

        /// <summary>"3/5", "3.8/4.0", "62%/70%" or "4.2K/10K" depending on what is being counted.</summary>
        public static string Describe(ObjectiveDef o, int current)
        {
            switch (o.kind)
            {
                case "rating": return (current / 10f).ToString("0.0") + "/" + (o.amount / 10f).ToString("0.0");
                case "happiness": return current + "%/" + o.amount + "%";
                case "money":
                case "income": return Economy.Format(current) + "/" + Economy.Format(o.amount);
                default: return o.amount <= 1 ? "" : current + "/" + o.amount;
            }
        }
    }
}
