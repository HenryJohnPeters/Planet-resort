// Synth voices shared by the sfx bank, the soundtrack and the radio jingle. Every voice renders one note into a
// thread-local scratch buffer and mixes it into a Bus (optionally wrapping around the loop end, optionally with a
// reverb send), so loops come out seamless without any crossfade.
using System;

namespace PlanetResort.Game
{
    /// <summary>Mix target for a note: dry buffer, optional effect send, sample rate and whether writes wrap (loops).</summary>
    public struct Bus
    {
        public float[] dry, send;
        public int sr;
        public bool wrap;

        public Bus(float[] dry, int sampleRate, bool wrap = false, float[] send = null)
        {
            this.dry = dry; this.send = send; sr = sampleRate; this.wrap = wrap;
        }

        public int At(float seconds) => (int)(seconds * sr + 0.5f);

        public void Add(int start, float[] src, int len, float sendAmt)
        {
            int n = dry.Length, o = 0;
            if (n == 0) return;
            if (wrap)
            {
                if (len > n) len = n;
                start %= n; if (start < 0) start += n;
            }
            else
            {
                if (start < 0) { o = -start; start = 0; }
                if (start + (len - o) > n) len = n - start + o;
            }
            if (len - o <= 0) return;
            int p = start;
            if (send != null && sendAmt > 0f)
            {
                for (int i = o; i < len; i++)
                {
                    float v = src[i];
                    dry[p] += v; send[p] += v * sendAmt;
                    if (++p == n) p = 0;
                }
            }
            else
            {
                for (int i = o; i < len; i++)
                {
                    dry[p] += src[i];
                    if (++p == n) p = 0;
                }
            }
        }
    }

    public static class Inst
    {
        [ThreadStatic] static float[] scratch;
        [ThreadStatic] static float[] ring;

        static float[] Tmp(int n)
        {
            if (scratch == null || scratch.Length < n) scratch = new float[Math.Max(n, 8192)];
            return scratch;
        }

        static void TailFade(float[] t, int len, int sr, float ms = 4f)
        {
            int f = Math.Min(len, Math.Max(2, (int)(ms * 0.001f * sr)));
            for (int i = 0; i < f; i++) t[len - 1 - i] *= (float)i / f;
        }

        static float Decay(float tauSeconds, int sr) => MathF.Exp(-1f / (MathF.Max(tauSeconds, 1e-4f) * sr));

        // ---------------------------------------------------------------- generic (sfx) voices

        /// <summary>Oscillator with an exponential pitch glide f0 -> f1. Envelope: linear attack then (1 - t)^curve, or a custom shape(t01).</summary>
        public static void Tone(in Bus b, int start, float dur, float f0, float f1, Wave w, float amp,
            float attack = 0.003f, float curve = 2f, float send = 0f, float vibHz = 0f, float vibDepth = 0f, Func<float, float> shape = null)
        {
            int sr = b.sr, len = Math.Max(2, (int)(dur * sr));
            float[] t = Tmp(len);
            float k = MathF.Pow(f1 / f0, 1f / len), f = f0, ph = 0f, vph = 0f, inv = 1f / len;
            float attS = MathF.Max(1f, attack * sr), vdt = vibHz / sr;
            for (int i = 0; i < len; i++)
            {
                float u = i * inv, ff = f;
                if (vibDepth > 0f) { ff *= 1f + vibDepth * Dsp.Sin(vph); vph += vdt; if (vph >= 1f) vph -= 1f; }
                float dt = ff / sr;
                float v = Dsp.Osc(w, ph, dt);
                ph += dt; if (ph >= 1f) ph -= 1f;
                float e = shape != null ? shape(u) : MathF.Min(1f, i / attS) * MathF.Pow(1f - u, curve);
                t[i] = v * e * amp;
                f *= k;
            }
            TailFade(t, len, sr);
            b.Add(start, t, len, send);
        }

