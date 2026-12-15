// Off-engine sanity harness for the synthesised audio (nobody can listen on the build machine, so check the numbers).
// Renders every sfx, ambience bed, music loop, club stem and a few radio lines; asserts basic signal hygiene and
// musical constraints; writes WAVs to Tools/AudioCheck/out for a human to audition later.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using PlanetResort.Game;

static class Program
{
    static int failures, warnings;
    static string outDir;

    static void Fail(string what, string msg) { failures++; Console.WriteLine($"  FAIL  {what}: {msg}"); }
    static void Warn(string what, string msg) { warnings++; Console.WriteLine($"  warn  {what}: {msg}"); }
    static void Check(bool ok, string what, string msg) { if (!ok) Fail(what, msg); }

    static int Main(string[] args)
    {
        outDir = Path.Combine(FindRepoRoot(), "Tools", "AudioCheck", "out");
        Directory.CreateDirectory(outDir);
        bool quick = args.Contains("--quick");
        if (args.Contains("--dump")) { DumpMelodies(); return 0; }

        // Touch every static table once so timings below are not dominated by JIT / table construction.
        Dsp.Sin(0.1f); SfxSynth.Render(Sfx.Tap);

        Tuning();
        double sfxMs = SfxBank();
        double sfxParallelMs = SfxBankParallel();
        Ambience();
        Radio();
        var musicMs = new List<(string, double, float)>();
        if (!quick) Music(musicMs);

        Console.WriteLine();
        Console.WriteLine("== timing on this machine ==");
        Console.WriteLine($"  sfx bank ({SfxSynth.Count} clips): {sfxMs:F0} ms single thread, {sfxParallelMs:F0} ms on 3 workers");
        foreach (var (name, ms, sec) in musicMs) Console.WriteLine($"  {name}: {ms:F0} ms for {sec:F1} s of audio ({sec * 1000.0 / ms:F0}x realtime)");
        Console.WriteLine();
        Console.WriteLine(failures == 0 ? $"ALL CHECKS PASSED ({warnings} warnings). WAVs in {outDir}" : $"{failures} CHECK(S) FAILED, {warnings} warnings");
        return failures == 0 ? 0 : 1;
    }

    /// <summary>Prints every generated melody as note names per bar (for reading the tunes without hearing them).</summary>
    static void DumpMelodies()
    {
        string[] names = { "C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B" };
        foreach (TrackDef d in MusicSynth.Tracks)
        {
            MusicSynth.Timeline(d, out int[] tl, out Chord[] chords);
            List<MelodyNote> mel = MusicSynth.ComposeMelody(d, tl, chords);
            Console.WriteLine($"-- {d.name} ({d.Bpm:F0} bpm, key {names[d.key]})");
            for (int bar = 0; bar < d.Bars; bar++)
            {
                var notes = mel.Where(m => m.step / 16 == bar).Select(m => $"{m.step % 16,2}:{names[m.midi % 12]}{m.midi / 12 - 1}/{m.len}{(m.strong ? "*" : "")}");
                Console.WriteLine($"  {bar + 1,2} {d.bars[bar],-10} {string.Join("  ", notes)}");
            }
        }
    }

    static string FindRepoRoot()
    {
        string d = AppContext.BaseDirectory;
        for (int i = 0; i < 12 && d != null; i++, d = Path.GetDirectoryName(d))
            if (Directory.Exists(Path.Combine(d, "Assets")) && Directory.Exists(Path.Combine(d, "Tools"))) return d;
        return Directory.GetCurrentDirectory();
    }

    // ------------------------------------------------------------------ generic checks

    static bool Finite(float[] x, string what)
    {
        for (int i = 0; i < x.Length; i++)
            if (float.IsNaN(x[i]) || float.IsInfinity(x[i])) { Fail(what, $"non-finite sample at {i}"); return false; }
        return true;
    }

