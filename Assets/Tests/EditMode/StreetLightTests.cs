using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tunisia.World.City;
using Tunisia.World.Lighting;
using UnityEditor;
using UnityEngine;

/// Night lighting: the lamp list written by the city build and the nearest-lamp search.
public class StreetLightTests
{
    [Test]
    public void FindNearest_ReturnsTheClosestLampsInOrder()
    {
        var lamps = new List<Vector4>();
        for (int i = 0; i < 50; i++) lamps.Add(new Vector4(i * 10f, 4.5f, 0f, 9f));
        var result = new List<int>();
        float[] scratch = null;
        StreetLightPool.FindNearest(new Vector3(203f, 0f, 0f), lamps, 4, result, ref scratch);
        CollectionAssert.AreEqual(new[] { 20, 21, 19, 22 }, result);
    }

    [Test]
    public void FindNearest_WithFewerLampsThanThePool_ReturnsAll()
    {
        var lamps = new List<Vector4> { new Vector4(5, 0, 0, 1), new Vector4(1, 0, 0, 1) };
        var result = new List<int>();
        float[] scratch = null;
        StreetLightPool.FindNearest(Vector3.zero, lamps, 8, result, ref scratch);
        CollectionAssert.AreEqual(new[] { 1, 0 }, result);
    }

    [Test]
    public void GeneratedLampList_CoversTheAvenueAtLanternHeight()
    {
        var set = AssetDatabase.LoadAssetAtPath<StreetLightSet>("Assets/Generated/City/TunisCity_StreetLights.asset");
        Assert.IsNotNull(set, "Build the city to generate the street-light list.");
        Assert.Greater(set.lights.Count, 500);
        Assert.That(set.lights.All(l => l.y > 3f && l.y < 10f && l.w > 5f), "Lights sit on lamp heads with a sensible range.");
        // Lanterns line Avenue Habib Bourguiba (within 20 m of its OSM centreline).
        var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/tunis_centreville.json").text;
        var city = OsmCity.Parse(json, TunisCityGenerator.OriginLat, TunisCityGenerator.OriginLon, TunisCityGenerator.QueryRect());
        var avenue = city.Roads.Where(r => r.IsCar && OsmCity.IsAvenueBourguiba(r)).ToList();
        int onAvenue = set.lights.Count(l => avenue.Any(r => DistanceTo(r.Pts, new Vector2(l.x, l.z)) < 20f));
        Assert.Greater(onAvenue, 40, "Avenue Bourguiba should be lit.");
    }

    static float DistanceTo(List<Vector2> line, Vector2 p)
    {
        float best = float.MaxValue;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            Vector2 a = line[i], ab = line[i + 1] - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
        }
        return best;
    }
}
