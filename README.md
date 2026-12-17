# Planet Resort

A cheerful 3D management game for phones: turn an empty little planet into an intergalactic holiday
destination. Build on a real, seamless sphere; draw curving paths; shape the land; watch spaceships land and
hundreds of humans and aliens swim, eat, dance, fall in love, complain and write reviews about it.

Unity, C#, portrait-first, plays fully offline. No texture, model or audio assets: buildings are data-defined
low-poly models, the planet is generated from a seed, and all sound and music is synthesised at run time.

<p align="center"><img src="Assets/PlanetResort/Branding/AppIcon.png" width="160" alt="Planet Resort app icon"></p>

## Status — read this first

All code is written and integrated, but **it has never been run in the Unity Editor or on a device**. The
environment it was built in had no Editor. What is verified, and how:

| | Verified by |
| --- | --- |
| Simulation, construction rules, navigation, economy, saves, career and customisation, content, First Class rules, touch and screen-size rules | 159 automated tests that execute the real code on .NET (`Tools/CoreTests`) |
| Every C# file against the Unity API | Type-check against Unity reference assemblies (`Tools/CompileCheck`) — zero errors, zero warnings; with `-p:Sdk=true` also the Unity IAP and AdMob adapters, against signature stand-ins for those SDKs |
| Shader HLSL | glslang type-check (`Tools/ShaderCheck`) |
| How the models and planets look | Off-engine renders of the exact generated geometry (`Tools/Preview`) |
| Audio levels, clipping, loop seams | Numeric checks on the synthesised audio (`Tools/AudioCheck`) |
| Gameplay pacing and balance | A scripted player bot plus a balance report over several resort sizes |

Not verified: Unity's own shader compilation on each graphics API, anything about how the game looks or feels
in motion, touch handling, layouts on real screens, frame rate, memory, battery and heat, and whether the music
is pleasant. Expect a round of fixes on first import. `docs/TESTING.md` has the checklist.

## Getting started

1. Open the folder with **Unity 6 LTS** (or 2022.3 LTS). Packages resolve from `Packages/manifest.json`.
2. On first load an Editor script applies player settings, app icon, splash logo and creates
   `Assets/Scenes/Main.unity`. Re-run it any time from **Planet Resort → Apply Project Setup**.
3. Press **Play** in any scene. The game boots itself; nothing needs to be placed in a scene.
4. Builds: **Planet Resort → Build → Android App Bundle / Android APK (development) / iOS Xcode Project**
   (and **Premium Edition**, a paid build with First Class included), or headless: `Unity -batchmode -quit -projectPath . -executeMethod PlanetResort.EditorTools.ProjectSetup.BuildAndroid`.

Off-engine tools (need the .NET 8 SDK; Python 3 and glslang for shaders; Node and Playwright for previews):

```bash
Tools/CompileCheck/restore.sh && (cd Tools/CompileCheck && dotnet build)   # type-check against Unity
(cd Tools/CompileCheck && dotnet build -p:Sdk=true)                        # ...including the IAP/AdMob adapters
(cd Tools/CoreTests && dotnet test)                                         # run the test suite
python3 Tools/ShaderCheck/check.py                                          # check shader HLSL
dotnet run --project Tools/AudioCheck                                       # render + check all audio to WAV
# models and planets: see Tools/Preview/README.md
```

## What is in the game

- **The planet**: a seamless geodesic sphere with continents, beaches, mountains, forests, ice caps, a living
  sea with shore foam, atmosphere, local day/night, drifting weather and thirteen planets to unlock (six free,
  five more in the optional Frontier Worlds expansion).
- **Construction**: drag to place, a handle for free 360° rotation, optional snapping that aligns to
  neighbours and faces paths, automatic ground levelling, move, duplicate, recolour, retheme, upgrade, and
  undo/redo for everything. Finger-drawn curved paths that join up and become boardwalks over water.
  Raise, lower, smooth, flatten and paint the land.
- **Content**: 63 buildings across stays, food, pools, spas, shops, nightlife, rides, futuristic attractions
  and landmarks, from a §500 souvenir stand to the §400,000 Cosmic Gateway; 78 decorations and plants;
  104 local specialities, eight on each planet, that no other planet sells (a baobab bar on Leonis, an igloo
  village on Glacia, a lava lounge on Scorchio); 49 colour schemes; 10 architectural themes with district bonuses; 12 path styles; 4 ships; 7 species and
  12 personalities of guest.
