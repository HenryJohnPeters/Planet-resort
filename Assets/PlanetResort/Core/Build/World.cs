using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>A building or decoration standing on the planet.</summary>
    public sealed class Placed
    {
        public int uid;
        public BuildingDef def;
        public Vector3 dir;
        public float yaw;
        public int variant, theme;
        public int level = 1;
        /// <summary>0 cheap, 1 fair, 2 premium.</summary>
        public int priceTier = 1;
        /// <summary>Terrain height the model's base sits at.</summary>
        public float baseHeight;
        public float scale = 1f;

        // Runtime state owned by the simulation.
        public int entranceNode = -1;
        public Vector3 entranceDir;
        public int occupants, booked, queue;
        public float cleanliness = 1f;
        public float incomeToday, incomeTotal;
        public int visitsToday, visitsTotal;
        public bool districtBonus;
        public float localAppeal;
        /// <summary>Most recent guest through the door (index + id), used to spark chance meetings.</summary>
        public int lastVisitor = -1, lastVisitorId;
        /// <summary>Seconds of celebrity buzz remaining after a VIP visit.</summary>
        public float buzz;

        public const int MaxLevel = 3;
        public int Capacity => def.capacity <= 0 ? 0 : Mathf.RoundToInt(def.capacity * (1f + 0.5f * (level - 1)));
        public int Price => Mathf.RoundToInt(def.price * PriceMultiplier(priceTier) * (1f + 0.2f * (level - 1)));
        public int UpgradeCost => level >= MaxLevel ? 0 : Mathf.RoundToInt(def.cost * (0.6f + 0.4f * level));
        public int SellValue => Mathf.RoundToInt(def.cost * 0.6f * (1f + 0.5f * (level - 1)));
        public bool Full => def.capacity > 0 && occupants >= Capacity;

        public static float PriceMultiplier(int tier) => tier <= 0 ? 0.7f : tier == 1 ? 1f : 1.45f;
        public static readonly string[] PriceNames = { "Cheap", "Fair", "Premium" };
    }

    /// <summary>
    /// Everything the player has built on one planet, plus the derived data the rest of the game reads:
    /// navigation costs, scenic appeal and per-need facility lists.
    /// </summary>
    public sealed class World
    {
        public readonly GameData Data;
        public readonly PlanetTerrain Terrain;
        public readonly NavGraph Nav;
        public readonly PathNetwork Paths;
        public readonly AppealGrid Appeal;
        public readonly Vegetation Vegetation;
        public readonly List<Placed> Items = new List<Placed>();
        public readonly List<Placed>[] ByNeed = new List<Placed>[Need.Count];
        public readonly List<Placed> Ports = new List<Placed>();
        public readonly List<Placed> Stays = new List<Placed>();
        public readonly Dictionary<string, int> CountByCat = new Dictionary<string, int>();
        public readonly Dictionary<string, int> CountById = new Dictionary<string, int>();
        public int DecoCount;
        /// <summary>Bumps whenever the set of buildings changes; cheap dirty check for dependants.</summary>
        public int Version;

        public event Action<Placed> Added, Removed, Changed;

        readonly Dictionary<int, Placed> byUid = new Dictionary<int, Placed>();
        int nextUid = 1;

        public float Radius => Terrain.Radius;

        public World(GameData data, PlanetTerrain terrain)
        {
            Data = data; Terrain = terrain;
            for (int i = 0; i < ByNeed.Length; i++) ByNeed[i] = new List<Placed>();
            Nav = new NavGraph(terrain);
            Paths = new PathNetwork(this);
            Appeal = new AppealGrid();
            Vegetation = new Vegetation(terrain, data);
        }

        public Placed Get(int uid) => byUid.TryGetValue(uid, out Placed p) ? p : null;

        public int CountOf(string cat) => CountByCat.TryGetValue(cat, out int c) ? c : 0;
        public int CountOfId(string id) => CountById.TryGetValue(id, out int c) ? c : 0;

        public Placed Add(BuildingDef def, Vector3 dir, float yaw, int variant, int theme, int level = 1, int uid = 0, float baseHeight = float.NaN)
        {
            var p = new Placed
            {
                uid = uid > 0 ? uid : nextUid, def = def, dir = dir.normalized, yaw = yaw, variant = variant, theme = theme, level = Mathf.Clamp(level, 1, Placed.MaxLevel)
            };
            nextUid = Mathf.Max(nextUid, p.uid) + 1;
            p.baseHeight = float.IsNaN(baseHeight) ? GroundHeightFor(def, p.dir) : baseHeight;
            Items.Add(p); byUid[p.uid] = p;
            Register(p, +1);
            Added?.Invoke(p);
            return p;
        }

        public bool Remove(int uid)
        {
            if (!byUid.TryGetValue(uid, out Placed p)) return false;
            Register(p, -1);
            Items.Remove(p); byUid.Remove(uid);
            Removed?.Invoke(p);
            return true;
        }

        public void Move(Placed p, Vector3 dir, float yaw, float baseHeight)
        {
            Register(p, -1);
            p.dir = dir.normalized; p.yaw = yaw; p.baseHeight = baseHeight;
            Register(p, +1);
            Changed?.Invoke(p);
        }

        /// <summary>Call after changing variant, theme, level or price so views and stats refresh.</summary>
        public void NotifyChanged(Placed p)
        {
            UpdateDistricts();
            Changed?.Invoke(p);
        }

        /// <summary>As <see cref="NotifyChanged(Placed)"/> for a batch, recomputing districts once.</summary>
        public void NotifyChanged(List<Placed> items)
        {
            if (items == null || items.Count == 0) return;
            UpdateDistricts();
            foreach (Placed p in items) Changed?.Invoke(p);
        }

        public float GroundHeightFor(BuildingDef def, Vector3 dir)
        {
            if (def.water) return 0f;
            return Mathf.Max(Terrain.SampleHeight(dir), def.IsDeco ? 0.02f : 0.1f);
        }

        void Register(Placed p, int sign)
        {
            BuildingDef d = p.def;
            CountByCat[d.cat] = CountOf(d.cat) + sign;
            CountById[d.id] = CountOfId(d.id) + sign;
            if (d.IsDeco) DecoCount += sign;
            if (sign > 0)
            {
                if (d.needIndex >= 0 && d.capacity > 0) ByNeed[d.needIndex].Add(p);
                if (d.IsPort) Ports.Add(p);
                if (d.IsStay) Stays.Add(p);
            }
            else
            {
                if (d.needIndex >= 0) ByNeed[d.needIndex].Remove(p);
                Ports.Remove(p); Stays.Remove(p);
            }
            Nav.ApplyFootprint(p, sign, Radius);
            if (sign > 0) Nav.AssignEntrance(p, Radius);
            Vegetation.Cover(p, sign, Radius);
            if (d.appeal != 0f) Appeal.Add(p.dir, d.appeal * sign);
            UpdateDistricts();
            Version++;
        }

        void UpdateDistricts()
        {
            foreach (Placed b in Items)
            {
                b.districtBonus = false;
                if (b.def.IsDeco) continue;
                ThemeDef theme = b.theme >= 0 && b.theme < Data.Themes.Length ? Data.Themes[b.theme] : null;
                if (theme == null) continue;
                foreach (Placed t in Items)
                {
                    if (t.def.district <= 0f || t.def.districtTheme != theme.id) continue;
                    if (SphereMath.Angle(t.dir, b.dir) * Radius <= t.def.district) { b.districtBonus = true; break; }
                }
            }
        }

        /// <summary>All items whose bounding circle comes within 'radius' surface units of dir.</summary>
        public void Query(Vector3 dir, float radius, List<Placed> results)
        {
            results.Clear();
            float R = Radius;
            for (int i = 0; i < Items.Count; i++)
            {
                Placed p = Items[i];
                float reach = (radius + p.def.BoundRadius) / R;
                if (Vector3.Dot(p.dir, dir) < Mathf.Cos(Mathf.Min(reach, Mathf.PI))) continue;
                results.Add(p);
            }
        }

        /// <summary>The item under a tapped point, preferring buildings over decorations and nearer centres.</summary>
        public Placed Pick(Vector3 dir, float slack = 0.25f)
        {
            Placed best = null; float bestScore = float.MaxValue;
            float R = Radius;
            for (int i = 0; i < Items.Count; i++)
            {
                Placed p = Items[i];
                if (Vector3.Dot(p.dir, dir) < 0.9f) continue;
                Vector2 l = SphereMath.ToLocal(p.dir, p.yaw, dir, R);
                bool inside = p.def.IsCircle
                    ? l.magnitude <= p.def.HalfW + slack
                    : Mathf.Abs(l.x) <= p.def.HalfW + slack && Mathf.Abs(l.y) <= p.def.HalfD + slack;
                if (!inside) continue;
                float score = l.magnitude + (p.def.IsDeco ? 0.5f : 0f);
                if (score < bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        public Vector3 EntrancePoint(Placed p) => SphereMath.Offset(p.dir, p.yaw, 0f, p.def.HalfD + 0.35f, Radius);
    }

    /// <summary>Coarse scenic-value map (642 cells). Decorations raise it; guests and nearby buildings read it.</summary>
    public sealed class AppealGrid
    {
        readonly GeoGrid grid = GeoGrid.Get(3);
        readonly float[] value;

        public AppealGrid() { value = new float[grid.VertexCount]; }

        public void Add(Vector3 dir, float amount)
        {
            int c = grid.Nearest(dir);
            value[c] += amount;
            int o = c * GeoGrid.MaxNeighbours;
            for (int i = 0; i < GeoGrid.MaxNeighbours; i++)
            {
                int nb = grid.Nb[o + i];
                if (nb >= 0) value[nb] += amount * 0.4f;
            }
        }

        /// <summary>Raw scenic score near dir. Around 10 is a nicely decorated area.</summary>
        public float Sample(Vector3 dir, int hint = -1) => value[grid.Nearest(dir, hint)];

        /// <summary>0..1 with diminishing returns, for happiness maths.</summary>
        public float Sample01(Vector3 dir) => 1f - Mathf.Exp(-Mathf.Max(0f, Sample(dir)) / 12f);
    }
}
