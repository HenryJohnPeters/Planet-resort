# Genre research: what players love and hate in management sims

December 2026. We read critic reviews, player reviews, forum threads and guides for **Two Point Hospital**
and its neighbours (Two Point Campus, Two Point Museum, Theme Hospital, Planet Coaster 1 and 2, Planet Zoo,
Parkitect, RollerCoaster Tycoon 2, Prison Architect, Game Dev Story, Pocket City and a sample of mobile
"tycoon" games). The aim was simple: keep every much-praised idea that fits a mobile resort builder, and
design out the things people complain about most. Links are at the end.

## What gets praised, and where Planet Resort stands

| Praised feature (who praises it) | Planet Resort |
| --- | --- |
| **Humour everywhere**: silly illnesses, the radio DJ, deadpan tannoy, daft animations (GamesRadar, GameSpot, PC Gamer, Nintendo Life, Trusted Reviews on Two Point Hospital) | Already a pillar: the resort radio DJ (71 situations, nearly 400 lines), absurd story events, guest reviews and thoughts. This update adds awards-night quips and a booby prize. |
| **Deep but approachable economy**; easy to learn, room to master (PC Gamer, GameSpot, PCWorld) | Already there: three price tiers, packages, adverts, one staffing knob, objectives that teach one idea at a time. |
| **Star ratings per level with optional harder goals** that make you go back to old hospitals (Wikipedia, PC Gamer hands-on, GamePressure mission tips) | **Added**: every planet has three star goals (crowd, rating, takings, happiness, themed builds), shown on the planet card and in the office. |
| **Unlocks that carry over** between hospitals (Kudosh items, research) so you never start entirely from scratch (TheGamer, GameRevolution and SegmentNext on Kudosh) | **Added**: buildings unlocked on any planet are unlocked everywhere. The Passport (stamps, earnable looks) was already account-wide. |
| **The end-of-year awards ceremony**, cash and reputation for doing well, plus a joke prize (Wikipedia, Epic Games Store page, God is a Geek) | **Added**: the Resort Awards every 5 in-game days, judged on the season (reviews, mood, guests, profit, decoration, crisis handling, most improved), with rival resorts, prize money, XP, trophies and the occasional Golden Mop. |
| **Optional challenges** from the board for bonus cash and reputation; emergencies and VIP visits keep things lively (GamePressure, Twinfinite and GamesRadar tips) | **Added**: the board offers an optional timed challenge now and then. Accept, decline or ignore; failing costs nothing. VIPs, weddings, inspectors and escapes were already in. |
| **Copy/paste rooms and templates** to cut repetitive building (GameWatcher, eTeknix, InGameNews, VGC on Campus) | Already there for looks: copy/paste look, restyle every building of a kind, match nearby. Building duplicate and undo/redo existed before. |
| **Character and room customisation** (GameWatcher patch notes) and **creative freedom** (Planet Coaster reviews: PCWorld, Bit-Tech, PC Gamer, Kotaku) | Already there and recently expanded: Colour Studio, 45 colour schemes, themes, path styles, terrain sculpting. |
| **Gradual introduction of features** and expressive characters (Two Point Campus: Wccftech, Windows Central) | Already there: an action-driven tutorial, objectives that introduce systems one at a time, level unlocks. |
| **Collection and discovery** ("one more expedition", the gacha-like pull of Two Point Museum: GamesRadar, Game8, Insider Gaming, Metacritic users) | Partly there: Passport stamps, earnable looks, new species and ships. Expeditions are noted as a future idea (see below). |
| **Guest thoughts you can read** (RollerCoaster Tycoon 2 community) | Already there: guest cards with thoughts, needs and reviews. |
| **Balance between building and upkeep**; guests should not see the backstage (Parkitect: PC Gamer, Frontier forums) | Already there in a mobile-friendly form: cleanliness and staffing follow one policy; scenery boosts appeal. |
| **Overlapping short loops, no way to really lose, simple controls** (Game Dev Story: Pocket Gamer, Wikipedia; Pocket City) | Already a pillar: money can dip below zero without game over, everything is one or two taps. |
| **No microtransaction pressure, no waiting** (Pocket City: Gamepur, Kotaku, App Store reviews) | Already a pillar: no energy, no build timers, no paid skips; packs are cosmetic only (see MONETISATION.md). |

## What gets criticised, and how we avoid or fix it

