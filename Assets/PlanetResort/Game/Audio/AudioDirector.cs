using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace PlanetResort.Game
{
    /// <summary>
    /// Owns every AudioSource and AudioClip of the game. Clips are synthesised on worker threads (sfx bank first, then
    /// ambience beds, then music one loop at a time at low priority) and uploaded on the main thread as they finish.
    /// Created by Audio.Init; never add it by hand.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class AudioDirector : MonoBehaviour
    {
        // ------------------------------------------------------------ mix constants
        const int VoiceCount = 12;
        const float MusicBus = 0.62f;       // leaves headroom for the stereo widener and for sfx on top
        const float ClubBus = 0.5f;
        const float AmbienceBus = 0.85f;
        const float SfxBus = 0.9f;
        const float RadioBus = 0.85f;
        const float RadioDuck = 0.5f;       // music level while the DJ talks
        internal const float JingleOverlap = 0.15f;  // the voice starts over the tail of the jingle
        const float DeckFadeIn = 3.5f, DeckFadeOut = 2.5f, RotateFadeOut = 5f, FreshFadeIn = 1.2f;
        const float NightOn = 0.6f, NightOff = 0.4f, MinDwell = 6f;
        const float HandoverLevel = 0.15f;  // a deck may come in once the others have faded below this

        // Pan and trim per ambience layer (index = AmbienceLayer).
        static readonly float[] AmbPan = { -0.25f, 0.2f, 0f, 0.3f, -0.3f, 0f, 0f };
        static readonly float[] AmbTrim = { 0.55f, 0.45f, 0.6f, 0.9f, 0.7f, 0.6f, 0.35f };

        static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11, 12 };
        static readonly int[] Pentatonic = { 0, 2, 4, 7, 9, 12, 14, 16, 19 };

        // ------------------------------------------------------------ worker plumbing
        sealed class Rendered
        {
            public int kind;        // 0 sfx, 1 ambience, 2 music, 3 radio
            public int index, token, count;
            public float[] data, extra;
            public RadioSlot slot;
        }

        sealed class RadioSlot
        {
            public readonly float[] buffer = new float[RadioVoiceSynth.MaxSamples];
            public readonly RadioPlan plan = new RadioPlan();
            public int busy;
        }

        readonly ConcurrentQueue<Rendered> finished = new ConcurrentQueue<Rendered>();
        readonly object requestLock = new object();
        readonly int[] pendingTrack = { -1, -1, -1 };      // per deck: track index waiting to be rendered
        SemaphoreSlim wake;
        CancellationTokenSource cts;
        volatile int priorityDeck;
        int generation;

        // ------------------------------------------------------------ sfx
        struct Voice
        {
            public AudioSource src;
            public float start, end;
            public int priority, id;
        }

        // Authored replacements: a clip at Resources/Audio/Sfx/<Sfx name>, Audio/Ambience/<layer name> or
        // Audio/Music/<track id>[_Club] is used instead of the synthesised one (see README).
        const string OverrideRoot = "Audio/";
        readonly bool[] sfxAuthored = new bool[SfxSynth.Count];
        readonly bool[] layerAuthored = new bool[AmbienceSynth.Count];

        readonly AudioClip[] sfxClips = new AudioClip[SfxSynth.Count];
        readonly float[] sfxLast = new float[SfxSynth.Count];
        readonly Voice[] voices = new Voice[VoiceCount];
        int sfxLoaded;
        int pathStep, coinCombo;
        float lastPathDraw = -10f, lastCoin = -10f;

        public bool SfxReady => sfxLoaded >= SfxSynth.Count;

        // ------------------------------------------------------------ ambience
        sealed class Layer
        {
            public AudioSource src;
            public AudioClip clip;
            public float level, silentFor;
            public bool playing;
        }

        readonly Layer[] layers = new Layer[AmbienceSynth.Count];

        // ------------------------------------------------------------ music
        sealed class Deck
        {
            public int index;
            public AudioSource src, club;
            public AudioClip clip, clubClip;
            public int[] playlist;
            public int next, loops;
            public MusicWidener widener;
            public bool requested, started, rotating, fresh, authored, failed;
            public float gain, gap, playTime, idle;
        }

        const int MenuDeck = 0, DayDeck = 1, NightDeck = 2;
        readonly Deck[] decks = new Deck[3];
        bool nightActive, sceneLive;
        float dwell = MinDwell;

        // ------------------------------------------------------------ radio
        AudioSource radioSrc;
        AudioClip radioClip;
        readonly RadioSlot[] radioSlots = { new RadioSlot(), new RadioSlot() };
        int radioToken;
        double radioStartDsp;
        float radioEnd = -1f;

        // ------------------------------------------------------------ state
        AudioScene sm;                      // smoothed scene
        float master = 1f, music = 1f, sfx = 1f, ambience = 1f;
        float resumeFade = 1f, duck = 1f;
        bool userPaused, appPaused;
        Camera cam;
        float camLookup;
        AudioListener ownListener;
        float listenerCheck = 1f;
        int listenerChecks;
        bool configChanged;
        readonly float[] probe = new float[256];

        /// <summary>Bytes of PCM currently held by generated (not authored) clips, for the performance overlay.</summary>
        public long LoadedPcmBytes
        {
            get
            {
                long n = 0;
                for (int i = 0; i < sfxClips.Length; i++) if (sfxClips[i] != null && !sfxAuthored[i]) n += sfxClips[i].samples;
                for (int i = 0; i < layers.Length; i++) if (layers[i] != null && layers[i].clip != null && !layerAuthored[i]) n += layers[i].clip.samples;
                for (int i = 0; i < decks.Length; i++)
                {
                    if (decks[i] == null || decks[i].authored) continue;
                    if (decks[i].clip != null) n += decks[i].clip.samples;
                    if (decks[i].clubClip != null) n += decks[i].clubClip.samples;
                }
                if (radioClip != null) n += radioClip.samples;
                return n * 4;
            }
        }

        // ============================================================ lifecycle

        void Awake()
        {
            sm = Audio.Scene;
            master = Audio.Master; music = Audio.Music; sfx = Audio.SfxVolume; ambience = Audio.Ambience;
            userPaused = Audio.pendingPause;

            for (int i = 0; i < VoiceCount; i++)
            {
                voices[i].src = NewSource(gameObject, 96);
                voices[i].end = -1f; voices[i].id = -1;
            }
            for (int i = 0; i < layers.Length; i++)
            {
                var src = NewSource(gameObject, 48);
                src.loop = true; src.panStereo = AmbPan[i]; src.volume = 0f;
                layers[i] = new Layer { src = src };
            }
            radioSrc = NewSource(gameObject, 16);
            radioClip = AudioClip.Create("RadioVoice", RadioVoiceSynth.MaxSamples, 1, RadioVoiceSynth.SampleRate, false);
            radioSrc.clip = radioClip;

            decks[MenuDeck] = NewDeck(MenuDeck, "MusicMenu", new[] { MusicSynth.MenuTrack }, false, 0);
            decks[DayDeck] = NewDeck(DayDeck, "MusicDay", MusicSynth.DayTracks, false, 3);
            decks[NightDeck] = NewDeck(NightDeck, "MusicNight", MusicSynth.NightTracks, true, 2);

            LoadAuthoredClips();
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
            ApplyPause();
            StartGeneration();
        }

        static AudioSource NewSource(GameObject go, int priority)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = false;
            s.spatialBlend = 0f; s.dopplerLevel = 0f; s.reverbZoneMix = 0f;
            s.bypassEffects = true; s.bypassListenerEffects = true; s.bypassReverbZones = true;
            s.priority = priority;
            return s;
        }

        Deck NewDeck(int index, string name, int[] playlist, bool withClub, int loops)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.hideFlags = HideFlags.HideInHierarchy;
            var d = new Deck { index = index, playlist = playlist, loops = loops };
            d.next = playlist.Length > 1 ? UnityEngine.Random.Range(0, playlist.Length) : 0;
            d.src = NewSource(go, 0);
            d.src.bypassEffects = false;            // the widener below is a filter on this source
            d.src.loop = true; d.src.volume = 0f;
            d.widener = go.AddComponent<MusicWidener>();
            if (withClub)
            {
                // Own object: the club stem stays centred and unwidened, like a real bass bin.
                var cgo = new GameObject(name + "Club");
                cgo.transform.SetParent(transform, false);
                cgo.hideFlags = HideFlags.HideInHierarchy;
                d.club = NewSource(cgo, 8);
                d.club.loop = true; d.club.volume = 0f;
            }
            return d;
        }

        void OnDestroy()
        {
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
            StopGeneration();
            DestroyClips();
            if (radioClip != null) Destroy(radioClip);
            if (userPaused || appPaused) AudioListener.pause = false;
        }

        void LoadAuthoredClips()
        {
            string[] sfxNames = Enum.GetNames(typeof(Sfx));
            for (int i = 0; i < sfxNames.Length; i++)
            {
                var c = Resources.Load<AudioClip>(OverrideRoot + "Sfx/" + sfxNames[i]);
                if (c == null) continue;
                sfxClips[i] = c; sfxAuthored[i] = true; sfxLoaded++;
            }
            string[] layerNames = Enum.GetNames(typeof(AmbienceLayer));
            for (int i = 0; i < layerNames.Length; i++)
            {
                var c = Resources.Load<AudioClip>(OverrideRoot + "Ambience/" + layerNames[i]);
                if (c == null) continue;
                layers[i].clip = c; layers[i].src.clip = c; layerAuthored[i] = true;
            }
        }

        /// <summary>Frees every generated clip (authored assets are left alone).</summary>
        void DestroyClips()
        {
            for (int i = 0; i < voices.Length; i++) { voices[i].src.Stop(); voices[i].src.clip = null; voices[i].end = -1f; voices[i].id = -1; }
            sfxLoaded = 0;
            for (int i = 0; i < sfxClips.Length; i++)
            {
                if (sfxAuthored[i]) { sfxLoaded++; continue; }
                if (sfxClips[i] != null) Destroy(sfxClips[i]);
                sfxClips[i] = null;
            }
            for (int i = 0; i < layers.Length; i++)
            {
                Layer l = layers[i];
                l.src.Stop(); l.playing = false;
                if (layerAuthored[i]) continue;
                l.src.clip = null;
                if (l.clip != null) Destroy(l.clip);
                l.clip = null;
            }
            for (int i = 0; i < decks.Length; i++) { StopDeck(decks[i]); Unload(decks[i]); }
        }

        // ============================================================ generation

        void StartGeneration()
        {
            generation++;
            cts = new CancellationTokenSource();
            wake = new SemaphoreSlim(0);
            CancellationToken ct = cts.Token;
            int gen = generation;
            int workers = Mathf.Clamp(SystemInfo.processorCount - 1, 1, 3);
            int next = -1, total = SfxSynth.Count;
            bool[] skipSfx = sfxAuthored, skipLayer = layerAuthored;      // fixed after Awake, safe to read from workers
            var tasks = new Task[workers];
            for (int w = 0; w < workers; w++)
            {
                tasks[w] = Task.Run(() =>
                {
                    while (!ct.IsCancellationRequested)
                    {
                        int i = Interlocked.Increment(ref next);
                        if (i >= total) break;
                        if (skipSfx[i]) continue;
                        float[] data;
                        try { data = SfxSynth.Render((Sfx)i); }
                        catch (Exception e) { Debug.LogException(e); data = new float[64]; }    // a silent clip keeps the bank complete
                        finished.Enqueue(new Rendered { kind = 0, index = i, token = gen, data = data });
                    }
                }, ct);
            }
            SemaphoreSlim signal = wake;
            Task.WhenAll(tasks).ContinueWith(_ => LoopWorker(ct, signal, gen, skipLayer), ct, TaskContinuationOptions.LongRunning, TaskScheduler.Default);
        }

        void StopGeneration()
        {
            if (cts == null) return;
            cts.Cancel();
            cts = null;
            lock (requestLock) { for (int i = 0; i < pendingTrack.Length; i++) pendingTrack[i] = -1; }
            for (int i = 0; i < decks.Length; i++) if (decks[i] != null) decks[i].requested = false;
            while (finished.TryDequeue(out Rendered r)) { if (r.slot != null) r.slot.busy = 0; }
        }

        /// <summary>Dedicated low-priority thread: ambience beds first, then music loops on request, one at a time.</summary>
        void LoopWorker(CancellationToken ct, SemaphoreSlim signal, int gen, bool[] skipLayer)
        {
            try
            {
                try { Thread.CurrentThread.Priority = System.Threading.ThreadPriority.BelowNormal; } catch (Exception) { }
                for (int l = 0; l < AmbienceSynth.Count; l++)
                {
                    if (ct.IsCancellationRequested) return;
                    if (skipLayer[l]) continue;
                    try { finished.Enqueue(new Rendered { kind = 1, index = l, token = gen, data = AmbienceSynth.Render((AmbienceLayer)l) }); }
                    catch (Exception e) { Debug.LogException(e); }      // that layer simply stays silent
                }
                while (!ct.IsCancellationRequested)
                {
                    int deck = -1, track = -1;
                    lock (requestLock)
                    {
                        int p = priorityDeck;
                        if (pendingTrack[p] >= 0) deck = p;
                        else for (int i = 0; i < pendingTrack.Length; i++) if (pendingTrack[i] >= 0) { deck = i; break; }
                        if (deck >= 0) { track = pendingTrack[deck]; pendingTrack[deck] = -1; }
                    }
                    if (deck < 0) { signal.Wait(ct); continue; }
                    TrackDef def = MusicSynth.Tracks[track];
                    float[] main = null, club = null;
                    try
                    {
                        main = MusicSynth.Render(def);
                        if (def.HasClubStem) club = MusicSynth.RenderClub(def);
                    }
                    catch (Exception e) { Debug.LogException(e); main = null; }     // reported as a failed deck below
                    finished.Enqueue(new Rendered { kind = 2, index = deck, token = gen, count = track, data = main, extra = club });
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception e) { Debug.LogException(e); }
        }

        void Request(Deck d)
        {
            TrackDef def = MusicSynth.Tracks[d.playlist[d.next]];
            var authored = Resources.Load<AudioClip>(OverrideRoot + "Music/" + def.id);
            if (authored != null)
            {
                d.clip = authored; d.authored = true;
                if (d.club != null) d.clubClip = Resources.Load<AudioClip>(OverrideRoot + "Music/" + def.id + "_Club");
                d.widener.enabled = authored.channels == 1;     // real stereo needs no widening
                return;
            }
            d.widener.enabled = true;
            d.requested = true;
            lock (requestLock) pendingTrack[d.index] = d.playlist[d.next];
            wake.Release();
        }

        /// <summary>Uploads finished buffers. Small clips in batches, at most one big loop per frame, so no frame hitches.</summary>
        void DrainFinished()
        {
            int small = 0;
            while (small < 12 && finished.TryDequeue(out Rendered r))
            {
                if (r.kind == 3) { OnRadioRendered(r); continue; }
                if (r.token != generation) continue;
                if (r.kind == 0)
                {
                    sfxClips[r.index] = MakeClip("Sfx_" + (Sfx)r.index, r.data, SfxSynth.SampleRate);
                    sfxLoaded++; small++;
                    continue;
                }
                if (r.kind == 1)
                {
                    Layer l = layers[r.index];
                    l.clip = MakeClip("Amb_" + (AmbienceLayer)r.index, r.data, AmbienceSynth.SampleRate);
                    l.src.clip = l.clip;
                    break;
                }
                Deck d = decks[r.index];
                d.requested = false;
                if (r.data == null) { d.failed = true; break; }     // never retry a render that threw: silence beats a log storm
                if (d.clip == null && r.count == d.playlist[d.next] && Wanted(d))
                {
                    d.clip = MakeClip("Music_" + MusicSynth.Tracks[r.count].name, r.data, MusicSynth.SampleRate);
                    if (r.extra != null && d.club != null) d.clubClip = MakeClip("Club_" + MusicSynth.Tracks[r.count].name, r.extra, MusicSynth.SampleRate);
                }
                break;
            }
        }

        static AudioClip MakeClip(string name, float[] data, int rate)
        {
            AudioClip c = AudioClip.Create(name, data.Length, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        void OnAudioConfigurationChanged(bool deviceWasChanged) => configChanged = true;

        /// <summary>After an output device change Unity stops every source; script-made clips may also have lost their data.</summary>
        void RecoverFromConfigurationChange()
        {
            configChanged = false;
            bool lost = false;
            AudioClip c = null;
            for (int i = 0; i < sfxClips.Length && c == null; i++) if (!sfxAuthored[i]) c = sfxClips[i];
            if (c != null && c.samples >= 64 + probe.Length)
            {
                lost = !c.GetData(probe, 64);
                if (!lost)
                {
                    lost = true;
                    for (int i = 0; i < probe.Length; i++) if (Mathf.Abs(probe[i]) > 1e-4f) { lost = false; break; }
                }
            }
            if (lost)
            {
                StopGeneration();
                DestroyClips();
                StartGeneration();
            }
            else
            {
                for (int i = 0; i < layers.Length; i++) layers[i].playing = false;
                for (int i = 0; i < decks.Length; i++) { Deck d = decks[i]; if (d.started) { StopDeck(d); d.gain = 0f; } }
            }
        }

        // ============================================================ per-frame mix

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float now = Time.unscaledTime;
            if (configChanged) RecoverFromConfigurationChange();
            DrainFinished();

            master = Mathf.MoveTowards(master, Audio.Master, dt * 3f);
            music = Mathf.MoveTowards(music, Audio.Music, dt * 3f);
            sfx = Mathf.MoveTowards(sfx, Audio.SfxVolume, dt * 3f);
            ambience = Mathf.MoveTowards(ambience, Audio.Ambience, dt * 3f);
            if (AudioListener.pause) return;        // everything below is frozen with the listener
            resumeFade = Mathf.MoveTowards(resumeFade, 1f, dt * 2f);

            // Scene smoothing: nothing in the mix may jump when the camera does.
            AudioScene t = Audio.Scene;
            float k = 1f - Mathf.Exp(-dt / 0.6f), kz = 1f - Mathf.Exp(-dt / 0.35f);
            bool live = now - Audio.SceneSetTime < 1f;
            if (live && !sceneLive) k = kz = 1f;        // first frame of a fresh scene feed: adopt it, do not glide from stale values
            sceneLive = live;
            sm.night01 += (Mathf.Clamp01(t.night01) - sm.night01) * k;
            sm.zoom01 += (Mathf.Clamp01(t.zoom01) - sm.zoom01) * kz;
            sm.crowd01 += (Mathf.Clamp01(t.crowd01) - sm.crowd01) * k;
            sm.ocean01 += (Mathf.Clamp01(t.ocean01) - sm.ocean01) * k;
            sm.rain01 += (Mathf.Clamp01(t.rain01) - sm.rain01) * k;
            sm.wind01 += (Mathf.Clamp01(t.wind01) - sm.wind01) * k;
            sm.nightlife01 += (Mathf.Clamp01(t.nightlife01) - sm.nightlife01) * k;
            sm.building = t.building; sm.paused = t.paused;

            bool menu = Audio.MenuModeExplicit ? Audio.MenuMode : now - Audio.SceneSetTime > 1f;
            UpdateMusic(dt, now, menu);
            UpdateAmbience(dt, menu);
            UpdateListener(dt);
        }

        // ------------------------------------------------------------ music

        bool Wanted(Deck d)
        {
            bool menu = Audio.MenuModeExplicit ? Audio.MenuMode : Time.unscaledTime - Audio.SceneSetTime > 1f;
            // Memory policy: menu theme only in the menu, night loop only in game, day loop always warm.
            return d.index == MenuDeck ? menu : (d.index == DayDeck || !menu);
        }

        void UpdateMusic(float dt, float now, bool menu)
        {
            // Day/night is a switch with hysteresis and a minimum dwell, so spinning the planet does not thrash the decks.
            dwell = menu ? MinDwell : dwell + dt;       // leaving the menu picks the right set at once
            if (dwell >= MinDwell)
            {
                if (!nightActive && sm.night01 > NightOn) { nightActive = true; dwell = 0f; }
                else if (nightActive && sm.night01 < NightOff) { nightActive = false; dwell = 0f; }
            }
            priorityDeck = menu ? MenuDeck : (nightActive ? NightDeck : DayDeck);

            duck = Mathf.MoveTowards(duck, now < radioEnd ? RadioDuck : 1f, dt * (now < radioEnd ? 5f : 1.2f));
            float calm = (sm.building ? 0.85f : 1f) * (sm.paused ? 0.75f : 1f);
            float bus = MusicBus * master * music * resumeFade * duck * calm;
            float clubBus = ClubBus * master * music * resumeFade * duck * calm * Mathf.SmoothStep(0f, 1f, sm.nightlife01);

            // Tracks are in different keys and tempi, so they hand over in sequence (out, then in) rather than overlapping.
            float gm = decks[MenuDeck].gain, gd = decks[DayDeck].gain, gn = decks[NightDeck].gain;
            UpdateDeck(decks[MenuDeck], menu, Mathf.Max(gd, gn) < HandoverLevel, dt, bus, 0f);
            UpdateDeck(decks[DayDeck], !menu && !nightActive, Mathf.Max(gm, gn) < HandoverLevel, dt, bus, 0f);
            UpdateDeck(decks[NightDeck], !menu && nightActive, Mathf.Max(gm, gd) < HandoverLevel, dt, bus, clubBus);
        }

        void UpdateDeck(Deck d, bool active, bool othersQuiet, float dt, float bus, float clubBus)
        {
            if (d.gap > 0f) d.gap -= dt;
            bool want = Wanted(d);
            if (d.clip == null)
            {
                d.gain = 0f;
                if (want && !d.requested && !d.failed && SfxReady) Request(d);
                return;
            }
            if (active && othersQuiet && !d.started && !d.rotating && d.gap <= 0f) StartDeck(d);

            float target = active && d.started && !d.rotating && (othersQuiet || d.gain > 0f) ? 1f : 0f;
            float seconds = target > d.gain ? (d.fresh ? FreshFadeIn : DeckFadeIn) : (d.rotating ? RotateFadeOut : DeckFadeOut);
            d.gain = Mathf.MoveTowards(d.gain, target, dt / seconds);

            if (d.started)
            {
                d.playTime += dt;
                // Rotation: after a few passes fade out so the fade ends on the loop point, leave a breath of ambience, bring the next track.
                if (!d.rotating && active && d.playlist.Length > 1 && d.playTime >= d.clip.length * d.loops - RotateFadeOut) d.rotating = true;
                if (d.gain <= 0f)
                {
                    d.idle += dt;
                    bool stale = d.playlist.Length > 1 && d.playTime > d.clip.length;
                    if (d.rotating || !want || (d.idle > 20f && stale))
                    {
                        bool advance = d.rotating || stale;
                        StopDeck(d); Unload(d);
                        if (advance) { d.next = (d.next + 1) % d.playlist.Length; d.gap = UnityEngine.Random.Range(5f, 9f); }
                    }
                    else if (d.idle > 20f) StopDeck(d);
                }
                else { d.idle = 0f; if (d.gain >= 1f) d.fresh = false; }
            }
            else if (!want) Unload(d);

            if (d.clip == null) return;
            float g = d.gain * d.gain * (3f - 2f * d.gain);
            d.src.volume = g * bus;
            if (d.club != null) d.club.volume = g * clubBus;
        }

        void StartDeck(Deck d)
        {
            // Scheduled on the DSP clock so the club stem (whose length divides the loop) stays sample-locked to its track.
            double t0 = AudioSettings.dspTime + 0.1;
            d.src.clip = d.clip; d.src.timeSamples = 0; d.src.volume = 0f;
            d.src.PlayScheduled(t0);
            if (d.club != null && d.clubClip != null)
            {
                d.club.clip = d.clubClip; d.club.timeSamples = 0; d.club.volume = 0f;
                d.club.PlayScheduled(t0);
            }
            d.started = true; d.rotating = false; d.playTime = 0f; d.idle = 0f;
            d.fresh = d.gain <= 0f;
        }

        static void StopDeck(Deck d)
        {
            if (d == null) return;
            d.src.Stop();
            if (d.club != null) d.club.Stop();
            d.started = false; d.rotating = false; d.idle = 0f;
        }

        static void Unload(Deck d)
        {
            if (d == null) return;
            d.src.clip = null;
            if (d.club != null) d.club.clip = null;
            if (d.authored)
            {
                // Assets are unloaded, never destroyed; Resources.Load brings them back for the next rotation.
                if (d.clip != null) Resources.UnloadAsset(d.clip);
                if (d.clubClip != null) Resources.UnloadAsset(d.clubClip);
            }
            else
            {
                if (d.clip != null) Destroy(d.clip);
                if (d.clubClip != null) Destroy(d.clubClip);
            }
            d.clip = null; d.clubClip = null; d.authored = false;
            d.gain = 0f; d.started = false; d.rotating = false;
            // An in-flight render for this deck is validated against the playlist when it arrives.
        }

        // ------------------------------------------------------------ ambience

        void UpdateAmbience(float dt, bool menu)
        {
            float zoom = sm.zoom01, near = 1f - zoom, day = 1f - sm.night01;
            float all = AmbienceBus * master * ambience * resumeFade
                        * (sm.building ? 0.8f : 1f) * (sm.paused ? 0.3f : 1f) * (menu ? 0.8f : 1f) * Mathf.Lerp(1f, 0.75f, zoom);

            // Square roots: a little sea or a small crowd should already be clearly audible.
            SetLayer(AmbienceLayer.Ocean, Mathf.Sqrt(sm.ocean01) * Mathf.Lerp(0.95f, 0.3f, zoom), all, dt);
            SetLayer(AmbienceLayer.Wind, Mathf.Lerp(0.06f, 0.55f, sm.wind01) * Mathf.Lerp(0.6f, 1f, zoom) + 0.12f * zoom, all, dt);
            SetLayer(AmbienceLayer.Rain, sm.rain01 * Mathf.Lerp(1f, 0.45f, zoom), all, dt);
            SetLayer(AmbienceLayer.Birds, day * (1f - 0.85f * sm.rain01) * near * (1f - 0.4f * sm.ocean01) * (1f - 0.5f * sm.crowd01), all, dt);
            SetLayer(AmbienceLayer.Crickets, sm.night01 * (1f - 0.8f * sm.rain01) * near * (1f - 0.4f * sm.crowd01), all, dt);
            SetLayer(AmbienceLayer.Crowd, Mathf.Sqrt(sm.crowd01) * near * Mathf.Sqrt(near), all, dt);
            SetLayer(AmbienceLayer.SpaceHum, zoom * zoom * 0.8f, all, dt);
        }

        void SetLayer(AmbienceLayer id, float target, float bus, float dt)
        {
            Layer l = layers[(int)id];
            if (l.clip == null) return;
            l.level = Mathf.MoveTowards(l.level, Mathf.Clamp01(target), dt * 0.8f);
            float v = l.level * AmbTrim[(int)id] * bus;
            if (v > 0.003f)
            {
                l.silentFor = 0f;
                if (!l.playing)
                {
                    l.src.timeSamples = UnityEngine.Random.Range(0, l.clip.samples);
                    l.src.Play();
                    l.playing = true;
                }
            }
            else if (l.playing && (l.silentFor += dt) > 2f) { l.src.Stop(); l.playing = false; }
            l.src.volume = v;
        }

        // ------------------------------------------------------------ one-shots

        static bool IsInterface(Sfx id) => id <= Sfx.Deny;

        static float MinInterval(Sfx id)
        {
            switch (id)
            {
                case Sfx.Coin: return 0.125f;       // at most 8 per second
                case Sfx.CoinBig: return 0.4f;
                case Sfx.Tap: case Sfx.Tab: case Sfx.Toggle: case Sfx.Rotate: return 0.03f;
                case Sfx.SnapTick: case Sfx.Pop: return 0.04f;
                case Sfx.PathDraw: return 0.045f;
                case Sfx.Sculpt: return 0.07f;
                case Sfx.Star: case Sfx.Whoosh: case Sfx.Splash: case Sfx.Catch: return 0.1f;
                case Sfx.Error: case Sfx.Deny: return 0.15f;
                case Sfx.Alert: case Sfx.RadioJingle: return 0.5f;
                case Sfx.ShipArrive: case Sfx.ShipLand: case Sfx.ShipDepart: return 0.35f;
                case Sfx.LevelUp: case Sfx.Fanfare: case Sfx.Objective: case Sfx.Unlock: return 0.3f;
                case Sfx.Thunder: return 1.2f;    // one roll at a time; a second strike inside it would only muddy it
                default: return 0.05f;
            }
        }

        static int Priority(Sfx id)
        {
            switch (id)
            {
                case Sfx.LevelUp: case Sfx.Fanfare: case Sfx.Objective: case Sfx.Unlock: case Sfx.RadioJingle: return 4;
                case Sfx.PlaceBuilding: case Sfx.PlaceDeco: case Sfx.Demolish: case Sfx.Upgrade: case Sfx.Alert:
                case Sfx.EventStart: case Sfx.EventGood: case Sfx.EventBad: case Sfx.Error: case Sfx.Deny: return 3;
                case Sfx.Coin: case Sfx.PathDraw: case Sfx.SnapTick: case Sfx.Rotate: case Sfx.Pop: case Sfx.Whoosh:
                case Sfx.ShipArrive: case Sfx.ShipLand: case Sfx.ShipDepart: case Sfx.Splash: case Sfx.Sculpt: return 1;
                default: return 2;
            }
        }

        /// <summary>Random pitch spread per play. Tuned stings stay (nearly) in tune; everything else gets +-3 % against fatigue.</summary>
        static float Variation(Sfx id)
        {
            switch (id)
            {
                case Sfx.LevelUp: case Sfx.Fanfare: case Sfx.Objective: case Sfx.RadioJingle: case Sfx.EventStart:
                case Sfx.EventGood: case Sfx.EventBad: case Sfx.Alert: case Sfx.Unlock: return 0f;
                case Sfx.PathDraw: case Sfx.Coin: return 0.008f;       // these carry a pitch ladder of their own
                case Sfx.Thunder: return 0.14f;                         // no two strikes the same size
                default: return 0.03f;
            }
        }

        internal void PlaySfxAt(Sfx id, Vector3 worldPos, float volume)
        {
            Spatialise(worldPos, out float gain, out float pan);
            if (gain * volume < 0.02f) return;
            PlaySfx(id, volume * gain, 1f, pan);
        }

        internal void PlaySfx(Sfx id, float volume, float pitch, float pan)
        {
            int i = (int)id;
            if (i < 0 || i >= sfxClips.Length) return;
            AudioClip clip = sfxClips[i];
            if (clip == null || volume <= 0f) return;
            bool listenerPaused = AudioListener.pause;
            if (listenerPaused && !IsInterface(id)) return;

            float now = Time.unscaledTime;
            if (now - sfxLast[i] < MinInterval(id)) return;
            sfxLast[i] = now;

            // Built-in pitch ladders apply when the caller leaves pitch at 1; an explicit pitch is the caller's own contour.
            bool autoPitch = Mathf.Abs(pitch - 1f) < 0.001f;
            if (id == Sfx.PathStart) pathStep = -1;
            else if (id == Sfx.PathDraw)
            {
                // Ticks climb a pentatonic ladder along one stroke and fall back when the stroke pauses.
                pathStep = now - lastPathDraw > 0.5f ? 0 : Mathf.Min(pathStep + 1, Pentatonic.Length - 1);
                lastPathDraw = now;
                if (autoPitch) pitch = Mathf.Pow(2f, Pentatonic[Mathf.Max(0, pathStep)] / 12f);
            }
            else if (id == Sfx.Coin)
            {
                // Coins arriving in a streak walk up a major scale.
                coinCombo = now - lastCoin < 0.6f ? Mathf.Min(coinCombo + 1, MajorScale.Length - 1) : 0;
                lastCoin = now;
                if (autoPitch) pitch = Mathf.Pow(2f, MajorScale[coinCombo] / 12f);
            }
            float spread = Variation(id);
            if (spread > 0f) pitch *= 1f + UnityEngine.Random.Range(-spread, spread);
            pitch = Mathf.Clamp(pitch, 0.25f, 4f);

            int priority = Priority(id);
            int v = PickVoice(i, priority, now);
            if (v < 0) return;
            AudioSource src = voices[v].src;
            src.Stop();
            src.clip = clip;
            src.pitch = pitch;
            src.panStereo = Mathf.Clamp(pan, -1f, 1f);
            src.volume = Mathf.Clamp01(volume * SfxBus * master * sfx * (listenerPaused ? 1f : resumeFade));
            src.ignoreListenerPause = IsInterface(id);
            src.Play();
            voices[v].start = now; voices[v].end = now + clip.length / pitch + 0.03f;
            voices[v].priority = priority; voices[v].id = i;
        }

        /// <summary>Free voice if any; otherwise the oldest instance of the same sound (max 3), otherwise the oldest lowest-priority voice.</summary>
        int PickVoice(int id, int priority, float now)
        {
            int free = -1, same = 0, oldestSame = -1, victim = -1;
            for (int i = 0; i < voices.Length; i++)
            {
                if (now >= voices[i].end) { if (free < 0) free = i; continue; }
                if (voices[i].id == id)
                {
                    same++;
                    if (oldestSame < 0 || voices[i].start < voices[oldestSame].start) oldestSame = i;
                }
                if (victim < 0 || voices[i].priority < voices[victim].priority ||
                    (voices[i].priority == voices[victim].priority && voices[i].start < voices[victim].start)) victim = i;
            }
            if (same >= 3) return oldestSame;
            if (free >= 0) return free;
            return victim >= 0 && voices[victim].priority <= priority ? victim : -1;
        }

        /// <summary>
        /// Cheap stand-in for 3D audio. Pan from the horizontal screen position; loudness from how directly the camera
        /// looks down on the point, whether it is off-screen or behind the planet (assumed centred on the origin), and zoom.
        /// On-screen events never drop below about 40 %, so the player's own actions always land.
        /// </summary>
        void Spatialise(Vector3 pos, out float gain, out float pan)
        {
            gain = 1f; pan = 0f;
            if (cam == null)
            {
                if (Time.unscaledTime < camLookup) return;
                camLookup = Time.unscaledTime + 1f;
                // The world camera is deliberately not tagged MainCamera (see App), so Camera.main is normally null.
                cam = App.WorldCamera != null ? App.WorldCamera : Camera.main;
                if (cam == null) return;
            }
            Transform ct = cam.transform;
            Vector3 cp = ct.position, to = pos - cp;
            float dist = to.magnitude;
            if (dist < 1e-3f) return;
            Vector3 dir = to / dist;
            float fwd = Vector3.Dot(dir, ct.forward), side = Vector3.Dot(dir, ct.right), up = Vector3.Dot(dir, ct.up);
            float tanV = cam.orthographic ? 1f : Mathf.Tan(0.5f * cam.fieldOfView * Mathf.Deg2Rad);
            float tanH = tanV * Mathf.Max(0.1f, cam.aspect);
            float sx, sy;
            if (fwd > 0.05f) { sx = side / fwd / tanH; sy = up / fwd / tanV; }
            else { sx = side >= 0f ? 2.5f : -2.5f; sy = 0f; }
            pan = Mathf.Clamp(sx * 0.6f, -0.85f, 0.85f);
            float off = Mathf.Max(0f, Mathf.Max(Mathf.Abs(sx), Mathf.Abs(sy)) - 1f);
            gain = 1f / (1f + 1.5f * off);

            float r = pos.magnitude, camR = cp.magnitude;
            if (r > 1e-3f && camR > r * 1.001f)
            {
                float altitude = camR - r;
                gain *= 0.5f + 0.5f * Mathf.Clamp01(altitude / dist);
                if (Vector3.Dot(pos, cp) / (r * camR) < r / camR) gain *= 0.35f;     // over the horizon
            }
            gain *= Mathf.Lerp(1f, 0.75f, sm.zoom01);
        }

        // ------------------------------------------------------------ radio

        internal float SpeakRadio(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float lead = RadioVoiceSynth.JingleSeconds - JingleOverlap;
            if (!SfxReady || AudioListener.pause)
            {
                // Nothing can sound right now; still tell the caller how long the line takes so captions keep their timing.
                RadioPlan silent = RadioVoiceSynth.Plan(text);
                return silent.count == 0 ? 0f : lead + silent.seconds;
            }
            RadioSlot slot = null;
            for (int i = 0; i < radioSlots.Length && slot == null; i++)
                if (Interlocked.CompareExchange(ref radioSlots[i].busy, 1, 0) == 0) slot = radioSlots[i];
            slot ??= new RadioSlot { busy = 1 };       // both pooled buffers still rendering: rare, take a temporary one

            RadioPlan plan = RadioVoiceSynth.Plan(text, slot.plan);
            if (plan.count == 0) { slot.busy = 0; return 0f; }

            float now = Time.unscaledTime;
            sfxLast[(int)Sfx.RadioJingle] = -10f;       // a new announcement always gets its sting
            PlaySfx(Sfx.RadioJingle, 1f, 1f, 0f);
            radioSrc.Stop();
            int token = ++radioToken;
            radioStartDsp = AudioSettings.dspTime + lead;
            radioEnd = now + lead + plan.seconds;
            Task.Run(() =>
            {
                try
                {
                    int n = RadioVoiceSynth.Render(plan, slot.buffer);
                    finished.Enqueue(new Rendered { kind = 3, token = token, count = n, data = slot.buffer, slot = slot });
                }
                catch (Exception e) { slot.busy = 0; Debug.LogException(e); }
            });
            return lead + plan.seconds;
        }

        void OnRadioRendered(Rendered r)
        {
            if (r.token == radioToken && r.count > 0 && radioClip != null)
            {
                radioClip.SetData(r.data, 0);
                radioSrc.clip = radioClip;
                radioSrc.timeSamples = 0;
                radioSrc.volume = RadioBus * master * sfx;
                radioSrc.PlayScheduled(Math.Max(radioStartDsp, AudioSettings.dspTime + 0.02));
            }
            r.slot.busy = 0;
        }

        // ------------------------------------------------------------ pause / listener

        internal void SetUserPaused(bool paused)
        {
            userPaused = paused;
            ApplyPause();
        }

        void OnApplicationPause(bool paused)
        {
            appPaused = paused;
            ApplyPause();
            if (!paused) resumeFade = 0f;       // glide back in instead of blasting on resume
        }

        void ApplyPause() => AudioListener.pause = userPaused || appPaused;

        /// <summary>The game normally has an AudioListener on its camera. If none is active we provide one so sound never silently fails.</summary>
        void UpdateListener(float dt)
        {
            listenerCheck -= dt;
            if (listenerCheck > 0f) return;
            // Poll quickly at start-up and while our fallback is live (to yield as soon as the game brings its own), rarely otherwise.
            listenerCheck = listenerChecks++ < 3 || (ownListener != null && ownListener.enabled) ? 2f : 30f;
            bool other = false;
            AudioListener[] all = Resources.FindObjectsOfTypeAll<AudioListener>();
            for (int i = 0; i < all.Length; i++)
            {
                AudioListener l = all[i];
                if (l == null || l == ownListener || !l.isActiveAndEnabled || !l.gameObject.scene.IsValid()) continue;
                other = true; break;
            }
            if (other) { if (ownListener != null) ownListener.enabled = false; }
            else if (ownListener == null) ownListener = gameObject.AddComponent<AudioListener>();
            else ownListener.enabled = true;
        }
    }
}
