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
  save/load and corruption recovery, events, alerts. This is genuine coverage of gameplay and economy logic.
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
- [ ] Paths: curves, junctions, boardwalks over lagoons, bulldozing, guests visibly preferring paths.
- [ ] Landscaping: all brushes; buildings and paths stay grounded afterwards.
- [ ] Ships land, unload, load and leave; guests walk, queue, swim, eat, dance, sleep, leave reviews.
- [ ] Each event kind fires and resolves; escaped animals can be tapped; celebrity can be followed.
- [ ] Reach level 5 organically; check pacing, prices and that no need is unfixable at any level.
- [ ] Kill the app mid-play; relaunch restores the resort. Corrupt the save file; the backup loads.

Layout pass — every screen in portrait and landscape on: a small 16:9 phone, a tall 20:9 phone with a
notch/punch-hole, an iPhone with Dynamic Island and home indicator, a 4:3 tablet. Text scale at 85 % and 135 %.
Left-handed mode. Colour-blind build colours. Reduce motion.

Device pass: the profiling protocol in `docs/PERFORMANCE.md`; audio audition (levels, loop seams, fatigue);
haptics on Android and iOS; postcard save and share on both platforms; app pause/resume, calls, rotation.

## Stress resort for profiling

Sandbox mode on the first planet: 6 spaceports, 40+ of the largest accommodation, 60+ mixed venues with
several nightlife blocks, 300+ decorations, a few kilometres of paths, then wait for the population to
exceed 3,000 (the HUD count includes the statistical pool).
