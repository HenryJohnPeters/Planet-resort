using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Labels pinned to places on the planet: "+12" coin pops where money is made, and an arrow at the edge
    /// of the screen pointing to a live event that is out of view. Pooled, capped, and culled against the
    /// horizon so nothing ever shows through the planet.
    /// </summary>
    public sealed class WorldLabels : HudPart
    {
        const int MaxPops = 12;
        const float PopLife = 1.25f, PopGap = 0.3f, SoundGap = 1.5f;

        sealed class Pop
        {
            public RectTransform rt;
            public CanvasGroup group;
            public Text text;
            public Vector3 dir, world;
            public float age;
            public bool live;
            public int shownAmount = int.MinValue;
        }

        RectTransform layer, root;
        CanvasGroup rootGroup;
        readonly Pop[] pops = new Pop[MaxPops];
        float popCooldown, soundCooldown, pendingAmount;
        Vector3 pendingAt;
        bool hasPending;

        RectTransform arrow, arrowIcon;
        Vector3 arrowTarget;
        bool arrowWanted;

        public void BuildView(RectTransform worldLayer)
        {
            layer = worldLayer;
            root = UI.Rect("World labels", layer).Stretch();
            rootGroup = root.Group();
            rootGroup.alpha = 0f;
            rootGroup.blocksRaycasts = false;
            Vector2 mid = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < MaxPops; i++)
            {
                RectTransform rt = UI.HStack(root, "Pop", 6f, 0f, TextAnchor.MiddleCenter);
                rt.anchorMin = rt.anchorMax = rt.pivot = mid;
                rt.Fit(true, true);
                HudKit.Coin(rt, 34f);
                Text t = UI.Line(rt, "", UITheme.Body, UITheme.Sun, true, TextAnchor.MiddleCenter);
                Outline o = t.gameObject.AddComponent<Outline>();
                o.effectColor = UITheme.WithAlpha(UITheme.Night, 0.85f);
                o.effectDistance = new Vector2(2.5f, -2.5f);
                var p = new Pop { rt = rt, group = rt.Group(), text = t };
                p.group.blocksRaycasts = false; p.group.interactable = false;
                rt.gameObject.SetActive(false);
                pops[i] = p;
            }

            UIButton b = UI.IconButton(root, "navigation", GoToEvent, ButtonStyle.Sun);
            arrow = (RectTransform)b.transform;
            arrow.anchorMin = arrow.anchorMax = arrow.pivot = mid;
            arrowIcon = b.IconText != null ? b.IconText.rectTransform : null;
            Image halo = UI.Image(arrow, "Halo", UISprites.Ring, UITheme.WithAlpha(UITheme.Sun, 0.6f));
            HudKit.Ignore(halo);
            halo.rectTransform.Stretch(-12f, -12f, -12f, -12f);
            halo.gameObject.AddComponent<HudPulse>().Amount = 0.1f;
            arrow.gameObject.SetActive(false);
        }

        public void SetAlpha(float a)
        {
            if (rootGroup == null) return;
            rootGroup.alpha = a;
            rootGroup.blocksRaycasts = a > 0.9f;
        }

        protected override void OnBind()
        {
            sim.Economy.Earned += OnEarned;
            Reset();
        }

        protected override void OnUnbind()
        {
            sim.Economy.Earned -= OnEarned;
            Reset();
        }

        void Reset()
        {
            hasPending = false; popCooldown = soundCooldown = 0f; arrowWanted = false;
            for (int i = 0; i < pops.Length; i++)
                if (pops[i] != null) { pops[i].live = false; pops[i].rt.gameObject.SetActive(false); }
            if (arrow != null) arrow.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ coin pops

        void OnEarned(float amount, Vector3 at, bool located)
        {
            if (!located || amount < 1f || !hud.Playing || root == null) return;
            if (!session.Planet.IsVisible(at, 0f)) return; // money made out of sight never takes a visible spot's turn
            if (popCooldown <= 0f) { Spawn(amount, at); return; }
            // Rate-limited: takings at the same spot are rolled into the next pop, the rest are simply not shown.
            if (!hasPending) { hasPending = true; pendingAmount = amount; pendingAt = at; }
            else if (Vector3.Dot(pendingAt, at) > 0.99995f) pendingAmount += amount;
        }

        void Spawn(float amount, Vector3 at)
        {
            popCooldown = PopGap;
            if (!session.Planet.IsVisible(at, 0f)) return;
            Pop pick = null;
            for (int i = 0; i < pops.Length; i++)
            {
                if (!pops[i].live) { pick = pops[i]; break; }
                if (pick == null || pops[i].age > pick.age) pick = pops[i];
            }
            int whole = Mathf.RoundToInt(amount);
            if (whole != pick.shownAmount) { pick.shownAmount = whole; pick.text.text = "+" + Economy.Format(whole); }
            pick.dir = at.normalized;
            pick.world = session.Planet.SurfacePoint(pick.dir, 1.8f);
            pick.age = 0f; pick.live = true;
            pick.rt.gameObject.SetActive(true);
            pick.rt.SetAsLastSibling();
            pick.group.alpha = 0f;
            if (soundCooldown <= 0f)
            {
                // A quiet chink, quieter still from orbit, and never a constant jingle.
                soundCooldown = SoundGap;
                Audio.Play(Sfx.Coin, Mathf.Lerp(0.26f, 0.08f, session.Camera.Zoom01));
            }
        }

        public override void Frame(float dt)
        {
            if (root == null || session == null || session.Planet == null) return;
            popCooldown -= dt; soundCooldown -= dt;
            if (hasPending && popCooldown <= 0f) { hasPending = false; Spawn(pendingAmount, pendingAt); }

            PlanetView planet = session.Planet;
            bool still = App.Settings != null && App.Settings.ReduceMotion;
            for (int i = 0; i < pops.Length; i++)
            {
                Pop p = pops[i];
                if (!p.live) continue;
                p.age += dt;
                float t = p.age / PopLife;
                if (t >= 1f) { p.live = false; p.rt.gameObject.SetActive(false); continue; }
                Vector3 sp = planet.WorldToScreen(p.world);
                if (sp.z <= 0f || !planet.IsVisible(p.dir, 0f)) { p.group.alpha = 0f; continue; }
                Vector2 pos = hud.Root.ScreenToLayer(sp, root);
                pos.y += (still ? 40f : 110f * UITween.Evaluate(Ease.OutCubic, t));
                p.rt.anchoredPosition = pos;
                p.group.alpha = t < 0.12f ? t / 0.12f : 1f - Mathf.SmoothStep(0.6f, 1f, t);
                float s = still ? 1f : Mathf.LerpUnclamped(0.6f, 1f, UITween.Evaluate(Ease.OutBack, Mathf.Clamp01(t * 4f)));
                p.rt.localScale = new Vector3(s, s, 1f);
            }

            UpdateArrow(planet);
        }

        // ------------------------------------------------------------------ event arrow

        public override void Tick()
        {
            // Decide a few times a second what (if anything) deserves pointing at.
            arrowWanted = false;
            ActiveEvent a = sim.Events.Current;
            if (a == null || a.awaitingChoice) return;
            if (a.def.kind == "escape")
            {
                foreach (Escapee e in sim.Events.Escapees)
                    if (!e.caught) { arrowTarget = e.pos; arrowWanted = true; break; }
            }
            else if (a.def.kind == "celebrity")
            {
                if (a.vip >= 0 && sim.Tourists.Alive(a.vip, a.vipId)) { arrowTarget = sim.Tourists.Pos[a.vip]; arrowWanted = true; }
            }
            else if (a.located) { arrowTarget = a.where; arrowWanted = true; }
        }

        void GoToEvent()
        {
            if (session == null || !arrowWanted) return;
            session.Camera.FlyTo(arrowTarget, 14f, 0.8f);
        }

        void UpdateArrow(PlanetView planet)
        {
            if (arrow == null) return;
            bool show = arrowWanted && hud.Playing;
            Vector2 half = root.rect.size * 0.5f;
            Vector2 local = Vector2.zero;
            Vector3 sp = Vector3.zero;
            if (show)
            {
                sp = planet.WorldToScreen(planet.SurfacePoint(arrowTarget.normalized, 0.5f));
                local = hud.Root.ScreenToLayer(sp, root);
                // On screen and on this side of the planet: no arrow needed.
                bool onScreen = sp.z > 0f && Mathf.Abs(local.x) < half.x - 60f && local.y < half.y - 240f && local.y > -half.y + 180f;
                if (onScreen && planet.IsVisible(arrowTarget.normalized, 0f)) show = false;
            }
            if (arrow.gameObject.activeSelf != show) arrow.gameObject.SetActive(show);
            if (!show) return;

            // Direction to travel: from the planet's centre on screen toward the target's projection. For a
            // point hidden behind the planet this is the shortest way round the limb.
            Vector2 centre = hud.Root.ScreenToLayer(planet.WorldToScreen(Vector3.zero), root);
            Vector2 v = local - centre;
            if (sp.z <= 0f) v = -v;
            if (v.sqrMagnitude < 1f) v = Vector2.up;
            v.Normalize();

            // Push out from the middle of the free area until the inset frame is reached. The frame keeps clear
            // of the notch and rounded corners, the status row and the bottom bar or any open sheet.
            float px = half.x * 2f / Mathf.Max(1, Screen.width);
            Rect sa = Screen.safeArea;
            if (sa.width <= 0f || sa.height <= 0f) sa = new Rect(0f, 0f, Screen.width, Screen.height);
            float safeTop = (Screen.height - sa.yMax) * px, safeBottom = sa.yMin * px;
            float safeSide = Mathf.Max(sa.xMin, Screen.width - sa.xMax) * px;
            float top = Mathf.Max(300f, safeTop + 230f);
            float bottom = Mathf.Max(250f, safeBottom + hud.BottomInset() + 70f);
            float side = Mathf.Max(100f, safeSide + 70f);
            Vector2 mid = new Vector2(0f, (bottom - top) * 0.5f);
            float hx = Mathf.Max(40f, half.x - side), hy = Mathf.Max(40f, half.y - (top + bottom) * 0.5f);
            float k = Mathf.Min(Mathf.Abs(v.x) > 1e-4f ? hx / Mathf.Abs(v.x) : float.MaxValue, Mathf.Abs(v.y) > 1e-4f ? hy / Mathf.Abs(v.y) : float.MaxValue);
            arrow.anchoredPosition = mid + v * k;
            if (arrowIcon != null) arrowIcon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90f);
        }
    }
}
