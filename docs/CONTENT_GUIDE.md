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
| `styles.json` | Colour schemes, architectural themes (with footprint-relative ornaments), path styles |
| `planets.json` | Terrain parameters, palettes, vegetation rules per biome |
| `ships.json` | Ship models and seat counts |
| `people.json` | Species, personality traits, thoughts, review templates |
| `economy.json` | Holiday packages, adverts, level curve, objectives |
| `events.json` | Events and every radio line |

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
| Glacia Minor | pale ice | icy cyan | snow, sage | ice spikes, frostberries |
| Scorchio | orange haze | jade over dark green | black sand, red rock | cacti, dragon trees, lava rock, emberthorn |
| Candyfloss IV | pink | lilac | pink, mint | candyfloss trees, lollistalks, gumdrops |
| Umbra Atoll | violet | electric blue over indigo | teal, purple | duskwood, glow reeds, glowcaps |
| Mossmoor | mint | swamp green | olive moss, purple fungal glades | giant puffcaps, willows, bulrushes |
| Aurum Vale | cornflower | slate teal | gold, crimson | amberleaf, crimson maples, golden grass |
| Petalia | lemon | cobalt | lime, white petals | pink and white blossom, tulips, bamboo |
| Coralline Reach | aqua | aqua over deep cyan | coral, peach, cream | branch coral, sea fans, anemones, brain coral |
| Selenia | steel grey | ink | grey regolith, gold stardust | moonflowers, silverbark, stardust crystals |
