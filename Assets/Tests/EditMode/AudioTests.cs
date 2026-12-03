using NUnit.Framework;
using Tunisia.Audio;
using UnityEngine;

namespace Tunisia.Tests.EditMode
{
    public class AudioTests
    {
        const int Rate = 22050;

        static float Peak(float[] s) { float p = 0f; foreach (var v in s) p = Mathf.Max(p, Mathf.Abs(v)); return p; }

        static void AssertClean(string name, float[] s, float minSeconds, float maxSeconds)
        {
            Assert.That(s.Length, Is.InRange((int)(minSeconds * Rate), (int)(maxSeconds * Rate)), name + " length");
            foreach (var v in s) Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), name + " has NaN");
            float peak = Peak(s);
            Assert.LessOrEqual(peak, 1f, name + " clips");
            Assert.Greater(peak, 0.05f, name + " is silent");
        }

        [Test]
        public void EveryGeneratedSoundIsAudibleAndNeverClips()
        {
            AssertClean("bed", ProceduralAudio.CityBed(8f), 7.4f, 7.6f);   // the loop crossfade eats half a second
            AssertClean("rain", ProceduralAudio.Rain(6f), 5.6f, 5.7f);
            AssertClean("engine", ProceduralAudio.Engine(), 0.2f, 4f);
            AssertClean("horn", ProceduralAudio.Horn(0.45f), 0.4f, 0.6f);
            AssertClean("horn_double", ProceduralAudio.HornDouble(), 0.3f, 1.5f);
            AssertClean("darbouka", ProceduralAudio.Darbouka(), 3f, 5f);
            AssertClean("meow", ProceduralAudio.Meow(), 0.2f, 1.5f);
            AssertClean("coin", ProceduralAudio.Coin(), 0.05f, 1f);
            AssertClean("chime", ProceduralAudio.Chime(), 0.2f, 2f);
            AssertClean("buzz", ProceduralAudio.Buzz(), 0.1f, 2f);
        }

        [Test]
        public void LoopsHaveNoClickAtTheSeam()
        {
            foreach (var s in new[] { ProceduralAudio.CityBed(8f), ProceduralAudio.Rain(6f), ProceduralAudio.Engine() })
            {
                float jump = Mathf.Abs(s[s.Length - 1] - s[0]);
                // The wrap may be no bigger a step than the sound already takes inside itself
                // (the engine's sawtooth drops every cycle; noise beds barely move).
                float largest = 0f;
                for (int i = 1; i < s.Length; i++) largest = Mathf.Max(largest, Mathf.Abs(s[i] - s[i - 1]));
                Assert.LessOrEqual(jump, largest * 1.01f + 1e-4f, "seam jump");
            }
        }

        [Test]
        public void SoundsAreDeterministic()
        {
            Assert.AreEqual(ProceduralAudio.Rain(1f), ProceduralAudio.Rain(1f));
            Assert.AreEqual(ProceduralAudio.Darbouka(), ProceduralAudio.Darbouka());
        }

        [Test]
        public void CityIsQuietBeforeDawnAndBusyAtRushHour()
        {
            Assert.Less(AudioDirector.BedLevel(3f), 0.3f);
            Assert.AreEqual(1f, AudioDirector.BedLevel(8f));
            Assert.AreEqual(1f, AudioDirector.BedLevel(18f));
            Assert.Less(AudioDirector.BedLevel(14f), AudioDirector.BedLevel(8f));
            Assert.AreEqual(AudioDirector.BedLevel(0f), AudioDirector.BedLevel(24f), 1e-4f);
            for (float h = 0f; h < 24f; h += 0.25f)
                Assert.Less(Mathf.Abs(AudioDirector.BedLevel(h + 0.25f) - AudioDirector.BedLevel(h)), 0.3f, "jump at " + h);
        }

        [Test]
        public void ClipsCarryTheSamples()
        {
            var clip = ProceduralAudio.ToClip("t", ProceduralAudio.Coin());
            Assert.AreEqual(Rate, clip.frequency);
            Assert.AreEqual(1, clip.channels);
            Assert.AreEqual(ProceduralAudio.Coin().Length, clip.samples);
            Object.DestroyImmediate(clip);
        }
    }
}
