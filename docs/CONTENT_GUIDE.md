# Adding content

All content is JSON in `Assets/PlanetResort/Resources/Data`. Field-by-field documentation lives next to the
types in `Assets/PlanetResort/Core/Data/Defs.cs`. After editing, run the tests (they validate every file) and
the preview renderer to look at what you made:

```bash
cd Tools/CoreTests && dotnet test
# see Tools/Preview/README.md for the renderer
```

## A building in one screen

```json
{
  "id": "burger_shack", "name": "Sizzle Shack", "cat": "food", "icon": "restaurant",
  "desc": "Burgers of uncertain origin, flipped with confidence.",
  "cost": 600, "upkeep": 18, "unlock": 1,
  "w": 1.8, "d": 1.8,
  "capacity": 8, "visit": 14, "price": 12, "need": "food", "satisfy": 65, "activity": "eat", "staff": 1,
  "parts": [
    { "s": "box", "p": [0, 0, 0], "sc": [1.3, 0.75, 1.1], "c": "primary" },
    { "s": "dome", "p": [0, 1.14, 0], "sc": [0.62, 0.26, 0.62], "c": "#E8A84C", "n": 10 }
  ]
}
```

- **Footprint**: `w` × `d` units (or `"shape": "circle"` with diameter `w`). The entrance is the +Z side.
- **Parts**: `s` shape (`box cyl cone disc sphere dome torus roof pyramid`), `p` centre of the base, `sc` full
  size, `r` Euler degrees, `c` colour slot or `#RRGGBB`, `e` night glow 0–1, `taper`, `n` segments.
- **Colour slots**: `primary secondary roof accent` follow the player's colour scheme; `trim wood stone metal
  glass light` follow the architectural theme; named colours and hex never change.
- **Animation**: `anim` (`spin bob pulse sway swing`), `sp` speed, `amp` amplitude, `ax` axis. Parts sharing a
  non-zero `g` move as one group about `pv`.
- **Upgrades**: `"lvl": 2` or `3` makes a part appear only from that level.
- **Gameplay**: `need` (`food fun rest relax shop`), `activity`, `show` (guests stay visible), `outdoor`
  (rain matters), `night` (prefers darkness), `water` (floats), `appeal` (scenery), `staff`.

Scale: a guest is 0.22 units tall, a storey is about 0.7, a small building is about 2 units across.

## Other files

| File | Contents |
| --- | --- |
| `buildings.json`, `decorations.json`, `nature.json` | Placeables; `nature.json` holds `wild` scatter items |
| `local.json` | Local specialities: placeables only one planet sells (see below) |
| `styles.json` | Colour schemes, architectural themes (with footprint-relative ornaments), path styles |
| `passport.json` | Passport stamps (`stamps`) and the daily postcard task templates (`daily`) |
| `goals.json` | Resort Awards categories (`awards`), rival resort names (`rivals`), board challenges (`challenges`), planet star goals (`stars`) |
| `planets.json` | Terrain parameters, palettes, vegetation rules per biome; climate and `absent` shop list; the `climates` |
| `ships.json` | Ship models and seat counts |
| `people.json` | Species, personality traits, thoughts, review templates |
| `economy.json` | Holiday packages, adverts, level curve, objectives |
| `events.json` | Events and every radio line |

## Local specialities: things only one planet sells

Any placeable with `"planet": "<planet id>"` is sold on that planet and nowhere else, sandbox included. The build
menu gathers them in a **Local** tab at the front (and tags them "Only here" in their own category), the level-up
card only announces the current planet's, and each planet card in the planet picker names a few as a reason to go.

They live in `local.json`, generated from one module per planet in `Tools/Preview/content/local/<planet>.mjs`
(`F(...)` for a facility, `D(...)` for a decoration or plant; see `local/kit.mjs`). Rules the tests enforce:

- ids start with the planet id (`leonis_safari_lodge`), and names are unique across the whole catalogue;
- `unlock` is at least the planet's own unlock level, and never below 3 (the tutorial stays uncluttered);
- every planet has at least three local facilities and three local decorations or plants (today: four of each);
- objectives and challenges never ask for a local item, because they run on every planet.

Make them unmistakably from their world: its palette, its signature plants, its jokes. A new planet needs its own set.

## Looks you earn: the Passport

Any colour scheme, theme or path style can carry `"earn": "<stamp id>"`; it is then locked (with a stamp icon
and a "how do I get this?" shortcut) until that Passport stamp is earned. Themes and paths still need their
`unlock` level as well. Saves remember looks by id, so schemes and themes can be added or reordered freely.

A stamp in `passport.json`:

```json
{ "id": "skyline", "chapter": "builder", "title": "Skyline", "desc": "Build 40 buildings.",
  "icon": "location_city", "stat": "built", "amount": 40, "slots": 1 }
