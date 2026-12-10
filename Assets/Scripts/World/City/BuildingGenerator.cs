using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Generates architecture from a footprint: real window openings with reveals, joinery,
    /// persiennes, wrought-iron balconies, shopfronts (glass, roller shutters, signs, awnings),
    /// string courses, cornices, pilasters, parapets and rooftop clutter.
    /// LOD0 carries every detail; LOD1 keeps the silhouette with flat glazing; Shell is for physics.
    public static class BuildingGenerator
    {
        enum Kind { Window, Shop, Roller, Door, MedinaDoor }

        sealed class Opening
        {
            public Kind K;
            public int Floor;
            public float U0, U1, V0, V1, Depth;
            public int Shutter;        // 0 none, 1 open, 2 closed, 3 half-open, 4 medina grille
            public float Blind;        // roller blind closed fraction
            public int Balcony;        // 0 none, 1 iron French balcony, 2 concrete balcony
            public int Ac;             // 0 none, 1 beside, 2 under sill
            public int Curtain;        // 0 none, 1 left, 2 right
            public float CurtainFrac;
            public M Sign = M.Count;
            public M Awning = M.Count;
            public bool Arcade;        // a deep arched bay of an arcade, the shop at the back
            public float UM => (U0 + U1) * 0.5f;
            public float VM => (V0 + V1) * 0.5f;
            public float HW => (U1 - U0) * 0.5f;
            public float HH => (V1 - V0) * 0.5f;
        }

        sealed class EdgeLayout
        {
            public bool Blind, Curtain, Street;
            public int Bays; public float BayW;
            public readonly List<Opening> Openings = new List<Opening>();
            public readonly HashSet<int> ContinuousBalconyFloors = new HashSet<int>();
        }

        struct Frame
        {
            public Vector3 A, R, N; public float L, UOff;
            public Vector3 P(float u, float v, float w) => A + R * u + Vector3.up * v + N * w;
        }

        public static void Build(BuildingSpec s, MeshBuffer lod0, MeshBuffer lod1, MeshBuffer shell)
        {
            var poly = s.Poly;
            float H = s.Height;
            if (s.Style == Arch.Canopy) { BuildCanopy(s, lod0, lod1, shell); return; }

            float uOff = 0f;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                float L = Vector2.Distance(a, b);
                if (L < 0.05f) continue;
                Vector2 d = (b - a) / L;
                var f = new Frame
                {
                    A = new Vector3(a.x, 0f, a.y), R = new Vector3(d.x, 0f, d.y), N = new Vector3(d.y, 0f, -d.x),
                    L = L, UOff = uOff
                };
                var lay = Layout(s, f, i);
                if (lod0 != null) RenderEdge(s, f, lay, lod0, true);
                if (lod1 != null) RenderEdge(s, f, lay, lod1, false);
                if (shell != null) WallQuad(shell, f, 0f, L, -0.3f, H, M.ConcreteGrey);
                uOff += L;
            }
            if (lod0 != null) Roof(s, lod0, true);
            if (lod1 != null) Roof(s, lod1, false);
            if (shell != null) shell.Cap(M.Roof, poly, H, true);
        }

        // ================================================================ layout

        static EdgeLayout Layout(BuildingSpec s, Frame f, int ei)
        {
            var rng = new CityRng(s.Seed * 1009 + ei * 7 + 1);
            var P = s.P;
            var lay = new EdgeLayout { Street = s.Street[ei] };
            if (s.Party[ei] || f.L < 2.2f) { lay.Blind = true; return lay; }
            if (s.Style == Arch.GlassTower || s.Style == Arch.HotelAfrica) { lay.Curtain = true; return lay; }

            int bays = Mathf.Max(1, Mathf.RoundToInt(f.L / P.BayW));
            if (f.L / bays < 1.9f) bays = Mathf.Max(1, Mathf.FloorToInt(f.L / 1.9f));
            float bw = f.L / bays;
            lay.Bays = bays; lay.BayW = bw;
            bool street = lay.Street;
            bool medina = s.Style == Arch.Medina;

            // ---------------- ground floor
            if (street && !medina && s.Arcade)
            {
                // Arcade: every bay a deep opening between piers, the shopfronts set back in the shade.
                for (int j = 0; j < bays; j++)
                {
                    float c = (j + 0.5f) * bw;
                    float ow = bw - 0.75f;
                    if (ow < 1.2f) continue;
                    lay.Openings.Add(new Opening { K = Kind.Shop, Arcade = true, Floor = 0, U0 = c - ow * 0.5f, U1 = c + ow * 0.5f, V0 = 0f, V1 = P.GroundH - 0.55f, Depth = 2.6f });
                }
            }
            else if (street && !medina)
            {
                for (int j = 0; j < bays; j++)
                {
                    float c = (j + 0.5f) * bw;
                    float r = rng.Value;
                    // Mostly open shops by day; a few rideaux and the building's own doors.
                    Kind k = r < 0.64f ? Kind.Shop : r < 0.76f ? Kind.Roller : r < 0.89f ? Kind.Door : (Kind)(-1);
                    if ((int)k < 0) continue;
                    float ow = k == Kind.Door ? Mathf.Min(1.7f, bw - 0.8f) : bw - 0.7f;
                    float oh = k == Kind.Door ? Mathf.Min(3.0f, P.GroundH - 1.25f) : P.GroundH - 1.3f;
                    if (ow < 0.8f) continue;
                    var o = new Opening { K = k, Floor = 0, U0 = c - ow * 0.5f, U1 = c + ow * 0.5f, V0 = 0f, V1 = oh, Depth = 0.3f };
                    if (k != Kind.Door && rng.Chance(0.72f)) o.Sign = rng.Pick(Palette.Signs);
                    if (k == Kind.Shop && rng.Chance(0.6f)) o.Awning = rng.Pick(Palette.Awnings);
                    lay.Openings.Add(o);
                }
            }
            else
            {
                int doorBay = street ? rng.Range(0, bays) : -1;
                for (int j = 0; j < bays; j++)
                {
                    float c = (j + 0.5f) * bw;
                    if (j == doorBay)
                    {
                        float dw = Mathf.Min(medina ? 1.3f : 1.6f, bw - 0.8f);
                        if (dw >= 0.9f)
                            lay.Openings.Add(new Opening { K = medina ? Kind.MedinaDoor : Kind.Door, Floor = 0, U0 = c - dw * 0.5f, U1 = c + dw * 0.5f, V0 = 0f, V1 = medina ? 2.35f : 2.9f, Depth = 0.2f });
                        continue;
                    }
                    if (!rng.Chance(medina ? 0.3f : 0.55f)) continue;
                    float ww = Mathf.Min(P.WinW, bw - 0.8f);
                    float sill = medina ? 1.6f : 1.0f;
                    float wh = Mathf.Min(P.WinH, P.GroundH - sill - 0.5f);
                    if (ww < 0.5f || wh < 0.5f) continue;
                    var o = new Opening { K = Kind.Window, Floor = 0, U0 = c - ww * 0.5f, U1 = c + ww * 0.5f, V0 = sill, V1 = sill + wh, Depth = P.Recess };
                    o.Shutter = medina ? 4 : (rng.Chance(0.5f) ? 2 : 0);
                    lay.Openings.Add(o);
                }
            }

            // ---------------- upper floors
            float density = street ? 1f : medina ? 0.35f : 0.78f;
            if (s.Style == Arch.Colonial && street && f.L > 5f && s.Floors >= 3)
            {
                // Haussmann rhythm: balconies running the width of the étage noble and the top floor.
                lay.ContinuousBalconyFloors.Add(1);
                if (s.Floors >= 6 && rng.Chance(0.5f)) lay.ContinuousBalconyFloors.Add(2);
                if (s.Floors >= 5) lay.ContinuousBalconyFloors.Add(s.Floors - 1);
            }
            for (int fl = 1; fl < s.Floors; fl++)
            {
                float y0 = P.GroundH + (fl - 1) * P.FloorH;
                bool contBalc = lay.ContinuousBalconyFloors.Contains(fl);
                for (int j = 0; j < bays; j++)
                {
                    if (rng.Value > density) continue;
                    float c = (j + 0.5f) * bw;
                    float ww = s.Style == Arch.Brutalist ? bw - 0.3f : Mathf.Min(P.WinW, bw - 0.75f);
                    if (ww < 0.45f) continue;
                    var o = new Opening { K = Kind.Window, Floor = fl, Depth = P.Recess };
                    bool french = false;
                    if (s.Style == Arch.Colonial)
                    {
                        if (contBalc) french = true;
                        else if (street && rng.Chance(P.BalconyChance)) { french = true; o.Balcony = 1; }
                    }
                    else if (s.Style == Arch.ArtDeco && street && fl < s.Floors - 1 && rng.Chance(0.22f))
                    {
                        french = true; o.Balcony = 1;
                    }
                    else if (s.Style == Arch.Modernist && street && rng.Chance(P.BalconyChance) && fl < s.Floors - 1)
                    {
                        french = true; o.Balcony = 2;
                    }
                    if (french)
                    {
                        o.V0 = y0 + 0.08f;
                        o.V1 = Mathf.Min(y0 + P.Sill + P.WinH, y0 + P.FloorH - 0.55f);
                    }
                    else
                    {
                        o.V0 = y0 + P.Sill;
                        o.V1 = Mathf.Min(o.V0 + P.WinH, y0 + P.FloorH - 0.4f);
                    }
                    if (o.V1 - o.V0 < 0.4f) continue;
                    o.U0 = c - ww * 0.5f; o.U1 = c + ww * 0.5f;

                    if (rng.Chance(P.ShutterChance))
                    {
                        if (medina) o.Shutter = 4;
                        // Persiennes on Colonial windows, and on most Deco and many post-war ones too.
                        else if (s.Style == Arch.Colonial || (s.Style == Arch.ArtDeco && rng.Chance(0.6f)) || (s.Style == Arch.Modernist && rng.Chance(0.4f)))
                        {
                            float r = rng.Value;
                            o.Shutter = r < 0.58f ? 1 : r < 0.85f ? 2 : 3;
                        }
                        else o.Blind = rng.Range(0.05f, 0.85f);
                    }
                    if (rng.Chance(P.AcChance)) o.Ac = (s.Style == Arch.Colonial && o.Shutter == 1) || french ? 2 : 1;
                    if (o.Ac == 2 && french) o.Ac = 0;
                    if (rng.Chance(0.35f)) { o.Curtain = rng.Chance(0.5f) ? 1 : 2; o.CurtainFrac = rng.Range(0.25f, 0.55f); }
                    lay.Openings.Add(o);
                }
            }
            return lay;
        }

        // ================================================================ render

        static void RenderEdge(BuildingSpec s, Frame f, EdgeLayout lay, MeshBuffer mb, bool lod0)
        {
            var P = s.P; var pal = s.Pal;
            float H = s.Height;
            M wall = pal.Wall;

            if (lay.Blind)
            {
                WallQuad(mb, f, 0f, f.L, 0f, H, wall);
                if (lod0 && P.CorniceH > 0f) Cornice(s, f, mb, true);
                return;
            }
            if (lay.Curtain) { RenderCurtainWall(s, f, lay, mb, lod0); return; }

            // ---------- walls with openings (recessed only on street faces; back walls stay flat)
            bool recessed = lod0 && lay.Street;
            if (recessed)
            {
                for (int fl = 0; fl < s.Floors; fl++)
                {
                    float y0 = fl == 0 ? 0f : P.GroundH + (fl - 1) * P.FloorH;
                    float y1 = fl == 0 ? P.GroundH : y0 + P.FloorH;
                    var row = lay.Openings.FindAll(o => o.Floor == fl);
                    row.Sort((x, y) => x.U0.CompareTo(y.U0));
                    WallRow(mb, f, y0, y1, row, wall);
                }
            }
            else WallQuad(mb, f, 0f, f.L, 0f, H, wall);

            foreach (var o in lay.Openings)
            {
                if (recessed) RenderOpeningDetailed(s, f, o, mb);
                else RenderOpeningFlat(s, f, o, mb);
            }

            // ---------- facade ornament
            if (lod0) Ornament(s, f, lay, mb);
            if (P.CorniceH > 0f) Cornice(s, f, mb, lod0);
        }

        static void WallQuad(MeshBuffer mb, Frame f, float u0, float u1, float v0, float v1, M mat)
        {
            if (u1 - u0 < 1e-3f || v1 - v0 < 1e-3f) return;
            mb.Quad(mat, f.P(u0, v0, 0f), f.P(u0, v1, 0f), f.P(u1, v1, 0f), f.P(u1, v0, 0f),
                new Vector2(f.UOff + u0, v0), new Vector2(f.UOff + u1, v1));
        }

        static void WallRow(MeshBuffer mb, Frame f, float y0, float y1, List<Opening> holes, M mat)
        {
            float cur = 0f;
            foreach (var h in holes)
            {
                if (h.U0 > cur) WallQuad(mb, f, cur, h.U0, y0, y1, mat);
                WallQuad(mb, f, h.U0, h.U1, y0, h.V0, mat);
                WallQuad(mb, f, h.U0, h.U1, h.V1, y1, mat);
                cur = Mathf.Max(cur, h.U1);
            }
            if (cur < f.L) WallQuad(mb, f, cur, f.L, y0, y1, mat);
        }

        static void Reveals(MeshBuffer mb, Frame f, Opening o, M mat)
        {
            float d = o.Depth;
            mb.Face(mat, f.P(o.U0, o.VM, -d * 0.5f), f.R, Vector3.up, d * 0.5f, o.HH);
            mb.Face(mat, f.P(o.U1, o.VM, -d * 0.5f), -f.R, Vector3.up, d * 0.5f, o.HH);
            mb.Face(mat, f.P(o.UM, o.V0, -d * 0.5f), Vector3.up, f.N, o.HW, d * 0.5f);
            mb.Face(mat, f.P(o.UM, o.V1, -d * 0.5f), Vector3.down, f.N, o.HW, d * 0.5f);
        }

        /// Facade-attached box: the face against the wall is never visible, so it is skipped.
        static void FBox(MeshBuffer mb, M mat, Frame f, float u, float v, float w, float hu, float hv, float hw, bool bottom = false)
        {
            mb.Box(mat, f.P(u, v, w), f.R, Vector3.up, f.N, new Vector3(hu, hv, hw), bottom, false);
        }

        /// Flat panel parallel to the facade at depth w.
        static void FQuad(MeshBuffer mb, M mat, Frame f, float u, float v, float w, float hu, float hv)
        {
            mb.Face(mat, f.P(u, v, w), f.N, Vector3.up, hu, hv);
        }

        static void RenderOpeningDetailed(BuildingSpec s, Frame f, Opening o, MeshBuffer mb)
        {
            var pal = s.Pal;
            float d = o.Depth;
            Reveals(mb, f, o, o.K == Kind.Window || o.Arcade ? pal.Wall : M.StoneDark);
            switch (o.K)
            {
                case Kind.Window:
                {
                    mb.Face(pal.Glass, f.P(o.UM, o.VM, -d), f.N, Vector3.up, o.HW, o.HH);
                    float fz = -d + 0.015f;
                    // Joinery as thin flat strips in front of the glass (cheap, reads well).
                    FQuad(mb, pal.Frame, f, o.UM, o.V1 - 0.04f, fz, o.HW, 0.04f);
                    FQuad(mb, pal.Frame, f, o.UM, o.V0 + 0.04f, fz, o.HW, 0.04f);
                    FQuad(mb, pal.Frame, f, o.U0 + 0.04f, o.VM, fz + 0.001f, 0.04f, o.HH);
                    FQuad(mb, pal.Frame, f, o.U1 - 0.04f, o.VM, fz + 0.001f, 0.04f, o.HH);
                    if (o.HW > 0.45f) FQuad(mb, pal.Frame, f, o.UM, o.VM, fz + 0.002f, 0.025f, o.HH);
                    if (o.HH > 0.95f) FQuad(mb, pal.Frame, f, o.UM, o.V1 - 0.5f, fz + 0.002f, o.HW, 0.025f);
                    if (o.Curtain > 0)
                    {
                        float cw = o.HW * 2f * o.CurtainFrac;
                        float cu = o.Curtain == 1 ? o.U0 + cw * 0.5f : o.U1 - cw * 0.5f;
                        mb.Face(M.Curtain, f.P(cu, o.VM, -d + 0.01f), f.N, Vector3.up, cw * 0.5f, o.HH - 0.04f);
                    }
                    if (o.Blind > 0f)
                    {
                        float bh = o.HH * 2f * o.Blind;
                        mb.Face(pal.Shutter == M.ShutterBrown ? M.ShutterBrown : M.ShutterWhite,
                            f.P(o.UM, o.V1 - bh * 0.5f, -d + 0.07f), f.N, Vector3.up, o.HW - 0.01f, bh * 0.5f);
                    }
                    // Persiennes
                    float leaf = o.HW;
                    switch (o.Shutter)
                    {
                        case 1:
                            FQuad(mb, pal.Shutter, f, o.U0 - leaf * 0.5f - 0.03f, o.VM, 0.025f, leaf * 0.5f, o.HH);
                            FQuad(mb, pal.Shutter, f, o.U1 + leaf * 0.5f + 0.03f, o.VM, 0.025f, leaf * 0.5f, o.HH);
                            break;
                        case 2:
                            FQuad(mb, pal.Shutter, f, o.UM, o.VM, -0.06f, o.HW, o.HH);
                            FQuad(mb, M.FrameDark, f, o.UM, o.VM, -0.055f, 0.012f, o.HH);
                            break;
                        case 3:
                            FQuad(mb, pal.Shutter, f, o.U0 + leaf * 0.5f, o.VM, -0.06f, leaf * 0.5f, o.HH);
                            FQuad(mb, pal.Shutter, f, o.U1 + leaf * 0.5f + 0.03f, o.VM, 0.025f, leaf * 0.5f, o.HH);
                            break;
                        case 4:
                            // Medina: projecting wooden grille (mashrabiya) with a little hood.
                            FBox(mb, pal.Shutter, f, o.UM, o.VM, 0.12f, o.HW + 0.08f, o.HH + 0.08f, 0.12f);
                            FBox(mb, pal.Trim, f, o.UM, o.V1 + 0.18f, 0.16f, o.HW + 0.16f, 0.05f, 0.18f);
                            break;
                    }
                    // Sill and head
                    if (s.Style != Arch.Brutalist && s.Style != Arch.Medina && o.Balcony == 0)
                        FBox(mb, pal.Trim, f, o.UM, o.V0 - 0.04f, 0.06f, o.HW + 0.1f, 0.04f, 0.08f);
                    if (s.Style == Arch.Colonial)
                    {
                        // moulded hood with a keystone
                        FBox(mb, pal.Trim, f, o.UM, o.V1 + 0.16f, 0.08f, o.HW + 0.2f, 0.12f, 0.1f, true);
                        FBox(mb, pal.Trim, f, o.UM, o.V1 + 0.08f, 0.11f, 0.1f, 0.1f, 0.04f);
                    }
                    if (o.Balcony == 1) FrenchBalcony(mb, f, o, pal);
                    if (o.Balcony == 2) ConcreteBalcony(mb, f, o, pal, s.P);
                    if (o.Ac > 0) AcUnit(mb, f, o, s);
                    break;
                }
                case Kind.Shop:
                {
                    if (o.Arcade)
                    {
                        // Impost blocks where the arch springs, and a keystone above the bay.
                        FBox(mb, pal.Trim, f, o.U0 - 0.18f, o.V1 - 0.12f, 0.03f, 0.2f, 0.12f, 0.05f);
                        FBox(mb, pal.Trim, f, o.U1 + 0.18f, o.V1 - 0.12f, 0.03f, 0.2f, 0.12f, 0.05f);
                        FBox(mb, pal.Trim, f, o.UM, o.V1 + 0.18f, 0.06f, 0.16f, 0.2f, 0.07f);
                    }
                    float riser = 0.45f;
                    mb.Face(M.StoneDark, f.P(o.UM, riser * 0.5f, -d), f.N, Vector3.up, o.HW, riser * 0.5f);
                    float gh = o.V1 - riser;
                    mb.Face(M.GlassShop, f.P(o.UM, riser + gh * 0.5f, -d), f.N, Vector3.up, o.HW, gh * 0.5f);
                    float fz = -d + 0.04f;
                    int mull = Mathf.Max(1, Mathf.RoundToInt(o.HW * 2f / 1.5f));
                    for (int m = 0; m <= mull; m++)
                    {
                        float u = o.U0 + 0.04f + (o.HW * 2f - 0.08f) * m / mull;
                        FBox(mb, M.FrameDark, f, u, o.VM, fz, 0.04f, o.HH, 0.04f);
                    }
                    FBox(mb, M.FrameDark, f, o.UM, o.V1 - 0.6f, fz, o.HW, 0.035f, 0.04f);
                    FBox(mb, M.FrameDark, f, o.UM, riser, fz, o.HW, 0.04f, 0.05f);
                    break;
                }
                case Kind.Roller:
                {
                    mb.Face(s.Pal.Roller, f.P(o.UM, o.VM - 0.15f, -0.12f), f.N, Vector3.up, o.HW, o.HH - 0.15f,
                        new Vector2(0f, 0f));
                    FBox(mb, M.FrameAlu, f, o.UM, o.V1 - 0.15f, -0.08f, o.HW, 0.15f, 0.09f);
                    FBox(mb, M.FrameAlu, f, o.U0 + 0.04f, o.VM, -0.1f, 0.04f, o.HH, 0.05f);
                    FBox(mb, M.FrameAlu, f, o.U1 - 0.04f, o.VM, -0.1f, 0.04f, o.HH, 0.05f);
                    break;
                }
                case Kind.Door:
                {
                    float dh = Mathf.Min(o.V1, 2.45f);
                    mb.Face(pal.Door, f.P(o.UM, dh * 0.5f, -d), f.N, Vector3.up, o.HW, dh * 0.5f);
                    if (o.V1 - dh > 0.1f)
                        mb.Face(M.Glass, f.P(o.UM, (dh + o.V1) * 0.5f, -d), f.N, Vector3.up, o.HW, (o.V1 - dh) * 0.5f);
                    FBox(mb, M.FrameDark, f, o.UM, dh, -d + 0.04f, o.HW, 0.04f, 0.04f);
                    FBox(mb, M.FrameDark, f, o.UM, dh * 0.5f, -d + 0.03f, 0.02f, dh * 0.5f, 0.03f);
                    // entrance step
                    FBox(mb, M.StoneTrim, f, o.UM, 0.08f, 0.2f, o.HW + 0.2f, 0.08f, 0.2f);
                    break;
                }
                case Kind.MedinaDoor:
                {
                    mb.Face(pal.Door, f.P(o.UM, o.VM, -d), f.N, Vector3.up, o.HW, o.HH);
                    // Studded door: rows of small dark nail heads.
                    for (float v = 0.4f; v < o.V1 - 0.2f; v += 0.45f)
                        for (float u = o.U0 + 0.2f; u < o.U1 - 0.1f; u += 0.3f)
                            FBox(mb, M.FrameDark, f, u, v, -d + 0.015f, 0.025f, 0.025f, 0.015f);
                    // Stone surround with a horseshoe arch.
                    FBox(mb, M.StoneTrim, f, o.U0 - 0.12f, o.VM, 0.03f, 0.12f, o.HH, 0.04f);
                    FBox(mb, M.StoneTrim, f, o.U1 + 0.12f, o.VM, 0.03f, 0.12f, o.HH, 0.04f);
                    HalfDisk(mb, M.StoneTrim, f, o.UM, o.V1, 0.071f, o.HW + 0.24f, 12);
                    HalfDisk(mb, pal.Door, f, o.UM, o.V1, 0.072f, o.HW - 0.02f, 12);
                    break;
                }
            }

            if (o.Sign != M.Count)
            {
                FBox(mb, o.Sign, f, o.UM, o.V1 + 0.5f, 0.07f, o.HW + 0.12f, 0.32f, 0.07f);
                FBox(mb, M.FrameAlu, f, o.UM, o.V1 + 0.84f, 0.09f, o.HW + 0.14f, 0.025f, 0.09f);
            }
            if (o.Awning != M.Count) Awning(mb, f, o);
        }

        static void RenderOpeningFlat(BuildingSpec s, Frame f, Opening o, MeshBuffer mb)
        {
            M m;
            switch (o.K)
            {
                case Kind.Shop: m = M.GlassShop; break;
                case Kind.Roller: m = s.Pal.Roller; break;
                case Kind.Door: case Kind.MedinaDoor: m = s.Pal.Door; break;
                default: m = o.Shutter == 2 ? s.Pal.Shutter : s.Pal.Glass; break;
            }
            mb.Face(m, f.P(o.UM, o.VM, 0.02f), f.N, Vector3.up, o.HW, o.HH);
            if (o.Shutter == 1)
            {
                mb.Face(s.Pal.Shutter, f.P(o.U0 - o.HW * 0.5f, o.VM, 0.02f), f.N, Vector3.up, o.HW * 0.5f, o.HH);
                mb.Face(s.Pal.Shutter, f.P(o.U1 + o.HW * 0.5f, o.VM, 0.02f), f.N, Vector3.up, o.HW * 0.5f, o.HH);
            }
            if (o.Sign != M.Count)
                mb.Face(o.Sign, f.P(o.UM, o.V1 + 0.5f, 0.03f), f.N, Vector3.up, o.HW + 0.12f, 0.32f);
        }

        static void HalfDisk(MeshBuffer mb, M mat, Frame f, float u, float v, float w, float r, int seg)
        {
            int c = mb.AddVertex(f.P(u, v, w), f.N, new Vector2(u, v));
            int s0 = mb.VertexCount;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.PI * i / seg;           // 0 → right, π → left
                float uu = u + Mathf.Cos(a) * r, vv = v + Mathf.Sin(a) * r;
                mb.AddVertex(f.P(uu, vv, w), f.N, new Vector2(uu, vv));
            }
            // Points run right → over the top → left: as seen from the front that is
            // counter-clockwise, so emit (c, next, prev) to get clockwise triangles.
            for (int i = 0; i < seg; i++) mb.AddTriangle(mat, c, s0 + i + 1, s0 + i);
        }

        static void FrenchBalcony(MeshBuffer mb, Frame f, Opening o, Palette pal)
        {
            float ext = 0.3f, depth = 0.62f;
            float u0 = o.U0 - ext, u1 = o.U1 + ext, um = o.UM, hw = o.HW + ext;
            FBox(mb, pal.Trim, f, um, o.V0 - 0.09f, depth * 0.5f, hw, 0.08f, depth * 0.5f, true);
            // consoles
            FBox(mb, pal.Trim, f, u0 + 0.15f, o.V0 - 0.35f, 0.25f, 0.07f, 0.2f, 0.22f);
            FBox(mb, pal.Trim, f, u1 - 0.15f, o.V0 - 0.35f, 0.25f, 0.07f, 0.2f, 0.22f);
            Railing(mb, f, u0, u1, o.V0 - 0.01f, depth - 0.04f);
        }

        static void Railing(MeshBuffer mb, Frame f, float u0, float u1, float v, float w)
        {
            float h = 1.0f, um = (u0 + u1) * 0.5f, hw = (u1 - u0) * 0.5f;
            mb.Quad(M.Iron, f.P(u0, v, w), f.P(u0, v + h, w), f.P(u1, v + h, w), f.P(u1, v, w),
                new Vector2(u0, 0f), new Vector2(u1, 1f));
            mb.Quad(M.Iron, f.P(u0, v, 0f), f.P(u0, v + h, 0f), f.P(u0, v + h, w), f.P(u0, v, w),
                new Vector2(0f, 0f), new Vector2(w, 1f));
            mb.Quad(M.Iron, f.P(u1, v, w), f.P(u1, v + h, w), f.P(u1, v + h, 0f), f.P(u1, v, 0f),
                new Vector2(0f, 0f), new Vector2(w, 1f));
            FBox(mb, M.FrameDark, f, um, v + h, w, hw + 0.02f, 0.03f, 0.035f);
        }

        static void ConcreteBalcony(MeshBuffer mb, Frame f, Opening o, Palette pal, StyleParams P)
        {
            float hw = o.HW + 0.4f, depth = 1.1f;
            float y0 = o.V0 - 0.08f;
            FBox(mb, pal.Wall, f, o.UM, y0 - 0.1f, depth * 0.5f, hw, 0.12f, depth * 0.5f, true);
            FBox(mb, pal.Wall, f, o.UM, y0 + 0.5f, depth - 0.05f, hw, 0.5f, 0.05f);
            FBox(mb, pal.Wall, f, o.U0 - 0.35f, y0 + 0.5f, depth * 0.5f, 0.05f, 0.5f, depth * 0.5f);
            FBox(mb, pal.Wall, f, o.U1 + 0.35f, y0 + 0.5f, depth * 0.5f, 0.05f, 0.5f, depth * 0.5f);
        }

        static void AcUnit(MeshBuffer mb, Frame f, Opening o, BuildingSpec s)
        {
            float u, v;
            if (o.Ac == 2) { u = o.UM; v = o.V0 - 0.5f; }
            else
            {
                bool left = (s.Seed + o.Floor + (int)(o.U0 * 10f)) % 2 == 0;
                u = left ? o.U0 - 0.62f : o.U1 + 0.62f;
                v = o.V0 + 0.3f;
            }
            if (u < 0.5f || u > f.L - 0.5f) return;
            FBox(mb, M.AcUnit, f, u, v, 0.18f, 0.41f, 0.28f, 0.15f);
            mb.Disk(M.Metal, f.P(u + 0.08f, v, 0.335f), f.N, 0.19f, 10);
        }

        static void Awning(MeshBuffer mb, Frame f, Opening o)
        {
            float u0 = o.U0 - 0.08f, u1 = o.U1 + 0.08f;
            float top = o.V1 + 0.02f, bot = o.V1 - 0.65f, outW = 1.35f;
            mb.Quad(o.Awning, f.P(u0, bot, outW), f.P(u0, top, 0.04f), f.P(u1, top, 0.04f), f.P(u1, bot, outW),
                new Vector2(u0, 0f), new Vector2(u1, 1.5f));
            mb.Quad(o.Awning, f.P(u0, bot - 0.25f, outW), f.P(u0, bot, outW), f.P(u1, bot, outW), f.P(u1, bot - 0.25f, outW),
                new Vector2(u0, 0f), new Vector2(u1, 0.25f));
            // side cheeks
            int a = mb.AddVertex(f.P(u0, top, 0.04f), -f.R, new Vector2(0f, 1f));
            int b = mb.AddVertex(f.P(u0, bot, outW), -f.R, new Vector2(1.3f, 0.3f));
            int c = mb.AddVertex(f.P(u0, bot - 0.25f, outW), -f.R, new Vector2(1.3f, 0f));
            mb.AddTriangle(o.Awning, a, b, c);
            int d = mb.AddVertex(f.P(u1, top, 0.04f), f.R, new Vector2(0f, 1f));
            int e = mb.AddVertex(f.P(u1, bot, outW), f.R, new Vector2(1.3f, 0.3f));
            int g = mb.AddVertex(f.P(u1, bot - 0.25f, outW), f.R, new Vector2(1.3f, 0f));
            mb.AddTriangle(o.Awning, d, g, e);
        }

        static void Ornament(BuildingSpec s, Frame f, EdgeLayout lay, MeshBuffer mb)
        {
            var P = s.P; var pal = s.Pal; float H = s.Height; float L = f.L;
            switch (s.Style)
            {
                case Arch.Colonial:
                {
                    for (int fl = 1; fl < s.Floors; fl++)
                    {
                        float y = P.GroundH + (fl - 1) * P.FloorH;
                        if (fl == 1) FBox(mb, pal.Trim, f, L * 0.5f, y - 0.22f, 0.1f, L * 0.5f, 0.2f, 0.1f, true);
                        else FBox(mb, pal.Trim, f, L * 0.5f, y - 0.06f, 0.05f, L * 0.5f, 0.08f, 0.05f);
                    }
                    if (L > 6f && lay.Street)
                    {
                        float top = H - P.CorniceH - 0.35f, bottom = P.GroundH;
                        FBox(mb, pal.Trim, f, 0.25f, (top + bottom) * 0.5f, 0.04f, 0.25f, (top - bottom) * 0.5f, 0.04f);
                        FBox(mb, pal.Trim, f, L - 0.25f, (top + bottom) * 0.5f, 0.04f, 0.25f, (top - bottom) * 0.5f, 0.04f);
                        // rusticated ground floor piers
                        FBox(mb, M.StoneTrim, f, 0.3f, P.GroundH * 0.5f, 0.05f, 0.3f, P.GroundH * 0.5f, 0.05f);
                        FBox(mb, M.StoneTrim, f, L - 0.3f, P.GroundH * 0.5f, 0.05f, 0.3f, P.GroundH * 0.5f, 0.05f);
                    }
                    foreach (int fl in lay.ContinuousBalconyFloors)
                    {
                        float y = P.GroundH + (fl - 1) * P.FloorH;
                        float depth = 0.95f;
                        FBox(mb, pal.Trim, f, L * 0.5f, y - 0.01f, depth * 0.5f, L * 0.5f - 0.2f, 0.09f, depth * 0.5f, true);
                        for (float u = 0.6f; u < L - 0.4f; u += lay.BayW)
                            FBox(mb, pal.Trim, f, u, y - 0.3f, 0.3f, 0.08f, 0.22f, 0.28f);
                        Railing(mb, f, 0.25f, L - 0.25f, y + 0.08f, depth - 0.04f);
                    }
                    // frieze band under the cornice
                    if (lay.Street)
                    {
                        FBox(mb, pal.Trim, f, L * 0.5f, H - P.CorniceH - 0.1f, 0.1f, L * 0.5f, 0.1f, 0.1f, true);
                        FBox(mb, pal.Trim, f, L * 0.5f, H - P.CorniceH - 0.36f, 0.06f, L * 0.5f, 0.06f, 0.06f, true);
                    }
                    break;
                }
                case Arch.ArtDeco:
                {
                    for (int fl = 1; fl < s.Floors; fl++)
                    {
                        float y0 = P.GroundH + (fl - 1) * P.FloorH;
                        FBox(mb, pal.Trim, f, L * 0.5f, y0 + P.Sill - 0.07f, 0.035f, L * 0.5f, 0.07f, 0.035f);
                        FBox(mb, pal.Trim, f, L * 0.5f, y0 + P.Sill + P.WinH + 0.12f, 0.025f, L * 0.5f, 0.04f, 0.025f);
                    }
                    FBox(mb, pal.Trim, f, L * 0.5f, P.GroundH - 0.2f, 0.08f, L * 0.5f, 0.2f, 0.08f);
                    if (lay.Street && lay.Bays >= 2)
                    {
                        float uFin = Mathf.Round(lay.Bays * 0.5f) * lay.BayW;
                        float top = H + 1.6f;
                        FBox(mb, pal.Wall, f, uFin, (P.GroundH + top) * 0.5f, 0.22f, 0.28f, (top - P.GroundH) * 0.5f, 0.22f);
                        for (int k = 0; k < 3; k++)
                            FBox(mb, pal.Trim, f, uFin, top - 0.3f - k * 0.35f, 0.45f, 0.32f, 0.05f, 0.05f);
                    }
                    break;
                }
                case Arch.Modernist:
                {
                    for (int fl = 1; fl < s.Floors; fl++)
                    {
                        float y0 = P.GroundH + (fl - 1) * P.FloorH;
                        FBox(mb, pal.Wall, f, L * 0.5f, y0 - 0.14f, 0.18f, L * 0.5f, 0.14f, 0.18f, true);
                    }
                    for (int j = 1; j < lay.Bays; j++)
                        FBox(mb, pal.Wall, f, j * lay.BayW, (P.GroundH + H) * 0.5f, 0.2f, 0.09f, (H - P.GroundH) * 0.5f, 0.2f);
                    if (lay.Street)   // ground-floor canopy like the curved corner slabs of the 60s blocks
                        FBox(mb, pal.Wall, f, L * 0.5f, P.GroundH - 0.15f, 0.9f, L * 0.5f, 0.15f, 0.9f, true);
                    break;
                }
                case Arch.Brutalist:
                {
                    for (int fl = 1; fl < s.Floors; fl++)
                    {
                        float y0 = P.GroundH + (fl - 1) * P.FloorH;
                        FBox(mb, pal.Wall, f, L * 0.5f, y0 + P.Sill * 0.5f - 0.15f, 0.3f, L * 0.5f + 0.3f, P.Sill * 0.5f + 0.15f, 0.3f, true);
                        FBox(mb, M.ConcreteGrey, f, L * 0.5f, y0 + P.Sill + P.WinH + 0.08f, 0.18f, L * 0.5f, 0.06f, 0.18f);
                    }
                    break;
                }
                case Arch.Medina:
                {
                    // Lime-wash skirting and a slightly irregular top band.
                    FBox(mb, M.WallGrey, f, L * 0.5f, 0.35f, 0.02f, L * 0.5f, 0.35f, 0.02f);
                    break;
                }
            }
        }

        static void Cornice(BuildingSpec s, Frame f, MeshBuffer mb, bool lod0)
        {
            var P = s.P; float H = s.Height;
            M m = s.Style == Arch.Colonial ? s.Pal.Trim : s.Pal.Wall;
            float o = P.CorniceOut;
            mb.Box(m, f.P(f.L * 0.5f, H - P.CorniceH * 0.5f, o * 0.5f - 0.02f), f.R, Vector3.up, f.N,
                new Vector3(f.L * 0.5f + o, P.CorniceH * 0.5f, o * 0.5f + 0.02f), true);
        }

        static void RenderCurtainWall(BuildingSpec s, Frame f, EdgeLayout lay, MeshBuffer mb, bool lod0)
        {
            var P = s.P; float H = s.Height; float L = f.L;
            bool africa = s.Style == Arch.HotelAfrica;
            // Lobby
            WallQuad(mb, f, 0f, L, 0f, 0.4f, M.StoneDark);
            mb.Face(M.GlassShop, f.P(L * 0.5f, (0.4f + P.GroundH) * 0.5f, -0.6f), f.N, Vector3.up, L * 0.5f, (P.GroundH - 0.4f) * 0.5f);
            mb.Face(M.StoneDark, f.P(0f, P.GroundH * 0.5f, -0.3f), f.R, Vector3.up, 0.3f, P.GroundH * 0.5f);
            mb.Face(M.StoneDark, f.P(L, P.GroundH * 0.5f, -0.3f), -f.R, Vector3.up, 0.3f, P.GroundH * 0.5f);
            mb.Face(s.Pal.Wall, f.P(L * 0.5f, P.GroundH, -0.3f), Vector3.down, f.N, L * 0.5f, 0.3f);
            WallQuad(mb, f, 0f, L, P.GroundH - 0.01f, P.GroundH + 0.6f, s.Pal.Wall);
            if (lod0)
            {
                int cols = Mathf.Max(1, Mathf.RoundToInt(L / 4.5f));
                for (int c = 0; c <= cols; c++)
                    FBox(mb, s.Pal.Wall, f, Mathf.Lerp(0.3f, L - 0.3f, c / (float)cols), P.GroundH * 0.5f, -0.2f, 0.25f, P.GroundH * 0.5f, 0.25f);
                if (lay.Street) FBox(mb, s.Pal.Wall, f, L * 0.5f, P.GroundH + 0.1f, 1.2f, Mathf.Min(L * 0.5f, 6f), 0.12f, 1.2f);
            }
            // Curtain wall
            float g0 = P.GroundH + 0.6f;
            mb.Quad(s.Pal.Glass, f.P(0f, g0, 0f), f.P(0f, H, 0f), f.P(L, H, 0f), f.P(L, g0, 0f),
                new Vector2(f.UOff, g0), new Vector2(f.UOff + L, H));
            for (int fl = 1; fl < s.Floors; fl++)
            {
                float y = P.GroundH + (fl - 1) * P.FloorH + 0.6f;
                if (lod0 || fl % 3 == 0)
                    FBox(mb, africa ? M.FrameWhite : s.Pal.Frame, f, L * 0.5f, y, 0.05f, L * 0.5f, africa ? 0.09f : 0.05f, 0.07f);
            }
            if (lod0)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(L / 1.55f));
                for (int k = 1; k < n; k++)
                    FBox(mb, s.Pal.Frame, f, L * k / n, (g0 + H) * 0.5f, 0.06f, 0.035f, (H - g0) * 0.5f, 0.08f);
            }
            if (africa)
            {
                FBox(mb, M.ConcreteWhite, f, 0.6f, H * 0.5f + 0.3f, 0.2f, 0.6f, H * 0.5f + 0.3f, 0.25f);
                FBox(mb, M.ConcreteWhite, f, L - 0.6f, H * 0.5f + 0.3f, 0.2f, 0.6f, H * 0.5f + 0.3f, 0.25f);
                for (int fl = 4; fl < s.Floors; fl += 4)
                {
                    float y = P.GroundH + (fl - 1) * P.FloorH + 0.6f;
                    FBox(mb, M.ConcreteWhite, f, L * 0.5f, y, 0.22f, L * 0.5f, 0.3f, 0.25f);
                }
            }
            FBox(mb, s.Pal.Trim, f, L * 0.5f, H - 0.25f, 0.1f, L * 0.5f + 0.2f, 0.25f, 0.12f);
        }

        // ================================================================ roof

        static void Roof(BuildingSpec s, MeshBuffer mb, bool lod0)
        {
            var poly = s.Poly; float H = s.Height; var P = s.P;
            mb.Cap(s.Pal.Roof, poly, H, true);
            float ph = P.Parapet, t = 0.25f;
            if (ph > 0f)
            {
                for (int i = 0; i < poly.Count; i++)
                {
                    Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                    float L = Vector2.Distance(a, b);
                    if (L < 0.05f) continue;
                    Vector2 d = (b - a) / L;
                    var f = new Frame { A = new Vector3(a.x, 0f, a.y), R = new Vector3(d.x, 0f, d.y), N = new Vector3(d.y, 0f, -d.x), L = L };
                    M m = s.Style == Arch.GlassTower || s.Style == Arch.HotelAfrica ? s.Pal.Trim : s.Pal.Wall;
                    mb.Box(m, f.P(L * 0.5f, H + ph * 0.5f, -t * 0.5f), f.R, Vector3.up, f.N, new Vector3(L * 0.5f, ph * 0.5f, t * 0.5f));
                    if (lod0 && s.Style == Arch.Colonial)
                        FBox(mb, s.Pal.Trim, f, L * 0.5f, H + ph + 0.05f, -t * 0.5f, L * 0.5f + 0.06f, 0.05f, t * 0.5f + 0.07f);
                    if (s.Style == Arch.ArtDeco && s.Street[i] && L > 10f)
                        mb.Box(s.Pal.Wall, f.P(L * 0.5f, H + ph + 0.6f, -t * 0.5f), f.R, Vector3.up, f.N, new Vector3(L / 6f, 0.6f, t * 0.5f + 0.02f));
                }
            }
            if (lod0) RoofClutter(s, mb);
        }

        static void RoofClutter(BuildingSpec s, MeshBuffer mb)
        {
            var poly = s.Poly; float H = s.Height;
            var rng = new CityRng(s.Seed * 7 + 3);
            float area = Mathf.Abs(CityMath.SignedArea(poly));
            Vector2 ax = CityMath.PrincipalAxis(poly);
            Vector3 R = new Vector3(ax.x, 0f, ax.y);
            Vector3 F = Vector3.Cross(R, Vector3.up);
            Vector3 U = Vector3.up;
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            foreach (var p in poly) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minZ = Mathf.Min(minZ, p.y); maxZ = Mathf.Max(maxZ, p.y); }

            bool TryPoint(float margin, out Vector2 pt)
            {
                for (int k = 0; k < 14; k++)
                {
                    pt = new Vector2(rng.Range(minX, maxX), rng.Range(minZ, maxZ));
                    if (CityMath.PointInPolygon(poly, pt) && CityMath.DistToPolygonEdges(poly, pt) > margin) return true;
                }
                pt = Vector2.zero;
                return false;
            }

            bool tower = s.Style == Arch.GlassTower || s.Style == Arch.HotelAfrica || s.Floors >= 12;
            if (tower && TryPoint(4f, out var pc))
            {
                // Mechanical penthouse
                var c = new Vector3(pc.x, H + 2f, pc.y);
                mb.Box(s.Pal.Trim == M.FrameDark ? M.ConcreteGrey : M.ConcreteWhite, c, R, U, F, new Vector3(3.5f, 2f, 2.8f));
                for (int k = 0; k < 6; k++)
                    mb.Box(M.Metal, c + U * 2.05f + R * (k - 2.5f) * 1.1f, R, U, F, new Vector3(0.45f, 0.05f, 2.5f));
            }
            else if (area > 70f && s.Floors >= 3 && s.Style != Arch.Medina && TryPoint(2.2f, out var pb))
            {
                var c = new Vector3(pb.x, H + 1.25f, pb.y);
                mb.Box(s.Pal.Wall, c, R, U, F, new Vector3(1.3f, 1.25f, 1.3f));
                mb.Face(M.Door, c + F * 1.301f + U * -0.2f, F, U, 0.45f, 1.0f);
                mb.Box(s.Pal.Trim, c + U * 1.3f, R, U, F, new Vector3(1.45f, 0.07f, 1.45f));
            }

            if (s.Style == Arch.Medina && rng.Chance(0.07f) && area > 40f && TryPoint(2.5f, out var pd))
            {
                mb.Blob(M.WallWhite, new Vector3(pd.x, H + 0.2f, pd.y), new Vector3(2f, 1.6f, 2f), (int)(s.Seed % 100000), 0.02f, 2);
                return;
            }

            int count = Mathf.Clamp(Mathf.RoundToInt(area / 50f), 1, 26);
            for (int k = 0; k < count; k++)
            {
                if (!TryPoint(0.9f, out var p)) continue;
                Vector3 b = new Vector3(p.x, H, p.y);
                float r = rng.Value;
                if (r < 0.40f)
                {
                    mb.Box(M.AcUnit, b + U * 0.36f, R, U, F, new Vector3(0.45f, 0.35f, 0.22f));
                    mb.Disk(M.Metal, b + U * 0.36f + F * 0.222f, F, 0.22f, 10);
                }
                else if (r < 0.62f)
                {
                    mb.Box(M.Metal, b + U * 0.12f, R, U, F, new Vector3(0.5f, 0.12f, 0.5f));
                    mb.Cylinder(rng.Chance(0.55f) ? M.Tank : M.RollerBlue, b + U * 0.24f, U, 0.55f, 0.52f, 1.15f, 14);
                }
                else if (r < 0.80f)
                {
                    // Solar water heater: tilted collector + horizontal tank (very common on Tunis roofs)
                    Vector3 n = (U * 0.82f - F * 0.57f).normalized;
                    Vector3 fw = Vector3.Cross(R, n).normalized;
                    Vector3 c = b + U * 0.75f;
                    mb.Box(M.SolarPanel, c, R, n, fw, new Vector3(0.95f, 0.035f, 0.9f));
                    mb.Cylinder(M.Tank, c - R * 0.95f + fw * 0.95f + U * 0.35f, R, 0.28f, 0.28f, 1.9f, 12, true, true);
                    mb.BeamBetween(M.Metal, b + R * 0.8f - F * 0.6f, c + R * 0.8f + fw * 0.85f, 0.05f, 0.05f);
                    mb.BeamBetween(M.Metal, b - R * 0.8f - F * 0.6f, c - R * 0.8f + fw * 0.85f, 0.05f, 0.05f);
                }
                else if (r < 0.92f)
                {
                    mb.Cylinder(M.Metal, b, U, 0.035f, 0.035f, 1.0f, 6, false);
                    Vector3 dir = (U * 0.5f - F * 0.86f).normalized;
                    mb.Cylinder(M.Tank, b + U * 1.0f - dir * 0.12f, dir, 0.05f, 0.42f, 0.22f, 14, true, true);
                }
                else
                {
                    float h = rng.Range(2f, 4.5f);
                    mb.Cylinder(M.Metal, b, U, 0.03f, 0.02f, h, 5, false);
                    for (int c = 0; c < 3; c++)
                        mb.BeamBetween(M.Metal, b + U * (h - 0.3f - c * 0.45f) - R * (0.5f - c * 0.1f), b + U * (h - 0.3f - c * 0.45f) + R * (0.5f - c * 0.1f), 0.025f, 0.025f);
                }
            }
        }

        // ================================================================ canopy

        static void BuildCanopy(BuildingSpec s, MeshBuffer lod0, MeshBuffer lod1, MeshBuffer shell)
        {
            var poly = s.Poly;
            float h = 3.6f, t = 0.3f;
            foreach (var mb in new[] { lod0, lod1 })
            {
                if (mb == null) continue;
                mb.Cap(M.ConcreteWhite, poly, h + t, true);
                mb.Cap(M.ConcreteWhite, poly, h, false);
                for (int i = 0; i < poly.Count; i++)
                {
                    Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                    mb.Quad(M.ConcreteWhite, new Vector3(a.x, h, a.y), new Vector3(a.x, h + t, a.y), new Vector3(b.x, h + t, b.y), new Vector3(b.x, h, b.y));
                }
            }
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 c = Vector2.Lerp(poly[i], CityMath.Centroid(poly), 0.06f);
                lod0?.Cylinder(M.Metal, new Vector3(c.x, 0f, c.y), Vector3.up, 0.15f, 0.15f, h, 10, false);
                lod1?.Cylinder(M.Metal, new Vector3(c.x, 0f, c.y), Vector3.up, 0.15f, 0.15f, h, 6, false);
            }
            shell?.Cap(M.Roof, poly, h + t, true);
        }
    }
}
