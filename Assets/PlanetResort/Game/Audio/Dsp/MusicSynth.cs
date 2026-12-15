// Generative soundtrack. Each track is pure data (tempo, key, chord chart, form); the melody is composed
// procedurally from motifs constrained to chord tones on strong beats and key-pentatonic passing notes elsewhere,
// then arranged for marimba / vibraphone / e-piano / nylon pluck / bass / light percussion and rendered to a
// seamless 32 kHz mono loop (notes and effect tails wrap around the loop point, so no crossfade is needed).
using System;
using System.Collections.Generic;

namespace PlanetResort.Game
{
    public enum MusicStyle { Bossa, LoFi, Exotica, Night }
    public enum LeadVoice { Marimba, Vibes, EPiano }

    [Flags]
    public enum MusicStem { Lead = 1, Comp = 2, Bass = 4, Drums = 8, Pad = 16, All = 31 }

    public sealed class TrackDef
    {
        public string id;           // stable key (also the Resources name of an authored replacement)
        public string name;
        public uint seed;
        public MusicStyle style;
        public LeadVoice lead;
        public bool menu;
        public int sp16;            // samples per sixteenth note at 32 kHz (tempo, exact to the sample)
        public float swing;         // fraction of a sixteenth by which off-sixteenths are delayed
        public int key;             // pitch class of the major key
        public string[] bars;       // chord chart, one entry per 4/4 bar; "Am7 D7" splits the bar evenly
        public int[] form;          // motif id (0..3) per two-bar slot
        public int leadCenter = 74; // MIDI note the melody hovers around
        public float reverbTime = 1.3f, reverbWet = 0.22f, echoWet = 0.1f;
        public float toneHz = 11000f;
        public float rms = 0.14f;

        public int Bars => bars.Length;
        public int Steps => bars.Length * 16;
        public int LoopSamples => Steps * sp16;
        public float Seconds => LoopSamples / (float)MusicSynth.SampleRate;
        public float Bpm => 60f * MusicSynth.SampleRate / (4f * sp16);
        public bool HasClubStem => style == MusicStyle.Night;
        /// <summary>The club stem runs at double time: two bars of the track = four club bars.</summary>
        public int ClubLoopSamples => 32 * sp16;
    }

    public struct Chord
    {
        public int root;        // pitch class
        public int[] tones;     // pitch classes, root first
        public bool Has(int pc) { for (int i = 0; i < tones.Length; i++) if (tones[i] == pc) return true; return false; }
    }

    public struct MelodyNote
    {
        public int step, len, midi;
        public float vel;
        public bool strong;
    }

    public static class MusicSynth
    {
        public const int SampleRate = 32000;
        public const int MenuTrack = 0;
        public static readonly int[] DayTracks = { 1, 2, 3 };
        public static readonly int[] NightTracks = { 4, 5 };

        static readonly int[] Form16 = { 0, 1, 0, 2, 3, 1, 0, 2 };
        static readonly int[] Form20 = { 0, 1, 0, 2, 3, 1, 3, 2, 0, 2 };
        static readonly int[] Form12 = { 0, 1, 0, 2, 3, 2 };

