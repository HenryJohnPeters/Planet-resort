using System;
using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    public enum BuildMode { None, Place, Move, Path, Sculpt, Bulldoze }

    /// <summary>
    /// All construction interaction. The rule that keeps it predictable on a touch screen:
    /// one finger ON the thing you are building moves it; everything else moves the camera.
    /// In Path, Sculpt and Bulldoze modes one finger draws and two fingers move the camera.
    /// </summary>
    public sealed class BuildController : GestureHandler
    {
        public override int Priority => 10;
        /// <summary>Tools read quick taps and strokes (tap to move the ghost, then drag it), so the one-thumb zoom waits until they close.</summary>
        public override bool AllowsOneFingerZoom => Mode == BuildMode.None;

        public BuildMode Mode { get; private set; }
        public BuildingDef Def { get; private set; }
        public int Variant { get; private set; }
        public int Theme { get; private set; }
        public Placed Moving { get; private set; }
        public PlacementResult Preview { get; } = new PlacementResult();
        /// <summary>Snapping and alignment assistance. Off = completely free placement.</summary>
        public bool Snap = true;
        public int PathStyle { get; private set; }
        public BrushMode Brush { get; private set; } = BrushMode.Raise;
        public float BrushRadius = 2.4f;
        public int PaintBiome = Biome.Beach;
        /// <summary>Cost of the path stroke currently being drawn.</summary>
        public int PathCost { get; private set; }
        public float PathLength { get; private set; }

        public Placed Selected { get; private set; }
        public int SelectedTourist { get; private set; } = -1;
        public int SelectedTouristId { get; private set; }

        public event Action ModeChanged;
        public event Action PreviewChanged;
        public event Action SelectionChanged;
        public event Action<Placed> Built;
        public event Action<string> Denied;
        /// <summary>Short confirmation text ("Demolished X"), shown with an Undo button by the HUD.</summary>
        public event Action<string> Did;
        /// <summary>An undo (true) or redo (false) just went through.</summary>
        public event Action<BuildCommand, bool> Stepped;
        public event Action<Vector3> Caught;

        ResortSim sim;
        PlanetView planet;
        PlanetCamera cam;
        BuildingViews views;
        PathViews paths;
        GhostView ghost;

        Vector3 dir; float yaw;
        enum Grab { None, Ghost, Handle, Stroke }
        Grab grab;
        Vector2 grabOffset, lastScreen;
        float lastSnapYaw; Vector3 lastSnapDir; bool wasValid = true;
        readonly List<Vector3> stroke = new List<Vector3>();
        List<Vector3> strokePts = new List<Vector3>();
        SculptDelta sculpt; float flattenTarget; Vector3 sculptFocus;
        List<int> clearing;
        bool dragging;

        public void Init(ResortSim sim, PlanetView planet, PlanetCamera cam, BuildingViews views, PathViews paths, GhostView ghost)
        {
            this.sim = sim; this.planet = planet; this.cam = cam; this.views = views; this.paths = paths; this.ghost = ghost;
            sim.World.Removed += OnRemoved;
        }

        void OnDestroy() { if (sim != null) sim.World.Removed -= OnRemoved; }

        void OnRemoved(Placed p)
        {
            if (Selected == p) Select(null);
            if (Moving == p) Cancel();
        }

        /// <summary>A theme is usable once its level is reached and, for premium or Passport themes, its pack or stamp is owned.</summary>
        public bool ThemeAvailable(int theme)
        {
            if (theme < 0 || theme >= sim.Data.Themes.Length) return false;
            return Looks.ThemeLock(sim.Data.Themes[theme], sim) == Looks.Lock.None;
        }

        public bool VariantAvailable(int variant)
        {
            if (variant < 0 || variant >= sim.Data.Variants.Length) return false;
            return Looks.VariantLock(sim.Data.Variants[variant]) == Looks.Lock.None;
        }

        public bool PathAvailable(int style)
        {
            if (style < 0 || style >= sim.Data.Paths.Length) return false;
            return Looks.PathLock(sim.Data.Paths[style], sim) == Looks.Lock.None;
        }

        // ------------------------------------------------------------------ look tools

        /// <summary>A look picked up with "Copy look", ready to paste onto other buildings.</summary>
        public bool HasCopiedLook { get; private set; }
        public int CopiedVariant { get; private set; }
        public int CopiedTheme { get; private set; }

        public void CopyLook(Placed p)
        {
            if (p == null || !p.def.tint) return;
            HasCopiedLook = true; CopiedVariant = p.variant; CopiedTheme = p.theme;
            Variant = p.variant; Theme = p.theme; // also the look for the next thing built
            Audio.Play(Sfx.Toggle); Haptics.Selection();
            // Not an undoable change, so a plain note rather than the Undo toast.
            HudUI.Toast("Look copied. Open another building and tap Paste look", "content_copy");
        }

        public void PasteLook(Placed p)
        {
            if (p == null || !HasCopiedLook) return;
            Restyle(p, CopiedVariant, CopiedTheme);
        }

        /// <summary>
        /// Gives every building of the same kind ('sameKind') or every building within 'radius' units the look of
        /// 'source'. One undo step. Returns how many buildings changed.
        /// </summary>
        public int MatchLook(Placed source, bool sameKind, float radius = 0f)
        {
            if (source == null || !source.def.tint) return 0;
            var cmd = new RestyleManyCommand { toVariant = source.variant, toTheme = source.theme };
            float R = planet.Radius;
            foreach (Placed p in sim.World.Items)
            {
                if (p == source) continue;
                if (sameKind ? p.def != source.def : SphereMath.Angle(p.dir, source.dir) * R > radius) continue;
                cmd.Include(p);
            }
            if (cmd.Count == 0)
            {
                Deny(sameKind ? "Every " + source.def.name + " already looks like this" : "Everything nearby already looks like this");
                return 0;
            }
            sim.Execute(cmd);
            Audio.Play(Sfx.Recolor); Haptics.Success();
            Did?.Invoke("Restyled " + cmd.Count + (cmd.Count == 1 ? " building" : " buildings"));
            SelectionChanged?.Invoke();
            return cmd.Count;
        }

        /// <summary>Redraws the placement ghost (its colour scheme was edited).</summary>
        public void RefreshGhost()
        {
            if (Mode == BuildMode.Place || Mode == BuildMode.Move) Solve(true);
        }

        public Vector3 GhostDir => dir;
        public float GhostYaw => yaw;
        public bool CanConfirm => (Mode == BuildMode.Place || Mode == BuildMode.Move) && Preview.valid && (Mode == BuildMode.Move || sim.Economy.CanAfford(Def.cost));
        public bool CanUndo => sim.History.CanUndo;
        public bool CanRedo => sim.History.CanRedo;

        // ------------------------------------------------------------------ mode entry points

        public void BeginPlace(BuildingDef def, int variant = -1, int theme = -1, float? startYaw = null, Vector3? at = null)
        {
            if (def == null) return;
            if (!sim.Offers(def)) { Deny("Not sold on " + sim.Planet.name); return; }
            if (!sim.IsUnlocked(def)) { Deny(PlacementResult.Describe(PlaceIssue.Locked)); return; }
            EndMode();
            Mode = BuildMode.Place; Def = def; Moving = null;
            if (variant >= 0) Variant = variant;
            if (theme >= 0) Theme = theme;
            Variant = Mathf.Clamp(Variant, 0, Mathf.Max(0, sim.Data.Variants.Length - 1));
            Theme = Mathf.Clamp(Theme, 0, Mathf.Max(0, sim.Data.Themes.Length - 1));
            if (sim.Data.Themes.Length > 0 && !ThemeAvailable(Theme)) Theme = 0;
            if (sim.Data.Variants.Length > 0 && !VariantAvailable(Variant)) Variant = 0;
            dir = at ?? ScreenCentreDir();
            // Face the camera by default so the entrance is visible.
            yaw = startYaw ?? SphereMath.YawOf(dir, -ProjectedCameraUp(dir));
            Select(null);
            Audio.Play(Sfx.PickUp);
            Solve(true);
            ModeChanged?.Invoke();
        }

        public void BeginMove(Placed p)
        {
            if (p == null) return;
            EndMode();
            Mode = BuildMode.Move; Def = p.def; Moving = p; Variant = p.variant; Theme = p.theme;
            dir = p.dir; yaw = p.yaw;
            views.SetHidden(p.uid);
            Select(null);
            Audio.Play(Sfx.PickUp); Haptics.Light();
            Solve(false);
            ModeChanged?.Invoke();
        }

        /// <summary>Starts placing a copy of an existing building right beside it, with the same look and heading.</summary>
        public void Duplicate(Placed p)
        {
            if (p == null) return;
            Vector3 beside = SphereMath.Offset(p.dir, p.yaw, p.def.w + 0.3f, 0f, planet.Radius);
            BeginPlace(p.def, p.variant, p.theme, SphereMath.TransportYaw(p.dir, p.yaw, beside), beside);
        }

        public void BeginPath(int style)
        {
            EndMode();
            Mode = BuildMode.Path; PathStyle = Mathf.Clamp(style, 0, Mathf.Max(0, sim.Data.Paths.Length - 1));
            if (!PathAvailable(PathStyle)) PathStyle = 0;
            Select(null);
            ModeChanged?.Invoke();
        }

        public void BeginSculpt(BrushMode brush)
        {
            if (Mode != BuildMode.Sculpt) { EndMode(); Mode = BuildMode.Sculpt; Select(null); }
            Brush = brush;
            ModeChanged?.Invoke();
        }

        public void BeginBulldoze()
        {
            EndMode();
            Mode = BuildMode.Bulldoze;
            Select(null);
            ModeChanged?.Invoke();
        }

        public void Cancel()
        {
            if (Mode == BuildMode.None) return;
            EndMode();
            Audio.Play(Sfx.Back);
            ModeChanged?.Invoke();
        }

        void EndMode()
        {
            if (Mode == BuildMode.Move) views.SetHidden(0);
            ghost.Hide(); paths.HidePreview();
            stroke.Clear(); grab = Grab.None; dragging = false;
            CommitSculpt(); CommitClearing();
            Mode = BuildMode.None; Def = null; Moving = null;
            PathCost = 0; PathLength = 0f;
        }

        // ------------------------------------------------------------------ placement

        Vector3 ScreenCentreDir()
        {
            if (planet.ScreenToSurface(new Vector2(Screen.width * 0.5f, Screen.height * 0.56f), out Vector3 d)) return d;
            return cam.Focus;
        }

        Vector3 ProjectedCameraUp(Vector3 at)
        {
            Vector3 up = cam.Cam.transform.up;
            Vector3 t = up - at * Vector3.Dot(up, at);
            return t.sqrMagnitude > 1e-6f ? t.normalized : SphereMath.Forward(at, 0f);
        }

        void Solve(bool quiet)
        {
            SnapOptions snap = Snap ? SnapOptions.Assist : SnapOptions.Free;
            Placement.Solve(sim.World, Def, dir, yaw, snap, Moving != null ? Moving.uid : 0, Preview);
            if (Mode == BuildMode.Place && Preview.valid && !sim.Economy.CanAfford(Def.cost)) { Preview.issue = PlaceIssue.TooPoor; }
            ghost.ColourBlind = App.Settings != null && App.Settings.ColourBlind;
            bool ok = Preview.valid && Preview.issue != PlaceIssue.TooPoor;
            bool wasValidFlag = Preview.valid;
            Preview.valid = ok;
            ghost.Show(Def, Variant, Theme, Moving != null ? Moving.level : 1, Preview, true);
            Preview.valid = wasValidFlag;
            if (!quiet)
            {
                bool snappedNow = Preview.snappedToNeighbour || Preview.snappedToPath;
                if (snappedNow && (Mathf.Abs(Mathf.DeltaAngle(lastSnapYaw * Mathf.Rad2Deg, Preview.yaw * Mathf.Rad2Deg)) > 1f || SphereMath.Angle(lastSnapDir, Preview.dir) * planet.Radius > 0.25f))
                {
                    Audio.Play(Sfx.SnapTick, 0.6f); Haptics.Selection();
                    lastSnapYaw = Preview.yaw; lastSnapDir = Preview.dir;
                }
                if (ok != wasValid) { if (!ok) Haptics.Warning(); wasValid = ok; }
            }
            PreviewChanged?.Invoke();
        }

        public void RotateBy(float degrees)
        {
            if (Mode != BuildMode.Place && Mode != BuildMode.Move) return;
            // Rotate from where the ghost actually is (after snapping), so repeated taps feel exact.
            dir = Preview.dir; yaw = SphereMath.WrapAngle(Preview.yaw + degrees * Mathf.Deg2Rad);
            bool keep = Snap; Snap = false; Solve(true); Snap = keep;
            Audio.Play(Sfx.Rotate, 0.7f); Haptics.Selection();
        }

        public void SetVariant(int variant)
        {
            variant = Mathf.Clamp(variant, 0, Mathf.Max(0, sim.Data.Variants.Length - 1));
            if (sim.Data.Variants.Length > 0 && !VariantAvailable(variant)) { Deny(PlacementResult.Describe(PlaceIssue.Locked)); return; }
            Variant = variant;
            if (Mode == BuildMode.Place) { Audio.Play(Sfx.Recolor); Solve(true); }
        }

        public void SetTheme(int theme)
        {
            if (theme < 0 || theme >= sim.Data.Themes.Length) return;
            if (!ThemeAvailable(theme)) { Deny(PlacementResult.Describe(PlaceIssue.Locked)); return; }
            Theme = theme;
            if (Mode == BuildMode.Place) { Audio.Play(Sfx.Recolor); Solve(true); }
        }

        public void SetSnap(bool on)
        {
            Snap = on;
            if (Mode == BuildMode.Place || Mode == BuildMode.Move) Solve(true);
        }

        /// <summary>Builds (or drops) the ghost where it stands.</summary>
        public bool Confirm()
        {
            if (Mode != BuildMode.Place && Mode != BuildMode.Move) return false;
            if (!Preview.valid) { Deny(PlacementResult.Describe(Preview.issue)); return false; }
            Vector3 up = Preview.dir;
            Vector3 world = up * (planet.Radius + Preview.height);
            if (Mode == BuildMode.Move)
            {
                Placed p = Moving;
                var cmd = new MoveCommand { uid = p.uid, fromDir = p.dir, fromYaw = p.yaw, fromHeight = p.baseHeight, toDir = Preview.dir, toYaw = Preview.yaw, toHeight = Preview.height };
                sim.Execute(cmd);
                EndMode();
                Select(p);
                PlaceFeedback(p.def, world, up, false);
                ModeChanged?.Invoke();
                return true;
            }
            if (!sim.Economy.CanAfford(Def.cost)) { Deny(PlacementResult.Describe(PlaceIssue.TooPoor)); return false; }
            var place = new PlaceCommand { def = Def, dir = Preview.dir, yaw = Preview.yaw, variant = Variant, theme = Theme, height = Preview.height, cost = Def.cost };
            if (!sim.Execute(place)) { Deny(PlacementResult.Describe(PlaceIssue.TooPoor)); return false; }
            PlaceFeedback(Def, world, up, true);
            Built?.Invoke(place.Result);

            // Stay in placement so rows of bungalows and avenues of palms are quick to lay out.
            if (!Def.IsDeco)
            {
                Vector3 next = SphereMath.Offset(Preview.dir, Preview.yaw, Def.w + 0.2f, 0f, planet.Radius);
                yaw = SphereMath.TransportYaw(Preview.dir, Preview.yaw, next);
                dir = next;
            }
            else { dir = Preview.dir; yaw = Preview.yaw; }
            Solve(true);
            return true;
        }

        void PlaceFeedback(BuildingDef def, Vector3 world, Vector3 up, bool paid)
        {
            if (def.IsDeco) { Audio.PlayAt(Sfx.PlaceDeco, world); Haptics.Light(); }
            else { Audio.PlayAt(Sfx.PlaceBuilding, world); Haptics.Medium(); }
            if (Effects.Instance != null)
            {
                if (def.water) Effects.Instance.Splash(world, up); else Effects.Instance.Dust(world, up, def.BoundRadius);
                if (!def.IsDeco) Effects.Instance.Sparkle(world + up * def.modelHeight * 0.6f, up, 8);
            }
        }

        // ------------------------------------------------------------------ direct actions on existing things

        public void Demolish(Placed p)
        {
            if (p == null) return;
            Vector3 world = p.dir * (planet.Radius + p.baseHeight);
            string name = p.def.name;
            if (Selected == p) Select(null);
            sim.Execute(new RemoveCommand(p));
            Audio.PlayAt(Sfx.Demolish, world); Haptics.Medium();
            if (Effects.Instance != null) Effects.Instance.Poof(world, p.dir, p.def.BoundRadius);
            Did?.Invoke("Removed " + name);
        }

        public bool Upgrade(Placed p)
        {
            if (p == null || p.level >= Placed.MaxLevel) return false;
            if (!sim.Economy.CanAfford(p.UpgradeCost)) { Deny(PlacementResult.Describe(PlaceIssue.TooPoor)); return false; }
            if (!sim.Upgrade(p)) return false;
            Vector3 world = p.dir * (planet.Radius + p.baseHeight);
            Audio.PlayAt(Sfx.Upgrade, world); Haptics.Success();
            if (Effects.Instance != null) Effects.Instance.Sparkle(world + p.dir * p.def.modelHeight, p.dir, 16);
            SelectionChanged?.Invoke();
            return true;
        }

        public void Restyle(Placed p, int variant, int theme)
        {
            if (p == null || (p.variant == variant && p.theme == theme)) return;
            if ((theme != p.theme && !ThemeAvailable(theme)) || (variant != p.variant && !VariantAvailable(variant))) { Deny(PlacementResult.Describe(PlaceIssue.Locked)); return; }
            sim.Execute(new RestyleCommand { uid = p.uid, fromVariant = p.variant, toVariant = variant, fromTheme = p.theme, toTheme = theme });
            Variant = variant; Theme = theme; // remember the look for the next thing built
            Audio.Play(Sfx.Recolor); Haptics.Light();
            SelectionChanged?.Invoke();
        }

        public void Undo()
        {
            BuildCommand c = sim.History.Undo();
            if (c == null) { Audio.Play(Sfx.Deny, 0.6f); return; }
            Audio.Play(Sfx.Undo); Haptics.Light();
            RefreshAfterHistory(c);
            Stepped?.Invoke(c, true);
        }

        public void Redo()
        {
            BuildCommand c = sim.History.Redo();
            if (c == null) { Audio.Play(Sfx.Deny, 0.6f); return; }
            Audio.Play(Sfx.Redo); Haptics.Light();
            RefreshAfterHistory(c);
            Stepped?.Invoke(c, false);
        }

        void RefreshAfterHistory(BuildCommand c)
        {
            if (!planet.IsVisible(c.focus, -0.25f)) cam.FlyTo(c.focus, -1f, 0.6f);
            if (Mode == BuildMode.Place || Mode == BuildMode.Move) Solve(true);
            SelectionChanged?.Invoke();
        }

        // ------------------------------------------------------------------ selection

        public void Select(Placed p)
        {
            if (Selected == p && SelectedTourist < 0) return;
            Selected = p; SelectedTourist = -1;
            views.SetSelected(p != null ? p.uid : 0);
            SelectionChanged?.Invoke();
        }

        public void SelectTourist(int index)
        {
            Selected = null; views.SetSelected(0);
            SelectedTourist = index;
            SelectedTouristId = index >= 0 ? sim.Tourists.Id[index] : 0;
            SelectionChanged?.Invoke();
        }

        void Update()
        {
            if (sim == null) return;
            if (SelectedTourist >= 0 && !sim.Tourists.Alive(SelectedTourist, SelectedTouristId)) SelectTourist(-1);

            if (!dragging) return;
            // Keep working while the finger rests: brushes keep sculpting and the view scrolls at screen edges.
            if (grab == Grab.Stroke && Mode == BuildMode.Sculpt) SculptAt(lastScreen, Time.deltaTime);
            EdgeScroll(lastScreen);
        }

        void EdgeScroll(Vector2 pos)
        {
            if (grab == Grab.None || grab == Grab.Handle) return;
            float mx = Screen.width * 0.09f, my = Screen.height * 0.07f;
            Vector2 push = Vector2.zero;
            if (pos.x < mx) push.x = -(1f - pos.x / mx); else if (pos.x > Screen.width - mx) push.x = 1f - (Screen.width - pos.x) / mx;
            if (pos.y < my) push.y = -(1f - pos.y / my); else if (pos.y > Screen.height - my) push.y = 1f - (Screen.height - pos.y) / my;
            if (push == Vector2.zero) return;
            // Pan(d) drags the world by d, like a finger would; scrolling toward the edge means dragging the other way.
            cam.Pan(-push * (Screen.height * 0.55f * Time.unscaledDeltaTime));
            if (grab == Grab.Ghost) DragGhost(pos);
        }

        // ------------------------------------------------------------------ gestures

        public override bool OnTap(Vector2 pos)
        {
            if (!planet.ScreenToSurface(pos, out Vector3 hit))
            {
                // Seen low across the planet, a tall roof stands against the sky: still pick what is drawn there.
                if (Mode != BuildMode.None) return false;
                Placed sky = PickOnScreen(pos);
                if (sky == null) return false;
                bool again = Selected == sky;
                Select(sky);
                if (!again) { Audio.Play(Sfx.Tap); Haptics.Selection(); }
                return true;
            }
            switch (Mode)
            {
                case BuildMode.Place:
                case BuildMode.Move:
                    if (OnGhost(pos)) { Confirm(); return true; }
                    dir = hit;
                    if (Mode == BuildMode.Place && Def.IsDeco)
                    {
                        // Decorating is tap-tap-tap: each tap plants one.
                        yaw = SphereMath.TransportYaw(Preview.dir, yaw, dir) + UnityEngine.Random.Range(-0.4f, 0.4f) * (Snap ? 0f : 1f);
                        Solve(true);
                        Confirm();
                    }
                    else
                    {
                        yaw = SphereMath.TransportYaw(Preview.dir, Preview.yaw, dir);
                        Solve(false);
                        Audio.Play(Sfx.Tap, 0.5f);
                    }
                    return true;

                case BuildMode.Sculpt:
                    BeginSculptStroke(hit);
                    SculptDab(hit, 0.3f);
                    CommitSculpt();
                    return true;

                case BuildMode.Bulldoze:
                    BulldozeAt(pos, hit);
                    return true;

                case BuildMode.Path:
                    return true;

                default:
                    return TapSelect(pos, hit);
            }
        }

        bool TapSelect(Vector2 pos, Vector3 hit)
        {
            float alt = planet.CameraAltitude;
            // Runaway animals take priority: catching them is urgent and fun.
            if (sim.Events.Escapees.Count > 0 && sim.Events.Catch(hit, Mathf.Clamp(alt * 0.06f, 0.6f, 2.5f)))
            {
                Audio.Play(Sfx.Catch); Haptics.Success();
                if (Effects.Instance != null) Effects.Instance.Sparkle(planet.SurfacePoint(hit, 0.3f), hit, 10);
                Caught?.Invoke(hit);
                return true;
            }
            if (alt < 45f)
            {
                int t = sim.Tourists.Pick(hit, Mathf.Clamp(alt * 0.035f, 0.3f, 1.2f));
                if (t >= 0) { SelectTourist(t); Audio.Play(Sfx.Tap); Haptics.Selection(); return true; }
            }
            Placed p = PickOnScreen(pos) ?? sim.World.Pick(hit, Mathf.Clamp(alt * 0.01f, 0.15f, 0.8f));
            if (p != null)
            {
                bool again = Selected == p;
                Select(p);
                if (!again) { Audio.Play(Sfx.Tap); Haptics.Selection(); }
                return true;
            }
            if (Selected != null || SelectedTourist >= 0) { Select(null); SelectTourist(-1); return true; }
            return false;
        }

        public override bool OnLongPress(Vector2 pos)
        {
            if (Mode != BuildMode.None) return false;
            Placed p = PickOnScreen(pos);
            if (p == null && planet.ScreenToSurface(pos, out Vector3 hit)) p = sim.World.Pick(hit, 0.2f);
            if (p == null) return false;
            BeginMove(p);
            return true;
        }

        /// <summary>
        /// The building the finger is actually on, judged on screen. Each building nearby is treated as the
        /// column it is drawn as (base to roof, footprint wide), so at a low, tilted camera a tall tower is
        /// picked by its roof rather than by the ground behind it, and a tap a fingertip short of a small
        /// prop still finds it. Where columns overlap, the one nearest the camera (drawn in front) wins.
        /// 'strict' drops the fingertip of forgiveness, for taps that destroy rather than select.
        /// </summary>
        Placed PickOnScreen(Vector2 pos, bool strict = false)
        {
            Camera c = cam.Cam;
            if (c == null) return null;
            float finger = strict ? 0f : Mathf.Max(18f, TouchInput.Slop * 1.6f); // about 3 mm of forgiveness
            Vector3 eye = c.transform.position, right = c.transform.right;
            float R = planet.Radius;
            Placed best = null; float bestScore = float.MaxValue;
            List<Placed> items = sim.World.Items;
            for (int i = 0; i < items.Count; i++)
            {
                Placed p = items[i];
                float baseR = R + p.baseHeight;
                if (Vector3.Dot(p.dir, eye) <= baseR) continue; // over the horizon
                Vector3 foot = p.dir * baseR;
                Vector3 a = planet.WorldToScreen(foot);
                if (a.z <= 0f) continue;
                Vector3 b = planet.WorldToScreen(p.dir * (baseR + Mathf.Max(0.25f, p.def.modelHeight)));
                if (b.z <= 0f) b = a;
                Vector3 side = planet.WorldToScreen(foot + right * (p.def.BoundRadius * 0.75f));
                float half = side.z > 0f ? Vector2.Distance(a, side) : 0f;
                float d = DistanceToSegment(pos, a, b) - half;
                if (d > finger) continue;
                // Inside a column: nearest to the camera wins. Merely close: the closest edge wins.
                float score = d <= 0f ? a.z : 1e6f + d;
                if (score < bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        bool OnGhost(Vector2 screen)
        {
            Vector3 world = Preview.dir * (planet.Radius + Preview.height + Def.modelHeight * 0.4f);
            Vector3 sp = planet.WorldToScreen(world);
            if (sp.z <= 0f) return false;
            // Screen-space radius of the footprint, with a comfortable minimum for fingers.
            Vector3 edge = planet.WorldToScreen(world + cam.Cam.transform.right * (Def.BoundRadius + 0.3f));
            float radius = Mathf.Max(Vector2.Distance(sp, edge), Mathf.Max(48f, Screen.dpi * 0.28f));
            return Vector2.Distance(screen, sp) <= radius;
        }

        bool OnHandle(Vector2 screen)
        {
            if (!ghost.HandleVisible) return false;
            Vector3 sp = planet.WorldToScreen(ghost.HandleWorld);
            return sp.z > 0f && Vector2.Distance(screen, sp) <= Mathf.Max(44f, Screen.dpi * 0.24f);
        }

        public override bool OnDragBegin(Vector2 startPos)
        {
            lastScreen = startPos;
            switch (Mode)
            {
                case BuildMode.Place:
                case BuildMode.Move:
                    if (OnHandle(startPos)) { grab = Grab.Handle; dragging = true; Audio.Play(Sfx.PickUp, 0.5f); return true; }
                    if (OnGhost(startPos))
                    {
                        grab = Grab.Ghost; dragging = true;
                        Vector3 sp = planet.WorldToScreen(planet.SurfacePoint(Preview.dir));
                        grabOffset = (Vector2)sp - startPos;
                        dir = Preview.dir; yaw = Preview.yaw;
                        Haptics.Light();
                        return true;
                    }
                    return false;

                case BuildMode.Path:
                    if (!planet.ScreenToSurface(startPos, out Vector3 start)) return false;
                    stroke.Clear();
                    stroke.Add(sim.World.Paths.SnapPoint(start, out bool snapped));
                    grab = Grab.Stroke; dragging = true;
                    Audio.Play(Sfx.PathStart); if (snapped) Haptics.Selection();
                    return true;

                case BuildMode.Sculpt:
                    if (!planet.ScreenToSurface(startPos, out Vector3 s)) return false;
                    BeginSculptStroke(s);
                    grab = Grab.Stroke; dragging = true;
                    return true;

                case BuildMode.Bulldoze:
                    if (!planet.ScreenToSurface(startPos, out _)) return false;
                    clearing = new List<int>();
                    grab = Grab.Stroke; dragging = true;
                    return true;
            }
            return false;
        }

        public override void OnDrag(Vector2 pos, Vector2 delta)
        {
            lastScreen = pos;
            switch (grab)
            {
                case Grab.Ghost: DragGhost(pos); break;
                case Grab.Handle:
                    if (planet.ScreenToSurface(pos, out Vector3 h))
                    {
                        Vector3 c = Preview.dir;
                        if (SphereMath.Angle(c, h) * planet.Radius < 0.15f) break;
                        float want = SphereMath.YawOf(c, SphereMath.Heading(c, h));
                        if (Snap)
                        {
                            float step = 15f * Mathf.Deg2Rad;
                            want = Mathf.Round(want / step) * step;
                        }
                        if (Mathf.Abs(Mathf.DeltaAngle(want * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg)) > 0.5f)
                        {
                            if (Snap) { Audio.Play(Sfx.SnapTick, 0.5f); Haptics.Selection(); }
                            dir = c; yaw = want;
                            bool keep = Snap; Snap = false; Solve(true); Snap = keep;
                        }
                    }
                    break;
                case Grab.Stroke:
                    if (Mode == BuildMode.Path) DragPath(pos);
                    else if (Mode == BuildMode.Bulldoze && planet.ScreenToSurface(pos, out Vector3 b))
                    {
                        List<int> got = sim.World.Vegetation.Clear(b, 0.9f, planet.Radius);
                        if (got.Count > 0) { clearing.AddRange(got); Audio.Play(Sfx.Pop, 0.4f); }
                    }
                    break;
            }
        }

        void DragGhost(Vector2 pos)
        {
            if (!planet.ScreenToSurface(pos + grabOffset, out Vector3 hit)) return;
            yaw = SphereMath.TransportYaw(dir, yaw, hit);
            dir = hit;
            Solve(false);
        }

        public override void OnDragEnd(Vector2 pos, bool cancelled)
        {
            Grab was = grab;
            grab = Grab.None; dragging = false;
            if (was == Grab.Ghost || was == Grab.Handle)
            {
                // Continue from the snapped pose so the next nudge starts where the ghost visibly is.
                dir = Preview.dir; yaw = Preview.yaw;
                return;
            }
            if (was != Grab.Stroke) return;
            if (Mode == BuildMode.Path) EndPath(cancelled);
            else if (Mode == BuildMode.Sculpt) CommitSculpt();
            else if (Mode == BuildMode.Bulldoze) CommitClearing();
        }

        // ------------------------------------------------------------------ paths

        void DragPath(Vector2 pos)
        {
            if (!planet.ScreenToSurface(pos, out Vector3 hit)) return;
            if (SphereMath.Angle(stroke[stroke.Count - 1], hit) * planet.Radius < 0.35f) return;
            stroke.Add(hit);
            strokePts = sim.World.Paths.Process(stroke, true, out _);
            PathStyleDef style = sim.World.Paths.Style(PathStyle);
            PathLength = PathNetwork.Length(strokePts, planet.Radius);
            PathCost = Mathf.CeilToInt(PathLength * (style != null ? style.cost : 4));
            paths.ShowPreview(strokePts, PathStyle);
            if (stroke.Count % 3 == 0) Audio.Play(Sfx.PathDraw, 0.5f, 1f + Mathf.Min(0.6f, stroke.Count * 0.012f));
            PreviewChanged?.Invoke();
        }

        void EndPath(bool cancelled)
        {
            paths.HidePreview();
            List<Vector3> pts = strokePts;
            int cost = PathCost;
            stroke.Clear(); strokePts = new List<Vector3>();
            PathCost = 0; PathLength = 0f;
            PreviewChanged?.Invoke();
            if (cancelled || pts == null || pts.Count < 2) return;
            if (!sim.Economy.CanAfford(cost)) { Deny(PlacementResult.Describe(PlaceIssue.TooPoor)); return; }
            sim.Execute(new PathAddCommand { style = PathStyle, pts = pts, cost = cost });
            Audio.Play(Sfx.PathDone); Haptics.Medium();
            if (Effects.Instance != null)
            {
                Vector3 end = pts[pts.Count - 1];
                Effects.Instance.Dust(planet.SurfacePoint(end, 0.1f), end, 0.4f);
            }
        }

        // ------------------------------------------------------------------ landscaping

        void BeginSculptStroke(Vector3 at)
        {
            CommitSculpt();
            sculpt = new SculptDelta();
            sculptFocus = at;
            flattenTarget = Mathf.Max(0.1f, sim.Terrain.SampleHeight(at));
        }

        void SculptAt(Vector2 screen, float dt)
        {
            if (sculpt == null || !planet.ScreenToSurface(screen, out Vector3 hit)) return;
            SculptDab(hit, dt * 1.1f);
        }

        void SculptDab(Vector3 at, float strength)
        {
            if (sculpt == null) return;
            Landscaping.Brush(sim.World, at, BrushRadius, Brush, strength, (byte)PaintBiome, sculpt, flattenTarget);
            Color ring = Brush == BrushMode.Lower ? new Color(1f, 0.6f, 0.4f, 0.9f) : new Color(1f, 1f, 1f, 0.9f);
            ghost.ShowBrush(at, BrushRadius, ring);
            if (Time.frameCount % 12 == 0) Audio.Play(Sfx.Sculpt, 0.35f);
        }

        void CommitSculpt()
        {
            if (sculpt != null && !sculpt.IsEmpty)
            {
                sim.Execute(new SculptCommand(sculpt, sculptFocus));
                Haptics.Light();
            }
            sculpt = null;
            if (Mode == BuildMode.Sculpt && !dragging) ghost.Hide();
        }

        // ------------------------------------------------------------------ bulldozer

        void BulldozeAt(Vector2 pos, Vector3 hit)
        {
            // What is drawn under the finger goes, so a tall tower at a low camera is cleared by tapping its
            // roof. No near-miss forgiveness here: a tap on the path beside a building must not knock it down.
            Placed p = PickOnScreen(pos, true) ?? sim.World.Pick(hit, 0.25f);
            if (p != null) { Demolish(p); return; }
            if (sim.World.Paths.Nearest(hit, 0.7f, out _, out PathEdge edge, out _))
            {
                sim.Execute(new PathRemoveCommand(edge));
                Audio.Play(Sfx.Demolish, 0.7f); Haptics.Light();
                Did?.Invoke("Removed path");
                return;
            }
            List<int> got = sim.World.Vegetation.Clear(hit, 0.8f, planet.Radius);
            if (got.Count > 0)
            {
                sim.Execute(new ClearWildCommand(got, hit));
                Audio.Play(Sfx.Pop); Haptics.Light();
                if (Effects.Instance != null) Effects.Instance.Poof(planet.SurfacePoint(hit, 0.2f), hit, 0.4f);
            }
        }

        void CommitClearing()
        {
            if (clearing != null && clearing.Count > 0) sim.Execute(new ClearWildCommand(clearing, planet.CameraDir));
            clearing = null;
        }

        void Deny(string reason)
        {
            Audio.Play(Sfx.Deny); Haptics.Warning();
            Denied?.Invoke(reason);
        }
    }
}
