// Pure DSP building blocks. No UnityEngine audio types: float[] in, float[] out, so the same code
// runs on a worker thread in the player and in the off-engine harness (Tools/AudioCheck).
using System;

namespace PlanetResort.Game
{
    public enum Wave { Sine, Triangle, Saw, Square, Pulse25 }
    public enum NoiseColor { White, Pink, Brown }
    public enum FilterKind { LowPass, BandPass, HighPass }

    public static class Dsp
    {
        public const float Tau = 6.2831853f;
        public const float InvTau = 0.15915494f;

        const int SinSize = 4096;
        static readonly float[] SinTable = BuildSinTable();

        static float[] BuildSinTable()
        {
            var t = new float[SinSize + 2];
            for (int i = 0; i < t.Length; i++) t[i] = (float)Math.Sin(2.0 * Math.PI * i / SinSize);
            return t;
        }

        /// <summary>Sine of a phase given in cycles (any real value). Table lookup with linear interpolation.</summary>
        public static float Sin(float cycles)
        {
            float f = (cycles - MathF.Floor(cycles)) * SinSize;
            int i = (int)f;
            float a = SinTable[i];
            return a + (SinTable[i + 1] - a) * (f - i);
        }

        public static float MidiToHz(float midi) => 440f * MathF.Pow(2f, (midi - 69f) / 12f);

        public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Smooth(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }

        // ---------------------------------------------------------------- oscillators (phase in [0,1), dt = hz / sampleRate)

        static float Blep(float t, float dt)
        {
            if (t < dt) { t /= dt; return t + t - t * t - 1f; }
            if (t > 1f - dt) { t = (t - 1f) / dt; return t * t + t + t + 1f; }
            return 0f;
        }

        public static float Saw(float ph, float dt) => 2f * ph - 1f - Blep(ph, dt);

        /// <summary>Band-limited pulse with the DC component removed.</summary>
        public static float Pulse(float ph, float dt, float width)
        {
            float v = ph < width ? 1f : -1f;
            v += Blep(ph, dt);
            float p2 = ph + 1f - width; if (p2 >= 1f) p2 -= 1f;
            v -= Blep(p2, dt);
            return v - (2f * width - 1f);
        }

        /// <summary>Triangle that starts at zero and rises (click-free at note start).</summary>
        public static float Tri(float ph) => ph < 0.25f ? 4f * ph : (ph < 0.75f ? 2f - 4f * ph : 4f * ph - 4f);

        public static float Osc(Wave w, float ph, float dt)
        {
            switch (w)
            {
                case Wave.Sine: return Sin(ph);
                case Wave.Triangle: return Tri(ph);
                case Wave.Saw: return Saw(ph, dt);
                case Wave.Square: return Pulse(ph, dt, 0.5f);
                default: return Pulse(ph, dt, 0.25f);
            }
        }

        // ---------------------------------------------------------------- envelopes

        /// <summary>Classic ADSR. t = seconds since note-on, gate = held time. Exponential decay/release, linear attack.</summary>
        public static float Adsr(float t, float gate, float a, float d, float s, float r)
        {
            if (t < 0f) return 0f;
            if (t < gate) return AdsrHeld(t, a, d, s);
            float rt = t - gate;
            if (rt >= r) return 0f;
            float x = 1f - rt / r;
            return AdsrHeld(gate, a, d, s) * x * x;
        }

        static float AdsrHeld(float t, float a, float d, float s)
        {
            if (t < a) return t / a;
            return s + (1f - s) * MathF.Exp(-4f * (t - a) / MathF.Max(d, 1e-4f));
        }

        // ---------------------------------------------------------------- waveshaping / levels

        /// <summary>Transparent below <paramref name="knee"/>, tanh-rounded above it; never exceeds 1.</summary>
        public static float SoftClip(float x, float knee = 0.8f)
        {
            float a = x < 0f ? -x : x;
            if (a <= knee) return x;
            float y = knee + (1f - knee) * MathF.Tanh((a - knee) / (1f - knee));
            return x < 0f ? -y : y;
        }

