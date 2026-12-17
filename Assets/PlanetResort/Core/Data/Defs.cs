using System;
using UnityEngine;

namespace PlanetResort.Core
{
    // All game content is plain serialisable data loaded from JSON in Resources/Data. Field names are short
    // where the JSON is hand-authored in bulk (model parts). Missing JSON fields keep their defaults, and code
    // treats zero/null as "use default" so the data stays terse.

    /// <summary>One primitive of a procedural model.</summary>
    [Serializable]
    public class PartDef
    {
        /// <summary>box | cyl | cone | sphere | dome | torus | roof | disc</summary>
        public string s = "box";
        /// <summary>Centre of the part's base, local units (x right, y up, z forward).</summary>
        public float[] p;
        /// <summary>Size: full width, height, depth.</summary>
        public float[] sc;
        /// <summary>Euler rotation in degrees.</summary>
        public float[] r;
        /// <summary>Colour slot (primary, secondary, roof, accent, trim, glass, wood, stone, metal, white, dark, water, leaf, sand, light, glow) or #RRGGBB.</summary>
        public string c = "primary";
        /// <summary>0..1 how strongly this part lights up at night.</summary>
        public float e;
        /// <summary>0 = straight sides, 1 = tapers to a point (box becomes pyramid, cyl becomes cone).</summary>
        public float taper;
        /// <summary>Radial segments for round shapes; 0 picks a sensible low-poly default.</summary>
        public int n;
        /// <summary>spin | bob | pulse | sway | swing — animated parts are split into their own draw group.</summary>
        public string anim;
        public float[] ax;
        /// <summary>Degrees/second for spin, cycles/second otherwise.</summary>
        public float sp;
        /// <summary>Animation amplitude (units or degrees).</summary>
        public float amp;
        /// <summary>Only present from this upgrade level onward (0/1 = always).</summary>
        public int lvl;
        /// <summary>Vegetation wind sway weight 0..1.</summary>
        public float sway;
        /// <summary>Animation group: parts sharing a non-zero g move together, driven by the first part that names an anim.</summary>
        public int g;
        /// <summary>Pivot for the animation; defaults to the part's own base centre.</summary>
        public float[] pv;
    }

    [Serializable]
    public class BuildingDef
    {
        public string id, name, desc;
        /// <summary>port | stay | food | pool | spa | shop | night | ride | future | deco | nature | landmark</summary>
        public string cat;
        public string icon;
        public int cost;
        /// <summary>Running cost per in-game day.</summary>
        public int upkeep;
        /// <summary>Resort level required.</summary>
        public int unlock = 1;
        /// <summary>rect | circle</summary>
        public string shape = "rect";
        /// <summary>Footprint width (x) and depth (z); a circle uses w as its diameter.</summary>
        public float w = 2f, d = 2f;
        public int capacity;
        /// <summary>Seconds a guest spends here per visit.</summary>
        public float visit = 20f;
        /// <summary>Base price per visit (per night for accommodation).</summary>
        public int price;
        /// <summary>food | fun | rest | relax | shop — the need this building restores.</summary>
        public string need;
        public float satisfy = 60f;
        /// <summary>eat | swim | dance | sleep | ride | shop | relax | watch</summary>
        public string activity;
        /// <summary>Guests remain visible (on the dance floor, in the pool) instead of disappearing indoors.</summary>
        public bool show;
        /// <summary>Scenic value added to the surrounding area.</summary>
        public float appeal;
        public int staff;
        /// <summary>Floats on the sea instead of standing on land.</summary>
        public bool water;
        /// <summary>Comes alive after dark; guests prefer it at night.</summary>
        public bool night;
        /// <summary>Open-air: less attractive in the rain.</summary>
        public bool outdoor;
        /// <summary>Accepts colour schemes and themes.</summary>
        public bool tint = true;
        /// <summary>Natural scatter item, not shown in the build menu.</summary>
        public bool wild;
        /// <summary>District totem: radius (units) in which matching-theme buildings gain appeal.</summary>
        public float district;
        public string districtTheme;
        /// <summary>
        /// Where visible guests (<see cref="show"/>) stand, in local units: a rectangle [centreX, centreZ,
        /// halfWidth, halfDepth] or a ring [innerRadius, outerRadius] about the centre. Keeps them out of the
        /// bar counter, the screen and the statue. Omitted: most of the footprint (a ring for circles).
        /// </summary>
        public float[] stand;
        /// <summary>Local [x, z] point guests face while here (the screen, the DJ); omitted = any direction.</summary>
        public float[] look;
        public PartDef[] parts;

