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
        Assert.AreEqual(TrafficCar.RollingSpeed, TrafficCar.TargetSpeed(13.9f, TrafficCar.MinGap, 0f), "Ambient traffic keeps rolling at a tight gap.");
        Assert.AreEqual(TrafficCar.RollingSpeed, TrafficCar.TargetSpeed(13.9f, 0f, 0f), "A blocked lane must not leave ambient cars stationary.");
        Assert.AreEqual(13.9f, TrafficCar.TargetSpeed(13.9f, 60f, 13.9f), 1e-3f, "Free road: the speed limit.");
        float close = TrafficCar.TargetSpeed(13.9f, 6f, 0f), far = TrafficCar.TargetSpeed(13.9f, 15f, 0f);
        Assert.Less(close, far, "Closer to a stopped car means slower.");
        Assert.AreEqual(0f, TrafficCar.TargetSpeed(0f, 0f, 0f), "A closed lane speed limit remains respected.");
    }

    [Test]
    public void TrafficCar_KeepsMovingWhenBlockedAndRecoversFromDeadEnd()
    {
        var graph = ScriptableObject.CreateInstance<LaneGraph>();
        var carObject = new GameObject("TrafficCarTest");
        try
        {
            graph.lanes = new List<LaneGraph.Lane>
            {
                new LaneGraph.Lane
                {
                    points = new[] { Vector3.zero, new Vector3(10f, 0f, 0f) },
                    length = 10f,
                    speed = 5f,
                    next = new int[0]
                },
                new LaneGraph.Lane
                {
                    points = new[] { new Vector3(10f, 0f, 0f), new Vector3(20f, 0f, 0f) },
                    length = 10f,
                    speed = 5f,
                    next = new int[0]
                }
            };
            var car = carObject.AddComponent<TrafficCar>();
            car.Init(graph, 0, 0f, TrafficKind.Car, 1);
            car.Drive(0.1f, 0f, 0f);
            Assert.Greater(car.speed, 0f);
            Assert.Greater(car.distance, 0f);

            car.Init(graph, 0, 9f, TrafficKind.Car, 1);
            Assert.AreEqual(1, car.PeekNext());
            car.Drive(1f, 60f, 0f);

            Assert.AreEqual(1, car.lane);
            Assert.Greater(car.speed, 0f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(carObject);
            UnityEngine.Object.DestroyImmediate(graph);
        }
    }

    [Test]
    public void Density_HasMorningAndEveningRushes()
    {
        var day = new System.DateTime(2026, 5, 14);
        float At(float h) => TrafficManager.Density(WorldTime.At(day, h, 36.8, 10.19, 1));
        Assert.AreEqual(1f, At(8f));
        Assert.AreEqual(1f, At(18f));
        Assert.GreaterOrEqual(At(3f), 0.5f, "Night traffic remains active.");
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