        /// <summary>Coloured noise through a swept state-variable filter. Same envelope rules as Tone.</summary>
        public static void NoiseSweep(in Bus b, int start, float dur, NoiseColor color, FilterKind kind, float f0, float f1, float q, float amp,
            float attack, float curve, uint seed, float send = 0f, Func<float, float> shape = null)
        {
            int sr = b.sr, len = Math.Max(2, (int)(dur * sr));
            float[] t = Tmp(len);
            var nz = new Noise(seed);
            var svf = new Svf();
            float ratio = f1 / f0, inv = 1f / len, attS = MathF.Max(1f, attack * sr);
            for (int i = 0; i < len; i++)
            {
                float u = i * inv;
                if ((i & 15) == 0) svf.Set(f0 * MathF.Pow(ratio, u), q, sr);
                float v = svf.Process(nz.Sample(color), kind);
                float e = shape != null ? shape(u) : MathF.Min(1f, i / attS) * MathF.Pow(1f - u, curve);
                t[i] = v * e * amp;
            }
            TailFade(t, len, sr);
            b.Add(start, t, len, send);
        }

        public static void Click(in Bus b, int start, float amp, float hz, uint seed, float ms = 4f) =>
            NoiseSweep(b, start, ms * 0.001f, NoiseColor.White, FilterKind.BandPass, hz, hz, 1.2f, amp * 2.5f, 0.0003f, 2f, seed);

        /// <summary>Two-operator FM bell. tau = amplitude decay time constant; the index is reduced near Nyquist to avoid aliasing.</summary>
        public static void Bell(in Bus b, int start, float hz, float tau, float amp, float ratio = 3.5f, float index = 2.5f, float send = 0f)
        {
            int sr = b.sr, len = Math.Max(2, (int)(MathF.Min(tau * 6f, 3f) * sr));
            float[] t = Tmp(len);
            float maxIdx = MathF.Max(0f, (0.45f * sr / hz - 1f) / ratio - 1f);
            if (index > maxIdx) index = maxIdx;
            float dt = hz / sr, dm = dt * ratio, pc = 0f, pm = 0f;
            float aK = Decay(tau, sr), iK = Decay(tau * 0.5f, sr), a = 1f, ie = 1f;
            float attS = MathF.Max(1f, 0.001f * sr);
            for (int i = 0; i < len; i++)
            {
                float m = Dsp.Sin(pm);
                float v = Dsp.Sin(pc + index * ie * m * Dsp.InvTau);
                pc += dt; if (pc >= 1f) pc -= 1f;
                pm += dm; if (pm >= 1f) pm -= 1f;
                t[i] = v * a * MathF.Min(1f, i / attS) * amp;
                a *= aK; ie *= iK;
            }
            TailFade(t, len, sr, 8f);
            b.Add(start, t, len, send);
        }

        // ---------------------------------------------------------------- pitched instruments

        /// <summary>Rhodes-like FM electric piano (two detuned carriers, decaying index, short tine partial).</summary>
        public static void EPiano(in Bus b, int start, float hz, float dur, float vel, float gain, float send)
        {
            int sr = b.sr;
            const float rel = 0.14f;
            int gate = Math.Max(1, (int)(dur * sr)), len = gate + (int)(rel * sr);
            float[] t = Tmp(len);
            float dt = hz / sr, dt2 = dt * 1.0016f, dtT = dt * 7f;
            bool tine = hz * 7f < sr * 0.45f;
            float pc1 = 0f, pc2 = 0.31f, pm = 0f, pt = 0f;
            float idx0 = (0.5f + 1.5f * vel) * MathF.Pow(Dsp.Clamp(220f / hz, 0.25f, 2f), 0.35f), idxSus = 0.12f + 0.22f * vel;
            float iK = Decay(0.16f, sr), ie = 1f;
            float aK = Decay(Dsp.Lerp(2.4f, 0.8f, Dsp.Clamp01((hz - 80f) / 900f)), sr), a = 1f;
            float tK = Decay(0.03f, sr), te = 0.14f * vel;
            float rK = Decay(rel / 5f, sr), r = 1f;
            float attS = MathF.Max(1f, 0.004f * sr), amp = vel * gain;
            for (int i = 0; i < len; i++)
            {
                float m = Dsp.Sin(pm) * (idxSus + (idx0 - idxSus) * ie) * Dsp.InvTau;
                float v = 0.5f * (Dsp.Sin(pc1 + m) + Dsp.Sin(pc2 + m));
                if (tine) { v += te * Dsp.Sin(pt); pt += dtT; if (pt >= 1f) pt -= 1f; }
                pc1 += dt; if (pc1 >= 1f) pc1 -= 1f;
                pc2 += dt2; if (pc2 >= 1f) pc2 -= 1f;
                pm += dt; if (pm >= 1f) pm -= 1f;
                if (i >= gate) r *= rK;
                t[i] = v * a * r * MathF.Min(1f, i / attS) * amp;
                a *= aK; ie *= iK; te *= tK;
            }
            TailFade(t, len, sr, 6f);
            b.Add(start, t, len, send);
        }

