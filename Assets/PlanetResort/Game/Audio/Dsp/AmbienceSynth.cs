// Looping ambience beds at 22.05 kHz mono, built from filtered noise, slow LFOs and scattered grains.
// Steady noise beds are rendered slightly long and equal-power crossfaded into a loop; every LFO period divides
// the loop length and every grain wraps around the end, so all layers are seamless.
using System;

namespace PlanetResort.Game
{
    public enum AmbienceLayer { Ocean, Wind, Rain, Birds, Crickets, Crowd, SpaceHum }

    public static class AmbienceSynth
    {
        public const int SampleRate = 22050;
        public static readonly int Count = Enum.GetValues(typeof(AmbienceLayer)).Length;

        public static float Seconds(AmbienceLayer layer)
        {
            switch (layer)
            {
                case AmbienceLayer.Ocean: return 12f;
                case AmbienceLayer.Wind: return 10f;
                case AmbienceLayer.Rain: return 6f;
                case AmbienceLayer.Birds: return 13f;
                case AmbienceLayer.Crickets: return 8f;
                case AmbienceLayer.Crowd: return 10f;
                default: return 8f;
            }
        }

        /// <summary>RMS each bed is normalised to; the director's mix assumes these.</summary>
        public static float TargetRms(AmbienceLayer layer)
        {
            switch (layer)
            {
                case AmbienceLayer.Birds: return 0.05f;
                case AmbienceLayer.Crickets: return 0.05f;
                default: return 0.12f;
            }
        }

        public static float[] Render(AmbienceLayer layer)
        {
            float[] x;
            switch (layer)
            {
                case AmbienceLayer.Ocean: x = Ocean(); break;
                case AmbienceLayer.Wind: x = Wind(); break;
                case AmbienceLayer.Rain: x = Rain(); break;
                case AmbienceLayer.Birds: x = Birds(); break;
                case AmbienceLayer.Crickets: x = Crickets(); break;
                case AmbienceLayer.Crowd: x = Crowd(); break;
                default: x = SpaceHum(); break;
            }
            Dsp.RemoveDc(x);
            Dsp.NormalizeRms(x, TargetRms(layer));
            Dsp.Limit(x, 0.85f, SampleRate, 4f, 120f, true);
            if (Dsp.Peak(x) > 0.9f) Dsp.NormalizePeak(x, 0.9f);
            return x;
        }

        const int sr = SampleRate;
        const int Fade = sr;        // one second of overlap for the noise beds

        static int Len(AmbienceLayer l) => (int)(Seconds(l) * sr);

        /// <summary>Distance from t to event time e on a circle of the given period, signed (negative = before the event).</summary>
        static float Circ(float t, float e, float period)
        {
            float d = t - e;
            d -= period * MathF.Round(d / period);
            return d;
        }

        // ---------------------------------------------------------------- ocean surf

        static float[] Ocean()
        {
            int loop = Len(AmbienceLayer.Ocean), n = loop + Fade;
            float T = Seconds(AmbienceLayer.Ocean);
            float[] waveAt = { 0.9f, 5.1f, 8.8f }, waveGain = { 1f, 0.75f, 0.9f };
            var x = new float[n];
            var rumble = new Noise(11); var body = new Noise(12); var foam = new Noise(13);
            var rumbleLp = new OnePole(170f, sr);
            var bodyLp = new Svf();
            var foamHp = Biquad.HighPass(2800f, 0.7f, sr);
            var fizz = new OnePole(6f, sr);
            float swell = 0f, hiss = 0f;
            for (int i = 0; i < n; i++)
            {
                if ((i & 31) == 0)
                {
                    float t = (i % loop) / (float)sr;
                    swell = 0f; hiss = 0f;
                    for (int w = 0; w < waveAt.Length; w++)
                    {
                        float d = Circ(t, waveAt[w], T);
                        // The wave gathers for ~2 s, breaks, then drains away.
                        float e = d < 0f ? (d > -2.2f ? MathF.Pow(1f + d / 2.2f, 2.2f) : 0f) : MathF.Exp(-d / 1.15f);
                        float h = d < -0.25f ? 0f : (d < 0f ? 1f + d / 0.25f : MathF.Exp(-d / 0.95f));
                        swell += e * waveGain[w]; hiss += h * waveGain[w];
                    }
                    bodyLp.Set(320f + 2300f * MathF.Pow(MathF.Min(swell, 1.2f), 1.5f), 0.6f, sr);
                }
                float v = rumbleLp.Lp(rumble.Brown()) * (0.5f + 0.9f * swell) * 2.2f;
                v += bodyLp.Process(body.Pink(), FilterKind.LowPass) * (0.12f + 0.88f * swell) * 2.4f;
                float f = foam.White();
                float fz = 0.7f + 2.5f * MathF.Abs(fizz.Lp(f));        // slow sparkle in the foam
                v += foamHp.Process(f) * hiss * 0.22f * fz;
                x[i] = v;
            }
            return Dsp.MakeLoop(x, loop, Fade, true);
        }

