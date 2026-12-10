using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tunisia.Core;
using Tunisia.Game.Interaction;
using UnityEditor;

public class ResidentTalkTests
{
    static readonly DateTime Thursday = new DateTime(2026, 5, 14);
    static readonly DateTime Friday = new DateTime(2026, 5, 15);
    static WorldTime At(float hour, DateTime? date = null) => WorldTime.At(date ?? Thursday, hour, 36.800244, 10.1862, 1.0);

    [Test]
    public void EveryPersonaHasSixLinesInAllThreeLanguages()
    {
        foreach (var persona in ResidentTalkLogic.Personas)
        {
            Assert.IsTrue(Loc.Has(ResidentTalkLogic.SpeakerKey(persona)), persona + " speaker");
            for (int i = 0; i < ResidentTalkLogic.LinesPerPersona; i++)
            {
                string key = "talk." + persona + "." + i;
                Assert.IsTrue(Loc.Has(key), key);
                foreach (Language l in Enum.GetValues(typeof(Language)))
                    Assert.IsFalse(string.IsNullOrEmpty(Loc.Get(key, l)), key + " in " + l);
            }
        }
    }

    [Test]
    public void EveryPersonaAssetIsKnown()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Persona"))
        {
            var p = AssetDatabase.LoadAssetAtPath<Tunisia.AI.Persona>(AssetDatabase.GUIDToAssetPath(guid));
            Assert.IsTrue(ResidentTalkLogic.Knows(p.name), p.name + " has no talk lines");
        }
    }

    [Test]
    public void LinesFitTheMoment()
    {
        Assert.AreEqual("talk.morning", ResidentTalkLogic.LineKey("Commuter", At(8f), 0.1, 0.5));
        Assert.AreEqual("talk.night", ResidentTalkLogic.LineKey("Commuter", At(2f), 0.1, 0.5));
        Assert.AreEqual("talk.friday", ResidentTalkLogic.LineKey("Commuter", At(13f, Friday), 0.1, 0.5));
        Assert.AreEqual("talk.Commuter.3", ResidentTalkLogic.LineKey("Commuter", At(8f), 0.9, 0.5));
        // Tourists stick to their phrasebook.
        StringAssert.StartsWith("talk.Tourist.", ResidentTalkLogic.LineKey("Tourist", At(2f), 0.1, 0.99));
        // Strangers (an unknown persona) still say something sensible.
        Assert.IsTrue(Loc.Has(ResidentTalkLogic.LineKey("Nobody", At(14f), 0.9, 0.5)));
    }

    [Test]
    public void EveryPickIsAValidLine()
    {
        var seen = new HashSet<string>();
        var rng = new Random(3);
        for (int i = 0; i < 2000; i++)
        {
            string persona = ResidentTalkLogic.Personas[i % ResidentTalkLogic.Personas.Length];
            string key = ResidentTalkLogic.LineKey(persona, At((float)(rng.NextDouble() * 24.0)), rng.NextDouble(), rng.NextDouble());
            Assert.IsTrue(Loc.Has(key), key);
            seen.Add(key);
        }
        Assert.GreaterOrEqual(seen.Count, ResidentTalkLogic.Personas.Length * ResidentTalkLogic.LinesPerPersona, "every line gets said");
    }

    [Test]
    public void SociableIsAnAchievementWithText()
    {
        CollectionAssert.Contains(AchievementDefs.All, "sociable");
        Assert.IsTrue(Loc.Has(AchievementDefs.NameKey("sociable")));
        Assert.IsTrue(Loc.Has(AchievementDefs.DescKey("sociable")));
    }
}
