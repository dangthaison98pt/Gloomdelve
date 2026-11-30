using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The music: a small band of soft instruments (plucked strings, an electric piano, warm pads, a breathy flute,
    /// bells, a marimba, a round bass) played from chords - no drums, no wind or drips behind it: only the notes,
    /// with a little room reverb and a soft low-pass over the whole, so nothing is shrill. One tune for each place,
    /// written to its mood. Each loop is played three times and the middle time kept: the echoes of its last bars ring on into its first, and a note struck a hair before the bar
    /// line is whole at both ends, so the loop has no seam.
    /// As with the sounds, a file that is there already is kept (delete it to have it made again from here).
    /// </summary>
    public static partial class AudioGenerator
    {
        // ------------------------------------------------------------------ the score

        /// <summary>One tune being written: its tempo and key, a chord for every bar, and the buffer it plays into.</summary>
        class Score
        {
            public float[] b;
            public float beat, loop, swing;
            public int bars, key;
            public int[] scale;
            public int[][] chord;          // per bar: the chord's notes, semitones from the key
            public int pass;
            public System.Random rng;
            public float Off => pass * loop;
            /// <summary>Seconds of a place in the bar (beats from the start of the tune); offbeat eighths lean late by the swing.</summary>
            public float T(float beats)
            {
                float whole = Mathf.Floor(beats), f = beats - whole;
                if (Mathf.Abs(f - 0.5f) < 0.01f) f += swing * 0.5f;
                return Off + (whole + f) * beat;
            }
            public float Hz(int semi) => NoteHz(key + semi);
            /// <summary>A little life: notes a few milliseconds early or late, a little softer or louder.</summary>
            public float Jitter => (float)(rng.NextDouble() - 0.5) * 0.012f;
            public float Vel => 0.85f + (float)rng.NextDouble() * 0.15f;
            public int[] Chord(int bar) => chord[((bar % chord.Length) + chord.Length) % chord.Length];
        }

        static int[] Ch(int root, params int[] type) { var r = new int[type.Length]; for (int i = 0; i < type.Length; i++) r[i] = root + type[i]; return r; }
        static readonly int[] Maj = { 0, 4, 7 }, Min = { 0, 3, 7 }, Maj7 = { 0, 4, 7, 11 }, Min7 = { 0, 3, 7, 10 }, Dom7 = { 0, 4, 7, 10 }, Sus2 = { 0, 2, 7 }, Sus4 = { 0, 5, 7 }, Add9 = { 0, 4, 7, 14 }, Min9 = { 0, 3, 7, 10, 14 };
        static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 }, Minor = { 0, 2, 3, 5, 7, 8, 10 }, Dorian = { 0, 2, 3, 5, 7, 9, 10 }, Phrygian = { 0, 1, 3, 5, 7, 8, 10 },
            Lydian = { 0, 2, 4, 6, 7, 9, 11 }, Mixolydian = { 0, 2, 4, 5, 7, 9, 10 }, HarmonicMinor = { 0, 2, 3, 5, 7, 8, 11 }, Hijaz = { 0, 1, 4, 5, 7, 8, 10 };

        delegate void Compose(Score s);

        /// <summary>Plays a tune three times into one buffer, rings it through the room and a gentle low-pass, and keeps the middle time round.</summary>
        static void Song(string id, int bpm, int bars, int key, int[] scale, int[][] chords, float swing, float reverb, float room, float cutoff, float gain, int seed, Compose compose)
        {
            float beat = 60f / bpm, loop = bars * 4 * beat;
            int L = Mathf.CeilToInt(loop * SR);
            var s = new Score { beat = beat, loop = loop, bars = bars, key = key, scale = scale, chord = chords, swing = swing, b = new float[L * 3 + SR * 4] };
            for (int pass = 0; pass < 3; pass++)
            {
                s.pass = pass;
                s.rng = new System.Random(seed);
                noiseState = (uint)seed * 2654435761u + 7u;
                compose(s);
            }
            Reverb(s.b, reverb * 0.6f, room * 0.95f);      // (a little room, not a wash: every note stays clear)
            LowPass(s.b, cutoff * 2.2f);         // (only the very top taken off: clear, never fizzy)
            var outBuf = new float[L];
            Array.Copy(s.b, L, outBuf, 0, L);
            // every tune as loud as the others on average (not by its loudest moment), so going from one place to the
            // next never jumps: gain 0.55 is the usual level; the peaks are kept under full scale
            double sum = 0; float peak = 0.0001f;
            foreach (var v in outBuf) { sum += v * v; peak = Mathf.Max(peak, Mathf.Abs(v)); }
            float rms = Mathf.Max(0.00001f, (float)Math.Sqrt(sum / outBuf.Length));
            float k = Mathf.Min(0.12f * (gain / 0.55f) / rms, 0.95f / peak);
            WriteWav("Music/" + id, outBuf, k / Mathf.Min(1f, 0.9f / peak));        // (WriteWav scales the peak to 0.9 first)
        }

        // ------------------------------------------------------------------ the room and the polish

        static void LowPass(float[] b, float hz)
        {
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * hz / SR), y = 0f;
            for (int i = 0; i < b.Length; i++) { y += (b[i] - y) * a; b[i] = y; }
        }

        /// <summary>A small hall (Freeverb, made mono): eight damped echoes of the room, smeared by four all-passes.</summary>
        static void Reverb(float[] b, float mix, float room, float damp = 0.35f)
        {
            if (mix <= 0f) return;
            int[] combs = { 558, 594, 638, 678, 711, 745, 778, 808 };
            int[] alls = { 278, 220, 170, 112 };
            var cb = new float[combs.Length][]; var cs = new float[combs.Length]; var ci = new int[combs.Length];
            for (int k = 0; k < combs.Length; k++) cb[k] = new float[combs[k]];
            var ab = new float[alls.Length][]; var ai = new int[alls.Length];
            for (int k = 0; k < alls.Length; k++) ab[k] = new float[alls[k]];
            for (int i = 0; i < b.Length; i++)
            {
                float input = b[i] * 0.015f, wet = 0f;
                for (int k = 0; k < combs.Length; k++)
                {
                    float o = cb[k][ci[k]];
                    cs[k] = o * (1f - damp) + cs[k] * damp;
                    cb[k][ci[k]] = input + cs[k] * room;
                    if (++ci[k] >= combs[k]) ci[k] = 0;
                    wet += o;
                }
                for (int k = 0; k < alls.Length; k++)
                {
                    float bo = ab[k][ai[k]];
                    float o = -wet + bo;
                    ab[k][ai[k]] = wet + bo * 0.5f;
                    if (++ai[k] >= alls[k]) ai[k] = 0;
                    wet = o;
                }
                b[i] += wet * 3f * mix;
            }
        }

        // ------------------------------------------------------------------ the instruments
        // (each writes one note: start in seconds, length in seconds, pitch in Hz, loudness)

        static float Env(float t, float dur, float attack, float release)
        {
            if (t < attack) return t / attack;
            if (t > dur) return Mathf.Max(0f, 1f - (t - dur) / release);
            return 1f;
        }

        /// <summary>A plucked string (Karplus-Strong): a guitar, a harp, an oud. bright 0..1 is how hard and near the bridge.</summary>
        static void Pluck(float[] b, float t0, float dur, float f, float vol, float bright = 0.5f, float ring = 1.6f)
        {
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            float D = SR / f - 0.5f;
            int n = (int)((dur + 0.25f) * SR), M = Mathf.NextPowerOfTwo((int)D + 4), exc = (int)D + 1;
            var y = new float[M];
            float g = Mathf.Pow(10f, -3f / (ring * f)), e = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float v;
                if (i < exc) { e += (Noise() - e) * (0.15f + 0.8f * bright); v = e; }
                else
                {
                    float rp = i - D; int r0 = Mathf.FloorToInt(rp); float fr = rp - r0;
                    float a0 = y[r0 & (M - 1)] * (1f - fr) + y[(r0 + 1) & (M - 1)] * fr;
                    float a1 = y[(r0 - 1) & (M - 1)] * (1f - fr) + y[r0 & (M - 1)] * fr;
                    v = g * 0.5f * (a0 + a1);
                }
                y[i & (M - 1)] = v;
                float t = i / (float)SR;
                b[s0 + i] += v * vol * Env(t, dur, 0.002f, 0.2f);
            }
        }

        /// <summary>An electric piano (two-operator FM): a soft bell-like strike that settles into a round tone.</summary>
        static void EPiano(float[] b, float t0, float dur, float f, float vol, float decay = 1.2f)
        {
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)((dur + 0.35f) * SR);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                float idx = 1.6f * Mathf.Exp(-t * 4f) + 0.25f;
                float ph = 2f * Mathf.PI * f * t;
                float x = Mathf.Sin(ph + idx * Mathf.Sin(ph)) * 0.8f + Mathf.Sin(ph * 2f) * 0.08f * Mathf.Exp(-t * 6f);
                b[s0 + i] += x * vol * Mathf.Exp(-t / decay) * Env(t, dur, 0.004f, 0.3f);
            }
        }

        /// <summary>A band-limited saw (only the harmonics under maxHz: no fizz, no aliasing).</summary>
        static float SoftSaw(float ph, float f, float maxHz = 3200f)
        {
            int H = Mathf.Clamp((int)(maxHz / f), 1, 10);
            float x = 0f;
            for (int k = 1; k <= H; k++) x += Mathf.Sin(ph * k) / k;
            return x * 0.55f;
        }

        /// <summary>A warm pad: three slightly detuned soft saws, swelling in and out.</summary>
        static void Pad(float[] b, float t0, float dur, float f, float vol, float attack = 0.8f, float release = 1.2f, float maxHz = 2400f)
        {
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)((dur + release) * SR);
            float[] det = { 1f, 1.004f, 0.9965f };
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR, x = 0f;
                for (int v = 0; v < 3; v++) x += SoftSaw(2f * Mathf.PI * f * det[v] * t + v * 1.7f, f, maxHz);
                b[s0 + i] += x * 0.33f * vol * Env(t, dur, Mathf.Min(attack, dur * 0.5f), release);
            }
        }

        /// <summary>A choir-like pad for the vault: voices singing "ah" (harmonics shaped by the vowel's two formants).</summary>
        static void Choir(float[] b, float t0, float dur, float f, float vol)
        {
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)((dur + 1.2f) * SR);
            int H = Mathf.Clamp((int)(3500f / f), 1, 24);
            var w = new float[H + 1];
            for (int k = 1; k <= H; k++) { float fk = f * k; w[k] = Mathf.Exp(-Sq2((fk - 700f) / 180f)) + 0.6f * Mathf.Exp(-Sq2((fk - 1150f) / 220f)) + 0.35f / k; }
            float[] det = { 1f, 1.005f, 0.995f };
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR, x = 0f;
                for (int v = 0; v < 3; v++)
                {
                    float ph = 2f * Mathf.PI * f * det[v] * (t + 0.002f * Mathf.Sin(t * 5f + v));
                    for (int k = 1; k <= H; k++) x += Mathf.Sin(ph * k + v) * w[k];
                }
                b[s0 + i] += x * 0.12f * vol * Env(t, dur, Mathf.Min(0.9f, dur * 0.5f), 1.2f);
            }
        }
        static float Sq2(float x) => x * x;

        /// <summary>A breathy flute: a near-pure tone with a touch of breath at the start and a vibrato that comes in late.</summary>
        static void Flute(float[] b, float t0, float dur, float f, float vol, float breath = 0.06f)
        {
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)((dur + 0.15f) * SR);
            float ph = 0f, y = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                float vib = 1f + 0.004f * Mathf.Sin(t * 2f * Mathf.PI * 5f) * Mathf.Clamp01((t - 0.25f) * 3f);
                ph += 2f * Mathf.PI * f * vib / SR;
                y += (Noise() - y) * 0.3f;
                float x = Mathf.Sin(ph) + 0.12f * Mathf.Sin(ph * 2f) + 0.04f * Mathf.Sin(ph * 3f) + y * breath * (0.4f + Mathf.Exp(-t * 8f));
                b[s0 + i] += x * vol * Env(t, dur, 0.06f, 0.12f);
            }
        }

        /// <summary>A warm horn for slow, low tunes: soft odd-leaning harmonics that open as the note swells.</summary>
        static void Horn(float[] b, float t0, float dur, float f, float vol)
        {
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)((dur + 0.2f) * SR);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR, ph = 2f * Mathf.PI * f * t * (1f + 0.003f * Mathf.Sin(t * 30f));
                float open = Mathf.Clamp01(t / 0.15f);
                float x = Mathf.Sin(ph) + 0.45f * open * Mathf.Sin(ph * 2f) + 0.25f * open * Mathf.Sin(ph * 3f) + 0.1f * open * Mathf.Sin(ph * 4f);
                b[s0 + i] += x * 0.6f * vol * Env(t, dur, 0.08f, 0.18f);
            }
        }

        /// <summary>A bell or a celesta: a pure tone with a couple of bell partials that die away first.</summary>
        static void Bell(float[] b, float t0, float dur, float f, float vol, float ring = 1.4f, bool glass = false)
        {
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)((dur + ring) * SR);
            float r2 = glass ? 2.76f : 4f, r3 = glass ? 5.4f : 2f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR, ph = 2f * Mathf.PI * f * t;
                float x = Mathf.Sin(ph) * Mathf.Exp(-t / ring) + 0.25f * Mathf.Sin(ph * r2) * Mathf.Exp(-t / (ring * 0.25f)) + 0.12f * Mathf.Sin(ph * r3) * Mathf.Exp(-t / (ring * 0.4f));
                b[s0 + i] += x * vol * Mathf.Min(1f, t / 0.003f);
            }
        }

        /// <summary>A marimba or kalimba: a wooden knock, quick to fade.</summary>
        static void Marimba(float[] b, float t0, float f, float vol, float decay = 0.35f)
        {
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)(decay * 4f * SR);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR, ph = 2f * Mathf.PI * f * t;
                float x = Mathf.Sin(ph) * Mathf.Exp(-t / decay) + 0.3f * Mathf.Sin(ph * 4f) * Mathf.Exp(-t / (decay * 0.15f));
                b[s0 + i] += x * vol * Mathf.Min(1f, t / 0.002f);
            }
        }

        /// <summary>A round bass: a sine with a little of its octave, a soft start.</summary>
        static void Bass(float[] b, float t0, float dur, float f, float vol)
        {
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)((dur + 0.08f) * SR);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR, ph = 2f * Mathf.PI * f * t;
                float x = Mathf.Sin(ph) + 0.28f * Mathf.Sin(ph * 2f) * Mathf.Exp(-t * 3f) + 0.08f * Mathf.Sin(ph * 3f) * Mathf.Exp(-t * 6f);
                b[s0 + i] += x * vol * Mathf.Exp(-t * 0.6f) * Env(t, dur, 0.008f, 0.07f);
            }
        }

        // ------------------------------------------------------------------ the parts

        /// <summary>The chord's notes placed round a pitch (semitones from the key), lowest first.</summary>
        static List<int> Voice(int[] chord, int center)
        {
            var r = new List<int>();
            foreach (int c in chord)
            {
                int n = c;
                while (n < center - 6) n += 12;
                while (n >= center + 6) n -= 12;
                r.Add(n);
            }
            r.Sort();
            return r;
        }

        static int ChordRoot(Score s, int bar) => s.Chord(bar)[0];

        delegate void Inst(float[] b, float t0, float dur, float f, float vol);

        /// <summary>The chord struck at the given beats of every bar (beat, length).</summary>
        static void Comp(Score s, Inst inst, float[] hits, int center, float vol, int fromBar = 0, int toBar = int.MaxValue)
        {
            for (int bar = fromBar; bar < Mathf.Min(s.bars, toBar); bar++)
            {
                var v = Voice(s.Chord(bar), center);
                for (int h = 0; h + 1 < hits.Length; h += 2)
                {
                    float vel = s.Vel;
                    for (int i = 0; i < v.Count; i++) inst(s.b, s.T(bar * 4 + hits[h]) + i * 0.012f + s.Jitter, hits[h + 1] * s.beat, s.Hz(v[i]), vol * vel);
                }
            }
        }

        /// <summary>The chord held for the whole bar (a pad).</summary>
        static void Hold(Score s, Inst inst, int center, float vol, int fromBar = 0, int toBar = int.MaxValue)
        {
            for (int bar = fromBar; bar < Mathf.Min(s.bars, toBar); bar++)
                foreach (int n in Voice(s.Chord(bar), center)) inst(s.b, s.T(bar * 4), 4f * s.beat, s.Hz(n), vol);
        }

        /// <summary>The chord broken into notes, one every step (beats), going through the pattern of chord tones
        /// (index into the voiced chord; 10+ = an octave up).</summary>
        static void Arp(Score s, Inst inst, float step, int[] pattern, int center, float vol, float len = 1f, int fromBar = 0, int toBar = int.MaxValue)
        {
            for (int bar = fromBar; bar < Mathf.Min(s.bars, toBar); bar++)
            {
                var v = Voice(s.Chord(bar), center);
                int k = 0;
                for (float at = 0f; at < 3.999f; at += step, k++)
                {
                    int p = pattern[k % pattern.Length];
                    if (p < 0) continue;
                    int n = v[(p % 10) % v.Count] + 12 * (p / 10);
                    inst(s.b, s.T(bar * 4 + at) + s.Jitter, step * len * s.beat, s.Hz(n), vol * s.Vel);
                }
            }
        }

        /// <summary>A bass line. style 0: root on one, fifth on three; 1: driving eighths with octave leaps; 2: the root
        /// held all bar; 3: walking quarters (root, chord tones, a step into the next bar's root).</summary>
        static void BassLine(Score s, int style, int octave, float vol, int fromBar = 0, int toBar = int.MaxValue)
        {
            for (int bar = fromBar; bar < Mathf.Min(s.bars, toBar); bar++)
            {
                int r = ChordRoot(s, bar) % 12; if (r > 6) r -= 12;
                int lo = r + octave;
                var c = s.Chord(bar);
                vol *= BassLevel;
                switch (style)
                {
                    case 0:
                        Bass(s.b, s.T(bar * 4) + s.Jitter, 1.8f * s.beat, s.Hz(lo), vol);
                        Bass(s.b, s.T(bar * 4 + 2) + s.Jitter, 1.4f * s.beat, s.Hz(lo + 7), vol * 0.8f);
                        if (bar % 2 == 1) Bass(s.b, s.T(bar * 4 + 3.5f), 0.45f * s.beat, s.Hz(lo + 12), vol * 0.6f);
                        break;
                    case 1:
                        for (int e = 0; e < 8; e++) Bass(s.b, s.T(bar * 4 + e * 0.5f) + s.Jitter, 0.42f * s.beat, s.Hz(lo + (e % 4 == 3 ? 12 : 0) + (e == 6 && bar % 2 == 1 ? 7 : 0)), vol * (e % 2 == 0 ? 1f : 0.7f));
                        break;
                    case 2:
                        Bass(s.b, s.T(bar * 4), 3.9f * s.beat, s.Hz(lo), vol);
                        break;
                    default:
                        int next = ChordRoot(s, bar + 1) % 12; if (next > 6) next -= 12; next += octave;
                        int third = c.Length > 1 ? (c[1] - c[0]) : 4, fifth = c.Length > 2 ? (c[2] - c[0]) : 7;
                        int[] walk = { lo, lo + third, lo + fifth, next + (next > lo + fifth ? -1 : 1) };
                        for (int q = 0; q < 4; q++) Bass(s.b, s.T(bar * 4 + q) + s.Jitter, 0.9f * s.beat, s.Hz(walk[q]), vol * (q == 0 ? 1f : 0.8f));
                        break;
                }
            }
        }

        /// <summary>
        /// A tune over the chords: a short rhythmic idea for two bars, stated, answered, contrasted and stated again
        /// (A A' B A'), moving by steps of the scale; the notes on the strong beats and the long ones always belong to
        /// the bar's chord, and each four-bar phrase comes to rest on a chord tone. density 0..1: how busy it is.
        /// </summary>
        static List<Vector3> Melody(Score s, int center, float density, int fromBar = 0, int toBar = int.MaxValue, int seed = 1)
        {
            var r = new System.Random(seed * 7919 + s.key);
            List<Vector2> Rhythm()
            {
                var cells = new List<Vector2>();
                float at = 0f;
                while (at < 7.99f)
                {
                    double p = r.NextDouble();
                    if (p > density * 0.95f + 0.05f) { at += at % 1f > 0.01f ? 0.5f : 1f; continue; }       // a rest
                    double q = r.NextDouble();
                    float len = at % 1f > 0.01f ? 0.5f : q < 0.35 ? 1f : q < 0.6 ? 0.5f : q < 0.8 ? 1.5f : 2f;
                    if (at + len > 8f) len = 8f - at;
                    cells.Add(new Vector2(at, len));
                    at += len;
                }
                if (cells.Count == 0) cells.Add(new Vector2(0f, 2f));
                return cells;
            }
            int[] Steps(int count) { var st = new int[count]; for (int i = 0; i < count; i++) { double p = r.NextDouble(); st[i] = p < 0.3 ? 1 : p < 0.6 ? -1 : p < 0.72 ? 2 : p < 0.84 ? -2 : p < 0.92 ? 0 : (r.Next(2) == 0 ? 3 : -3); } return st; }
            var rhA = Rhythm(); var rhB = Rhythm(); var stA = Steps(rhA.Count); var stB = Steps(rhB.Count);

            bool InScale(int n) => Array.IndexOf(s.scale, ((n % 12) + 12) % 12) >= 0;
            int StepScale(int n, int steps)
            {
                int dir = Math.Sign(steps);
                for (int k = 0; k < Math.Abs(steps); k++) { n += dir; while (!InScale(n)) n += dir; }
                return n;
            }
            int NearestChordTone(int n, int[] chord)
            {
                int best = n, bd = 99;
                foreach (int c in chord) for (int o = -3; o <= 3; o++) { int m = c + 12 * o; int d = Math.Abs(m - n); if (d < bd) { bd = d; best = m; } }
                return best;
            }

            var notes = new List<Vector3>();
            int last = NearestChordTone(center, s.Chord(fromBar));
            int endBar = Mathf.Min(s.bars, toBar);
            for (int bar = fromBar; bar < endBar; bar += 2)
            {
                int phraseBar = (bar - fromBar) % 8;               // A (0-1), A' (2-3), B (4-5), A' (6-7) of each eight
                bool b = phraseBar == 4;
                var rh = b ? rhB : rhA; var st = b ? stB : stA;
                bool answer = phraseBar == 2 || phraseBar == 6;
                for (int i = 0; i < rh.Count; i++)
                {
                    float at = rh[i].x, len = rh[i].y;
                    int barHere = bar + (int)(at / 4f);
                    if (barHere >= endBar) break;
                    bool lastOfPhrase = answer && i == rh.Count - 1;
                    int step = st[i] * (answer && i >= rh.Count / 2 ? -1 : 1);     // the answer turns back down
                    int n = StepScale(last, step);
                    if (n > center + 9) n = StepScale(last, -Math.Abs(step) - 1);
                    if (n < center - 5) n = StepScale(last, Math.Abs(step) + 1);
                    float inBar = at % 4f;
                    var chord = s.Chord(barHere);
                    if (inBar < 0.01f || Mathf.Abs(inBar - 2f) < 0.01f || len >= 1.5f || lastOfPhrase) n = NearestChordTone(n, chord);
                    if (lastOfPhrase) { len = Mathf.Max(len, 8f - at - 0.5f); n = NearestChordTone(n, new[] { chord[0], chord[1] }); }
                    notes.Add(new Vector3(bar * 4 + at, len, n));
                    last = n;
                }
            }
            return notes;
        }

        /// <summary>How loud the bass and the kick are against what is written for them, and the tune against its own:
        /// the low end under the tune, never over it.</summary>
        const float BassLevel = 0.65f, KickLevel = 0.65f, TuneLevel = 1.4f;

        static void Play(Score s, Inst inst, List<Vector3> notes, float vol)
        {
            vol *= TuneLevel;
            foreach (var n in notes) inst(s.b, s.T(n.x) + s.Jitter, n.y * s.beat * 0.95f, s.Hz((int)n.z), vol * s.Vel);
        }

        static Inst PluckI(float bright, float ring = 1.6f) => (b, t, d, f, v) => Pluck(b, t, d, f, v, bright, ring);
        static Inst EPianoI(float decay = 1.2f) => (b, t, d, f, v) => EPiano(b, t, d, f, v, decay);
        static Inst PadI(float attack = 0.8f, float release = 1.2f, float maxHz = 2400f) => (b, t, d, f, v) => Pad(b, t, d, f, v, attack, release, maxHz);
        static Inst BellI(float ring = 1.4f, bool glass = false) => (b, t, d, f, v) => Bell(b, t, d, f, v, ring, glass);
        static Inst MarimbaI(float decay = 0.35f) => (b, t, d, f, v) => Marimba(b, t, f, v, decay);
        static readonly Inst FluteI = (b, t, d, f, v) => Flute(b, t, d, f, v);
        static readonly Inst HornI = Horn;
        static readonly Inst ChoirI = Choir;

        // ------------------------------------------------------------------ the tunes

        static void Songs()
        {
            // Brindlemoor: a warm room by the fire. Jazzy seventh chords on an electric piano, a soft guitar picking,
            // a walking bass and a lazy swing; a breathy flute wanders in after the first eight bars.
            Song("village", 76, 16, -9, Major,
                new[] { Ch(5, Maj7), Ch(4, Min7), Ch(2, Min7), Ch(0, Maj7), Ch(5, Maj7), Ch(4, Min7), Ch(2, Min7), Ch(7, Dom7),
                        Ch(9, Min7), Ch(4, Min7), Ch(5, Maj7), Ch(0, Maj7), Ch(2, Min7), Ch(4, Min7), Ch(5, Maj7), Ch(7, Sus4) },
                0.33f, 0.22f, 0.8f, 3400f, 0.55f, 11, s =>
                {
                    Comp(s, EPianoI(1.6f), new[] { 0f, 1.5f, 1.5f, 2f }, 2, 0.13f);
                    Arp(s, PluckI(0.35f, 1.2f), 0.5f, new[] { 0, 2, 1, 2, 10, 2, 1, -1 }, 14, 0.13f, 1.6f, 2);
                    BassLine(s, 3, -24, 0.42f);
                    Play(s, FluteI, Melody(s, 16, 0.45f, 8, 16, 3), 0.17f);
                });

            // the title: dawn over the mountain, still and wide. Pads, a slow harp, a few bell notes.
            Song("title", 68, 16, -7, Major,
                new[] { Ch(0, Maj7), Ch(-3, Min7), Ch(-5, Maj7), Ch(-3, Sus4), Ch(0, Maj7), Ch(4, Min7), Ch(-5, Maj7), Ch(-3, Maj) },
                0f, 0.32f, 0.84f, 3000f, 0.55f, 21, s =>
                {
                    Hold(s, PadI(1.5f, 2f, 1800f), 2, 0.07f);
                    Arp(s, PluckI(0.25f, 2f), 0.5f, new[] { 0, 1, 2, 10, 2, 1, 0, -1 }, 7, 0.12f, 2f);
                    BassLine(s, 2, -24, 0.3f);
                    Play(s, BellI(1.8f), Melody(s, 19, 0.3f, 4, 16, 5), 0.13f);
                });

            // Mossroot Caverns: a green, dripping wood under the stone. D dorian, a kalimba picking out the chords,
            // a soft pad, a wooden flute.
            Song("mossroot", 100, 16, -7, Dorian,
                new[] { Ch(0, Min7), Ch(5, Maj), Ch(0, Min7), Ch(-2, Maj), Ch(0, Min7), Ch(5, Maj), Ch(3, Maj7), Ch(-2, Maj) },
                0.1f, 0.2f, 0.78f, 3800f, 0.55f, 31, s =>
                {
                    Arp(s, MarimbaI(0.4f), 0.5f, new[] { 0, 2, 1, 2, 0, 2, 10, 2 }, 9, 0.16f);
                    Hold(s, PadI(1f, 1.2f, 1500f), 0, 0.045f);
                    BassLine(s, 0, -24, 0.4f);
                    Play(s, FluteI, Melody(s, 14, 0.55f, 4, 16, 7), 0.16f);
                });

            // Emberdeep Mines: heat and hammers. E phrygian, a driving low bass, toms like picks in the rock, an anvil,
            // a dark warm horn.
            Song("emberdeep", 108, 16, -5, Phrygian,
                new[] { Ch(0, Min), Ch(1, Maj), Ch(0, Min), Ch(-2, Min), Ch(0, Min), Ch(1, Maj), Ch(3, Maj), Ch(1, Maj) },
                0f, 0.16f, 0.75f, 3000f, 0.6f, 41, s =>
                {
                    BassLine(s, 0, -24, 0.4f);
                    Hold(s, PadI(0.4f, 0.8f, 1400f), -2, 0.06f);
                    Play(s, HornI, Melody(s, 4, 0.4f, 4, 16, 9), 0.2f);
                });

            // Sunfall Cliffs: the heights and a wide sky. A mixolydian, a bright harp, open pads,
            // a high flute.
            Song("sunfall", 94, 16, -12, Mixolydian,
                new[] { Ch(0, Maj), Ch(-2, Maj), Ch(5, Maj), Ch(0, Sus2), Ch(-3, Min7), Ch(5, Maj), Ch(7, Sus4), Ch(-2, Maj) },
                0f, 0.3f, 0.82f, 4200f, 0.55f, 51, s =>
                {
                    Arp(s, PluckI(0.55f, 1.8f), 0.5f, new[] { 0, 1, 2, 10, 11, 10, 2, 1 }, 12, 0.13f, 1.4f);
                    Hold(s, PadI(1.2f, 1.5f, 2200f), 7, 0.06f);
                    BassLine(s, 0, -12, 0.36f);
                    Play(s, FluteI, Melody(s, 24, 0.5f, 4, 16, 11), 0.15f);
                });

            // Frostdeep Hollows: still, cold, glittering. B minor, a celesta, a glassy pad, slow bells.
            Song("frostdeep", 66, 16, -10, Minor,
                new[] { Ch(0, Min9), Ch(-4, Maj7), Ch(5, Min7), Ch(7, Sus4), Ch(0, Min9), Ch(-4, Maj7), Ch(-2, Maj), Ch(7, Min7) },
                0f, 0.42f, 0.86f, 3600f, 0.55f, 61, s =>
                {
                    Hold(s, PadI(1.8f, 2.2f, 1600f), 7, 0.06f);
                    Arp(s, BellI(1.2f), 1f, new[] { 10, 2, 1, 11 }, 19, 0.09f);
                    BassLine(s, 2, -12, 0.26f);
                    Play(s, BellI(2.2f, true), Melody(s, 24, 0.28f, 4, 16, 13), 0.14f);
                });

            // Sporegloom: a dim, breathing fungus dark. C# minor with the flat second, a wavering pad, a low drone,
            // soft marimba notes.
            Song("sporegloom", 80, 16, -20, Phrygian,
                new[] { Ch(0, Min), Ch(1, Maj7), Ch(0, Min), Ch(-2, Maj), Ch(0, Min), Ch(-4, Maj7), Ch(1, Maj), Ch(-1, Dom7) },
                0f, 0.36f, 0.85f, 2600f, 0.6f, 71, s =>
                {
                    Hold(s, (b, t, d, f, v) => Pad(b, t, d, f * (1f + 0.003f), v, 1.4f, 1.6f, 1200f), 12, 0.07f);
                    BassLine(s, 2, 0, 0.32f);
                    Arp(s, MarimbaI(0.5f), 1.5f, new[] { 10, 2, 1 }, 14, 0.1f);
                    Play(s, FluteI, Melody(s, 12, 0.35f, 4, 16, 15), 0.15f);
                });

            // Gearworks: wheels, springs and steam. G minor, a steady bass, the
            // electric piano chopping the chords.
            Song("gearworks", 118, 16, -14, Minor,
                new[] { Ch(0, Min), Ch(-4, Maj), Ch(5, Min), Ch(7, Dom7), Ch(0, Min), Ch(3, Maj), Ch(-2, Maj), Ch(7, Dom7) },
                0f, 0.14f, 0.72f, 3600f, 0.6f, 81, s =>
                {
                    BassLine(s, 0, -12, 0.36f);
                    Comp(s, EPianoI(0.4f), new[] { 0.5f, 0.3f, 1.5f, 0.3f, 2.5f, 0.3f, 3.5f, 0.3f }, 12, 0.1f);
                    Play(s, HornI, Melody(s, 12, 0.55f, 4, 16, 17), 0.17f);
                });

            // Sandsunk Tombs: a desert and its old dead. D hijaz, an oud plucked over a held drone, a reedy flute.
            Song("sandsunk", 92, 16, -7, Hijaz,
                new[] { Ch(0, Maj), Ch(1, Maj), Ch(0, Maj), Ch(-2, Min), Ch(0, Maj), Ch(1, Maj), Ch(5, Min), Ch(0, Maj) },
                0f, 0.24f, 0.8f, 3600f, 0.55f, 91, s =>
                {
                    BassLine(s, 2, -24, 0.3f);
                    for (int bar = 0; bar < s.bars; bar++) Bass(s.b, s.T(bar * 4), 3.9f * s.beat, s.Hz(-17), 0.12f);    // the drone's fifth
                    Arp(s, PluckI(0.6f, 1.2f), 1f, new[] { 0, -1, 2, 1 }, 7, 0.1f, 1.2f);
                    Play(s, PluckI(0.65f, 1.4f), Melody(s, 12, 0.7f, 2, 16, 19), 0.22f);
                    Play(s, FluteI, Melody(s, 19, 0.35f, 8, 16, 23), 0.1f);
                });

            // Shardlight Geode: wonder among the crystals. E lydian, glass bells sparkling, a shimmering pad, a soft pulse.
            Song("geode", 86, 16, -5, Lydian,
                new[] { Ch(0, Maj7), Ch(2, Maj), Ch(0, Maj7), Ch(-3, Min7), Ch(-7, Maj7), Ch(-5, Maj), Ch(0, Maj7), Ch(2, Add9) },
                0f, 0.36f, 0.84f, 4400f, 0.55f, 101, s =>
                {
                    Arp(s, BellI(0.9f, true), 0.5f, new[] { 0, 2, 1, 10, 2, 11, 1, 2 }, 19, 0.08f);
                    Hold(s, PadI(1.4f, 1.8f, 2600f), 7, 0.055f);
                    BassLine(s, 0, -12, 0.32f);
                    Play(s, BellI(1.6f), Melody(s, 24, 0.45f, 4, 16, 25), 0.12f);
                });

            // Drowned Grotto: under the water, slow and swaying. F minor, a watery electric piano, bubbles, a deep bass,
            // everything a little dulled by the water.
            Song("grotto", 70, 16, -16, Minor,
                new[] { Ch(0, Min9), Ch(-4, Maj7), Ch(5, Min9), Ch(7, Sus4), Ch(0, Min9), Ch(-4, Maj7), Ch(3, Maj7), Ch(7, Dom7) },
                0.2f, 0.34f, 0.85f, 2200f, 0.6f, 111, s =>
                {
                    Comp(s, (b, t, d, f, v) => { EPiano(b, t, d, f, v, 2f); EPiano(b, t + 0.011f, d, f * 1.006f, v * 0.6f, 2f); }, new[] { 0f, 2.5f, 2.5f, 1.5f }, 12, 0.11f);
                    BassLine(s, 0, -12, 0.42f);
                    Play(s, FluteI, Melody(s, 15, 0.35f, 4, 16, 27), 0.15f);
                });

            // The Sunken Vault: an old, solemn place of stone. C minor, a choir, low bells on the bars, a slow horn.
            Song("vault", 76, 16, -9, HarmonicMinor,
                new[] { Ch(0, Min), Ch(-4, Maj), Ch(-7, Min), Ch(-5, Maj), Ch(0, Min), Ch(-4, Maj), Ch(-2, Maj), Ch(-5, Dom7) },
                0f, 0.4f, 0.86f, 3000f, 0.6f, 121, s =>
                {
                    Hold(s, ChoirI, 0, 0.5f);
                    for (int bar = 0; bar < s.bars; bar += 2) Bell(s.b, s.T(bar * 4), 2f, s.Hz(ChordRoot(s, bar) - 12), 0.14f, 2.5f);
                    BassLine(s, 2, -24, 0.32f);
                    Play(s, HornI, Melody(s, 0, 0.3f, 4, 16, 29), 0.2f);
                });

            // a boss: the fight. A harmonic minor, a pushing bass, horn stabs on the off-beats, a horn tune;
            // fast and hard, but nothing that hurts the ear.
            Song("boss", 140, 32, -12, HarmonicMinor,
                new[] { Ch(0, Min), Ch(-4, Maj), Ch(-7, Min), Ch(-5, Maj), Ch(0, Min), Ch(-4, Maj), Ch(5, Min), Ch(7, Dom7) },
                0f, 0.12f, 0.7f, 3800f, 0.65f, 131, s =>
                {
                    BassLine(s, 0, -12, 0.42f);
                    Hold(s, PadI(0.3f, 0.6f, 1600f), 0, 0.06f);
                    Comp(s, (b, t, d, f, v) => Horn(b, t, d, f, v), new[] { 0.5f, 0.3f, 1.5f, 0.3f, 3f, 0.6f }, 12, 0.08f, 8);
                    Play(s, HornI, Melody(s, 12, 0.6f, 8, 32, 31), 0.2f);
                });
        }
    }
}