        // ---------------------------------------------------------------- wind

        static float[] Wind()
        {
            int loop = Len(AmbienceLayer.Wind), n = loop + Fade;
            var x = new float[n];
            var nz = new Noise(21); var nz2 = new Noise(22);
            var bp = new Svf(); var whistle = new Svf();
            var low = new OnePole(140f, sr);
            float gust = 0.5f;
            for (int i = 0; i < n; i++)
            {
                if ((i & 31) == 0)
                {
                    float p = (i % loop) / (float)loop;      // 0..1 around the loop; all LFOs are whole cycles
                    float l1 = 0.6f * Dsp.Sin(p + 0.1f) + 0.3f * Dsp.Sin(2f * p + 0.37f) + 0.2f * Dsp.Sin(5f * p + 0.71f);
                    float l2 = 0.55f * Dsp.Sin(p + 0.62f) + 0.3f * Dsp.Sin(3f * p + 0.2f) + 0.15f * Dsp.Sin(7f * p + 0.5f);
                    float fc = 480f * MathF.Pow(2f, 0.85f * l1);
                    bp.Set(fc, 2.2f, sr);
                    whistle.Set(fc * 2.6f, 9f, sr);
                    gust = 0.55f + 0.45f * l2;
                }
                float w = nz.Pink();
                float v = bp.Process(w, FilterKind.BandPass) * 1.6f + whistle.Process(w, FilterKind.BandPass) * 0.12f * gust;
                v += low.Lp(nz2.Brown()) * 0.9f;
                x[i] = v * gust;
            }
            return Dsp.MakeLoop(x, loop, Fade, true);
        }

        // ---------------------------------------------------------------- rain

        static float[] Rain()
        {
            int loop = Len(AmbienceLayer.Rain), n = loop + Fade;
            var x = new float[n];
            var nz = new Noise(31); var nz2 = new Noise(32);
            var hp = Biquad.HighPass(1300f, 0.7f, sr);
            var pres = Biquad.Peak(3600f, 0.8f, 5f, sr);
            var patter = new Svf(); patter.Set(420f, 0.8f, sr);
            for (int i = 0; i < n; i++)
                x[i] = pres.Process(hp.Process(nz.White())) * 0.5f + patter.Process(nz2.Pink(), FilterKind.BandPass) * 0.5f;
            float[] o = Dsp.MakeLoop(x, loop, Fade, true);
            // Individual drops close to the listener.
            var bus = new Bus(o, sr, true);
            var r = new Noise(33);
            for (int i = 0; i < 420; i++)
                Inst.Click(bus, r.Range(0, loop), r.Range(0.02f, 0.14f) * r.Value, r.Range(1800f, 7000f), (uint)(3000 + i), r.Range(2f, 7f));
            for (int i = 0; i < 26; i++)        // fat plops
                Inst.Tone(bus, r.Range(0, loop), r.Range(0.02f, 0.04f), r.Range(500f, 900f), r.Range(1100f, 1900f), Wave.Sine, r.Range(0.05f, 0.14f), 0.003f, 1.2f);
            return o;
        }

        // ---------------------------------------------------------------- daytime birds and insects