        public static readonly TrackDef[] Tracks =
        {
            new TrackDef
            {
                id = "Menu", name = "Welcome to Planet Resort", seed = 11, style = MusicStyle.Bossa, lead = LeadVoice.Marimba, menu = true,
                sp16 = 4800, key = 5, form = Form16, leadCenter = 74,
                bars = new[] { "Fmaj7", "Dm7", "Gm7", "C7", "Fmaj7", "Dm7", "Gm7", "C7", "Bbmaj7", "Am7", "Gm7", "C7", "Bbmaj7", "Am7 Dm7", "Gm7 C7", "F6/9" },
            },
            new TrackDef
            {
                id = "Day1", name = "Sun Lounger Bossa", seed = 23, style = MusicStyle.Bossa, lead = LeadVoice.Vibes,
                sp16 = 5200, key = 2, form = Form16, leadCenter = 74,
                bars = new[] { "Dmaj7", "Dmaj7", "E9", "E9", "Em7", "A7", "Dmaj7", "Em7 A7", "Gmaj7", "Gmaj7", "F#m7", "Bm7", "Em7", "A7", "D6/9", "Em7 A7" },
            },
            new TrackDef
            {
                id = "Day2", name = "Poolside Lo-fi", seed = 37, style = MusicStyle.LoFi, lead = LeadVoice.EPiano,
                sp16 = 6000, swing = 0.16f, key = 10, form = Form16, leadCenter = 74, toneHz = 8000f, reverbTime = 1.5f, reverbWet = 0.25f, echoWet = 0.14f,
                bars = new[] { "Ebmaj9", "Dm7", "Cm9", "F7", "Ebmaj9", "Dm7 Gm7", "Cm9 F7", "Bbmaj7", "Ebmaj9", "Dm7", "Cm9", "F7", "Ebmaj9", "Dm7 Gm7", "Cm9 F7", "Bbmaj7" },
            },
            new TrackDef
            {
                id = "Day3", name = "Coconut Stroll", seed = 51, style = MusicStyle.Exotica, lead = LeadVoice.Marimba,
                sp16 = 4400, key = 7, form = Form20, leadCenter = 76,
                bars = new[] { "G6/9", "G6/9", "Am7", "D7", "G6/9", "Em7", "Am7", "D7", "Cmaj7", "Cm6", "Bm7", "E7", "Am7", "D7", "G6/9", "D7", "Cmaj7", "Bm7", "Am7 D7", "G6/9" },
            },
            new TrackDef
            {
                id = "Night1", name = "Lagoon After Dark", seed = 67, style = MusicStyle.Night, lead = LeadVoice.Vibes,
                sp16 = 8000, key = 3, form = Form12, leadCenter = 75, toneHz = 8500f, reverbTime = 2.8f, reverbWet = 0.4f, echoWet = 0.2f, rms = 0.12f,
                bars = new[] { "Ebmaj9", "Abmaj7", "Ebmaj9", "Abmaj7", "Cm9", "Abmaj7", "Fm9", "Bb7sus", "Ebmaj9", "Abmaj7", "Fm9", "Bb7sus" },
            },
            new TrackDef
            {
                id = "Night2", name = "Moon Pool", seed = 83, style = MusicStyle.Night, lead = LeadVoice.Vibes,
                sp16 = 7500, key = 9, form = Form12, leadCenter = 76, toneHz = 8500f, reverbTime = 3.0f, reverbWet = 0.42f, echoWet = 0.22f, rms = 0.12f,
                bars = new[] { "Amaj9", "F#m9", "Dmaj9", "Dmaj9", "Amaj9", "F#m9", "Bm9", "E7sus", "Dmaj9", "Amaj9", "Bm9", "E7sus" },
            },
        };

        // ---------------------------------------------------------------- harmony

        static readonly int[] MajorPent = { 0, 2, 4, 7, 9 };

        static int[] Quality(string q)
        {
            switch (q)
            {
                case "maj7": return new[] { 0, 4, 7, 11 };
                case "maj9": return new[] { 0, 4, 7, 11, 14 };
                case "6/9": return new[] { 0, 4, 7, 9, 14 };
                case "6": return new[] { 0, 4, 7, 9 };
                case "m7": return new[] { 0, 3, 7, 10 };
                case "m9": return new[] { 0, 3, 7, 10, 14 };
                case "m6": return new[] { 0, 3, 7, 9 };
                case "7": return new[] { 0, 4, 7, 10 };
                case "9": return new[] { 0, 4, 7, 10, 14 };
                case "7sus": return new[] { 0, 5, 7, 10 };
                case "": return new[] { 0, 4, 7 };
                default: throw new ArgumentException("Unknown chord quality '" + q + "'");
            }
        }

        public static Chord ParseChord(string s)
        {
            int pc;
            switch (s[0])
            {
                case 'C': pc = 0; break;
                case 'D': pc = 2; break;
                case 'E': pc = 4; break;
                case 'F': pc = 5; break;
                case 'G': pc = 7; break;
                case 'A': pc = 9; break;
                case 'B': pc = 11; break;
                default: throw new ArgumentException("Bad chord '" + s + "'");
            }
            int i = 1;
            if (s.Length > 1 && s[1] == '#') { pc++; i++; }
            else if (s.Length > 1 && s[1] == 'b') { pc--; i++; }
            pc = (pc + 12) % 12;
            int[] iv = Quality(s.Substring(i));
            var tones = new int[iv.Length];
            for (int k = 0; k < iv.Length; k++) tones[k] = (pc + iv[k]) % 12;
            return new Chord { root = pc, tones = tones };
        }

        /// <summary>Chord index per sixteenth step for the whole loop.</summary>
        public static void Timeline(TrackDef d, out int[] stepChord, out Chord[] chords)
        {
            var list = new List<Chord>();
            stepChord = new int[d.Steps];
            for (int bar = 0; bar < d.Bars; bar++)
            {
                string[] parts = d.bars[bar].Split(' ');
                int per = 16 / parts.Length;
                for (int p = 0; p < parts.Length; p++)
                {
                    list.Add(ParseChord(parts[p]));
                    for (int s = 0; s < per; s++) stepChord[bar * 16 + p * per + s] = list.Count - 1;
                }
            }
            chords = list.ToArray();
        }

