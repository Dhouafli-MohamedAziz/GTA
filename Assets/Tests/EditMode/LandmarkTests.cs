using NUnit.Framework;
using Tunisia.World.City;

namespace Tunisia.Tests.EditMode
{
    public class LandmarkTests
    {
        [Test]
        public void BourguibaStatueMatchesItsMappedPosition()
        {
            var expected = new UnityEngine.Vector2(-50.14f, -8.37f);
            Assert.That(UnityEngine.Vector2.Distance(TunisCityGenerator.BourguibaMemorialPosition, expected),
                Is.LessThan(1f), "The statue position should follow the Google Maps pin relative to the Clock Tower.");
        }
    }
}
