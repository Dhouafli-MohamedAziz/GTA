using System;
using NUnit.Framework;
using Tunisia.Core;
using Tunisia.Game.Interaction;

/// Passers-by who nod or wave: sensible odds for everyone, quieter at night, and words to say.
public class ReactionTests
{
    [Test]
    public void ChancesAreBoundedForEveryone()
    {
        foreach (var persona in ResidentTalkLogic.Personas)
            foreach (DayPhase phase in Enum.GetValues(typeof(DayPhase)))
            {
                float c = ReactionLogic.Chance(persona, phase);
                Assert.That(c, Is.InRange(0.05f, 0.8f), persona + " at " + phase);
                Assert.That(ReactionLogic.NodShare(persona), Is.InRange(0f, 1f));
            }
        Assert.That(ReactionLogic.Chance("Nobody", DayPhase.Morning), Is.InRange(0.05f, 0.8f));
    }

    [Test]
    public void NightIsQuieterThanDay()
    {
        foreach (var persona in ResidentTalkLogic.Personas)
            Assert.Less(ReactionLogic.Chance(persona, DayPhase.Night), ReactionLogic.Chance(persona, DayPhase.Morning), persona);
        Assert.Greater(ReactionLogic.Chance("Grandmother", DayPhase.Morning), ReactionLogic.Chance("Commuter", DayPhase.Morning), "elders greet more than people in a hurry");
    }

    [Test]
    public void GreetingsAreInAllThreeLanguages()
    {
        foreach (var key in ReactionLogic.HelloKeys)
        {
            Assert.IsTrue(Loc.Has(key), key);
            foreach (Language l in Enum.GetValues(typeof(Language)))
                Assert.IsFalse(string.IsNullOrEmpty(Loc.Get(key, l)), key + " in " + l);
        }
    }
}