        public static float Peak(float[] x)
        {
            float p = 0f;
            for (int i = 0; i < x.Length; i++) { float a = x[i] < 0f ? -x[i] : x[i]; if (a > p) p = a; }
            return p;
        }

        public static float Rms(float[] x) => Rms(x, 0, x.Length);

        public static float Rms(float[] x, int start, int count)
        {
            if (count <= 0) return 0f;
            double s = 0;
            for (int i = start; i < start + count; i++) s += (double)x[i] * x[i];
            return (float)Math.Sqrt(s / count);
        }

        public static float Mean(float[] x)
        {
            if (x.Length == 0) return 0f;
            double s = 0;
            for (int i = 0; i < x.Length; i++) s += x[i];
            return (float)(s / x.Length);
        }

        public static void Gain(float[] x, float g) { for (int i = 0; i < x.Length; i++) x[i] *= g; }

        public static void RemoveDc(float[] x)
        {
            float m = Mean(x);
            for (int i = 0; i < x.Length; i++) x[i] -= m;
        }

        public static void NormalizePeak(float[] x, float target)
        {
            float p = Peak(x);
            if (p > 1e-9f) Gain(x, target / p);
        }

        public static void NormalizeRms(float[] x, float target)
        {
            float r = Rms(x);
            if (r > 1e-9f) Gain(x, target / r);
        }

        /// <summary>Raised-cosine fades at both ends of a one-shot; first and last samples end up exactly zero.</summary>
        public static void FadeEdges(float[] x, int fadeIn, int fadeOut)
        {
            int n = x.Length;
            if (n == 0) return;
            fadeIn = Math.Min(fadeIn, n / 2); fadeOut = Math.Min(fadeOut, n / 2);
            for (int i = 0; i < fadeIn; i++) x[i] *= 0.5f - 0.5f * MathF.Cos(MathF.PI * i / fadeIn);
            for (int i = 0; i < fadeOut; i++) x[n - 1 - i] *= 0.5f - 0.5f * MathF.Cos(MathF.PI * i / fadeOut);
            x[0] = 0f; x[n - 1] = 0f;
        }

        /// <summary>
        /// Turns loopLen + fade samples into a seamless loop of loopLen samples by blending the overhang into the head.
        /// Use equal power for noise-like (uncorrelated) material, linear for periodic material.
        /// </summary>
        public static float[] MakeLoop(float[] src, int loopLen, int fade, bool equalPower)
        {
            fade = Math.Min(fade, Math.Min(loopLen, src.Length - loopLen));
            var o = new float[loopLen];
            Array.Copy(src, o, loopLen);
            for (int i = 0; i < fade; i++)
            {
                float t = (i + 0.5f) / fade, a, b;
                if (equalPower) { a = MathF.Sin(t * MathF.PI * 0.5f); b = MathF.Cos(t * MathF.PI * 0.5f); }
                else { a = t; b = 1f - t; }
                o[i] = src[i] * a + src[loopLen + i] * b;
            }
            return o;
        }

        /// <summary>
        /// Look-ahead peak limiter (instant attack on the look-ahead tap, smoothed by a moving average, exponential release).
        /// With circular = true the detector is warmed up on the end of the buffer so a loop stays seamless.
        /// </summary>
        public static void Limit(float[] x, float threshold, int sampleRate, float lookaheadMs = 5f, float releaseMs = 160f, bool circular = false)
        {
            int n = x.Length;
            if (n < 4) return;
            int look = Math.Max(1, Math.Min(n - 1, (int)(lookaheadMs * 0.001f * sampleRate)));
            float rel = MathF.Exp(-1f / (releaseMs * 0.001f * sampleRate));
            // The detector may release for up to `look` samples before a peak reaches the output: compensate.
            float thr = threshold * MathF.Pow(rel, look);
            var ring = new float[look + 1];
            for (int i = 0; i < ring.Length; i++) ring[i] = 1f;
            double sum = ring.Length;
            int ri = 0;
            float env = 0f;
            int warm = circular ? Math.Min(n, sampleRate) : 0;
            for (int k = n - warm; k < n + n; k++)
            {
                bool write = k >= n;
                int idx = write ? k - n : k;
                int a = idx + look;
                float ahead;
                if (a < n) ahead = x[a]; else ahead = circular ? x[a - n] : 0f;
                if (ahead < 0f) ahead = -ahead;
                env = ahead > env * rel ? ahead : env * rel;
                float g = env > thr ? thr / env : 1f;
                sum += g - ring[ri]; ring[ri] = g; if (++ri == ring.Length) ri = 0;
                if (write) x[idx] *= (float)(sum / ring.Length);
            }
        }

