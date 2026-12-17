# Monetisation

Planet Resort is free to play, with a one-off **First Class** purchase that turns it into the full game.
The free game is a complete, fair career on six planets; First Class is the obvious next step for
anyone who loves it. The sell is honest: one payment, no subscription, no energy, no timers to skip,
prices straight from the store, and Restore purchases in the shop, the First Class screen and Settings.

## Free game vs First Class

| | Free | First Class |
|---|---|---|
| Planets | Paradiso Prime, Leonis Plains, Glacia Minor, Verdantia, Scorchio, Citrine Coast (career) | All 13: also Candyfloss IV, Umbra Atoll and the Frontier expansion (Mossmoor, Aurum Vale, Petalia, Coralline Reach, Selenia) |
| Sandbox mode | — | Unlimited money, everything unlocked, on any planet |
| Adverts | Occasional interstitial at a natural break; optional rewarded adverts | None. Rewards arrive without watching |
| Game speed | Up to 3× | Up to 5× |
| Welcome-back earnings | Up to 2 hours | Up to 8 hours |
| Style packs | Base colour schemes and themes | Neon Nights, Crystal Coast and the exclusive Grand Hotel collection (4 colour schemes and a theme) |
| Grand-opening gift | — | §25,000 into a career resort, once |

Planets and sandbox resorts a player already has are never locked again. Career progression (level
and unlock price per planet) still applies with First Class; it removes the wall, not the game.

All of this is enforced in Core (`Core/Save/FirstClass.cs`: `FirstClass`, `AdPacing`) and covered by
`Tests/EditMode/FirstClassTests.cs`. The comparison table on the First Class screen is built from the
same constants, so the pitch cannot drift from the rules:

| Knob | Default | Effect |
|---|---|---|
| `FirstClass.FreePlanets` | paradiso, leonis, glacia, verdantia, scorchio, citrine | Base-game planets open to everyone, in unlock order |
| `FirstClass.FreeOfflineHours` / `OfflineHours` | 2 / 8 | Welcome-back cap |
| `FirstClass.FreeMaxSpeed` / `MaxSpeed` | 3 / 5 | Top game speed |
| `FirstClass.GrandOpeningGift` | 25,000 | One-time gift |
| `AdPacing.GraceSeconds` | 15 min | No interstitial before this much total play |
| `AdPacing.GapSeconds` | 8 min | Minimum play between interstitials |
| `AdPacing.NudgeEvery` | 3 | After every 3rd interstitial, one toast that First Class ends them |

## Products

Create these in Google Play Console and App Store Connect with exactly these ids, all
**non-consumable** (Google Play "one-time products"). Prices come from the store; nothing in the game
hard-codes them.

`expansion_frontier` grants the `frontier` pack: the planets Mossmoor, Aurum Vale, Petalia, Coralline Reach
and Selenia. Each still needs its level and is bought with resort money like any other planet; the expansion only
makes them available. Purchases are cached in the save so owned content keeps working offline; `RestorePurchases`
re-grants from the store.

| Id | Suggested price | Grants |
|---|---|---|
| `first_class` | £5.99 / $5.99 | The full game (table above), including everything below |
| `remove_ads` | £2.99 / $2.99 | Supporter Pass: no adverts, rewards without watching |
| `pack_neon_nights` | £1.99 / $1.99 | Neon Nights theme and colour schemes |
| `pack_crystal_coast` | £1.99 / $1.99 | Crystal Coast theme and colour schemes |
| `expansion_frontier` | £2.99 / $2.99 | Mossmoor, Aurum Vale, Petalia, Coralline Reach and Selenia |

The "costs x% less" line only appears when the store reports real prices for First Class and all four
items it contains in one currency.

## Where the offer appears

- **Planets**: a First Class pill on locked planets and a "Fly First Class" button, headlined with the
  planet the player tapped. Frontier planets offer First Class or the expansion alone.
- **Sandbox**: the main-menu tile and the Sandbox tab lead to First Class.
- **Styles**: Grand Hotel colour schemes carry a gold First Class badge and the theme is labelled "First Class" in the pickers; tapping one opens the First Class screen.
- **Speed pill**: once per run, a free player cycling past 3× hears that First Class goes to 5×.
- **Welcome back**: if the player was away longer than 2 hours, one line and a button saying First
  Class would have banked 8.
- **Main menu**: a "Fly First Class · price" button (hidden when the store is unavailable); a "1st"
  pill next to the planet name for owners.
- **Shop**: First Class as the navy-and-gold hero card, "Best value", with its perks.
- **Settings → Purchases & privacy**: status, First Class, Restore purchases, Ad privacy choices.

## Adverts

