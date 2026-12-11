using NUnit.Framework;
using Tunisia.Vehicles;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Tests.EditMode
{
    public class CarBodyTests
    {
        [Test]
        public void SteeringIsResponsiveAtLowSpeedAndStableAtTopSpeed()
        {
            var root = new GameObject("car");
            try
            {
                var car = root.AddComponent<GTADriveableCar>();
                car.steerAngle = 36f;
                car.steerAngleAtMaxSpeed = 12f;
                car.maxLateralAcceleration = 10f;
                car.maxSpeed = 20f;

                Assert.AreEqual(36f, car.CalculateSteering(1f, 0f), 0.001f);
                float gripLimit = Mathf.Atan(car.maxLateralAcceleration * 2.75f / (20f * 20f)) * Mathf.Rad2Deg;
                Assert.AreEqual(gripLimit, car.CalculateSteering(1f, 20f), 0.001f);
                Assert.Greater(car.CalculateSteering(1f, 2f), car.CalculateSteering(1f, 20f));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void DriveableCarBuildsWheelCollidersFromItsVisualWheels()
        {
            var root = new GameObject("car");
            try
            {
                CarBodies.Build(root.transform, TrafficKind.TaxiJaune, CarBodies.TaxiYellow, _ => null);
                var car = root.AddComponent<GTADriveableCar>();

                Assert.AreEqual(4, root.GetComponentsInChildren<WheelCollider>(true).Length);
                Assert.AreEqual(2, car.frontWheels.Count);
                Assert.AreEqual(2, car.rearWheels.Count);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void KerbSurfaceRampsFromRoadHeightToSidewalkHeight()
        {
            Assert.AreEqual(0f, StreetMesher.CurbHeightAt(0f), 0.001f);
            Assert.AreEqual(StreetMesher.CurbH * 0.5f, StreetMesher.CurbHeightAt(StreetMesher.CurbW * 0.5f), 0.001f);
            Assert.AreEqual(StreetMesher.CurbH, StreetMesher.CurbHeightAt(StreetMesher.CurbW), 0.001f);
            Assert.AreEqual(StreetMesher.CurbH, StreetMesher.CurbHeightAt(StreetMesher.CurbW * 2f), 0.001f);
        }

        [Test]
        public void EveryShapeHasPaintGlassAndASensibleSize()
        {
            foreach (CarBodies.Shape s in System.Enum.GetValues(typeof(CarBodies.Shape)))
            {
                var m = CarBodies.BodyMesh(s);
                Assert.Greater(m.GetIndexCount(0), 0, s + " paint");
                Assert.Greater(m.GetIndexCount(1), 0, s + " glass");
                var size = m.bounds.size;
                if (s == CarBodies.Shape.Scooter)   // the wheels stick out past its body
                {
                    Assert.That(size.x, Is.InRange(0.4f, 0.8f), s + " width");
                    Assert.That(size.z, Is.InRange(1.2f, CarBodies.LengthOf(s)), s + " length");
                    continue;
                }
                Assert.AreEqual(CarBodies.LengthOf(s), size.z, 0.3f, s + " length matches LengthOf");
                bool bus = s == CarBodies.Shape.Bus;
                Assert.That(size.x, Is.InRange(bus ? 2.3f : 1.6f, bus ? 2.6f : 2.2f), s + " width");
                Assert.That(size.y, Is.InRange(1.1f, bus ? 3.1f : 2f), s + " height");
                Assert.Less(m.vertexCount, 6000, s + " is too heavy for traffic");
            }
        }

        [Test]
        public void RoadVehiclesIncludeSideMirrors()
        {
            foreach (var shape in new[] { CarBodies.Shape.Saloon, CarBodies.Shape.Taxi, CarBodies.Shape.Van, CarBodies.Shape.Pickup, CarBodies.Shape.Delivery })
                Assert.Greater(CarBodies.BodyMesh(shape).bounds.size.x, 1.9f, shape + " should include side mirrors");
        }

        [Test]
        public void DeliveryVehiclesUseNeutralPaint()
        {
            var root = new GameObject("delivery");
            try
            {
                Color? paint = null;
                TrafficManager.BuildBody(root.transform, TrafficKind.Delivery, new System.Random(5), color =>
                {
                    if (!paint.HasValue) paint = color;
                    return null;
                });

                Assert.IsTrue(paint.HasValue);
                float spread = Mathf.Max(paint.Value.r, paint.Value.g, paint.Value.b) - Mathf.Min(paint.Value.r, paint.Value.g, paint.Value.b);
                Assert.Less(spread, 0.25f);
            }
            finally { Object.DestroyImmediate(root); }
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
        public void OrdinaryCarsComeInFourShapesWhateverTheColour()
        {
            var seen = new System.Collections.Generic.HashSet<CarBodies.Shape>();
            for (int v = 0; v < 50; v++) seen.Add(CarBodies.ShapeFor(TrafficKind.Car, v));
            Assert.AreEqual(4, seen.Count);
            Assert.AreEqual(CarBodies.Shape.Bus, CarBodies.ShapeFor(TrafficKind.Bus, 3));
            Assert.AreEqual(CarBodies.Shape.Delivery, CarBodies.ShapeFor(TrafficKind.Delivery, 3));
        }

        [Test]
        public void TrafficBodiesVaryInShapeAndColour()
        {
            var rng = new System.Random(5);
            var shapes = new System.Collections.Generic.HashSet<CarBodies.Shape>();
            var colours = new System.Collections.Generic.HashSet<Color>();
            var root = new GameObject("cars");
            try
            {
                for (int i = 0; i < 40; i++)
                {
                    var car = new GameObject("c");
                    car.transform.SetParent(root.transform);
                    shapes.Add(TrafficManager.BuildBody(car.transform, TrafficKind.Car, rng, c => { colours.Add(c); return null; }));
                }
            }
            finally { Object.DestroyImmediate(root); }
            Assert.AreEqual(4, shapes.Count, "saloon, hatchback, city car and estate all appear");
            Assert.Greater(colours.Count, 12, "many paint colours (plus glass, trim, lights)");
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
