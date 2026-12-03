using System.IO;
using NUnit.Framework;
using Tunisia.Core;
using Tunisia.Game;
using UnityEngine;

/// Dinars, prices and the save file.
public class EconomySaveTests
{
    [SetUp] public void SetUp() { EventBus.Clear(); GameState.Reset(); }
    [TearDown] public void TearDown() { EventBus.Clear(); GameState.Reset(); }

    [Test]
    public void Wallet_SpendsOnlyWhatItHas_AndPublishesChanges()
    {
        var w = new Wallet(3000);
        int last = -1;
        EventBus.Subscribe<WalletChanged>(e => last = e.Millimes);
        Assert.IsTrue(w.TrySpend(Prices.Capucin, "capucin"));
        Assert.AreEqual(1000, w.millimes);
        Assert.AreEqual(1000, last);
        Assert.IsFalse(w.TrySpend(Prices.Kaskrout), "A kaskrout costs more than 1 DT.");
        Assert.AreEqual(1000, w.millimes);
        w.Earn(Prices.TaxiFare(3f));
        Assert.AreEqual(1000 + 2900, w.millimes);
    }

    [TestCase(2500, "2,500 DT")]
    [TestCase(200, "0,200 DT")]
    [TestCase(1234000, "1 234,000 DT")]
    public void Format_UsesTunisianThreeDecimals(int millimes, string expected) => Assert.AreEqual(expected, Wallet.Format(millimes));

    [Test]
    public void TaxiFare_RoundsUpToAHundredMillimes()
    {
        Assert.AreEqual(900, Prices.TaxiFare(0f));
        Assert.AreEqual(2900, Prices.TaxiFare(3f));    // 900 + 1950 = 2850 → 2900
        Assert.AreEqual(1600, Prices.TaxiFare(1f));    // 900 + 650 = 1550 → 1600
    }

    [Test]
    public void SaveData_RoundTripsThroughJson()
    {
        GameState.Wallet.Earn(5000);
        GameState.Reputation = 7;
        GameState.Collectibles.Add("postcard_clock_golden_hour");
        GameState.Collectibles.Add("pacha_cat_3");
        GameState.Jobs["taxi"] = new SaveData.JobProgress { jobId = "taxi", completed = 4, bestScore = 88 };

        string json = SaveSystem.ToJson(GameState.Capture(55.5));
        GameState.Reset();
        var data = SaveSystem.FromJson(json);
        Assert.IsNotNull(data);
        GameState.Apply(data);

        Assert.AreEqual(55.5, data.totalHours, 1e-9);
        Assert.AreEqual(GameState.StartingMillimes + 5000, GameState.Wallet.millimes);
        Assert.AreEqual(7, GameState.Reputation);
        CollectionAssert.AreEquivalent(new[] { "postcard_clock_golden_hour", "pacha_cat_3" }, GameState.Collectibles);
        Assert.AreEqual(88, GameState.Jobs["taxi"].bestScore);
    }

    [Test]
    public void FromJson_RejectsSavesFromANewerVersionAndGarbage()
    {
        Assert.IsNull(SaveSystem.FromJson("{\"version\": 99}"));
        Assert.IsNull(SaveSystem.FromJson(""));
    }

    [Test]
    public void SaveAndLoad_UseAFileSafely()
    {
        string path = Path.Combine(Application.temporaryCachePath, "ahla_tunis_test_save.json");
        try
        {
            GameState.Reputation = 3;
            SaveSystem.Save(path);
            Assert.IsTrue(File.Exists(path));
            Assert.IsFalse(File.Exists(path + ".tmp"));
            GameState.Reset();
            Assert.IsTrue(SaveSystem.Load(path));
            Assert.AreEqual(3, GameState.Reputation);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
