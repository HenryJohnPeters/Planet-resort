// The resort radio DJ: a jingle, then "animalese"-style gibberish whose rhythm, vowels and intonation follow the
// real text (rising on '?', excited on '!', falling on '.'), squeezed through a small-speaker band-pass and a light
// bit-crush. Planning is cheap and synchronous (so the caller learns the duration at once); rendering runs on a worker.
using System;

namespace PlanetResort.Game
{
    public struct RadioSyllable
    {
        public float time, dur, hz, hzEnd, amp;
        public byte vowel;      // 0..4 = a e i o u
        public bool burst;      // leading consonant noise
    }

    public sealed class RadioPlan
    {
        public RadioSyllable[] syl = new RadioSyllable[RadioVoiceSynth.MaxSyllables];
        public int count;
        public float seconds;
    }

    public static class RadioVoiceSynth
    {
        public const int SampleRate = 22050;
        public const float MaxSeconds = 4f;
        public const float SyllablesPerSecond = 14f;
        public const float JingleSeconds = 0.8f;
        public const int MaxSyllables = 64;
        public const float BaseHz = 235f;
        const float Tail = 0.12f;

        public static int MaxSamples => (int)((MaxSeconds + Tail + 0.05f) * SampleRate);

        // Formant pairs for a e i o u, nudged up for a small cartoon voice.
        static readonly float[] F1 = { 850f, 520f, 330f, 520f, 370f };
        static readonly float[] F2 = { 1350f, 2000f, 2500f, 950f, 850f };

        [ThreadStatic] static int[] tokKind;      // 0 syllable, 1 pause
        [ThreadStatic] static float[] tokValue;   // pause length in syllable units
        [ThreadStatic] static byte[] tokFlags;    // syllable: bit0-2 vowel, bit3 burst, bit4 word start, bit5 sentence end; +terminator in tokTerm
        [ThreadStatic] static char[] tokTerm;

        static int VowelIndex(char c)
        {
            switch (c)
            {
                case 'a': case 'à': case 'á': case 'â': case 'ä': case 'ã': case 'å': case 'æ': return 0;
                case 'e': case 'è': case 'é': case 'ê': case 'ë': return 1;
                case 'i': case 'y': case 'ì': case 'í': case 'î': case 'ï': return 2;
                case 'o': case 'ò': case 'ó': case 'ô': case 'ö': case 'õ': case 'ø': return 3;
                case 'u': case 'ù': case 'ú': case 'û': case 'ü': return 4;
                default: return -1;
            }
        }

        static bool IsBurst(char c) => c == 'p' || c == 't' || c == 'k' || c == 'b' || c == 'd' || c == 'g' || c == 's' || c == 'f' || c == 'c' || c == 'z' || c == 'x' || c == 'j';