        /// <summary>Marimba bar: fundamental plus the characteristic 4x partial, soft mallet click.</summary>
        public static void Marimba(in Bus b, int start, float hz, float vel, float gain, float send, float hardness = 0.5f)
        {
            int sr = b.sr;
            float tau = Dsp.Clamp(0.34f * MathF.Sqrt(262f / hz), 0.1f, 0.7f);
            int len = (int)(MathF.Min(tau * 6f, 2.2f) * sr);
            float[] t = Tmp(len);
            float dt = hz / sr, p1 = 0f, p2 = 0f, p3 = 0f;
            bool h2 = hz * 4f < sr * 0.45f, h3 = hz * 9.2f < sr * 0.45f;
            float k1 = Decay(tau, sr), k2 = Decay(tau * 0.22f, sr), k3 = Decay(tau * 0.07f, sr);
            float a1 = 1f, a2 = 0.28f + 0.25f * hardness, a3 = 0.10f + 0.12f * hardness;
            float attS = MathF.Max(1f, 0.0015f * sr), amp = vel * gain;
            var nz = new Noise((uint)start * 31u + 7u);
            var lp = new OnePole(1800f + 2500f * hardness, sr);
            float cK = Decay(0.003f, sr), ce = 0.22f * hardness;
            for (int i = 0; i < len; i++)
            {
                float v = a1 * Dsp.Sin(p1);
                p1 += dt; if (p1 >= 1f) p1 -= 1f;
                if (h2) { v += a2 * Dsp.Sin(p2); p2 += dt * 4f; if (p2 >= 1f) p2 -= 1f; }
                if (h3) { v += a3 * Dsp.Sin(p3); p3 += dt * 9.2f; if (p3 >= 1f) p3 -= MathF.Floor(p3); }
                v += ce * lp.Lp(nz.White());
                t[i] = v * MathF.Min(1f, i / attS) * amp;
                a1 *= k1; a2 *= k2; a3 *= k3; ce *= cK;
            }
            TailFade(t, len, sr, 6f);
            b.Add(start, t, len, send);
        }

        /// <summary>Vibraphone: long ringing bar with motor tremolo; damped shortly after the gate ends.</summary>
        public static void Vibes(in Bus b, int start, float hz, float dur, float vel, float gain, float send, float tremHz = 4.6f, float tremDepth = 0.16f)
        {
            int sr = b.sr;
            int gate = Math.Max(1, (int)(dur * sr)), len = gate + (int)(0.4f * sr);
            float[] t = Tmp(len);
            float tau = Dsp.Clamp(1.6f * MathF.Pow(262f / hz, 0.4f), 0.5f, 2.6f);
            float dt = hz / sr, p1 = 0f, p2 = 0f, p3 = 0f, tp = 0.25f;
            bool h2 = hz * 4f < sr * 0.45f, h3 = hz * 10f < sr * 0.45f;
            float k1 = Decay(tau, sr), k2 = Decay(0.28f, sr), k3 = Decay(0.05f, sr);
            float a1 = 1f, a2 = 0.2f, a3 = 0.06f;
            float rK = Decay(0.08f, sr), r = 1f, attS = MathF.Max(1f, 0.002f * sr), amp = vel * gain, tdt = tremHz / sr;
            for (int i = 0; i < len; i++)
            {
                float v = a1 * Dsp.Sin(p1);
                p1 += dt; if (p1 >= 1f) p1 -= 1f;
                if (h2) { v += a2 * Dsp.Sin(p2); p2 += dt * 4f; if (p2 >= 1f) p2 -= 1f; }
                if (h3) { v += a3 * Dsp.Sin(p3); p3 += dt * 10f; if (p3 >= 1f) p3 -= MathF.Floor(p3); }
                float trem = 1f - tremDepth + tremDepth * Dsp.Sin(tp);
                tp += tdt; if (tp >= 1f) tp -= 1f;
                if (i >= gate) r *= rK;
                t[i] = v * trem * r * MathF.Min(1f, i / attS) * amp;
                a1 *= k1; a2 *= k2; a3 *= k3;
            }
            TailFade(t, len, sr, 8f);
            b.Add(start, t, len, send);
        }

