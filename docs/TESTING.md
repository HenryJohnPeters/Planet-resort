# Testing

## What runs automatically, without Unity

```bash
Tools/CompileCheck/restore.sh                      # once: fetch Unity reference assemblies from nuget.org
cd Tools/CompileCheck && dotnet build              # type-check every script against the Unity API (Editor + Android)
dotnet build "-p:DefineConstants=\"UNITY_2021_3_OR_NEWER;UNITY_ANDROID;PLANETRESORT_COMPILECHECK\""  # as an Android player
dotnet build "-p:DefineConstants=\"UNITY_2021_3_OR_NEWER;UNITY_IOS;PLANETRESORT_COMPILECHECK\""      # as an iOS player
dotnet build -p:Sdk=true                           # also the Unity IAP / AdMob adapters, against Tools/CompileCheck/SdkStubs.cs
cd Tools/CoreTests && dotnet test                  # unit, content, construction, navigation and soak tests
python3 Tools/ShaderCheck/check.py                 # type-check shader HLSL with glslang
dotnet run --project Tools/AudioCheck              # numeric checks on synthesised audio, writes WAVs
cd Tools/CoreTests && dotnet test --filter "Name=CarefulBeginner|Name=PriceGouger|Name=Spendthrift|Name=PricingAndStaffingGrid" \
  --logger "console;verbosity=detailed"            # automated play-test personas (explicit; several minutes)
```

The same test sources live in `Assets/PlanetResort/Tests/EditMode` and appear in Unity's Test Runner.

Automated play tests (`Tests/EditMode/Playtest.cs`, `PlaytestRound2.cs`) are explicit, so they only run when
named. Round one: `CarefulBeginner`, `TutorialThenIdle`, `Overbuilder`, `PriceGouger`, `Spendthrift`,
`IgnoresEverything`, `ChasesFiveStars`, `PricingAndStaffingGrid`. Round two: `EveryPlanet`, `EveryPackage`,
`LongCampaign` (40 in-game days, about 20 minutes), `SaveLoadContinuity`, `InvestmentPayback`,
`ThousandsOfGuests`, `MixedPortsShareTheLoad`, `SeedVariance`. Set `PR_CAMPAIGN_DAYS` to shorten the campaign. Each prints a report of what a tester would flag.

What these do and do not prove:

- **CoreTests** execute the real simulation: maths, grid, mesh winding for every model, content validation,
  placement and snapping, undo/redo round trips, flow fields, multi-day resort simulations at several sizes,
  save/load and corruption recovery, events, alerts, career statistics, Passport stamps, daily tasks and
  Colour Studio schemes (including saves that survive reordered content), planet stars, the Resort Awards
  judging and season rollover, board challenges (accept, complete, fail, decline, expire, save), unlock
  carry-over and streak grace, and the phone ergonomics in `Core/Math/Ergonomics.cs` (canvas size per screen,
  finger-sized touch areas, tap slop, swipe-to-close, the idle saver, takings on return). This is genuine
  coverage of gameplay and economy logic.
- **CompileCheck** proves the Unity-facing code is consistent with the Unity 2021.3 API. It cannot detect
  behaviour differences in newer versions, serialisation issues, or anything about how it looks or feels.
- **ShaderCheck** proves the HLSL is syntactically and type correct under a stub of Unity's includes. Unity's
  compiler and each graphics back end remain the authority.

## What still has to be done by a person with the Editor and devices

First import (expect fixes here):

- [ ] Open in Unity 6 LTS (or 2022.3 LTS). Confirm packages resolve and scripts compile with zero errors.
- [ ] Confirm every shader compiles for the target back ends (GLES3, Vulkan, Metal).
- [ ] Press Play: splash → menu → Play. Run the Test Runner EditMode suite.

Purchases and adverts (see the checklist in `docs/MONETISATION.md`):

- [ ] In the Editor, the simulated store and adverts work: buy First Class, see the celebration, the gift, every
      planet and sandbox open, 5× speed, no adverts; Settings → Restore purchases.
- [ ] Unity IAP and Google Mobile Ads packages resolve; `PlanetResort.Monetisation` compiles with both defines.
- [ ] Android (internal test track, licence tester) and iOS (Sandbox account): prices show in the shop and on
      the First Class screen; buy, cancel, a declined card, kill the app mid-purchase, reinstall and restore.
- [ ] Consent form appears in the EEA/UK (use a VPN or UMP debug geography); Settings shows Advert privacy choices.
- [ ] Interstitials only after 15 minutes of play, at most every 8 minutes, never during the tutorial; none
      at all after buying First Class or the Supporter Pass.

Gameplay pass (new save, no sandbox):

- [ ] Tutorial can be completed without reading anything else; every step advances on the real action.
- [ ] Placement: drag, rotate handle, snap on/off, neighbour alignment, path snapping, water buildings,
      placing on slopes (no floating corners, no terrain through floors), decoration tap-planting.
