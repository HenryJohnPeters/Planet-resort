// Scene mode: builds a hand-designed resort with the game's own construction code (placement solver,
// snapping, ground levelling, path processing), runs the real simulation until guests have arrived and
// spread out, and exports the whole world for the preview renderer.
//
//   dotnet run --project Tools/Preview/Exporter --artifacts-path <dir> -- --scene paradiso
//   node Tools/Preview/render.mjs scene --planet paradiso
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using PlanetResort.Core;

static partial class Program
{
    sealed class SiteFrame
    {
        public Vector3 site, east, north; public float R;
        public Vector3 Dir(float x, float z) => (site * R + east * x + north * z).normalized;
        /// <summary>Yaw (radians) at dir for a heading given in site degrees (0 = north, 90 = east).</summary>
        public float Yaw(Vector3 at, float headingDeg)
        {
            float a = headingDeg * Mathf.Deg2Rad;
            Vector3 t = north * Mathf.Cos(a) + east * Mathf.Sin(a);
            return SphereMath.YawOf(at, (t - at * Vector3.Dot(t, at)).normalized);
        }
    }

    static int ExportScene(GameData data, string planetId, string outDir)
    {
        PlanetDef def = data.Planet(planetId);
        var sim = new ResortSim(data, def, null, sandbox: true, agentCapacity: 4096);
        World w = sim.World;
        var f = new SiteFrame { site = FindSceneSite(sim), R = w.Radius };
        SphereMath.Basis(f.site, out f.east, out f.north);

        PrintMap(sim, f);

        int Variant(string id) { for (int i = 0; i < data.Variants.Length; i++) if (data.Variants[i].id == id) return i; return 0; }
        int Theme(string id) => data.ThemeIndex(id);
        int placed = 0, failed = 0;

        Placed Place(string id, float x, float z, float heading, string variant = "coral", string theme = "classic", int level = 1, bool snap = true, float search = 6f)
        {
            BuildingDef b = data.Building(id);
            if (b == null) { Console.WriteLine("  [scene] unknown " + id); failed++; return null; }
            var r = new PlacementResult();
            // Spiral outward from the requested spot until the solver accepts a pose.
            for (int k = 0; k < 160; k++)
            {
                float ang = k * 2.39996f, rad = k == 0 ? 0f : Mathf.Min(search, 0.35f * Mathf.Sqrt(k));
                Vector3 dir = f.Dir(x + Mathf.Cos(ang) * rad, z + Mathf.Sin(ang) * rad);
                Placement.Solve(w, b, dir, f.Yaw(dir, heading), snap ? SnapOptions.Assist : SnapOptions.Free, 0, r);
                if (!r.valid) continue;
                var cmd = new PlaceCommand { def = b, dir = r.dir, yaw = r.yaw, variant = Variant(variant), theme = Theme(theme), height = r.height, cost = 0, level = level };
                sim.Execute(cmd);
                placed++;
                return cmd.Result;
            }
            Console.WriteLine($"  [scene] no room for {id} near ({x},{z})");
            failed++;
            return null;
        }

        void Path(string style, params float[] xz)
        {
            var raw = new List<Vector3>();
            for (int i = 0; i + 1 < xz.Length; i += 2) raw.Add(f.Dir(xz[i], xz[i + 1]));
            // Densify like a finger stroke so smoothing behaves as in the game.
            var stroke = new List<Vector3>();
            for (int i = 0; i + 1 < raw.Count; i++)
                for (int s = 0; s < 6; s++) stroke.Add(SphereMath.Slerp(raw[i], raw[i + 1], s / 6f));
            stroke.Add(raw[raw.Count - 1]);
            List<Vector3> pts = w.Paths.Process(stroke, true, out bool cut);
            if (pts.Count < 2) { Console.WriteLine("  [scene] path collapsed"); return; }
            int styleIndex = Array.FindIndex(data.Paths, p => p.id == style);
            sim.Execute(new PathAddCommand { style = Math.Max(0, styleIndex), pts = pts, cost = 0 });
            if (cut) Console.WriteLine("  [scene] path cut at deep water");
        }

        Layout(Place, Path);

        Console.WriteLine($"scene: placed {placed}, failed {failed}, paths {w.Paths.Edges.Count} ({w.Paths.TotalLength:F0} units)");

        // Let the resort come alive: ships land, guests spread out to eat, swim, dance and sleep.
        sim.Clock.Time = GameClock.DayLength * 0.15;
        for (int i = 0; i < 4 * 60 * 9; i++) { sim.Step(0.25f); sim.Flow.Process(8); }
        // Finish in the local afternoon, when the crowd is out and about, ideally with a ship on a pad.
        for (int i = 0; i < 4 * (int)GameClock.DayLength; i++)
        {
            float hour = sim.Clock.LocalHour(f.site);
            if (hour > 13.5f && hour < 16f && (sim.Ships.Ships.Count > 0 || hour > 15f)) break;
            sim.Step(0.25f); sim.Flow.Process(8);
        }
        Console.WriteLine($"scene: local time {GameClock.FormatHour(sim.Clock.LocalHour(f.site))}");
        TouristSim t = sim.Tourists;
        int visible = 0; for (int i = 0; i < t.HighWater; i++) if (t.State[i] != TState.Free && t.Anim[i] != TAnim.Hidden) visible++;
        Console.WriteLine($"scene: day {sim.Clock.Day}, guests {t.Population} ({visible} out and about), happiness {t.AvgHappy:F0}, rating {sim.Progress.Rating:F1}, ships {sim.Ships.Ships.Count}");

        // ------------------------------------------------------------------ export
        var buildings = new MeshData();
        var shadows = new StringBuilder();
        foreach (Placed p in w.Items)
        {
            {
                // Contact shadow quad, as BuildingViews.AddContactShadow places it.
                float sw = p.def.w, sd = p.def.IsCircle ? p.def.w : p.def.d;
                if (Mathf.Max(sw, sd) >= 0.35f)
                {
                    float margin = Mathf.Clamp(Mathf.Min(sw, sd) * 0.22f, 0.1f, 0.5f);
                    Vector3 u = p.dir, fw = SphereMath.Forward(u, p.yaw), r = Vector3.Cross(u, fw);
                    Vector3 c = u * (w.Radius + p.baseHeight + 0.035f * p.scale);
                    if (shadows.Length > 0) shadows.Append(',');
                    shadows.Append(F(c.x)).Append(',').Append(F(c.y)).Append(',').Append(F(c.z)).Append(',')
                        .Append(F(r.x)).Append(',').Append(F(r.y)).Append(',').Append(F(r.z)).Append(',')
                        .Append(F(fw.x)).Append(',').Append(F(fw.y)).Append(',').Append(F(fw.z)).Append(',')
                        .Append(F((sw + margin * 2f) * p.scale)).Append(',').Append(F((sd + margin * 2f) * p.scale)).Append(',').Append(p.def.IsCircle ? 1 : 0);
                }
            }
            VariantDef v = data.Variants.Length > 0 ? data.Variants[p.variant] : null;
            ThemeDef th = data.Themes.Length > 0 ? data.Themes[p.theme] : null;
            ModelData model = ModelBuilder.Build(p.def, v, th, p.level);
            Vector3 up = p.dir, fwd = SphereMath.Forward(up, p.yaw), right = Vector3.Cross(up, fwd);
            Vector3 pos = up * (w.Radius + p.baseHeight);
            AppendXf(buildings, model.mesh, Vector3.zero, right, up, fwd, pos, 1f);
            foreach (AnimPart a in model.anims) AppendXf(buildings, a.mesh, a.pivot, right, up, fwd, pos, 1f);
        }

        var paths = new MeshData(); var tmp = new MeshData();
        foreach (PathEdge e in w.Paths.Edges)
        {
            PathStyleDef st = w.Paths.Style(e.style);
            Color32 col = Palette.Hex(st?.color, new Color32(235, 217, 168, 255));
            Color32 edge = Palette.Hex(st?.edge, Palette.Scale(col, 0.88f));
            TerrainMesher.BuildPath(sim.Terrain, e.pts, e.width, col, edge, new Color32(176, 128, 86, 255), 0.05f + e.style * 0.004f, tmp);
            paths.Append(tmp, Vector3.zero);
        }

        var guests = new MeshData();
        for (int i = 0; i < t.HighWater; i++)
        {
            if (t.State[i] == TState.Free || t.Anim[i] == TAnim.Hidden) continue;
            AppendGuest(guests, sim, i);
        }

        var ships = new MeshData();
        foreach (Ship s in sim.Ships.Ships)
        {
            ModelData model = ModelBuilder.Build(new BuildingDef { id = "ship", cat = "deco", tint = false, parts = Scaled(s.def.parts, s.def.scale), shape = "circle", w = 2f }, null, null, 3);
            Vector3 up = s.padDir, fwd = SphereMath.Forward(up, 0.6f), right = Vector3.Cross(up, fwd);
            float lift = s.phase == ShipPhase.Landed ? 0.2f : s.phase == ShipPhase.Approach ? (1f - s.t) * 26f + 0.2f : s.t * 26f + 0.2f;
            Vector3 side = right * (s.phase == ShipPhase.Landed ? 0f : (s.phase == ShipPhase.Approach ? 1f - s.t : s.t) * 10f);
            Vector3 pos = up * (w.Radius + s.padHeight + lift) + side;
            AppendXf(ships, model.mesh, Vector3.zero, right, up, fwd, pos, 1f);
            foreach (AnimPart a in model.anims) AppendXf(ships, a.mesh, a.pivot, right, up, fwd, pos, 1f);
        }
        // A second ship on its way in, so the sky above the resort has traffic in every shot.
        if (data.Ships.Length > 1 && w.Ports.Count > 0)
        {
            ShipDef sd = data.Ships[1];
            ModelData model = ModelBuilder.Build(new BuildingDef { id = "ship", cat = "deco", tint = false, parts = Scaled(sd.parts, sd.scale), shape = "circle", w = 2f }, null, null, 3);
            Vector3 up = w.Ports[0].dir, fwd = SphereMath.Forward(up, 2.2f), right = Vector3.Cross(up, fwd);
            Vector3 pos = up * (w.Radius + 11f) + right * 7f + fwd * -4f;
            Vector3 tiltUp = (up + right * 0.25f).normalized, tiltRight = Vector3.Cross(tiltUp, fwd).normalized;
            AppendXf(ships, model.mesh, Vector3.zero, tiltRight, tiltUp, fwd, pos, 1f);
            foreach (AnimPart a in model.anims) AppendXf(ships, a.mesh, a.pivot, tiltRight, tiltUp, fwd, pos, 1f);
        }

        Vector3 centre = f.Dir(0f, 0f);
        ExportPlanet(data, def, outDir, sim.Terrain, w.Vegetation, "scene_" + def.id + ".json", centre, sb =>
        {
            sb.Append(",\"scene\":{\"guests\":").Append(t.Population).Append(",\"east\":[").Append(F(f.east.x)).Append(',').Append(F(f.east.y)).Append(',').Append(F(f.east.z))
              .Append("],\"north\":[").Append(F(f.north.x)).Append(',').Append(F(f.north.y)).Append(',').Append(F(f.north.z)).Append(']');
            sb.Append(",\"shipSpots\":[");
            bool firstShip = true;
            foreach (Ship sh in sim.Ships.Ships)
            {
                Vector3 off = sh.padDir * f.R - f.site * f.R;
                if (!firstShip) sb.Append(','); firstShip = false;
                sb.Append('[').Append(F(Vector3.Dot(off, f.east))).Append(',').Append(F(Vector3.Dot(off, f.north))).Append(',').Append(sh.phase).Append(']');
            }
            sb.Append(']');
            sb.Append(",\"shadows\":[").Append(shadows).Append(']');
            sb.Append(",\"buildings\":"); WriteMesh(sb, buildings);
            sb.Append(",\"paths\":"); WriteMesh(sb, paths);
            sb.Append(",\"people\":"); WriteMesh(sb, guests);
            sb.Append(",\"ships\":"); WriteMesh(sb, ships);
            sb.Append('}');
        });
        Console.WriteLine($"scene_{def.id}.json: {buildings.TriangleCount} building tris, {guests.TriangleCount / Math.Max(1, 1)} guest tris, {paths.TriangleCount} path tris");
        sim.Dispose();
        return 0;
    }

