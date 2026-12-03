using System;
using UnityEngine;

namespace Tunisia.Audio
{
    /// Sounds synthesised at startup, so the game has a soundscape without third-party recordings:
    /// the city's low rumble, rain, a car engine, two-tone horns, a darbouka rhythm for weddings,
    /// a cat, and the phone and wallet cues. Deterministic (seeded) and loop-safe.
    /// Real recordings (CC0 or licensed, logged in the asset licence list) can replace any of these.
    public static class ProceduralAudio
    {
        public const int Rate = 22050;

        // ------------------------------------------------------------------ raw sample generators

        /// Brown-ish noise through a one-pole low-pass: traffic rumble and distant city.
        public static float[] CityBed(float seconds, int seed = 1)
        {
            var rng = new System.Random(seed);
            var s = new float[(int)(seconds * Rate)];
            float brown = 0f, lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                brown = Mathf.Clamp(brown + ((float)rng.NextDouble() * 2f - 1f) * 0.02f, -1f, 1f) * 0.998f;
                lp += (brown - lp) * 0.08f;
                float hum = Mathf.Sin(2f * Mathf.PI * 55f * i / Rate) * 0.04f;   // far engines
                s[i] = lp * 0.9f + hum;
            }
            return Normalise(Loop(s, Rate / 2), 0.5f);
        }