        /// <summary>Karplus-Strong plucked string (nylon guitar / ukulele) with fractional delay so it plays in tune.</summary>
        public static void Pluck(in Bus b, int start, float hz, float dur, float vel, float gain, float send, float bright = 0.5f, uint seed = 1)
        {
            int sr = b.sr;
            float s = Dsp.Lerp(0.5f, 0.22f, Dsp.Clamp01(bright));     // loop low-pass blend; its group delay is s samples
            float delay = sr / hz - s;
            if (delay < 2f) return;
            int di = (int)delay; float fr = delay - di;
            int n = di + 2;
            if (ring == null || ring.Length < n) ring = new float[Math.Max(n, 2048)];
            float[] rb = ring;
            // Excitation: one period of low-passed noise, DC-free, peak-normalised.
            var nz = new Noise(seed * 2654435761u + (uint)di);
            var lp = new OnePole(900f + 7000f * bright, sr);
            float mean = 0f, peak = 1e-6f;
            for (int i = 0; i < n; i++) { rb[i] = lp.Lp(nz.White()); mean += rb[i]; }
            mean /= n;
            for (int i = 0; i < n; i++) { rb[i] -= mean; float a = MathF.Abs(rb[i]); if (a > peak) peak = a; }
            for (int i = 0; i < n; i++) rb[i] /= peak;

            float t60 = Dsp.Clamp(2.2f * MathF.Sqrt(196f / hz), 0.5f, 3f);
            float rho = MathF.Pow(10f, -3f / (t60 * hz));
            int gate = Math.Max(1, (int)(dur * sr)), len = gate + (int)(0.07f * sr);
            float[] t = Tmp(len);
            float rK = Decay(0.018f, sr), r = 1f, prev = 0f, amp = vel * gain;
            int w = 0;
            for (int i = 0; i < len; i++)
            {
                int r0 = w - di; if (r0 < 0) r0 += n;
                int r1 = r0 - 1; if (r1 < 0) r1 += n;
                float y = rb[r0] * (1f - fr) + rb[r1] * fr;
                float o = rho * ((1f - s) * y + s * prev);
                prev = y;
                rb[w] = o; if (++w == n) w = 0;
                if (i >= gate) r *= rK;
                t[i] = o * r * amp;
            }
            TailFade(t, len, sr, 5f);
            int att = Math.Min(len, Math.Max(2, (int)(0.0008f * sr)));
            for (int i = 0; i < att; i++) t[i] *= (float)i / att;
            b.Add(start, t, len, send);
        }

        /// <summary>Warm pad: three detuned band-limited saws through a low-pass, slow attack and release.</summary>
        public static void Pad(in Bus b, int start, float hz, float dur, float gain, float send, float cutoff = 1200f, float attack = 0.35f, float release = 0.7f)
        {
            int sr = b.sr;
            int gate = Math.Max(1, (int)(dur * sr)), relS = (int)(release * sr), len = gate + relS;
            float[] t = Tmp(len);
            float d1 = hz / sr, d2 = d1 * 1.0045f, d3 = d1 * 0.9962f, p1 = 0.1f, p2 = 0.47f, p3 = 0.83f;
            var f = new Svf(); f.Set(cutoff, 0.6f, sr);
            int attS = Math.Max(1, (int)(attack * sr));
            for (int i = 0; i < len; i++)
            {
                float v = (Dsp.Saw(p1, d1) + Dsp.Saw(p2, d2) + Dsp.Saw(p3, d3)) * 0.3333f;
                p1 += d1; if (p1 >= 1f) p1 -= 1f;
                p2 += d2; if (p2 >= 1f) p2 -= 1f;
                p3 += d3; if (p3 >= 1f) p3 -= 1f;
                v = f.Process(v, FilterKind.LowPass);
                float e = i < attS ? Dsp.Smooth((float)i / attS) : 1f;
                if (i >= gate) e *= Dsp.Smooth(1f - (float)(i - gate) / relS);
                t[i] = v * e * gain;
            }
            b.Add(start, t, len, send);
        }