        /// <summary>Largest sample-to-sample step inside the buffer (used to judge a loop seam against the material itself).</summary>
        public static float MaxStep(float[] x)
        {
            float m = 0f;
            for (int i = 1; i < x.Length; i++) { float d = x[i] - x[i - 1]; if (d < 0f) d = -d; if (d > m) m = d; }
            return m;
        }

        /// <summary>Adds a short mono reverb tail in place (one-shots; the buffer must already include room for the tail).</summary>
        public static void AddReverb(float[] x, int sampleRate, float rt60, float wet, float damping = 0.45f)
        {
            var rv = new Reverb(sampleRate, rt60, damping, 8f);
            for (int i = 0; i < x.Length; i++) x[i] += rv.Process(x[i]) * wet;
        }
    }

    /// <summary>xorshift noise source with white / pink (Kellet) / brown outputs. Value type: one per voice.</summary>
    public struct Noise
    {
        uint s;
        float b0, b1, b2, brown;

        public Noise(uint seed)
        {
            s = seed * 0x9E3779B1u + 0x7F4A7C15u;
            if (s == 0) s = 0x1234567u;
            b0 = b1 = b2 = brown = 0f;
            Next(); Next(); Next();
        }

        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }

        /// <summary>Uniform in [-1, 1).</summary>
        public float White() => (int)Next() * (1f / 2147483648f);

        public float Pink()
        {
            float w = White();
            b0 = 0.99765f * b0 + w * 0.0990460f;
            b1 = 0.96300f * b1 + w * 0.2965164f;
            b2 = 0.57000f * b2 + w * 1.0526913f;
            return (b0 + b1 + b2 + w * 0.1848f) * 0.22f;
        }

        public float Brown()
        {
            brown = brown * 0.995f + White() * 0.05f;
            return brown * 2f;
        }

        public float Sample(NoiseColor c) => c == NoiseColor.White ? White() : (c == NoiseColor.Pink ? Pink() : Brown());

