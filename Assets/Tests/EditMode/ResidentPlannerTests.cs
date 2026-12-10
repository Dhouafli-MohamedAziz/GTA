using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tunisia.AI;
using Tunisia.Core;
using Tunisia.World.City;
using UnityEditor;
using UnityEngine;

/// The residents' daily plans: where people go at each moment and how busy the streets are.
public class ResidentPlannerTests
{
    static readonly DateTime Thursday = new DateTime(2026, 5, 14);
    static WorldTime At(float hour, DateTime? date = null) => WorldTime.At(date ?? Thursday, hour, 36.800244, 10.1862, 1.0);

    PoiDatabase db;
    Persona regular;

    [SetUp]
    public void SetUp()
    {
        db = ScriptableObject.CreateInstance<PoiDatabase>();
        db.pois = new List<CityPoi>
        {
            Poi("cafe_near", PoiType.Cafe, 20f), Poi("cafe_mid", PoiType.Cafe, 60f), Poi("cafe_far", PoiType.Cafe, 900f),
            Poi("bank", PoiType.Bank, 40f), Poi("market", PoiType.Market, 80f),
        };
        regular = ScriptableObject.CreateInstance<Persona>();
        regular.strollWeight = 0f;
        regular.visits = new List<Persona.Visit>
        {
            new Persona.Visit { place = PoiType.Cafe, when = Phases.All, weight = 1f, stayMinutes = new Vector2(30, 60) }
        };
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(db);
        UnityEngine.Object.DestroyImmediate(regular);
    }

    static CityPoi Poi(string id, PoiType type, float x) => new CityPoi
    {
        id = id, type = type, nameFr = id, position = new Vector3(x, 0, 0), schedule = PoiSchedule.DefaultFor(type)
    };

    [Test]
    public void CafeRegular_GoesToANearbyOpenCafe()
    {
        var rng = new System.Random(1);
        for (int i = 0; i < 20; i++)
        {
            var plan = ResidentPlanner.Next(regular, At(10f), db, Vector3.zero, 300f, rng);
            Assert.IsFalse(plan.stroll);
            Assert.AreEqual(PoiType.Cafe, plan.poi.type);
            Assert.AreNotEqual("cafe_far", plan.poi.id, "Trips stay within reach.");
            Assert.That(plan.stayMinutes, Is.InRange(30f, 60f));
        }
    }

    [Test]
    public void ClosedPlaces_AreNotChosen_AndTheResidentStrollsInstead()
    {
        regular.visits = new List<Persona.Visit>
        {
            new Persona.Visit { place = PoiType.Bank, when = Phases.All, weight = 1f, stayMinutes = new Vector2(10, 20) }
        };
        var sunday = new DateTime(2026, 5, 17);
        var plan = ResidentPlanner.Next(regular, At(10f, sunday), db, Vector3.zero, 300f, new System.Random(2));
        Assert.IsTrue(plan.stroll, "Banks are closed on Sunday.");
        plan = ResidentPlanner.Next(regular, At(10f), db, Vector3.zero, 300f, new System.Random(2));
        Assert.AreEqual("bank", plan.poi.id);
    }

    [Test]
    public void Visits_OnlyHappenInTheirPhases()
    {
        regular.visits = new List<Persona.Visit>
        {
            new Persona.Visit { place = PoiType.Market, when = Phases.Morning, weight = 1f, stayMinutes = new Vector2(10, 20) }
        };
        Assert.AreEqual("market", ResidentPlanner.Next(regular, At(9f), db, Vector3.zero, 300f, new System.Random(3)).poi.id);
        Assert.IsTrue(ResidentPlanner.Next(regular, At(21f), db, Vector3.zero, 300f, new System.Random(3)).stroll);
    }

    [Test]
    public void CrowdDensity_PeaksAtTheEveningKharja_AndIsQuietBeforeDawn()
    {
        float night = ResidentPlanner.CrowdDensity(At(3f));
        float lull = ResidentPlanner.CrowdDensity(At(14f));
        float kharja = ResidentPlanner.CrowdDensity(At(21.5f));
        Assert.Less(night, 0.2f, "A few night owls, never a crowd.");
        Assert.Greater(night, 0f, "The city is never completely empty.");
        Assert.Less(lull, kharja);
        Assert.AreEqual(1f, kharja);
        Assert.Less(ResidentPlanner.CrowdDensity(At(14f, new DateTime(2026, 7, 16))), lull, "The summer siesta is quieter.");
    }

    [Test]
    public void PickPersona_SkipsPersonasNotOutAtThisHour()
    {
        var nightOwl = ScriptableObject.CreateInstance<Persona>();
        nightOwl.activeIn = Phases.Night;
        regular.activeIn = Phases.Daytime;
        try
        {
            var list = new List<Persona> { regular, nightOwl };
            for (int i = 0; i < 10; i++)
                Assert.AreSame(nightOwl, ResidentPlanner.PickPersona(list, DayPhase.Night, new System.Random(i)));
            Assert.AreSame(regular, ResidentPlanner.PickPersona(list, DayPhase.Morning, new System.Random(1)));
        }
        finally { UnityEngine.Object.DestroyImmediate(nightOwl); }
    }

    [Test]
    public void DefaultPersonas_ExistAndReferencePlacesInTheCity()
    {
        var personas = AssetDatabase.FindAssets("t:Persona", new[] { "Assets/Data/Personas" })
            .Select(g => AssetDatabase.LoadAssetAtPath<Persona>(AssetDatabase.GUIDToAssetPath(g))).ToList();
        Assert.GreaterOrEqual(personas.Count, 6);
        var city = AssetDatabase.LoadAssetAtPath<PoiDatabase>("Assets/Generated/City/TunisCity_Pois.asset");
        Assert.IsNotNull(city);
        var types = new HashSet<PoiType>(city.pois.Select(p => p.type));
        foreach (var p in personas)
            Assert.That(p.visits.Any(v => types.Contains(v.place)), $"{p.name} has nowhere to go in this city.");
    }
}
