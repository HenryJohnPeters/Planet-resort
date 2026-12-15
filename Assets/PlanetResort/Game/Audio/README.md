# Planet Resort audio

Everything you hear is synthesised in C# at runtime. There are no audio assets in the project, and nothing is
downloaded. The code is split so the signal processing can be tested without Unity.

## Architecture

| Layer | Files | Notes |
|---|---|---|
| Public API | `Audio.cs`, `AudioTypes.cs`, `Haptics.cs` | Static facade. Every call is safe before `Audio.Init` and before clips exist (it does nothing). |
| Runtime | `AudioDirector.cs`, `MusicWidener.cs` | One hidden object. Owns all `AudioSource`s and `AudioClip`s, the mix and the worker threads. |
| Pure DSP | `Dsp/*.cs` | `float[]` in, `float[]` out. No `UnityEngine` types, so it also compiles into `Tools/AudioCheck`. |
| iOS plugin | `Plugins/iOS/PRHaptics.mm` | `UIImpactFeedbackGenerator` / `UINotificationFeedbackGenerator` / `UISelectionFeedbackGenerator`. |

`Dsp/` contents:

- `DspCore.cs`: table sine, PolyBLEP saw/pulse, triangle, white/pink/brown noise, ADSR, one-pole, RBJ biquad,
  zero-delay state-variable filter, feedback delay, Schroeder reverb, look-ahead limiter, loop crossfade,
  mono-compatible stereo widener.
- `Instruments.cs`: FM e-piano and bell, marimba, vibraphone, Karplus-Strong pluck (fractional delay, in tune), pad,
  bass, brass, kick, rim, shaker, hat, brush, conga, wood block.
- `SfxSynth.cs`: one recipe per `Sfx` value plus its designed length and level (`SfxSynth.Spec`).
- `MusicSynth.cs`: six tracks as data (tempo, key, chord chart, form) and the composer/arranger that renders them.
- `AmbienceSynth.cs`: ocean, wind, rain, birds, crickets, crowd, orbit hum.
- `RadioVoiceSynth.cs`: radio jingle and the gibberish DJ voice.

### Start-up

1. `Audio.Init` creates the director. Up to three thread-pool tasks render the 44 one-shots; the main thread uploads
   at most 12 small clips per frame. `Audio.Ready` turns true when the bank is complete.
2. One dedicated below-normal-priority thread then renders the seven ambience beds, then music loops on request, one
   at a time. The main thread uploads at most one loop per frame. Music fades in whenever its loop arrives.

### Music

- Three decks: menu, day (3 tracks), night (2 tracks, each with a "club next door" stem at double tempo).
- Day/night is a switch on `night01` with hysteresis (0.4 / 0.6) and a 6 s minimum dwell. Tracks are in different keys
  and tempi, so the outgoing deck fades out before the incoming one fades in; they never play over each other.
- A deck plays its loop 2-3 times, fades out so the fade ends on the loop point, leaves 5-9 s of ambience only, then
  starts the next track of its playlist (rendered during the gap).
- The club stem length divides its track's loop exactly and both start on the same DSP-clock tick, so they stay
  sample-locked. Its level follows `nightlife01`.
- Music ducks to 50 % under radio speech, 85 % in build mode, 75 % while `AudioScene.paused`.
- Loops are mono in memory. `MusicWidener` (an `OnAudioFilterRead` filter) adds width as L = M + s, R = M - s, so the
  sum is still exactly the original on a mono phone speaker.

### One-shots

12 pooled voices. A new sound takes a free voice, else the oldest instance of the same sound (max 3 at once), else the
oldest voice of lowest priority; if every voice outranks it, it is dropped. Per-sound minimum intervals stop spam
(`Coin` 8/s, ticks about 25-30/s). Most sounds get +-3 % random pitch; tuned stings do not. `PathDraw` climbs a
pentatonic ladder along a stroke and `Coin` climbs a major scale during a streak, unless the caller passes its own pitch.

### Pause

