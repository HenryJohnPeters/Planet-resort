// The complete one-shot bank: one recipe per Sfx value, rendered at 22.05 kHz mono.
// Recipes are layered from Inst voices; every clip is DC-free, edge-faded and peak-trimmed to a per-sound level
// so the bank is balanced without any runtime gain table.
using System;

namespace PlanetResort.Game
{
    public struct SfxSpec
    {
        public float seconds;   // designed clip length
        public float peak;      // peak level the clip is trimmed to (acts as the loudness balance of the bank)
        public float reverb;    // wet amount of the baked room tail (0 = dry)
        public SfxSpec(float seconds, float peak, float reverb = 0f) { this.seconds = seconds; this.peak = peak; this.reverb = reverb; }
    }

    public static class SfxSynth
    {
        public const int SampleRate = 22050;
        public static readonly int Count = Enum.GetValues(typeof(Sfx)).Length;

        public static SfxSpec Spec(Sfx id)
        {
            switch (id)
            {
                case Sfx.Tap: return new SfxSpec(0.08f, 0.38f);
                case Sfx.Back: return new SfxSpec(0.17f, 0.40f);
                case Sfx.Open: return new SfxSpec(0.19f, 0.40f);
                case Sfx.Close: return new SfxSpec(0.17f, 0.38f);
                case Sfx.Tab: return new SfxSpec(0.045f, 0.35f);
                case Sfx.Toggle: return new SfxSpec(0.12f, 0.38f);
                case Sfx.Error: return new SfxSpec(0.32f, 0.50f);
                case Sfx.Deny: return new SfxSpec(0.22f, 0.50f);
                case Sfx.PickUp: return new SfxSpec(0.17f, 0.45f);
                case Sfx.PlaceBuilding: return new SfxSpec(0.90f, 0.85f, 0.12f);
                case Sfx.PlaceDeco: return new SfxSpec(0.36f, 0.60f);
                case Sfx.Rotate: return new SfxSpec(0.03f, 0.30f);
                case Sfx.SnapTick: return new SfxSpec(0.04f, 0.35f);
                case Sfx.Demolish: return new SfxSpec(0.75f, 0.80f);
                case Sfx.Upgrade: return new SfxSpec(0.90f, 0.70f, 0.18f);
                case Sfx.Recolor: return new SfxSpec(0.36f, 0.50f);
                case Sfx.PathStart: return new SfxSpec(0.26f, 0.50f);
                case Sfx.PathDraw: return new SfxSpec(0.055f, 0.40f);
                case Sfx.PathDone: return new SfxSpec(0.50f, 0.55f, 0.10f);
                case Sfx.Sculpt: return new SfxSpec(0.22f, 0.50f);
                case Sfx.Undo: return new SfxSpec(0.17f, 0.40f);
                case Sfx.Redo: return new SfxSpec(0.17f, 0.40f);
                case Sfx.Coin: return new SfxSpec(0.45f, 0.55f);
                case Sfx.CoinBig: return new SfxSpec(1.00f, 0.65f, 0.15f);
                case Sfx.LevelUp: return new SfxSpec(1.60f, 0.80f, 0.25f);
                case Sfx.Objective: return new SfxSpec(0.95f, 0.65f, 0.20f);
                case Sfx.Unlock: return new SfxSpec(1.00f, 0.65f, 0.18f);
                case Sfx.Star: return new SfxSpec(0.60f, 0.50f, 0.15f);
                case Sfx.ShipArrive: return new SfxSpec(2.20f, 0.70f);
                case Sfx.ShipLand: return new SfxSpec(1.20f, 0.70f);
                case Sfx.ShipDepart: return new SfxSpec(2.40f, 0.70f);
                case Sfx.RadioJingle: return new SfxSpec(RadioVoiceSynth.JingleSeconds, 0.60f);
                case Sfx.RadioBlip: return new SfxSpec(0.10f, 0.40f);
                case Sfx.Alert: return new SfxSpec(0.80f, 0.60f, 0.10f);
                case Sfx.EventStart: return new SfxSpec(1.10f, 0.65f, 0.18f);
                case Sfx.EventGood: return new SfxSpec(0.95f, 0.65f, 0.20f);
                case Sfx.EventBad: return new SfxSpec(1.10f, 0.65f, 0.10f);
                case Sfx.Camera: return new SfxSpec(0.36f, 0.40f);
                case Sfx.Shutter: return new SfxSpec(0.15f, 0.55f);
                case Sfx.Splash: return new SfxSpec(0.95f, 0.65f);
                case Sfx.Whoosh: return new SfxSpec(0.42f, 0.50f);
                case Sfx.Pop: return new SfxSpec(0.09f, 0.50f);
                case Sfx.Catch: return new SfxSpec(0.62f, 0.60f);
                case Sfx.Fanfare: return new SfxSpec(2.60f, 0.85f, 0.25f);
                case Sfx.Thunder: return new SfxSpec(3.20f, 0.80f, 0.30f);
                default: return new SfxSpec(0.1f, 0.4f);
            }
        }

