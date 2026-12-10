using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tunisia.Core;
using Tunisia.Game.Interaction;
using Tunisia.World.City;
using UnityEngine;

/// The elder's errand: a sensible shop, something to bring back, and the words to say it.
public class ErrandTests
{
    PoiDatabase db;

    [SetUp]
    public void SetUp()
    {
        db = ScriptableObject.CreateInstance<PoiDatabase>();
        db.pois = new List<CityPoi>
        {
            Poi("shop_next_door", PoiType.Shop, 10f),
            Poi("cafe", PoiType.Cafe, 60f),
            Poi("shop", PoiType.Shop, 120f),
            Poi("market", PoiType.Market, 90f),
            Poi("supermarket_far", PoiType.Supermarket, 600f),
        };
    }

    [TearDown]
    public void TearDown() => UnityEngine.Object.DestroyImmediate(db);

    static CityPoi Poi(string id, PoiType type, float x) => new CityPoi
    {
        id = id, type = type, nameFr = id, position = new Vector3(x, 0, 0), schedule = PoiSchedule.DefaultFor(type)
    };

    [Test]
    public void PicksTheNearestOpenShopAShortWalkAway()
    {
        // Thursday 10:00: the market (90 m) is open and nearer than the shop; next door is too close.
        Assert.AreEqual("market", ErrandLogic.PickShop(db, Vector3.zero, DayOfWeek.Thursday, 10f).id);
        // Monday the market is closed: the shop at 120 m.
        Assert.AreEqual("shop", ErrandLogic.PickShop(db, Vector3.zero, DayOfWeek.Monday, 10f).id);
        // Thursday 16:00 the market has closed for the day.
        Assert.AreEqual("shop", ErrandLogic.PickShop(db, Vector3.zero, DayOfWeek.Thursday, 16f).id);
        // Sunday afternoon nothing close is open (the supermarket is too far).
        Assert.IsNull(ErrandLogic.PickShop(db, Vector3.zero, DayOfWeek.Sunday, 16f));
        Assert.IsNull(ErrandLogic.PickShop(null, Vector3.zero, DayOfWeek.Thursday, 10f));
    }

    [Test]
    public void ItemsFitThePlace()
    {
        for (double r = 0; r < 1.0; r += 0.05)
        {
            CollectionAssert.Contains(ErrandLogic.MarketItems, ErrandLogic.ItemKey(PoiType.Market, r));
            CollectionAssert.Contains(ErrandLogic.ShopItems, ErrandLogic.ItemKey(PoiType.Supermarket, r));
            CollectionAssert.Contains(ErrandLogic.KioskItems, ErrandLogic.ItemKey(PoiType.FlowerKiosk, r));
        }
        Assert.AreEqual("errand.item.bread", ErrandLogic.ItemKey(PoiType.Shop, 0.0));
        CollectionAssert.Contains(ErrandLogic.ShopItems, ErrandLogic.ItemKey(PoiType.Shop, 1.0), "edge roll stays in range");
    }

    [Test]
    public void EveryErrandLineIsInAllThreeLanguages()
    {
        var keys = new List<string> { "errand.ask", "errand.accept", "errand.go", "errand.got", "errand.give", "errand.thanks", "errand.rep", "errand.gone",
                                      AchievementDefs.NameKey("good_neighbour"), AchievementDefs.DescKey("good_neighbour") };
        keys.AddRange(ErrandLogic.MarketItems);
        keys.AddRange(ErrandLogic.ShopItems);
        keys.AddRange(ErrandLogic.KioskItems);
        foreach (var key in keys)
        {
            Assert.IsTrue(Loc.Has(key), key);
            foreach (Language l in Enum.GetValues(typeof(Language)))
                Assert.IsFalse(string.IsNullOrEmpty(Loc.Get(key, l)), key + " in " + l);
        }
        CollectionAssert.Contains(AchievementDefs.All, "good_neighbour");
    }
}
