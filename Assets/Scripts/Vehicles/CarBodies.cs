using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.Vehicles
{
    /// Low-poly car bodies generated in code: a lofted lower body with wheel arches, a glass
    /// greenhouse with pillars, bumpers, lights and round wheels. Shapes: the saloon and the
    /// hatchback for ordinary cars, the taxi jaune with its roof sign, the white louage van with its
    /// red band, and the Peugeot 404 bâchée with its canvas cover. Used by traffic at runtime, by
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

        public const float WheelRadius = 0.31f;

        public static float LengthOf(TrafficKind kind) => kind == TrafficKind.Louage ? 5.2f : 4.3f;

        /// The shape a car of this kind and colour gets (ordinary cars: saloon or hatchback by colour).
        public enum Shape { Saloon, Hatchback, Taxi, Van, Pickup }

        public static Shape ShapeOf(TrafficKind kind, Color body)
        {
            switch (kind)
            {
                case TrafficKind.TaxiJaune: return Shape.Taxi;
                case TrafficKind.Louage: return Shape.Van;
                case TrafficKind.Pickup: return Shape.Pickup;
                default: return ((int)(body.r * 97f + body.g * 61f + body.b * 29f) & 1) == 0 ? Shape.Saloon : Shape.Hatchback;
            }
        }

        // Material slots of the body mesh, in submesh order.
        enum Slot { Paint, Glass, Trim, HeadLight, TailLight, Plate, Extra, Sign }

        static readonly Dictionary<Shape, Mesh> bodies = new Dictionary<Shape, Mesh>();
        static Mesh wheel;

        /// Builds the body under parent (no colliders): a "Body" mesh and four "Wheel" pivots, each
        /// spinning about its local X. material maps a colour to a material.
        public static void Build(Transform parent, TrafficKind kind, Color body, Func<Color, Material> material)
        {
            var shape = ShapeOf(kind, body);
            float len = LengthOf(kind);

            var go = new GameObject("Body");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = BodyMesh(shape);
            var mr = go.AddComponent<MeshRenderer>();
            Color extra = shape == Shape.Van ? LouageBand : shape == Shape.Pickup ? Canvas : body;
            mr.sharedMaterials = new[]
            {
                material(body), material(Glass), material(Trim), material(HeadLight), material(TailLight),
                material(Plate), material(extra), material(Color.white),
            };

            var wheelMesh = WheelMesh();
            var wheelMats = new[] { material(Tyre), material(Rim) };
            float axle = len * 0.32f;
            float track = shape == Shape.Van ? 0.8f : 0.76f;
            foreach (var x in new[] { -track, track })
                foreach (var z in new[] { -axle, axle })
                {
                    var w = new GameObject("Wheel");
                    w.transform.SetParent(parent, false);
                    w.transform.localPosition = new Vector3(x, WheelRadius, z);
                    var mesh = new GameObject("Tyre");
                    mesh.transform.SetParent(w.transform, false);
                    if (x < 0f) mesh.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // rim faces out
                    mesh.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
                    mesh.AddComponent<MeshRenderer>().sharedMaterials = wheelMats;
                }
        }

        // ------------------------------------------------------------ body

        /// The (cached) body mesh of a shape.
        public static Mesh BodyMesh(Shape shape)
        {
            if (bodies.TryGetValue(shape, out var m) && m != null) return m;
            var b = new MeshBuild(8);
            switch (shape)
            {
                case Shape.Van: Van(b); break;
                case Shape.Pickup: Pickup(b); break;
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
            const float len = 4.3f, h = len * 0.5f, axle = len * 0.32f;
            bool hatch = shape == Shape.Hatchback;
            float waist = 0.93f;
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
            float zA = 0.72f, zC = hatch ? -h + 0.18f : -1.18f;
            float rA = 0.02f, rC = hatch ? -h + 0.42f : -0.72f;
            Greenhouse(b, waist - 0.01f, 1.42f, zC, zA, rC, rA, 0.8f, 0.66f);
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
            EndDetails(b, h, 0.7f, 0.72f, 0.84f, 0.5f, 1.0f);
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

        static void Box(MeshBuild b, Slot slot, Vector3 c, Vector3 size)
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
