using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>A reversible construction action. Cost is charged on Do and refunded in full on Undo.</summary>
    public abstract class BuildCommand
    {
        public int cost;
        public abstract string Label { get; }
        public abstract void Do(World w);
        public abstract void Undo(World w);
        /// <summary>Where the camera should look if this command is undone or redone off-screen.</summary>
        public Vector3 focus;
    }

    public sealed class PlaceCommand : BuildCommand
    {
        public BuildingDef def; public Vector3 dir; public float yaw; public int variant, theme, level = 1; public float height;
        public int uid;
        readonly List<RemovedItem> displaced = new List<RemovedItem>();
        SculptDelta sculpt;
        public Placed Result { get; private set; }
        public override string Label => "Build " + def.name;

        public override void Do(World w)
        {
            focus = dir;
            // Clear decorations in the way (remembered for undo).
            displaced.Clear();
            var r = new PlacementResult { dir = dir, yaw = yaw };
            Placement.Validate(w, def, r, 0);
            foreach (Placed d in r.displaced) displaced.Add(RemovedItem.Capture(d));
            foreach (RemovedItem d in displaced) w.Remove(d.uid);
            sculpt = Landscaping.FlattenFor(w, def, dir, yaw, height);
            Result = w.Add(def, dir, yaw, variant, theme, level, uid, def.water ? 0f : height);
            uid = Result.uid;
        }

        public override void Undo(World w)
        {
            w.Remove(uid);
            if (sculpt != null && !sculpt.IsEmpty) { sculpt.Apply(w.Terrain, true); w.Paths.MarkDirtyNear(dir, def.BoundRadius + 2f); }
            foreach (RemovedItem d in displaced) d.Restore(w);
        }
    }

    public struct RemovedItem
    {
        public int uid; public BuildingDef def; public Vector3 dir; public float yaw, height; public int variant, theme, level, priceTier;

        public static RemovedItem Capture(Placed p) => new RemovedItem
        {
            uid = p.uid, def = p.def, dir = p.dir, yaw = p.yaw, height = p.baseHeight, variant = p.variant, theme = p.theme, level = p.level, priceTier = p.priceTier
        };

        public Placed Restore(World w)
        {
            Placed p = w.Add(def, dir, yaw, variant, theme, level, uid, height);
            p.priceTier = priceTier;
            return p;
        }
    }

    public sealed class RemoveCommand : BuildCommand
    {
        RemovedItem item;
        public RemoveCommand(Placed p) { item = RemovedItem.Capture(p); cost = -p.SellValue; focus = p.dir; }
        public override string Label => "Demolish " + item.def.name;
        public override void Do(World w) => w.Remove(item.uid);
        public override void Undo(World w) => item.Restore(w);
    }

    public sealed class MoveCommand : BuildCommand
    {
        public int uid; public Vector3 fromDir, toDir; public float fromYaw, toYaw, fromHeight, toHeight;
        readonly List<RemovedItem> displaced = new List<RemovedItem>();
        SculptDelta sculpt;
        string name = "building";
        public override string Label => "Move " + name;

        public override void Do(World w)
        {
            Placed p = w.Get(uid);
            if (p == null) return;
            name = p.def.name; focus = toDir;
            displaced.Clear();
            var r = new PlacementResult { dir = toDir, yaw = toYaw };
            Placement.Validate(w, p.def, r, uid);
            foreach (Placed d in r.displaced) displaced.Add(RemovedItem.Capture(d));
            foreach (RemovedItem d in displaced) w.Remove(d.uid);
            sculpt = Landscaping.FlattenFor(w, p.def, toDir, toYaw, toHeight, null, p);
            w.Move(p, toDir, toYaw, p.def.water ? 0f : toHeight);
        }

        public override void Undo(World w)
        {
            Placed p = w.Get(uid);
            if (p == null) return;
            w.Move(p, fromDir, fromYaw, fromHeight);
            if (sculpt != null && !sculpt.IsEmpty) { sculpt.Apply(w.Terrain, true); w.Paths.MarkDirtyNear(toDir, p.def.BoundRadius + 2f); }
            foreach (RemovedItem d in displaced) d.Restore(w);
        }
    }

    public sealed class RestyleCommand : BuildCommand
    {
        public int uid, fromVariant, toVariant, fromTheme, toTheme;
        public override string Label => "Restyle";
        public override void Do(World w) => Set(w, toVariant, toTheme);
        public override void Undo(World w) => Set(w, fromVariant, fromTheme);
        void Set(World w, int variant, int theme)
        {
            Placed p = w.Get(uid);
            if (p == null) return;
            focus = p.dir; p.variant = variant; p.theme = theme;
            w.NotifyChanged(p);
        }
    }

    /// <summary>One look applied to many buildings at once ("match all", "match the neighbourhood"); one undo step.</summary>
    public sealed class RestyleManyCommand : BuildCommand
    {
        public int toVariant, toTheme;
        public readonly List<int> uids = new List<int>();
        public readonly List<int> fromVariants = new List<int>();
        public readonly List<int> fromThemes = new List<int>();
        public int Count => uids.Count;
        public override string Label => "Restyle " + uids.Count;

        /// <summary>Adds a building unless it already wears the look. Returns true if it was added.</summary>
        public bool Include(Placed p, bool keepTheme = false, bool keepVariant = false)
        {
            if (p == null || !p.def.tint || p.def.IsDeco) return false;
            if (p.variant == (keepVariant ? p.variant : toVariant) && p.theme == (keepTheme ? p.theme : toTheme)) return false;
            if (uids.Contains(p.uid)) return false;
            uids.Add(p.uid); fromVariants.Add(p.variant); fromThemes.Add(p.theme);
            return true;
        }

        public override void Do(World w) => Apply(w, false);
        public override void Undo(World w) => Apply(w, true);

        void Apply(World w, bool undo)
        {
            var changed = new List<Placed>(uids.Count);
            for (int i = 0; i < uids.Count; i++)
            {
                Placed p = w.Get(uids[i]);
                if (p == null) continue;
                p.variant = undo ? fromVariants[i] : toVariant;
                p.theme = undo ? fromThemes[i] : toTheme;
                changed.Add(p);
            }
            if (changed.Count > 0) focus = changed[0].dir;
            w.NotifyChanged(changed);
        }
    }

    public sealed class UpgradeCommand : BuildCommand
    {
        public int uid;
        public override string Label => "Upgrade";
        public override void Do(World w) => Set(w, +1);
        public override void Undo(World w) => Set(w, -1);
        void Set(World w, int delta)
        {
            Placed p = w.Get(uid);
            if (p == null) return;
            focus = p.dir; p.level = Mathf.Clamp(p.level + delta, 1, Placed.MaxLevel);
            w.NotifyChanged(p);
        }
    }

    public sealed class PathAddCommand : BuildCommand
    {
        public int style; public List<Vector3> pts; public int id;
        public override string Label => "Lay path";
        public override void Do(World w) { id = w.Paths.Add(style, pts, id).id; if (pts.Count > 0) focus = pts[pts.Count / 2]; }
        public override void Undo(World w) => w.Paths.Remove(id);
    }

    public sealed class PathRemoveCommand : BuildCommand
    {
        readonly int style, id; readonly List<Vector3> pts;
        public PathRemoveCommand(PathEdge e) { style = e.style; id = e.id; pts = e.pts; if (pts.Count > 0) focus = pts[pts.Count / 2]; }
        public override string Label => "Remove path";
        public override void Do(World w) => w.Paths.Remove(id);
        public override void Undo(World w) => w.Paths.Add(style, pts, id);
    }

    public sealed class SculptCommand : BuildCommand
    {
        readonly SculptDelta delta; bool applied = true; // the stroke is applied live while the finger moves
        public SculptCommand(SculptDelta delta, Vector3 focus) { this.delta = delta; this.focus = focus; }
        public override string Label => "Landscaping";
        public override void Do(World w) { if (!applied) { delta.Apply(w.Terrain, false); w.Paths.MarkDirtyNear(focus, 8f); } applied = true; }
        public override void Undo(World w) { delta.Apply(w.Terrain, true); w.Paths.MarkDirtyNear(focus, 8f); applied = false; }
    }

    public sealed class ClearWildCommand : BuildCommand
    {
        readonly List<int> verts;
        public ClearWildCommand(List<int> verts, Vector3 focus) { this.verts = verts; this.focus = focus; }
        public override string Label => "Clear vegetation";
        public override void Do(World w) => w.Vegetation.SetCleared(verts, true);
        public override void Undo(World w) => w.Vegetation.SetCleared(verts, false);
    }

    /// <summary>
    /// Undo/redo stack. Money moves through the supplied callback so the economy stays the single source of truth:
    /// undo refunds exactly what the action charged and redo charges it again, so the two always balance.
    /// With a clock, history expires: an action can be undone for <see cref="Window"/> in-game seconds (the clock
    /// stops while the game is paused), after which it is settled and only demolishing gets money back. Without a
    /// clock (the sandbox) history never expires.
    /// </summary>
    public sealed class BuildHistory
    {
        public const int Limit = 60;
        /// <summary>In-game seconds an action stays undoable (and an undone one redoable).</summary>
        public const float Window = 120f;

        readonly List<BuildCommand> undo = new List<BuildCommand>();
        readonly List<BuildCommand> redo = new List<BuildCommand>();
        readonly List<double> undoAt = new List<double>(), redoAt = new List<double>();
        readonly World world;
        readonly Action<int, string> spend; // positive = charge, negative = refund
        readonly Func<double> clock;

        public event Action Changed;
        public event Action<BuildCommand, bool> Applied; // (command, wasUndo)

        public BuildHistory(World world, Action<int, string> spend, Func<double> clock = null) { this.world = world; this.spend = spend; this.clock = clock; }

        double Now => clock != null ? clock() : 0.0;
        // Entries are pushed in time order, so the top of a stack is its newest: if it has expired, all have.
        bool Fresh(List<double> at) => at.Count > 0 && (clock == null || Now - at[at.Count - 1] <= Window);

        public bool CanUndo => Fresh(undoAt);
        public bool CanRedo => Fresh(redoAt);
        public string UndoLabel => CanUndo ? undo[undo.Count - 1].Label : "";
        public string RedoLabel => CanRedo ? redo[redo.Count - 1].Label : "";

        /// <summary>In-game seconds left to undo the latest action (0 if none; infinite without a clock).</summary>
        public float UndoTimeLeft => !CanUndo ? 0f : clock == null ? float.PositiveInfinity : (float)(Window - (Now - undoAt[undoAt.Count - 1]));

        void Expire(List<BuildCommand> list, List<double> at)
        {
            if (clock == null) return;
            double now = Now;
            int stale = 0;
            while (stale < at.Count && now - at[stale] > Window) stale++;
            if (stale > 0) { list.RemoveRange(0, stale); at.RemoveRange(0, stale); }
        }

        public void Execute(BuildCommand c)
        {
            Expire(undo, undoAt);
            c.Do(world);
            if (c.cost != 0) spend?.Invoke(c.cost, c.Label);
            undo.Add(c); undoAt.Add(Now);
            if (undo.Count > Limit) { undo.RemoveAt(0); undoAt.RemoveAt(0); }
            redo.Clear(); redoAt.Clear();
            Applied?.Invoke(c, false);
            Changed?.Invoke();
        }

        public BuildCommand Undo()
        {
            Expire(undo, undoAt);
            if (undo.Count == 0) return null;
            BuildCommand c = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1); undoAt.RemoveAt(undoAt.Count - 1);
            c.Undo(world);
            if (c.cost != 0) spend?.Invoke(-c.cost, "Undo: " + c.Label);
            Expire(redo, redoAt);
            redo.Add(c); redoAt.Add(Now);
            Applied?.Invoke(c, true);
            Changed?.Invoke();
            return c;
        }

        public BuildCommand Redo()
        {
            Expire(redo, redoAt);
            if (redo.Count == 0) return null;
            BuildCommand c = redo[redo.Count - 1];
            redo.RemoveAt(redo.Count - 1); redoAt.RemoveAt(redoAt.Count - 1);
            c.Do(world);
            if (c.cost != 0) spend?.Invoke(c.cost, c.Label);
            Expire(undo, undoAt);
            undo.Add(c); undoAt.Add(Now);
            Applied?.Invoke(c, false);
            Changed?.Invoke();
            return c;
        }

        /// <summary>Forgets all history: everything done so far is settled.</summary>
        public void Clear() { undo.Clear(); redo.Clear(); undoAt.Clear(); redoAt.Clear(); Changed?.Invoke(); }
    }
}
