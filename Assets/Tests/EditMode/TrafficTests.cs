using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tunisia.Core;
using Tunisia.Vehicles;
using Tunisia.World.City;
using UnityEditor;
using UnityEngine;

/// The lane graph built from the OSM streets and the car-following rule.
public class TrafficTests
{
    static List<LaneGraph.Lane> Build()
    {
        var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/tunis_centreville.json").text;
        var city = OsmCity.Parse(json, TunisCityGenerator.OriginLat, TunisCityGenerator.OriginLon, TunisCityGenerator.QueryRect());
        return LaneGraph.Build(city);
    }

    [Test]
    public void LaneGraph_IsLargeAndConnected()
    {
        var lanes = Build();
        Assert.Greater(lanes.Count, 300);
        float withExit = lanes.Count(l => l.next.Length > 0) / (float)lanes.Count;
        Assert.Greater(withExit, 0.97f, "Nearly every lane leads somewhere.");
        Assert.That(lanes.All(l => l.length > 0f && l.speed > 0f && l.next.All(n => n >= 0 && n < lanes.Count)));
    }

    [Test]
    public void LaneGraph_HasNoUTurnsExceptAtDeadEnds()
    {
        var lanes = Build();
        int uTurns = 0;
        for (int i = 0; i < lanes.Count; i++)
            foreach (int n in lanes[i].next)
                if (lanes[n].fromNode == lanes[i].toNode && lanes[n].toNode == lanes[i].fromNode && lanes[i].next.Length > 1) uTurns++;
        Assert.AreEqual(0, uTurns);
    }

    [Test]
    public void Offset_PutsTrafficOnTheRight()
    {
        var east = new List<Vector2> { new Vector2(0, 0), new Vector2(10, 0), new Vector2(20, 0) };
        Assert.That(LaneGraph.Offset(east, 2f).All(p => Mathf.Approximately(p.y, -2f)), "Heading east, the right-hand side is south.");
        var north = new List<Vector2> { new Vector2(0, 0), new Vector2(0, 10) };
        Assert.That(LaneGraph.Offset(north, 2f).All(p => Mathf.Approximately(p.x, 2f)), "Heading north, the right-hand side is east.");
    }

    [Test]
    public void Bourguiba_IsFasterThanBackStreets()
    {
        var lanes = Build();
        var avenue = lanes.Where(l => l.roadName != null && l.roadName.Contains("Bourguiba")).ToList();
        Assert.IsNotEmpty(avenue);
        Assert.Greater(avenue.Average(l => l.speed), 8.5f);
    }

    [Test]
    public void TargetSpeed_KeepsADistanceToTheCarAhead()
    {
        Assert.AreEqual(0f, TrafficCar.TargetSpeed(13.9f, TrafficCar.MinGap, 0f), "Stop at the minimum gap.");
        Assert.AreEqual(13.9f, TrafficCar.TargetSpeed(13.9f, 60f, 13.9f), 1e-3f, "Free road: the speed limit.");
        float close = TrafficCar.TargetSpeed(13.9f, 6f, 0f), far = TrafficCar.TargetSpeed(13.9f, 15f, 0f);
        Assert.Less(close, far, "Closer to a stopped car means slower.");
    }

    [Test]
    public void Density_HasMorningAndEveningRushes()
    {
        var day = new System.DateTime(2026, 5, 14);
        float At(float h) => TrafficManager.Density(WorldTime.At(day, h, 36.8, 10.19, 1));
        Assert.AreEqual(1f, At(8f));
        Assert.AreEqual(1f, At(18f));
        Assert.Less(At(3f), 0.2f);
        Assert.Less(At(13f), At(8f));
    }

    [Test]
    public void GeneratedLaneGraph_IsSaved()
    {
        var g = AssetDatabase.LoadAssetAtPath<LaneGraph>("Assets/Generated/City/TunisCity_Lanes.asset");
        Assert.IsNotNull(g, "Build the city to generate the lane graph.");
        Assert.Greater(g.lanes.Count, 300);
    }
}