        /// <summary>Lays the text out as timed, pitched syllables. Deterministic for a given string.</summary>
        public static RadioPlan Plan(string text, RadioPlan plan = null)
        {
            plan ??= new RadioPlan();
            plan.count = 0; plan.seconds = 0f;
            if (string.IsNullOrEmpty(text)) return plan;

            int cap = text.Length + 4;
            if (tokKind == null || tokKind.Length < cap)
            {
                tokKind = new int[cap]; tokValue = new float[cap]; tokFlags = new byte[cap]; tokTerm = new char[cap];
            }
            int[] kind = tokKind; float[] val = tokValue; byte[] flags = tokFlags; char[] term = tokTerm;
            int n = 0, lastSyl = -1, sylTotal = 0;
            bool prevVowel = false, inWord = false;
            int wordSyl = 0;
            char cons = '\0';
            uint hash = 2166136261u;

            for (int i = 0; i <= text.Length; i++)
            {
                char c = i < text.Length ? char.ToLowerInvariant(text[i]) : '.';
                hash = (hash ^ c) * 16777619u;
                if (char.IsLetter(c))
                {
                    int v = VowelIndex(c);
                    if (v >= 0)
                    {
                        if (!prevVowel)
                        {
                            kind[n] = 0; term[n] = '\0';
                            flags[n] = (byte)(v | (IsBurst(cons) ? 8 : 0) | (wordSyl == 0 ? 16 : 0));
                            lastSyl = n++; wordSyl++; sylTotal++;
                        }
                        prevVowel = true;
                    }
                    else { cons = c; prevVowel = false; }
                    inWord = true;
                    continue;
                }
                if (char.IsDigit(c))
                {
                    kind[n] = 0; term[n] = '\0'; flags[n] = (byte)(((c - '0') % 5) | 8 | 16);
                    lastSyl = n++; sylTotal++; wordSyl++; inWord = true; prevVowel = false;
                    continue;
                }
                // separator
                if (inWord && wordSyl == 0)
                {
                    kind[n] = 0; term[n] = '\0'; flags[n] = (byte)(1 | 8 | 16);
                    lastSyl = n++; sylTotal++;
                }
                inWord = false; wordSyl = 0; prevVowel = false; cons = '\0';
                bool end = c == '.' || c == '!' || c == '?' || c == '…';
                if (end)
                {
                    if (lastSyl >= 0)
                    {
                        bool already = (flags[lastSyl] & 32) != 0;
                        if (!already) { flags[lastSyl] |= 32; term[lastSyl] = c == '…' ? '.' : c; }
                        else if (c == '?' || c == '!') term[lastSyl] = c;     // "?!" / "..." collapse
                        if (!already && i < text.Length) { kind[n] = 1; val[n] = 2.8f; n++; }
                    }
                }
                else if (n > 0 && kind[n - 1] == 0)
                {
                    float p = c == ' ' ? 0.3f : (c == ',' || c == ';' || c == ':' || c == '-' || c == '—' || c == '\n') ? 1.6f : 0.15f;
                    kind[n] = 1; val[n] = p; n++;
                }
            }
            if (sylTotal == 0) return plan;
            while (n > 0 && kind[n - 1] == 1) n--;

            float unit = 1f / SyllablesPerSecond;
            float natural = 0f;
            for (int i = 0; i < n; i++) natural += kind[i] == 0 ? unit : val[i] * unit;
            float keep = natural > MaxSeconds ? MaxSeconds / natural : 1f;

            var rng = new Noise(hash);
            // First pass: choose which syllables survive the 4 s cap and mark sentence ranges.
            float acc = 1f, time = 0.02f;
            int sentenceStart = 0;
            for (int i = 0; i < n && plan.count < MaxSyllables; i++)
            {
                if (kind[i] == 1) { time += val[i] * unit * keep; continue; }
                bool sentenceEnd = (flags[i] & 32) != 0;
                acc += keep;
                if (acc < 1f && !sentenceEnd) continue;
                if (acc >= 1f) acc -= 1f;
                if (time > MaxSeconds - unit) { sentenceEnd = true; if (term[i] == '\0') term[i] = '.'; }

                ref RadioSyllable s = ref plan.syl[plan.count++];
                s.vowel = (byte)(flags[i] & 7);
                s.burst = (flags[i] & 8) != 0;
                s.amp = (flags[i] & 16) != 0 ? 1f : 0.85f;
                s.time = time;
                s.dur = unit * rng.Range(0.88f, 1.12f);
                s.hz = (flags[i] & 16) != 0 ? 1f : 0f;     // temporarily: word-start stress in semitones
                time += unit;

                if (sentenceEnd)
                {
                    time += Intone(plan, sentenceStart, plan.count, term[i], ref rng, unit);
                    sentenceStart = plan.count;
                    if (time > MaxSeconds - unit) break;
                }
            }
            if (sentenceStart < plan.count) time += Intone(plan, sentenceStart, plan.count, '.', ref rng, unit);
            plan.seconds = MathF.Min(time, MaxSeconds) + Tail;
            return plan;
        }

        /// <summary>Applies the pitch contour for one sentence; returns extra time added by a lengthened final syllable.</summary>
        static float Intone(RadioPlan plan, int from, int to, char terminator, ref Noise rng, float unit)
        {
            int n = to - from;
            if (n <= 0) return 0f;
            bool excited = terminator == '!', question = terminator == '?';
            float spread = excited ? 2.6f : 1.5f, lift = excited ? 3f : 0f, extra = 0f;
            for (int j = 0; j < n; j++)
            {
                ref RadioSyllable s = ref plan.syl[from + j];
                float p = n > 1 ? (float)j / (n - 1) : 1f;
                float semis = 2.5f - 4.5f * p + rng.Range(-spread, spread) + s.hz + lift;
                float glide = rng.Range(0.94f, 1.02f);
                int fromEnd = n - 1 - j;
                if (question)
                {
                    if (fromEnd == 2) semis += 2f;
                    else if (fromEnd == 1) semis += 5f;
                    else if (fromEnd == 0) { semis = MathF.Max(semis, 0f) + 8f; glide = 1.22f; s.dur *= 1.3f; extra = unit * 0.3f; }
                }
                else if (excited)
                {
                    if (fromEnd == 0) { semis += 5.5f; glide = 1.1f; s.dur *= 1.5f; extra = unit * 0.5f; }
                    s.amp *= 1.15f;
                }
                else if (fromEnd == 0) { semis -= 3f; glide = 0.86f; s.dur *= 1.4f; extra = unit * 0.4f; }
                semis = Dsp.Clamp(semis, -8f, 13f);
                s.hz = BaseHz * MathF.Pow(2f, semis / 12f);
                s.hzEnd = s.hz * glide;
            }
            return extra;
        }