        [NonSerialized] public int index;
        [NonSerialized] public int needIndex = -1;
        [NonSerialized] public float modelHeight;
        /// <summary>Planet ids whose shop is the only place to buy this (a local special); null = sold everywhere.</summary>
        [NonSerialized] public string[] localTo;

        public bool IsCircle => shape == "circle";
        public bool IsDeco => cat == "deco" || cat == "nature";
        public bool IsPort => cat == "port";
        public bool IsStay => cat == "stay";
        public float HalfW => w * 0.5f;
        public float HalfD => IsCircle ? w * 0.5f : d * 0.5f;
        public float BoundRadius => IsCircle ? w * 0.5f : (float)Math.Sqrt(w * w + d * d) * 0.5f;

        /// <summary>A random standing spot for a visible guest, in local (x right, y forward) units.</summary>
        public Vector2 StandSpot(ref Rng rng)
        {
            float[] a = stand;
            if (a != null && a.Length >= 4)
                return new Vector2(a[0] + rng.Range(-1f, 1f) * a[2], a[1] + rng.Range(-1f, 1f) * a[3]);
            if (IsCircle || (a != null && a.Length >= 2))
            {
                float inner = a != null && a.Length >= 2 ? a[0] : HalfW * 0.25f;
                float outer = a != null && a.Length >= 2 ? a[1] : HalfW * 0.75f;
                // Uniform over the ring's area, not bunched at the middle.
                float r = (float)Math.Sqrt(rng.Range(inner * inner, outer * outer));
                float ang = rng.Range(0f, (float)Math.PI * 2f);
                return new Vector2((float)Math.Cos(ang) * r, (float)Math.Sin(ang) * r);
            }
            return new Vector2(rng.Range(-0.7f, 0.7f) * HalfW, rng.Range(-0.7f, 0.7f) * HalfD);
        }
    }

    /// <summary>A colour scheme a player can apply to any tintable building.</summary>
    [Serializable]
    public class VariantDef
    {
        public string id, name;
        public string primary, secondary, roof, accent;
        /// <summary>Optional cosmetic pack id; empty = free for everyone.</summary>
        public string pack;
        /// <summary>Optional Passport stamp id that unlocks this scheme; empty = no stamp needed.</summary>
        public string earn;
        /// <summary>A player-made scheme from the Colour Studio (one of the slots appended after the authored ones).</summary>
        [NonSerialized] public bool custom;
        /// <summary>Studio slot number (0-based) for custom schemes, -1 otherwise.</summary>
        [NonSerialized] public int slot = -1;
    }

    /// <summary>An architectural theme: re-skins shared material slots and adds ornaments scaled to the footprint.</summary>
    [Serializable]
    public class ThemeDef
    {
        public string id, name, desc;
        public int unlock = 1;
        /// <summary>Optional cosmetic pack id; empty = earned by levelling up.</summary>
        public string pack;
        /// <summary>Optional Passport stamp id that unlocks this theme (on top of the level).</summary>
        public string earn;
        public string trim, wood, stone, metal, glass, light;
        /// <summary>Ornament parts. p is in normalised footprint space: x,z in [-1,1], y in building heights.</summary>
        public PartDef[] ornaments;
    }