        /// <summary>A melody pitch class that would grate against the chord: a semitone above a chord tone or below its root.</summary>
        public static bool IsAvoid(int pc, in Chord c)
        {
            if (c.Has(pc)) return false;
            for (int i = 0; i < c.tones.Length; i++) if ((pc - c.tones[i] + 12) % 12 == 1) return true;
            return (c.root - pc + 12) % 12 == 1;
        }

        static bool InPent(int pc, int key)
        {
            int rel = (pc - key + 12) % 12;
            for (int i = 0; i < MajorPent.Length; i++) if (MajorPent[i] == rel) return true;
            return false;
        }

        // ---------------------------------------------------------------- melody

        // Two-bar rhythm cells: pairs of (start step 0..31, length in sixteenths).
        static readonly int[][] Rhythms =
        {
            new[] { 0, 3, 3, 3, 6, 2, 8, 6, 18, 2, 20, 2, 22, 4, 26, 6 },          // 0 theme: syncopated call
            new[] { 0, 2, 2, 2, 4, 4, 10, 2, 12, 4, 16, 3, 19, 3, 22, 2, 24, 8 },  // 1 answer
            new[] { 2, 2, 4, 2, 6, 6, 12, 2, 14, 4, 20, 2, 22, 2, 24, 8 },         // 2 pickup phrase
            new[] { 0, 6, 6, 2, 8, 8, 16, 12 },                                     // 3 cadence
            new[] { 0, 3, 3, 3, 6, 4, 10, 2, 12, 4, 16, 3, 19, 3, 22, 4, 28, 4 },  // 4 lift
            new[] { 0, 8, 12, 4, 16, 6, 22, 2, 24, 8 },                             // 5 night call
            new[] { 4, 4, 8, 8, 20, 4, 24, 8 },                                     // 6 night answer
            new[] { 0, 12, 16, 4, 20, 12 },                                         // 7 night cadence
            new[] { 0, 4, 6, 2, 8, 2, 10, 6, 18, 2, 20, 4, 26, 2, 28, 4 },         // 8 lo-fi lazy
            new[] { 2, 2, 4, 4, 10, 2, 12, 4, 16, 6, 24, 4, 28, 4 },               // 9 lo-fi answer
        };

        static int[] MotifRhythms(TrackDef d)
        {
            switch (d.style)
            {
                case MusicStyle.LoFi: return new[] { 8, 9, 3, 1 };
                case MusicStyle.Exotica: return new[] { 2, 0, 3, 4 };
                case MusicStyle.Night: return new[] { 5, 6, 7, 5 };
                default: return d.menu ? new[] { 0, 1, 3, 4 } : new[] { 1, 2, 3, 0 };
            }
        }

        static readonly int[] Up = { 1, 1, 2, 1, -1 }, Down = { -1, -1, -2, 1, -1 }, Fall = { -1, -1, -2, -1, 1 };
        static readonly int[] AnchorOffset = { 0, 2, 0, 5 };

        static void BuildPool(in Chord c, int key, bool strong, int lo, int hi, List<int> pool)
        {
            pool.Clear();
            for (int m = lo; m <= hi; m++)
            {
                int pc = m % 12;
                if (c.Has(pc) || (!strong && InPent(pc, key) && !IsAvoid(pc, c))) pool.Add(m);
            }
        }

        static int Nearest(List<int> pool, int midi)
        {
            int best = 0, bd = int.MaxValue;
            for (int i = 0; i < pool.Count; i++) { int dd = Math.Abs(pool[i] - midi); if (dd < bd) { bd = dd; best = i; } }
            return best;
        }

