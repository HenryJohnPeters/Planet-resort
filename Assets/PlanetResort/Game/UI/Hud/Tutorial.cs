using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// The first-play coach. It never plays the game for you and never blocks a touch: each step waits for
    /// the real action (spin, zoom, build, draw, tap a guest...) and a pulsing ring shows which real
    /// control to use. Steps the player has already done are skipped, so it also copes with being resumed.
    /// </summary>
    public sealed class TutorialUI : HudPart
    {
        enum Step { None, Spin, Zoom, Port, Stay, Food, Path, Deco, Guest, Manage, Done }
        const int StepCount = 10;
        const int DecoGoal = 3;

        Step step = Step.None;
        GameObject bubble, finishButton;
        Text label, counter;
        RectTransform ring, ringLayer;
        CanvasGroup ringGroup;
        string targetKey;
        int textKey = int.MinValue;
        float zoomStart, settle, ringPhase, alpha = 1f;
        bool moved;
        readonly Vector3[] corners = new Vector3[4];

        /// <summary>True while the coach is running (alerts and tool tips stay out of its way).</summary>
        public bool Active => step != Step.None;

        /// <summary>Category the build menu should open at for the current lesson, if any.</summary>
        public string PreferredCategory
        {
            get
            {
                switch (step)
                {
                    case Step.Port: return "port";
                    case Step.Stay: return "stay";
                    case Step.Food: return "food";
                    case Step.Deco: return "deco";
                    default: return null;
                }
            }
        }

        public void BuildView(RectTransform row, float width, RectTransform overlayLayer)
        {
            RectTransform b = HudKit.HCard(row, "Coach", UITheme.Paper, 14f, 14f, 30f, true);
            if (width > 0f) b.Size(width, -1f);
            else { LayoutElement le = b.Size(-1f, -1f, 1f); le.minWidth = 0f; le.preferredWidth = 0f; }
            HudKit.IconDisc(b, "school", 72f, UITheme.Teal);
            RectTransform col = UI.VStack(b, "Text", 2f, 0f, TextAnchor.MiddleLeft);
            LayoutElement cl = col.Size(-1f, -1f, 1f);
            cl.minWidth = 0f; cl.preferredWidth = 0f;
            counter = UI.Line(col, "", UITheme.Tiny, UITheme.TealDark, true);
            label = HudKit.Para(col, "", UITheme.Small, UITheme.Ink);
            UIButton finish = UI.Button(col, "Off I go", "check", ButtonStyle.Primary, Complete, 96f);
            finishButton = finish.gameObject;
            finishButton.SetActive(false);
            UIButton skip = UI.Button(b, "Skip tutorial", null, ButtonStyle.Ghost, Skip);
            if (skip.LabelText != null) { skip.LabelText.color = UITheme.InkSoft; skip.LabelText.Resize(UITheme.Tiny); }
            skip.Hug(150f);
            bubble = b.gameObject;

            HudKit.Kill(ring);
            ringLayer = overlayLayer;
            Image img = UI.Image(overlayLayer, "Coach ring", UISprites.Outline(40f, 8f), UITheme.Sun);
            ring = img.rectTransform;
            ring.anchorMin = ring.anchorMax = ring.pivot = new Vector2(0.5f, 0.5f);
            ringGroup = ring.Group();
            ringGroup.blocksRaycasts = false; ringGroup.interactable = false;
            ring.gameObject.SetActive(false);

            textKey = int.MinValue;
            bubble.SetActive(Active);
            if (Active) Tick();
        }

        public void SetAlpha(float a) { alpha = a; }

        protected override void OnBind()
        {
            step = Step.None; moved = false; textKey = int.MinValue;
            session.Camera.UserMoved += OnUserMoved;
            if (bubble != null) bubble.SetActive(false);
        }

        protected override void OnUnbind()
        {
            if (session.Camera != null) session.Camera.UserMoved -= OnUserMoved;
            step = Step.None;
            if (bubble != null) bubble.SetActive(false);
            if (ring != null) ring.gameObject.SetActive(false);
        }

        void OnUserMoved() { moved = true; }

        /// <summary>Starts the coach if this player has not finished (or skipped) it and is not in the sandbox.</summary>
        public void EnterPlay()
        {
            if (Active || session == null || session.Sandbox || App.Saves == null || App.Saves.Game.tutorialDone) return;
            Go(Step.Spin);
        }

        void Complete()
        {
            step = Step.None;
            if (App.Saves != null)
            {
                App.Saves.Game.tutorialDone = true;
                App.Saves.SaveNow();
            }
            if (bubble != null) bubble.SetActive(false);
            if (ring != null) ring.gameObject.SetActive(false);
            Audio.Play(Sfx.Fanfare, 0.7f);
        }

        void Skip()
        {
            // It sits beside the lesson text, so a stray thumb must not end the tutorial for good.
            Dialogs.Confirm("Skip the tutorial?",
                "The objective at the top will still guide you, and every tool stays in the Build menu.",
                "Skip it", () =>
                {
                    Complete();
                    HudUI.Toast("Tutorial skipped. The objective at the top will keep you right.", "flag");
                }, false, "Keep learning", "school");
        }

        // ------------------------------------------------------------------ flow

        void Go(Step s)
        {
            // Skip lessons the player has already passed (a resumed game, or someone who got ahead of us).
            while (s != Step.Done && Passed(s)) s++;
            step = s;
            moved = false; settle = 0f; textKey = int.MinValue;
            zoomStart = session.Camera.Zoom01;
            if (bubble != null)
            {
                bubble.SetActive(true);
                UITween.Pop(bubble.transform, 0.92f, 0.3f);
            }
            if (s != Step.Spin) { Audio.Play(Sfx.Pop, 0.6f); Haptics.Light(); }
            Tick();
        }

        bool Passed(Step s)
        {
            World w = sim.World;
            switch (s)
            {
                case Step.Port: return w.Ports.Count > 0;
                case Step.Stay: return w.CountOf("stay") > 0;
                case Step.Food: return w.CountOf("food") > 0;
                case Step.Path: return w.Paths.Edges.Count > 0;
                case Step.Deco: return w.DecoCount >= DecoGoal;
                default: return false; // gestures and taps must be seen happening
            }
        }

        public override void Frame(float dt)
        {
            if (ring == null) return;
            RectTransform target = Active && alpha > 0.5f && !hud.Root.AnyModal ? hud.Target(targetKey) : null;
            if (target != null && Covered(targetKey)) target = null;
            if (target == null)
            {
                if (ring.gameObject.activeSelf) ring.gameObject.SetActive(false);
                return;
            }
            if (!ring.gameObject.activeSelf) { ring.gameObject.SetActive(true); ringPhase = 0f; }
            target.GetWorldCorners(corners);
            Vector3 min = ringLayer.InverseTransformPoint(corners[0]), max = ringLayer.InverseTransformPoint(corners[2]);
            ringPhase += dt * 5f;
            bool still = App.Settings != null && App.Settings.ReduceMotion;
            float pulse = still ? 10f : 10f + (Mathf.Sin(ringPhase) * 0.5f + 0.5f) * 16f;
            ring.anchoredPosition = new Vector2((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f);
            ring.sizeDelta = new Vector2(Mathf.Abs(max.x - min.x) + pulse * 2f, Mathf.Abs(max.y - min.y) + pulse * 2f);
            ringGroup.alpha = alpha * (still ? 1f : 0.65f + 0.35f * (Mathf.Cos(ringPhase) * 0.5f + 0.5f));
        }

        /// <summary>Bottom-bar controls are hidden under an open sheet in portrait: do not point through it.</summary>
        bool Covered(string key)
        {
            if (hud.Landscape || key == null) return false;
            bool bottom = key == "build" || key == "paths" || key == "manage" || key == "place.confirm" || key == "tool.done";
            return bottom && (hud.BuildMenu.IsOpen || hud.Inspector.IsOpen || hud.Guest.IsOpen);
        }

        public override void Tick()
        {
            if (!Active || session == null || label == null) return;
            BuildController b = session.Build;
            World w = sim.World;
            switch (step)
            {
                case Step.Spin:
                    if (Changed(0, null)) Set("Welcome to " + sim.Planet.name + "! It is a bit empty, but it is all yours. Drag a finger across the planet to spin it.");
                    if (moved) { settle += 0.2f; if (settle >= 1f) Go(Step.Zoom); }
                    break;

                case Step.Zoom:
                    Say(0, "Lovely. Now pinch to zoom in and out. Close up is where the fun is.", null);
                    if (Mathf.Abs(session.Camera.Zoom01 - zoomStart) > 0.07f) { settle += 0.2f; if (settle >= 0.8f) Go(Step.Port); }
                    break;

                case Step.Port:
                    if (w.Ports.Count > 0) { Go(Step.Stay); break; }
                    BuildLesson(b, "port", "Ships need somewhere to land. Tap Build.", "Pick a landing pad.",
                        "Drag it somewhere flat near the shore, then tap Build.");
                    break;

                case Step.Stay:
                    if (w.CountOf("stay") > 0) { Go(Step.Food); break; }
                    BuildLesson(b, "stay", "Guests are fussy about sleeping indoors. Tap Build and give them a bed.", "Choose somewhere for guests to sleep.",
                        "Pop it near the landing pad and tap Build.");
                    break;

                case Step.Food:
                    if (w.CountOf("food") > 0) { Go(Step.Path); break; }
                    BuildLesson(b, "food", "They will want feeding. Tap Build and add somewhere to eat.", "Pick something tasty.",
                        "Anywhere nearby will do. Tap Build when you are happy.");
                    break;

                case Step.Path:
                    if (w.Paths.Edges.Count > 0) { Go(Step.Deco); break; }
                    if (b.Mode == BuildMode.Path) Say(1, "Draw with one finger from the landing pad to your buildings. Paths join up on their own.", null);
                    else if (b.Mode != BuildMode.None) Say(2, "Tap Done, then we will lay a path.", "tool.done");
                    else if (hud.BuildMenu.IsOpen) Say(3, "Close the menu, then tap Paths.", null);
                    else Say(4, "Now link it all up so nobody has to wade through the shrubbery. Tap Paths.", "paths");
                    break;

                case Step.Deco:
                {
                    int n = Mathf.Min(w.DecoCount, DecoGoal);
                    if (w.DecoCount >= DecoGoal) { Go(Step.Guest); break; }
                    if (b.Mode == BuildMode.Place && b.Def != null && b.Def.IsDeco) { if (Changed(100 + n, null)) Set("Tap the ground to plant one. Keep going: " + n + " of " + DecoGoal + "."); }
                    else if (b.Mode != BuildMode.None) Say(2, "Tap Done, then we will add some charm.", "tool.done");
                    else if (hud.BuildMenu.IsOpen)
                    {
                        string cat = hud.BuildMenu.Category;
                        bool right = cat == "deco" || cat == "nature";
                        Say(200 + n, "Pick anything pretty: a lamp, a palm, a flower bed.", right ? CardTarget(cat) : "tab.deco");
                    }
                    else if (Changed(300 + n, "build")) Set("A resort needs charm. Tap Build and plant " + DecoGoal + " decorations (" + n + " of " + DecoGoal + ").");
                    break;
                }

                case Step.Guest:
                    if (b.SelectedTourist >= 0) { Go(Step.Manage); break; }
                    if (b.Mode != BuildMode.None) Say(2, "That will do nicely. Tap Done.", "tool.done");
                    else if (sim.Tourists.Count == 0) Say(1, "Open for business! The first ship is on its way. Keep an eye on the landing pad.", null);
                    else Say(3, "Guests! Zoom in close and tap one to see what they make of the place.", null);
                    break;

                case Step.Manage:
                    if (hud.Manage.IsOpen) { Go(Step.Done); break; }
                    if (hud.Guest.IsOpen && !hud.Landscape) Say(1, "Everyone has opinions. Tap Follow to tag along, or close this card and tap Manage.", null);
                    else Say(2, "Tap Manage to see the books, your staff and what guests are saying.", "manage");
                    break;

                case Step.Done:
                    Say(0, "That is the lot. Keep guests fed, rested and entertained, follow the objective at the top, and make the place yours.", null, true);
                    break;
            }
        }

        /// <summary>Shared shape of the three "build one of these" lessons.</summary>
        void BuildLesson(BuildController b, string cat, string open, string choose, string place)
        {
            if (b.Mode == BuildMode.Place && b.Def != null && b.Def.cat == cat) Say(1, place, "place.confirm");
            else if (b.Mode != BuildMode.None) Say(2, "Tap Done first, then Build.", "tool.done");
            else if (hud.BuildMenu.IsOpen) Say(hud.BuildMenu.Category == cat ? 3 : 4, choose, hud.BuildMenu.Category == cat ? CardTarget(cat) : "tab." + cat);
            else Say(5, open, "build");
        }

        /// <summary>The first thing in a category the player can actually build right now.</summary>
        string CardTarget(string cat)
        {
            foreach (BuildingDef d in sim.Data.Buildings)
                if (d.cat == cat && sim.Offers(d) && sim.IsUnlocked(d)) return "card." + d.id;
            return null;
        }

        void Say(int key, string text, string target, bool finish = false)
        {
            if (Changed(key, target, finish)) Set(text);
        }

        /// <summary>Points the ring at 'target' and reports whether the bubble text needs rewriting for this state.</summary>
        bool Changed(int key, string target, bool finish = false)
        {
            targetKey = target;
            int k = (int)step * 1000 + key;
            if (k == textKey) return false;
            textKey = k;
            if (finishButton.activeSelf != finish) finishButton.SetActive(finish);
            return true;
        }

        void Set(string text)
        {
            label.text = text;
            counter.text = "GETTING STARTED  ·  " + Mathf.Min((int)step, StepCount) + " OF " + StepCount;
        }
    }
}