        /// <summary>Round, slightly driven bass (sine + two harmonics).</summary>
        public static void Bass(in Bus b, int start, float hz, float dur, float vel, float gain)
        {
            int sr = b.sr;
            int gate = Math.Max(1, (int)(dur * sr)), len = gate + (int)(0.07f * sr);
            float[] t = Tmp(len);
            float dt = hz / sr, ph = 0f;
            float h2 = 0.42f, h3 = 0.16f, hK = Decay(0.22f, sr);
            float dK = Decay(0.5f, sr), d = 1f, rK = Decay(0.015f, sr), r = 1f;
            float attS = MathF.Max(1f, 0.005f * sr), amp = vel * gain;
            for (int i = 0; i < len; i++)
            {
                float v = Dsp.Sin(ph) + h2 * Dsp.Sin(ph * 2f) + h3 * Dsp.Sin(ph * 3f);
                ph += dt; if (ph >= 1f) ph -= 1f;
                v = MathF.Tanh(v * 1.3f) * 0.85f;
                if (i >= gate) r *= rK;
                t[i] = v * (0.62f + 0.38f * d) * r * MathF.Min(1f, i / attS) * amp;
                d *= dK; h2 *= hK; h3 *= hK;
            }
            TailFade(t, len, sr, 5f);
            b.Add(start, t, len, 0f);
        }

        /// <summary>Cartoon brass: two saws into a low-pass with a "blat" envelope. Optional glide for wah-wah falls.</summary>
        public static void Brass(in Bus b, int start, float hz, float dur, float vel, float gain, float send, float glideTo = 0f, float wah = 0f)
        {
            int sr = b.sr;
            int gate = Math.Max(1, (int)(dur * sr)), len = gate + (int)(0.09f * sr);
            float[] t = Tmp(len);
            float f = hz, k = glideTo > 0f ? MathF.Pow(glideTo / hz, 1f / gate) : 1f;
            float p1 = 0f, p2 = 0.5f, vp = 0f;
            var svf = new Svf();
            float fe = 0f, fK = Decay(0.15f, sr), rK = Decay(0.02f, sr), r = 1f;
            int attS = Math.Max(1, (int)(0.02f * sr)), fAtt = Math.Max(1, (int)(0.03f * sr));
            float amp = vel * gain;
            for (int i = 0; i < len; i++)
            {
                float vib = i > sr * 0.14f ? 1f + 0.004f * Dsp.Sin(vp) : 1f;
                vp += 5.5f / sr; if (vp >= 1f) vp -= 1f;
                float d1 = f * vib / sr, d2 = d1 * 1.004f;
                float v = (Dsp.Saw(p1, d1) + Dsp.Saw(p2, d2)) * 0.5f;
                p1 += d1; if (p1 >= 1f) p1 -= 1f;
                p2 += d2; if (p2 >= 1f) p2 -= 1f;
                if (i < fAtt) fe = (float)i / fAtt; else fe = 0.55f + (fe - 0.55f) * fK;
                if ((i & 7) == 0)
                {
                    float u = (float)i / gate;
                    float w = wah > 0f ? 1f - wah + wah * MathF.Sin(MathF.PI * Dsp.Clamp01(u)) : 1f;
                    svf.Set(f * (1.4f + 4.5f * vel * fe) * w, 0.9f, sr);
                }
                v = svf.Process(v, FilterKind.LowPass);
                if (i >= gate) r *= rK; else f *= k;
                t[i] = v * r * MathF.Min(1f, (float)i / attS) * amp;
            }
            TailFade(t, len, sr, 6f);
            b.Add(start, t, len, send);
        }

        // ---------------------------------------------------------------- percussion

        public static void Kick(in Bus b, int start, float vel, float gain, float f0 = 118f, float f1 = 46f, float tau = 0.09f)
        {
            int sr = b.sr, len = (int)(MathF.Min(tau * 5f, 0.6f) * sr);
            float[] t = Tmp(len);
            float ph = 0f, pK = Decay(0.028f, sr), pe = 1f, aK = Decay(tau, sr), a = 1f;
            float attS = MathF.Max(1f, 0.002f * sr), amp = vel * gain;
            for (int i = 0; i < len; i++)
            {
                float f = f1 + (f0 - f1) * pe;
                t[i] = Dsp.Sin(ph) * a * MathF.Min(1f, i / attS) * amp;
                ph += f / sr; if (ph >= 1f) ph -= 1f;
                pe *= pK; a *= aK;
            }
            TailFade(t, len, sr, 8f);
            b.Add(start, t, len, 0f);
        }