        public static List<MelodyNote> ComposeMelody(TrackDef d, int[] stepChord, Chord[] chords)
        {
            var rng = new Noise(d.seed);
            int[] tmpl = MotifRhythms(d);
            var moves = new int[4][];
            for (int m = 0; m < 4; m++)
            {
                int cnt = Rhythms[tmpl[m]].Length / 2;
                var mv = new int[cnt];
                for (int j = 1; j < cnt; j++)
                {
                    int[] set = m == 2 ? Fall : (j <= cnt / 2 ? Up : Down);
                    mv[j] = set[rng.Range(0, set.Length)];
                }
                if (m == 0 && cnt > 2) mv[1] = 2;        // signature leap that makes the theme recognisable
                moves[m] = mv;
            }

            var notes = new List<MelodyNote>();
            var pool = new List<int>();
            int lo = d.leadCenter - 9, hi = d.leadCenter + 10;
            for (int slot = 0; slot < d.form.Length; slot++)
            {
                int m = d.form[slot];
                int[] r = Rhythms[tmpl[m]];
                int cnt = r.Length / 2, cur = d.leadCenter + AnchorOffset[m], prev = -1;
                for (int j = 0; j < cnt; j++)
                {
                    int step = slot * 32 + r[2 * j], len = r[2 * j + 1];
                    if (step >= d.Steps) break;
                    Chord c = chords[stepChord[step]];
                    bool last = j == cnt - 1;
                    bool strong = r[2 * j] % 8 == 0 || len >= 4 || last;
                    BuildPool(c, d.key, strong, lo, hi, pool);
                    int idx = Nearest(pool, cur);
                    if (j > 0)
                    {
                        // Step through the pool; bounce off the ends of the range instead of sticking to them.
                        int want = idx + moves[m][j];
                        if (want < 0 || want >= pool.Count) want = idx - moves[m][j];
                        idx = Math.Max(0, Math.Min(pool.Count - 1, want));
                        // Never the same pitch three times running: lean back towards the centre of the range.
                        if (pool[idx] == cur && cur == prev && pool.Count > 1)
                            idx = pool[idx] > d.leadCenter ? Math.Max(0, idx - 1) : Math.Min(pool.Count - 1, idx + 1);
                    }
                    int midi = pool[idx];
                    if (last && m == 2)
                    {
                        // Cadence: settle on the root or third of the chord under the final long note.
                        int best = midi, bd = int.MaxValue;
                        for (int p = lo; p <= hi; p++)
                        {
                            int pc = p % 12;
                            if (pc != c.tones[0] && pc != c.tones[1]) continue;
                            int dd = Math.Abs(p - cur);
                            if (dd < bd) { bd = dd; best = p; }
                        }
                        midi = best;
                    }
                    prev = cur; cur = midi;
                    notes.Add(new MelodyNote { step = step, len = len, midi = midi, strong = strong, vel = (strong ? 0.88f : 0.7f) + rng.Range(-0.07f, 0.07f) });
                }
            }

            // Keep the line monophonic and never let a held note turn sour when the chord changes underneath it.
            for (int i = 0; i < notes.Count; i++)
            {
                MelodyNote nt = notes[i];
                int max = (i + 1 < notes.Count ? notes[i + 1].step : d.Steps) - nt.step;
                if (nt.len > max) nt.len = max;
                int start = stepChord[nt.step];
                for (int s = 1; s < nt.len; s++)
                {
                    int ci = stepChord[(nt.step + s) % d.Steps];
                    if (ci != start && IsAvoid(nt.midi % 12, chords[ci])) { nt.len = s; break; }
                }
                notes[i] = nt;
            }
            return notes;
        }

        // ---------------------------------------------------------------- arrangement helpers

        static int Pos(TrackDef d, int gstep, ref Noise rng, float jitterMs)
        {
            int p = gstep * d.sp16;
            if ((gstep & 1) == 1) p += (int)(d.swing * d.sp16);
            if (jitterMs > 0f) p += (int)(rng.Range(-jitterMs, jitterMs) * 0.001f * SampleRate);
            return p;
        }

        /// <summary>Close voicing: every chord tone placed in the octave window around `center`, so voice leading is automatic.</summary>
        static int[] Voicing(in Chord c, int center)
        {
            int from = c.tones.Length > 4 ? 1 : 0;      // drop the root of ninth chords, the bass has it
            var v = new int[c.tones.Length - from];
            for (int i = 0; i < v.Length; i++)
            {
                int off = ((c.tones[i + from] - center) % 12 + 12) % 12;
                if (off > 5) off -= 12;
                v[i] = center + off;
            }
            Array.Sort(v);
            return v;
        }

        static int BassNote(int pc) => 36 + pc;                 // C2 .. B2
        static int Fifth(int bass) => bass + 7 > 47 ? bass - 5 : bass + 7;

        // ---------------------------------------------------------------- rendering

        public static float[] Render(TrackDef d, MusicStem stems = MusicStem.All)
        {
            const int sr = SampleRate;
            int n = d.LoopSamples;
            var dry = new float[n];
            var send = new float[n];
            var bus = new Bus(dry, sr, true, send);
            Timeline(d, out int[] tl, out Chord[] chords);
            var rng = new Noise(d.seed ^ 0xA5A5u);
            var voicings = new int[chords.Length][];
            for (int i = 0; i < chords.Length; i++) voicings[i] = Voicing(chords[i], 62);

            if ((stems & MusicStem.Lead) != 0) RenderLead(d, bus, ComposeMelody(d, tl, chords), ref rng);
            if ((stems & MusicStem.Comp) != 0) RenderComp(d, bus, tl, voicings, ref rng);
            if ((stems & MusicStem.Bass) != 0) RenderBass(d, bus, tl, chords, ref rng);
            if ((stems & MusicStem.Drums) != 0) RenderDrums(d, bus, ref rng);
            if ((stems & MusicStem.Pad) != 0) RenderPad(d, bus, tl, voicings);

            // Echo + reverb on the send bus. Run the tail of the loop through first so the wet signal wraps seamlessly.
            var rv = new Reverb(sr, d.reverbTime, 0.5f, 20f);
            var dl = new FeedbackDelay(3 * d.sp16, 0.33f, 2600f, sr);
            int warm = Math.Min(n, sr * 6);
            for (int i = n - warm; i < n; i++) { float e = dl.Process(send[i]); rv.Process(send[i] + e * 0.6f); }
            for (int i = 0; i < n; i++)
            {
                float s = send[i], e = dl.Process(s);
                dry[i] += rv.Process(s + e * 0.6f) * d.reverbWet + e * d.echoWet;
            }
            if (stems != MusicStem.All) return dry;      // raw stem for the harness' balance report
            Master(dry, sr, d.rms, d.toneHz);
            return dry;
        }