        /// <summary>Renders the plan into dst (cleared first). Returns the number of valid samples.</summary>
        public static int Render(RadioPlan plan, float[] dst)
        {
            const int sr = SampleRate;
            int total = Math.Min(dst.Length, (int)(plan.seconds * sr));
            Array.Clear(dst, 0, dst.Length);
            if (plan.count == 0 || total < 64) return 0;

            var f1 = new Svf(); var f2 = new Svf();
            var nz = new Noise(977u + (uint)plan.count);
            var burstHp = Biquad.HighPass(3000f, 0.7f, sr);
            for (int k = 0; k < plan.count; k++)
            {
                RadioSyllable s = plan.syl[k];
                int start = (int)(s.time * sr), len = (int)(s.dur * 0.92f * sr);
                if (start + len > total) len = total - start;
                if (len < 32) continue;
                f1.Set(F1[s.vowel], 4.5f, sr); f2.Set(F2[s.vowel], 5f, sr);
                float ph = 0f, f = s.hz, fk = MathF.Pow(s.hzEnd / s.hz, 1f / len);
                int att = (int)(0.006f * sr), rel = Math.Min(len / 2, (int)(0.02f * sr)), burst = (int)(0.01f * sr);
                for (int i = 0; i < len; i++)
                {
                    float dt = f / sr;
                    float src = Dsp.Pulse(ph, dt, 0.3f);
                    ph += dt; if (ph >= 1f) ph -= 1f;
                    f *= fk;
                    float v = f1.Process(src, FilterKind.BandPass) + 0.7f * f2.Process(src, FilterKind.BandPass);
                    float e = i < att ? (float)i / att : 1f;
                    if (i >= len - rel) e *= (float)(len - 1 - i) / rel;
                    if (s.burst && i < burst) v += burstHp.Process(nz.White()) * 0.5f * (1f - (float)i / burst);
                    dst[start + i] += v * e * s.amp;
                }
            }
            // Known level into the radio chain (its drive is level dependent), plus faint carrier static so it sits "on air".
            float peak = 0f;
            for (int i = 0; i < total; i++) { float a = MathF.Abs(dst[i]); if (a > peak) peak = a; }
            float pre = peak > 1e-6f ? 0.7f / peak : 0f;
            var bp = Biquad.BandPass(2000f, 0.8f, sr);
            int edge = (int)(0.03f * sr);
            for (int i = 0; i < total; i++)
            {
                float e = i < edge ? (float)i / edge : (i > total - edge ? (float)(total - i) / edge : 1f);
                dst[i] = dst[i] * pre + bp.Process(nz.White()) * 0.03f * e;
            }
            RadioFilter(dst, sr, 0.45f, total);
            peak = 0f;
            for (int i = 0; i < total; i++) { float a = MathF.Abs(dst[i]); if (a > peak) peak = a; }
            float g = peak > 1e-6f ? 0.6f / peak : 0f;
            int fade = (int)(0.01f * sr);
            for (int i = 0; i < total; i++)
            {
                float e = i < fade ? (float)i / fade : (i >= total - fade ? (float)(total - 1 - i) / fade : 1f);
                dst[i] *= g * e;
            }
            return total;
        }

        /// <summary>Three-note station sting (sol-do-mi) through the same radio chain.</summary>
        public static float[] RenderJingle()
        {
            const int sr = SampleRate;
            var x = new float[(int)(JingleSeconds * sr + 0.5f)];
            var b = new Bus(x, sr);
            Inst.NoiseSweep(b, 0, 0.06f, NoiseColor.White, FilterKind.BandPass, 1500f, 2600f, 1f, 0.35f, 0.004f, 1.2f, 301);
            int[] notes = { 79, 84, 88 };
            float[] at = { 0.04f, 0.15f, 0.26f };
            for (int i = 0; i < 3; i++)
            {
                Inst.Bell(b, b.At(at[i]), Dsp.MidiToHz(notes[i]), i == 2 ? 0.2f : 0.1f, 0.6f, 2f, 1.5f);
                Inst.Marimba(b, b.At(at[i]), Dsp.MidiToHz(notes[i] - 12), 0.8f, 0.5f, 0f, 0.8f);
            }
            Inst.Bell(b, b.At(0.26f), Dsp.MidiToHz(91), 0.2f, 0.3f, 2f, 1.2f);
            Dsp.NormalizePeak(x, 0.7f);
            RadioFilter(x, sr, 0.35f);
            return x;
        }

        /// <summary>Small-speaker tone: 420 Hz - 3.1 kHz band-pass with a presence bump, mild drive, sample-hold + 6-bit crush blend.</summary>
        public static void RadioFilter(float[] x, int sr, float crush, int count = -1)
        {
            if (count < 0 || count > x.Length) count = x.Length;
            var hp = Biquad.HighPass(420f, 0.8f, sr);
            var lp = Biquad.LowPass(3100f, 0.9f, sr);
            var pk = Biquad.Peak(1700f, 1f, 4f, sr);
            float held = 0f, norm = 1f / MathF.Tanh(1.6f);
            for (int i = 0; i < count; i++)
            {
                float v = pk.Process(lp.Process(hp.Process(x[i])));
                v = MathF.Tanh(v * 1.6f) * norm * 0.8f;
                if ((i & 1) == 0) held = MathF.Round(v * 32f) / 32f;
                x[i] = v + (held - v) * crush;
            }
        }
    }
}
