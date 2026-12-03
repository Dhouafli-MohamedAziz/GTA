using System;
using System.Linq;
using NUnit.Framework;
using Tunisia.World.City;
using UnityEditor;
using UnityEngine;

/// Opening hours and the POI catalogue built from Assets/tunis_centreville.json.
public class PoiTests
{
    const string JsonPath = "Assets/tunis_centreville.json";
    const string DatabasePath = "Assets/Generated/City/TunisCity_Pois.asset";

    [Test]
    public void Cafe_IsOpenAfterMidnight_AndClosedBeforeDawn()
    {
        var cafe = PoiSchedule.DefaultFor(PoiType.Cafe);   // 06:00 - 01:00
        Assert.IsTrue(cafe.IsOpen(DayOfWeek.Tuesday, 0.5f), "Monday evening spills into Tuesday 00:30.");
        Assert.IsFalse(cafe.IsOpen(DayOfWeek.Tuesday, 3f));
        Assert.IsTrue(cafe.IsOpen(DayOfWeek.Tuesday, 6f));
    }

    [Test]
    public void Bank_IsClosedAtTheWeekend()
    {
        var bank = PoiSchedule.DefaultFor(PoiType.Bank);
        Assert.IsTrue(bank.IsOpen(DayOfWeek.Wednesday, 10f));
        Assert.IsFalse(bank.IsOpen(DayOfWeek.Saturday, 10f));
        Assert.IsFalse(bank.IsOpen(DayOfWeek.Sunday, 10f));
        Assert.IsFalse(bank.IsOpen(DayOfWeek.Wednesday, 17f));
    }

    [Test]
    public void Market_IsAMorningMarketClosedMonday()
    {
        var market = PoiSchedule.DefaultFor(PoiType.Market);
        Assert.IsTrue(market.IsOpen(DayOfWeek.Saturday, 8f));
        Assert.IsFalse(market.IsOpen(DayOfWeek.Saturday, 15f));
        Assert.IsFalse(market.IsOpen(DayOfWeek.Monday, 8f));
    }

    [Test]
    public void Catalogue_FindsTheCentreVilleLandmarks()
    {
        var pois = Build();
        Assert.That(pois.Any(p => p.osmId == 95130058 && p.type == PoiType.Market), "Marché Central");
        Assert.That(pois.Any(p => p.osmId == 95130030 && p.type == PoiType.Theatre), "Théâtre Municipal");
        Assert.That(pois.Any(p => p.osmId == 109465243 && p.type == PoiType.Gate), "Bab El Bhar");
        Assert.That(pois.Any(p => p.osmId == 100080986 && p.type == PoiType.Church), "Cathédrale Saint-Vincent-de-Paul");
        Assert.That(pois.Any(p => p.id == "landmark_clock_tower"), "Clock tower");
        Assert.AreEqual(16, pois.Count(p => p.type == PoiType.FlowerKiosk), "The 16 florist kiosks");
    }

    [Test]
    public void Catalogue_FictionalisesBusinessNames()
    {
        var pois = Build();
        foreach (var p in pois.Where(p => p.type == PoiType.Bank || p.type == PoiType.Shop || p.type == PoiType.Mall))
            Assert.AreEqual(PoiCatalog.GenericFr(p.type), p.nameFr, $"{p.id} shows a real business name.");
        Assert.That(pois.First(p => p.osmId == 95130030).nameFr, Does.Contain("Théâtre Municipal"));
    }

    [Test]
    public void Catalogue_FrontagesAreCloseToTheirBuilding()
    {
        foreach (var p in Build())
            Assert.Less(Vector3.Distance(p.position, p.center), 120f, $"{p} is far from its building.");
    }

    [Test]
    public void CafesFromSpots_MergesOneTerraceIntoOneCafe()
    {
        var city = new OsmCity { Bounds = new Rect(-100, -100, 200, 200) };
        var spots = new[] { new Vector2(0, 0), new Vector2(5, 0), new Vector2(10, 0), new Vector2(60, 0) };
        var cafes = PoiCatalog.CafesFromSpots(spots, city);
        Assert.AreEqual(2, cafes.Count);
        Assert.AreNotEqual(cafes[0].nameFr, cafes[1].nameFr);
    }

    [Test]
    public void GeneratedDatabase_HasCafesAndLandmarks()
    {
        var db = AssetDatabase.LoadAssetAtPath<PoiDatabase>(DatabasePath);
        Assert.IsNotNull(db, "Build the city (Tunisia > City > Build) to generate the POI database.");
        Assert.GreaterOrEqual(db.OfType(PoiType.Cafe).Count(), 3, "Café terraces on Avenue Bourguiba.");
        Assert.IsNotNull(db.Find("landmark_clock_tower"));
        Assert.IsNotNull(db.Nearest(PoiType.Cafe, Vector3.zero, DayOfWeek.Friday, 21f), "A café is open on Friday evening.");
    }

    static System.Collections.Generic.List<CityPoi> Build()
    {
        var json = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath).text;
        var city = OsmCity.Parse(json, TunisCityGenerator.OriginLat, TunisCityGenerator.OriginLon, TunisCityGenerator.QueryRect());
        return PoiCatalog.FromOsm(json, city, TunisCityGenerator.OriginLat, TunisCityGenerator.OriginLon);
    }
}