    [Serializable]
    public class SpeciesDef
    {
        public string id, name, plural, desc;
        /// <summary>Body tints picked per individual.</summary>
        public string[] colors;
        /// <summary>human | blob | tall | floaty | bot — selects the crowd mesh.</summary>
        public string body = "human";
        public float scale = 1f;
        public float speed = 1f;
        /// <summary>Preference multipliers for food, fun, rest, relax, shop.</summary>
        public float[] likes;
        public float wealth = 1f;
        public int unlock = 1;
        public string[] firstNames;
        public string[] lastNames;
        public string loves, hates; // building categories
    }

    [Serializable]
    public class TraitDef
    {
        public string id, name, desc;
        public float[] likes;
        public float patience = 1f, spend = 1f, social = 1f, cheer;
    }

    [Serializable]
    public class PackageDef
    {
        public string id, name, desc, icon;
        public int unlock = 1;
        /// <summary>Paid by each guest on arrival.</summary>
        public int fare;
        /// <summary>In-game days a guest stays.</summary>
        public float stay = 1.5f;
        public float wealth = 1f;
        public float demand = 1f;
        /// <summary>Weights per species id; unlisted species use weight 1.</summary>
        public string[] species;
        public float[] weights;
        public float[] needs; // multipliers on need decay: food, fun, rest, relax, shop
    }

    [Serializable]
    public class AdDef
    {
        public string id, name, desc, icon;
        public int unlock = 1;
        public int cost;
        /// <summary>In-game days the campaign runs.</summary>
        public float days = 1f;
        public float boost = 0.25f;
    }

    [Serializable]
    public class ShipDef
    {
        public string id, name, desc;
        public int unlock = 1;
        public int seats = 8;
        public float scale = 1f;
        public PartDef[] parts;
    }

    [Serializable]
    public class EventChoice
    {
        public string label, result;
        public int money;
        public float rep, happy;
        /// <summary>Chance the choice backfires and applies the alt outcome instead.</summary>
        public float risk;
        public string altResult;
        public int altMoney;
        public float altRep, altHappy;
    }

    [Serializable]
    public class EventDef
    {
        public string id, title, text, icon;
        /// <summary>choice | celebrity | wedding | escape | meteor | weather | inspector</summary>
        public string kind = "choice";
        public int unlock = 1;
        public float weight = 1f;
        /// <summary>Building category that must exist for the event to fire (optional).</summary>
        public string needsCat;
        public int minGuests;
        public float duration = 60f;
        public EventChoice[] choices;
        public string radio;
    }

    [Serializable]
    public class ObjectiveDef
    {
        public string id, title, desc;
        /// <summary>build | buildCat | guests | money | rating | happiness | paths | deco | level | income</summary>
        public string kind;
        public string target;
        public int amount = 1;
        public int reward;
        public int xp;
    }

    [Serializable]
    public class LevelDef
    {
        public int xp;
        public int reward;
        public string title;
    }

    [Serializable]
    public class RadioLine
    {
        /// <summary>Trigger key, e.g. build.food, guests.milestone, weather.rain, idle.</summary>
        public string on;
        public string[] lines;
    }

    [Serializable]
    public class ReviewTemplate
    {
        /// <summary>Experience tag this review talks about (see Experience enum names) or "generic".</summary>
        public string tag;
        public int minStars = 1, maxStars = 5;
        public string[] lines;
    }

    [Serializable]
    public class ThoughtDef
    {
        public string id;
        public string[] lines;
        public float mood;
    }

    [Serializable]
    public class PathStyleDef
    {
        public string id, name;
        public string color, edge;
        public float width = 0.8f;
        public int unlock = 1;
        public int cost = 4; // per unit length
        public float speed = 1f;
        /// <summary>Optional Passport stamp id that unlocks this path style (on top of the level).</summary>
        public string earn;
    }

    [Serializable]
    public class VegRule
    {
        /// <summary>Biome name.</summary>
        public string biome;
        /// <summary>Building ids (wild items) that may grow here.</summary>
        public string[] items;
        /// <summary>Chance per grid vertex.</summary>
        public float density = 0.1f;
    }