`Audio.Pause(true)` and app backgrounding both set `AudioListener.pause`, which freezes all loops in sync. Interface
sounds (`Tap` .. `Deny`) ignore the listener pause so pause menus still click. On resume the mix glides in over 0.5 s.

## Budget

Clips are float PCM (4 bytes per sample). Figures are from `Tools/AudioCheck` on the build machine.

| Content | Format | Length | Memory |
|---|---|---|---|
| 44 one-shots | 22.05 kHz mono | 27.6 s | 2.3 MB |
| 7 ambience beds | 22.05 kHz mono | 67 s | 5.6 MB |
| Radio voice buffer | 22.05 kHz mono | 4.2 s | 0.4 MB |
| Day loop (one loaded) | 32 kHz mono | 41.6-48 s | 5.1-5.9 MB |
| Night loop + club stem (in game only) | 32 kHz mono | 45-48 s + 7.5-8 s | 6.4-6.9 MB |
| Menu theme (in menu only) | 32 kHz mono | 38.4 s | 4.7 MB |

- In game: at most 21.1 MB. In the menu: 18.9 MB (menu theme + pre-warmed day loop; the night loop is not loaded).
- While a music loop renders, two extra buffers of the loop's length (about 12 MB of managed memory) exist until the
  clip is uploaded. This is on top of the figures above and only during a render.
- Generation time on the build machine (x86 server core): whole sfx bank 0.13-0.2 s on one thread, 0.07-0.1 s on
  three; one music loop 0.3-1.0 s (40-170x realtime); all ambience 0.1 s. Not yet measured on a phone.
- Playback CPU: at most 12 + 7 + 4 + 1 uncompressed mono voices (one-shots, ambience, music decks and club stem, radio), no decoding, no DSP effects except the widener
  (one delay tap and a one-pole per sample). Not yet profiled on a device.

`AudioDirector.LoadedPcmBytes` reports the live generated-PCM total for a performance overlay.

## Replacing a generated clip with an authored asset

Drop an `AudioClip` into a `Resources` folder under these names. The director uses it and skips synthesis for it.

| What | Path | Name |
|---|---|---|
| One-shot | `Resources/Audio/Sfx/` | the `Sfx` enum name, e.g. `Coin`, `PlaceBuilding` |
| Ambience bed | `Resources/Audio/Ambience/` | `Ocean`, `Wind`, `Rain`, `Birds`, `Crickets`, `Crowd`, `SpaceHum` (must loop cleanly) |
| Music loop | `Resources/Audio/Music/` | track id: `Menu`, `Day1`, `Day2`, `Day3`, `Night1`, `Night2` (must loop cleanly) |
| Club stem | `Resources/Audio/Music/` | `Night1_Club`, `Night2_Club` (length must divide its track's loop exactly) |

Rate limits, voice stealing, pitch ladders, ducking and rotation all still apply. Stereo music is played as is (the
widener only runs on mono clips). To change a generated sound instead, edit its recipe in `SfxSynth.Recipe`, or a
track's entry in `MusicSynth.Tracks`.

## Checking it without ears

```
dotnet run -c Release --project Tools/AudioCheck
dotnet run -c Release --project Tools/AudioCheck -- --dump     # print every melody as note names per bar
```

The harness renders everything and fails on: NaN/Inf, peak above 1.0, DC offset above 0.02, RMS outside a window
per category, one-shots that do not start and end at zero, wrong durations, loop seams whose step or curvature
stands out from the material, instruments more than 5-8 cents out of tune, melody notes that clash with the chord,
motifs that do not repeat, unbalanced stems, a club stem that is not muffled or does not divide its loop, radio lines
over 4 s or with the wrong intonation. It writes WAVs to `Tools/AudioCheck/out/` (git-ignored) for auditioning.

## Platform notes

- Android haptics need `android.permission.VIBRATE`. Unity adds it automatically because the code references
  `Handheld.Vibrate` (used only as a last-resort fallback for `Haptics.Heavy`).
- If no active `AudioListener` exists the director adds one, and disables it again when the game brings its own.
- Worker threads are required; WebGL without threads is not supported.
