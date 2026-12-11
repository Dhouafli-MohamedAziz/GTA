using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Street furniture and vegetation, emitted straight into tile buffers.
    public static class PropGenerator
    {
        static readonly Vector3 U = Vector3.up;

        /// Black cast-iron candelabra of Avenue Habib Bourguiba / Place du 14 Janvier.
        /// When set, every lamp head is recorded here: xyz = light position, w = light range (m).
        /// The generator collects them for the night-time StreetLightPool.
        public static List<Vector4> LightSink;

        /// When set, every tree canopy is recorded here: x, z = centre, y = underside height,
        /// w = horizontal radius (m). The third-person camera uses them to stay under the leaves.
        public static List<Vector4> CanopySink;

        static void RecordCanopy(Vector3 c, float bottom, float radius) { if (CanopySink != null) CanopySink.Add(new Vector4(c.x, bottom, c.z, radius)); }

        static void RecordLight(Vector3 p, float range) { if (LightSink != null) LightSink.Add(new Vector4(p.x, p.y, p.z, range)); }

        /// When set, café chairs and tables, bins, planters and crates are not modelled here: they
        /// are recorded as spots for the textured CC0 props (StreetProps shows them near the player).
        /// Whatever still reads from afar (parasols, shrubs) stays in the merged mesh.
        public static List<StreetPropSpot> PropSink;

        static void RecordProp(Vector3 p, float yaw, StreetPropKind kind) => PropSink.Add(new StreetPropSpot(p, yaw, kind));

        static float Yaw(Vector3 facing) => Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;

        /// Heights of the crates, for stacking.
        static float CrateHeight(StreetPropKind k) => k == StreetPropKind.WoodCrate ? 0.35f : k == StreetPropKind.CrateWhite ? 0.25f : 0.26f;

        /// A small stack of crates against a shop front or a kiosk: one or two on the ground, sometimes one on top.
        public static void CrateStack(Vector3 p, Vector3 along, int seed)
        {
            if (PropSink == null) return;
            var rng = new CityRng(seed);
            along.y = 0f; along.Normalize();
            var kind = rng.Chance(0.45f) ? StreetPropKind.CrateRed : rng.Chance(0.6f) ? StreetPropKind.CrateWhite : StreetPropKind.WoodCrate;
            float w = kind == StreetPropKind.WoodCrate ? 0.85f : kind == StreetPropKind.CrateWhite ? 0.53f : 0.43f;
            float yaw = Yaw(Vector3.Cross(along, U)) + 90f;
            int bottom = rng.Chance(0.6f) ? 2 : 1;
            for (int i = 0; i < bottom; i++)
                RecordProp(p + along * (i - (bottom - 1) * 0.5f) * w, yaw + rng.Range(-4f, 4f), kind);
            if (rng.Chance(0.6f))
                RecordProp(p + U * CrateHeight(kind) + along * rng.Range(-0.1f, 0.1f), yaw + rng.Range(-8f, 8f), kind);
        }

        public static void AvenueLamp(MeshBuffer mb, Vector3 p, bool twin)
        {
            mb.Cylinder(M.LampPost, p, U, 0.26f, 0.22f, 0.25f, 12);
            mb.Cylinder(M.LampPost, p + U * 0.25f, U, 0.17f, 0.12f, 0.75f, 12);
            mb.Cylinder(M.LampPost, p + U * 1.0f, U, 0.15f, 0.15f, 0.08f, 12);
            mb.Cylinder(M.LampPost, p + U * 1.08f, U, 0.085f, 0.065f, 3.4f, 10, false);
            for (int k = 0; k < 3; k++)
                mb.Cylinder(M.LampPost, p + U * (1.9f + k * 1.1f), U, 0.1f, 0.1f, 0.06f, 10);
            float top = 4.48f;
            if (twin)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 side = new Vector3(s, 0f, 0f);
                    Vector3 armEnd = p + U * (top + 0.15f) + side * 0.75f;
                    mb.BeamBetween(M.LampPost, p + U * (top - 0.25f), armEnd, 0.05f, 0.05f);
                    Lantern(mb, armEnd + U * 0.02f);
                }
                mb.Cylinder(M.LampPost, p + U * top, U, 0.06f, 0.0f, 0.6f, 8, false);
                RecordLight(p + U * (top + 0.4f), 11f);
            }
            else { Lantern(mb, p + U * top); RecordLight(p + U * (top + 0.36f), 9f); }
        }

        static void Lantern(MeshBuffer mb, Vector3 b)
        {
            mb.Cylinder(M.LampPost, b, U, 0.1f, 0.16f, 0.12f, 8);
            mb.Cylinder(M.LampGlass, b + U * 0.12f, U, 0.16f, 0.21f, 0.48f, 8, false);
            mb.Cylinder(M.LampPost, b + U * 0.6f, U, 0.25f, 0.04f, 0.28f, 8);
            mb.Cylinder(M.LampPost, b + U * 0.88f, U, 0.03f, 0.0f, 0.18f, 6, false);
        }

        /// Modern grey street light with an arm over the carriageway.
        public static void StreetLamp(MeshBuffer mb, Vector3 p, Vector3 towardRoad)
        {
            towardRoad.y = 0f; towardRoad.Normalize();
            mb.Cylinder(M.Metal, p, U, 0.14f, 0.1f, 0.6f, 10);
            mb.Cylinder(M.Metal, p + U * 0.6f, U, 0.09f, 0.06f, 7.6f, 10, false);
            Vector3 top = p + U * 8.1f;
            Vector3 end = top + towardRoad * 1.9f + U * 0.25f;
            mb.BeamBetween(M.Metal, top, end, 0.07f, 0.07f);
            Vector3 right = Vector3.Cross(U, towardRoad);
            mb.Box(M.Metal, end + towardRoad * 0.3f, right, U, towardRoad, new Vector3(0.18f, 0.07f, 0.4f), false);
            mb.Face(M.LampGlass, end + towardRoad * 0.3f - U * 0.071f, -U, towardRoad, 0.15f, 0.36f);
            RecordLight(end + towardRoad * 0.3f - U * 0.3f, 15f);
        }

        public static void TrafficLight(MeshBuffer mb, Vector3 p, Vector3 facing)
        {
            facing.y = 0f; facing.Normalize();
            Vector3 right = Vector3.Cross(U, facing);
            mb.Cylinder(M.TrafficLight, p, U, 0.08f, 0.07f, 3.3f, 8);
            Vector3 head = p + U * 2.85f + facing * 0.16f;
            mb.Box(M.TrafficLight, head, right, U, facing, new Vector3(0.17f, 0.5f, 0.12f));
            mb.Disk(M.TrafficRed, head + facing * 0.125f + U * 0.3f, facing, 0.1f, 10);
            mb.Disk(M.TrafficLight, head + facing * 0.125f, facing, 0.1f, 10);
            mb.Disk(M.TrafficGreen, head + facing * 0.125f - U * 0.3f, facing, 0.1f, 10);
            for (int k = 0; k < 3; k++)
                mb.Box(M.TrafficLight, head + facing * 0.2f + U * (0.38f - k * 0.3f), right, U, facing, new Vector3(0.13f, 0.015f, 0.08f));
            // pedestrian head
            Vector3 ped = p + U * 2.0f - facing * 0.15f;
            mb.Box(M.TrafficLight, ped, right, U, -facing, new Vector3(0.13f, 0.28f, 0.1f));
            mb.Disk(M.TrafficRed, ped - facing * 0.101f + U * 0.12f, -facing, 0.08f, 8);
        }

        /// Pollarded ficus (Ficus retusa) as on the avenue: short trunk, dense boxy canopy.
        public static void Ficus(MeshBuffer mb, Vector3 p, int seed, float scale = 1f, bool pit = true)
        {
            var rng = new CityRng(seed);
            if (pit)
            {
                mb.Face(M.Soil, p + U * 0.012f, U, Vector3.forward, 0.65f, 0.65f);
                mb.Box(M.Curb, p + U * 0.04f + Vector3.forward * 0.68f, Vector3.right, U, Vector3.forward, new Vector3(0.72f, 0.04f, 0.04f));
                mb.Box(M.Curb, p + U * 0.04f - Vector3.forward * 0.68f, Vector3.right, U, Vector3.forward, new Vector3(0.72f, 0.04f, 0.04f));
                mb.Box(M.Curb, p + U * 0.04f + Vector3.right * 0.68f, Vector3.right, U, Vector3.forward, new Vector3(0.04f, 0.04f, 0.64f));
                mb.Box(M.Curb, p + U * 0.04f - Vector3.right * 0.68f, Vector3.right, U, Vector3.forward, new Vector3(0.04f, 0.04f, 0.64f));
            }
            float th = rng.Range(2.1f, 2.7f) * scale;
            mb.Cylinder(M.Bark, p, U, 0.24f * scale, 0.17f * scale, th, 9, false);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f + rng.Range(-0.4f, 0.4f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                mb.Cylinder(M.Bark, p + U * th * 0.92f, (dir * 0.8f + U).normalized, 0.11f * scale, 0.06f * scale, 1.3f * scale, 6, false);
            }
            Vector3 c = p + U * (th + 1.25f * scale);
            mb.Blob(M.Foliage, c, new Vector3(2.5f, 1.55f, 2.5f) * scale, seed, 0.16f, 2);
            RecordCanopy(c, c.y - 1.6f * scale, 2.9f * scale);
            for (int k = 0; k < 3; k++)
            {
                float a = rng.Range(0f, Mathf.PI * 2f);
                Vector3 off = new Vector3(Mathf.Cos(a), rng.Range(-0.1f, 0.5f), Mathf.Sin(a)) * 1.3f * scale;
                mb.Blob(M.Foliage, c + off, new Vector3(1.4f, 1.0f, 1.4f) * scale, seed + k * 31, 0.25f, 1);
            }
        }

        /// Washingtonia / date palm with a drooping crown.
        public static void Palm(MeshBuffer mb, Vector3 p, int seed)
        {
            var rng = new CityRng(seed);
            float h = rng.Range(8f, 12f);
            Vector3 lean = new Vector3(rng.Range(-0.12f, 0.12f), 0f, rng.Range(-0.12f, 0.12f));
            Vector3 cur = p;
            int segs = 6;
            for (int i = 0; i < segs; i++)
            {
                float t = (i + 1f) / segs;
                Vector3 next = p + U * h * t + lean * h * t * t;
                Vector3 axis = (next - cur).normalized;
                float r0 = Mathf.Lerp(0.32f, 0.2f, i / (float)segs), r1 = Mathf.Lerp(0.32f, 0.2f, t);
                mb.Cylinder(M.PalmTrunk, cur, axis, r0, r1, Vector3.Distance(cur, next) + 0.02f, 9, false);
                cur = next;
            }
            mb.Cylinder(M.PalmTrunk, cur - U * 1.0f, U, 0.22f, 0.5f, 1.0f, 9, false);
            int fronds = 16;
            for (int k = 0; k < fronds; k++)
            {
                float a = k / (float)fronds * Mathf.PI * 2f + rng.Range(-0.15f, 0.15f);
                float droop = rng.Range(0.05f, 0.8f);
                float len = rng.Range(2.8f, 3.6f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = Vector3.Cross(U, dir);
                Vector3 p0 = cur + U * 0.1f;
                Vector3 p1 = p0 + dir * len * 0.55f + U * (0.6f - droop * 0.3f);
                Vector3 p2 = p0 + dir * len + U * (0.2f - droop * 1.6f);
                float w = 0.55f;
                mb.Quad(M.PalmFrond, p0 - side * 0.05f, p1 - side * w, p1 + side * w, p0 + side * 0.05f, new Vector2(0f, 0f), new Vector2(1f, 0.5f));
                mb.Quad(M.PalmFrond, p1 - side * w, p2 - side * 0.1f, p2 + side * 0.1f, p1 + side * w, new Vector2(0f, 0.5f), new Vector2(1f, 1f));
            }
        }

        public static void Bench(MeshBuffer mb, Vector3 p, Vector3 facing)
        {
            facing.y = 0f; facing.Normalize();
            Vector3 r = Vector3.Cross(U, facing);
            mb.Box(M.Bench, p + U * 0.45f, r, U, facing, new Vector3(0.9f, 0.03f, 0.22f));
            mb.Box(M.Bench, p + U * 0.75f - facing * 0.22f, r, U, facing, new Vector3(0.9f, 0.18f, 0.025f));
            mb.Box(M.LampPost, p + U * 0.22f + r * 0.75f, r, U, facing, new Vector3(0.03f, 0.22f, 0.2f));
            mb.Box(M.LampPost, p + U * 0.22f - r * 0.75f, r, U, facing, new Vector3(0.03f, 0.22f, 0.2f));
        }

        /// Newspaper / tobacco kiosk: a green box with a pull-down awning and a sign board.
        public static void Kiosk(MeshBuffer mb, Vector3 p, Vector3 facing, M sign)
        {
            facing.y = 0f; facing.Normalize();
            Vector3 r = Vector3.Cross(U, facing);
            mb.Box(M.ShutterGreen, p + U * 1.15f, r, U, facing, new Vector3(1.1f, 1.15f, 0.8f));
            mb.Box(M.GlassShop, p + U * 1.25f + facing * 0.81f, r, U, facing, new Vector3(0.85f, 0.5f, 0.01f));
            mb.Box(M.Metal, p + U * 0.8f + facing * 1.0f, r, U, facing, new Vector3(1.0f, 0.03f, 0.22f));        // counter with papers
            mb.Box(M.SignWhite, p + U * 0.86f + facing * 1.0f, r, U, facing, new Vector3(0.9f, 0.03f, 0.18f));
            mb.Box(sign, p + U * 2.55f, r, U, facing, new Vector3(1.15f, 0.22f, 0.84f));
            mb.Box(M.AwningGreen, p + U * 2.05f + facing * 1.15f, r, U, (facing - U * 0.4f).normalized, new Vector3(1.1f, 0.02f, 0.4f));
            int seed = (int)(p.x * 31f + p.z * 17f);
            if (PropSink != null && (seed & 1) == 0) CrateStack(p + r * 1.75f + facing * 0.2f, facing, seed);
        }

        /// Green street bin on a post.
        public static void Bin(MeshBuffer mb, Vector3 p)
        {
            if (PropSink != null) { RecordProp(p, (p.x * 37f + p.z * 11f) % 360f, StreetPropKind.Bin); return; }
            mb.Cylinder(M.Metal, p, U, 0.035f, 0.035f, 0.55f, 6, false);
            mb.Cylinder(M.ShutterGreen, p + U * 0.45f, U, 0.24f, 0.26f, 0.6f, 10);
        }

        /// Short cast-iron bollard.
        public static void Bollard(MeshBuffer mb, Vector3 p)
        {
            mb.Cylinder(M.Iron, p, U, 0.09f, 0.07f, 0.8f, 8);
            mb.Cylinder(M.Iron, p + U * 0.8f, U, 0.1f, 0.02f, 0.08f, 8);
        }

        /// Bus shelter: two posts, a glass back, a roof and a bench.
        public static void BusShelter(MeshBuffer mb, Vector3 p, Vector3 facing)
        {
            facing.y = 0f; facing.Normalize();
            Vector3 r = Vector3.Cross(U, facing);
            foreach (float s in new[] { -1.6f, 1.6f })
                mb.Box(M.LampPost, p + U * 1.25f + r * s - facing * 0.55f, r, U, facing, new Vector3(0.05f, 1.25f, 0.05f));
            mb.Box(M.Glass, p + U * 1.35f - facing * 0.6f, r, U, facing, new Vector3(1.55f, 0.95f, 0.02f));
            mb.Box(M.ShutterGreen, p + U * 2.55f - facing * 0.1f, r, U, facing, new Vector3(1.75f, 0.06f, 0.75f));
            mb.Box(M.SignWhite, p + U * 2.3f + facing * 0.62f, r, U, facing, new Vector3(0.5f, 0.15f, 0.02f));
            Bench(mb, p - facing * 0.25f, facing);
        }

        /// Square stone planter with a shrub.
        public static void Planter(MeshBuffer mb, Vector3 p, int seed)
        {
            if (PropSink != null)
            {
                // A wooden planter box or a big clay pot; the shrub stays in the merged mesh.
                if ((seed & 1) == 0)
                {
                    RecordProp(p, 0f, StreetPropKind.PlanterBox);
                    mb.Blob(M.Foliage, p + U * 0.62f, new Vector3(0.52f, 0.3f, 0.24f), seed, 0.3f, 0);
                }
                else
                {
                    RecordProp(p, (seed * 47) % 360, StreetPropKind.ClayPot);
                    mb.Blob(M.Foliage, p + U * 0.82f, new Vector3(0.38f, 0.34f, 0.38f), seed, 0.3f, 0);
                }
                return;
            }
            mb.Box(M.StoneTrim, p + U * 0.3f, Vector3.right, U, Vector3.forward, new Vector3(0.45f, 0.3f, 0.45f));
            mb.Blob(M.Foliage, p + U * 0.85f, new Vector3(0.45f, 0.38f, 0.45f), seed, 0.3f, 0);
        }

        /// Café terrace: table, chairs and a square parasol.
        public static void CafeSet(MeshBuffer mb, Vector3 p, int seed, M umbrella)
        {
            var rng = new CityRng(seed);
            if (PropSink != null)
            {
                // Monobloc chairs around a round table (and now and then a little succulent on it).
                RecordProp(p, rng.Range(0f, 360f), StreetPropKind.Table);
                if (rng.Chance(0.35f)) RecordProp(p + U * 0.75f + new Vector3(rng.Range(-0.15f, 0.15f), 0f, rng.Range(-0.15f, 0.15f)), rng.Range(0f, 360f), StreetPropKind.Succulent);
                for (int k = 0; k < 4; k++)
                {
                    float a = k * Mathf.PI * 0.5f + rng.Range(-0.3f, 0.3f);
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    RecordProp(p + d * rng.Range(0.62f, 0.72f), Yaw(-d) + rng.Range(-12f, 12f), StreetPropKind.Chair);
                }
            }
            else
            {
            mb.Cylinder(M.Metal, p, U, 0.03f, 0.03f, 0.72f, 6, false);
            mb.Cylinder(M.WallWhite, p + U * 0.72f, U, 0.35f, 0.35f, 0.03f, 12);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f + rng.Range(-0.3f, 0.3f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 c = p + d * 0.65f;
                Vector3 r = Vector3.Cross(U, d);
                mb.Box(M.Bench, c + U * 0.45f, r, U, d, new Vector3(0.21f, 0.025f, 0.2f));
                mb.Box(M.Bench, c + U * 0.72f + d * 0.2f, r, U, d, new Vector3(0.21f, 0.25f, 0.02f));
                mb.Box(M.Metal, c + U * 0.22f, r, U, d, new Vector3(0.18f, 0.22f, 0.17f));
            }
            }
            if (umbrella != M.Count)
            {
                mb.Cylinder(M.Metal, p + U * 0.75f, U, 0.025f, 0.025f, 1.75f, 6, false);
                Vector3 top = p + U * 2.6f;
                float s = 1.45f;
                Vector3 a = p + U * 2.2f + new Vector3(-s, 0f, -s), b = p + U * 2.2f + new Vector3(-s, 0f, s);
                Vector3 c2 = p + U * 2.2f + new Vector3(s, 0f, s), d2 = p + U * 2.2f + new Vector3(s, 0f, -s);
                Tri(mb, umbrella, a, top, d2); Tri(mb, umbrella, d2, top, c2);
                Tri(mb, umbrella, c2, top, b); Tri(mb, umbrella, b, top, a);
            }
        }

        static void Tri(MeshBuffer mb, M m, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = mb.AddVertex(a, n, new Vector2(0f, 0f));
            int j = mb.AddVertex(b, n, new Vector2(0.5f, 1f));
            int k = mb.AddVertex(c, n, new Vector2(1f, 0f));
            mb.AddTriangle(m, i, j, k);
        }

        /// A sagging cord with little Tunisian flags, as strung across the avenue on holidays.
        public static void Bunting(MeshBuffer mb, Vector3 a, Vector3 b, float sag, float spacing = 0.85f)
        {
            float len = Vector3.Distance(a, b);
            int n = Mathf.Max(2, Mathf.CeilToInt(len / spacing));
            Vector3 prev = a;
            Vector3 dir = (b - a); dir.y = 0f; dir.Normalize();
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n;
                Vector3 pt = Vector3.Lerp(a, b, t) - U * (4f * sag * t * (1f - t));
                mb.BeamBetween(M.FrameDark, prev, pt, 0.015f, 0.015f, false);
                if (i < n)
                {
                    Vector3 c = pt - U * 0.17f;
                    mb.Quad(M.FlagRed, c - dir * 0.22f - U * 0.15f, c - dir * 0.22f + U * 0.15f,
                        c + dir * 0.22f + U * 0.15f, c + dir * 0.22f - U * 0.15f, new Vector2(0f, 0f), new Vector2(1f, 1f));
                }
                prev = pt;
            }
        }

        public static void Pole(MeshBuffer mb, Vector3 p, float h)
        {
            mb.Cylinder(M.LampPost, p, U, 0.09f, 0.06f, h, 8);
        }
    }
}
