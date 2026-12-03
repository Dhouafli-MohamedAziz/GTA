using System;
using System.Linq;
using NUnit.Framework;
using Tunisia.Core;
using Tunisia.Game.Jobs;
using UnityEngine;

/// The taxi-jaune job rules and the localisation table behind the HUD.
public class TaxiJobTests
{
    static readonly Vector3 Pickup = new Vector3(100, 0, 0), Dropoff = new Vector3(100, 0, 600);

    static TaxiShiftLogic NewShift(PassengerMood mood = PassengerMood.Calm) =>
        new TaxiShiftLogic((car, rng) => new TaxiFare
        {
            pickup = Pickup, dropoff = Dropoff, pickupName = "A", dropoffName = "B", mood = mood,
            expectedSeconds = TaxiShiftLogic.ExpectedSeconds(600f, mood),
        });

    static TaxiEvent RunUntil(TaxiShiftLogic s, Func<TaxiEvent, bool> done, Vector3 pos, float speed, int max = 2000)
    {
        for (int i = 0; i < max; i++)
        {
            var e = s.Tick(0.1f, pos, speed);
            if (done(e)) return e;
        }
        return TaxiEvent.None;
    }

    /// Drives from a to b in 10 m steps (5 s of game time for 600 m: well on time).
    static void Drive(TaxiShiftLogic s, Vector3 a, Vector3 b)
    {
        int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / 10f);
        for (int i = 1; i <= steps; i++) s.Tick(0.1f, Vector3.Lerp(a, b, i / (float)steps), 12f);
    }

    [Test]
    public void FullRide_PaysTheMeterAndATip()
    {
        var s = NewShift();
        s.Start();
        Assert.AreEqual(TaxiState.Cruising, s.State);
        Assert.AreEqual(TaxiEvent.FareOffered, RunUntil(s, e => e == TaxiEvent.FareOffered, Vector3.zero, 10f));
        Assert.AreEqual(TaxiState.ToPickup, s.State);

        Assert.AreEqual(TaxiEvent.None, s.Tick(0.1f, Pickup, 8f), "Rolling past does not pick anyone up.");
        Assert.AreEqual(TaxiEvent.PickedUp, s.Tick(0.1f, Pickup, 0.5f), "Stopping next to them does.");
        Assert.AreEqual(TaxiState.Riding, s.State);

        Drive(s, Pickup, Dropoff + new Vector3(0, 0, -5));
        Assert.AreEqual(TaxiEvent.Paid, s.Tick(0.1f, Dropoff, 0f));
        var f = s.LastFare;
        Assert.AreEqual(600f, f.meterMetres, 1f);
        Assert.AreEqual(Prices.TaxiFare(f.MeterKm), f.fare);
        Assert.Greater(f.tip, 0, "Quick and smooth earns a tip.");
        Assert.AreEqual(0, f.tip % 100, "Tips are in 100-millime coins.");
        Assert.AreEqual(1, s.Rides);
        Assert.AreEqual(f.Total, s.Earned);
        Assert.AreEqual(TaxiState.Cruising, s.State, "Back to looking for the next fare.");
    }

    [Test]
    public void RoughOrLateRides_GetNoTip()
    {
        var rough = new TaxiFare { meterMetres = 2000, rideSeconds = 10, expectedSeconds = 100, bumps = 3 };
        TaxiShiftLogic.Settle(rough);
        Assert.AreEqual(0, rough.tip);

        var late = new TaxiFare { meterMetres = 2000, rideSeconds = 300, expectedSeconds = 100 };
        TaxiShiftLogic.Settle(late);
        Assert.AreEqual(0, late.tip);
        Assert.AreEqual(Prices.TaxiFare(2f), late.fare, "The meter is paid regardless.");
    }

    [Test]
    public void Tourists_RoundUpToTheDinar()
    {
        var f = new TaxiFare { meterMetres = 1300, rideSeconds = 10, expectedSeconds = 100, mood = PassengerMood.Tourist };
        TaxiShiftLogic.Settle(f);
        Assert.AreEqual(0, f.Total % 1000);
        Assert.Greater(f.tip, 0);
    }

    [Test]
    public void WaitingFare_GivesUpEventually()
    {
        var s = NewShift();
        s.Start();
        RunUntil(s, e => e == TaxiEvent.FareOffered, Vector3.zero, 10f);
        var e2 = RunUntil(s, e => e != TaxiEvent.None, Vector3.zero, 10f, 3000);
        Assert.AreEqual(TaxiEvent.FareLost, e2);
        Assert.AreEqual(TaxiState.Cruising, s.State);
    }

    [Test]
    public void TeleportsDoNotRunTheMeter()
    {
        var s = NewShift();
        s.Start();
        RunUntil(s, e => e == TaxiEvent.FareOffered, Vector3.zero, 10f);
        s.Tick(0.1f, Pickup, 0f);
        s.Tick(0.1f, Dropoff, 0f);   // a 600 m jump
        Assert.Less(s.LastFare.meterMetres, 1f);
    }

    [Test]
    public void Localisation_HasEveryLanguage()
    {
        foreach (var key in Loc.Keys)
            foreach (Language l in Enum.GetValues(typeof(Language)))
                Assert.IsFalse(string.IsNullOrWhiteSpace(Loc.Get(key, l)), key + " / " + l);
        Assert.AreEqual("missing.key", Loc.Get("missing.key"));
        Assert.AreEqual("09:05", Loc.Clock(9f + 5f / 60f + 0.001f));
        Assert.AreEqual("00:00", Loc.Clock(24f));
    }

    [Test]
    public void Localisation_SpokenLinesAreDerjaWithASubtitle()
    {
        var before = Loc.Current;
        try
        {
            Loc.Set(Language.En);
            var (spoken, sub) = Loc.Line("pax.hello", "Bab Bhar");
            StringAssert.Contains("Bab Bhar", spoken);
            StringAssert.StartsWith("Ahla", spoken);
            Assert.AreEqual("Hi! To Bab Bhar, please.", sub);
            Loc.Set(Language.Derja);
            Assert.IsNull(Loc.Line("pax.hello", "X").subtitle, "No subtitle when playing in Derja.");
        }
        finally { Loc.Set(before); }
    }

    [Test]
    public void Localisation_FormatPlaceholdersMatchAcrossLanguages()
    {
        foreach (var key in Loc.Keys)
        {
            int Count(Language l) => Enumerable.Range(0, 4).Count(i => Loc.Get(key, l).Contains("{" + i + "}"));
            Assert.AreEqual(Count(Language.Fr), Count(Language.Derja), key);
            Assert.AreEqual(Count(Language.Fr), Count(Language.En), key);
        }
    }
}