    static void Hygiene(float[] x, string what, float rmsMin, float rmsMax)
    {
        if (!Finite(x, what)) return;
        float peak = Dsp.Peak(x), rms = Dsp.Rms(x), dc = Dsp.Mean(x);
        Check(peak <= 1.0f, what, $"peak {peak:F3} > 1.0");
        Check(MathF.Abs(dc) <= 0.02f, what, $"DC offset {dc:F4}");
        Check(rms >= rmsMin && rms <= rmsMax, what, $"RMS {rms:F4} outside [{rmsMin}, {rmsMax}]");
    }

    static float Percentile(float[] v, double p)
    {
        var c = (float[])v.Clone();
        Array.Sort(c);
        return c[(int)Math.Min(c.Length - 1, p * c.Length)];
    }

    /// <summary>The wrap-around step and curvature must look like any other place in the material.</summary>
    static void Seam(float[] x, string what)
    {
        int n = x.Length;
        var d1 = new float[n - 1];
        for (int i = 1; i < n; i++) d1[i - 1] = MathF.Abs(x[i] - x[i - 1]);
        float p99 = Percentile(d1, 0.99), max = d1.Max();
        float seam = MathF.Abs(x[0] - x[n - 1]);
        Check(seam <= MathF.Max(2f * p99, 0.01f), what, $"loop seam step {seam:F4} vs p99 step {p99:F4}");
        var d2 = new float[n - 2];
        for (int i = 2; i < n; i++) d2[i - 2] = MathF.Abs(x[i] - 2f * x[i - 1] + x[i - 2]);
        float c99 = Percentile(d2, 0.999);
        float seamCurve = MathF.Max(MathF.Abs(x[0] - 2f * x[n - 1] + x[n - 2]), MathF.Abs(x[1] - 2f * x[0] + x[n - 1]));
        Check(seamCurve <= MathF.Max(3f * c99, 0.01f), what, $"loop seam curvature {seamCurve:F4} vs p99.9 {c99:F4}");
        _ = max;
    }