    [Serializable]
    public class PlanetDef
    {
        public string id, name, desc;
        public int unlock = 1;
        public int cost;
        /// <summary>Optional expansion pack id; empty = part of the base game.</summary>
        public string pack;
        public int seed = 1;
        public float radius = 40f;
        /// <summary>Higher = more ocean. Roughly the continental noise value that becomes shoreline.</summary>
        public float sea = 0.05f;
        public float continentFreq = 1.1f;
        public float mountain = 3.2f;
        public float roughness = 1f;
        /// <summary>Latitude (0..1) beyond which snow appears; 1 disables ice caps.</summary>
        public float snowLat = 0.82f;
        public float dryness = 0.3f;
        public int startMoney = 12000;
        // Palette: hex colours.
        public string deep, shallow, beach, meadow, forest, dry, rock, snow, exotic;
        public string water, waterDeep, foam, atmosphere, skyDay, skyNight, sun, cloud;
        public float exoticAmount;
        public VegRule[] vegetation;
        public string[] wildlife;
        /// <summary>Chance that a weather front forms each time the sky is checked (rain, snow or dust, by climate).</summary>
        public float rainChance = 0.25f;
        /// <summary>Climate id (see <see cref="ClimateDef"/>); empty = picked from the planet's own numbers.</summary>
        public string climate;
        /// <summary>Catalogue items sold only on the planets that list them here: this world's local specials.</summary>
        public string[] local;
        /// <summary>Catalogue items this planet's shop does not sell (anything already built stays).</summary>
        public string[] absent;
    }

    /// <summary>
    /// How a planet's weather behaves: what falls from the sky, how hot it is and what guests make of it. Planets
    /// with the same feel share one; the planet's own rainChance still sets how often a front rolls in.
    /// </summary>
    [Serializable]
    public class ClimateDef
    {
        public string id, name, icon;
        /// <summary>One short line for the planet card.</summary>
        public string desc;
        /// <summary>Typical midday temperature at the resort, in degrees Celsius.</summary>
        public float temp = 20f;
        /// <summary>How much colder midnight is than midday.</summary>
        public float swing = 6f;
        /// <summary>rain | snow | dust: what a weather front brings.</summary>
        public string precip = "rain";
        /// <summary>0..1 share of fronts that are thunderstorms (lightning, thunder; bigger and longer).</summary>
        public float thunder;
        /// <summary>Multipliers on how long fronts last and how wide they are.</summary>
        public float length = 1f, size = 1f;
        /// <summary>Cloud cover between fronts, 0..1.</summary>
        public float cloud = 0.35f;
        /// <summary>Wind strength: slants rain, drifts snow and drives dust.</summary>
        public float wind = 1f;
        /// <summary>Building categories ("pool") or single buildings ("chill_dome") guests enjoy more (loves) or less (hates) here.</summary>
        public string[] loves, hates;
        /// <summary>Optional thought id guests now and then have just from the climate (such as "heat" or "cold").</summary>
        public string mood;
    }

    /// <summary>
    /// A Passport stamp: a lasting accomplishment across every planet. Earning one can pay a cash gift, add a
    /// Colour Studio slot, and unlocks any colour scheme, theme or path style whose 'earn' names it.
    /// </summary>
    [Serializable]
    public class StampDef
    {
        public string id, title, desc, icon;
        /// <summary>builder | host | tycoon | designer | explorer | postcards</summary>
        public string chapter;
        /// <summary>Career statistic that must reach 'amount' (see CareerStats).</summary>
        public string stat;
        public double amount = 1;
        /// <summary>Money paid into the resort being played when the stamp is earned.</summary>
        public int cash;
        /// <summary>Extra Colour Studio slots granted.</summary>
        public int slots;
        /// <summary>Hidden until earned: the card shows "???" and a hint instead.</summary>
        public bool secret;
        public string hint;
    }

