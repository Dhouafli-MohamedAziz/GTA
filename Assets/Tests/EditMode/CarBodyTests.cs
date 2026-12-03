using NUnit.Framework;
using Tunisia.Vehicles;
using UnityEngine;

namespace Tunisia.Tests.EditMode
{
    public class CarBodyTests
    {
        [Test]
        public void EveryShapeHasPaintGlassAndASensibleSize()
        {
            foreach (CarBodies.Shape s in System.Enum.GetValues(typeof(CarBodies.Shape)))
            {
                var m = CarBodies.BodyMesh(s);
                Assert.Greater(m.GetIndexCount(0), 0, s + " paint");
                Assert.Greater(m.GetIndexCount(1), 0, s + " glass");
                var size = m.bounds.size;
                Assert.That(size.x, Is.InRange(1.6f, 1.9f), s + " width");
                Assert.That(size.z, Is.InRange(4f, 5.4f), s + " length");
                Assert.That(size.y, Is.InRange(1.1f, 2f), s + " height");
                Assert.Less(m.vertexCount, 6000, s + " is too heavy for traffic");
            }
        }

        [Test]
        public void ShapesFollowTheKind()
        {
            Assert.AreEqual(CarBodies.Shape.Taxi, CarBodies.ShapeOf(TrafficKind.TaxiJaune, CarBodies.TaxiYellow));
            Assert.AreEqual(CarBodies.Shape.Van, CarBodies.ShapeOf(TrafficKind.Louage, CarBodies.LouageWhite));
            Assert.AreEqual(CarBodies.Shape.Pickup, CarBodies.ShapeOf(TrafficKind.Pickup, Color.blue));
            var a = CarBodies.ShapeOf(TrafficKind.Car, Color.red);
            Assert.That(a == CarBodies.Shape.Saloon || a == CarBodies.Shape.Hatchback);
            Assert.AreEqual(a, CarBodies.ShapeOf(TrafficKind.Car, Color.red));   // stable per colour
        }

        [Test]
        public void BuildMakesABodyAndFourWheelsOnTheGround()
        {
            var root = new GameObject("car");
            try
            {
                CarBodies.Build(root.transform, TrafficKind.Car, Color.gray, c => null);
                int wheels = 0, front = 0;
                foreach (Transform t in root.transform)
                {
                    if (t.name != "Wheel") continue;
                    wheels++;
                    if (t.localPosition.z > 0f) front++;
                    Assert.AreEqual(CarBodies.WheelRadius, t.localPosition.y, 1e-4f);   // touches the ground
                }
                Assert.AreEqual(4, wheels);
                Assert.AreEqual(2, front);
                Assert.IsNotNull(root.transform.Find("Body").GetComponent<MeshFilter>().sharedMesh);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