- [ ] Move, duplicate, restyle, upgrade, demolish; undo and redo each of them repeatedly.
- [ ] Colour Studio: open from a building's Restyle card; sliders, swatches, Inspire me and Revert repaint the
      building live without stutter; Done returns to the inspector; a second building wearing the design
      follows; designs survive a restart and appear on another planet. Copy/paste look, Every, Match nearby
      (one Undo restores all).
- [ ] Passport: today's three tasks progress, Claim pays and the last one sends the postcard (streak +1, also
      the next day); Swap works once a day; stamps celebrate once (batched), stamp-locked looks explain
      themselves and unlock when earned; the Looks tab's "new" dots clear.
- [ ] Goals: a planet star shows its card once and appears on the planet card and in the office; the Resort
      Awards card reveals each category in turn (also with Reduce Motion) and scrolls in landscape; a board
      challenge offer can be accepted, declined and ignored, its strip counts up and Give up asks first; with
      "Story events pop up" off, questions wait in the banner and Decide opens them; closing a question card
      leaves the banner; an ignored question becomes a toast with Read.
- [ ] Paths: curves, junctions, boardwalks over lagoons, bulldozing, guests visibly preferring paths.
- [ ] Landscaping: all brushes; buildings and paths stay grounded afterwards.
- [ ] Ships land, unload, load and leave; guests walk, queue, swim, eat, dance, sleep, leave reviews.
- [ ] Each event kind fires and resolves; escaped animals can be tapped; celebrity can be followed.
- [ ] Reach level 5 organically; check pacing, prices and that no need is unfixable at any level.
- [ ] Kill the app mid-play; relaunch restores the resort. Corrupt the save file; the backup loads.
- [ ] Touch pass on a phone: small icon buttons (close, undo, toolbar) take taps a little outside their
      drawing; buttons in scrolling lists still click with a slightly shaky finger; the Settings list scrolls
      when dragged over a volume slider, a tap on a slider's track jumps there and a sideways drag slides it;
      pinch zooms toward the fingers, two fingers pan, and after a pinch the remaining finger keeps panning
      (but never draws a path or sculpts); a tall building seen at a low angle is selected by tapping its
      roof; the build menu and inspectors swipe down to close and spring back from a short tug.
- [ ] Background the app for a few minutes and come back without it being closed: the welcome back card
      appears with takings, and relaunching later does not pay for the same time again. An advert or the
      share sheet does not count as time away.
- [ ] Leave the phone untouched in play: after about 40 seconds the frame counter in Settings reads ~30 fps
      and the first touch restores 60; after ten minutes the screen dims and sleeps as the phone normally
      would; neither happens in Showcase or postcard mode, or with "Rest when idle" off.
- [ ] Screen rotation set to Portrait or Landscape holds through turning the phone; Auto follows it again.
      Android Back on the title screen asks before leaving.
- [ ] Platform: with the phone's text size set large (Android Font size, iOS Larger Text) a fresh install
      starts with larger in-game text, and moving the slider then sticks; turning on Android Battery Saver or
      iOS Low Power Mode switches the game's battery saver on within 30 seconds; a short trip to another app
      ends in a "banked while you were away" note, a break of 15 minutes or more in the welcome back card;
      Xcode's Simulate Memory Warning saves the game and it carries on; after Apply Project Setup, Player
      Settings show Optimized Frame Pacing, Resizable Window, Render outside safe area and the iOS deferred
      bottom-edge gesture.
- [ ] One-handed: double tap and slide down zooms in on that spot, slide up zooms out (not while a build tool
      is open); camera menu, Whole planet glides out; holding the clock pauses and holding again resumes at the
      same speed; the Office and Passport cards close when pulled down by their header; in the Colour Studio
      and the variant rows, each swatch answers taps right up to its neighbour without stealing them; a
      story event card at 135% text in landscape shows every line and button; Skip tutorial asks first.
- [ ] Gestures inside sheets: an up-and-down drag that starts on a swatch strip scrolls the Colour Studio
      and the Passport; in portrait the Build menu pulls down to close from its card grid; a button pressed with
      a small sideways wobble still clicks; the Studio's three colour sliders each answer only their own row.
      Welcome back: leave for over 15 minutes, come back, leave again before collecting, come back; the card
      shows one combined sum and Double it pays that sum once. Leave the resort untouched for two minutes on
      Auto quality, then touch it: no stutter while quality settles.

Layout pass — every screen in portrait and landscape on: a small 16:9 phone, a tall 20:9 phone with a
notch/punch-hole, an iPhone with Dynamic Island and home indicator, a 4:3 tablet, an 8-inch tablet and an
unfolded foldable (controls should be a little larger than on a phone, never twice the size). Text scale at
85 % and 135 %.
Left-handed mode. Colour-blind build colours. Reduce motion.

Device pass: the profiling protocol in `docs/PERFORMANCE.md`; audio audition (levels, loop seams, fatigue);
haptics on Android and iOS; postcard save and share on both platforms; app pause/resume, calls, rotation.

## Stress resort for profiling

Sandbox mode on the first planet: 6 spaceports, 40+ of the largest accommodation, 60+ mixed venues with
several nightlife blocks, 300+ decorations, a few kilometres of paths, then wait for the population to
exceed 3,000 (the HUD count includes the statistical pool).