        /// <summary>Loop-safe master chain: rumble filter, gentle top roll-off, loudness target, look-ahead limiter.</summary>
        static void Master(float[] x, int sr, float rms, float toneHz)
        {
            int n = x.Length;
            var hp = Biquad.HighPass(32f, 0.707f, sr);
            var lp = new OnePole(toneHz, sr);
            for (int i = Math.Max(0, n - sr / 2); i < n; i++) lp.Lp(hp.Process(x[i]));
            for (int i = 0; i < n; i++) x[i] = lp.Lp(hp.Process(x[i]));
            Dsp.NormalizeRms(x, rms);
            Dsp.Limit(x, 0.88f, sr, 5f, 160f, true);
            if (Dsp.Peak(x) > 0.93f) Dsp.NormalizePeak(x, 0.93f);
        }

        static void RenderLead(TrackDef d, in Bus bus, List<MelodyNote> mel, ref Noise rng)
        {
            float stepSec = d.sp16 / (float)SampleRate;
            bool night = d.style == MusicStyle.Night;
            for (int i = 0; i < mel.Count; i++)
            {
                MelodyNote nt = mel[i];
                int pos = Pos(d, nt.step, ref rng, 5f);
                float dur = nt.len * stepSec * 0.95f, hz = Dsp.MidiToHz(nt.midi);
                bool secB = nt.step >= d.Steps / 2;
                switch (d.lead)
                {
                    case LeadVoice.Marimba:
                        Inst.Marimba(bus, pos, hz, nt.vel, 0.5f, 0.35f, 0.55f);
                        if (nt.len >= 6)        // roll on long notes, as a player would
                            for (int k = 2; k < nt.len - 1; k += 2)
                                Inst.Marimba(bus, Pos(d, nt.step + k, ref rng, 6f), hz, nt.vel * 0.5f, 0.5f, 0.35f, 0.3f);
                        if (secB) Inst.Vibes(bus, pos, hz, dur, nt.vel, 0.13f, 0.4f);
                        break;
                    case LeadVoice.Vibes:
                        Inst.Vibes(bus, pos, hz, dur, nt.vel, 0.36f, night ? 0.8f : 0.45f, night ? 3.2f : 4.6f, night ? 0.22f : 0.16f);
                        if (secB && !night) Inst.Marimba(bus, pos, hz * 2f, nt.vel * 0.8f, 0.14f, 0.4f, 0.4f);
                        break;
                    default:
                        Inst.EPiano(bus, pos, hz, dur, nt.vel, 0.42f, 0.4f);
                        if (secB) Inst.Vibes(bus, pos, hz, dur, nt.vel, 0.11f, 0.5f);
                        break;
                }
            }
        }

        static readonly int[] BossaComp = { 0, 6, 12, 18, 24, 28 };

