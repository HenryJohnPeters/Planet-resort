using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// The one bar at the bottom: Build (primary, under the dominant thumb), Paths, Terrain, Bulldoze,
    /// Manage and Camera, with Undo/Redo floating just above whenever there is something to undo.
    /// </summary>
    public sealed class BottomBar : HudPart
    {
        GameObject bar, history;
        UIButton undo, redo, build;
        bool visible = true;
        float badgeTimer;

        /// <summary>Undo/redo row. Lives above whichever bar or toolbar is showing.</summary>
        public void BuildFloat(RectTransform stack)
        {
            RectTransform row = UI.HStack(stack, "History", 10f, 0f, hud.LeftHanded ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            row.Size(-1f, UITheme.Touch);
            undo = UI.IconButton(row, "undo", () => { if (session != null) session.Build.Undo(); }, ButtonStyle.Dark);
            redo = UI.IconButton(row, "redo", () => { if (session != null) session.Build.Redo(); }, ButtonStyle.Dark);
            undo.ClickSound = null; redo.ClickSound = null; // the controller plays its own
            history = row.gameObject;
            hud.SetTarget("undo", (RectTransform)undo.transform);
            SyncHistory();
        }

        public void BuildView(RectTransform stack)
        {
            RectTransform row = HudKit.HCard(stack, "Bar", HudKit.GlassStrong, 12f, 4f, UITheme.Radius);
            row.Size(-1f, 136f);
            bar = row.gameObject;

            build = UI.Button(row, "Build", "construction", ButtonStyle.Primary, () => HudUI.OpenBuildMenu());
            build.Size(236f, 108f);
            HudToolButton paths = HudToolButton.Create(row, "route", "Paths", StartPaths, true);
            HudToolButton terrain = HudToolButton.Create(row, "terrain", "Terrain", StartTerrain, true);
            HudToolButton doze = HudToolButton.Create(row, "delete", "Bulldoze", StartBulldoze, true);
            HudToolButton manage = HudToolButton.Create(row, "insights", "Manage", () => HudUI.OpenManage(), true);
            HudToolButton camera = HudToolButton.Create(row, "photo_camera", "Camera", () => hud.CameraMenu.Toggle(), true);

            // Build sits under the dominant thumb: far right normally, far left for left-handers.
            if (!hud.LeftHanded)
            {
                camera.Rt.SetSiblingIndex(1); manage.Rt.SetSiblingIndex(2); doze.Rt.SetSiblingIndex(3);
                terrain.Rt.SetSiblingIndex(4); paths.Rt.SetSiblingIndex(5); build.transform.SetAsLastSibling();
            }

            hud.SetTarget("build", (RectTransform)build.transform);
            hud.SetTarget("paths", paths.Rt);
            hud.SetTarget("terrain", terrain.Rt);
            hud.SetTarget("bulldoze", doze.Rt);
            hud.SetTarget("manage", manage.Rt);
            hud.SetTarget("camera", camera.Rt);
            bar.SetActive(visible);
            badgeTimer = 0f;
        }

        public void SetVisible(bool on)
        {
            visible = on;
            if (bar == null || bar.activeSelf == on) return;
            bar.SetActive(on);
            if (!on) return;
            // Coming back from a tool: ease in rather than blink in (the toolbars already pop).
            CanvasGroup g = bar.transform.Group();
            g.alpha = 0f;
            UITween.Fade(g, 1f, 0.18f);
            UITween.Pop(bar.transform, 0.92f, 0.26f);
        }

        protected override void OnBind() { SyncHistory(); badgeTimer = 0f; }

        void StartPaths()
        {
            if (session == null) return;
            int style = session.Build.PathStyle;
            if (!session.Build.PathAvailable(style)) style = 0;
            session.Build.BeginPath(style);
        }

        void StartTerrain() { if (session != null) session.Build.BeginSculpt(session.Build.Brush); }
        void StartBulldoze() { if (session != null) session.Build.BeginBulldoze(); }

        /// <summary>Follows a random guest, preferring one already in view.</summary>
        public void TourGuest()
        {
            if (session == null) return;
            TouristSim t = sim.Tourists;
            int pick = -1;
            for (int tries = 0; tries < 80 && t.HighWater > 0; tries++)
            {
                int i = Random.Range(0, t.HighWater);
                if (t.State[i] == TState.Free || t.Anim[i] == TAnim.Hidden) continue;
                if (pick < 0) pick = i;
                if (session.Planet.IsVisible(t.Pos[i])) { pick = i; break; }
            }
            for (int i = 0; pick < 0 && i < t.HighWater; i++)
                if (t.State[i] != TState.Free && t.Anim[i] != TAnim.Hidden) pick = i;
            if (pick < 0)
            {
                HudUI.Toast(t.Population > 0 ? "Everyone is indoors just now. Try again in a moment." : "No guests to tour yet. Build a landing pad and they will come.", "groups");
                return;
            }
            hud.FollowGuest(pick);
        }

        public override void Frame(float dt) { SyncHistory(); }

        void SyncHistory()
        {
            if (history == null) return;
            bool canUndo = session != null && session.Build.CanUndo, canRedo = session != null && session.Build.CanRedo;
            if (undo.gameObject.activeSelf != canUndo) { undo.gameObject.SetActive(canUndo); if (canUndo) UITween.Pop(undo.transform, 0.6f, 0.26f); }
            if (redo.gameObject.activeSelf != canRedo) { redo.gameObject.SetActive(canRedo); if (canRedo) UITween.Pop(redo.transform, 0.6f, 0.26f); }
            bool any = canUndo || canRedo;
            if (history.activeSelf != any) history.SetActive(any);
        }

        public override void Tick()
        {
            badgeTimer -= 0.2f;
            if (badgeTimer > 0f || build == null) return;
            badgeTimer = 1f;
            build.SetBadge(hud.BuildMenu.AnyNew(sim), UITheme.Sun);
        }
    }

    /// <summary>Little popover above the Camera button: showcase, postcard, tour a guest.</summary>
    public sealed class HudCameraMenu : HudSheet
    {
        const float Width = 440f, Height = 4f * UITheme.Touch + 3f * 10f + 2f * 20f;
        public override float Covered => 0f;
        protected override bool SwipeToClose => false; // a popover over its button, not a docked sheet

        protected override void Compose()
        {
            // Anything outside the popover closes it.
            Image catcher = UI.Image(Content, "Catcher", null, new Color(0f, 0f, 0f, 0f), true);
            catcher.canvasRenderer.cullTransparentMesh = true;
            catcher.rectTransform.Stretch(-200f, -400f, -200f, -400f);
            catcher.transform.SetAsFirstSibling();
            HudKit.Clickable(catcher, Hide, null);

            RectTransform col = UI.VStack(Panel, "Items", 10f, 20f);
            col.Stretch();
            UI.Button(col, "Whole planet", "public", ButtonStyle.Secondary, () =>
            {
                Hide();
                if (Hud.I != null && Hud.I.Session != null) Hud.I.Session.Camera.ShowWholePlanet();
            });
            UI.Button(col, "Showcase", "movie", ButtonStyle.Secondary, () => { Hide(); if (App.Instance != null) App.Instance.SetShowcase(true); });
            UI.Button(col, "Postcard", "photo_camera", ButtonStyle.Sun, () => { Hide(); if (App.Instance != null) App.Instance.SetPhotoMode(true); });
            UI.Button(col, "Tour a guest", "directions_walk", ButtonStyle.Primary, () => { Hide(); if (Hud.I != null) Hud.I.Bottom.TourGuest(); });
        }

        protected override void Refresh()
        {
            // Sit just above the Camera button wherever the current layout has put it.
            var area = (RectTransform)Content.parent;
            float halfW = area.rect.width * 0.5f, halfH = area.rect.height * 0.5f;
            Vector2 at = new Vector2(0f, -halfH + 170f);
            RectTransform target = Hud.I != null ? Hud.I.Target("camera") : null;
            if (target != null)
            {
                var corners = new Vector3[4];
                target.GetWorldCorners(corners);
                Vector3 local = area.InverseTransformPoint((corners[1] + corners[2]) * 0.5f);
                at = new Vector2(local.x, local.y + 14f);
            }
            float limit = Mathf.Max(0f, halfW - Width * 0.5f - 12f);
            at.x = Mathf.Clamp(at.x, -limit, limit);
            at.y = Mathf.Min(at.y, halfH - Height - 12f);
            Panel.Pin(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), at, new Vector2(Width, Height));
        }
    }
}
