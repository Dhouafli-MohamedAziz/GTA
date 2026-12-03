using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Hand-modelled landmarks, proportioned from Street View of Place du 14 Janvier 2011,
    /// Avenue Habib Bourguiba and Place de la Victoire.
    public static class Landmarks
    {
        static readonly Vector3 U = Vector3.up;

        // ============================================================ clock tower

        public sealed class ClockTowerOut
        {
            public MeshBuffer Static = new MeshBuffer();
            public MeshBuffer Water = new MeshBuffer();
            public MeshBuffer HourHand = new MeshBuffer();
            public MeshBuffer MinuteHand = new MeshBuffer();
            public readonly List<Vector3> DialCenters = new List<Vector3>();
            public readonly List<Vector3> DialNormals = new List<Vector3>();
            public float IslandRadius = 24.5f;
        }

        /// The 2001 clock tower: dark bronze-granite obelisk on a flared foot, white clock box
        /// with four dials, thin cornice and a gilded pyramid, standing in a circular fountain.
        public static ClockTowerOut ClockTower(Vector3 c, float islandY)
        {
            var o = new ClockTowerOut();
            var mb = o.Static;

            // ---- fountain basin
            float basinR = 16.8f;
            mb.Cylinder(M.FountainStone, c + U * islandY, U, basinR + 0.45f, basinR + 0.45f, 0.55f, 72, false);
            mb.Cylinder(M.FountainStone, c + U * (islandY + 0.55f), U, basinR + 0.5f, basinR + 0.5f, 0.06f, 72, false);
            Ring(mb, M.FountainStone, c + U * (islandY + 0.61f), basinR - 0.05f, basinR + 0.5f, 72);
            // inner wall of the rim (faces the water)
            InnerWall(mb, M.FountainStone, c, basinR, islandY + 0.3f, islandY + 0.61f, 72);
            o.Water.Disk(M.Water, c + U * (islandY + 0.42f), U, basinR, 72, basinR * 2f);
            // Inner raised ring that carries the jets
            mb.Cylinder(M.FountainStone, c + U * (islandY + 0.3f), U, 9.6f, 9.6f, 0.25f, 48);
            o.Water.Disk(M.Water, c + U * (islandY + 0.56f), U, 9.3f, 48, 18.6f);

            // jets: outer ring of arcing low jets, inner ring of tall jets
            for (int i = 0; i < 36; i++)
            {
                float a = i / 36f * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 b = c + d * 13.2f + U * (islandY + 0.42f);
                float h = (i % 2 == 0) ? 2.2f : 1.5f;
                mb.Cylinder(M.Spray, b, (U - d * 0.12f).normalized, 0.14f, 0.04f, h, 6, false);
                mb.Blob(M.Spray, b + U * h - d * 0.25f, new Vector3(0.35f, 0.25f, 0.35f), i * 17 + 3, 0.35f, 0);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = (i + 0.5f) / 16f * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 b = c + d * 8.4f + U * (islandY + 0.56f);
                float h = (i % 2 == 0) ? 4.2f : 3.0f;
                mb.Cylinder(M.Spray, b, U, 0.18f, 0.05f, h, 6, false);
                mb.Blob(M.Spray, b + U * h, new Vector3(0.45f, 0.35f, 0.45f), i * 29 + 5, 0.35f, 0);
                mb.Disk(M.Spray, b + U * 0.02f, U, 0.7f, 10);
            }

            // ---- stepped granite platform
            float y = islandY + 0.3f;
            mb.AxisBox(M.FountainStone, c + U * (y + 0.35f), new Vector3(3.6f, 0.35f, 3.6f));
            mb.AxisBox(M.TowerGranite, c + U * (y + 0.85f), new Vector3(3.0f, 0.15f, 3.0f));
            y += 1.0f;

            // ---- flared foot and tapering shaft
            TaperedPrism(mb, M.TowerGranite, c, y, y + 3.0f, 4.3f, 3.25f);
            mb.AxisBox(M.TowerFrame, c + U * (y + 3.05f), new Vector3(1.72f, 0.06f, 1.72f));
            float shaft0 = y + 3.1f, shaft1 = y + 20.4f;
            TaperedPrism(mb, M.TowerGranite, c, shaft0, shaft1, 3.2f, 2.55f);
            // vertical grooves on each face
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 90f * k, 0f);
                foreach (float s in new[] { -0.45f, 0f, 0.45f })
                {
                    Vector3 bot = c + q * new Vector3(s * 1.6f / 1.6f, shaft0 + 0.4f, -1.6f - 0.01f);
                    Vector3 top = c + q * new Vector3(s * 1.275f / 1.6f, shaft1 - 0.3f, -1.275f - 0.01f);
                    mb.BeamBetween(M.StoneDark, bot, top, 0.06f, 0.03f);
                }
            }
            // collar under the clock box
            mb.AxisBox(M.TowerFrame, c + U * (shaft1 + 0.12f), new Vector3(1.45f, 0.12f, 1.45f));

            // ---- clock box
            float cb0 = shaft1 + 0.24f, cb1 = cb0 + 2.9f, half = 1.42f;
            mb.AxisBox(M.TowerFrame, c + U * ((cb0 + cb1) * 0.5f), new Vector3(half, (cb1 - cb0) * 0.5f, half));
            float dialY = (cb0 + cb1) * 0.5f;
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 90f * k, 0f);
                Vector3 n = q * Vector3.back;
                Vector3 dc = c + U * dialY + n * (half + 0.01f);
                mb.Cylinder(M.Hands, dc - n * 0.005f, n, 1.24f, 1.24f, 0.05f, 40, false);
                mb.Disk(M.Dial, dc + n * 0.046f, n, 1.18f, 40);
                o.DialCenters.Add(dc + n * 0.05f);
                o.DialNormals.Add(n);
                // corner frame pilasters
                Vector3 r = Vector3.Cross(U, n);
                mb.Box(M.TowerFrame, c + U * dialY + n * half + r * (half - 0.08f), r, U, n, new Vector3(0.08f, 1.45f, 0.05f));
                mb.Box(M.TowerFrame, c + U * dialY + n * half - r * (half - 0.08f), r, U, n, new Vector3(0.08f, 1.45f, 0.05f));
            }
            mb.AxisBox(M.TowerFrame, c + U * (cb1 + 0.1f), new Vector3(half + 0.14f, 0.1f, half + 0.14f));
            mb.AxisBox(M.TowerFrame, c + U * (cb1 + 0.24f), new Vector3(half + 0.06f, 0.04f, half + 0.06f));

            // ---- gilded pyramid and finial
            float p0 = cb1 + 0.28f;
            Pyramid(mb, M.Gold, c, p0, 3.7f, half + 0.02f);
            mb.Cylinder(M.Gold, c + U * (p0 + 3.6f), U, 0.06f, 0.02f, 1.4f, 8);
            mb.Blob(M.Gold, c + U * (p0 + 4.15f), Vector3.one * 0.12f, 9, 0f, 1);

            // ---- hands (pivot at the dial centre, pointing to 12 along +Y, facing +Z)
            o.HourHand.Box(M.Hands, new Vector3(0f, 0.32f, 0.02f), Vector3.right, U, Vector3.forward, new Vector3(0.055f, 0.42f, 0.015f));
            o.MinuteHand.Box(M.Hands, new Vector3(0f, 0.46f, 0.045f), Vector3.right, U, Vector3.forward, new Vector3(0.035f, 0.62f, 0.012f));
            o.MinuteHand.Disk(M.Hands, new Vector3(0f, 0f, 0.06f), Vector3.forward, 0.09f, 12);
            return o;
        }

        static void Ring(MeshBuffer mb, M m, Vector3 c, float r0, float r1, int seg)
        {
            int s = mb.VertexCount;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                mb.AddVertex(c + d * r0, U, new Vector2(i * 0.5f, 0f));
                mb.AddVertex(c + d * r1, U, new Vector2(i * 0.5f, r1 - r0));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = s + i * 2, b = a + 2;
                // angle increases counter-clockwise seen from above → (inner, next inner, next outer) is clockwise
                mb.AddTriangle(m, a, b, b + 1);
                mb.AddTriangle(m, a, b + 1, a + 1);
            }
        }

        static void InnerWall(MeshBuffer mb, M m, Vector3 c, float r, float y0, float y1, int seg)
        {
            int s = mb.VertexCount;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                mb.AddVertex(c + d * r + U * y0, -d, new Vector2(i * 0.5f, y0));
                mb.AddVertex(c + d * r + U * y1, -d, new Vector2(i * 0.5f, y1));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = s + i * 2, b = a + 2;
                mb.AddTriangle(m, a, b + 1, a + 1);
                mb.AddTriangle(m, a, b, b + 1);
            }
        }

        /// Square frustum centred on c (open bottom, closed top).
        public static void TaperedPrism(MeshBuffer mb, M m, Vector3 c, float y0, float y1, float w0, float w1)
        {
            float h0 = w0 * 0.5f, h1 = w1 * 0.5f;
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 90f * k, 0f);
                Vector3 bl = c + q * new Vector3(-h0, y0, -h0), br = c + q * new Vector3(h0, y0, -h0);
                Vector3 tl = c + q * new Vector3(-h1, y1, -h1), tr = c + q * new Vector3(h1, y1, -h1);
                mb.Quad(m, bl, tl, tr, br, new Vector2(0f, y0), new Vector2(w0, y1));
            }
            mb.Face(m, c + U * y1, U, Vector3.forward, h1, h1);
        }

        public static void Pyramid(MeshBuffer mb, M m, Vector3 c, float y0, float h, float half)
        {
            Vector3 apex = c + U * (y0 + h);
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 90f * k, 0f);
                Vector3 bl = c + q * new Vector3(-half, y0, -half), br = c + q * new Vector3(half, y0, -half);
                Vector3 n = Vector3.Cross(apex - bl, br - bl).normalized;
                int a = mb.AddVertex(bl, n, new Vector2(0f, 0f));
                int b = mb.AddVertex(apex, n, new Vector2(half, h));
                int d = mb.AddVertex(br, n, new Vector2(half * 2f, 0f));
                mb.AddTriangle(m, a, b, d);
            }
        }

        // ============================================================ oriented boxes

        public struct Obb
        {
            public Vector2 C, A, B;   // centre, long axis, short axis
            public float HA, HB;      // half extents
            public Vector3 P(float a, float b, float y) => new Vector3(C.x + A.x * a + B.x * b, y, C.y + A.y * a + B.y * b);
        }

        public static Obb FitObb(IList<Vector2> poly)
        {
            Vector2 a = CityMath.PrincipalAxis(poly);
            Vector2 b = new Vector2(-a.y, a.x);
            float minA = float.MaxValue, maxA = float.MinValue, minB = float.MaxValue, maxB = float.MinValue;
            foreach (var p in poly)
            {
                float pa = Vector2.Dot(p, a), pb = Vector2.Dot(p, b);
                minA = Mathf.Min(minA, pa); maxA = Mathf.Max(maxA, pa);
                minB = Mathf.Min(minB, pb); maxB = Mathf.Max(maxB, pb);
            }
            var o = new Obb { A = a, B = b, HA = (maxA - minA) * 0.5f, HB = (maxB - minB) * 0.5f };
            o.C = a * (minA + maxA) * 0.5f + b * (minB + maxB) * 0.5f;
            if (o.HB > o.HA)
            {
                var t = o.A; o.A = o.B; o.B = -t;
                var th = o.HA; o.HA = o.HB; o.HB = th;
            }
            return o;
        }

        static void ObbBox(MeshBuffer mb, M m, Obb o, float a, float b, float y, float ha, float hb, float hy, bool bottom = false)
        {
            Vector3 A = new Vector3(o.A.x, 0f, o.A.y), B = new Vector3(o.B.x, 0f, o.B.y);
            Vector3 right = A, fwd = Vector3.Cross(right, U);
            float sign = Vector3.Dot(fwd, B) >= 0f ? 1f : -1f;
            mb.Box(m, o.P(a, b, y), right, U, fwd * sign, new Vector3(ha, hy, hb), bottom);
        }

        // ============================================================ cathedral

        /// Cathédrale Saint-Vincent-de-Paul (1897): neo-Romanesque/Byzantine nave, two square
        /// front towers with cupolas, crossing dome; facade towards Avenue Habib Bourguiba.
        public static void Cathedral(IList<Vector2> poly, Vector2 frontHint, MeshBuffer lod0, MeshBuffer lod1, MeshBuffer shell)
        {
            var o = FitObb(poly);
            // Long axis must point from the facade (front) to the apse.
            if (Vector2.Dot(frontHint - o.C, o.A) > 0f) { o.A = -o.A; o.B = -o.B; }
            float L = o.HA, W = Mathf.Min(o.HB, L * 0.55f);
            const M S = M.CathedralStone;
            foreach (var mb in new[] { lod0, lod1 })
            {
                bool detail = mb == lod0;
                float wallH = 17f, ridge = 23f;
                ObbBox(mb, S, o, 0f, 0f, wallH * 0.5f, L - 3f, W, wallH * 0.5f);
                GableRoof(mb, M.RoofTile, o, -L + 3f, L - 3f, W + 0.4f, wallH, ridge);
                // aisles
                ObbBox(mb, S, o, 0.5f, 0f, 5.5f, L - 4f, W + 3.5f, 5.5f);
                // apse
                Vector3 apseC = o.P(L - 3f, 0f, 0f);
                mb.Cylinder(S, apseC, U, W * 0.9f, W * 0.9f, 14f, detail ? 24 : 12, true);
                // crossing drum + dome
                Vector3 cross = o.P(L * 0.25f, 0f, 0f);
                mb.Cylinder(S, cross + U * (wallH - 1f), U, 6.2f, 6.2f, 8f, 8, true);
                mb.Blob(M.CathedralStone, cross + U * (wallH + 7.2f), new Vector3(6.4f, 6.2f, 6.4f), 77, 0f, detail ? 3 : 1);
                mb.Cylinder(S, cross + U * (wallH + 12.8f), U, 1.1f, 1.1f, 2.4f, 8, true);
                mb.Cylinder(M.Metal, cross + U * (wallH + 15.2f), U, 0.08f, 0.08f, 2.2f, 6, false);
                // twin front towers
                foreach (float s in new[] { -1f, 1f })
                {
                    float tb = s * (W - 0.5f);
                    float ta = -L + 3.5f;
                    float th = 36f;
                    ObbBox(mb, S, o, ta, tb, th * 0.5f, 3.6f, 3.6f, th * 0.5f);
                    ObbBox(mb, M.StoneTrim, o, ta, tb, th + 0.25f, 4.0f, 4.0f, 0.25f);
                    ObbBox(mb, S, o, ta, tb, th + 2.5f, 2.8f, 2.8f, 2.0f);
                    Vector3 tc = o.P(ta, tb, 0f);
                    mb.Blob(M.CathedralStone, tc + U * (th + 4.5f), new Vector3(2.8f, 3.2f, 2.8f), 91 + (int)s, 0f, detail ? 2 : 1);
                    mb.Cylinder(M.Metal, tc + U * (th + 7.3f), U, 0.07f, 0.07f, 2.4f, 6, false);
                    mb.BeamBetween(M.Metal, tc + U * (th + 8.9f) - new Vector3(o.B.x, 0f, o.B.y) * 0.6f, tc + U * (th + 8.9f) + new Vector3(o.B.x, 0f, o.B.y) * 0.6f, 0.08f, 0.08f);
                    if (detail)
                    {
                        // belfry openings on the four faces
                        for (int k = 0; k < 4; k++)
                        {
                            Vector2 nd = k == 0 ? -o.A : k == 1 ? o.A : k == 2 ? o.B : -o.B;
                            Vector3 n3 = new Vector3(nd.x, 0f, nd.y);
                            Vector3 fc = tc + n3 * 3.61f + U * (th - 4.5f);
                            mb.Face(M.StoneDark, fc, n3, U, 0.9f, 2.4f);
                            Vector3 r = Vector3.Cross(n3, U);
                            ArchTop(mb, M.StoneDark, fc + U * 2.4f, n3, r, 0.9f);
                        }
                    }
                }
                if (detail)
                {
                    // facade: portal, rose window and side windows
                    Vector2 fa = -o.A;
                    Vector3 fn = new Vector3(fa.x, 0f, fa.y);
                    Vector3 fr = Vector3.Cross(fn, U);
                    Vector3 front = o.P(-L + 3f, 0f, 0f) + fn * 0.02f;
                    mb.Face(M.Door, front + U * 2.6f, fn, U, 1.6f, 2.6f);
                    ArchTop(mb, M.Door, front + U * 5.2f, fn, fr, 1.6f);
                    mb.Box(M.StoneTrim, front + U * 6.9f, fr, U, fn, new Vector3(3.2f, 0.18f, 0.25f));
                    mb.Disk(M.StoneTrim, front + U * 11.5f + fn * 0.01f, fn, 2.9f, 32);
                    mb.Disk(M.GlassBlue, front + U * 11.5f + fn * 0.05f, fn, 2.4f, 32);
                    for (int k = 0; k < 8; k++)
                    {
                        float ang = k * Mathf.PI / 4f;
                        Vector3 d = (fr * Mathf.Cos(ang) + U * Mathf.Sin(ang));
                        mb.BeamBetween(M.StoneTrim, front + U * 11.5f + fn * 0.08f, front + U * 11.5f + fn * 0.08f + d * 2.4f, 0.12f, 0.06f);
                    }
                    for (float a = -L + 8f; a < L - 6f; a += 4.5f)
                    {
                        foreach (float s in new[] { -1f, 1f })
                        {
                            Vector2 nd = o.B * s;
                            Vector3 n3 = new Vector3(nd.x, 0f, nd.y);
                            Vector3 r = Vector3.Cross(n3, U);
                            Vector3 wc = o.P(a, s * (W + 0.02f), 13f);
                            mb.Face(M.GlassBlue, wc, n3, U, 0.75f, 1.8f);
                            ArchTop(mb, M.GlassBlue, wc + U * 1.8f, n3, r, 0.75f);
                            Vector3 lc = o.P(a, s * (W + 3.52f), 5f);
                            mb.Face(M.GlassBlue, lc, n3, U, 0.6f, 1.4f);
                            ArchTop(mb, M.GlassBlue, lc + U * 1.4f, n3, r, 0.6f);
                        }
                    }
                }
            }
            var shellPoly = new List<Vector2>();
            foreach (var p in new[] { new Vector2(-L, -W - 3.5f), new Vector2(L, -W - 3.5f), new Vector2(L, W + 3.5f), new Vector2(-L, W + 3.5f) })
                shellPoly.Add(o.C + o.A * p.x + o.B * p.y);
            ExtrudeShell(shell, CityMath.Clean(shellPoly), 17f);
        }

        static void GableRoof(MeshBuffer mb, M m, Obb o, float a0, float a1, float hb, float eave, float ridge)
        {
            Vector3 p00 = o.P(a0, -hb, eave), p10 = o.P(a1, -hb, eave), p01 = o.P(a0, hb, eave), p11 = o.P(a1, hb, eave);
            Vector3 r0 = o.P(a0, 0f, ridge), r1 = o.P(a1, 0f, ridge);
            DoubleQuad(mb, m, p00, r0, r1, p10);
            DoubleQuad(mb, m, p01, r0, r1, p11);
            DoubleTri(mb, M.CathedralStone, p00, r0, p01);
            DoubleTri(mb, M.CathedralStone, p10, r1, p11);
        }

        static void DoubleQuad(MeshBuffer mb, M m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            mb.Quad(m, a, b, c, d);
            mb.Quad(m, d, c, b, a);
        }

        static void DoubleTri(MeshBuffer mb, M m, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = mb.AddVertex(a, n, new Vector2(0f, 0f)), j = mb.AddVertex(b, n, new Vector2(0.5f, 1f)), k = mb.AddVertex(c, n, new Vector2(1f, 0f));
            mb.AddTriangle(m, i, j, k);
            int i2 = mb.AddVertex(a, -n, new Vector2(0f, 0f)), j2 = mb.AddVertex(b, -n, new Vector2(0.5f, 1f)), k2 = mb.AddVertex(c, -n, new Vector2(1f, 0f));
            mb.AddTriangle(m, i2, k2, j2);
        }

        /// Semicircular arch head on a wall plane (normal n, in-plane right r), centred on c.
        public static void ArchTop(MeshBuffer mb, M m, Vector3 c, Vector3 n, Vector3 r, float radius, int seg = 12)
        {
            int center = mb.AddVertex(c, n, Vector2.zero);
            int s = mb.VertexCount;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.PI * i / seg;
                Vector3 p = c + r * Mathf.Cos(a) * radius + U * Mathf.Sin(a) * radius;
                mb.AddVertex(p, n, new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
            }
            for (int i = 0; i < seg; i++) mb.AddTriangle(m, center, s + i + 1, s + i);
        }

        static void ExtrudeShell(MeshBuffer shell, List<Vector2> poly, float h)
        {
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                shell.Quad(M.ConcreteGrey, new Vector3(a.x, 0f, a.y), new Vector3(a.x, h, a.y), new Vector3(b.x, h, b.y), new Vector3(b.x, 0f, b.y));
            }
            shell.Cap(M.Roof, poly, h, true);
        }

        // ============================================================ Bab Bhar

        /// Bab Bhar / Porte de France: crenellated sandstone gate with a horseshoe arch.
        public static void BabBhar(IList<Vector2> poly, MeshBuffer lod0, MeshBuffer lod1, MeshBuffer shell)
        {
            var o = FitObb(poly);
            float ha = Mathf.Max(o.HA, 7f), hb = Mathf.Max(o.HB, 4f);
            float H = 11.5f, archR = 2.4f, springY = 4.6f;
            const M S = M.GateStone;
            // The passage runs along the short axis (B). Piers either side along A.
            foreach (var mb in new[] { lod0, lod1 })
            {
                bool detail = mb == lod0;
                float pierHalf = (ha - archR) * 0.5f;
                ObbBox(mb, S, o, -archR - pierHalf, 0f, H * 0.5f, pierHalf, hb, H * 0.5f);
                ObbBox(mb, S, o, archR + pierHalf, 0f, H * 0.5f, pierHalf, hb, H * 0.5f);
                // block above the arch, with the arch cut out of both faces
                float top0 = springY + archR;
                ObbBox(mb, S, o, 0f, 0f, (top0 + H) * 0.5f, archR, hb, (H - top0) * 0.5f);
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector2 nd = o.B * s;
                    Vector3 n = new Vector3(nd.x, 0f, nd.y);
                    Vector3 r = Vector3.Cross(n, U);
                    Vector3 c = o.P(0f, s * hb, springY);
                    ArchSpandrel(mb, S, c, n, r, archR, top0 - springY, detail ? 16 : 8);
                    if (detail)
                    {
                        // voussoir ring and white stucco band
                        ArchRing(mb, M.StoneTrim, c + n * 0.02f, n, r, archR, archR + 0.45f, 16);
                        mb.Box(M.WallWhite, o.P(0f, s * (hb + 0.05f), H - 1.6f), r, U, n, new Vector3(ha, 0.35f, 0.06f));
                    }
                }
                // soffit of the arch (seen from below)
                ArchSoffit(mb, S, o, springY, archR, hb, detail ? 16 : 8);
                // crenellations
                if (detail)
                {
                    for (float a = -ha + 0.6f; a <= ha - 0.5f; a += 1.4f)
                    {
                        ObbBox(mb, S, o, a, hb - 0.3f, H + 0.45f, 0.45f, 0.3f, 0.45f);
                        ObbBox(mb, S, o, a, -hb + 0.3f, H + 0.45f, 0.45f, 0.3f, 0.45f);
                    }
                }
            }
            // physics: two piers + lintel
            float ph = (ha - archR) * 0.5f;
            ObbBox(shell, S, o, -archR - ph, 0f, H * 0.5f, ph, hb, H * 0.5f);
            ObbBox(shell, S, o, archR + ph, 0f, H * 0.5f, ph, hb, H * 0.5f);
            ObbBox(shell, S, o, 0f, 0f, (springY + archR + H) * 0.5f, archR, hb, (H - springY - archR) * 0.5f);
        }

        static void ArchSpandrel(MeshBuffer mb, M m, Vector3 c, Vector3 n, Vector3 r, float rad, float topAbove, int seg)
        {
            // Fills the rectangle [-rad, rad] x [0, topAbove] minus the half disk.
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * (1f - i / (float)seg), a1 = Mathf.PI * (1f - (i + 1f) / seg);
                Vector3 p0 = c + r * Mathf.Cos(a0) * rad + U * Mathf.Sin(a0) * rad;
                Vector3 p1 = c + r * Mathf.Cos(a1) * rad + U * Mathf.Sin(a1) * rad;
                Vector3 t0 = c + r * Mathf.Cos(a0) * rad + U * topAbove;
                Vector3 t1 = c + r * Mathf.Cos(a1) * rad + U * topAbove;
                mb.Quad(m, p0, t0, t1, p1);
            }
        }

        static void ArchRing(MeshBuffer mb, M m, Vector3 c, Vector3 n, Vector3 r, float r0, float r1, int seg)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * (1f - i / (float)seg), a1 = Mathf.PI * (1f - (i + 1f) / seg);
                Vector3 d0 = r * Mathf.Cos(a0) + U * Mathf.Sin(a0), d1 = r * Mathf.Cos(a1) + U * Mathf.Sin(a1);
                mb.Quad(m, c + d0 * r0, c + d0 * r1, c + d1 * r1, c + d1 * r0);
            }
        }

        static void ArchSoffit(MeshBuffer mb, M m, Obb o, float springY, float rad, float hb, int seg)
        {
            Vector3 A = new Vector3(o.A.x, 0f, o.A.y);
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1f) / seg;
                Vector3 q0 = A * Mathf.Cos(a0) * rad + U * (springY + Mathf.Sin(a0) * rad);
                Vector3 q1 = A * Mathf.Cos(a1) * rad + U * (springY + Mathf.Sin(a1) * rad);
                Vector3 c = o.P(0f, 0f, 0f);
                Vector3 bOff = new Vector3(o.B.x, 0f, o.B.y) * hb;
                DoubleQuad(mb, m, c + q0 - bOff, c + q0 + bOff, c + q1 + bOff, c + q1 - bOff);
            }
        }

        // ============================================================ Hôtel du Lac

        /// Hôtel du Lac (1973, Raffaele Contigiani): the inverted pyramid. Every floor
        /// cantilevers further out along the long axis than the one below.
        public static void HotelDuLac(IList<Vector2> poly, MeshBuffer lod0, MeshBuffer lod1, MeshBuffer shell)
        {
            var o = FitObb(poly);
            int floors = 10;
            float fh = 3.3f, baseH = 4.5f;
            float topHalf = o.HA, baseHalf = o.HA * 0.42f, hb = Mathf.Min(o.HB, 11f);
            foreach (var mb in new[] { lod0, lod1 })
            {
                ObbBox(mb, M.ConcreteBrown, o, 0f, 0f, baseH * 0.5f, baseHalf, hb - 1f, baseH * 0.5f);
                for (int f = 0; f < floors; f++)
                {
                    float half = Mathf.Lerp(baseHalf, topHalf, (f + 1f) / floors);
                    float y = baseH + f * fh;
                    ObbBox(mb, M.ConcreteBrown, o, 0f, 0f, y + 0.55f, half, hb, 0.55f, true);
                    ObbBox(mb, M.GlassBronze, o, 0f, 0f, y + 1.1f + (fh - 1.1f) * 0.5f, half - 0.35f, hb - 0.35f, (fh - 1.1f) * 0.5f);
                    if (mb == lod0)
                        for (float a = -half + 1.2f; a < half - 0.6f; a += 2.4f)
                        {
                            ObbBox(mb, M.FrameDark, o, a, hb - 0.3f, y + 1.1f + (fh - 1.1f) * 0.5f, 0.05f, 0.06f, (fh - 1.1f) * 0.5f);
                            ObbBox(mb, M.FrameDark, o, a, -hb + 0.3f, y + 1.1f + (fh - 1.1f) * 0.5f, 0.05f, 0.06f, (fh - 1.1f) * 0.5f);
                        }
                }
                float roofY = baseH + floors * fh;
                ObbBox(mb, M.ConcreteBrown, o, 0f, 0f, roofY + 0.6f, topHalf + 0.3f, hb + 0.3f, 0.6f, true);
            }
            ObbBox(shell, M.ConcreteBrown, o, 0f, 0f, (baseH + floors * fh) * 0.5f, baseHalf, hb, (baseH + floors * fh) * 0.5f);
        }
    }
}
