using System;
using System.Linq;
using NUnit.Framework;
using Tunisia.Core;
using Tunisia.Game.Events;

/// Which street events can happen when, and the weighted pick between them.
public class StreetEventTests
{
    static WorldTime At(int month, int day, float hour) => WorldTime.At(new DateTime(2026, month, day), hour, 36.8, 10.19, 1);

    static string PickOnce(WorldTime t, int seed, Func<string, double> since = null) =>
        StreetEvents.Pick(StreetEvents.All, t, since ?? (_ => double.PositiveInfinity), new Random(seed))?.id;

    [Test]
    public void Zaffa_OnlyOnWeddingEvenings()
    {
        var saturdayEvening = At(7, 18, 21.5f);   // Saturday 18 July, kharja
        var tuesdayEvening = At(7, 14, 21.5f);
        var saturdayMorning = At(7, 18, 10f);
        Assert.AreEqual(DayOfWeek.Saturday, saturdayEvening.Weekday);
        var zaffa = StreetEvents.All.First(d => d.id == StreetEvents.Zaffa);
        Assert.IsTrue(zaffa.Allowed(saturdayEvening));
        Assert.IsFalse(zaffa.Allowed(tuesdayEvening));
        Assert.IsFalse(zaffa.Allowed(saturdayMorning));
        Assert.Greater(zaffa.WeightAt(saturdayEvening), zaffa.weight, "Summer is wedding season.");
    }

    [Test]
    public void Night_HasNoStreetEvents()
    {
        for (int s = 0; s < 50; s++) Assert.IsNull(PickOnce(At(5, 14, 3f), s));
    }

    [Test]
    public void Cooldown_StopsRepeats()
    {
        var morning = At(5, 14, 10f);
        for (int s = 0; s < 50; s++)
            Assert.AreNotEqual(StreetEvents.Louage, PickOnce(morning, s, id => id == StreetEvents.Louage ? 1.0 : double.PositiveInfinity));
        Assert.IsNull(PickOnce(morning, 1, _ => 0.5), "Everything recently fired: nothing to pick.");
    }

    [Test]
    public void Pick_FollowsTheWeights()
    {
        var morning = At(5, 14, 10f);   // spring Thursday: louage (1.0) and tourists (0.8)
        int louage = 0, n = 4000;
        var rng = new Random(3);
        for (int i = 0; i < n; i++)
            if (StreetEvents.Pick(StreetEvents.All, morning, _ => double.PositiveInfinity, rng).id == StreetEvents.Louage) louage++;
        Assert.AreEqual(1f / 1.8f, louage / (float)n, 0.03f);
    }

    [Test]
    public void EveryEvent_HasItsText()
    {
        foreach (var key in new[] { "evt.louage.call1", "evt.zaffa.toast", "evt.zaffa.honk", "evt.tourist.ask", "evt.tourist.answer", "evt.tourist.rep" })
            Assert.IsTrue(Loc.Has(key), key);
    }
}
