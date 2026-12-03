using NUnit.Framework;
using Tunisia.Audio;
using Tunisia.Core;
using Tunisia.Game.Photo;
using Tunisia.Game.Story;
using UnityEngine;

namespace Tunisia.Tests.EditMode
{
    public class SliceTests
    {
        const float Rise = 7.2f, Set = 17.2f;   // a December day in Tunis

        [Test]
        public void LightFollowsTheSun()
        {
            Assert.AreEqual(PhotoLight.Night, Postcards.LightAt(3f, Rise, Set));
            Assert.AreEqual(PhotoLight.Golden, Postcards.LightAt(7f, Rise, Set));    // sunrise glow
            Assert.AreEqual(PhotoLight.Morning, Postcards.LightAt(9f, Rise, Set));
            Assert.AreEqual(PhotoLight.Day, Postcards.LightAt(13f, Rise, Set));
            Assert.AreEqual(PhotoLight.Golden, Postcards.LightAt(16.2f, Rise, Set));
            Assert.AreEqual(PhotoLight.Golden, Postcards.LightAt(17.8f, Rise, Set)); // afterglow
            Assert.AreEqual(PhotoLight.Night, Postcards.LightAt(18.5f, Rise, Set));
        }

        [Test]
        public void APostcardNeedsTheLandmarkInFrameNearEnoughAndInItsLight()
        {
            var targets = new Vector3?[Postcards.All.Length];
            targets[0] = Vector3.zero;   // clocktower_golden, aim 10 m up
            var cam = new Vector3(0f, 2f, -40f);
            var at = (new Vector3(0f, 10f, 0f) - cam).normalized;
            Assert.AreEqual(0, Postcards.Match(targets, cam, at, 60f, PhotoLight.Golden));
            Assert.AreEqual(-1, Postcards.Match(targets, cam, at, 60f, PhotoLight.Day), "wrong light");
            Assert.AreEqual(-1, Postcards.Match(targets, cam, -at, 60f, PhotoLight.Golden), "facing away");
            Assert.AreEqual(-1, Postcards.Match(targets, new Vector3(0f, 2f, -400f), Vector3.forward, 60f, PhotoLight.Golden), "too far");
            Assert.AreEqual(-1, Postcards.Match(targets, new Vector3(0f, 9f, -1f), Vector3.forward, 60f, PhotoLight.Golden), "too close");
            var aside = Quaternion.Euler(0f, 30f, 0f) * at;
            Assert.AreEqual(-1, Postcards.Match(targets, cam, aside, 60f, PhotoLight.Golden), "off centre");
            Assert.AreEqual(0, Postcards.Match(targets, cam, aside, 60f * 2f, PhotoLight.Golden), "a wide lens catches it");
        }

        [Test]
        public void PostcardIdsAreUniqueAndNamed()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var p in Postcards.All)
            {
                Assert.IsTrue(seen.Add(p.id), p.id);
                Assert.IsTrue(Loc.Has(p.NameKey), p.NameKey);
            }
        }

        [Test]
        public void OneDayInTunisRunsInOrder()
        {
            var s = new DayStoryLogic();
            Assert.IsFalse(s.OnFares(5), "fares before the call don't count");
            Assert.IsTrue(s.Answer(3));
            Assert.AreEqual(DayStoryLogic.Step.Fares, s.Current);
            Assert.IsFalse(s.OnFares(4));
            Assert.AreEqual(1, s.FaresDone(4));
            Assert.IsFalse(s.OnPostcard(true), "no skipping ahead");
            Assert.IsTrue(s.OnFares(5));
            Assert.IsFalse(s.OnPostcard(false), "needs golden light");
            Assert.IsTrue(s.OnPostcard(true));
            Assert.IsFalse(s.OnKharja(false, true, 10f), "not kharja time");
            Assert.IsFalse(s.OnKharja(true, false, 10f), "driving");
            Assert.IsFalse(s.OnKharja(true, true, 500f), "too far from Bourguiba");
            Assert.IsTrue(s.OnKharja(true, true, 60f));
            Assert.AreEqual(DayStoryLogic.Step.Done, s.Current);
            Assert.IsNull(s.ObjectiveKey);
        }

        [Test]
        public void ASavedStoryResumes()
        {
            var s = new DayStoryLogic(DayStoryLogic.Step.Fares, 7);
            Assert.IsFalse(s.OnFares(8));
            Assert.IsTrue(s.OnFares(9));
        }

        [Test]
        public void EveryStoryAndAchievementTextExists()
        {
            foreach (DayStoryLogic.Step step in System.Enum.GetValues(typeof(DayStoryLogic.Step)))
            {
                var key = new DayStoryLogic(step).ObjectiveKey;
                if (key != null) Assert.IsTrue(Loc.Has(key), key);
            }
            foreach (var id in AchievementDefs.All)
            {
                Assert.IsTrue(Loc.Has(AchievementDefs.NameKey(id)), id);
                Assert.IsTrue(Loc.Has(AchievementDefs.DescKey(id)), id);
            }
            foreach (var k in new[] { "msg.khalti.story", "msg.khalti.done", "photo.controls", "phone.photo", "story.stepdone" })
                Assert.IsTrue(Loc.Has(k), k);
        }

        [Test]
        public void ShutterIsShortAndClean()
        {
            var s = ProceduralAudio.Shutter();
            float peak = 0f; foreach (var v in s) peak = Mathf.Max(peak, Mathf.Abs(v));
            Assert.LessOrEqual(peak, 1f);
            Assert.Greater(peak, 0.1f);
            Assert.Less(s.Length, ProceduralAudio.Rate / 2);
        }
    }
}