        public static float[] Render(Sfx id)
        {
            SfxSpec spec = Spec(id);
            const int sr = SampleRate;
            var x = new float[(int)(spec.seconds * sr + 0.5f)];
            if (id == Sfx.RadioJingle)
            {
                float[] j = RadioVoiceSynth.RenderJingle();
                Array.Copy(j, x, Math.Min(j.Length, x.Length));
            }
            else
            {
                var b = new Bus(x, sr);
                Recipe(id, b);
            }
            if (spec.reverb > 0f) Dsp.AddReverb(x, sr, 0.9f, spec.reverb);
            Dsp.RemoveDc(x);
            Dsp.FadeEdges(x, sr / 2000, Math.Max(sr / 150, (int)(x.Length * 0.06f)));
            Dsp.NormalizePeak(x, spec.peak);
            return x;
        }

        static float M(float midi) => Dsp.MidiToHz(midi);

        static readonly Func<float, float> Swell = u => u < 0.8f ? MathF.Pow(u / 0.8f, 1.5f) : (1f - u) / 0.2f;
        static readonly Func<float, float> Hump = u => MathF.Pow(MathF.Sin(MathF.PI * u), 1.5f);
        /// <summary>Thunder roll: swells over the first fifth, then rumbles down with a slow wobble, silent well before the end.</summary>
        static readonly Func<float, float> Roll = u =>
            MathF.Min(1f, u * 5f) * MathF.Pow(MathF.Max(0f, 1f - u), 2.2f) * (0.75f + 0.25f * MathF.Sin(u * 23f) * MathF.Sin(u * 7f + 1f));