        /// <summary>Uniform in [0, 1).</summary>
        public float Value => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Range(int a, int b) => b <= a ? a : a + (int)(Next() % (uint)(b - a));
        public bool Chance(float p) => Value < p;
    }

    public struct OnePole
    {
        float z;
        public float a;
        public static float Coef(float hz, int sampleRate) => 1f - MathF.Exp(-Dsp.Tau * hz / sampleRate);
        public OnePole(float hz, int sampleRate) { z = 0f; a = Coef(hz, sampleRate); }
        public float Lp(float x) { z += a * (x - z); return z; }
        public float Hp(float x) { z += a * (x - z); return x - z; }
    }

    /// <summary>RBJ biquad, transposed direct form II.</summary>
    public struct Biquad
    {
        float b0, b1, b2, a1, a2, z1, z2;

        public static Biquad LowPass(float hz, float q, int sr) { var f = new Biquad(); f.Set(0, hz, q, 0f, sr); return f; }
        public static Biquad HighPass(float hz, float q, int sr) { var f = new Biquad(); f.Set(1, hz, q, 0f, sr); return f; }
        public static Biquad BandPass(float hz, float q, int sr) { var f = new Biquad(); f.Set(2, hz, q, 0f, sr); return f; }
        public static Biquad Peak(float hz, float q, float gainDb, int sr) { var f = new Biquad(); f.Set(3, hz, q, gainDb, sr); return f; }
        public static Biquad HighShelf(float hz, float gainDb, int sr) { var f = new Biquad(); f.Set(4, hz, 0.707f, gainDb, sr); return f; }

        void Set(int type, float hz, float q, float gainDb, int sr)
        {
            hz = Dsp.Clamp(hz, 5f, sr * 0.49f);
            float w = Dsp.Tau * hz / sr, cs = MathF.Cos(w), sn = MathF.Sin(w);
            float alpha = sn / (2f * MathF.Max(q, 0.05f));
            float A = MathF.Pow(10f, gainDb / 40f);
            float a0;
            switch (type)
            {
                case 0: b0 = (1f - cs) * 0.5f; b1 = 1f - cs; b2 = b0; a0 = 1f + alpha; a1 = -2f * cs; a2 = 1f - alpha; break;
                case 1: b0 = (1f + cs) * 0.5f; b1 = -(1f + cs); b2 = b0; a0 = 1f + alpha; a1 = -2f * cs; a2 = 1f - alpha; break;
                case 2: b0 = alpha; b1 = 0f; b2 = -alpha; a0 = 1f + alpha; a1 = -2f * cs; a2 = 1f - alpha; break; // 0 dB peak
                case 3: b0 = 1f + alpha * A; b1 = -2f * cs; b2 = 1f - alpha * A; a0 = 1f + alpha / A; a1 = -2f * cs; a2 = 1f - alpha / A; break;
                default:
                {
                    float sq = 2f * MathF.Sqrt(A) * alpha;
                    b0 = A * ((A + 1f) + (A - 1f) * cs + sq); b1 = -2f * A * ((A - 1f) + (A + 1f) * cs); b2 = A * ((A + 1f) + (A - 1f) * cs - sq);
                    a0 = (A + 1f) - (A - 1f) * cs + sq; a1 = 2f * ((A - 1f) - (A + 1f) * cs); a2 = (A + 1f) - (A - 1f) * cs - sq;
                    break;
                }
            }
            float inv = 1f / a0;
            b0 *= inv; b1 *= inv; b2 *= inv; a1 *= inv; a2 *= inv;
        }

        public float Process(float x)
        {
            float y = b0 * x + z1;
            z1 = b1 * x - a1 * y + z2;
            z2 = b2 * x - a2 * y;
            return y;
        }
    }

    /// <summary>Zero-delay-feedback state variable filter: stays stable while its cutoff is swept.</summary>
    public struct Svf
    {
        float ic1, ic2, a1, a2, a3, k;

        public void Set(float hz, float q, int sr)
        {
            hz = Dsp.Clamp(hz, 10f, sr * 0.45f);
            float g = MathF.Tan(MathF.PI * hz / sr);
            k = 1f / MathF.Max(q, 0.05f);
            a1 = 1f / (1f + g * (g + k)); a2 = g * a1; a3 = g * a2;
        }

        /// <summary>BandPass output has unity gain at the centre frequency.</summary>
        public float Process(float x, FilterKind kind)
        {
            float v3 = x - ic2;
            float v1 = a1 * ic1 + a2 * v3;
            float v2 = ic2 + a2 * ic1 + a3 * v3;
            ic1 = 2f * v1 - ic1; ic2 = 2f * v2 - ic2;
            switch (kind)
            {
                case FilterKind.LowPass: return v2;
                case FilterKind.BandPass: return v1 * k;
                default: return x - k * v1 - v2;
            }
        }
    }

    /// <summary>Feedback delay with a low-pass in the loop (darkening echoes).</summary>
    public sealed class FeedbackDelay
    {
        readonly float[] buf;
        int pos;
        readonly float feedback, lpA;
        float lpZ;

        public FeedbackDelay(int delaySamples, float feedback, float dampHz, int sampleRate)
        {
            buf = new float[Math.Max(1, delaySamples)];
            this.feedback = feedback;
            lpA = OnePole.Coef(dampHz, sampleRate);
        }

        /// <summary>Returns the wet (delayed) signal only.</summary>
        public float Process(float x)
        {
            float y = buf[pos];
            lpZ += lpA * (y - lpZ);
            buf[pos] = x + lpZ * feedback + 1e-20f;
            if (++pos == buf.Length) pos = 0;
            return y;
        }
    }

    /// <summary>Small Schroeder / Freeverb-style mono reverb: six damped combs in parallel into three all-passes.</summary>
    public sealed class Reverb
    {
        static readonly int[] CombLen = { 1116, 1188, 1277, 1356, 1422, 1491 };   // at 44.1 kHz
        static readonly int[] AllLen = { 556, 441, 341 };

        readonly float[][] comb = new float[6][];
        readonly int[] combPos = new int[6];
        readonly float[] combFb = new float[6];
        readonly float[] combLp = new float[6];
        readonly float[][] all = new float[3][];
        readonly int[] allPos = new int[3];
        readonly float[] pre;
        int prePos;
        readonly float damp, norm;

        public Reverb(int sampleRate, float rt60, float damping01, float preDelayMs = 15f)
        {
            float scale = sampleRate / 44100f;
            float sumSq = 0f;
            for (int i = 0; i < 6; i++)
            {
                int len = Math.Max(8, (int)(CombLen[i] * scale));
                comb[i] = new float[len];
                combFb[i] = MathF.Pow(10f, -3f * len / (MathF.Max(rt60, 0.05f) * sampleRate));
                sumSq += 1f - combFb[i] * combFb[i];
            }
            for (int i = 0; i < 3; i++) all[i] = new float[Math.Max(4, (int)(AllLen[i] * scale))];
            pre = new float[Math.Max(1, (int)(preDelayMs * 0.001f * sampleRate))];
            damp = Dsp.Clamp(damping01, 0f, 0.95f);
            // Makes "wet = 1" roughly as loud as the dry input for steady noise-like material.
            norm = MathF.Sqrt(sumSq / 6f) / MathF.Sqrt(6f);
        }

        /// <summary>Returns the wet signal only.</summary>
        public float Process(float x)
        {
            float d = pre[prePos]; pre[prePos] = x; if (++prePos == pre.Length) prePos = 0;
            d += 1e-20f;
            float acc = 0f;
            for (int c = 0; c < 6; c++)
            {
                float[] b = comb[c]; int p = combPos[c];
                float y = b[p];
                float lp = combLp[c] = y * (1f - damp) + combLp[c] * damp;
                b[p] = d + lp * combFb[c];
                combPos[c] = p + 1 == b.Length ? 0 : p + 1;
                acc += y;
            }
            acc *= norm;
            for (int a = 0; a < 3; a++)
            {
                float[] b = all[a]; int p = allPos[a];
                float bo = b[p];
                float o = bo - acc;
                b[p] = acc + bo * 0.5f;
                allPos[a] = p + 1 == b.Length ? 0 : p + 1;
                acc = o;
            }
            return acc;
        }
    }

    /// <summary>
    /// Mono-compatible pseudo-stereo ("complementary comb"): L = M + s, R = M - s where s is a delayed, high-passed
    /// copy of the mid signal. L + R is exactly the original, so phone speakers lose nothing; headphones get width.
    /// Allocation-free after construction, safe to run on the audio thread.
    /// </summary>
    public sealed class StereoWidener
    {
        readonly float[] ring;
        int pos;
        readonly float hpA;
        float hpZ;
        public float Amount;

        public StereoWidener(int sampleRate, float delayMs = 11f, float amount = 0.38f)
        {
            ring = new float[Math.Max(8, (int)(delayMs * 0.001f * sampleRate))];
            hpA = OnePole.Coef(280f, sampleRate);
            Amount = amount;
        }

        public void Process(float l, float r, out float outL, out float outR)
        {
            float m = (l + r) * 0.5f;
            float d = ring[pos];
            ring[pos] = m + 1e-20f;
            if (++pos == ring.Length) pos = 0;
            hpZ += hpA * (d - hpZ);
            float s = (d - hpZ) * Amount;
            outL = l + s; outR = r - s;
        }

        /// <summary>Interleaved stereo block, in place.</summary>
        public void ProcessInterleaved(float[] data, int frames)
        {
            for (int i = 0, j = 0; i < frames; i++, j += 2)
            {
                Process(data[j], data[j + 1], out float l, out float r);
                data[j] = l; data[j + 1] = r;
            }
        }
    }
}
