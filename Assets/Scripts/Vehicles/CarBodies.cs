using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.Vehicles
{
    /// Low-poly car bodies generated in code: a lofted lower body with wheel arches, glass, wing mirrors,
    /// panel details, bumpers, lights and round wheels. Shapes include the saloon, hatchback,
    /// small city car and estate for ordinary cars, the taxi jaune with its roof sign, the white
    /// louage van with its coloured band, the Peugeot 404 bâchée with its canvas cover, a delivery
    /// van, the green-and-white city bus and a mobylette (parked; it has no rider). Used by traffic at runtime, by
    /// street events and the AHLA cheat, and by the editor for the player's taxi.
    public static class CarBodies
    {
        public static readonly Color TaxiYellow = new Color(0.98f, 0.78f, 0.05f);
        public static readonly Color LouageWhite = new Color(0.95f, 0.95f, 0.93f);
        public static readonly Color Glass = new Color(0.12f, 0.15f, 0.18f);
        public static readonly Color Tyre = new Color(0.07f, 0.07f, 0.07f);
        public static readonly Color Trim = new Color(0.16f, 0.16f, 0.17f);
        public static readonly Color Rim = new Color(0.62f, 0.63f, 0.65f);
        public static readonly Color HeadLight = new Color(0.98f, 0.96f, 0.86f);
        public static readonly Color TailLight = new Color(0.7f, 0.06f, 0.05f);
        public static readonly Color Plate = new Color(0.08f, 0.08f, 0.09f);   // Tunisian plates: white on black
        public static readonly Color Canvas = new Color(0.36f, 0.38f, 0.27f);
        public static readonly Color LouageBand = new Color(0.75f, 0.1f, 0.1f);
        /// Louage bands by service: red between governorates, blue within one, yellow rural.
        public static readonly Color[] LouageBands = { new Color(0.75f, 0.1f, 0.1f), new Color(0.12f, 0.3f, 0.65f), new Color(0.9f, 0.72f, 0.1f) };
        public static readonly Color BusWhite = new Color(0.93f, 0.94f, 0.92f);
        public static readonly Color BusGreen = new Color(0.1f, 0.48f, 0.3f);

        public const float WheelRadius = 0.31f;

        public static float LengthOf(TrafficKind kind) =>
            kind == TrafficKind.Louage ? 5.2f : kind == TrafficKind.Bus ? 11f : kind == TrafficKind.Delivery ? 4.4f : 4.3f;

        public static float LengthOf(Shape shape)
        {
            switch (shape)
            {
                case Shape.Van: return 5.2f;
                case Shape.Bus: return 11f;
                case Shape.CityCar: return 3.8f;
                case Shape.Estate: return 4.5f;
                case Shape.Delivery: return 4.4f;
                case Shape.Scooter: return 1.85f;
                default: return 4.3f;
            }
        }

        /// The shape a car of this kind and colour gets (ordinary cars: saloon or hatchback by colour).
        public enum Shape { Saloon, Hatchback, Taxi, Van, Pickup, CityCar, Estate, Delivery, Bus, Scooter }

        static readonly Shape[] OrdinaryShapes = { Shape.Saloon, Shape.Saloon, Shape.Hatchback, Shape.Hatchback, Shape.CityCar, Shape.CityCar, Shape.Estate };

        /// The shape for a kind; ordinary cars take one of their four shapes from variant.
        public static Shape ShapeFor(TrafficKind kind, int variant)
        {
            switch (kind)
            {
                case TrafficKind.TaxiJaune: return Shape.Taxi;
                case TrafficKind.Louage: return Shape.Van;
                case TrafficKind.Pickup: return Shape.Pickup;
                case TrafficKind.Delivery: return Shape.Delivery;
                case TrafficKind.Bus: return Shape.Bus;
                default: return OrdinaryShapes[((variant % OrdinaryShapes.Length) + OrdinaryShapes.Length) % OrdinaryShapes.Length];
            }
        }

        public static Shape ShapeOf(TrafficKind kind, Color body)
        {
            switch (kind)
            {
                case TrafficKind.TaxiJaune: return Shape.Taxi;
                case TrafficKind.Louage: return Shape.Van;
                case TrafficKind.Pickup: return Shape.Pickup;
                case TrafficKind.Delivery: return Shape.Delivery;
                case TrafficKind.Bus: return Shape.Bus;
                default: return ((int)(body.r * 97f + body.g * 61f + body.b * 29f) & 1) == 0 ? Shape.Saloon : Shape.Hatchback;
            }
        }

        // Material slots of the body mesh, in submesh order.
        enum Slot { Paint, Glass, Trim, HeadLight, TailLight, Plate, Extra, Sign, PanelSeam }

        static readonly Dictionary<Shape, Mesh> bodies = new Dictionary<Shape, Mesh>();
        static Mesh wheel;

        /// Builds the body under parent (no colliders): a "Body" mesh and four "Wheel" pivots, each
        /// spinning about its local X. material maps a colour to a material.
        public static void Build(Transform parent, TrafficKind kind, Color body, Func<Color, Material> material)
            => Build(parent, ShapeOf(kind, body), body, material);

        /// Builds a given shape. extra overrides the second colour (the louage band, the bus livery).
        public static void Build(Transform parent, Shape shape, Color body, Func<Color, Material> material, Color? extra = null, bool roofRack = false)
        {
            float len = LengthOf(shape);

            var go = new GameObject("Body");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = BodyMesh(shape);
            var mr = go.AddComponent<MeshRenderer>();
            Color second = extra ?? (shape == Shape.Van ? LouageBand : shape == Shape.Pickup ? Canvas : shape == Shape.Bus ? BusGreen : body);
            mr.sharedMaterials = new[]
            {
                material(body), material(Glass), material(Trim), material(HeadLight), material(TailLight),
                material(Plate), material(second), material(Color.white), material(Color.Lerp(body, Trim, 0.4f)),
            };

            if (roofRack && (shape == Shape.Van || shape == Shape.Estate || shape == Shape.Saloon))
            {
                // Luggage on the roof: a rack with a tarpaulin bundle, louage style.
                var rack = new GameObject("RoofRack");
                rack.transform.SetParent(parent, false);
                rack.AddComponent<MeshFilter>().sharedMesh = RackMesh(shape == Shape.Van ? 2.12f : 1.48f, shape == Shape.Van ? 1.6f : 1.0f);
                rack.AddComponent<MeshRenderer>().sharedMaterials = new[] { material(Trim), material(Canvas) };
            }

            var wheelMesh = WheelMesh();
            var wheelMats = new[] { material(Tyre), material(Rim) };
            float axle = len * 0.32f, track = 0.76f, scale = 1f;
            float[] xs;
            switch (shape)
            {
                case Shape.Van: track = 0.8f; break;
                case Shape.Bus: track = 1.02f; axle = 3.4f; scale = 1.3f; break;
                case Shape.CityCar: track = 0.72f; break;
                case Shape.Scooter: axle = 0.62f; scale = 0.7f; break;
            }
            xs = shape == Shape.Scooter ? new[] { 0f } : new[] { -track, track };
            foreach (var x in xs)
                foreach (var z in new[] { -axle, axle })
                {
                    var w = new GameObject("Wheel");
                    w.transform.SetParent(parent, false);
                    w.transform.localPosition = new Vector3(x, WheelRadius * scale, z);
                    var mesh = new GameObject("Tyre");
                    mesh.transform.SetParent(w.transform, false);
                    mesh.transform.localScale = new Vector3(shape == Shape.Scooter ? 0.6f : scale, scale, scale);
                    if (x < 0f) mesh.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // rim faces out
                    mesh.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
                    mesh.AddComponent<MeshRenderer>().sharedMaterials = wheelMats;
                }
        }

        static readonly Dictionary<int, Mesh> racks = new Dictionary<int, Mesh>();

        static Mesh RackMesh(float y, float length)
        {
            int key = Mathf.RoundToInt(y * 100f) * 1000 + Mathf.RoundToInt(length * 100f);
            if (racks.TryGetValue(key, out var m) && m != null) return m;
            var b = new MeshBuild(2);
            foreach (float x in new[] { -0.55f, 0.55f }) BoxI(b, 0, new Vector3(x, y + 0.06f, 0f), new Vector3(0.04f, 0.04f, length));
            foreach (float z in new[] { -length * 0.4f, 0f, length * 0.4f }) BoxI(b, 0, new Vector3(0f, y + 0.06f, z), new Vector3(1.14f, 0.03f, 0.04f));
            BoxI(b, 1, new Vector3(0.05f, y + 0.24f, -length * 0.08f), new Vector3(0.9f, 0.3f, length * 0.7f));
            m = b.ToMesh("RoofRack");
            racks[key] = m;
            return m;
        }

        // ------------------------------------------------------------ body

        /// The (cached) body mesh of a shape.
        public static Mesh BodyMesh(Shape shape)
        {
            if (bodies.TryGetValue(shape, out var m) && m != null) return m;
            var b = new MeshBuild(9);
            switch (shape)
            {
                case Shape.Van: Van(b); break;
                case Shape.Pickup: Pickup(b); break;
                case Shape.Delivery: Delivery(b); break;
                case Shape.Bus: Bus(b); break;
                case Shape.Scooter: Scooter(b); break;
                default: Car(b, shape); break;
            }
            m = b.ToMesh("CarBody_" + shape);
            bodies[shape] = m;
            return m;
        }

        /// Profile of the lower body along its length: top (hood, waist, boot), half width, bottom.
        delegate void Profile(float z, out float top, out float halfWidth, out float bottom);

        static void Car(MeshBuild b, Shape shape)
        {
            float len = LengthOf(shape), h = len * 0.5f, axle = len * 0.32f;
            bool estate = shape == Shape.Estate;
            bool hatch = shape == Shape.Hatchback || shape == Shape.CityCar || estate;
            bool small = shape == Shape.CityCar;
            float waist = small ? 0.9f : 0.93f;
            LowerBody(b, len, axle, (float z, out float top, out float w, out float bot) =>
            {
                float front = Mathf.InverseLerp(0.75f, h, z);       // the hood falls toward the nose
                float rear = Mathf.InverseLerp(-1.2f, -h, z);       // the boot lid
                top = z > 0.75f ? Mathf.Lerp(waist - 0.04f, 0.78f, front * front) : z < -1.2f ? Mathf.Lerp(waist, hatch ? 0.84f : 0.88f, rear) : waist;
                w = Mathf.Lerp(0.86f, 0.78f, Mathf.Pow(Mathf.InverseLerp(h - 0.45f, h, Mathf.Abs(z)), 2f));
                bot = Arch(z, axle, 0.3f);
                if (Mathf.Abs(z) > h - 0.12f) bot = 0.4f;
            });
            // Greenhouse: bottom from the A-pillar base to the C-pillar base, roof shorter.
            float zA = small ? 0.62f : 0.72f, zC = hatch ? -h + 0.18f : -1.18f;
            float rA = small ? -0.05f : 0.02f, rC = estate ? -h + 0.3f : hatch ? -h + 0.42f : -0.72f;
            Greenhouse(b, waist - 0.01f, small ? 1.47f : 1.42f, zC, zA, rC, rA, small ? 0.76f : 0.8f, small ? 0.64f : 0.66f);
            SideHardware(b, small ? 0.76f : 0.82f, 1.15f, zA - 0.08f, 0.9f, 0.16f, -0.72f);
            EndDetails(b, h, 0.62f, 0.7f, 0.8f, 0.46f, hatch ? 0.84f : 0.88f);
            if (shape == Shape.Taxi)
                Box(b, Slot.Sign, new Vector3(0f, 1.42f + 0.09f, (rC + rA) * 0.5f), new Vector3(0.52f, 0.18f, 0.24f));
        }

        static void Van(MeshBuild b)
        {
            const float len = 5.2f, h = len * 0.5f, axle = len * 0.32f;
            LowerBody(b, len, axle, (float z, out float top, out float w, out float bot) =>
            {
                float nose = Mathf.InverseLerp(1.9f, h, z);
                top = Mathf.Lerp(1.05f, 0.92f, nose * nose);
                w = Mathf.Lerp(0.9f, 0.82f, Mathf.Pow(Mathf.InverseLerp(h - 0.35f, h, Mathf.Abs(z)), 2f));
                bot = Arch(z, axle, 0.32f);
                if (Mathf.Abs(z) > h - 0.12f) bot = 0.42f;
            });
            Greenhouse(b, 1.04f, 2.08f, -h + 0.08f, 1.88f, -h + 0.12f, 1.12f, 0.88f, 0.82f);
            // The louage band along both sides, under the windows.
            foreach (float s in new[] { -1f, 1f })
                b.Quad(Slot.Extra, new Vector3(s * 0.905f, 0.84f, -h + 0.15f), new Vector3(s * 0.905f, 0.84f, h - 0.4f),
                       new Vector3(s * 0.905f, 0.98f, h - 0.4f), new Vector3(s * 0.905f, 0.98f, -h + 0.15f), new Vector3(s, 0f, 0f));
            SideHardware(b, 0.88f, 1.58f, 1.66f, 1.08f, 0.35f, -0.8f);
            EndDetails(b, h, 0.7f, 0.72f, 0.84f, 0.5f, 1.0f);
        }

        /// A Partner/Berlingo-style delivery van: short bonnet, glazed cab, tall painted load box.
        static void Delivery(MeshBuild b)
        {
            const float len = 4.4f, h = len * 0.5f, axle = len * 0.32f;
            LowerBody(b, len, axle, (float z, out float top, out float w, out float bot) =>
            {
                float front = Mathf.InverseLerp(1.15f, h, z);
                top = z > 1.15f ? Mathf.Lerp(1.0f, 0.84f, front * front) : 1.0f;
                w = Mathf.Lerp(0.86f, 0.8f, Mathf.Pow(Mathf.InverseLerp(h - 0.4f, h, Mathf.Abs(z)), 2f));
                bot = Arch(z, axle, 0.32f);
                if (Mathf.Abs(z) > h - 0.12f) bot = 0.4f;
            });
            Greenhouse(b, 0.99f, 1.8f, 0.2f, 1.15f, 0.25f, 0.55f, 0.82f, 0.76f);
            Box(b, Slot.Paint, new Vector3(0f, 1.4f, -0.98f), new Vector3(1.64f, 0.82f, 2.36f));
            SideHardware(b, 0.82f, 1.5f, 1.02f, 1.32f, 0.55f);
            foreach (float s in new[] { -1f, 1f })
            {
                Box(b, Slot.PanelSeam, new Vector3(s * 0.826f, 1.4f, -1.25f), new Vector3(0.01f, 0.62f, 0.01f));
                Box(b, Slot.Trim, new Vector3(s * 0.833f, 1.34f, -0.95f), new Vector3(0.014f, 0.03f, 0.08f));
            }
            Box(b, Slot.PanelSeam, new Vector3(0f, 1.4f, -2.17f), new Vector3(0.01f, 0.65f, 0.012f));
            foreach (float x in new[] { -0.14f, 0.14f })
                Box(b, Slot.Trim, new Vector3(x, 1.35f, -2.18f), new Vector3(0.05f, 0.08f, 0.015f));
            EndDetails(b, h, 0.7f, 0.7f, 0.84f, 0.48f, 1.0f);
        }

        /// The city bus: long flat box, a continuous band of windows, a green livery stripe and a
        /// destination board over the windscreen.
        static void Bus(MeshBuild b)
        {
            const float len = 11f, h = len * 0.5f, axle = 3.4f;
            LowerBody(b, len, axle, (float z, out float top, out float w, out float bot) =>
            {
                top = 1.2f;
                w = Mathf.Lerp(1.24f, 1.16f, Mathf.Pow(Mathf.InverseLerp(h - 0.25f, h, Mathf.Abs(z)), 2f));
                bot = Arch(z, axle, 0.36f);
                if (Mathf.Abs(z) > h - 0.12f) bot = 0.4f;
            });
            Greenhouse(b, 1.19f, 2.95f, -h + 0.1f, h - 0.05f, -h + 0.12f, h - 0.15f, 1.22f, 1.2f);
            foreach (float s in new[] { -1f, 1f })
                b.Quad(Slot.Extra, new Vector3(s * 1.245f, 0.62f, -h + 0.2f), new Vector3(s * 1.245f, 0.62f, h - 0.2f),
                       new Vector3(s * 1.245f, 0.95f, h - 0.2f), new Vector3(s * 1.245f, 0.95f, -h + 0.2f), new Vector3(s, 0f, 0f));
            Box(b, Slot.Extra, new Vector3(0f, 2.98f, 0f), new Vector3(2.38f, 0.06f, len - 0.4f));
            Box(b, Slot.Sign, new Vector3(0f, 2.68f, h - 0.02f), new Vector3(1.6f, 0.26f, 0.06f));
            EndDetails(b, h, 0.62f, 0.95f, 1.2f, 0.5f, 1.2f);
        }

        /// A mobylette / scooter, parked: floorboard, leg shield, seat, handlebars.
        static void Scooter(MeshBuild b)
        {
            Box(b, Slot.Paint, new Vector3(0f, 0.36f, 0f), new Vector3(0.3f, 0.08f, 0.85f));
            Box(b, Slot.Paint, new Vector3(0f, 0.72f, 0.42f), new Vector3(0.42f, 0.66f, 0.08f));
            Box(b, Slot.Paint, new Vector3(0f, 0.6f, -0.42f), new Vector3(0.36f, 0.32f, 0.72f));
            Box(b, Slot.Trim, new Vector3(0f, 0.81f, -0.38f), new Vector3(0.27f, 0.1f, 0.6f));
            Box(b, Slot.Trim, new Vector3(0f, 0.75f, 0.55f), new Vector3(0.05f, 0.7f, 0.05f));
            Box(b, Slot.Trim, new Vector3(0f, 1.1f, 0.55f), new Vector3(0.62f, 0.04f, 0.04f));
            Box(b, Slot.Glass, new Vector3(0f, 1.2f, 0.52f), new Vector3(0.36f, 0.16f, 0.02f));
            Box(b, Slot.HeadLight, new Vector3(0f, 0.98f, 0.6f), new Vector3(0.13f, 0.1f, 0.04f));
            Box(b, Slot.TailLight, new Vector3(0f, 0.6f, -0.8f), new Vector3(0.12f, 0.06f, 0.03f));
        }

        static void Pickup(MeshBuild b)
        {
            const float len = 4.3f, h = len * 0.5f, axle = len * 0.32f;
            LowerBody(b, len, axle, (float z, out float top, out float w, out float bot) =>
            {
                float front = Mathf.InverseLerp(0.95f, h, z);
                top = z > 0.95f ? Mathf.Lerp(0.95f, 0.82f, front * front) : 0.95f;
                w = Mathf.Lerp(0.84f, 0.78f, Mathf.Pow(Mathf.InverseLerp(h - 0.4f, h, Mathf.Abs(z)), 2f));
                bot = Arch(z, axle, 0.32f);
                if (Mathf.Abs(z) > h - 0.12f) bot = 0.4f;
            });
            Greenhouse(b, 0.94f, 1.58f, -0.15f, 0.95f, -0.05f, 0.55f, 0.8f, 0.7f);
            SideHardware(b, 0.8f, 1.24f, 0.82f, 0.9f, 0.18f, -0.55f);
            // The bâche: a canvas hood over the load bed, rounded at the top.
            Box(b, Slot.Extra, new Vector3(0f, 1.25f, -1.2f), new Vector3(1.62f, 0.6f, 1.85f));
            Box(b, Slot.Extra, new Vector3(0f, 1.58f, -1.2f), new Vector3(1.4f, 0.08f, 1.8f));
            EndDetails(b, h, 0.64f, 0.72f, 0.8f, 0.46f, 0.95f);
        }

        /// Bottom of the body: raised over the wheels (the arches), low elsewhere.
        static float Arch(float z, float axle, float low)
        {
            float d = Mathf.Min(Mathf.Abs(z - axle), Mathf.Abs(z + axle));
            const float r = WheelRadius + 0.12f;
            if (d >= r) return low;
            float y = Mathf.Sqrt(r * r - d * d);                    // round arch
            return Mathf.Max(low, WheelRadius + y * 0.92f);
        }

        /// Lofts the lower body between stations, with chamfered sections and end caps.
        static void LowerBody(MeshBuild b, float len, float axle, Profile profile)
        {
            float h = len * 0.5f;
            var zs = new List<float> { -h, -h + 0.06f, -h + 0.14f };
            for (float z = -h + 0.3f; z < h - 0.3f; z += 0.25f) zs.Add(z);
            foreach (float a in new[] { -axle, axle })
                for (int i = -6; i <= 6; i++) zs.Add(a + i * (WheelRadius + 0.12f) / 6f);
            zs.Add(h - 0.14f); zs.Add(h - 0.06f); zs.Add(h);
            zs.Sort();
            for (int i = zs.Count - 1; i > 0; i--) if (zs[i] - zs[i - 1] < 0.02f) zs.RemoveAt(i);

            Vector3[] Section(float z)
            {
                profile(z, out float t, out float w, out float bot);
                float r = 0.07f, r2 = Mathf.Min(0.12f, (t - bot) * 0.3f);
                return new[]
                {
                    new Vector3(-w + r, bot, z), new Vector3(w - r, bot, z), new Vector3(w, bot + r, z), new Vector3(w, t - r2, z),
                    new Vector3(w - r2 * 0.7f, t, z), new Vector3(-w + r2 * 0.7f, t, z), new Vector3(-w, t - r2, z), new Vector3(-w, bot + r, z),
                };
            }
            var prev = Section(zs[0]);
            b.Cap(Slot.Paint, prev, Vector3.back);
            for (int s = 1; s < zs.Count; s++)
            {
                var cur = Section(zs[s]);
                float yc = (prev[0].y + prev[4].y) * 0.5f;
                for (int k = 0; k < 8; k++)
                {
                    int k1 = (k + 1) % 8;
                    Vector3 mid = (prev[k] + prev[k1] + cur[k] + cur[k1]) * 0.25f;
                    var outward = new Vector3(mid.x, mid.y - yc, 0f);
                    if (k == 0) outward = Vector3.down;
                    if (k == 4) outward = Vector3.up;
                    b.Quad(k == 0 ? Slot.Trim : Slot.Paint, prev[k], prev[k1], cur[k1], cur[k], outward);
                }
                prev = cur;
            }
            b.Cap(Slot.Paint, prev, Vector3.forward);
        }

        /// The glass cabin: a frustum from the waist to the roof, sloped windscreen and rear window,
        /// slightly tucked-in sides, a painted roof and B-pillars.
        static void Greenhouse(MeshBuild b, float y0, float y1, float zRear, float zFront, float roofRear, float roofFront, float w0, float w1)
        {
            Vector3 A(float x, float z) => new Vector3(x, y0, z);
            Vector3 R(float x, float z) => new Vector3(x, y1, z);
            // Sides (glass).
            foreach (float s in new[] { -1f, 1f })
                b.Quad(Slot.Glass, A(s * w0, zRear), A(s * w0, zFront), R(s * w1, roofFront), R(s * w1, roofRear), new Vector3(s, 0.2f, 0f));
            // Windscreen and rear window (glass).
            b.Quad(Slot.Glass, A(-w0, zFront), A(w0, zFront), R(w1, roofFront), R(-w1, roofFront), new Vector3(0f, 0.5f, 1f));
            b.Quad(Slot.Glass, A(-w0, zRear), A(w0, zRear), R(w1, roofRear), R(-w1, roofRear), new Vector3(0f, 0.5f, -1f));
            // Roof (paint), a touch proud of the glass.
            float t = 0.035f;
            var r0 = R(-w1 - 0.01f, roofRear - 0.02f); var r1 = R(w1 + 0.01f, roofRear - 0.02f);
            var r2 = R(w1 + 0.01f, roofFront + 0.02f); var r3 = R(-w1 - 0.01f, roofFront + 0.02f);
            Vector3 up = Vector3.up * t;
            b.Quad(Slot.Paint, r0 + up, r1 + up, r2 + up, r3 + up, Vector3.up);
            b.Quad(Slot.Paint, r0, r1, r1 + up, r0 + up, Vector3.back);
            b.Quad(Slot.Paint, r3, r2, r2 + up, r3 + up, Vector3.forward);
            b.Quad(Slot.Paint, r0, r3, r3 + up, r0 + up, Vector3.left);
            b.Quad(Slot.Paint, r1, r2, r2 + up, r1 + up, Vector3.right);
            // Pillars (paint strips over the glass): A, B, C on both sides.
            foreach (float s in new[] { -1f, 1f })
            {
                Pillar(b, s, A(s * w0, zFront), R(s * w1, roofFront), -0.07f);
                Pillar(b, s, A(s * w0, zRear), R(s * w1, roofRear), 0.07f);
                float zb = (zRear + zFront) * 0.5f + 0.05f, zr = (roofRear + roofFront) * 0.5f + 0.05f;
                Pillar(b, s, A(s * w0, zb + 0.05f), R(s * w1, zr + 0.05f), -0.1f);
            }
        }

        static void Pillar(MeshBuild b, float side, Vector3 bottom, Vector3 top, float width)
        {
            Vector3 o = new Vector3(side * 0.008f, 0f, 0f), dz = new Vector3(0f, 0f, width);
            b.Quad(Slot.Paint, bottom + o, bottom + o + dz, top + o + dz, top + o, new Vector3(side, 0.2f, 0f));
        }

        /// Bumpers, lights and plates on the nose and tail.
        static void EndDetails(MeshBuild b, float h, float lightY, float lightX, float bodyHalf, float bumperTop, float tailTop)
        {
            const float o = 0.012f;
            float front = h + o;
            b.Quad(Slot.Trim, new Vector3(-0.3f, 0.48f, front), new Vector3(0.3f, 0.48f, front),
                   new Vector3(0.3f, 0.65f, front), new Vector3(-0.3f, 0.65f, front), Vector3.forward);
            // Bumpers: dark bands across both ends.
            foreach (float s in new[] { -1f, 1f })
            {
                float z = s * (h + o);
                b.Quad(Slot.Trim, new Vector3(-bodyHalf + 0.06f, 0.38f, z), new Vector3(bodyHalf - 0.06f, 0.38f, z),
                       new Vector3(bodyHalf - 0.06f, bumperTop, z), new Vector3(-bodyHalf + 0.06f, bumperTop, z), new Vector3(0f, 0f, s));
                // Plate (white on black in Tunisia: the black panel reads at a distance).
                b.Quad(Slot.Plate, new Vector3(-0.26f, 0.41f, z + s * o), new Vector3(0.26f, 0.41f, z + s * o),
                       new Vector3(0.26f, 0.52f, z + s * o), new Vector3(-0.26f, 0.52f, z + s * o), new Vector3(0f, 0f, s));
            }
            // Head lights at the front (+Z), tail lights at the back.
            foreach (float x in new[] { -lightX, lightX })
            {
                float zf = h + o, zr = -h - o;
                b.Quad(Slot.HeadLight, new Vector3(x - 0.13f, lightY - 0.06f, zf), new Vector3(x + 0.13f, lightY - 0.06f, zf),
                       new Vector3(x + 0.13f, lightY + 0.06f, zf), new Vector3(x - 0.13f, lightY + 0.06f, zf), Vector3.forward);
                float ty = Mathf.Min(tailTop - 0.12f, lightY + 0.06f);
                b.Quad(Slot.TailLight, new Vector3(x - 0.12f, ty - 0.07f, zr), new Vector3(x + 0.12f, ty - 0.07f, zr),
                       new Vector3(x + 0.12f, ty + 0.07f, zr), new Vector3(x - 0.12f, ty + 0.07f, zr), Vector3.back);
            }
        }

        static void SideHardware(MeshBuild b, float halfWidth, float mirrorY, float mirrorZ, float handleY, params float[] handleZs)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Box(b, Slot.Trim, new Vector3(side * (halfWidth + 0.05f), mirrorY, mirrorZ), new Vector3(0.09f, 0.025f, 0.035f));
                Box(b, Slot.Paint, new Vector3(side * (halfWidth + 0.14f), mirrorY + 0.015f, mirrorZ + 0.025f), new Vector3(0.12f, 0.1f, 0.14f));
                foreach (float z in handleZs)
                    Box(b, Slot.Trim, new Vector3(side * (halfWidth + 0.01f), handleY, z), new Vector3(0.02f, 0.035f, 0.12f));
            }
        }

        static void Box(MeshBuild b, Slot slot, Vector3 c, Vector3 size) => BoxI(b, (int)slot, c, size);

        static void BoxI(MeshBuild b, int slot, Vector3 c, Vector3 size)
        {
            Vector3 e = size * 0.5f;
            Vector3 P(float x, float y, float z) => c + new Vector3(x * e.x, y * e.y, z * e.z);
            b.Quad(slot, P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), Vector3.up);
            b.Quad(slot, P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), Vector3.back);
            b.Quad(slot, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), Vector3.forward);
            b.Quad(slot, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), Vector3.left);
            b.Quad(slot, P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), Vector3.right);
        }

        // ------------------------------------------------------------ wheel

        /// A wheel around the X axis, rim on the +X face: tyre (submesh 0) and rim/hub (submesh 1).
        public static Mesh WheelMesh()
        {
            if (wheel != null) return wheel;
            var b = new MeshBuild(2);
            const int seg = 18;
            const float hw = 0.105f, r = WheelRadius, rimR = 0.2f, hubR = 0.07f;
            Vector3 P(float x, float radius, float a) => new Vector3(x, Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg, am = (a0 + a1) * 0.5f;
                var outward = new Vector3(0f, Mathf.Cos(am), Mathf.Sin(am));
                // Tread with rounded shoulders.
                b.Quad(0, P(-hw * 0.8f, r, a0), P(hw * 0.8f, r, a0), P(hw * 0.8f, r, a1), P(-hw * 0.8f, r, a1), outward);
                b.Quad(0, P(hw * 0.8f, r, a0), P(hw, r - 0.03f, a0), P(hw, r - 0.03f, a1), P(hw * 0.8f, r, a1), outward + Vector3.right);
                b.Quad(0, P(-hw * 0.8f, r, a0), P(-hw, r - 0.03f, a0), P(-hw, r - 0.03f, a1), P(-hw * 0.8f, r, a1), outward + Vector3.left);
                // Sidewalls.
                b.Quad(0, P(hw, r - 0.03f, a0), P(hw, rimR, a0), P(hw, rimR, a1), P(hw, r - 0.03f, a1), Vector3.right);
                b.Quad(0, P(-hw, r - 0.03f, a0), P(-hw, rimR, a0), P(-hw, rimR, a1), P(-hw, r - 0.03f, a1), Vector3.left);
                // Rim: a shallow dish with a raised hub (the outer face).
                b.Quad(1, P(hw - 0.01f, rimR, a0), P(hw - 0.04f, hubR, a0), P(hw - 0.04f, hubR, a1), P(hw - 0.01f, rimR, a1), Vector3.right);
                b.Tri(1, new Vector3(hw, 0f, 0f), P(hw - 0.04f, hubR, a0), P(hw - 0.04f, hubR, a1), Vector3.right);
                // Inner face (dark).
                b.Quad(0, P(-hw, rimR, a0), P(-hw, 0f, a0), P(-hw, 0f, a1), P(-hw, rimR, a1), Vector3.left);
            }
            wheel = b.ToMesh("CarWheel");
            return wheel;
        }

        // ------------------------------------------------------------ mesh helper

        /// Flat-shaded triangle soup with one submesh per material slot; every face is turned to
        /// point along the given outward hint, so winding never has to be worked out by hand.
        sealed class MeshBuild
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<int>[] subs;

            public MeshBuild(int submeshes)
            {
                subs = new List<int>[submeshes];
                for (int i = 0; i < submeshes; i++) subs[i] = new List<int>();
            }

            public void Tri(Slot s, Vector3 a, Vector3 b, Vector3 c, Vector3 outward) => Tri((int)s, a, b, c, outward);

            public void Tri(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                Vector3 nn = Vector3.Cross(b - a, c - a);
                if (nn.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(nn, outward) < 0f) { var t = b; b = c; c = t; nn = -nn; }
                nn.Normalize();
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(nn); n.Add(nn); n.Add(nn);
                subs[s].Add(i); subs[s].Add(i + 1); subs[s].Add(i + 2);
            }

            public void Quad(Slot s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward) => Quad((int)s, a, b, c, d, outward);

            public void Quad(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                Tri(s, a, b, c, outward);
                Tri(s, a, c, d, outward);
            }

            /// A convex polygon closing a loft end.
            public void Cap(Slot s, Vector3[] ring, Vector3 outward)
            {
                Vector3 c = Vector3.zero;
                foreach (var p in ring) c += p;
                c /= ring.Length;
                for (int k = 0; k < ring.Length; k++) Tri(s, c, ring[k], ring[(k + 1) % ring.Length], outward);
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(v);
                m.SetNormals(n);
                m.subMeshCount = subs.Length;
                for (int i = 0; i < subs.Length; i++) m.SetTriangles(subs[i], i);
                m.RecalculateBounds();
                return m;
            }
        }

        /// A plain URP Lit material for a body colour.
        public static Material NewMaterial(Color color)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Car_" + ColorUtility.ToHtmlStringRGB(color) };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", color == Tyre || color == Trim || color == Plate || color == Canvas ? 0.2f : 0.7f);
            if (color == HeadLight || color == TailLight)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * (color == HeadLight ? 0.6f : 0.8f));
            }
            return m;
        }
    }
}