        static void Recipe(Sfx id, in Bus b)
        {
            switch (id)
            {
                // ------------------------------------------------------------ interface
                case Sfx.Tap:
                    Inst.Tone(b, 0, 0.065f, 900f, 620f, Wave.Sine, 0.8f, 0.001f, 2.5f);
                    Inst.Click(b, 0, 0.18f, 3000f, 11);
                    break;
                case Sfx.Back:
                    Inst.Tone(b, 0, 0.07f, 660f, 600f, Wave.Triangle, 0.7f, 0.002f, 2f);
                    Inst.Tone(b, b.At(0.07f), 0.09f, 495f, 440f, Wave.Triangle, 0.7f, 0.002f, 2f);
                    break;
                case Sfx.Open:
                    Inst.Tone(b, 0, 0.17f, 320f, 760f, Wave.Sine, 0.7f, 0.012f, 1.5f);
                    Inst.NoiseSweep(b, 0, 0.17f, NoiseColor.White, FilterKind.BandPass, 800f, 3000f, 1.2f, 0.3f, 0.05f, 1.5f, 21);
                    break;
                case Sfx.Close:
                    Inst.Tone(b, 0, 0.15f, 700f, 300f, Wave.Sine, 0.7f, 0.006f, 1.5f);
                    Inst.NoiseSweep(b, 0, 0.15f, NoiseColor.White, FilterKind.BandPass, 2600f, 700f, 1.2f, 0.25f, 0.02f, 1.5f, 22);
                    break;
                case Sfx.Tab:
                    Inst.Wood(b, 0, 1250f, 0.8f, 1f, 0f, 0.01f);
                    Inst.Click(b, 0, 0.12f, 2600f, 31);
                    break;
                case Sfx.Toggle:
                    Inst.Tone(b, 0, 0.045f, 780f, 780f, Wave.Sine, 0.6f, 0.001f, 2f);
                    Inst.Tone(b, b.At(0.048f), 0.065f, 1170f, 1170f, Wave.Sine, 0.7f, 0.001f, 2.5f);
                    break;
                case Sfx.Error:   // soft low "uh-oh"
                    Inst.Tone(b, 0, 0.12f, 233f, 220f, Wave.Triangle, 0.8f, 0.005f, 1.2f);
                    Inst.Tone(b, b.At(0.15f), 0.16f, 196f, 185f, Wave.Triangle, 0.8f, 0.005f, 1.2f);
                    Inst.Tone(b, 0, 0.12f, 466f, 440f, Wave.Sine, 0.15f, 0.005f, 1.5f);
                    Inst.Tone(b, b.At(0.15f), 0.16f, 392f, 370f, Wave.Sine, 0.15f, 0.005f, 1.5f);
                    break;
                case Sfx.Deny:    // two muted knocks
                    Inst.Tone(b, 0, 0.07f, 175f, 140f, Wave.Sine, 0.9f, 0.002f, 2f);
                    Inst.Wood(b, 0, 410f, 0.35f, 1f, 0f, 0.012f);
                    Inst.Tone(b, b.At(0.1f), 0.1f, 150f, 118f, Wave.Sine, 0.9f, 0.002f, 2f);
                    Inst.Wood(b, b.At(0.1f), 360f, 0.35f, 1f, 0f, 0.012f);
                    break;

                // ------------------------------------------------------------ construction
                case Sfx.PickUp:
                    Inst.Tone(b, 0, 0.14f, 380f, 980f, Wave.Sine, 0.7f, 0.004f, 1.5f);
                    Inst.NoiseSweep(b, 0, 0.14f, NoiseColor.White, FilterKind.BandPass, 1500f, 4000f, 1f, 0.2f, 0.04f, 1.5f, 41);
                    break;
                case Sfx.PlaceBuilding:   // soft thump + rising pluck chord + tiny sparkle
                    Inst.Tone(b, 0, 0.2f, 130f, 50f, Wave.Sine, 0.95f, 0.002f, 2f);
                    Inst.NoiseSweep(b, 0, 0.16f, NoiseColor.Pink, FilterKind.LowPass, 1400f, 300f, 0.7f, 0.9f, 0.003f, 2f, 51);
                    for (int i = 0; i < 4; i++)
                        Inst.Pluck(b, b.At(0.035f + 0.045f * i), M(new[] { 72, 76, 79, 84 }[i]), 0.5f, 0.6f + 0.1f * i, 0.55f, 0f, 0.65f, (uint)(60 + i));
                    Inst.Marimba(b, b.At(0.17f), M(84), 0.6f, 0.4f, 0f);
                    Inst.Bell(b, b.At(0.26f), 3520f, 0.07f, 0.13f, 2f, 1f);
                    Inst.Bell(b, b.At(0.33f), 4699f, 0.06f, 0.11f, 2f, 1f);
                    Inst.Bell(b, b.At(0.40f), 5274f, 0.06f, 0.09f, 2f, 1f);
                    break;
                case Sfx.PlaceDeco:       // lighter pop
                    Inst.Tone(b, 0, 0.055f, 540f, 260f, Wave.Sine, 0.65f, 0.001f, 2f);
                    Inst.Pluck(b, b.At(0.012f), M(79), 0.26f, 0.7f, 0.6f, 0f, 0.7f, 71);
                    Inst.Bell(b, b.At(0.07f), 4186f, 0.06f, 0.1f, 2f, 1f);
                    break;
                case Sfx.Rotate:
                    Inst.Wood(b, 0, 1800f, 0.5f, 1f, 0f, 0.005f);
                    Inst.Click(b, 0, 0.3f, 2200f, 81, 3f);
                    break;
                case Sfx.SnapTick:
                    Inst.Wood(b, 0, 2600f, 0.6f, 1f, 0f, 0.006f);
                    Inst.Tone(b, 0, 0.05f, 1760f, 1760f, Wave.Sine, 0.3f, 0.001f, 3f);
                    break;
                case Sfx.Demolish:        // puff of dust + descending pluck + debris
                {
                    Inst.NoiseSweep(b, 0, 0.5f, NoiseColor.Pink, FilterKind.LowPass, 2600f, 250f, 0.7f, 1.6f, 0.006f, 1.8f, 91);
                    Inst.Tone(b, 0, 0.22f, 110f, 44f, Wave.Sine, 0.8f, 0.002f, 2f);
                    int[] notes = { 67, 64, 60 };
                    for (int i = 0; i < 3; i++) Inst.Pluck(b, b.At(0.05f + 0.085f * i), M(notes[i]), 0.35f, 0.65f, 0.5f, 0f, 0.3f, (uint)(95 + i));
                    var r = new Noise(97);
                    for (int i = 0; i < 6; i++) Inst.Wood(b, b.At(r.Range(0.08f, 0.45f)), r.Range(500f, 1400f), r.Range(0.1f, 0.25f), 1f, 0f, 0.008f);
                    break;
                }
                case Sfx.Upgrade:         // rising shimmer
                {
                    int[] notes = { 72, 76, 79, 83, 86 };
                    for (int i = 0; i < 5; i++) Inst.Bell(b, b.At(0.05f * i), M(notes[i]), 0.22f, 0.4f, 2f, 1.5f);
                    Inst.Bell(b, b.At(0.27f), M(91), 0.3f, 0.3f, 2f, 1.2f);
                    Inst.NoiseSweep(b, 0, 0.42f, NoiseColor.White, FilterKind.BandPass, 800f, 6000f, 1.5f, 0.2f, 0.3f, 1f, 101, 0f, Hump);
                    break;
                }
                case Sfx.Recolor:         // brush swish + marimba dab
                    Inst.NoiseSweep(b, 0, 0.21f, NoiseColor.White, FilterKind.BandPass, 1500f, 5200f, 2f, 0.6f, 0.08f, 1.2f, 111, 0f, Hump);
                    Inst.Marimba(b, b.At(0.12f), M(79), 0.7f, 0.55f, 0f);
                    break;
                case Sfx.PathStart:
                    Inst.Marimba(b, 0, M(72), 0.85f, 0.8f, 0f, 0.7f);
                    break;
                case Sfx.PathDraw:        // pitched by the director along the stroke
                    Inst.Wood(b, 0, 1046.5f, 0.7f, 1f, 0f, 0.01f);
                    Inst.Tone(b, 0, 0.06f, 1046.5f, 1046.5f, Wave.Sine, 0.3f, 0.001f, 2.5f);
                    break;
                case Sfx.PathDone:
                    Inst.Marimba(b, 0, M(79), 0.8f, 0.7f, 0f, 0.6f);
                    Inst.Marimba(b, b.At(0.09f), M(84), 0.9f, 0.7f, 0f, 0.6f);
                    Inst.Bell(b, b.At(0.1f), M(96), 0.12f, 0.12f, 2f, 1f);
                    break;
                case Sfx.Sculpt:          // earthy scrape
                    Inst.NoiseSweep(b, 0, 0.2f, NoiseColor.Brown, FilterKind.BandPass, 260f, 520f, 1f, 1.2f, 0.03f, 1.2f, 121, 0f, Hump);
                    Inst.NoiseSweep(b, 0, 0.12f, NoiseColor.Pink, FilterKind.BandPass, 1300f, 900f, 0.8f, 0.35f, 0.01f, 1.5f, 122);
                    break;
                case Sfx.Undo:
                    Inst.Tone(b, 0, 0.15f, 640f, 320f, Wave.Triangle, 0.6f, 0f, 0f, 0f, 0f, 0f, Swell);
                    break;
                case Sfx.Redo:
                    Inst.Tone(b, 0, 0.15f, 320f, 640f, Wave.Triangle, 0.6f, 0f, 0f, 0f, 0f, 0f, Swell);
                    break;

                // ------------------------------------------------------------ economy / progress
                case Sfx.Coin:            // bright two-note bell
                    Inst.Bell(b, 0, M(83), 0.07f, 0.6f, 2f, 1.4f);
                    Inst.Bell(b, b.At(0.075f), M(88), 0.14f, 0.7f, 2f, 1.4f);
                    Inst.Click(b, 0, 0.08f, 4000f, 131, 2f);
                    break;
                case Sfx.CoinBig:
                {
                    int[] notes = { 83, 88, 86, 91, 88, 95 };
                    for (int i = 0; i < 6; i++) Inst.Bell(b, b.At(0.06f * i), M(notes[i]), 0.1f, 0.5f, 2f, 1.4f);
                    Inst.Bell(b, b.At(0.38f), M(100), 0.24f, 0.35f, 2f, 1f);
                    Inst.NoiseSweep(b, b.At(0.2f), 0.5f, NoiseColor.White, FilterKind.HighPass, 6000f, 7000f, 0.7f, 0.07f, 0.05f, 2f, 141);
                    break;
                }
                case Sfx.LevelUp:
                {
                    int[] notes = { 72, 76, 79 };
                    for (int i = 0; i < 3; i++)
                    {
                        Inst.Brass(b, b.At(0.1f * i), M(notes[i]), 0.085f, 0.8f, 0.7f, 0f);
                        Inst.Bell(b, b.At(0.1f * i), M(notes[i] + 12), 0.15f, 0.3f, 2f, 1.2f);
                    }
                    Inst.Brass(b, b.At(0.3f), M(84), 0.5f, 0.9f, 0.5f, 0f);
                    Inst.Brass(b, b.At(0.3f), M(79), 0.5f, 0.7f, 0.3f, 0f);
                    Inst.Brass(b, b.At(0.3f), M(76), 0.5f, 0.7f, 0.3f, 0f);
                    Inst.Bell(b, b.At(0.3f), M(96), 0.35f, 0.3f, 2f, 1.2f);
                    Inst.Kick(b, b.At(0.3f), 0.8f, 0.6f, 110f, 60f, 0.1f);
                    Inst.Bell(b, b.At(0.46f), M(100), 0.1f, 0.12f, 2f, 1f);
                    Inst.Bell(b, b.At(0.56f), M(103), 0.1f, 0.1f, 2f, 1f);
                    Inst.Bell(b, b.At(0.66f), M(108), 0.12f, 0.09f, 2f, 1f);
                    break;
                }
                case Sfx.Objective:
                    Inst.Vibes(b, 0, M(79), 0.12f, 0.8f, 0.6f, 0f, 0f, 0f);
                    Inst.Vibes(b, b.At(0.1f), M(84), 0.12f, 0.85f, 0.6f, 0f, 0f, 0f);
                    Inst.Vibes(b, b.At(0.2f), M(88), 0.4f, 0.9f, 0.6f, 0f, 0f, 0f);
                    Inst.Bell(b, b.At(0.2f), M(100), 0.15f, 0.12f, 2f, 1f);
                    break;
                case Sfx.Unlock:          // ka-chik, then the lid opens
                {
                    Inst.Wood(b, 0, 900f, 0.8f, 1f, 0f, 0.008f);
                    Inst.Click(b, 0, 0.3f, 2400f, 151);
                    Inst.Wood(b, b.At(0.075f), 1350f, 0.9f, 1f, 0f, 0.008f);
                    Inst.Click(b, b.At(0.075f), 0.3f, 3200f, 152);
                    int[] notes = { 79, 84, 88, 91 };
                    for (int i = 0; i < 4; i++) Inst.Bell(b, b.At(0.16f + 0.05f * i), M(notes[i]), 0.25f, 0.4f, 2f, 1.3f);
                    Inst.NoiseSweep(b, b.At(0.13f), 0.36f, NoiseColor.White, FilterKind.BandPass, 2000f, 7000f, 1.5f, 0.15f, 0.2f, 1f, 153, 0f, Hump);
                    break;
                }
                case Sfx.Star:
                    Inst.Bell(b, 0, M(96), 0.05f, 0.3f, 2f, 1f);
                    Inst.Bell(b, b.At(0.045f), M(100), 0.2f, 0.6f, 2f, 1f);
                    Inst.NoiseSweep(b, b.At(0.04f), 0.3f, NoiseColor.White, FilterKind.HighPass, 7000f, 8000f, 0.7f, 0.05f, 0.01f, 2.5f, 161);
                    break;

                // ------------------------------------------------------------ world
                case Sfx.ShipArrive:      // approach: swelling engine with a doppler dip as it passes
                    Engine(b, 0, 2.15f,
                        u => u < 0.72f ? 78f + 110f * Dsp.Smooth(u / 0.72f) : 188f - 62f * Dsp.Smooth((u - 0.72f) / 0.28f),
                        u => u < 0.72f ? MathF.Pow(u / 0.72f, 1.8f) : MathF.Pow(1f - (u - 0.72f) / 0.28f, 1.3f), 171);
                    break;
                case Sfx.ShipLand:        // retro-thruster hiss, touchdown thump, hydraulic sigh
                    Inst.NoiseSweep(b, 0, 0.72f, NoiseColor.White, FilterKind.BandPass, 3200f, 700f, 0.8f, 0.8f, 0.05f, 1.4f, 181);
                    Inst.Tone(b, 0, 0.66f, 170f, 62f, Wave.Triangle, 0.3f, 0.05f, 1.2f);
                    Inst.Tone(b, b.At(0.64f), 0.24f, 105f, 44f, Wave.Sine, 1f, 0.002f, 2f);
                    Inst.NoiseSweep(b, b.At(0.64f), 0.12f, NoiseColor.Pink, FilterKind.LowPass, 900f, 300f, 0.7f, 0.9f, 0.002f, 2f, 182);
                    Inst.NoiseSweep(b, b.At(0.8f), 0.36f, NoiseColor.White, FilterKind.HighPass, 3500f, 5000f, 0.7f, 0.22f, 0.02f, 2f, 183);
                    break;
                case Sfx.ShipDepart:      // spool up, lift, fade into the sky
                    Engine(b, 0, 2.35f,
                        u => 72f * (1f + 2.6f * Dsp.Smooth(MathF.Min(1f, u / 0.6f))) * (1f - 0.18f * Dsp.Smooth((u - 0.6f) / 0.4f)),
                        u => u < 0.3f ? Dsp.Smooth(u / 0.3f) : MathF.Pow(1f - (u - 0.3f) / 0.7f, 1.6f), 191);
                    break;
                case Sfx.RadioBlip:
                    Inst.Tone(b, 0, 0.06f, 1000f, 1000f, Wave.Square, 0.35f, 0.002f, 0.5f);
                    Inst.NoiseSweep(b, 0, 0.09f, NoiseColor.White, FilterKind.BandPass, 1800f, 1800f, 1.5f, 0.35f, 0.002f, 1.5f, 201);
                    RadioVoiceSynth.RadioFilter(b.dry, b.sr, 0.5f);
                    break;
                case Sfx.Alert:           // friendly bing-bong
                    Inst.Bell(b, 0, M(88), 0.18f, 0.6f, 1f, 0.8f);
                    Inst.Bell(b, b.At(0.2f), M(84), 0.26f, 0.6f, 1f, 0.8f);
                    break;
                case Sfx.EventStart:      // slide whistle up into a little ta-da
                    Inst.Tone(b, 0, 0.36f, 520f, 1500f, Wave.Sine, 0.5f, 0.03f, 0.5f, 0f, 6.5f, 0.012f);
                    Inst.Brass(b, b.At(0.4f), M(72), 0.09f, 0.8f, 0.4f, 0f);
                    Inst.Brass(b, b.At(0.4f), M(76), 0.09f, 0.8f, 0.3f, 0f);
                    Inst.Brass(b, b.At(0.53f), M(79), 0.3f, 0.9f, 0.4f, 0f);
                    Inst.Brass(b, b.At(0.53f), M(84), 0.3f, 0.9f, 0.45f, 0f);
                    Inst.Brass(b, b.At(0.53f), M(76), 0.3f, 0.8f, 0.3f, 0f);
                    Inst.Bell(b, b.At(0.53f), M(96), 0.2f, 0.2f, 2f, 1f);
                    break;
                case Sfx.EventGood:
                {
                    int[] notes = { 84, 88, 91 };
                    for (int i = 0; i < 3; i++) Inst.Bell(b, b.At(0.07f * i), M(notes[i]), 0.16f, 0.45f, 2f, 1.3f);
                    Inst.Vibes(b, b.At(0.22f), M(84), 0.3f, 0.8f, 0.4f, 0f, 0f, 0f);
                    Inst.Vibes(b, b.At(0.22f), M(88), 0.3f, 0.8f, 0.4f, 0f, 0f, 0f);
                    Inst.Vibes(b, b.At(0.22f), M(96), 0.3f, 0.8f, 0.4f, 0f, 0f, 0f);
                    Inst.NoiseSweep(b, b.At(0.2f), 0.4f, NoiseColor.White, FilterKind.HighPass, 7000f, 8000f, 0.7f, 0.05f, 0.02f, 2f, 211);
                    break;
                }
                case Sfx.EventBad:        // sad trombone, two wahs
                    Inst.Brass(b, 0, M(58), 0.36f, 0.75f, 0.7f, 0f, M(57.3f), 0.55f);
                    Inst.Brass(b, b.At(0.42f), M(57), 0.52f, 0.75f, 0.7f, 0f, M(54.5f), 0.6f);
                    break;

                // ------------------------------------------------------------ misc
                case Sfx.Camera:          // lens servo + latch
                    Inst.Tone(b, 0, 0.23f, 420f, 640f, Wave.Triangle, 0.3f, 0.03f, 0.8f, 0f, 38f, 0.02f);
                    Inst.Wood(b, b.At(0.25f), 2000f, 0.6f, 1f, 0f, 0.006f);
                    Inst.Click(b, b.At(0.25f), 0.3f, 3000f, 221);
                    break;
                case Sfx.Shutter:
                    Inst.Click(b, 0, 0.9f, 3600f, 231, 5f);
                    Inst.NoiseSweep(b, 0, 0.035f, NoiseColor.White, FilterKind.BandPass, 4200f, 2500f, 0.9f, 0.6f, 0.0005f, 2f, 232);
                    Inst.Click(b, b.At(0.075f), 0.8f, 2800f, 233, 5f);
                    Inst.NoiseSweep(b, b.At(0.075f), 0.05f, NoiseColor.White, FilterKind.BandPass, 2500f, 1500f, 0.9f, 0.5f, 0.0005f, 2f, 234);
                    Inst.Tone(b, b.At(0.078f), 0.09f, 1900f, 1900f, Wave.Sine, 0.08f, 0.001f, 3f);
                    break;
                case Sfx.Splash:          // water plunge with bubbles and a glint
                {
                    Inst.NoiseSweep(b, 0, 0.55f, NoiseColor.White, FilterKind.BandPass, 3600f, 900f, 0.7f, 0.9f, 0.012f, 2f, 241);
                    Inst.NoiseSweep(b, 0, 0.75f, NoiseColor.Pink, FilterKind.LowPass, 700f, 400f, 0.7f, 0.8f, 0.02f, 2f, 242);
                    var r = new Noise(243);
                    for (int i = 0; i < 7; i++)
                    {
                        float f = r.Range(350f, 900f);
                        Inst.Tone(b, b.At(r.Range(0.08f, 0.62f)), r.Range(0.03f, 0.06f), f, f * r.Range(1.5f, 2.2f), Wave.Sine, r.Range(0.12f, 0.3f), 0.004f, 1f);
                    }
                    Inst.Bell(b, b.At(0.12f), M(96), 0.12f, 0.14f, 2f, 1f);
                    Inst.Bell(b, b.At(0.2f), M(100), 0.15f, 0.12f, 2f, 1f);
                    break;
                }
                case Sfx.Whoosh:
                    Inst.NoiseSweep(b, 0, 0.4f, NoiseColor.White, FilterKind.BandPass, 450f, 3400f, 1.6f, 1f, 0f, 0f, 251, 0f, Hump);
                    Inst.NoiseSweep(b, 0, 0.4f, NoiseColor.Pink, FilterKind.LowPass, 300f, 900f, 0.7f, 0.5f, 0f, 0f, 252, 0f, Hump);
                    break;
                case Sfx.Pop:
                    Inst.Tone(b, 0, 0.055f, 420f, 1300f, Wave.Sine, 0.8f, 0.001f, 1.5f);
                    Inst.Click(b, 0, 0.2f, 2500f, 261, 3f);
                    break;
                case Sfx.Catch:           // boing ... gotcha!
                    Inst.Tone(b, 0, 0.3f, 300f, 190f, Wave.Sine, 0.7f, 0.003f, 1.5f, 0f, 27f, 0.22f);
                    Inst.Tone(b, b.At(0.28f), 0.085f, 700f, 1400f, Wave.Sine, 0.5f, 0.004f, 1f);
                    Inst.Bell(b, b.At(0.36f), M(91), 0.14f, 0.55f, 2f, 1.2f);
                    break;
                case Sfx.Thunder:         // a sharp crack, then a long low roll that swells and grumbles away
                {
                    Inst.NoiseSweep(b, 0, 0.16f, NoiseColor.White, FilterKind.HighPass, 2400f, 900f, 0.7f, 0.55f, 0.0008f, 3f, 281);
                    Inst.NoiseSweep(b, 0, 0.35f, NoiseColor.Pink, FilterKind.LowPass, 1800f, 300f, 0.7f, 0.7f, 0.002f, 2.5f, 282);
                    Inst.NoiseSweep(b, b.At(0.04f), 3.0f, NoiseColor.Brown, FilterKind.LowPass, 420f, 110f, 0.8f, 2.4f, 0f, 0f, 283, 0.35f, Roll);
                    var r = new Noise(284);
                    for (int i = 0; i < 4; i++)   // grumbles inside the roll
                        Inst.NoiseSweep(b, b.At(r.Range(0.4f, 1.9f)), r.Range(0.5f, 0.9f), NoiseColor.Brown, FilterKind.LowPass,
                            r.Range(160f, 260f), 90f, 0.9f, r.Range(0.9f, 1.4f), 0f, 0f, (uint)(285 + i), 0.3f, Hump);
                    Inst.Tone(b, b.At(0.03f), 1.6f, 62f, 38f, Wave.Sine, 0.35f, 0.08f, 2.2f);
                    break;
                }
                case Sfx.Fanfare:         // ta-ta-ta TAAA
                {
                    float[] at = { 0f, 0.14f, 0.28f, 0.42f, 0.62f };
                    int[] n = { 72, 72, 72, 76, 79 };
                    float[] len = { 0.09f, 0.09f, 0.09f, 0.15f, 0.15f };
                    for (int i = 0; i < 5; i++)
                    {
                        Inst.Brass(b, b.At(at[i]), M(n[i]), len[i], 0.85f, 0.8f, 0f);
                        Inst.Brass(b, b.At(at[i]), M(n[i] - (i < 3 ? 5 : 4)), len[i], 0.7f, 0.42f, 0f);
                        Inst.Bell(b, b.At(at[i]), M(n[i] + 12), 0.12f, 0.22f, 2f, 1.2f);
                    }
                    Inst.Kick(b, 0, 0.7f, 0.5f, 110f, 60f, 0.09f);
                    int t = b.At(0.82f);
                    Inst.Brass(b, t, M(84), 1.0f, 0.95f, 0.44f, 0f);
                    Inst.Brass(b, t, M(79), 1.0f, 0.8f, 0.26f, 0f);
                    Inst.Brass(b, t, M(76), 1.0f, 0.8f, 0.24f, 0f);
                    Inst.Brass(b, t, M(60), 1.0f, 0.7f, 0.24f, 0f);
                    Inst.Bell(b, t, M(96), 0.5f, 0.3f, 2f, 1.2f);
                    Inst.Kick(b, t, 0.9f, 0.7f, 100f, 52f, 0.14f);
                    Inst.NoiseSweep(b, b.At(0.56f), 0.26f, NoiseColor.White, FilterKind.HighPass, 4000f, 7000f, 0.7f, 0.1f, 0.25f, 0.3f, 271);
                    Inst.NoiseSweep(b, t, 1.3f, NoiseColor.White, FilterKind.HighPass, 5000f, 6500f, 0.7f, 0.16f, 0.003f, 3f, 272);
                    Inst.Bell(b, b.At(1.0f), M(100), 0.12f, 0.1f, 2f, 1f);
                    Inst.Bell(b, b.At(1.12f), M(103), 0.12f, 0.09f, 2f, 1f);
                    Inst.Bell(b, b.At(1.24f), M(108), 0.14f, 0.08f, 2f, 1f);
                    break;
                }
            }
        }