        static float[] Birds()
        {
            int loop = Len(AmbienceLayer.Birds);
            var x = new float[loop];
            var bus = new Bus(x, sr, true);
            var r = new Noise(41);
            float T = Seconds(AmbienceLayer.Birds);
            // Cicada-like shimmer: band-passed noise with a fast flutter, swelling once per loop. Flutter and swell are whole cycles.
            {
                var nz = new Noise(42);
                var bp = Biquad.BandPass(5600f, 6f, sr);
                var tmp = new float[loop + Fade];
                int flutterCycles = (int)(47f * T);
                for (int i = 0; i < tmp.Length; i++)
                {
                    float p = (i % loop) / (float)loop;
                    float swell = 0.35f + 0.65f * MathF.Pow(0.5f - 0.5f * MathF.Cos(Dsp.Tau * p), 2f);
                    float flutter = 0.6f + 0.4f * Dsp.Sin(p * flutterCycles);
                    tmp[i] = bp.Process(nz.White()) * swell * flutter * 0.1f;
                }
                float[] bed = Dsp.MakeLoop(tmp, loop, Fade, true);
                for (int i = 0; i < loop; i++) x[i] += bed[i];
            }
            // Phrases from four "species", scattered with varying distance.
            for (int ph = 0; ph < 11; ph++)
            {
                float at = (ph + r.Range(0.1f, 0.9f)) * T / 11f;
                float dist = r.Range(0.25f, 1f);
                int species = ph % 4;
                switch (species)
                {
                    case 0:     // tweeter: quick up-chirps in a row
                    {
                        int reps = r.Range(3, 7);
                        float f = r.Range(3000f, 3800f);
                        for (int k = 0; k < reps; k++)
                            Inst.Tone(bus, bus.At(at + k * 0.115f), 0.07f, f, f * 1.32f, Wave.Sine, 0.5f * dist, 0.012f, 1f);
                        break;
                    }
                    case 1:     // whistler: two slow slurred notes
                    {
                        float f = r.Range(1700f, 2100f);
                        Inst.Tone(bus, bus.At(at), 0.26f, f, f * 1.25f, Wave.Sine, 0.45f * dist, 0.05f, 0.7f, 0f, 9f, 0.012f);
                        Inst.Tone(bus, bus.At(at + 0.34f), 0.34f, f * 1.25f, f * 0.95f, Wave.Sine, 0.45f * dist, 0.05f, 0.8f, 0f, 9f, 0.012f);
                        break;
                    }
                    case 2:     // parrot-ish: reedy descending squawks
                    {
                        float f = r.Range(2300f, 2700f);
                        for (int k = 0; k < 2; k++)
                            Inst.Tone(bus, bus.At(at + k * 0.26f), 0.17f, f, f * 0.62f, Wave.Triangle, 0.4f * dist, 0.01f, 0.8f, 0f, 45f, 0.05f);
                        break;
                    }
                    default:    // triller
                    {
                        float f = r.Range(4200f, 5000f);
                        int reps = r.Range(7, 13);
                        for (int k = 0; k < reps; k++)
                            Inst.Tone(bus, bus.At(at + k * 0.045f), 0.03f, f, f * 0.9f, Wave.Sine, 0.32f * dist, 0.006f, 1f);
                        break;
                    }
                }
            }
            return x;
        }

        // ---------------------------------------------------------------- night crickets and a frog

        static float[] Crickets()
        {
            int loop = Len(AmbienceLayer.Crickets);
            var x = new float[loop];
            float T = Seconds(AmbienceLayer.Crickets);
            float[] carrier = { 4300f, 4750f, 3900f };
            int[] chirps = { 16, 13, 10 };          // chirps per loop: whole numbers so the pattern closes
            float[] gain = { 0.5f, 0.35f, 0.18f };
            float[] offset = { 0.05f, 0.21f, 0.4f };
            for (int c = 0; c < 3; c++)
            {
                float period = T / chirps[c];
                int pulse = (int)(0.013f * sr), gap = (int)(0.021f * sr);
                for (int k = 0; k < chirps[c]; k++)
                {
                    int at = (int)((offset[c] + k * period) * sr);
                    for (int p = 0; p < 3; p++)
                    {
                        float ph = 0f, dt = carrier[c] / sr;
                        for (int i = 0; i < pulse; i++)
                        {
                            float w = 0.5f - 0.5f * MathF.Cos(Dsp.Tau * i / pulse);
                            int idx = (at + p * gap + i) % loop;
                            x[idx] += Dsp.Sin(ph) * w * gain[c] * (p == 0 ? 0.7f : 1f);
                            ph += dt; if (ph >= 1f) ph -= 1f;
                        }
                    }
                }
            }
            // A sleepy frog, twice per loop.
            var bus = new Bus(x, sr, true);
            float[] frogAt = { 2.3f, 6.4f };
            for (int f = 0; f < 2; f++)
                for (int k = 0; k < 5; k++)
                    Inst.Tone(bus, bus.At(frogAt[f] + k * 0.042f), 0.034f, 520f, 380f, Wave.Pulse25, 0.1f, 0.004f, 1f);
            return x;
        }

        // ---------------------------------------------------------------- crowd murmur