| Complaint (where it comes up) | What Planet Resort does |
| --- | --- |
| **Late game runs out of goals**; levels blur together; money snowballs until nothing matters (PC Gamer, God is a Geek and PCGamesN on Two Point Hospital; Paradox and Steam forum threads) | **Fixed**: star goals scale up to genuinely hard targets (4.4-star rating, 250,000 a day, 82% mood), award targets grow with level, and challenges scale with the resort. |
| **Rebuilding the basics on every new level** (Two Point Hospital reviews, Steam discussions) | **Fixed**: unlocks carry over between planets; the level-up card no longer re-announces buildings you already have. |
| **Micromanaging staff**: pay-rise demands, tiredness, training (Ludo.guide, GameSpew) | Avoided by design: staffing is one policy dial, never individual staff. |
| **Interrupting pop-ups and notification spam** (Game Developer "watch your game prompts", EA, Civ Fanatics and Steam forums, Stardock) | **Fixed**: story questions can be closed and wait in a banner with a Decide button; ignored ones pass as a quiet toast; a new **Story events pop up** setting keeps every question in the banner; challenges are banners, never modals, and can be switched off. Celebrations were already queued so they never stack. |
| **Daily-streak FOMO** (mobile tycoon reviews, Common Sense Media) | **Fixed**: a daily-postcard streak now survives one missed day. Postcard tasks were already optional and real-time free. |
| **Energy systems, long timers, pay-to-win** (Pocket Gamer on RollerCoaster Tycoon 4 Mobile; GameBrain player reviews of idle tycoons) | Avoided: no energy, no timers, offline earnings are a capped bonus, no paid advantages. Challenges run on in-game time only. |
| **Clunky UI, vague icons, fiddly paths, weak tutorials** (Planet Coaster 2: Cogconnected, GamingBolt, Tom's Guide; Planet Zoo: Wccftech, GameSpot) | Avoided: labelled tools, finger-drawn auto-joining paths, a tutorial that waits for the player, alerts with one-tap fixes. |
| **Small text with no size option** (Two Point Hospital on Switch: Empire, Player2, Cubed3) | Avoided: text size 85-135%, colour-blind palette, reduce motion, radio captions, left-handed layout. |
| **Weak onboarding and too much at once** (Two Point Campus: GamesRadar, PC Gamer, VGC; Prison Architect: Game Informer, PC Gamer) | Avoided: features unlock gradually; challenges wait until level 3; nothing extra appears during the tutorial. |
| **Repetitive, off-screen expeditions** (Two Point Museum: GameWatcher, Metacritic users) | Noted for the future: if we add expeditions, they should be visible on the planet and vary in outcome. |

## Added in this update

- **Planet stars**: three optional goals per planet (21 in total), with cash and XP, a star card, progress in
  the office and stars on every planet card. Data: `goals.json` (`stars`).
- **The Resort Awards**: every 5 in-game days. Up to four categories drawn from seven, an optional booby prize
  and "Resort of the Season" (won with three quarters of the categories). Prize money scales with level.
  Data: `goals.json` (`awards`, `rivals`).
- **Board challenges**: ten kinds (guests waved off, takings, decorations, new venues, crowd size, mood,
  rating, paths), scaled to the resort's level, always optional, never penalised. Data: `goals.json` (`challenges`).
- **Unlocks carry over** between planets (`ResortSim.CarriedLevel`).
- **Calmer events**: closable question cards, a Decide banner, quiet toasts for ignored or unasked-for results,
  and the **Pace** settings (story events pop up; board challenges).
- **Forgiving streaks**: one missed day never breaks a postcard streak.
- **Passport**: a new Trophies chapter (9 stamps) with four colour schemes to earn, and a daily task for
  completing a challenge.

## Considered and left out (for now)

- **Staff micromanagement and research trees**: the most common source of "too fiddly" complaints, and a poor
  fit for touch screens.
- **Expeditions**: the most praised new idea in Two Point Museum, but it needs new models and a visible
  journey to avoid the "off-screen and repetitive" complaints. A good candidate for a later update.
- **Heat-map overlays** (Planet Coaster and Frontier forum requests): useful, but the alerts already point at
  the problem and fly the camera there.

## Sources

Two Point Hospital
- https://www.gamesradar.com/two-point-hospital-review
- https://www.gamespot.com/reviews/two-point-hospital-review-laughter-is-the-best-med/1900-6416981/
- https://www.pcgamer.com/two-point-hospital-review/
- https://www.pcgamer.com/two-point-hospital-hands-on-theme-hospital-fans-are-getting-the-exact-game-they-want-with-a-few-twists
- https://www.nintendolife.com/reviews/nintendo-switch/two_point_hospital
- https://www.trustedreviews.com/reviews/two-point-hospital
- https://www.pcworld.com/article/3302157/two-point-hospital-review.html
- https://godisageek.com/reviews/two-point-hospital-review/
- https://www.pcgamesn.com/two-point-hospital/two-point-hospital-review
- https://en.wikipedia.org/wiki/Two_Point_Hospital
- https://store.epicgames.com/en/p/two-point-hospital
- https://www.thegamer.com/two-point-hospital-making-kudosh-guide/
- https://www.gamerevolution.com/guides/424917-two-point-hospital-how-to-earn-kudosh
- https://www.gamepressure.com/two-point-hospital/epidemics/zbb531
- https://www.gamepressure.com/two-point-hospital/mission-tips/zfb490
- https://twinfinite.net/guides/two-point-hospital-tips-tricks-beginners/3/
- https://www.gamesradar.com/two-point-hospital-tips
- https://www.gamewatcher.com/news/two-point-hospital-copy-and-paste-rooms-option-coming-next-update
- https://www.gamewatcher.com/two-point-hospital-patch-notes-update-v1-06-live-character-and-room-customisation-now-live
- https://eteknix.com/two-point-hospital-mod-adds-room-copy-paste-option
- https://ingamenews.com/games/two-point-hospital/guides/how-to-save-and-reuse-room-templates-across-hospitals/
- https://www.ludo.guide/guide/two-point-hospital/staff-happiness-staff-threats
- https://www.gamespew.com/2018/09/how-to-train-staff-in-two-point-hospital/
- https://empireonline.com/gaming/reviews/two-point-hospital
- https://www.player2.net.au/2020/02/two-point-hospital-a-sick-time/
- https://www.cubed3.com/games/reviews/nintendo-switch/two-point-hospital
- https://gamebrain.co/game/two-point-hospital

Two Point Campus and Two Point Museum
- https://www.videogameschronicle.com/review/two-point-campus
- https://www.gamesradar.com/two-point-campus-review
- https://www.pcgamer.com/au/two-point-campus-review/
- https://wccftech.com/review/two-point-campus-review-making-the-grade
- https://windowscentral.com/gaming/xbox/two-point-campus-xbox-review
- https://gamesradar.com/games/simulation/two-point-museum-review
- https://game8.co/articles/reviews/two-point-museum-review
- https://insider-gaming.com/reviews/two-point-museum-review-a-new-exhibit-in-fun/
- https://www.gamewatcher.com/reviews/Two-point-museum-review/13444
- https://legacy.prod.metacritic.com/game/pc/two-point-museum/user-reviews

Theme Hospital, Planet Coaster, Planet Zoo, Parkitect, RollerCoaster Tycoon, Prison Architect
- https://www.pcgamer.com/today-theme-hospital-is-a-fiddly-management-sim-but-the-daft-jokes-endure
- https://www.pcworld.com/article/411081/planet-coaster-review-this-joyful-theme-park-builder-is-a-world-of-pure-imagination.html
- https://bit-tech.net/reviews/gaming/planet-coaster-review/2/
- https://www.pcgamer.com/planet-coaster-review/
- https://cogconnected.com/review/planet-coaster-2-review/
- https://www.tomsguide.com/gaming/planet-coaster-2-review
- https://gamingbolt.com/?p=603748
- https://www.pcgamesn.com/planet-zoo/review
- https://gamesradar.com/planet-zoo-review
- https://wccftech.com/review/planet-zoo-zooming-into-the-top-spot/
- https://gamespot.com/reviews/planet-zoo-review-spreadsheet-safari/1900-6417370/
- https://www.pressreader.com/usa/pc-gamer-us/20190129/281659666181716
- https://forums.frontier.co.uk/threads/heat-map-for-guest-accessibility.633625
- https://www.gog.com/forum/rollercoaster_tycoon_series/keeping_guest_from_getting_lost_and_angry_in_scenic_areas
- https://www.wikipedia.com/wiki/RollerCoaster_Tycoon_2
- https://www.pcgamer.com/prison-architect-review/
- https://www.gameinformer.com/games/prison_architect/b/pc/archive/2015/10/06/prison-architect-review-game-informer.aspx

Mobile management games
- https://en.wikipedia.org/wiki/Game_Dev_Story
- https://www.pocketgamer.com/game-dev-story/review/
- https://www.gamepur.com/reviews/pocket-city-a-city-builder-without-microtransactions
- https://kotaku.com/pocket-city-is-a-damn-fine-city-building-game-1828075635
- https://www.pocketgamer.com/rollercoaster-tycoon-4-mobile/review/
- https://www.commonsensemedia.org/app-reviews/overcrowded-tycoon

Difficulty and interruptions
- https://admin-forum.paradoxplaza.com/forum/threads/request-late-game-and-constant-difficulty-challenge-mods-four-ideas.845474
- https://www.gamedeveloper.com/design/watch-your-game-prompts-
- https://forums.ea.com/discussions/the-sims-4-feedback-en/incessant-notifications/5053337
- https://forums.civfanatics.com/threads/notifications-discussion.688671/latest
- https://www.stardock.com/games/article/521638/update-notification-pop-ups