- **Make it yours**: a Colour Studio for designing your own colour schemes (walls, trim, roof, accent) with
  hue/colour/light sliders, curated swatches and an "Inspire me" harmony generator; the building you start
  from wears the design live as you tweak it, and every building wearing it follows. Designs travel to every
  planet. Copy and paste a look, or match every building of a kind or a whole neighbourhood in one undo step.
- **Reasons to come back**: the Resort Passport, 59 stamps across seven chapters (builder, host, tycoon,
  designer, explorer, postcards, trophies), each unlocking colour schemes, themes, path styles, studio slots
  or a gift; and three daily postcard tasks scaled to your level, with a streak bonus (one missed day never
  breaks it) and one swap a day.
- **Goals that last**: three optional star goals on every planet (30 in all); the Resort Awards at the end
  of every five-day season, with rival resorts, prize money, trophies and the odd booby prize; optional board
  challenges that scale with your resort and never punish a miss. Buildings unlocked on one planet are
  unlocked on all of them, apart from each planet's local specialities. Story events and challenges never
  block the screen unless you want them to. See `docs/GENRE_RESEARCH.md` for the research behind these.
- **A living world**: guests with needs, money, moods, friendships, romances and rivalries; ships that land
  and take off; staff at work; birds, fish and critters; 28 events from celebrity visits to disastrous
  weddings and escaped animals; a radio DJ who comments on what is actually happening; written reviews.
- **Management without micromanagement**: three price levels per building, holiday packages, advertising,
  one staffing policy, objectives, levels and alerts that each come with a one-tap fix. Sandbox mode.
- **Made for phones**: every control takes taps over at least a 44 pt square, whatever size it is drawn,
  and in tight rows of swatches each touch still goes to the one under the finger; tap and scroll thresholds
  are a physical distance, not a pixel count; pinch zooms toward your fingers, two fingers pan, and lifting
  one finger keeps panning; double tap and slide zooms with one thumb, and the camera menu has "Whole planet";
  taps (and the bulldozer) pick the building drawn under the finger, roof included; sliders only slide
  sideways, so lists still scroll over them; bottom sheets and the tall Office and Passport cards pull down to
  close; hold the clock to pause. Cards that would run off a short landscape screen shrink to fit.
  Tablets and unfolded foldables get a larger canvas instead of giant buttons, and the smallest text is about
  10 pt, and text starts at the phone's own text size. Returning to the app pays the time-away takings just as
  a cold start does (a quick look away gets a note, a proper break the welcome back card). The frame rate drops
  to 30 when nobody is touching the screen, after ten idle minutes the screen may sleep as usual, and the
  phone's own power saver or Low Power Mode switches on the battery saver. A low-memory warning saves the game
  and frees what can be rebuilt. Rotation can be locked to portrait or landscape. On Android, Back at the title
  screen asks before leaving; on iOS a drag from the bottom edge does not throw you to the home screen.
- **Presentation**: splash and animated main menu over your own planet, tutorial that waits for real actions,
  cinematic showcase camera, follow-a-guest camera, postcard mode with sharing, adaptive quality,
  accessibility options (text size, colour-blind build colours, reduced motion, left-handed layout, captions).
- **Free to play, with First Class**: six planets free with occasional adverts; one purchase of First Class
  unlocks every planet, sandbox mode, 5× speed, 8-hour welcome back, every style pack and a grand-opening
  gift, and removes the adverts. Unity IAP and AdMob (with Google's consent form) are wired in
  `Assets/PlanetResort/Monetisation`. See `docs/MONETISATION.md`.

## Documentation

| | |
| --- | --- |
| `docs/IMPLEMENTATION_PLAN.md` | Phased plan and what is done, written or still open |
| `docs/ARCHITECTURE.md` | How the code is organised and why |
| `docs/PERFORMANCE.md` | Budgets per device tier, optimisation techniques, Jobs/Burst/ECS evaluation, profiling protocol |
| `docs/TESTING.md` | Automated checks and the manual Editor/device checklist |
| `docs/CONTENT_GUIDE.md` | Adding buildings, planets, events and the rest |
| `docs/MONETISATION.md` | Free vs First Class, store products, advert rules, SDK setup and the release checklist |
| `docs/MONETISATION.md` | Design rules and how to bind an ads/store SDK |
| `docs/GENRE_RESEARCH.md` | What players praise and criticise in Two Point Hospital and similar games, and what we did about it |
| `THIRD_PARTY_NOTICES.md` | Bundled fonts and their licences |