        /// <summary>Spaceship engine: detuned saws + sub + band-passed roar, all following a pitch and loudness curve.</summary>
        static void Engine(in Bus b, int start, float dur, Func<float, float> pitch, Func<float, float> amp, uint seed)
        {
            int sr = b.sr, len = (int)(dur * sr);
            var t = new float[len];
            var nz = new Noise(seed);
            var lp = new Svf(); var bp = new Svf();
            float p1 = 0f, p2 = 0.4f, ps = 0f, fl = 0f, inv = 1f / len;
            for (int i = 0; i < len; i++)
            {
                float u = i * inv, f = pitch(u), d = f / sr;
                if ((i & 15) == 0) { lp.Set(f * 5f, 0.8f, sr); bp.Set(f * 8f, 1.1f, sr); }
                float v = (Dsp.Saw(p1, d) + Dsp.Saw(p2, d * 1.011f)) * 0.3f + Dsp.Sin(ps) * 0.5f;
                p1 += d; if (p1 >= 1f) p1 -= 1f;
                p2 += d * 1.011f; if (p2 >= 1f) p2 -= 1f;
                ps += d * 0.5f; if (ps >= 1f) ps -= 1f;
                v = lp.Process(v, FilterKind.LowPass) + bp.Process(nz.White(), FilterKind.BandPass) * 0.9f;
                float flutter = 1f + 0.07f * Dsp.Sin(fl);
                fl += 23f / sr; if (fl >= 1f) fl -= 1f;
                t[i] = v * flutter * amp(u);
            }
            b.Add(start, t, len, 0f);
        }
    }
}
