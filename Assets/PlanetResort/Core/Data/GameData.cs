using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    public static class Need
    {
        public const int Food = 0, Fun = 1, Rest = 2, Relax = 3, Shop = 4, Count = 5;
        public static readonly string[] Names = { "food", "fun", "rest", "relax", "shop" };
        public static readonly string[] Labels = { "Food", "Fun", "Rest", "Relaxation", "Shopping" };
        public static int Index(string name) => Array.IndexOf(Names, name);
    }

    public static class Palette
    {
        public static Color32 Hex(string hex, Color32 fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            int i = hex[0] == '#' ? 1 : 0;
            if (hex.Length - i < 6) return fallback;
            try
            {
                byte r = Convert.ToByte(hex.Substring(i, 2), 16);
                byte g = Convert.ToByte(hex.Substring(i + 2, 2), 16);
                byte b = Convert.ToByte(hex.Substring(i + 4, 2), 16);
                return new Color32(r, g, b, 255);
            }
            catch (FormatException) { return fallback; }
        }

        public static Color32 Hex(string hex) => Hex(hex, new Color32(255, 0, 255, 255));

        public static Color32 Lerp(Color32 a, Color32 b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), (byte)(a.a + (b.a - a.a) * t));
        }

        public static Color32 Scale(Color32 c, float k)
        {
            return new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
        }
    }

    /// <summary>All static content, parsed once from JSON. The only place that knows the file layout.</summary>
    public sealed class GameData
    {
        public BuildingDef[] Buildings;
        public VariantDef[] Variants;
        public ThemeDef[] Themes;
        public PathStyleDef[] Paths;
        public PlanetDef[] Planets;
        public ClimateDef[] Climates;
        public SpeciesDef[] Species;
        public TraitDef[] Traits;
        public ThoughtDef[] Thoughts;
        public ReviewTemplate[] Reviews;
        public PackageDef[] Packages;
        public AdDef[] Ads;
        public ShipDef[] Ships;
        public LevelDef[] Levels;
        public ObjectiveDef[] Objectives;
        public EventDef[] Events;
        public RadioLine[] Radio;
        public StampDef[] Stamps;
        public DailyDef[] Daily;
        public AwardDef[] Awards;
        public string[] Rivals;
        public ChallengeDef[] Challenges;
        public PlanetGoals[] StarGoals;
        /// <summary>Number of authored colour schemes; Colour Studio slots follow them in <see cref="Variants"/>.</summary>
        public int AuthoredVariants { get; private set; }

        readonly Dictionary<string, BuildingDef> buildingById = new Dictionary<string, BuildingDef>();
        readonly Dictionary<string, int> thoughtById = new Dictionary<string, int>();
        readonly Dictionary<string, RadioLine> radioByKey = new Dictionary<string, RadioLine>();

        /// <summary>Names of the JSON documents under Resources/Data.</summary>
        public static readonly string[] BuildingFiles = { "buildings", "decorations", "nature", "local" };
        public const string StylesFile = "styles", PlanetsFile = "planets", PeopleFile = "people", EconomyFile = "economy", EventsFile = "events", ShipsFile = "ships", PassportFile = "passport", GoalsFile = "goals";

        /// <param name="read">Returns the JSON text for a document name, or null if missing.</param>
        public static GameData Load(Func<string, string> read)
        {
            var d = new GameData();
            var all = new List<BuildingDef>();
            foreach (string f in BuildingFiles)
            {
                string json = read(f);
                if (string.IsNullOrEmpty(json)) continue;
                var file = JsonUtility.FromJson<BuildingFile>(json);
                if (file != null && file.buildings != null) all.AddRange(file.buildings);
            }
            d.Buildings = all.ToArray();

            var styles = Parse<StyleFile>(read(StylesFile)) ?? new StyleFile();
            d.Variants = styles.variants ?? new VariantDef[0];
            d.Themes = styles.themes ?? new ThemeDef[0];
            d.Paths = styles.paths ?? new PathStyleDef[0];

            var planets = Parse<PlanetFile>(read(PlanetsFile)) ?? new PlanetFile();
            d.Planets = planets.planets ?? new PlanetDef[0];
            d.Climates = planets.climates ?? new ClimateDef[0];

            var people = Parse<PeopleFile>(read(PeopleFile)) ?? new PeopleFile();
            d.Species = people.species ?? new SpeciesDef[0];
            d.Traits = people.traits ?? new TraitDef[0];
            d.Thoughts = people.thoughts ?? new ThoughtDef[0];
            d.Reviews = people.reviews ?? new ReviewTemplate[0];

            var eco = Parse<EconomyFile>(read(EconomyFile)) ?? new EconomyFile();
            d.Packages = eco.packages ?? new PackageDef[0];
            d.Ads = eco.ads ?? new AdDef[0];
            d.Ships = (Parse<ShipFile>(read(ShipsFile)) ?? new ShipFile()).ships ?? new ShipDef[0];
            d.Levels = eco.levels ?? new LevelDef[0];
            d.Objectives = eco.objectives ?? new ObjectiveDef[0];

            var ev = Parse<EventFile>(read(EventsFile)) ?? new EventFile();
            d.Events = ev.events ?? new EventDef[0];
            d.Radio = ev.radio ?? new RadioLine[0];

            var passport = Parse<PassportFile>(read(PassportFile)) ?? new PassportFile();
            d.Stamps = passport.stamps ?? new StampDef[0];
            d.Daily = passport.daily ?? new DailyDef[0];

            var goals = Parse<GoalsFile>(read(GoalsFile)) ?? new GoalsFile();
            d.Awards = goals.awards ?? new AwardDef[0];
            d.Rivals = goals.rivals ?? new string[0];
            d.Challenges = goals.challenges ?? new ChallengeDef[0];
            d.StarGoals = goals.stars ?? new PlanetGoals[0];

            d.Index();
            return d;
        }

        static T Parse<T>(string json) where T : class => string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<T>(json);

        void Index()
        {
            for (int i = 0; i < Buildings.Length; i++)
            {
                BuildingDef b = Buildings[i];
                b.index = i;
                b.needIndex = Need.Index(b.need);
                if (b.w <= 0f) b.w = 2f;
                if (b.d <= 0f) b.d = b.w;
                if (b.unlock < 1) b.unlock = 1;
                if (b.parts == null) b.parts = new PartDef[0];
                buildingById[b.id] = b;
            }
            // A local special is sold only on the planets that list it; everything else is sold everywhere it is not absent.
            var homes = new Dictionary<string, List<string>>();
            foreach (PlanetDef p in Planets)
            {
                if (p == null || p.local == null) continue;
                foreach (string id in p.local)
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    if (!homes.TryGetValue(id, out List<string> list)) homes[id] = list = new List<string>();
                    if (!list.Contains(p.id)) list.Add(p.id);
                }
            }
            foreach (BuildingDef b in Buildings) b.localTo = homes.TryGetValue(b.id, out List<string> on) ? on.ToArray() : null;
            AuthoredVariants = Variants.Length;
            for (int i = 0; i < Thoughts.Length; i++) thoughtById[Thoughts[i].id] = i;
            foreach (RadioLine r in Radio) if (r != null && r.on != null) radioByKey[r.on] = r;
        }

        public BuildingDef Building(string id) => id != null && buildingById.TryGetValue(id, out BuildingDef b) ? b : null;
        public int ThoughtIndex(string id) => thoughtById.TryGetValue(id, out int i) ? i : -1;
        public RadioLine RadioFor(string key) => radioByKey.TryGetValue(key, out RadioLine r) ? r : null;
        /// <summary>A planet's star goals (empty if it has none).</summary>
        public ObjectiveDef[] GoalsFor(string planetId)
        {
            foreach (PlanetGoals g in StarGoals) if (g != null && g.planet == planetId && g.goals != null) return g.goals;
            return new ObjectiveDef[0];
        }

        public PlanetDef Planet(string id) { foreach (PlanetDef p in Planets) if (p.id == id) return p; return Planets.Length > 0 ? Planets[0] : null; }

        /// <summary>
        /// True when this planet's shop sells the item: it is not on the planet's absent list, and if it is a local
        /// special, this is one of its planets. Wild scatter is never sold. A null planet means "anywhere".
        /// </summary>
        public bool Sells(PlanetDef planet, BuildingDef d)
        {
            if (d == null || d.wild) return false;
            if (planet == null) return d.localTo == null;
            if (d.localTo != null && Array.IndexOf(d.localTo, planet.id) < 0) return false;
            return planet.absent == null || Array.IndexOf(planet.absent, d.id) < 0;
        }

        /// <summary>Names of the planets a local special is sold on, joined for a label ("Glacia Minor"); null if sold everywhere.</summary>
        public string LocalToNames(BuildingDef d)
        {
            if (d == null || d.localTo == null || d.localTo.Length == 0) return null;
            var names = new List<string>();
            foreach (string id in d.localTo) foreach (PlanetDef p in Planets) if (p.id == id) { names.Add(p.name); break; }
            return names.Count == 0 ? null : string.Join(" and ", names);
        }

        /// <summary>
        /// The planet's climate. A planet that names none (or names one that does not exist) gets one picked from its
        /// own numbers: ice caps reaching far down mean snow, a parched world with little rain means scorching, a wet one
        /// humid, anything else temperate. Never null.
        /// </summary>
        public ClimateDef ClimateFor(PlanetDef p)
        {
            if (p == null) return FindClimate("temperate") ?? DefaultClimate;
            ClimateDef named = FindClimate(p.climate);
            if (named != null) return named;
            string guess = p.snowLat < 0.6f ? "snowy" : p.rainChance <= 0.1f && p.dryness >= 0.45f ? "scorching" : p.rainChance >= 0.45f ? "humid" : "temperate";
            return FindClimate(guess) ?? FindClimate("temperate") ?? DefaultClimate;
        }

        public ClimateDef FindClimate(string id)
        {
            if (string.IsNullOrEmpty(id) || Climates == null) return null;
            foreach (ClimateDef c in Climates) if (c != null && c.id == id) return c;
            return null;
        }

        /// <summary>Used only when the content has no climates at all (minimal test data).</summary>
        static readonly ClimateDef DefaultClimate = new ClimateDef
        {
            id = "temperate", name = "Temperate", icon = "wb_cloudy", desc = "Sunshine and showers", temp = 20f, swing = 6f, precip = "rain"
        };
        public T Find<T>(T[] list, Func<T, bool> match) where T : class { foreach (T t in list) if (match(t)) return t; return null; }
        public int ThemeIndex(string id) { for (int i = 0; i < Themes.Length; i++) if (Themes[i].id == id) return i; return 0; }

        /// <summary>Index of a colour scheme by id, or -1.</summary>
        public int VariantIndex(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < Variants.Length; i++) if (Variants[i].id == id) return i;
            return -1;
        }

        /// <summary>Index of a theme by id, or -1 (unlike <see cref="ThemeIndex"/>, which falls back to the first).</summary>
        public int FindTheme(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < Themes.Length; i++) if (Themes[i].id == id) return i;
            return -1;
        }

        public StampDef Stamp(string id) { if (id != null) foreach (StampDef s in Stamps) if (s.id == id) return s; return null; }

        public const string CustomPrefix = "my";

        /// <summary>
        /// Appends the Colour Studio's slots after the authored colour schemes, once. Their colours are filled in
        /// from the player's career (<see cref="CustomScheme"/>); a slot nobody has designed yet stays hidden.
        /// Authored schemes keep their indices, so saves and the model cache are unaffected.
        /// </summary>
        public void InstallCustomVariants(int count)
        {
            int have = Variants.Length - AuthoredVariants;
            if (have >= count) return;
            var list = new List<VariantDef>(Variants);
            for (int i = have; i < count; i++)
            {
                list.Add(new VariantDef
                {
                    id = CustomPrefix + (i + 1), name = "My colours " + (i + 1), custom = true, slot = i,
                    primary = "#FFF7E8", secondary = "#5EC4C9", roof = "#FF7F66", accent = "#FFC94A"
                });
            }
            Variants = list.ToArray();
        }

        /// <summary>The colour scheme for a Colour Studio slot (null before <see cref="InstallCustomVariants"/>).</summary>
        public VariantDef CustomVariant(int slot)
        {
            int i = AuthoredVariants + slot;
            return slot >= 0 && i < Variants.Length ? Variants[i] : null;
        }

        public int CustomVariantIndex(int slot) => AuthoredVariants + slot;

        /// <summary>XP needed to reach a level (1-based). Extends past the authored table so progression never stalls.</summary>
        public int XpForLevel(int level)
        {
            if (level <= 1) return 0;
            int i = level - 2;
            if (i < Levels.Length) return Levels[i].xp;
            int last = Levels.Length > 0 ? Levels[Levels.Length - 1].xp : 1000;
            return last + (i - Levels.Length + 1) * Mathf.Max(2000, last / 4);
        }

        public int MaxAuthoredLevel => Levels.Length + 1;
    }
}