```

- `chapter`: `builder`, `host`, `tycoon`, `designer`, `explorer`, `postcards` or `trophies` (the Passport's sections).
- `stat` and `amount`: earned when the career statistic reaches `amount`. Statistics are listed in
  `CareerStats` (`Core/Career/Career.cs`): running totals such as `served`, `earned`, `built`, `restyles`,
  `postcards`, and records such as `peakLevel`, `peakRating` (stars x10), `planets`, `bestStreak`.
- Rewards: anything in `styles.json` whose `earn` names the stamp, plus optional `cash` (paid into the
  current resort) and `slots` (extra Colour Studio slots, up to 8 in all). Every stamp should reward something.
- `secret: true` hides the title and description until earned; `hint` is shown instead.

A daily task template: `{ "id", "icon", "text" (with {0} for the target), "stat", "amount", "perLevel",
"minLevel", "weight", "reward" }`. The target is `amount + perLevel x level`, rounded to a friendly number;
`weight` is how often it is picked and `reward` scales its cash.

## Goals: stars, awards and challenges (`goals.json`)

**Planet stars**: `{ "planet": "<planet id>", "goals": [three objectives] }`. Each goal is an objective
(`id`, `title`, `desc`, `kind`, `target`, `amount`, `reward`, `xp`) with any kind `ResortSim.Measure` knows:
`build`, `buildCat`, `guests`, `money`, `rating` (stars x10), `happiness`, `paths`, `deco`, `level`, `income`
(best day), `served`, `earned`. Order them easy to hard; rewards must climb. Every planet needs three.

**Award categories**: `{ "id", "title", "icon", "stat", "amount", "perLevel", "power", "win", "lose",
"cash", "xp", "minLevel", "booby", "below" }`. `stat` is one of `rating`, `happy`, `served`, `profit`,
`deco`, `events`, `improved`, `clean`, `queue` or `overall`; the target is `amount + perLevel x level^power`.
Each ceremony reads out up to four categories, at most one booby prize (`booby: true`, never pays or costs),
then the `overall` category. `{0}` in a line is a rival resort, `{1}` the player's planet.

**Challenges**: `{ "id", "title", "icon", "text" ({0} = target), "kind", "target", "gain", "amount",
"perLevel", "power", "days", "minLevel", "weight", "reward" }`. `gain: true` counts what happens after the
player accepts; `false` asks them to reach a value (crowd, mood, rating). `days` are in-game days. Keep
`minLevel` at 3 or above so the tutorial stays uncluttered.

Thought ids referenced by code must stay within the first 32 entries of `thoughts` (reviews use a bit mask).
Radio keys are listed by searching the code for `Radio.Say(`. Icons are Material Icons names
(`Resources/Fonts/MaterialIconsRound.codepoints.txt`).

## Planet identities

Every planet owns its sky colour and its sea colour, and has signature plants no other planet uses (rocks,
pebbles, shells and wildflowers are shared scenery). A new planet needs its own place on all three, or it reads as
a recolour of an existing one. Check with the preview renders
(`node render.mjs planets`) side by side before settling a palette.

| Planet | Sky | Sea | Land | Signature plants |
| --- | --- | --- | --- | --- |
| Paradiso Prime | azure | bright cyan | lush green, golden sand | palms, puffball and umbrella trees |
| Leonis Plains | coral (golden hour) | flamingo-pink soda lakes | straw grass, olive woodland, red earth, salt pans | flat-top acacias, baobabs, termite mounds, savanna grass |
| Glacia Minor | pale ice | icy cyan | snow, sage | ice spikes, frostberries |
| Verdantia | deep cerulean | jungle-lagoon teal | emerald, red clay, mossy cliffs, orchid magenta | kapok giants, banana plants, monstera, jungle orchids |
| Scorchio | orange haze | jade over dark green | black sand, red rock | cacti, dragon trees, lava rock, emberthorn |
| Citrine Coast | marigold | wine-dark plum | cream limestone, sage, terracotta, lavender | cypress, olive and lemon trees, lavender |
| Candyfloss IV | pink | lilac | pink, mint | candyfloss trees, lollistalks, gumdrops |
| Umbra Atoll | violet | electric blue over indigo | teal, purple | duskwood, glow reeds, glowcaps |
| Mossmoor | mint | swamp green | olive moss, purple fungal glades | giant puffcaps, willows, bulrushes |
| Aurum Vale | cornflower | slate teal | gold, crimson | amberleaf, crimson maples, golden grass |
| Petalia | lemon | cobalt | lime, white petals | pink and white blossom, tulips, bamboo |
| Coralline Reach | aqua | aqua over deep cyan | coral, peach, cream | branch coral, sea fans, anemones, brain coral |
| Selenia | steel grey | ink | grey regolith, gold stardust | moonflowers, silverbark, stardust crystals |

## Climates and what each shop leaves out

Each planet names a `climate` from the `climates` list in `planets.json`. The climate decides what its weather
fronts drop and how guests feel about it:

| Field | Meaning |
| --- | --- |
| `temp`, `swing` | Typical temperature in °C, and how far night and day move it. Shown in the top bar and on the planet card |
| `precip` | `rain`, `snow` or `dust`. Snow falls silently and is gentler on outdoor rides; dust storms blow low and sting more |
| `thunder` | Chance (0–1) that a front brings lightning and thunder. Thunderstorms are harsher, bigger and last longer |
| `length`, `size`, `wind` | Multipliers on front duration, front size and drift speed. Wind also sets tree sway and the wind ambience |
| `cloud` | Cloud cover under a clear sky (0–1) |
| `loves`, `hates` | Building categories or ids that guests rate higher or lower here (±0.25 quality) |
| `mood` | A thought id (`heat` or `cold`) guests have now and then, whatever the weather, and an `idle.<mood>` radio line |

`rainChance` on the planet still sets how often fronts start. A planet without a `climate` gets one derived from
its terrain (ice caps → snowy, dry and rainless → scorching, wet → humid, otherwise temperate). The coldest
climates (−4 °C and below) have light flurries even between fronts, and hot ones a warm haze.

| Planet | Climate | Not sold |
| --- | --- | --- |
| Paradiso Prime | Tropical, 29° | – |
| Leonis Plains | Tropical, 29° | – |
| Mossmoor | Humid, 26° | surf shop, sandcastle, cactus |
| Glacia Minor | Snowy, −6° (loves the cocoa chalet) | ice cream, sandcastle, palm, cactus |
| Petalia | Mild, 19° | cactus, fire pit |
| Verdantia | Humid, 26° | – |
| Aurum Vale | Blustery, 13° (loves the cider barn) | palm, neon palm |
| Scorchio | Always hot, 44°, dust storms | snowman, fire pit, pine |
| Citrine Coast | Temperate, 20° | – |
| Coralline Reach | Stormy, 25° | pine, snowman |
| Candyfloss IV | Mild, 19° | prawn broker, boulder, cactus |
| Selenia | Frosty, −2° (loves the observatory) | palm, parasol set |
| Umbra Atoll | Stormy, 25° | parasol set, Ferris wheel |

The shop on each planet is the shared catalogue, minus the planet's `absent` ids, plus its own local specialities
(see above; they are tied to a planet by their `planet` field, not listed in `planets.json`). Keep the differences
small, so a player moving planets still finds their way around:

- `absent` holds shared items only, at most 3 ids, or a tenth of the shared catalogue if that is more.
- Never remove the cheapest way into a category: on every planet each category must open no later than it does in
  the shared catalogue. The tests check this, and that star goals and objectives stay reachable.
- A climate's `loves` may name a local speciality (`glacia_cocoa_chalet`); it only matters on that planet.
- Buildings already placed stay working if a planet stops selling them; only new placement is refused.