    /// <summary>
    /// The resort. Local units around the start site: x east, z north; headings in degrees (0 = facing north).
    /// A curving promenade runs east-west with buildings fronting it, a landing pad to the north and a beach
    /// strip to the south.
    /// </summary>
    static void Layout(Func<string, float, float, float, string, string, int, bool, float, Placed> place, Action<string, float[]> path)
    {
        Placed P(string id, float x, float z, float heading, string variant = "coral", string theme = "classic", int level = 1) => place(id, x, z, heading, variant, theme, level, true, 6f);
        void D(string id, float x, float z, float heading = 0f) => place(id, x, z, heading, "coral", "classic", 1, false, 1.2f);

        // Paths first, so buildings snap to face them. The promenade crosses the lagoon as a boardwalk.
        path("boardwalk", new[] { -9f, -1f, -3f, 0.5f, 2f, 1f, 7f, 0f, 13f, -0.5f, 19f, 0f, 25f, -1f });
        path("sand", new[] { -3f, 0.5f, -7f, -4f, -9f, -9f });
        path("cobble", new[] { 13f, -0.5f, 13.6f, 2.2f });
        path("sand", new[] { 7f, 0f, 8f, -6f, 9.5f, -11f });
        path("cobble", new[] { 19f, 0f, 19.5f, -6.5f, 21f, -6.6f });

        // North side of the promenade, facing south onto it
        P("resort_hotel", -5.5f, 4.4f, 180f, "lagoon", "classic", 3);
        P("ice_cream", -1.2f, 4.6f, 180f, "bubblegum", "classic", 2);
        P("noodle_bar", 6f, 3.6f, 180f, "sunset", "tiki", 2);
        P("bean_cafe", 9.4f, 3.6f, 180f, "terracotta", "classic", 2);
        P("landing_pad", 14f, 4.9f, 180f, "coral", "rocket");
        P("nightclub", 19.5f, 4.1f, 180f, "synthwave", "neon", 3);
        P("holo_arcade", 23.6f, 3.6f, 180f, "arcade", "neon", 2);
        P("pod_hotel", -1f, 8f, 180f, "moonbase", "rocket", 2);

        // South side of the promenade, facing north onto it
        P("lagoon_pool", -5.6f, -4.6f, 0f, "lagoon", "tiki", 2);
        P("beach_bar", -1.4f, -4.1f, 0f, "sunset", "tiki", 2);
        P("burger_shack", 2.6f, -3.8f, 0f, "coral", "classic", 2);
        P("souvenir_stand", 5.2f, -3.4f, 0f, "lemon", "classic");
        P("dance_floor", 11.4f, -4.6f, 0f, "synthwave", "neon", 2);
        P("spin_o_tron", 15.6f, -4.6f, 0f, "bubblegum", "classic", 2);
        P("surf_shop", 22.4f, -3.6f, 0f, "nautical", "tiki");

        // Back row towards the south coast
        P("wave_pool", 3.4f, -9.2f, 0f, "lagoon", "classic", 2);
        P("drop_tower", 11.5f, -9.6f, 0f, "laser", "neon");
        P("ferris_wheel", 15.8f, -9.6f, 0f, "coral", "classic", 2);
        P("star_port", 23.5f, -9.8f, 300f, "moonbase", "rocket");
        P("zen_spa", 25.5f, 4.5f, 230f, "mint", "aurora", 2);

        // Beach houses along the west shore and villas out on the water
        P("beach_bungalow", -8.6f, -6.6f, 90f, "coral", "tiki", 2);
        P("beach_bungalow", -9.2f, -9.6f, 70f, "lagoon", "tiki", 1);
        P("beach_bungalow", -9.8f, 3.6f, 120f, "sunset", "tiki", 3);
        P("overwater_villas", -14.5f, -1f, 90f, "nautical", "tiki", 2);
        P("luxury_tower", -4.6f, -10f, 20f, "nautical", "crystal", 3);

        // Landscaping and decoration along the promenade
        for (float x = -7.5f; x <= 25f; x += 3.1f)
        {
            if (x > -0.5f && x < 4.5f) continue; // the lagoon
            D("palm_tree", x, 1.95f + 0.15f * Mathf.Sin(x), 0f);
            D(((int)(x / 3.1f) & 1) == 0 ? "street_lamp" : "tiki_torch", x + 1.5f, -2.05f);
        }
        D("fountain_grand", 9.6f, 0.4f + 1.5f);
        D("welcome_arch", 13.4f, 1.6f, 0f);
        D("flower_bed", -3f, 2.6f); D("flower_bed", 5f, 1.9f); D("flower_bed", 17f, 1.9f);
        D("parasol_set", -10.6f, -2.5f, 30f); D("parasol_set", -11f, -5f, -20f); D("parasol_set", -11.4f, 0f, 10f); D("parasol_set", -12f, -7.4f, 0f);
        D("sandcastle", -10.4f, -3.8f); D("statue_flamingo", 7.4f, -2.6f); D("neon_palm", 17.6f, 2.2f); D("neon_heart", 21.8f, 2.1f);
        D("bench", 10.8f, 2.1f, 180f); D("bench", -6.8f, 1.9f, 180f); D("topiary_ball", 3f, 6.5f); D("topiary_dino", 5f, 6.4f, 200f);
        D("koi_pond", 8f, 7f); D("blossom_tree", 2f, 7.8f); D("blossom_tree", 11f, 7.2f); D("hedge", 17f, 7f, 90f);
        D("picnic_table", -3f, 7.4f, 20f); D("flag_pole", 16.6f, 7.4f); D("clock_tower", 7.8f, -6.4f);
        D("palm_tree", -8.4f, -1.8f); D("palm_tree", -12.6f, -4.2f); D("palm_tree", -7.6f, -11.4f); D("palm_tree", 0.6f, -6.8f);
    }

