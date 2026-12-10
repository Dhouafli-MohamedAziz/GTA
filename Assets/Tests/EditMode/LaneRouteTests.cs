using System.Collections.Generic;
using NUnit.Framework;
using Tunisia.World.City;
using UnityEngine;

public class LaneRouteTests
{
    /// A square block: four one-way lanes going round anticlockwise, plus a two-way spur.
    static LaneGraph Block()
    {
        var g = ScriptableObject.CreateInstance<LaneGraph>();
        Vector3 a = new Vector3(0, 0, 0), b = new Vector3(100, 0, 0), c = new Vector3(100, 0, 100), d = new Vector3(0, 0, 100);
        g.lanes.Add(L(a, b, 1));   // 0
        g.lanes.Add(L(b, c, 2));   // 1
        g.lanes.Add(L(c, d, 3));   // 2
        g.lanes.Add(L(d, a, 0));   // 3
        return g;
    }

    static LaneGraph.Lane L(Vector3 from, Vector3 to, int next) =>
        new LaneGraph.Lane { points = new[] { from, to }, length = Vector3.Distance(from, to), next = new[] { next }, speed = 10f };

    [Test]
    public void SameLaneAhead_IsTheStraightBit()
    {
        var g = Block();
        var path = new List<Vector3>();
        Assert.AreEqual(50f, LaneRoute.Find(g, 0, 20f, 0, 70f, path), 0.01f);
        Assert.AreEqual(50f, LaneRoute.Length(path), 0.01f);
    }

    [Test]
    public void OneWayStreets_GoRoundTheBlock()
    {
        var g = Block();
        var path = new List<Vector3>();
        // From the middle of lane 1 to the middle of lane 0, behind us: the only legal way is round.
        float len = LaneRoute.Find(g, 1, 50f, 0, 50f, path);
        Assert.AreEqual(50f + 100f + 100f + 50f, len, 0.01f);
        Assert.AreEqual(len, LaneRoute.Length(path), 0.5f);
        Assert.AreEqual(new Vector3(50, 0, 0), path[path.Count - 1]);
    }

    [Test]
    public void NoWayThere_ReturnsMinusOne()
    {
        var g = Block();
        g.lanes.Add(new LaneGraph.Lane { points = new[] { new Vector3(500, 0, 0), new Vector3(600, 0, 0) }, length = 100f, next = new int[0] });
        Assert.Less(LaneRoute.Find(g, 0, 0f, 4, 50f, new List<Vector3>()), 0f);
    }

    [Test]
    public void NearestLane_PrefersTheLaneGoingOurWay()
    {
        var g = Block();
        // A reverse lane on top of lane 0.
        g.lanes.Add(new LaneGraph.Lane { points = new[] { new Vector3(100, 0, 1), new Vector3(0, 0, 1) }, length = 100f, next = new[] { 3 } });
        Assert.AreEqual(0, LaneRoute.NearestLane(g, new Vector3(30, 0, 0.8f), Vector3.right, out float along));
        Assert.AreEqual(30f, along, 0.01f);
        Assert.AreEqual(4, LaneRoute.NearestLane(g, new Vector3(30, 0, 0.8f), Vector3.left, out _));
    }
}