    static void WriteWav(string name, float[] data, int rate, int channels = 1)
    {
        string path = Path.Combine(outDir, name + ".wav");
        using var fs = new FileStream(path, FileMode.Create);
        using var w = new BinaryWriter(fs);
        int bytes = data.Length * 2;
        w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E' });
        w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)channels);
        w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
        w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
        for (int i = 0; i < data.Length; i++) w.Write((short)Math.Round(Math.Clamp(data[i], -1f, 1f) * 32767f));
    }

    /// <summary>Loop once plus the first few seconds again, so the seam can be heard.</summary>
    static float[] WithSeamPreview(float[] loop, int rate, float extraSeconds)
    {
        int extra = Math.Min(loop.Length, (int)(extraSeconds * rate));
        var o = new float[loop.Length + extra];
        Array.Copy(loop, o, loop.Length);
        Array.Copy(loop, 0, o, loop.Length, extra);
        return o;
    }

    // ------------------------------------------------------------------ tuning

    /// <summary>Fundamental estimate by normalised autocorrelation around the expected period, parabolic refinement.</summary>
    static float EstimateHz(float[] x, int rate, float expectedHz, int from, int window)
    {
        float period = rate / expectedHz;
        // Use several periods of lag for resolution: correlate around k * period for the largest k that fits.
        // The search window is +-3 % (about +-50 cents), narrower than the distance to the next multiple.
        int k = Math.Max(1, Math.Min(12, (int)((window / 3) / (period * 1.03f))));
        int lo = Math.Max(2, (int)(period * k * 0.97f)), hi = (int)(period * k * 1.03f) + 1;
        var acf = new double[hi + 2];
        for (int lag = lo - 1; lag <= hi + 1; lag++)
        {
            double s = 0, e1 = 0, e2 = 0;
            for (int i = from; i < from + window - lag; i++) { s += x[i] * x[i + lag]; e1 += x[i] * x[i]; e2 += x[i + lag] * x[i + lag]; }
            acf[lag] = s / Math.Sqrt(e1 * e2 + 1e-20);
        }
        int best = lo;
        for (int lag = lo; lag <= hi; lag++) if (acf[lag] > acf[best]) best = lag;
        double a = acf[best - 1], b = acf[best], c = acf[best + 1];
        double off = Math.Abs(a - 2 * b + c) > 1e-12 ? 0.5 * (a - c) / (a - 2 * b + c) : 0;
        return (float)(rate * k / (best + off));
    }

    static void Tuning()
    {
        Console.WriteLine("== tuning (cents off target) ==");
        const int sr = MusicSynth.SampleRate;
        int[] notes = { 40, 52, 62, 69, 76, 84 };
        foreach (string inst in new[] { "pluck", "epiano", "marimba", "vibes", "bass", "bell", "brass", "pad" })
        {
            var line = new List<string>();
            foreach (int midi in notes)
            {
                if (inst == "bass" && midi > 62) continue;
                if ((inst == "marimba" || inst == "bell") && midi < 52) continue;
                float hz = Dsp.MidiToHz(midi);
                var x = new float[sr * 2];
                var b = new Bus(x, sr);
                switch (inst)
                {
                    case "pluck": Inst.Pluck(b, 0, hz, 1.5f, 0.8f, 1f, 0f, 0.5f, 3); break;
                    case "epiano": Inst.EPiano(b, 0, hz, 1.5f, 0.3f, 1f, 0f); break;
                    case "marimba": Inst.Marimba(b, 0, hz, 0.8f, 1f, 0f); break;
                    case "vibes": Inst.Vibes(b, 0, hz, 1.5f, 0.8f, 1f, 0f, 0f, 0f); break;
                    case "bass": Inst.Bass(b, 0, hz, 1.5f, 0.8f, 1f); break;
                    case "bell": Inst.Bell(b, 0, hz, 0.6f, 1f, 2f, 0.5f); break;
                    case "brass": Inst.Brass(b, 0, hz, 1.5f, 0.8f, 1f, 0f); break;
                    default: Inst.Pad(b, 0, hz, 1.5f, 1f, 0f); break;
                }
                Finite(x, inst);
                int from = (int)(0.05f * sr), window = (int)((inst == "marimba" ? 0.12f : 0.4f) * sr);
                float est = EstimateHz(x, sr, hz, from, window);
                float cents = 1200f * MathF.Log2(est / hz);
                line.Add($"{midi}:{cents:+0.0;-0.0}");
                // Detuned unisons (e-piano, brass, pad) sit a few cents wide by design.
                float tol = inst == "epiano" || inst == "brass" || inst == "pad" ? 8f : 5f;
                Check(MathF.Abs(cents) <= tol, $"tuning {inst} midi {midi}", $"{cents:F1} cents off");
            }
            Console.WriteLine($"  {inst,-8} {string.Join("  ", line)}");
        }
    }

    // ------------------------------------------------------------------ sfx

    static double SfxBank()
    {
        Console.WriteLine("== sfx bank (22.05 kHz mono) ==");
        const int sr = SfxSynth.SampleRate;
        double totalMs = 0; float totalSec = 0f; long bytes = 0;
        foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
        {
            var sw = Stopwatch.StartNew();
            float[] x = SfxSynth.Render(id);
            sw.Stop();
            totalMs += sw.Elapsed.TotalMilliseconds;
            SfxSpec spec = SfxSynth.Spec(id);
            string what = "sfx " + id;
            Hygiene(x, what, 0.015f, 0.45f);
            Check(x.Length == (int)(spec.seconds * sr + 0.5f), what, $"length {x.Length} != designed {spec.seconds} s");
            Check(MathF.Abs(x[0]) <= 1e-4f && MathF.Abs(x[^1]) <= 1e-4f, what, $"edges not silent ({x[0]:E1}, {x[^1]:E1})");
            float peak = Dsp.Peak(x);
            Check(MathF.Abs(peak - spec.peak) <= 0.01f, what, $"peak {peak:F3} != designed {spec.peak}");
            // The clip should have decayed naturally before the closing fade, not been chopped by it.
            int tail = Math.Max(8, x.Length / 12);
            float tailRms = Dsp.Rms(x, x.Length - tail, tail), rms = Dsp.Rms(x);
            if (tailRms > 0.6f * rms && spec.seconds > 0.1f) Warn(what, $"tail still at {tailRms / rms:P0} of average level (chopped?)");
            // And should not be mostly silence either.
            int lastLoud = x.Length - 1;
            while (lastLoud > 0 && MathF.Abs(x[lastLoud]) < 0.02f * peak) lastLoud--;
            if (lastLoud < x.Length * 0.55f) Warn(what, $"only the first {100f * lastLoud / x.Length:F0}% carries signal (trim the design length)");
            Console.WriteLine($"  {id,-14} {spec.seconds,5:F2} s  peak {peak:F2}  rms {rms:F3}  crest {peak / Math.Max(rms, 1e-6f),4:F1}  {sw.Elapsed.TotalMilliseconds,6:F1} ms");
            WriteWav("sfx_" + id, x, sr);
            totalSec += spec.seconds; bytes += x.Length * 4L;
        }
        // Determinism: the same id must render the same samples (clips can be regenerated at any time).
        float[] a = SfxSynth.Render(Sfx.PlaceBuilding), b2 = SfxSynth.Render(Sfx.PlaceBuilding);
        Check(a.SequenceEqual(b2), "sfx determinism", "PlaceBuilding rendered differently twice");
        Console.WriteLine($"  total {totalSec:F1} s, {bytes / 1048576.0:F2} MB as float PCM, rendered in {totalMs:F0} ms");
        return totalMs;
    }

    static double SfxBankParallel()
    {
        var ids = (Sfx[])Enum.GetValues(typeof(Sfx));
        int next = -1;
        var sw = Stopwatch.StartNew();
        var tasks = new System.Threading.Tasks.Task[3];
        for (int t = 0; t < tasks.Length; t++)
            tasks[t] = System.Threading.Tasks.Task.Run(() =>
            {
                while (true)
                {
                    int i = System.Threading.Interlocked.Increment(ref next);
                    if (i >= ids.Length) break;
                    SfxSynth.Render(ids[i]);
                }
            });
        System.Threading.Tasks.Task.WaitAll(tasks);
        return sw.Elapsed.TotalMilliseconds;
    }

    // ------------------------------------------------------------------ ambience

    static void Ambience()
    {
        Console.WriteLine("== ambience loops (22.05 kHz mono) ==");
        const int sr = AmbienceSynth.SampleRate;
        long bytes = 0;
        foreach (AmbienceLayer layer in Enum.GetValues(typeof(AmbienceLayer)))
        {
            var sw = Stopwatch.StartNew();
            float[] x = AmbienceSynth.Render(layer);
            sw.Stop();
            string what = "ambience " + layer;
            Hygiene(x, what, 0.03f, 0.2f);
            Check(x.Length == (int)(AmbienceSynth.Seconds(layer) * sr), what, $"length {x.Length}");
            Seam(x, what);
            bool bed = layer != AmbienceLayer.Birds && layer != AmbienceLayer.Crickets;
            if (bed)
            {
                int w = sr / 5;
                float head = Dsp.Rms(x, 0, w), tail = Dsp.Rms(x, x.Length - w, w);
                float ratio = head / MathF.Max(tail, 1e-6f);
                Check(ratio > 0.4f && ratio < 2.5f, what, $"level jumps across the seam (head/tail RMS {ratio:F2})");
            }
            Console.WriteLine($"  {layer,-9} {AmbienceSynth.Seconds(layer),5:F1} s  peak {Dsp.Peak(x):F2}  rms {Dsp.Rms(x):F3}  {sw.Elapsed.TotalMilliseconds,6:F0} ms");
            WriteWav("amb_" + layer, WithSeamPreview(x, sr, 4f), sr);
            bytes += x.Length * 4L;
        }
        Console.WriteLine($"  total {bytes / 1048576.0:F2} MB as float PCM");
    }

    // ------------------------------------------------------------------ radio

    static void Radio()
    {
        Console.WriteLine("== radio voice (22.05 kHz mono) ==");
        const int sr = RadioVoiceSynth.SampleRate;
        string[] lines =
        {
            "Good morning, Planet Resort!",
            "Has anyone seen the llama? It was last spotted in the sushi bar.",
            "Wow!",
            "A guest has complained that the ocean is too wet. We are looking into it, we promise, and in the meantime please enjoy a complimentary towel from the gift shop on level three of the Crater Lounge!",
            "",
            "...?!",
            "Shuttle 9 now boarding",
        };
        var buf = new float[RadioVoiceSynth.MaxSamples];
        for (int i = 0; i < lines.Length; i++)
        {
            RadioPlan plan = RadioVoiceSynth.Plan(lines[i]);
            int n = RadioVoiceSynth.Render(plan, buf);
            string what = $"radio line {i}";
            Check(plan.seconds <= RadioVoiceSynth.MaxSeconds + 0.2f, what, $"duration {plan.seconds:F2} s over the cap");
            if (lines[i].Any(char.IsLetterOrDigit))
            {
                Check(plan.count > 0 && n > 0, what, "no syllables planned");
                var x = new float[n];
                Array.Copy(buf, x, n);
                Hygiene(x, what, 0.03f, 0.4f);
                Check(MathF.Abs(x[0]) <= 1e-4f && MathF.Abs(x[^1]) <= 1e-4f, what, "edges not silent");
                float rate = plan.count / MathF.Max(0.01f, plan.syl[plan.count - 1].time + plan.syl[plan.count - 1].dur);
                Check(rate <= RadioVoiceSynth.SyllablesPerSecond * 1.25f, what, $"{rate:F1} syllables/s");
                // Intonation: questions must end higher than they started, statements lower.
                char end = lines[i].TrimEnd()[^1];
                float first = plan.syl[0].hz, last = plan.syl[plan.count - 1].hzEnd;
                if (end == '?') Check(last > first, what, "question does not rise");
                if (end == '.') Check(last < first * 1.05f || plan.count < 3, what, "statement does not fall");
                for (int s = 0; s < plan.count; s++)
                    Check(plan.syl[s].hz > 120f && plan.syl[s].hz < 600f, what, $"syllable pitch {plan.syl[s].hz:F0} Hz");
                WriteWav("radio_" + i, x, sr);
                Console.WriteLine($"  line {i}: {plan.count,2} syllables, {plan.seconds:F2} s, peak {Dsp.Peak(x):F2}, rms {Dsp.Rms(x):F3}  \"{(lines[i].Length > 48 ? lines[i].Substring(0, 48) + "..." : lines[i])}\"");
            }
            else
            {
                Check(plan.count == 0 && plan.seconds == 0f, what, "silent text produced speech");
            }
        }
        // Same text, same performance.
        RadioPlan p1 = RadioVoiceSynth.Plan(lines[1]), p2 = RadioVoiceSynth.Plan(lines[1]);
        bool same = p1.count == p2.count;
        for (int s = 0; same && s < p1.count; s++) same = p1.syl[s].hz == p2.syl[s].hz && p1.syl[s].time == p2.syl[s].time;
        Check(same, "radio determinism", "plan differs between calls");
    }

    // ------------------------------------------------------------------ music

    static void Music(List<(string, double, float)> timings)
    {
        Console.WriteLine("== music loops (32 kHz mono, widened to stereo at playback) ==");
        const int sr = MusicSynth.SampleRate;
        for (int t = 0; t < MusicSynth.Tracks.Length; t++)
        {
            TrackDef d = MusicSynth.Tracks[t];
            string what = "music '" + d.name + "'";

            // Composition lint, independent of the audio.
            MusicSynth.Timeline(d, out int[] tl, out Chord[] chords);
            List<MelodyNote> mel = MusicSynth.ComposeMelody(d, tl, chords);
            Check(mel.Count >= d.Bars, what, $"melody too sparse ({mel.Count} notes)");
            int lo = int.MaxValue, hi = int.MinValue, maxLeap = 0, distinct = mel.Select(m => m.midi).Distinct().Count();
            for (int i = 0; i < mel.Count; i++)
            {
                MelodyNote m = mel[i];
                Chord c = chords[tl[m.step]];
                lo = Math.Min(lo, m.midi); hi = Math.Max(hi, m.midi);
                if (i > 0) maxLeap = Math.Max(maxLeap, Math.Abs(m.midi - mel[i - 1].midi));
                Check(m.len >= 1, what, $"note {i} has no length");
                Check(!MusicSynth.IsAvoid(m.midi % 12, c), what, $"note {i} (midi {m.midi}) is an avoid note at step {m.step}");
                if (m.strong) Check(c.Has(m.midi % 12), what, $"strong note {i} (midi {m.midi}) is not a chord tone at step {m.step}");
                for (int s = 1; s < m.len; s++)
                    Check(!MusicSynth.IsAvoid(m.midi % 12, chords[tl[(m.step + s) % d.Steps]]), what, $"note {i} sustains into a clash at step {m.step + s}");
                if (i + 1 < mel.Count) Check(m.step + m.len <= mel[i + 1].step, what, $"note {i} overlaps the next");
            }
            Check(hi - lo <= 19 && hi - lo >= 5, what, $"melody range {lo}..{hi}");
            Check(maxLeap <= 12, what, $"melodic leap of {maxLeap} semitones");
            Check(distinct >= 4, what, $"only {distinct} distinct pitches");
            // Motif repetition: slots that share a motif id over the same chords must be note-for-note identical.
            for (int a = 0; a < d.form.Length; a++)
                for (int b = a + 1; b < d.form.Length; b++)
                {
                    if (d.form[a] != d.form[b]) continue;
                    bool sameChords = true;
                    for (int s = 0; s < 32 && sameChords; s++)
                        sameChords = chords[tl[a * 32 + s]].root == chords[tl[b * 32 + s]].root && chords[tl[a * 32 + s]].tones.SequenceEqual(chords[tl[b * 32 + s]].tones);
                    if (!sameChords) continue;
                    var na = mel.Where(m => m.step / 32 == a).Select(m => (m.step % 32, m.midi)).ToArray();
                    var nb = mel.Where(m => m.step / 32 == b).Select(m => (m.step % 32, m.midi)).ToArray();
                    Check(na.SequenceEqual(nb), what, $"motif in slots {a} and {b} should repeat exactly");
                }

            var sw = Stopwatch.StartNew();
            float[] x = MusicSynth.Render(d);
            sw.Stop();
            timings.Add((d.name, sw.Elapsed.TotalMilliseconds, d.Seconds));
            Hygiene(x, what, 0.09f, 0.2f);
            Check(x.Length == d.LoopSamples, what, "length != LoopSamples");
            bool day = MusicSynth.DayTracks.Contains(t);
            Check(d.Seconds >= (day ? 40f : 36f) && d.Seconds <= 64f, what, $"loop is {d.Seconds:F1} s");
            Seam(x, what);
            float peak = Dsp.Peak(x), rms = Dsp.Rms(x);
            Check(peak / rms >= 3f && peak / rms <= 12f, what, $"crest factor {peak / rms:F1}");
            // No long dropouts and no section wildly louder than another (per-bar RMS).
            int barLen = 16 * d.sp16;
            float barMin = float.MaxValue, barMax = 0f;
            for (int b = 0; b < d.Bars; b++) { float r = Dsp.Rms(x, b * barLen, barLen); barMin = MathF.Min(barMin, r); barMax = MathF.Max(barMax, r); }
            Check(barMin > 0.35f * rms && barMax < 2.2f * rms, what, $"bar RMS range {barMin:F3}..{barMax:F3} vs {rms:F3}");

            // Stem balance (pre-master), relative to the lead.
            float leadRms = Dsp.Rms(MusicSynth.Render(d, MusicStem.Lead));
            var parts = new List<string>();
            foreach (MusicStem stem in new[] { MusicStem.Comp, MusicStem.Bass, MusicStem.Drums, MusicStem.Pad })
            {
                float r = Dsp.Rms(MusicSynth.Render(d, stem));
                float db = 20f * MathF.Log10(MathF.Max(r, 1e-6f) / leadRms);
                parts.Add($"{stem} {db:+0.0;-0.0} dB");
                if (stem != MusicStem.Pad) Check(db > -14f && db < 5f, what, $"{stem} stem is {db:F1} dB relative to the lead");
                else Check(db < 0f, what, $"pad is {db:F1} dB relative to the lead");
            }

            Console.WriteLine($"  {d.name,-26} {d.Bpm,5:F1} bpm  {d.Bars} bars  {d.Seconds:F1} s  peak {peak:F2}  rms {rms:F3}  notes {mel.Count} ({lo}-{hi})  {x.Length * 4 / 1048576.0:F1} MB  {sw.Elapsed.TotalMilliseconds:F0} ms");
            Console.WriteLine($"      stems vs lead: {string.Join(", ", parts)}");

            // Audition file: the runtime widener applied, loop + 8 s of the next pass.
            float[] pre = WithSeamPreview(x, sr, 8f);
            var stereo = new float[pre.Length * 2];
            for (int i = 0; i < pre.Length; i++) stereo[2 * i] = stereo[2 * i + 1] = pre[i] * 0.8f;
            var widener = new StereoWidener(sr);
            widener.ProcessInterleaved(stereo, pre.Length);
            float widePeak = Dsp.Peak(stereo);
            Check(widePeak <= 1f, what, $"widened peak {widePeak:F2} at the 0.8 bus gain");
            double monoErr = 0;
            for (int i = 0; i < pre.Length; i++) monoErr = Math.Max(monoErr, Math.Abs((stereo[2 * i] + stereo[2 * i + 1]) * 0.5 - pre[i] * 0.8));
            Check(monoErr < 1e-5, what, $"widener is not mono compatible (err {monoErr:E1})");
            WriteWav($"music_{t}_{d.name.Replace(' ', '_').Replace("-", "")}", stereo, sr, 2);

            if (d.HasClubStem)
            {
                sw.Restart();
                float[] club = MusicSynth.RenderClub(d);
                sw.Stop();
                string cw = what + " club stem";
                Hygiene(club, cw, 0.08f, 0.2f);
                Seam(club, cw);
                Check(club.Length == d.ClubLoopSamples && d.LoopSamples % club.Length == 0, cw, "club loop does not divide the track loop");
                // Mostly low end, as designed (muffled): energy above 2 kHz must be a small fraction.
                var hp = Biquad.HighPass(2000f, 0.707f, sr);
                double hi2 = 0; for (int i = 0; i < club.Length; i++) { float v = hp.Process(club[i]); hi2 += v * v; }
                float hiRatio = (float)Math.Sqrt(hi2 / club.Length) / Dsp.Rms(club);
                Check(hiRatio < 0.25f, cw, $"not muffled: {hiRatio:P0} of the level is above 2 kHz");
                Console.WriteLine($"      club stem {club.Length / (float)sr:F1} s ({60f * sr / (4f * d.sp16 / 2f):F0} bpm)  peak {Dsp.Peak(club):F2}  rms {Dsp.Rms(club):F3}  hf {hiRatio:P0}  {sw.Elapsed.TotalMilliseconds:F0} ms");
                // Audition: night loop with the club layer at 60 %.
                var mix = new float[x.Length];
                for (int i = 0; i < x.Length; i++) mix[i] = x[i] * 0.7f + club[i % club.Length] * 0.42f;
                Check(Dsp.Peak(mix) <= 1f, cw, "night + club mix clips");
                WriteWav($"music_{t}_with_club", mix, sr);
            }
        }
    }
}