        static float[] Crowd()
        {
            int loop = Len(AmbienceLayer.Crowd), n = loop + Fade;
            float T = Seconds(AmbienceLayer.Crowd);
            var tmp = new float[n];
            var nz = new Noise(51);
            var b1 = Biquad.BandPass(480f, 0.7f, sr);
            var b2 = Biquad.BandPass(1500f, 0.9f, sr);
            for (int i = 0; i < n; i++)
            {
                float p = (i % loop) / (float)loop;
                float sway = 0.8f + 0.2f * Dsp.Sin(3f * p + 0.3f);
                float w = nz.Pink();
                tmp[i] = (b1.Process(w) + 0.45f * b2.Process(w)) * sway * 0.5f;
            }
            float[] x = Dsp.MakeLoop(tmp, loop, Fade, true);

            // Babble: many short vowel-like blips at speaking pitch through two formants.
            var r = new Noise(52);
            var voice = new float[(int)(0.3f * sr)];
            var f1 = new Svf(); var f2 = new Svf();
            for (int k = 0; k < 190; k++)
            {
                int start = r.Range(0, loop), len = (int)(r.Range(0.08f, 0.22f) * sr);
                Blip(voice, len, r.Range(105f, 270f), r.Range(0.9f, 1.12f), r.Range(300f, 800f), r.Range(950f, 2300f), ref f1, ref f2);
                float g = r.Range(0.05f, 0.22f);
                for (int i = 0; i < len; i++) x[(start + i) % loop] += voice[i] * g;
            }
            // A couple of laughs: descending "ha ha ha ha".
            float[] laughAt = { 3.1f, 7.6f };
            for (int l = 0; l < 2; l++)
            {
                float hz = r.Range(240f, 330f);
                for (int k = 0; k < 5; k++)
                {
                    int start = (int)((laughAt[l] + k * 0.16f) * sr), len = (int)(0.1f * sr);
                    Blip(voice, len, hz * (1f - 0.07f * k), 0.9f, 780f, 1250f, ref f1, ref f2);
                    for (int i = 0; i < len; i++) x[(start + i) % loop] += voice[i] * 0.2f * (1f - 0.12f * k);
                }
            }
            return x;
        }

        static void Blip(float[] dst, int len, float hz, float glide, float formant1, float formant2, ref Svf f1, ref Svf f2)
        {
            f1.Set(formant1, 4f, sr); f2.Set(formant2, 5f, sr);
            float ph = 0f, f = hz, k = MathF.Pow(glide, 1f / len);
            for (int i = 0; i < len; i++)
            {
                float dt = f / sr;
                float src = Dsp.Pulse(ph, dt, 0.3f);
                ph += dt; if (ph >= 1f) ph -= 1f;
                f *= k;
                float w = 0.5f - 0.5f * MathF.Cos(Dsp.Tau * i / len);
                dst[i] = (f1.Process(src, FilterKind.BandPass) + 0.6f * f2.Process(src, FilterKind.BandPass)) * w;
            }
        }

        // ---------------------------------------------------------------- orbit hum (whole planet in view)

        static float[] SpaceHum()
        {
            int loop = Len(AmbienceLayer.SpaceHum), n = loop + Fade;
            float T = Seconds(AmbienceLayer.SpaceHum);
            var tmp = new float[n];
            var nz = new Noise(61);
            var air = Biquad.BandPass(320f, 0.6f, sr);
            for (int i = 0; i < n; i++) tmp[i] = air.Process(nz.Pink()) * 0.35f;
            float[] x = Dsp.MakeLoop(tmp, loop, Fade, true);
            // Drone partials: every frequency is a whole number of cycles per loop. Upper partials keep it audible on phone speakers.
            float[] hz = { 55f, 82.5f, 110.125f, 165f, 220.25f, 330.125f };
            float[] amp = { 0.5f, 0.35f, 0.3f, 0.2f, 0.12f, 0.05f };
            for (int p = 0; p < hz.Length; p++)
            {
                double cycles = Math.Round(hz[p] * T);
                double lfoCycles = 1 + p % 3;
                for (int i = 0; i < loop; i++)
                {
                    double u = (double)i / loop;
                    float trem = 0.75f + 0.25f * (float)Math.Sin(2.0 * Math.PI * (lfoCycles * u + p * 0.17));
                    x[i] += amp[p] * trem * (float)Math.Sin(2.0 * Math.PI * cycles * u);
                }
            }
            return x;
        }
    }
}