| Advert | Where | Rules |
|---|---|---|
| Rewarded: double the welcome-back takings | Welcome-back card | Optional. Free for First Class and Supporter Pass. |
| Interstitial | Leaving a resort for the menu; switching planets | Never during the tutorial or the first 15 minutes of play, at most every 8 minutes of play, never right after a rewarded advert, never for First Class or Supporter Pass. |

The free game used to show no interstitials at all. To go back to that, have `AdPacing.InterstitialDue`
return false; nothing else needs to change.

## The SDKs

`Packages/manifest.json` adds:

- **Unity IAP 5.6.2** (`com.unity.purchasing`, Unity registry). It ships Google Play Billing Library 9.
  Google Play only accepts new apps and updates built with Billing Library 8 or later, so Unity IAP
  4.13 and older can no longer be published; do not downgrade below 5.x.
- **Google Mobile Ads 11.7.0** (`com.google.ads.mobile`, from OpenUPM via the scoped registry) with
  Google's User Messaging Platform for consent. It pulls in `com.unity.external-dependency-manager`.

The adapters live in their own assembly, `Assets/PlanetResort/Monetisation`, which only compiles its
code when the packages are present (`versionDefines` set `PLANETRESORT_UNITY_IAP` and
`PLANETRESORT_ADMOB`):

- `UnityIapStore` — the Unity IAP 5 `StoreController` API. Grants on *pending*, then confirms, so a
  crash between the two re-delivers the order next launch. Owned products are re-delivered at every
  start (reinstalls on Android restore themselves); Restore runs the App Store sync first.
  "Ask to Buy" / pending payments say so and arrive by themselves when they clear.
- `AdMobAds` — rewarded and interstitial adverts with exponential back-off on load failures. Consent
  is gathered with UMP before any request; where consent applies, Settings shows "Advert privacy
  choices".
- `MonetisationBootstrap` — registers both once the app has booted and never starts the advert SDK
  for players who own First Class or the Supporter Pass.

`Game/App/Monetisation.cs` holds the catalogue, the First Class comparison and the seams
(`IAdProvider`, `IStoreProvider`). Editor and development builds register `SimulatedAds` and
`SimulatedStore` first (dialogs instead of adverts and payments), so every flow can be tried without
accounts; a real adapter replaces them. A release build without the packages hides every offer and
the whole game still works offline.

## Before release: checklist

1. **AdMob ids.** `Assets/PlanetResort/Game/App/AdConfig.cs` ships with Google's sample ids, which only
   serve test adverts. Create the app (Android and iOS) and one rewarded and one interstitial unit per
   platform in AdMob and paste the ids in. *Planet Resort → Apply Project Setup* (and every build)
   writes the app ids into the plugin's `GoogleMobileAdsSettings`; the build log warns if a release
   build still has sample ids.
2. **Consent messages.** In AdMob → Privacy & messaging, publish a GDPR message (EEA/UK) and a US
   state regulations message. Optionally an IDFA explainer for iOS; the build adds the required
   `NSUserTrackingUsageDescription` text to Info.plist.
3. **Store products.** Create the five products above. Google Play: upload a build to an internal
   track first, then add licence testers. App Store: agree the Paid Apps agreement, add the products,
   test with a Sandbox account.
4. **Store listings.** Declare "Contains ads" and "In-app purchases". The Google Play Data safety form
   and the App Store privacy label must list the advertising ID / device identifiers AdMob collects.
   The game itself still needs no network; the billing and advert libraries add their own permissions.
5. **Receipt validation** (optional): validate `Order.Info.Receipt` on a server inside
   `UnityIapStore.OnPurchasePending` before granting.

## Paid "Premium Edition" (optional)

*Planet Resort → Build → Premium Edition* builds the same game with `PLANETRESORT_PREMIUM_EDITION`:
First Class from the first launch (gift included), no advert provider ever created, app id
`com.planetresort.game.firstclass`, name "Planet Resort First Class". The AdMob package is still linked
unless you remove it from the manifest for that build. Most games only need the free build with the
First Class purchase.

## What has and has not been verified

- Verified here: the First Class and advert-pacing rules (`Tools/CoreTests`), and a type check of every
  script (`Tools/CompileCheck`), including the adapters against signature stand-ins for the two SDKs
  (`dotnet build -p:Sdk=true`, see `Tools/CompileCheck/SdkStubs.cs`), for Editor, Android, iOS and the
  Premium Edition defines.
- Not verified: a Unity Editor import with the real packages, a device build, real purchases or
  adverts, or how the new screens look on a phone. Expect small fixes on first import; the stand-ins
  mark exactly which SDK calls the adapters rely on.