    /// <summary>A template for one of the three daily postcard tasks.</summary>
    [Serializable]
    public class DailyDef
    {
        public string id, icon;
        /// <summary>Task text; {0} is replaced by the amount.</summary>
        public string text;
        public string stat;
        /// <summary>Target = amount + perLevel * level, rounded to a friendly number.</summary>
        public float amount = 1f, perLevel;
        public int minLevel = 1;
        /// <summary>Relative chance of being picked.</summary>
        public float weight = 1f;
        /// <summary>Cash reward as a multiple of the level-scaled base reward.</summary>
        public float reward = 1f;
    }

    // Root containers (JsonUtility needs an object at the top level).
    [Serializable] public class BuildingFile { public BuildingDef[] buildings; }
    [Serializable] public class StyleFile { public VariantDef[] variants; public ThemeDef[] themes; public PathStyleDef[] paths; }
    [Serializable] public class PlanetFile { public PlanetDef[] planets; public ClimateDef[] climates; }
    [Serializable] public class PeopleFile { public SpeciesDef[] species; public TraitDef[] traits; public ThoughtDef[] thoughts; public ReviewTemplate[] reviews; }
    /// <summary>One category at the end-of-season Resort Awards.</summary>
    [Serializable]
    public class AwardDef
    {
        public string id, title, icon;
        /// <summary>rating | happy | served | profit | deco | events | improved | clean | queue | overall (see SeasonAwards).</summary>
        public string stat;
        /// <summary>Target = amount + perLevel * level^power, rounded to a friendly number (ratings and moods are not rounded).</summary>
        public float amount, perLevel, power = 1f;
        /// <summary>A joke prize: handed out (with no money) when the resort does badly, so nothing is ever lost by it.</summary>
        public bool booby;
        /// <summary>The prize goes to values at or below the target rather than at or above it.</summary>
        public bool below;
        /// <summary>Lines read out at the ceremony; {0} is a rival resort's name.</summary>
        public string win, lose;
        /// <summary>Prize money as a multiple of the level-scaled base prize.</summary>
        public float cash = 1f;
        public int xp = 40;
        public int minLevel = 1;
    }

    /// <summary>An optional timed challenge the resort's board offers now and then. Accepting is always the player's call.</summary>
    [Serializable]
    public class ChallengeDef
    {
        public string id, title, icon;
        /// <summary>Task text; {0} is replaced by the target.</summary>
        public string text;
        /// <summary>Any objective kind (see ResortSim.Measure), e.g. served, earned, deco, buildCat, happiness, rating.</summary>
        public string kind;
        public string target;
        /// <summary>True: count what happens after accepting. False: reach the value (ratings, moods, crowds).</summary>
        public bool gain = true;
        /// <summary>Target = amount + perLevel * level^power (gains are rounded to a friendly number).</summary>
        public float amount, perLevel, power = 1f;
        /// <summary>In-game days allowed.</summary>
        public float days = 1f;
        public int minLevel = 3;
        public float weight = 1f;
        /// <summary>Cash reward as a multiple of the level-scaled base reward.</summary>
        public float reward = 1f;
    }

    /// <summary>A planet's three optional star goals (shown on the planet card and in Manage).</summary>
    [Serializable] public class PlanetGoals { public string planet; public ObjectiveDef[] goals; }

    [Serializable] public class GoalsFile { public AwardDef[] awards; public string[] rivals; public ChallengeDef[] challenges; public PlanetGoals[] stars; }

    [Serializable] public class EconomyFile { public PackageDef[] packages; public AdDef[] ads; public LevelDef[] levels; public ObjectiveDef[] objectives; }
    [Serializable] public class ShipFile { public ShipDef[] ships; }
    [Serializable] public class EventFile { public EventDef[] events; public RadioLine[] radio; }
    [Serializable] public class PassportFile { public StampDef[] stamps; public DailyDef[] daily; }
}
