using System.Linq;
using NUnit.Framework;
using Tunisia.Core;
using Tunisia.Game;
using Tunisia.Game.EasterEggs;

/// The easter eggs' rules and the achievements behind the phone tab.
public class EasterEggTests
{
    [SetUp] public void Fresh() => GameState.Reset();
    [TearDown] public void Clean() => GameState.Reset();

    [Test]
    public void CheatBuffer_KeepsTheLastLettersOnly()
    {
        string b = "";
        foreach (char c in "xxahla") b = CheatCodes.Push(b, c, 4);
        Assert.AreEqual(CheatCodes.Ahla, b);
        Assert.AreEqual("", CheatCodes.Push("AHL", ' ', 4), "A space breaks the word.");
    }

    [Test]
    public void TaxiLottery_RarelySaysYes_AndFirstTryNeedsTheFirstHail()
    {
        var rng = new System.Random(5);
        int yes = 0;
        for (int i = 0; i < 10000; i++) if (TaxiLottery.Hail(rng, i + 2).accepted) yes++;
        Assert.AreEqual(TaxiLottery.AcceptChance, yes / 10000f, 0.02f);

        var r2 = new System.Random(1);
        for (int i = 0; i < 200; i++)
        {
            var o = TaxiLottery.Hail(r2, 2);
            Assert.IsFalse(o.firstTry, "Only hail number 1 can be a first try.");
        }
    }

    [Test]
    public void Khalti_CallsAtBadMomentsInWakingHours()
    {
        Assert.IsTrue(KhaltiCalls.ShouldCall(12f, 5, 2.5f, badMoment: true, ordinaryRoll: false));
        Assert.IsFalse(KhaltiCalls.ShouldCall(12f, 1, 2.5f, true, true), "Not twice in a row.");
        Assert.IsFalse(KhaltiCalls.ShouldCall(23.5f, 5, 2.5f, true, true), "Not at night.");
        Assert.IsFalse(KhaltiCalls.ShouldCall(12f, 5, 2.5f, false, false));
    }

    [Test]
    public void LePacha_MovesEveryDayAndVisitsAllSevenSpots()
    {
        var seen = Enumerable.Range(0, 7).Select(LePacha.SpotFor).ToList();
        Assert.AreEqual(7, seen.Distinct().Count(), "A week covers every spot.");
        for (int d = 0; d < 30; d++) Assert.AreNotEqual(LePacha.SpotFor(d), LePacha.SpotFor(d + 1));
    }

    [Test]
    public void Achievements_UnlockOnceAndSurviveASave()
    {
        int notices = 0;
        System.Action<AchievementUnlocked> h = e => notices++;
        EventBus.Subscribe(h);
        try
        {
            Assert.IsTrue(Achievements.Unlock("le_pacha"));
            Assert.IsFalse(Achievements.Unlock("le_pacha"));
            Assert.AreEqual(1, notices);
        }
        finally { EventBus.Unsubscribe(h); }

        GameState.Count("taxi_hails", 3);
        var json = SaveSystem.ToJson(GameState.Capture(10));
        GameState.Reset();
        GameState.Apply(SaveSystem.FromJson(json));
        Assert.IsTrue(Achievements.IsUnlocked("le_pacha"));
        Assert.AreEqual(4, GameState.Count("taxi_hails"));
    }

    [Test]
    public void EveryAchievement_HasText()
    {
        foreach (var id in AchievementDefs.All)
        {
            Assert.IsTrue(Loc.Has(AchievementDefs.NameKey(id)), id);
            Assert.IsTrue(Loc.Has(AchievementDefs.DescKey(id)), id);
        }
    }
}
