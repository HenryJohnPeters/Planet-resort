// Off-engine exporter: builds every procedural model and planet with the real Core code and writes
// compact JSON for Tools/Preview/render.mjs. Also validates the content files (colours, icons, ids,
// budgets, footprints, vegetation rules) and prints violations.
//
//   dotnet run --project Tools/Preview/Exporter --artifacts-path <dir> -- [--planets all|none|id,id] [--check]
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using PlanetResort.Core;

static partial class Program
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static int violations;

    static int Main(string[] args)
    {
        string root = FindRoot();
        string dataDir = Path.Combine(root, "Assets", "PlanetResort", "Resources", "Data");
        string outDir = Path.Combine(root, "Tools", "Preview", "out", "data");
        string planets = "all", variantId = null, themeId = null, variantsOf = null, themesOf = null;
        string sceneId = null;
        int level = 1; bool checkOnly = false;
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i]; string next = i + 1 < args.Length ? args[i + 1] : null;
            if (a == "--planets") { planets = next; i++; }
            else if (a == "--variant") { variantId = next; i++; }
            else if (a == "--theme") { themeId = next; i++; }
            else if (a == "--level") { level = int.Parse(next, Inv); i++; }
            else if (a == "--variants-of") { variantsOf = next; i++; }
            else if (a == "--themes-of") { themesOf = next; i++; }
            else if (a == "--data") { dataDir = next; i++; }
            else if (a == "--out") { outDir = next; i++; }
            else if (a == "--check") checkOnly = true;
            else if (a == "--scene") { sceneId = next; i++; }
        }

        var fileOf = new Dictionary<string, string>();
        GameData data;
        try
        {
            data = GameData.Load(name =>
            {
                string path = Path.Combine(dataDir, name + ".json");
                return File.Exists(path) ? File.ReadAllText(path) : null;
            });
        }
        catch (Exception e) { Console.WriteLine("[FAIL] content does not parse: " + e.Message); return 2; }

        // Remember which file each building came from (for the sheet grouping) and catch duplicate ids.
        var seen = new HashSet<string>();
        foreach (string f in GameData.BuildingFiles)
        {
            string path = Path.Combine(dataDir, f + ".json");
            if (!File.Exists(path)) continue;
            var file = JsonUtility.FromJson<BuildingFile>(File.ReadAllText(path));
            if (file?.buildings == null) continue;
            foreach (BuildingDef b in file.buildings)
            {
                if (string.IsNullOrEmpty(b.id)) { Bad($"{f}.json: building without id"); continue; }
                if (!seen.Add(b.id)) Bad($"{f}.json: duplicate id '{b.id}'");
                fileOf[b.id] = f;
            }
        }

        if (sceneId != null) { Directory.CreateDirectory(outDir); return ExportScene(data, sceneId, outDir); }

        SelfTestPrimitives();
        Validate(data, dataDir, fileOf);
        if (checkOnly) { Console.WriteLine(violations == 0 ? "content OK" : $"{violations} violation(s)"); return violations == 0 ? 0 : 1; }

        Directory.CreateDirectory(outDir);
        VariantDef variant = variantId != null ? data.Find(data.Variants, v => v.id == variantId) : (data.Variants.Length > 0 ? data.Variants[0] : null);
        ThemeDef theme = themeId != null ? data.Find(data.Themes, t => t.id == themeId) : (data.Themes.Length > 0 ? data.Themes[0] : null);

        // ---- models.json ----
        var sb = new StringBuilder(1 << 22);
        sb.Append("{\"variant\":").Append(Str(variant?.id)).Append(",\"theme\":").Append(Str(theme?.id)).Append(",\"level\":").Append(level);
        sb.Append(",\"variants\":[").Append(string.Join(",", data.Variants.Select(v => "{\"id\":" + Str(v.id) + ",\"name\":" + Str(v.name) + "}"))).Append(']');
        sb.Append(",\"themes\":[").Append(string.Join(",", data.Themes.Select(v => "{\"id\":" + Str(v.id) + ",\"name\":" + Str(v.name) + "}"))).Append(']');
        sb.Append(",\"entries\":[");
        bool first = true;
        void Entry(string group, string key, string label, BuildingDef def, ModelData model)
        {
            if (!first) sb.Append(','); first = false;
            MeshData merged = Merge(model);
            sb.Append("{\"group\":").Append(Str(group)).Append(",\"key\":").Append(Str(key)).Append(",\"label\":").Append(Str(label));
            sb.Append(",\"id\":").Append(Str(def.id)).Append(",\"cat\":").Append(Str(def.cat)).Append(",\"shape\":").Append(Str(def.shape));
            sb.Append(",\"w\":").Append(F(def.w)).Append(",\"d\":").Append(F(def.IsCircle ? def.w : def.d)).Append(",\"height\":").Append(F(model.height));
            sb.Append(",\"tris\":").Append(merged.TriangleCount).Append(",\"mesh\":");
            WriteMesh(sb, merged);
            sb.Append('}');
        }

        foreach (BuildingDef b in data.Buildings)
        {
            string file = fileOf.TryGetValue(b.id, out string ff) ? ff : "buildings";
            Entry(file, b.id, b.id, b, ModelBuilder.Build(b, variant, theme, level));
        }
        // Upgraded look for everything that gains parts.
        foreach (BuildingDef b in data.Buildings)
        {
            int max = b.parts.Length == 0 ? 0 : b.parts.Max(p => p.lvl);
            if (max <= 1) continue;
            for (int l = 1; l <= max; l++) Entry("levels", b.id + "@" + l, b.id + "  L" + l, b, ModelBuilder.Build(b, variant, theme, l));
        }
        foreach (string id in Split(variantsOf ?? "beach_bungalow"))
        {
            BuildingDef b = data.Building(id); if (b == null) { Console.WriteLine($"[warn] --variants-of: unknown building '{id}'"); continue; }
            foreach (VariantDef v in data.Variants) Entry("variants:" + id, id + "/" + v.id, v.id + " — " + v.name, b, ModelBuilder.Build(b, v, theme, level));
        }
        foreach (string id in Split(themesOf ?? "beach_bungalow"))
        {
            BuildingDef b = data.Building(id); if (b == null) { Console.WriteLine($"[warn] --themes-of: unknown building '{id}'"); continue; }
            foreach (ThemeDef t in data.Themes) Entry("themes:" + id, id + "/" + t.id, t.id + " — " + t.name, b, ModelBuilder.Build(b, variant, t, level));
        }
        foreach (ShipDef s in data.Ships)
        {
            var fake = new BuildingDef { id = s.id, name = s.name, cat = "deco", tint = false, shape = "circle", w = 0f, parts = Scaled(s.parts, s.scale) };
            ModelData m = ModelBuilder.Build(fake, null, null, 3);
            m.mesh.Bounds(out Vector3 mn, out Vector3 mx);
            fake.w = Mathf.Max(mx.x - mn.x, mx.z - mn.z);
            Entry("ships", s.id, s.id + " (" + s.seats + " seats)", fake, m);
        }
        sb.Append("]}");
        File.WriteAllText(Path.Combine(outDir, "models.json"), sb.ToString());
        Console.WriteLine($"models.json: {data.Buildings.Length} buildings, {data.Ships.Length} ships ({sb.Length / 1024} KB)");

        // ---- planets ----
        var planetIds = new List<string>();
        foreach (PlanetDef p in data.Planets)
        {
            if (planets == "none") break;
            if (planets != "all" && !Split(planets).Contains(p.id)) continue;
            ExportPlanet(data, p, outDir);
            planetIds.Add(p.id);
        }
        File.WriteAllText(Path.Combine(outDir, "index.json"),
            "{\"planets\":[" + string.Join(",", data.Planets.Select(p => Str(p.id))) + "],\"exported\":[" + string.Join(",", planetIds.Select(Str)) + "]}");

        Console.WriteLine(violations == 0 ? "content OK" : $"{violations} violation(s) — see above");
        return 0;
    }

    static string FindRoot()
    {
        string dir = Directory.GetCurrentDirectory();
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < 12 && dir != null; i++)
            {
                if (Directory.Exists(Path.Combine(dir, "Assets", "PlanetResort", "Resources", "Data"))) return dir;
                dir = Path.GetDirectoryName(dir);
            }
            dir = AppDomain.CurrentDomain.BaseDirectory;
        }
        throw new DirectoryNotFoundException("Run from inside the repository (could not find Assets/PlanetResort/Resources/Data).");
    }

    static string[] Split(string s) => string.IsNullOrEmpty(s) ? new string[0] : s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    static PartDef[] Scaled(PartDef[] parts, float scale)
    {
        if (parts == null) return new PartDef[0];
        if (scale <= 0f || Mathf.Abs(scale - 1f) < 1e-4f) return parts;
        // Ships carry a uniform scale applied by the engine at draw time; bake it for the preview.
        var list = new List<PartDef>();
        foreach (PartDef p in parts)
        {
            var q = (PartDef)typeof(PartDef).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(p, null);
            if (p.p != null) q.p = p.p.Select(v => v * scale).ToArray();
            if (p.sc != null) q.sc = p.sc.Select(v => v * scale).ToArray();
            if (p.pv != null) q.pv = p.pv.Select(v => v * scale).ToArray();
            list.Add(q);
        }
        return list.ToArray();
    }

    static MeshData Merge(ModelData model)
    {
        var m = new MeshData();
        m.Append(model.mesh, Vector3.zero);
        foreach (AnimPart a in model.anims) m.Append(a.mesh, a.pivot);
        return m;
    }

    // ------------------------------------------------------------------ planets

    static void ExportPlanet(GameData data, PlanetDef def, string outDir, PlanetTerrain terrainIn = null, Vegetation vegIn = null,
        string fileName = null, Vector3? startIn = null, Action<StringBuilder> extra = null)
    {
        var terrain = terrainIn ?? new PlanetTerrain(def);
        var veg = vegIn ?? new Vegetation(terrain, data);
        GeoGrid g = terrain.Grid;

        var all = new MeshData(); var chunk = new MeshData();
        for (int c = 0; c < GeoGrid.ChunkCount; c++) { TerrainMesher.BuildChunk(terrain, c, chunk); all.Append(chunk, Vector3.zero); }
        var ocean = new MeshData();
        TerrainMesher.BuildOcean(terrain, ocean);

        // Stats (grid vertices are near-uniform on the sphere, so counts ≈ area).
        int n = g.VertexCount; int land = 0, flatCoast = 0, flat = 0; var biome = new int[Biome.Count];
        float maxH = 0f;
        for (int v = 0; v < n; v++)
        {
            float h = terrain.Height[v];
            biome[terrain.Biomes[v]]++;
            if (h > 0f) { land++; if (terrain.Slope(v) < 0.2f) flat++; if (h < 0.9f && terrain.Slope(v) < 0.15f) flatCoast++; }
            if (h > maxH) maxH = h;
        }
        var vegCount = new int[veg.Defs.Count]; int vegTotal = 0; long vegTris = 0;
        var vegModels = veg.Defs.Select(d => Merge(ModelBuilder.Build(d, null, null, 1))).ToList();
        for (int v = 0; v < n; v++) if (veg.Visible(v)) { vegCount[veg.Item[v]]++; vegTotal++; vegTris += vegModels[veg.Item[v]].TriangleCount; }

        Vector3 start = startIn ?? terrain.FindStartSite();
        // How much buildable land surrounds the start site (within 12 units)?
        var near = new List<int>(); g.Within(start, 12f / terrain.Radius, near);
        int nearFlat = near.Count(v => terrain.Height[v] > 0.05f && terrain.Height[v] < 1.2f && terrain.Slope(v) < 0.2f);

        var sb = new StringBuilder(1 << 23);
        sb.Append("{\"id\":").Append(Str(def.id)).Append(",\"name\":").Append(Str(def.name)).Append(",\"radius\":").Append(F(terrain.Radius));
        sb.Append(",\"colors\":{");
        string[] names = { "water", "waterDeep", "foam", "atmosphere", "skyDay", "skyNight", "sun", "cloud", "deep", "shallow" };
        string[] vals = { def.water, def.waterDeep, def.foam, def.atmosphere, def.skyDay, def.skyNight, def.sun, def.cloud, def.deep, def.shallow };
        sb.Append(string.Join(",", names.Select((nm, i) => Str(nm) + ":" + Str(vals[i]))));
        sb.Append("},\"start\":[").Append(F(start.x)).Append(',').Append(F(start.y)).Append(',').Append(F(start.z)).Append(']');
        sb.Append(",\"stats\":{\"land\":").Append(F(100f * land / n)).Append(",\"maxHeight\":").Append(F(maxH)).Append(",\"veg\":").Append(vegTotal).Append('}');
        sb.Append(",\"terrain\":"); WriteMesh(sb, all, 3);
        sb.Append(",\"ocean\":"); WriteMesh(sb, ocean, 3);
        sb.Append(",\"vegDefs\":[");
        for (int i = 0; i < veg.Defs.Count; i++) { if (i > 0) sb.Append(','); sb.Append("{\"id\":").Append(Str(veg.Defs[i].id)).Append(",\"mesh\":"); WriteMesh(sb, vegModels[i]); sb.Append('}'); }
        // Instances: def index + 3x4 local→world matrix (columns right, up, forward, position), Unity space.
        sb.Append("],\"veg\":[");
        bool first = true;
        for (int v = 0; v < n; v++)
        {
            if (!veg.Visible(v)) continue;
            Vector3 up = veg.Dir[v];
            Vector3 fwd = SphereMath.Forward(up, veg.Yaw[v]);
            Vector3 right = Vector3.Cross(up, fwd);
            float s = veg.Scale[v];
            Vector3 pos = up * (terrain.Radius + terrain.WalkHeight(up, v));
            if (!first) sb.Append(','); first = false;
            sb.Append(veg.Item[v]);
            foreach (Vector3 c in new[] { right * s, up * s, fwd * s, pos }) sb.Append(',').Append(F(c.x)).Append(',').Append(F(c.y)).Append(',').Append(F(c.z));
        }
        sb.Append(']');
        extra?.Invoke(sb);
        sb.Append('}');
        File.WriteAllText(Path.Combine(outDir, fileName ?? "planet_" + def.id + ".json"), sb.ToString());

        Console.WriteLine($"planet {def.id}: land {100f * land / n:F1}%  flat land {100f * flat / n:F1}%  flat coastal {100f * flatCoast / n:F1}%  max height {maxH:F1}  near-start buildable verts {nearFlat}/{near.Count}");
        Console.WriteLine("   biomes  " + string.Join("  ", Biome.Names.Select((nm, i) => $"{nm} {100f * biome[i] / n:F1}%")));
        Console.WriteLine($"   wild items {vegTotal} ({vegTris} tris if all drawn): " + string.Join(", ", veg.Defs.Select((d, i) => d.id + " " + vegCount[i])));
        if (land < n * 0.30f || land > n * 0.60f) Console.WriteLine($"   [warn] land fraction {100f * land / n:F1}% is outside the 30–60% comfort band");
    }

    // ------------------------------------------------------------------ validation

    static void Bad(string msg) { violations++; Console.WriteLine("[FAIL] " + msg); }
    static void Warn(string msg) { Console.WriteLine("[warn] " + msg); }

    static readonly HashSet<string> Shapes = new HashSet<string> { "box", "cyl", "cone", "disc", "sphere", "dome", "torus", "roof", "pyramid" };
    static readonly HashSet<string> Anims = new HashSet<string> { "spin", "bob", "pulse", "sway", "swing" };
    static readonly HashSet<string> Cats = new HashSet<string> { "port", "stay", "food", "pool", "spa", "shop", "night", "ride", "future", "deco", "nature", "landmark" };
    static readonly HashSet<string> Activities = new HashSet<string> { "eat", "swim", "dance", "sleep", "ride", "shop", "relax", "watch" };

    static void CheckParts(string owner, PartDef[] parts)
    {
        if (parts == null) return;
        // Animation groups: every member must agree on the pivot and the group needs exactly one driver.
        var groupPivot = new Dictionary<int, string>(); var groupAnim = new Dictionary<int, int>();
        for (int i = 0; i < parts.Length; i++)
        {
            PartDef p = parts[i];
            if (p == null || p.g == 0) continue;
            string pv = p.pv != null ? string.Join(",", p.pv.Select(F)) : null;
            if (!groupPivot.ContainsKey(p.g)) { groupPivot[p.g] = pv; groupAnim[p.g] = 0; if (pv == null) Warn($"{owner}: group {p.g} starts at part {i} without a pv (pivot falls back to that part's base)"); }
            else if (pv != null && groupPivot[p.g] != null && pv != groupPivot[p.g]) Bad($"{owner}: part {i} is in group {p.g} but names a different pivot [{pv}] vs [{groupPivot[p.g]}]");
            if (!string.IsNullOrEmpty(p.anim)) groupAnim[p.g]++;
        }
        foreach (var kv in groupAnim) if (kv.Value == 0) Bad($"{owner}: animation group {kv.Key} has no part with an anim");
        for (int i = 0; i < parts.Length; i++)
        {
            PartDef p = parts[i];
            if (p == null) { Bad($"{owner}: part {i} is null"); continue; }
            if (!Shapes.Contains(p.s ?? "")) Bad($"{owner}: part {i} has unknown shape '{p.s}'");
            if (!ModelBuilder.IsKnownColor(p.c)) Bad($"{owner}: part {i} has unknown colour '{p.c}'");
            else if (p.c[0] == '#' && !IsHex(p.c)) Bad($"{owner}: part {i} has malformed hex colour '{p.c}'");
            if (p.p == null || p.p.Length != 3) Bad($"{owner}: part {i} needs p:[x,y,z]");
            if (p.sc == null || p.sc.Length != 3) Bad($"{owner}: part {i} needs sc:[w,h,d]");
            else if (p.sc.Any(v => v <= 0f)) Bad($"{owner}: part {i} has a non-positive size");
            if (p.r != null && p.r.Length != 3) Bad($"{owner}: part {i} r must have 3 numbers");
            if (!string.IsNullOrEmpty(p.anim) && !Anims.Contains(p.anim)) Bad($"{owner}: part {i} has unknown anim '{p.anim}'");
            if (p.e < 0f || p.e > 1f) Bad($"{owner}: part {i} emissive {p.e} outside 0..1");
        }
    }

    /// <summary>UI text must be plain ASCII (the bundled font) and fit its label.</summary>
    static void Text(string owner, string what, string text, int max)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (text.Trim() != text) Bad($"{owner}: {what} has stray whitespace");
        foreach (char c in text) if (c < 32 || c >= 127) { Bad($"{owner}: {what} contains non-ASCII '{c}' (U+{(int)c:X4})"); break; }
        if (text.Length > max) Bad($"{owner}: {what} is {text.Length} characters (max {max}): {text}");
    }

    static bool IsHex(string s) => s != null && s.Length == 7 && s[0] == '#' && s.Skip(1).All(Uri.IsHexDigit);
    static void Hex(string owner, string field, string v, bool required = true)
    {
        if (string.IsNullOrEmpty(v)) { if (required) Bad($"{owner}: missing colour '{field}'"); return; }
        if (!IsHex(v)) Bad($"{owner}: colour '{field}' = '{v}' is not #RRGGBB");
    }

    static void Validate(GameData data, string dataDir, Dictionary<string, string> fileOf)
    {
        var icons = new HashSet<string>();
        string cp = Path.Combine(dataDir, "..", "Fonts", "MaterialIconsRound.codepoints.txt");
        if (File.Exists(cp)) foreach (string line in File.ReadAllLines(cp)) { string[] t = line.Split(' '); if (t.Length > 0 && t[0].Length > 0) icons.Add(t[0]); }
        else Warn("icon codepoints file not found; icons not checked");

        var wildIds = new HashSet<string>(data.Buildings.Where(b => b.wild).Select(b => b.id));
        foreach (BuildingDef b in data.Buildings)
        {
            string o = b.id;
            if (!Cats.Contains(b.cat ?? "")) Bad($"{o}: unknown cat '{b.cat}'");
            if (!b.wild) { Text(o, "name", b.name, 28); Text(o, "desc", b.desc, 160); }
            if (b.IsDeco && !b.wild && (b.capacity != 0 || b.staff != 0 || !string.IsNullOrEmpty(b.need))) Bad($"{o}: decorations take no guests, staff or need");
            if (string.IsNullOrEmpty(b.name)) Bad($"{o}: missing name");
            if (!b.wild)
            {
                if (string.IsNullOrEmpty(b.desc)) Bad($"{o}: missing desc");
                if (string.IsNullOrEmpty(b.icon)) Bad($"{o}: missing icon");
                else if (icons.Count > 0 && !icons.Contains(b.icon)) Bad($"{o}: icon '{b.icon}' is not a Material Icons name");
                if (b.cost <= 0) Bad($"{o}: cost must be > 0");
            }
            if (b.shape != "rect" && b.shape != "circle") Bad($"{o}: shape '{b.shape}'");
            if (b.parts.Length == 0) Bad($"{o}: no parts");
            CheckParts(o, b.parts);

            bool facility = !b.IsDeco && !b.wild && !b.IsPort;
            if (facility)
            {
                if (b.needIndex < 0) Bad($"{o}: need '{b.need}' is not one of food|fun|rest|relax|shop");
                if (!Activities.Contains(b.activity ?? "")) Bad($"{o}: activity '{b.activity}'");
                if (b.capacity <= 0) Bad($"{o}: capacity must be > 0");
                if (b.price <= 0) Bad($"{o}: price must be > 0");
            }
            if (b.IsPort && b.capacity <= 0) Bad($"{o}: a port needs capacity (largest ship it takes)");
            if (!string.IsNullOrEmpty(b.districtTheme) && data.Find(data.Themes, t => t.id == b.districtTheme) == null) Bad($"{o}: districtTheme '{b.districtTheme}' is not a theme");
            if (b.IsLocal)
            {
                PlanetDef home = data.Find(data.Planets, p => p.id == b.planet);
                if (home == null) Bad($"{o}: planet '{b.planet}' does not exist");
                if (b.wild) Bad($"{o}: wild scatter cannot be a local speciality");
                if (fileOf.TryGetValue(b.id, out string lf) && lf != "local") Bad($"{o}: local specialities belong in local.json, not {lf}.json");
            }
            else if (fileOf.TryGetValue(b.id, out string sf) && sf == "local") Bad($"{o}: local.json item without a planet");

            // Geometry budgets and footprint.
            ModelData model = ModelBuilder.Build(b, null, null, 3);
            int parts = b.parts.Length;
            MeshData m = new MeshData(); m.Append(model.mesh, Vector3.zero);
            int ownTris = 0;
            {
                // Triangles from authored parts only (exclude the automatic foundation skirt).
                var bare = new BuildingDef { id = b.id, cat = "deco", tint = b.tint, shape = b.shape, w = b.w, d = b.d, parts = b.parts };
                ModelData bm = ModelBuilder.Build(bare, null, null, 3);
                MeshData mm = Merge(bm); ownTris = mm.TriangleCount;
                mm.Bounds(out Vector3 mn, out Vector3 mx);
                const float tol = 0.011f;
                // Name the worst offending part so fixes are quick.
                string Worst()
                {
                    float worst = 0f; string who = "";
                    for (int i = 0; i < b.parts.Length; i++)
                    {
                        var one = new BuildingDef { id = b.id, cat = "deco", tint = b.tint, shape = b.shape, w = b.w, d = b.d, parts = new[] { b.parts[i] } };
                        MeshData pm = Merge(ModelBuilder.Build(one, null, null, 3));
                        float over = 0f;
                        foreach (Vector3 v in pm.V)
                            over = Mathf.Max(over, b.IsCircle ? Mathf.Sqrt(v.x * v.x + v.z * v.z) - b.w * 0.5f : Mathf.Max(Mathf.Abs(v.x) - b.HalfW, Mathf.Abs(v.z) - b.HalfD));
                        if (over > worst) { worst = over; who = $"part {i} ({b.parts[i].s} {b.parts[i].c} at [{string.Join(",", b.parts[i].p.Select(F))}]) by {over:F2}"; }
                    }
                    return who;
                }
                if (b.wild)
                {
                    // Wild scatter is never placed by the player; only keep it compact.
                    float r2 = 0f; foreach (Vector3 v in mm.V) r2 = Mathf.Max(r2, v.x * v.x + v.z * v.z);
                    if (Mathf.Sqrt(r2) > 0.7f) Bad($"{o}: wild item is {Mathf.Sqrt(r2) * 2f:F2} wide (keep under 1.4)");
                }
                else if (b.IsCircle)
                {
                    float r2 = 0f; foreach (Vector3 v in mm.V) r2 = Mathf.Max(r2, v.x * v.x + v.z * v.z);
                    float r = Mathf.Sqrt(r2);
                    if (r > b.w * 0.5f + tol) Bad($"{o}: geometry reaches radius {r:F2}, footprint radius is {b.w * 0.5f:F2} — {Worst()}");
                }
                else if (mn.x < -b.HalfW - tol || mx.x > b.HalfW + tol || mn.z < -b.HalfD - tol || mx.z > b.HalfD + tol)
                    Bad($"{o}: geometry x {mn.x:F2}..{mx.x:F2} z {mn.z:F2}..{mx.z:F2} leaves the footprint ±{b.HalfW:F2} × ±{b.HalfD:F2} — {Worst()}");
                float minY = b.wild ? -0.25f : (b.water ? -0.5f : -0.08f);
                if (mn.y < minY) Bad($"{o}: geometry dips to y={mn.y:F2}");
                if (mn.y > (b.water ? 0.09f : 0.03f)) Bad($"{o}: floats — lowest point is y={mn.y:F2}");
            }
            int maxParts = b.wild ? 5 : b.IsDeco ? 12 : 45, maxTris = b.wild ? 140 : b.IsDeco ? 350 : 1800;
            if (parts > maxParts) Bad($"{o}: {parts} parts (budget {maxParts})");
            if (ownTris > maxTris) Bad($"{o}: {ownTris} triangles (budget {maxTris})");
        }

        foreach (VariantDef v in data.Variants)
        {
            Text("variant " + v.id, "name", v.name, 28);
            Hex("variant " + v.id, "primary", v.primary); Hex("variant " + v.id, "secondary", v.secondary);
            Hex("variant " + v.id, "roof", v.roof); Hex("variant " + v.id, "accent", v.accent);
        }
        foreach (ThemeDef t in data.Themes)
        {
            string o = "theme " + t.id;
            Text(o, "name", t.name, 28); Text(o, "desc", t.desc, 160);
            Hex(o, "trim", t.trim, false); Hex(o, "wood", t.wood, false); Hex(o, "stone", t.stone, false);
            Hex(o, "metal", t.metal, false); Hex(o, "glass", t.glass, false); Hex(o, "light", t.light, false);
            CheckParts(o, t.ornaments);
            // Ornament y is in building heights: only "on the ground" (0) or "above the roof" (>= 1) work on every building.
            if (t.ornaments != null)
                for (int i = 0; i < t.ornaments.Length; i++)
                {
                    PartDef p = t.ornaments[i];
                    if (p?.p == null || p.p.Length < 3) continue;
                    if (p.p[1] != 0f && p.p[1] < 1f) Bad($"{o}: ornament {i} has y={p.p[1]} — y is scaled by the building height, use 0 (ground) or >= 1 (above the roof)");
                    if (Mathf.Abs(p.p[0]) > 1f || Mathf.Abs(p.p[2]) > 1f) Bad($"{o}: ornament {i} lies outside the normalised footprint");
                    else if (p.p[1] == 0f && p.p[0] * p.p[0] + p.p[2] * p.p[2] > 1.02f) Bad($"{o}: ground ornament {i} is outside a circular footprint (x²+z² > 1)");
                }
        }
        foreach (PathStyleDef p in data.Paths) { Text("path " + p.id, "name", p.name, 28); Hex("path " + p.id, "color", p.color); Hex("path " + p.id, "edge", p.edge); }
        foreach (ShipDef s in data.Ships)
        {
            CheckParts("ship " + s.id, s.parts);
            Text("ship " + s.id, "name", s.name, 28); Text("ship " + s.id, "desc", s.desc, 160);
            if (s.parts == null || s.parts.Length == 0) { Bad($"ship {s.id}: no parts"); continue; }
            var fake = new BuildingDef { id = s.id, cat = "deco", tint = false, parts = s.parts };
            MeshData m = Merge(ModelBuilder.Build(fake, null, null, 3));
            m.Bounds(out Vector3 mn, out Vector3 mx);
            float sc = s.scale > 0f ? s.scale : 1f;
            if (Mathf.Abs(mn.y) > 0.03f) Bad($"ship {s.id}: base should rest at y=0 (lowest point {mn.y:F2})");
            Console.WriteLine($"   ship {s.id}: {s.seats} seats, {(mx.x - mn.x) * sc:F2} × {(mx.y - mn.y) * sc:F2} × {(mx.z - mn.z) * sc:F2}, {m.TriangleCount} tris");
        }
        foreach (PlanetDef p in data.Planets)
        {
            string o = "planet " + p.id;
            Text(o, "name", p.name, 28); Text(o, "desc", p.desc, 200);
            foreach (var kv in new (string, string)[] { ("deep", p.deep), ("shallow", p.shallow), ("beach", p.beach), ("meadow", p.meadow), ("forest", p.forest), ("dry", p.dry), ("rock", p.rock), ("snow", p.snow), ("exotic", p.exotic),
                ("water", p.water), ("waterDeep", p.waterDeep), ("foam", p.foam), ("atmosphere", p.atmosphere), ("skyDay", p.skyDay), ("skyNight", p.skyNight), ("sun", p.sun), ("cloud", p.cloud) })
                Hex(o, kv.Item1, kv.Item2);
            if (p.vegetation == null || p.vegetation.Length == 0) Bad($"{o}: no vegetation rules");
            else foreach (VegRule r in p.vegetation)
            {
                if (Biome.Index(r.biome) < 0) Bad($"{o}: vegetation biome '{r.biome}'");
                if (r.items == null || r.items.Length == 0) Bad($"{o}: vegetation rule '{r.biome}' has no items");
                else foreach (string id in r.items) if (!wildIds.Contains(id)) Bad($"{o}: vegetation item '{id}' is not a wild item");
            }
        }

        // Summary by category.
        Console.WriteLine("catalogue: " + string.Join("  ", data.Buildings.GroupBy(b => b.wild ? "wild" : b.cat).Select(gr => gr.Key + " " + gr.Count())) +
            $"  | variants {data.Variants.Length}  themes {data.Themes.Length}  paths {data.Paths.Length}  planets {data.Planets.Length}  ships {data.Ships.Length}");
    }

    /// <summary>Every MeshKit primitive must be wound so Cross(b-a, c-a) agrees with its outward vertex normals.</summary>
    static void SelfTestPrimitives()
    {
        foreach (string shape in Shapes)
            foreach (float taper in new[] { 0f, 0.4f, 1f })
                foreach (int rotCase in new[] { 0, 1 })
                {
                    var m = new MeshData();
                    var x = new MeshKit.Xf { pos = new Vector3(0.3f, 0.1f, -0.2f), scale = rotCase == 0 ? Vector3.one : new Vector3(1.4f, 0.5f, 0.8f), rot = rotCase == 0 ? Mat3.Identity : Mat3.Euler(25f, 140f, -60f), color = new Color32(255, 255, 255, 255) };
                    MeshKit.Add(m, shape, x, taper, 0);
                    Vector3 centre = x.P(new Vector3(0f, 0.5f, 0f));
                    int badN = 0, badC = 0, tris = m.TriangleCount;
                    bool convex = shape != "torus";
                    for (int t = 0; t < m.T.Count; t += 3)
                    {
                        Vector3 a = m.V[m.T[t]], b = m.V[m.T[t + 1]], c = m.V[m.T[t + 2]];
                        Vector3 gn = Vector3.Cross(b - a, c - a);
                        if (gn.sqrMagnitude < 1e-12f) continue; // degenerate (pole) triangle
                        Vector3 vn = m.N[m.T[t]] + m.N[m.T[t + 1]] + m.N[m.T[t + 2]];
                        if (Vector3.Dot(gn, vn) <= 0f) badN++;
                        if (convex && Vector3.Dot(gn.normalized, ((a + b + c) / 3f - centre)) < -1e-4f) badC++;
                    }
                    if (badN > 0 || badC > 0) Bad($"MeshKit '{shape}' (taper {taper}, {(rotCase == 0 ? "identity" : "rotated+scaled")}): {badN}/{tris} triangles disagree with their vertex normals, {badC} face inward");
                }
    }

    // ------------------------------------------------------------------ JSON helpers

    static string F(float v) => Math.Round(v, 4).ToString("0.####", Inv);
    static string Str(string s)
    {
        if (s == null) return "null";
        var sb = new StringBuilder("\"");
        foreach (char c in s)
        {
            if (c == '"' || c == '\\') sb.Append('\\').Append(c);
            else if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
            else sb.Append(c);
        }
        return sb.Append('"').ToString();
    }

    static void WriteMesh(StringBuilder sb, MeshData m, int decimals = 4)
    {
        string fmt = decimals == 3 ? "0.###" : "0.####";
        sb.Append("{\"p\":[");
        for (int i = 0; i < m.V.Count; i++)
        {
            if (i > 0) sb.Append(',');
            Vector3 v = m.V[i];
            sb.Append(Math.Round(v.x, decimals).ToString(fmt, Inv)).Append(',').Append(Math.Round(v.y, decimals).ToString(fmt, Inv)).Append(',').Append(Math.Round(v.z, decimals).ToString(fmt, Inv));
        }
        sb.Append("],\"n\":[");
        for (int i = 0; i < m.N.Count; i++)
        {
            if (i > 0) sb.Append(',');
            Vector3 v = m.N[i];
            sb.Append(Math.Round(v.x, 3).ToString("0.###", Inv)).Append(',').Append(Math.Round(v.y, 3).ToString("0.###", Inv)).Append(',').Append(Math.Round(v.z, 3).ToString("0.###", Inv));
        }
        sb.Append("],\"c\":[");
        for (int i = 0; i < m.C.Count; i++)
        {
            if (i > 0) sb.Append(',');
            Color32 c = m.C[i];
            sb.Append(c.r).Append(',').Append(c.g).Append(',').Append(c.b).Append(',').Append(c.a);
        }
        sb.Append("],\"s\":[");
        for (int i = 0; i < m.UV.Count; i++) { if (i > 0) sb.Append(','); sb.Append(Math.Round(m.UV[i].x, 2).ToString("0.##", Inv)); }
        if (LocalHeights.TryGetValue(m, out List<float> heights) && heights.Count == m.V.Count)
        {
            sb.Append("],\"h\":[");
            for (int i = 0; i < heights.Count; i++) { if (i > 0) sb.Append(','); sb.Append(Math.Round(heights[i], 3).ToString("0.###", Inv)); }
        }
        sb.Append("],\"i\":[");
        for (int i = 0; i < m.T.Count; i++) { if (i > 0) sb.Append(','); sb.Append(m.T[i]); }
        sb.Append("]}");
    }
}