        static void RenderComp(TrackDef d, in Bus bus, int[] tl, int[][] voicings, ref Noise rng)
        {
            float stepSec = d.sp16 / (float)SampleRate;
            int steps = d.Steps;
            for (int g = 0; g < steps; g++)
            {
                int s = g % 16, s2 = g % 32;
                int[] v = voicings[tl[g]];
                bool chordStart = g == 0 || tl[g - 1] != tl[g];
                switch (d.style)
                {
                    case MusicStyle.Bossa:
                        if (Array.IndexOf(BossaComp, s2) >= 0)
                        {
                            float vel = (s2 == 0 || s2 == 18 ? 0.7f : 0.55f) + rng.Range(-0.06f, 0.06f);
                            int pos = Pos(d, g, ref rng, 4f);
                            for (int k = 0; k < v.Length; k++)      // quick thumb-to-finger strum
                                Inst.Pluck(bus, pos + k * 150, Dsp.MidiToHz(v[k]), 0.4f, vel, 0.3f, 0.2f, 0.45f, (uint)(g * 7 + k));
                        }
                        if (chordStart)
                        {
                            int len = 1; while (len < 16 && g + len < steps && tl[g + len] == tl[g]) len++;
                            for (int k = 0; k < v.Length; k++) Inst.EPiano(bus, Pos(d, g, ref rng, 3f), Dsp.MidiToHz(v[k]), len * stepSec * 0.9f, 0.5f, 0.16f, 0.3f);
                        }
                        break;
                    case MusicStyle.LoFi:
                        if (s == 0 || s == 6 || s == 10 || (chordStart && s == 8))
                        {
                            float vel = s == 6 ? 0.45f : 0.65f + rng.Range(-0.05f, 0.05f);
                            float len = (s == 6 ? 2f : 5f) * stepSec;
                            int pos = Pos(d, g, ref rng, 7f);
                            for (int k = 0; k < v.Length; k++) Inst.EPiano(bus, pos + k * 260, Dsp.MidiToHz(v[k]), len, vel, 0.17f, 0.3f);
                        }
                        break;
                    case MusicStyle.Exotica:
                        if (s == 4 || s == 12)
                            for (int k = 0; k < v.Length; k++) Inst.EPiano(bus, Pos(d, g, ref rng, 4f), Dsp.MidiToHz(v[k]), 2f * stepSec, 0.6f, 0.2f, 0.3f);
                        if ((s & 1) == 0)       // ukulele-style ostinato up and down the chord
                        {
                            int[] order = { 0, 1, 2, 3, 2, 1, 2, 3 };
                            int k = Math.Min(v.Length - 1, order[(s / 2) % 8]);
                            Inst.Pluck(bus, Pos(d, g, ref rng, 4f), Dsp.MidiToHz(v[k] + 12), 0.3f, 0.5f + (s % 8 == 0 ? 0.15f : 0f), 0.3f, 0.25f, 0.7f, (uint)(g * 13 + 1));
                        }
                        break;
                    default:                // night: slow rising arpeggio of the chord
                        if ((s & 3) == 0)
                        {
                            int k = Math.Min(v.Length - 1, s / 4);
                            Inst.EPiano(bus, Pos(d, g, ref rng, 8f), Dsp.MidiToHz(v[k]), 7f * stepSec, 0.5f + rng.Range(-0.05f, 0.05f), 0.2f, 0.55f);
                        }
                        break;
                }
            }
        }

        static void RenderBass(TrackDef d, in Bus bus, int[] tl, Chord[] chords, ref Noise rng)
        {
            float stepSec = d.sp16 / (float)SampleRate;
            // Small speakers drop the fundamental anyway, so the bass must not own the loudness budget.
            float gain = d.style == MusicStyle.LoFi ? 0.27f : (d.style == MusicStyle.Night ? 0.36f : 0.33f);
            for (int g = 0; g < d.Steps; g++)
            {
                int s = g % 16;
                int root = BassNote(chords[tl[g]].root), fifth = Fifth(root);
                bool change8 = s == 8 && tl[g - 1] != tl[g];
                int note = -1; float len = 0f, vel = 0f;
                switch (d.style)
                {
                    case MusicStyle.Bossa:
                    case MusicStyle.Exotica:
                        if (s == 0) { note = root; len = 5.5f; vel = 0.9f; }
                        else if (s == 6 || s == 14) { note = fifth; len = 1.8f; vel = 0.62f; }
                        else if (s == 8) { note = root; len = 5.5f; vel = 0.8f; }
                        break;
                    case MusicStyle.LoFi:
                        if (s == 0) { note = root; len = 7f; vel = 0.9f; }
                        else if (change8) { note = root; len = 6f; vel = 0.85f; }
                        else if (s == 10) { note = root; len = 1.6f; vel = 0.55f; }
                        else if (s == 12) { note = fifth; len = 3.5f; vel = 0.7f; }
                        break;
                    default:
                        if (s == 0) { note = root; len = 13f; vel = 0.8f; }
                        else if (change8) { note = root; len = 6f; vel = 0.75f; }
                        break;
                }
                if (note >= 0) Inst.Bass(bus, Pos(d, g, ref rng, 3f), Dsp.MidiToHz(note), len * stepSec, vel + rng.Range(-0.04f, 0.04f), gain);
            }
        }

        static readonly int[] BossaClave = { 0, 6, 12, 20, 26 }, SonClave = { 0, 6, 12, 20, 24 };
        static readonly float[] ShakerAccent = { 0.55f, 0.3f, 0.8f, 0.35f };

