using NUnit.Framework;
using Tunisia.AI;
using UnityEngine.AI;

namespace Tunisia.Tests.EditMode
{
    public class PedestrianNavTests
    {
        [Test]
        public void ZebraCrossingsAreCheaperThanTheOpenRoad()
        {
            int road = NavMesh.GetAreaFromName("Road"), crossing = NavMesh.GetAreaFromName("Crossing");
            Assert.AreEqual(3, road);
            Assert.AreEqual(4, crossing);
            Assert.Less(NavMesh.GetAreaCost(crossing), 2f);
            Assert.GreaterOrEqual(NavMesh.GetAreaCost(road), NavMesh.GetAreaCost(crossing) * 6f);
            Assert.AreEqual(1 << 0, CityResident.PavementMask, "strolls end on the pavement");
        }

        [Test]
        public void TheBakedNavMeshHasCrossings()
        {
            var tri = NavMesh.CalculateTriangulation();
            if (tri.areas == null || tri.areas.Length == 0)
                Assert.Ignore("No pedestrian NavMesh loaded (rebuild the city after cloning).");
            int crossings = 0, road = 0;
            foreach (int a in tri.areas) { if (a == 4) crossings++; else if (a == 3) road++; }
            Assert.Greater(road, 0, "asphalt is baked as Road");
            Assert.Greater(crossings, 100, "zebra crossings are baked as Crossing");
        }
    }
}
