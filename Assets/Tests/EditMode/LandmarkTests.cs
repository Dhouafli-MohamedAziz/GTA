using NUnit.Framework;
using Tunisia.World.City;

namespace Tunisia.Tests.EditMode
{
    public class LandmarkTests
    {
        [Test]
        public void BourguibaStatueStandsOnTheClockIslandInFrontOfTheClock()
        {
            // The fountain basin has a 16.8 m radius and the roundabout carriageway starts at ~25.5 m.
            // The pedestal is 4.9 m deep, so its centre must leave 2.45 m clear on both sides.
            const float basin = 16.8f, carriageway = 25.5f, halfDepth = 2.45f;
            Assert.Greater(TunisCityGenerator.MemorialRadius - halfDepth, basin, "statue sits in the fountain");
            Assert.Less(TunisCityGenerator.MemorialRadius + halfDepth, carriageway, "statue sits on the road");
        }
    }
}
