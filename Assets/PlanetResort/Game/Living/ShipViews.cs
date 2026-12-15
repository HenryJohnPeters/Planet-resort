using System;
using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Spaceships. Every ship in the simulation is flown along a closed-form path (see LivingMath): it
    /// appears high and to one side, curves down with a little bank and wobble, settles on its pad with a
    /// bounce, and later lifts, tips forward and shrinks into the sky. A few satellites and passing
    /// craft circle the planet as well so the sky is never empty, blinking their lights on the night side.
    /// </summary>
    public sealed class ShipViews
    {
        /// <summary>Height of the pad deck above the port's base (matches the port models).</summary>
        const float PadDeck = 0.17f;
        const int MaxTraffic = 10;

        sealed class View
        {
            public Ship ship;
            public Mesh mesh;
            public float height;
            public float yaw, wobble;
            public byte phase;
            public float landedAt = -100f;
            public Vector3 lastPos, fromPos;
            public bool hasLast;
            public float blend = 1f;
            public bool seen;
            public float sparkle;
        }

        struct Craft
        {
            public Vector3 axis, start;
            public float speed, altitude, phase, scale;
            public Mesh mesh;
            public Vector4 light;
            public bool satellite;
        }

        readonly Dictionary<int, View> views = new Dictionary<int, View>();
        readonly List<View> list = new List<View>();
        readonly Craft[] traffic = new Craft[MaxTraffic];
        LivingFrame frame;
        ResortSim sim;
        ModelCache models;
        Mesh satelliteMesh;
        Action<Ship> onArriving, onLanded, onDeparting, onGone;

        public int ActiveShips => list.Count;

        public void Init(LivingFrame f)
        {
            frame = f; sim = f.Sim; models = f.Session.Models;
            satelliteMesh = Gfx.ToMesh(LivingMeshes.Satellite(), null, "Satellite");
            satelliteMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);

            onArriving = OnArriving; onLanded = OnLanded; onDeparting = OnDeparting; onGone = OnGone;
            sim.Ships.Arriving += onArriving; sim.Ships.Landed += onLanded; sim.Ships.Departing += onDeparting; sim.Ships.Gone += onGone;
            foreach (Ship s in sim.Ships.Ships) Ensure(s);
            BuildTraffic();
        }

        public void Dispose()
        {
            if (sim != null)
            {
                sim.Ships.Arriving -= onArriving; sim.Ships.Landed -= onLanded; sim.Ships.Departing -= onDeparting; sim.Ships.Gone -= onGone;
            }
            LivingGfx.Destroy(satelliteMesh);
            views.Clear(); list.Clear();
        }

        // ------------------------------------------------------------------ simulation events

        View Ensure(Ship s)
        {
            if (views.TryGetValue(s.id, out View v)) return v;
            v = new View { ship = s, phase = s.phase };
            v.mesh = models != null && s.def != null ? models.ShipMesh(s.def, out v.height) : null;
            v.yaw = LivingMath.Hash01(s.id, 11) * LivingMath.TwoPi;
            v.wobble = LivingMath.Hash01(s.id, 23) * LivingMath.TwoPi;
            views[s.id] = v; list.Add(v);
            return v;
        }

        Vector3 PadPoint(Ship s) => s.padDir * (frame.Radius + s.padHeight + PadDeck);

        /// <summary>Ship sounds are positional, but a port on the far side of the planet should be silent, not just quiet.</summary>
        bool Audible(Ship s) => frame.Planet != null && frame.Visible(s.padDir, 0.6f);

        void OnArriving(Ship s)
        {
            Ensure(s);
            if (Audible(s)) Audio.PlayAt(Sfx.ShipArrive, PadPoint(s));
        }

        void OnLanded(Ship s)
        {
            View v = Ensure(s);
            v.landedAt = frame.LifeTime;
            Vector3 pad = PadPoint(s);
            if (Audible(s)) Audio.PlayAt(Sfx.ShipLand, pad);
            if (Effects.Instance != null && frame.Planet != null && frame.Visible(s.padDir))
                Effects.Instance.Dust(pad, s.padDir, 0.9f + (s.def != null ? s.def.scale : 1f) * 0.6f);
        }

        void OnDeparting(Ship s)
        {
            Ensure(s);
            Vector3 pad = PadPoint(s);
            if (Audible(s)) Audio.PlayAt(Sfx.ShipDepart, pad);
            if (Effects.Instance != null && frame.Planet != null && frame.Visible(s.padDir)) Effects.Instance.Dust(pad, s.padDir, 0.7f);
        }

        void OnGone(Ship s)
        {
            if (!views.TryGetValue(s.id, out View v)) return;
            views.Remove(s.id); list.Remove(v);
        }

        // ------------------------------------------------------------------ per frame

        public void Tick(LivingFrame f)
        {
            // The ship list is the source of truth; events only add sound and dust.
            for (int i = 0; i < list.Count; i++) list[i].seen = false;
            List<Ship> ships = sim.Ships.Ships;
            for (int i = 0; i < ships.Count; i++) Ensure(ships[i]).seen = true;
            for (int i = list.Count - 1; i >= 0; i--)
                if (!list[i].seen) { views.Remove(list[i].ship.id); list.RemoveAt(i); }

            for (int i = 0; i < list.Count; i++) DrawShip(f, list[i]);
            DrawTraffic(f);
        }

        void DrawShip(LivingFrame f, View v)
        {
            Ship s = v.ship;
            if (v.mesh == null || s.def == null) return;
            float R = f.Radius;
            float rest = R + s.padHeight + PadDeck;
            Vector3 pad = s.padDir;
            Vector3 side = SphereMath.Forward(pad, v.yaw);

            ShipPose pose;
            switch (s.phase)
            {
                case ShipPhase.Approach: pose = LivingMath.ShipApproach(pad, rest, side, s.t, v.wobble, f.Motion); break;
                case ShipPhase.Landed: pose = LivingMath.ShipRest(pad, rest, side, f.LifeTime - v.landedAt, f.LifeTime, f.Motion); break;
                default: pose = LivingMath.ShipDepart(pad, rest, side, s.t); break;
            }

            // Any change of plan (a port demolished mid-approach, say) eases from wherever the ship was.
            if (s.phase != v.phase)
            {
                if (s.phase == ShipPhase.Landed && v.landedAt < f.LifeTime - 5f) v.landedAt = f.LifeTime;
                v.phase = s.phase;
                if (v.hasLast) { v.fromPos = v.lastPos; v.blend = 0f; }
            }
            Vector3 pos = pose.pos;
            if (v.blend < 1f)
            {
                v.blend = Mathf.Min(1f, v.blend + f.LifeDt / 0.6f);
                pos = Vector3.Lerp(v.fromPos, pose.pos, LivingMath.Smooth01(v.blend));
            }
            v.lastPos = pos; v.hasLast = true;

            float dist = pos.magnitude;
            Vector3 dir = pos / Mathf.Max(dist, 1e-3f);
            float size = Mathf.Max(0.05f, s.def.scale) * pose.scale;
            if (!f.VisibleAt(dir, dist - R, 0.08f) || !f.InFrustum(pos, 3.5f * size + 2f)) return;

            Vector3 right = Vector3.Cross(pose.up, pose.forward);
            Matrix4x4 m = LivingGfx.Basis(pos, right, pose.up, pose.forward, size);
            Graphics.DrawMesh(v.mesh, m, Gfx.Lit, 0, null, 0, null, false, false, false);

            // Engine glow under the hull: fierce in flight, a soft idle shimmer on the pad.
            float flicker = 0.88f + 0.12f * Mathf.Sin(f.LifeTime * 31f + v.wobble);
            float glow = (1.3f + pose.thrust * 2.6f) * size;
            Vector3 under = pos - pose.up * (0.12f * size) + (f.CamPos - pos).normalized * (0.3f * size);
            f.Glow.Add(LivingGfx.Billboard(f, under, glow, glow), new Vector4(0.55f, 0.85f, 1f, (0.25f + 0.6f * pose.thrust) * flicker));

            // Exhaust sparkles while the engines are working hard close to the ground.
            bool lowAndBusy = (s.phase == ShipPhase.Approach && s.t > 0.72f) || (s.phase == ShipPhase.Depart && s.t < 0.22f);
            if (lowAndBusy && !f.Paused && !f.ReduceMotion && f.Profile.particles > 0.3f && Effects.Instance != null && f.Altitude < 70f)
            {
                v.sparkle -= f.LifeDt;
                if (v.sparkle <= 0f)
                {
                    v.sparkle = 0.22f;
                    Effects.Instance.Sparkle(pos - pose.up * (0.1f * size), pad, 3);
                }
            }
        }

        // ------------------------------------------------------------------ ambient traffic

        void BuildTraffic()
        {
            int seed = sim.Planet.seed * 31 + 5;
            ShipDef[] defs = sim.Data.Ships ?? new ShipDef[0];
            for (int i = 0; i < MaxTraffic; i++)
            {
                Craft c;
                c.axis = LivingMath.HashDir(seed, i * 5 + 1);
                c.start = LivingMath.Perpendicular(c.axis);
                c.phase = LivingMath.Hash01(seed, i * 5 + 2) * LivingMath.TwoPi;
                // Every third one is a satellite; the rest are passing ships, borrowed from the ship catalogue.
                c.satellite = i % 3 == 0 || defs.Length == 0;
                if (c.satellite)
                {
                    c.mesh = satelliteMesh;
                    c.altitude = LivingMath.HashRange(seed, i * 5 + 3, 19f, 25f);
                    c.speed = LivingMath.HashRange(seed, i * 5 + 4, 0.016f, 0.03f);
                    c.scale = LivingMath.HashRange(seed, i * 5 + 5, 0.9f, 1.4f);
                }
                else
                {
                    ShipDef def = defs[i % defs.Length];
                    c.mesh = models != null ? models.ShipMesh(def, out _) : null;
                    c.altitude = LivingMath.HashRange(seed, i * 5 + 3, 12f, 20f);
                    c.speed = LivingMath.HashRange(seed, i * 5 + 4, 0.035f, 0.07f) * ((i & 1) == 0 ? 1f : -1f);
                    c.scale = LivingMath.HashRange(seed, i * 5 + 5, 0.5f, 0.75f) * Mathf.Max(0.3f, def.scale);
                }
                int tint = i % 3;
                c.light = tint == 0 ? new Vector4(1f, 0.3f, 0.25f, 1f) : tint == 1 ? new Vector4(0.4f, 1f, 0.5f, 1f) : new Vector4(1f, 1f, 0.9f, 1f);
                traffic[i] = c;
            }
        }

        void DrawTraffic(LivingFrame f)
        {
            // The busier the resort, the busier the sky.
            int level = sim.Progress != null ? sim.Progress.Level : 1;
            int n = Mathf.Clamp(3 + level / 2, 3, MaxTraffic);
            float R = f.Radius;
            Vector3 sun = sim.Clock.SunDir;
            for (int i = 0; i < n; i++)
            {
                Craft c = traffic[i];
                if (c.mesh == null) continue;
                float ang = c.phase + f.LifeTime * c.speed;
                Vector3 dir = LivingMath.Orbit(c.start, c.axis, ang).normalized;
                if (!f.VisibleAt(dir, c.altitude, 0.05f)) continue;
                Vector3 pos = dir * (R + c.altitude);
                if (!f.InFrustum(pos, 2.5f)) continue;
                Vector3 heading = Vector3.Cross(c.axis, dir) * Mathf.Sign(c.speed);
                // Far-away craft are drawn a little larger so they read as more than a pixel.
                float size = c.scale * Mathf.Clamp(Vector3.Distance(pos, f.CamPos) / 60f, 1f, 2.5f);
                Matrix4x4 m = c.satellite
                    ? LivingGfx.Standing(pos, dir, LivingMath.Orbit(heading, dir, f.LifeTime * 0.15f + c.phase), size)
                    : LivingGfx.Standing(pos, dir, heading, size);
                Graphics.DrawMesh(c.mesh, m, Gfx.Lit, 0, null, 0, null, false, false, false);

                // Navigation light: a sharp blink, only worth drawing after dark.
                float night = LivingMath.Smooth01((0.12f - Vector3.Dot(dir, sun)) / 0.25f);
                if (night <= 0.02f) continue;
                float blink = Mathf.Sin(f.LifeTime * 2.6f + c.phase * 3f);
                blink = blink > 0.6f ? (blink - 0.6f) / 0.4f : 0f;
                float a = night * (0.12f + 0.88f * blink);
                float gs = size * (1.2f + 1.6f * blink);
                f.Glow.Add(LivingGfx.Billboard(f, pos + (f.CamPos - pos).normalized * (0.6f * size), gs, gs), new Vector4(c.light.x, c.light.y, c.light.z, a));
            }
        }
    }
}