    /// <summary>Model-space height of each vertex of a merged mesh (what Lit.shader sees as v.vertex.y).</summary>
    static readonly Dictionary<MeshData, List<float>> LocalHeights = new Dictionary<MeshData, List<float>>();

    static void AppendXf(MeshData dst, MeshData src, Vector3 offset, Vector3 right, Vector3 up, Vector3 fwd, Vector3 pos, float scale)
    {
        int b = dst.V.Count;
        if (!LocalHeights.TryGetValue(dst, out List<float> heights)) LocalHeights[dst] = heights = new List<float>();
        for (int i = 0; i < src.V.Count; i++)
        {
            Vector3 l = (src.V[i] + offset) * scale, n = src.N[i];
            heights.Add(l.y);
            dst.V.Add(pos + right * l.x + up * l.y + fwd * l.z);
            dst.N.Add((right * n.x + up * n.y + fwd * n.z).normalized);
            dst.C.Add(src.C[i]); dst.UV.Add(src.UV[i]);
        }
        for (int i = 0; i < src.T.Count; i++) dst.T.Add(src.T[i] + b);
    }

    static readonly Color32[] Clothes =
    {
        new Color32(255, 127, 102, 255), new Color32(255, 201, 74, 255), new Color32(46, 196, 182, 255), new Color32(155, 109, 222, 255),
        new Color32(255, 143, 177, 255), new Color32(84, 140, 232, 255), new Color32(247, 243, 234, 255), new Color32(134, 199, 92, 255)
    };