        static void RenderDrums(TrackDef d, in Bus bus, ref Noise rng)
        {
            int steps = d.Steps;
            for (int g = 0; g < steps; g++)
            {
                int s = g % 16, s2 = g % 32, bar = g / 16;
                bool lastBar = bar == d.Bars - 1;
                uint seed = (uint)(g * 31 + 5);
                float hv = rng.Range(-0.06f, 0.06f);
                switch (d.style)
                {
                    case MusicStyle.Bossa:
                        if (s == 0 || s == 8) Inst.Kick(bus, Pos(d, g, ref rng, 2f), (s == 0 ? 0.8f : 0.7f) + hv, 0.5f);
                        if (s == 6 || s == 14) Inst.Kick(bus, Pos(d, g, ref rng, 2f), 0.45f + hv, 0.5f);
                        if (Array.IndexOf(BossaClave, s2) >= 0) Inst.Rim(bus, Pos(d, g, ref rng, 3f), 0.7f + hv, 0.16f, 0.3f);
                        if (bar >= 2 || d.menu) Inst.Shaker(bus, Pos(d, g, ref rng, 3f), ShakerAccent[s & 3] + hv, 0.1f, 0.1f, seed);
                        if (d.menu && (s == 12 || s == 14)) Inst.Conga(bus, Pos(d, g, ref rng, 4f), 196f, 0.6f + hv, 0.2f, 0.25f, false, seed);
                        if (d.menu && s == 4) Inst.Conga(bus, Pos(d, g, ref rng, 4f), 262f, 0.5f + hv, 0.18f, 0.25f, true, seed);
                        break;
                    case MusicStyle.LoFi:
                        if (s == 0) Inst.Kick(bus, Pos(d, g, ref rng, 3f), 0.9f + hv, 0.55f, 105f, 44f, 0.11f);
                        if (s == 7 || s == 10) Inst.Kick(bus, Pos(d, g, ref rng, 5f), (s == 7 ? 0.45f : 0.7f) + hv, 0.55f, 105f, 44f, 0.11f);
                        if (s == 4 || s == 12) Inst.Brush(bus, Pos(d, g, ref rng, 6f), 0.7f + hv, 0.2f, 0.25f, seed);
                        if ((s & 1) == 0) Inst.Hat(bus, Pos(d, g, ref rng, 5f), ((s & 3) == 0 ? 0.6f : 0.38f) + hv, 0.07f, 0.1f, false, seed);
                        if (s == 15) Inst.Hat(bus, Pos(d, g, ref rng, 5f), 0.25f, 0.07f, 0.1f, false, seed);
                        break;
                    case MusicStyle.Exotica:
                        if (s == 0 || s == 8) Inst.Kick(bus, Pos(d, g, ref rng, 2f), (s == 0 ? 0.7f : 0.5f) + hv, 0.5f);
                        if (s == 4) Inst.Conga(bus, Pos(d, g, ref rng, 4f), 262f, 0.6f + hv, 0.28f, 0.25f, true, seed);
                        if (s == 7) Inst.Conga(bus, Pos(d, g, ref rng, 4f), 262f, 0.3f + hv, 0.28f, 0.25f, false, seed);
                        if (s == 12 || s == 14) Inst.Conga(bus, Pos(d, g, ref rng, 4f), 190f, (s == 12 ? 0.7f : 0.6f) + hv, 0.3f, 0.25f, false, seed);
                        if (Array.IndexOf(SonClave, s2) >= 0) Inst.Wood(bus, Pos(d, g, ref rng, 3f), 2400f, 0.6f + hv, 0.1f, 0.35f, 0.02f);
                        if (bar >= 2) Inst.Shaker(bus, Pos(d, g, ref rng, 3f), ShakerAccent[s & 3] + hv, 0.09f, 0.1f, seed);
                        break;
                    default:
                        if (s == 0) Inst.Kick(bus, Pos(d, g, ref rng, 3f), 0.6f + hv, 0.65f, 95f, 42f, 0.12f);
                        if (s == 10 && (bar & 1) == 1) Inst.Kick(bus, Pos(d, g, ref rng, 3f), 0.4f + hv, 0.65f, 95f, 42f, 0.12f);
                        if (s == 8) Inst.Rim(bus, Pos(d, g, ref rng, 4f), 0.5f + hv, 0.25f, 0.9f);
                        if (bar >= 2 && (s & 1) == 0) Inst.Shaker(bus, Pos(d, g, ref rng, 4f), ((s & 3) == 0 ? 0.3f : 0.5f) + hv, 0.12f, 0.3f, seed);
                        break;
                }
                // Turnaround fill into the loop point.
                if (lastBar && d.style != MusicStyle.Night && (s == 10 || s == 12 || s == 13 || s == 14))
                    Inst.Conga(bus, Pos(d, g, ref rng, 3f), s < 13 ? 230f : 185f, 0.4f + 0.09f * (s - 10), 0.2f, 0.3f, s == 13, seed + 9);
            }
            if (d.style == MusicStyle.LoFi)
            {
                // Vinyl crackle: sparse soft ticks, wrapped so the loop stays seamless.
                int count = (int)(d.Seconds * 7f);
                for (int i = 0; i < count; i++)
                    Inst.Click(bus, rng.Range(0, d.LoopSamples), rng.Range(0.006f, 0.02f), rng.Range(2500f, 6500f), (uint)(900 + i), 1.5f);
            }
        }