        /// <summary>Wood block / clave / UI tick: two short inharmonic sine partials.</summary>
        public static void Wood(in Bus b, int start, float hz, float vel, float gain, float send = 0f, float tau = 0.018f)
        {
            int sr = b.sr, len = (int)(tau * 6f * sr);
            if (len < 4) len = 4;
            float[] t = Tmp(len);
            float d1 = hz / sr, d2 = d1 * 2.71f, p1 = 0f, p2 = 0f;
            bool h2 = hz * 2.71f < sr * 0.45f;
            float k1 = Decay(tau, sr), k2 = Decay(tau * 0.45f, sr), a1 = 1f, a2 = 0.3f;
            float attS = MathF.Max(1f, 0.0004f * sr), amp = vel * gain;
            for (int i = 0; i < len; i++)
            {
                float v = a1 * Dsp.Sin(p1);
                p1 += d1; if (p1 >= 1f) p1 -= 1f;
                if (h2) { v += a2 * Dsp.Sin(p2); p2 += d2; if (p2 >= 1f) p2 -= 1f; }
                t[i] = v * MathF.Min(1f, i / attS) * amp;
                a1 *= k1; a2 *= k2;
            }
            TailFade(t, len, sr, 2f);
            b.Add(start, t, len, send);
        }

        public static void Rim(in Bus b, int start, float vel, float gain, float send)
        {
            Wood(b, start, 1720f, vel, gain, send, 0.011f);
            Wood(b, start, 430f, vel, gain * 0.35f, send, 0.02f);
        }

        static void NoiseHit(in Bus b, int start, float seconds, float attack, float tau, Biquad filter, float amp, float send, uint seed)
        {
            int sr = b.sr, len = Math.Max(4, (int)(seconds * sr));
            float[] t = Tmp(len);
            var nz = new Noise(seed);
            float aK = Decay(tau, sr), a = 1f, attS = MathF.Max(1f, attack * sr);
            for (int i = 0; i < len; i++)
            {
                float e;
                if (i < attS) e = i / attS; else { e = a; a *= aK; }
                t[i] = filter.Process(nz.White()) * e * amp;
            }
            TailFade(t, len, sr, 3f);
            b.Add(start, t, len, send);
        }

        public static void Shaker(in Bus b, int start, float vel, float gain, float send, uint seed) =>
            NoiseHit(b, start, 0.085f, 0.007f, 0.017f, Biquad.BandPass(MathF.Min(6200f, b.sr * 0.4f), 1.1f, b.sr), vel * gain * 2.2f, send, seed);

        public static void Hat(in Bus b, int start, float vel, float gain, float send, bool open, uint seed) =>
            NoiseHit(b, start, open ? 0.3f : 0.07f, 0.0006f, open ? 0.07f : 0.012f, Biquad.HighPass(MathF.Min(6500f, b.sr * 0.4f), 0.8f, b.sr), vel * gain * 1.2f, send, seed);

        /// <summary>Soft brushed snare for the lo-fi kit.</summary>
        public static void Brush(in Bus b, int start, float vel, float gain, float send, uint seed)
        {
            NoiseHit(b, start, 0.3f, 0.004f, 0.06f, Biquad.BandPass(2100f, 0.6f, b.sr), vel * gain * 1.6f, send, seed);
            Wood(b, start, 188f, vel, gain * 0.45f, send, 0.035f);
        }

        public static void Conga(in Bus b, int start, float hz, float vel, float gain, float send, bool slap, uint seed)
        {
            int sr = b.sr;
            float tau = slap ? 0.045f : 0.13f;
            int len = (int)(tau * 5f * sr);
            float[] t = Tmp(len);
            float ph = 0f, pK = Decay(0.018f, sr), pe = 1f, aK = Decay(tau, sr), a = 1f;
            float attS = MathF.Max(1f, 0.001f * sr), amp = vel * gain;
            var nz = new Noise(seed);
            var bp = Biquad.BandPass(slap ? 2400f : 1500f, 1f, sr);
            float nK = Decay(0.008f, sr), ne = slap ? 0.9f : 0.3f;
            for (int i = 0; i < len; i++)
            {
                float f = hz * (1f + 0.12f * pe);
                float v = Dsp.Sin(ph) * a + bp.Process(nz.White()) * ne;
                ph += f / sr; if (ph >= 1f) ph -= 1f;
                t[i] = v * MathF.Min(1f, i / attS) * amp;
                pe *= pK; a *= aK; ne *= nK;
            }
            TailFade(t, len, sr, 5f);
            b.Add(start, t, len, send);
        }
    }
}