    /// <summary>A simple stand-in figure per guest, posed roughly as the crowd shader would pose it.</summary>
    static void AppendGuest(MeshData dst, ResortSim sim, int i)
    {
        TouristSim t = sim.Tourists;
        float R = sim.World.Radius;
        SpeciesDef sp = sim.Data.Species.Length > 0 ? sim.Data.Species[t.Species[i]] : null;
        uint seed = t.Seed[i];
        Color32 skin = sp != null && sp.colors != null && sp.colors.Length > 0 ? Palette.Hex(sp.colors[seed % (uint)sp.colors.Length]) : new Color32(242, 200, 160, 255);
        Color32 cloth = Clothes[(seed >> 5) % (uint)Clothes.Length];
        if ((t.Flags[i] & TFlag.Vip) != 0) cloth = new Color32(255, 215, 0, 255);
        skin.a = 0; cloth.a = 0;
        float s = (sp != null ? sp.scale : 1f) * 1.25f; // slightly enlarged so figures read at preview resolution
        Vector3 up = t.Pos[i];
        Vector3 fwd = t.Heading[i] - up * Vector3.Dot(t.Heading[i], up);
        fwd = fwd.sqrMagnitude > 1e-8f ? fwd.normalized : SphereMath.Forward(up, 0f);
        Vector3 right = Vector3.Cross(up, fwd);
        byte anim = t.Anim[i];
        float ground = anim == TAnim.Swim ? -0.13f * s : Mathf.Max(0f, sim.Terrain.SampleHeight(up, t.Node[i]));
        if (anim == TAnim.Swim) ground = Mathf.Max(ground, -0.13f * s);
        Vector3 pos = up * (R + ground + (anim == TAnim.Cheer ? 0.05f : 0f));
        if (anim == TAnim.Sleep || anim == TAnim.Relax)
        {
            // Lying down / reclining: rotate the body forward.
            float k = anim == TAnim.Sleep ? 1f : 0.6f;
            Vector3 newUp = (up * (1f - k) + fwd * k).normalized;
            fwd = Vector3.Cross(right, newUp).normalized; up = newUp;
            pos += t.Pos[i] * 0.04f;
        }
        var body = new MeshKit.Xf { rot = new Mat3 { c0 = right, c1 = up, c2 = fwd }, uv = Vector2.zero };
        string shape = sp != null ? sp.body : "human";
        float h = 0.22f * s;
        var m = new MeshData();
        switch (shape)
        {
            case "blob":
            case "slug":
                body.color = skin; body.pos = Vector3.zero; body.scale = new Vector3(0.15f * s, h * 0.75f, 0.15f * s); MeshKit.Sphere(m, body, 8, false);
                break;
            case "floaty":
                body.color = skin; body.pos = new Vector3(0, h * 0.35f, 0); body.scale = new Vector3(0.13f * s, h * 0.6f, 0.13f * s); MeshKit.Sphere(m, body, 8, false);
                break;
            case "bot":
                body.color = cloth; body.pos = Vector3.zero; body.scale = new Vector3(0.11f * s, h * 0.62f, 0.09f * s); MeshKit.Box(m, body, 0f);
                body.color = skin; body.pos = new Vector3(0, h * 0.62f, 0); body.scale = new Vector3(0.1f * s, h * 0.38f, 0.1f * s); MeshKit.Box(m, body, 0f);
                break;
            default:
                float tall = shape == "tall" ? 1.35f : 1f;
                body.color = cloth; body.pos = Vector3.zero; body.scale = new Vector3(0.09f * s, h * 0.66f * tall, 0.09f * s); MeshKit.Cylinder(m, body, 6, 0.15f);
                body.color = skin; body.pos = new Vector3(0, h * 0.64f * tall, 0); body.scale = new Vector3(0.085f * s, 0.085f * s, 0.085f * s); MeshKit.Sphere(m, body, 6, false);
                break;
        }
        AppendXf(dst, m, Vector3.zero, Vector3.right, Vector3.up, Vector3.forward, pos, 1f);
    }

