using System;
using NUnit.Framework;
using Tunisia.Core;
using UnityEngine;

/// Clock, calendar and sun-path math for Tunis (36.80° N, 10.19° E, UTC+1).
public class WorldClockTests
{
    const double Lat = 36.800244, Lon = 10.1862, Utc = 1.0;
    static readonly DateTime Start = new DateTime(2026, 5, 14);   // a Thursday

    static WorldTime At(double totalHours) => WorldTime.At(Start, totalHours, Lat, Lon, Utc);

    [Test]
    public void TotalHours_SplitIntoDayHourAndDate()
    {
        var t = At(24 * 2 + 18.5);
        Assert.AreEqual(2, t.Day);
        Assert.AreEqual(18.5f, t.Hour, 1e-4f);
        Assert.AreEqual(new DateTime(2026, 5, 16), t.Date);
        Assert.AreEqual(DayOfWeek.Saturday, t.Weekday);
        Assert.AreEqual(30, t.Minute);
    }

    [Test]
    public void SecondDay_IsFriday()
    {
        Assert.IsFalse(At(9).IsFriday);
        Assert.IsTrue(At(24 + 9).IsFriday);
    }

    [TestCase(1, Season.Winter)]
    [TestCase(4, Season.Spring)]
    [TestCase(7, Season.Summer)]
    [TestCase(10, Season.Autumn)]
    [TestCase(12, Season.Winter)]
    public void Season_FollowsMonth(int month, Season expected) => Assert.AreEqual(expected, WorldTime.SeasonOf(month));

    // Published times for Tunis: about 05:06 / 19:41 on 21 June and 07:28 / 17:12 on 21 December.
    [TestCase(2026, 6, 21, 5.10f, 19.68f)]
    [TestCase(2026, 12, 21, 7.47f, 17.20f)]
    public void SunriseSunset_MatchTunisWithinTenMinutes(int y, int m, int d, float rise, float set)
    {
        SolarMath.SunriseSunset(new DateTime(y, m, d).DayOfYear, Lat, Lon, Utc, out float r, out float s);
        Assert.AreEqual(rise, r, 1f / 6f);
        Assert.AreEqual(set, s, 1f / 6f);
    }

    [Test]
    public void SunAtSolarNoon_IsDueSouthAndHigh()
    {
        int june21 = new DateTime(2026, 6, 21).DayOfYear;
        Vector3 dir = SolarMath.SunDirection(june21, 12.40, Lat, Lon, Utc);
        float elevation = SolarMath.Elevation(dir);
        Assert.AreEqual(90f - 36.8f + 23.44f, elevation, 1f);    // ≈ 76.6°
        Assert.Less(dir.z, 0f, "At noon the sun is to the south (−Z).");
        Assert.AreEqual(0f, dir.x, 0.05f);
    }

    [Test]
    public void SunInTheMorning_IsInTheEast_AndBelowHorizonAtMidnight()
    {
        int day = new DateTime(2026, 5, 14).DayOfYear;
        Assert.Greater(SolarMath.SunDirection(day, 8.0, Lat, Lon, Utc).x, 0.3f);
        Assert.Less(SolarMath.SunDirection(day, 18.0, Lat, Lon, Utc).x, -0.3f);
        Assert.Less(SolarMath.Elevation(SolarMath.SunDirection(day, 0.0, Lat, Lon, Utc)), -20f);
    }

    [TestCase(3f, DayPhase.Night)]
    [TestCase(6f, DayPhase.Dawn)]
    [TestCase(9f, DayPhase.Morning)]
    [TestCase(14f, DayPhase.MiddayLull)]
    [TestCase(17f, DayPhase.Afternoon)]
    [TestCase(19.5f, DayPhase.Maghrib)]
    [TestCase(21.5f, DayPhase.EveningKharja)]
    [TestCase(23.5f, DayPhase.Night)]
    public void Phase_InMay(float hour, DayPhase expected)
    {
        // 14 May: sunrise ≈ 05:20, sunset ≈ 19:20.
        Assert.AreEqual(expected, At(hour).Phase);
    }

    [Test]
    public void Maghrib_MovesWithTheSeason()
    {
        var winter = WorldTime.At(new DateTime(2026, 12, 21), 17.3, Lat, Lon, Utc);
        var summer = WorldTime.At(new DateTime(2026, 6, 21), 17.3, Lat, Lon, Utc);
        Assert.AreEqual(DayPhase.Maghrib, winter.Phase);
        Assert.AreEqual(DayPhase.Afternoon, summer.Phase);
    }

    [Test]
    public void Clock_PublishesHourPhaseAndDayChanges()
    {
        EventBus.Clear();
        var config = ScriptableObject.CreateInstance<GameConfig>();
        config.startHour = 22.5f;
        var go = new GameObject("clock");
        var clock = go.AddComponent<WorldClock>();
        int hours = 0, days = 0, phases = 0;
        EventBus.Subscribe<HourChanged>(_ => hours++);
        EventBus.Subscribe<DayChanged>(_ => days++);
        EventBus.Subscribe<PhaseChanged>(_ => phases++);
        try
        {
            clock.Configure(config);   // 22:30 on Thursday
            clock.Advance(1.0);   // 23:30: kharja → night
            clock.Advance(1.0);   // 00:30 next day
            Assert.AreEqual(2, hours);
            Assert.AreEqual(1, days);
            Assert.AreEqual(1, phases);
            Assert.AreEqual(DayOfWeek.Friday, clock.Now.Weekday);

            clock.SkipTo(9f);
            Assert.AreEqual(9f, clock.Now.Hour, 1e-3f);
            Assert.AreEqual(1, clock.Now.Day);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
            UnityEngine.Object.DestroyImmediate(config);
            EventBus.Clear();
        }
    }
}
