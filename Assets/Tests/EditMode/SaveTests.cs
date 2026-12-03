using System.IO;
using NUnit.Framework;
using Tunisia.Core;
using Tunisia.Game;
using UnityEngine;

namespace Tunisia.Tests.EditMode
{
    public class SaveTests
    {
        string path;

        [SetUp]
        public void SetUp()
        {
            EventBus.Clear(); GameState.Reset();
            path = Path.Combine(Path.GetTempPath(), "ahla_save_test_" + System.Guid.NewGuid().ToString("N") + ".json");
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            EventBus.Clear(); GameState.Reset();
        }

        [Test]
        public void EverythingComesBackAfterAWriteAndRead()
        {
            GameState.Wallet.Earn(4300, "test");
            GameState.Reputation = 3;
            GameState.Collectibles.Add("postcard.babbhar_day");
            GameState.Count("story_step", 2);
            var d = GameState.Capture(37.5);
            d.hasPlayer = true; d.playerPosition = new Vector3(-120f, 1.1f, 14f); d.playerYaw = 90f;
            d.hasTaxi = true; d.taxiPosition = new Vector3(-110f, 0.03f, 10f); d.taxiYaw = 270f;
            d.language = (int)Language.Derja;
            SaveSystem.Write(d, path);

            GameState.Reset();
            var back = SaveSystem.Read(path);
            Assert.NotNull(back);
            Assert.AreEqual(SaveData.CurrentVersion, back.version);
            SaveSystem.Apply(back);
            Assert.AreEqual(24300, GameState.Wallet.millimes);
            Assert.AreEqual(3, GameState.Reputation);
            Assert.IsTrue(GameState.Collectibles.Contains("postcard.babbhar_day"));
            Assert.AreEqual(2, GameState.Count("story_step", 0));
            Assert.AreEqual(37.5, back.totalHours, 1e-9);
            Assert.IsTrue(back.hasPlayer && back.hasTaxi);
            Assert.AreEqual(new Vector3(-120f, 1.1f, 14f), back.playerPosition);
            Assert.AreEqual(270f, back.taxiYaw);
            Assert.AreEqual((int)Language.Derja, back.language);
            Assert.IsTrue(SaveSystem.Loaded);
            Assert.IsFalse(File.Exists(path + ".tmp"), "no temp file left behind");
        }

        [Test]
        public void AVersionOneSaveStillLoadsAndStartsAtTheSpawn()
        {
            File.WriteAllText(path, "{\"version\":1,\"totalHours\":12.0,\"millimes\":21300,\"reputation\":1,\"collectibles\":[\"ach.klit\"],\"jobs\":[],\"counters\":[]}");
            var d = SaveSystem.Read(path);
            Assert.NotNull(d);
            Assert.IsFalse(d.hasPlayer);
            Assert.IsFalse(d.hasTaxi);
            Assert.AreEqual(-1, d.language, "language not chosen yet");
            SaveSystem.Apply(d);
            Assert.AreEqual(21300, GameState.Wallet.millimes);
        }

        [Test]
        public void ABrokenOrMissingFileMeansANewGame()
        {
            Assert.IsNull(SaveSystem.Read(path));
            File.WriteAllText(path, "{ not json at all");
            Assert.IsNull(SaveSystem.Read(path));
            File.WriteAllText(path, "{\"version\":99}");
            Assert.IsNull(SaveSystem.Read(path), "a save from a newer build is not trusted");
        }

        [Test]
        public void DeleteWipesTheSlot()
        {
            SaveSystem.Write(GameState.Capture(1.0), path);
            Assert.IsTrue(SaveSystem.Exists(path));
            SaveSystem.Delete(path);
            Assert.IsFalse(SaveSystem.Exists(path));
            Assert.IsFalse(SaveSystem.Loaded);
        }

        [Test]
        public void OverwritingKeepsOnlyTheNewest()
        {
            GameState.Wallet.Earn(1000, "a");
            SaveSystem.Write(GameState.Capture(5.0), path);
            GameState.Wallet.Earn(1000, "b");
            SaveSystem.Write(GameState.Capture(6.0), path);
            Assert.AreEqual(22000, SaveSystem.Read(path).millimes);
        }
    }
}