    /// <summary>The spot with the most gently sloping dry land around it, with sea in sight for the beach side.</summary>
    static Vector3 FindSceneSite(ResortSim sim)
    {
        PlanetTerrain t = sim.Terrain; GeoGrid g = t.Grid;
        var near = new List<int>(); var far = new List<int>();
        int best = -1; float bestScore = float.NegativeInfinity;
        for (int v = 0; v < g.VertexCount; v += 7)
        {
            float h = t.Height[v];
            if (h < 0.15f || h > 0.8f || Mathf.Abs(g.Verts[v].y) > 0.6f) continue;
            g.Within(g.Verts[v], 15f / t.Radius, near, v);
            int good = 0;
            foreach (int u in near) if (t.Height[u] > 0.08f && t.Height[u] < 1.1f && t.Slope(u) < 0.2f) good++;
            float frac = good / (float)near.Count;
            g.Within(g.Verts[v], 24f / t.Radius, far, v);
            int sea = 0; foreach (int u in far) if (t.Height[u] < -0.1f) sea++;
            float seaFrac = sea / (float)far.Count;
            float score = frac * 2f - Mathf.Abs(seaFrac - 0.3f) * 1.5f;
            if (score > bestScore) { bestScore = score; best = v; }
        }
        if (best < 0) return sim.StartSite;
        Console.WriteLine($"scene site: latitude {Mathf.Asin(Mathf.Abs(g.Verts[best].y)) * Mathf.Rad2Deg:F0} degrees, height {t.Height[best]:F2}");
        return g.Verts[best];
    }

    static void PrintMap(ResortSim sim, SiteFrame f)
    {
        Console.WriteLine("site map (x east -26..26 left→right, z north 20..-14 top→bottom): ~ deep  - shallow  . beach  , low  o mid  ^ high");
        for (float z = 20f; z >= -14f; z -= 2f)
        {
            var line = new StringBuilder($"{z,4} ");
            for (float x = -26f; x <= 26f; x += 1.3f)
            {
                float h = sim.Terrain.SampleHeight(f.Dir(x, z));
                line.Append(h < PlanetTerrain.DeepWater ? '~' : h < 0f ? '-' : h < PlanetTerrain.BeachTop ? '.' : h < 0.9f ? ',' : h < 2f ? 'o' : '^');
            }
            Console.WriteLine(line);
        }
    }
}