        static void RenderPad(TrackDef d, in Bus bus, int[] tl, int[][] voicings)
        {
            float stepSec = d.sp16 / (float)SampleRate;
            bool night = d.style == MusicStyle.Night, lofi = d.style == MusicStyle.LoFi;
            int steps = d.Steps;
            for (int g = 0; g < steps; g++)
            {
                if (g != 0 && tl[g - 1] == tl[g]) continue;
                bool secB = g >= steps / 2;
                if (!night && !lofi && !secB) continue;        // day tracks open up with a pad in the second half
                int len = 1; while (g + len < steps && tl[g + len] == tl[g]) len++;
                int[] v = voicings[tl[g]];
                float gain = night ? 0.085f : (lofi ? 0.05f : 0.045f);
                for (int k = 0; k < v.Length; k++)
                    Inst.Pad(bus, g * d.sp16, Dsp.MidiToHz(v[k]), len * stepSec, gain, 0.5f, night ? 900f : 1300f, night ? 0.6f : 0.35f, night ? 1.2f : 0.7f);
                if (night) Inst.Pad(bus, g * d.sp16, Dsp.MidiToHz(v[v.Length - 1] + 12), len * stepSec, 0.03f, 0.7f, 1600f, 0.9f, 1.4f);
            }
        }

        /// <summary>
        /// "Club next door" stem for a night track: four-on-the-floor kick, off-beat bass on the tonic and muffled hats at
        /// double time. Its length divides the night loop exactly, so both stay in phase when started together.
        /// </summary>
        public static float[] RenderClub(TrackDef d)
        {
            const int sr = SampleRate;
            int c16 = d.sp16 / 2, n = d.ClubLoopSamples;
            var x = new float[n];
            var hats = new float[n];
            var bus = new Bus(x, sr, true);
            var hbus = new Bus(hats, sr, true);
            var rng = new Noise(d.seed * 3u + 1u);
            int tonic = BassNote(d.key);
            float stepSec = c16 / (float)sr;
            for (int g = 0; g < 64; g++)
            {
                int s = g % 16, bar = g / 16, pos = g * c16;
                if ((s & 3) == 0) Inst.Kick(bus, pos, 0.9f, 0.9f, 96f, 42f, 0.12f);
                if ((s & 3) == 2)
                {
                    int note = tonic;
                    if (bar == 3 && s == 14) note = Fifth(tonic);
                    else if (bar == 1 && s == 14) note = tonic + 12 > 50 ? tonic : tonic + 12;
                    Inst.Bass(bus, pos, Dsp.MidiToHz(note), 1.7f * stepSec, 0.8f + rng.Range(-0.04f, 0.04f), 0.75f);
                    Inst.Hat(hbus, pos, 0.6f + rng.Range(-0.08f, 0.08f), 0.5f, 0f, bar == 3 && s == 14, (uint)(g + 400));
                }
                else if ((s & 1) == 1) Inst.Hat(hbus, pos, 0.2f, 0.5f, 0f, false, (uint)(g + 500));
                if (s == 4 || s == 12) Inst.Brush(bus, pos, 0.6f, 0.5f, 0f, (uint)(g + 600));
            }
            // Heard through a wall: everything low-passed, with only a hint of the hats left on top.
            var lp = new Svf(); lp.Set(1300f, 0.7f, sr);
            var hlp = new Svf(); hlp.Set(4200f, 0.7f, sr);
            var hp = Biquad.HighPass(34f, 0.707f, sr);
            for (int pass = 0; pass < 2; pass++)
            {
                int from = pass == 0 ? Math.Max(0, n - sr / 2) : 0;
                for (int i = from; i < n; i++)
                {
                    float v = hp.Process(lp.Process(x[i], FilterKind.LowPass)) + hlp.Process(hats[i], FilterKind.LowPass) * 0.22f;
                    if (pass == 1) x[i] = v;
                }
            }
            Dsp.NormalizeRms(x, 0.13f);
            Dsp.Limit(x, 0.88f, sr, 5f, 120f, true);
            if (Dsp.Peak(x) > 0.93f) Dsp.NormalizePeak(x, 0.93f);
            return x;
        }
    }
}