        /// Rain: bright white noise, softened, with random droplet ticks.
        public static float[] Rain(float seconds, int seed = 2)
        {
            var rng = new System.Random(seed);
            var s = new float[(int)(seconds * Rate)];
            float lp = 0f, drop = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp += (n - lp) * 0.45f;
                if (rng.NextDouble() < 0.004) drop = (float)rng.NextDouble() * 0.8f;
                drop *= 0.985f;
                s[i] = lp * 0.5f + n * drop * 0.6f;
            }
            return Normalise(Loop(s, Rate / 3), 0.55f);
        }

        /// One second of a small four-cylinder engine at idle; pitch it up with speed.
        public static float[] Engine(int seed = 3)
        {
            var rng = new System.Random(seed);
            var s = new float[Rate];
            const float f = 42f;   // firing frequency at idle, an exact number of cycles per second
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate;
                float ph = (f * t) % 1f;
                float saw = ph * 2f - 1f;
                float v = saw * 0.5f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * f * 0.5f * t) * 0.25f;
                v += ((float)rng.NextDouble() * 2f - 1f) * 0.08f;
                s[i] = SoftClip(v * 0.9f);
            }
            return Normalise(s, 0.6f);
        }

        /// The two-tone horn of a small car: two detuned square-ish tones.
        public static float[] Horn(float seconds, float f1 = 420f, float f2 = 505f)
        {
            var s = new float[(int)(seconds * Rate)];
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate;
                float v = SoftClip(Mathf.Sin(2f * Mathf.PI * f1 * t) * 3f) * 0.5f + SoftClip(Mathf.Sin(2f * Mathf.PI * f2 * t) * 3f) * 0.5f;
                s[i] = v * Envelope(t, seconds, 0.01f, 0.04f);
            }
            return Normalise(s, 0.7f);
        }

        /// Two short beeps and a long one: the wedding convoy's honk.
        public static float[] HornDouble()
        {
            var a = Horn(0.14f, 440f, 530f);
            var b = Horn(0.6f, 440f, 530f);
            var s = new float[(int)(1.25f * Rate)];
            Mix(s, a, 0); Mix(s, a, (int)(0.22f * Rate)); Mix(s, b, (int)(0.5f * Rate));
            return Normalise(s, 0.7f);
        }

        /// A maqsum rhythm on the darbouka: doum (low) and tek (high) strokes.
        public static float[] Darbouka(float bpm = 112f, int bars = 2, int seed = 4)
        {
            var rng = new System.Random(seed);
            // Eighth notes: D t - t D - t -   (doum, tek, rest...)
            const string pattern = "Dt.tD.t.";
            float eighth = 60f / bpm / 2f;
            int len = (int)(eighth * pattern.Length * bars * Rate);
            var s = new float[len];
            for (int bar = 0; bar < bars; bar++)
                for (int k = 0; k < pattern.Length; k++)
                {
                    if (pattern[k] == '.') continue;
                    int at = (int)(((bar * pattern.Length) + k) * eighth * Rate);
                    Mix(s, pattern[k] == 'D' ? Doum() : Tek(rng), at);
                }
            return Normalise(s, 0.8f);
        }

        static float[] Doum()
        {
            var s = new float[(int)(0.35f * Rate)];
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate;
                float f = Mathf.Lerp(140f, 85f, Mathf.Clamp01(t * 12f));   // pitch drop of a skin drum
                s[i] = Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 9f);
            }
            return s;
        }

        static float[] Tek(System.Random rng)
        {
            var s = new float[(int)(0.08f * Rate)];
            float prev = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate;
                float n = (float)rng.NextDouble() * 2f - 1f;
                float hp = n - prev; prev = n;   // high-passed noise: the rim
                s[i] = (hp * 0.6f + Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.4f) * Mathf.Exp(-t * 60f) * 0.8f;
            }
            return s;
        }

        /// "Mnaw": a rising then falling nasal tone.
        public static float[] Meow()
        {
            float dur = 0.55f;
            var s = new float[(int)(dur * Rate)];
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate, u = t / dur;
                float f = u < 0.35f ? Mathf.Lerp(520f, 820f, u / 0.35f) : Mathf.Lerp(820f, 480f, (u - 0.35f) / 0.65f);
                phase += 2f * Mathf.PI * f / Rate;
                float v = Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.25f + Mathf.Sin(phase * 3f) * 0.15f;
                s[i] = v * Envelope(t, dur, 0.05f, 0.18f);
            }
            return Normalise(s, 0.6f);
        }

        /// Wallet: two bright pings.
        public static float[] Coin()
        {
            var s = new float[(int)(0.45f * Rate)];
            Mix(s, Ping(1318f, 0.2f), 0);
            Mix(s, Ping(1760f, 0.35f), (int)(0.08f * Rate));
            return Normalise(s, 0.5f);
        }

        /// Camera shutter: two short filtered clicks (mirror up, mirror down).
        public static float[] Shutter(int seed = 5)
        {
            var rng = new System.Random(seed);
            var s = new float[(int)(0.18f * Rate)];
            foreach (int at in new[] { 0, (int)(0.07f * Rate) })
            {
                float lp = 0f;
                for (int i = 0; i < (int)(0.04f * Rate) && at + i < s.Length; i++)
                {
                    lp += (((float)rng.NextDouble() * 2f - 1f) - lp) * 0.6f;
                    s[at + i] += lp * Mathf.Exp(-i / (0.006f * Rate));
                }
            }
            return Normalise(s, 0.6f);
        }

        /// Achievement: a rising three-note arpeggio.
        public static float[] Chime()
        {
            var s = new float[(int)(0.9f * Rate)];
            float[] notes = { 784f, 988f, 1175f };
            for (int n = 0; n < 3; n++) Mix(s, Ping(notes[n], 0.5f), (int)(n * 0.12f * Rate));
            return Normalise(s, 0.5f);
        }

        /// Phone: two vibration pulses.
        public static float[] Buzz()
        {
            var s = new float[(int)(0.7f * Rate)];
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate;
                bool on = t < 0.25f || (t > 0.4f && t < 0.65f);
                s[i] = on ? SoftClip(Mathf.Sin(2f * Mathf.PI * 170f * t) * 2f) * 0.6f : 0f;
            }
            return s;
        }

        static float[] Ping(float f, float dur)
        {
            var s = new float[(int)(dur * Rate)];
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate;
                s[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + Mathf.Sin(2f * Mathf.PI * f * 2.01f * t) * 0.2f) * Mathf.Exp(-t * 7f) * Mathf.Clamp01(t * 400f);
            }
            return s;
        }

        // ------------------------------------------------------------------ helpers

        public static AudioClip ToClip(string name, float[] samples, bool loop = false)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static float SoftClip(float x) => (float)Math.Tanh(x);

        static float Envelope(float t, float dur, float attack, float release)
            => Mathf.Clamp01(t / attack) * Mathf.Clamp01((dur - t) / release);

        static void Mix(float[] into, float[] src, int offset)
        {
            for (int i = 0; i < src.Length && offset + i < into.Length; i++) if (offset + i >= 0) into[offset + i] += src[i];
        }

        /// Crossfades the last `fade` samples into the start so the clip loops without a click.
        public static float[] Loop(float[] s, int fade)
        {
            fade = Mathf.Min(fade, s.Length / 2);
            var r = new float[s.Length - fade];
            Array.Copy(s, r, r.Length);
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                r[i] = s[i] * k + s[r.Length + i] * (1f - k);
            }
            return r;
        }

        /// Scales to a peak level (never above 1, so no clipping).
        public static float[] Normalise(float[] s, float peak)
        {
            float max = 1e-6f;
            foreach (var v in s) max = Mathf.Max(max, Mathf.Abs(v));
            float k = Mathf.Min(peak, 1f) / max;
            for (int i = 0; i < s.Length; i++) s[i] *= k;
            return s;
        }
    }
}
