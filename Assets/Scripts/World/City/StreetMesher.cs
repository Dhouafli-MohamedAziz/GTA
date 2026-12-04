using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Turns the carriageway distance field into ground geometry:
    /// asphalt at y = 0, raised sidewalks with granite kerbs (true vertical faces),
    /// cobbles in the Medina, plus lane paint and zebra crossings.
    public static class StreetMesher
    {
        public const float CurbH = 0.15f;
        public const float CurbW = 0.30f;

        struct PV { public Vector2 P; public float V; public PV(Vector2 p, float v) { P = p; V = v; } }

        public static void BuildGround(StreetField f, OsmCity city, int tileCells, Dictionary<Vector2Int, MeshBuffer> outTiles)
        {
            int tilesX = Mathf.CeilToInt((f.W - 1) / (float)tileCells);
            int tilesZ = Mathf.CeilToInt((f.H - 1) / (float)tileCells);
            var poly = new List<PV>(8);
            for (int tz = 0; tz < tilesZ; tz++)
            {
                for (int tx = 0; tx < tilesX; tx++)
                {
                    var mb = new MeshBuffer();
                    int x0 = tx * tileCells, z0 = tz * tileCells;
                    int x1 = Mathf.Min(f.W - 1, x0 + tileCells), z1 = Mathf.Min(f.H - 1, z0 + tileCells);
                    // Row runs of uniform cells, merged vertically into rectangles.
                    var open = new Dictionary<(int, int, int, M), int>();
                    var rowRuns = new List<(int, int, int, M)>();
                    for (int z = z0; z <= z1; z++)
                    {
                        rowRuns.Clear();
                        if (z < z1)
                        {
                            int runStart = -1; int runKind = -1; M runMat = M.Asphalt;
                            for (int x = x0; x <= x1; x++)
                            {
                                int kind = -1; M mat = M.Asphalt;
                                if (x < x1)
                                {
                                    float a = f.CarSd[z * f.W + x], b = f.CarSd[z * f.W + x + 1];
                                    float c = f.CarSd[(z + 1) * f.W + x], d = f.CarSd[(z + 1) * f.W + x + 1];
                                    Vector2 cp = f.CellPos(x, z);
                                    if (a < 0f && b < 0f && c < 0f && d < 0f) { kind = 0; mat = M.Asphalt; }
                                    else if (a >= CurbW && b >= CurbW && c >= CurbW && d >= CurbW)
                                    {
                                        kind = 1; mat = city.InMedina(cp) ? M.Cobble : M.Sidewalk;
                                    }
                                    else
                                    {
                                        kind = 2;
                                        EmitBoundaryCell(mb, f, city, x, z, a, b, c, d, poly);
                                    }
                                }
                                bool continueRun = runStart >= 0 && kind == runKind && mat == runMat && kind != 2;
                                if (!continueRun)
                                {
                                    if (runStart >= 0) rowRuns.Add((runStart, x, runKind, runMat));
                                    runStart = (kind == 0 || kind == 1) ? x : -1;
                                    runKind = kind; runMat = mat;
                                }
                            }
                        }
                        var current = new HashSet<(int, int, int, M)>(rowRuns);
                        var closed = new List<(int, int, int, M)>();
                        foreach (var kv in open) if (!current.Contains(kv.Key)) closed.Add(kv.Key);
                        foreach (var k in closed)
                        {
                            EmitRect(mb, f, k.Item1, k.Item2, open[k], z, k.Item3, k.Item4);
                            open.Remove(k);
                        }
                        foreach (var r in rowRuns) if (!open.ContainsKey(r)) open[r] = z;
                    }
                    if (!mb.IsEmpty) outTiles[new Vector2Int(tx, tz)] = mb;
                }
            }
        }

        static void EmitRect(MeshBuffer mb, StreetField f, int xs, int xe, int zs, int ze, int kind, M mat)
        {
            Vector2 p0 = f.CellPos(xs, zs), p1 = f.CellPos(xe, ze);
            float y = kind == 0 ? 0f : CurbH;
            var bl = new Vector3(p0.x, y, p0.y);
            var tl = new Vector3(p0.x, y, p1.y);
            var tr = new Vector3(p1.x, y, p1.y);
            var br = new Vector3(p1.x, y, p0.y);
            mb.Quad(mat, bl, tl, tr, br, p0, p1);
        }

        static void EmitBoundaryCell(MeshBuffer mb, StreetField f, OsmCity city, int x, int z,
                                     float a, float b, float c, float d, List<PV> scratch)
        {
            Vector2 p00 = f.CellPos(x, z), p10 = f.CellPos(x + 1, z), p11 = f.CellPos(x + 1, z + 1), p01 = f.CellPos(x, z + 1);
            var sq = new List<PV> { new PV(p00, a), new PV(p10, b), new PV(p11, d), new PV(p01, c) };
            M walk = city.InMedina(p00) ? M.Cobble : M.Sidewalk;

            Fan(mb, Clip(sq, 0f, true), 0f, M.Asphalt);
            Fan(mb, Clip(Clip(sq, 0f, false), CurbW, true), CurbH, M.Curb);
            Fan(mb, Clip(sq, CurbW, false), CurbH, walk);

            // Vertical kerb face along the zero contour.
            var cross = new List<Vector2>(4);
            for (int i = 0; i < 4; i++)
            {
                PV s = sq[i], e = sq[(i + 1) % 4];
                if ((s.V < 0f) != (e.V < 0f))
                {
                    float t = s.V / (s.V - e.V);
                    cross.Add(Vector2.Lerp(s.P, e.P, t));
                }
            }
            for (int i = 0; i + 1 < cross.Count; i += 2)
            {
                Vector2 p = cross[i], q = cross[i + 1];
                Vector2 dir = q - p;
                if (dir.sqrMagnitude < 1e-6f) continue;
                Vector2 nrm = new Vector2(dir.y, -dir.x).normalized;
                Vector2 mid = (p + q) * 0.5f;
                float ahead = Bilinear(sq, mid + nrm * 0.05f, p00, f.Cell);
                float behind = Bilinear(sq, mid - nrm * 0.05f, p00, f.Cell);
                if (ahead > behind) { var tmp = p; p = q; q = tmp; }   // face must look at the road
                mb.Quad(M.Curb,
                    new Vector3(p.x, -0.02f, p.y), new Vector3(p.x, CurbH, p.y),
                    new Vector3(q.x, CurbH, q.y), new Vector3(q.x, -0.02f, q.y));
            }
        }

        static float Bilinear(List<PV> sq, Vector2 p, Vector2 p00, float cell)
        {
            float tx = Mathf.Clamp01((p.x - p00.x) / cell), tz = Mathf.Clamp01((p.y - p00.y) / cell);
            // sq order: 00, 10, 11, 01
            return Mathf.Lerp(Mathf.Lerp(sq[0].V, sq[1].V, tx), Mathf.Lerp(sq[3].V, sq[2].V, tx), tz);
        }

        static List<PV> Clip(List<PV> poly, float t, bool keepBelow)
        {
            var o = new List<PV>(poly.Count + 2);
            if (poly.Count == 0) return o;
            for (int i = 0; i < poly.Count; i++)
            {
                PV cur = poly[i], prev = poly[(i + poly.Count - 1) % poly.Count];
                bool inCur = keepBelow ? cur.V < t : cur.V >= t;
                bool inPrev = keepBelow ? prev.V < t : prev.V >= t;
                if (inCur)
                {
                    if (!inPrev) o.Add(Lerp(prev, cur, t));
                    o.Add(cur);
                }
                else if (inPrev) o.Add(Lerp(prev, cur, t));
            }
            return o;
        }

        static PV Lerp(PV a, PV b, float t)
        {
            float k = Mathf.Abs(b.V - a.V) < 1e-6f ? 0.5f : (t - a.V) / (b.V - a.V);
            return new PV(Vector2.Lerp(a.P, b.P, k), t);
        }

        static void Fan(MeshBuffer mb, List<PV> poly, float y, M mat)
        {
            if (poly.Count < 3) return;
            int s = mb.VertexCount;
            foreach (var pv in poly) mb.AddVertex(new Vector3(pv.P.x, y, pv.P.y), Vector3.up, pv.P);
            for (int i = 1; i < poly.Count - 1; i++) mb.AddTriangle(mat, s, s + i + 1, s + i);
        }

        // ------------------------------------------------------------------ paint

        public sealed class Junctions
        {
            public readonly Dictionary<long, Vector2> Pos = new Dictionary<long, Vector2>();
            public readonly Dictionary<long, float> Radius = new Dictionary<long, float>();
            public readonly Dictionary<long, bool> Major = new Dictionary<long, bool>();
        }

        public static Junctions FindJunctions(OsmCity city)
        {
            var count = new Dictionary<long, int>();
            var interior = new HashSet<long>();
            var hw = new Dictionary<long, float>();
            var major = new Dictionary<long, bool>();
            var pos = new Dictionary<long, Vector2>();
            foreach (var r in city.Roads)
            {
                if (!r.IsCar || r.Nodes == null) continue;
                var seen = new HashSet<long>();
                for (int i = 0; i < r.Nodes.Count; i++)
                {
                    long n = r.Nodes[i];
                    if (!seen.Add(n)) continue;
                    count[n] = count.TryGetValue(n, out int c) ? c + 1 : 1;
                    if (i > 0 && i < r.Nodes.Count - 1) interior.Add(n);
                    hw[n] = Mathf.Max(hw.TryGetValue(n, out float h) ? h : 0f, r.HalfWidth);
                    major[n] = (major.TryGetValue(n, out bool mj) && mj) || OsmCity.IsMajor(r);
                    pos[n] = r.Pts[i];
                }
            }
            var j = new Junctions();
            foreach (var kv in count)
            {
                bool isJ = kv.Value >= 3 || (kv.Value == 2 && interior.Contains(kv.Key));
                if (!isJ) continue;
                j.Pos[kv.Key] = pos[kv.Key];
                j.Radius[kv.Key] = hw[kv.Key] + 1.0f;
                j.Major[kv.Key] = major[kv.Key];
            }
            return j;
        }

        public static void BuildMarkings(OsmCity city, Junctions j, TileBuffers tiles)
        {
            foreach (var r in city.Roads)
            {
                if (!r.IsCar || r.Type == "service" || r.Type == "living_street") continue;
                if (city.InMedina(r.Pts[0]) && city.InMedina(r.Pts[r.Pts.Count - 1])) continue;
                var jpts = new List<Vector2>(); var jrad = new List<float>();
                if (r.Nodes != null)
                    foreach (long n in r.Nodes)
                        if (j.Pos.TryGetValue(n, out var p)) { jpts.Add(p); jrad.Add(j.Radius[n]); }

                float width = r.HalfWidth * 2f;
                if (r.Oneway)
                {
                    int lanes = r.Lanes > 0 ? r.Lanes : Mathf.Max(1, Mathf.RoundToInt((width - 1.2f) / 3.3f));
                    float lw = (width - 1.0f) / lanes;
                    for (int k = 1; k < lanes; k++)
                        Line(r, -r.HalfWidth + 0.5f + lw * k, 0.13f, 3f, 6f, jpts, jrad, tiles);
                    if (width >= 7f)
                    {
                        Line(r, -r.HalfWidth + 0.45f, 0.14f, 1f, 0f, jpts, jrad, tiles);
                        Line(r, r.HalfWidth - 0.45f, 0.14f, 1f, 0f, jpts, jrad, tiles);
                    }
                }
                else if (width >= 6.4f)
                {
                    bool major = OsmCity.IsMajor(r);
                    if (major)
                    {
                        Line(r, -0.12f, 0.12f, 1f, 0f, jpts, jrad, tiles);
                        Line(r, 0.12f, 0.12f, 1f, 0f, jpts, jrad, tiles);
                    }
                    else Line(r, 0f, 0.12f, 3f, 5f, jpts, jrad, tiles);
                }

                if (r.Nodes != null && width >= 5f && r.Type != "motorway" && r.Type != "motorway_link")
                {
                    for (int i = 0; i < r.Nodes.Count; i++)
                    {
                        if (!j.Pos.ContainsKey(r.Nodes[i])) continue;
                        float jr = j.Radius[r.Nodes[i]];
                        if (i > 0) Zebra(r, i, i - 1, jr, tiles);
                        if (i < r.Nodes.Count - 1) Zebra(r, i, i + 1, jr, tiles);
                    }
                }
            }
        }

        static void Line(OsmRoad r, float offset, float lineW, float dash, float gap,
                         List<Vector2> jpts, List<float> jrad, TileBuffers tiles)
        {
            float period = dash + gap;
            float acc = 0f;
            const float step = 0.5f;
            for (int i = 0; i < r.Pts.Count - 1; i++)
            {
                Vector2 a = r.Pts[i], b = r.Pts[i + 1];
                float len = Vector2.Distance(a, b);
                if (len < 0.01f) continue;
                Vector2 dir = (b - a) / len;
                Vector2 right = new Vector2(dir.y, -dir.x);
                for (float s = 0f; s < len; s += step)
                {
                    float segLen = Mathf.Min(step, len - s);
                    float phase = gap <= 0f ? 0f : (acc + s) % period;
                    if (phase <= dash)
                    {
                        Vector2 c = a + dir * (s + segLen * 0.5f) + right * offset;
                        bool nearJ = false;
                        for (int k = 0; k < jpts.Count; k++)
                            if (Vector2.Distance(c, jpts[k]) < jrad[k] + 4.5f) { nearJ = true; break; }
                        if (!nearJ)
                            tiles.At(c).Face(M.Marking, new Vector3(c.x, 0.012f, c.y), Vector3.up,
                                new Vector3(dir.x, 0f, dir.y), lineW * 0.5f, segLen * 0.5f + 0.01f);
                    }
                }
                acc += len;
            }
        }

        /// When set, every zebra crossing is recorded as (centre x, centre z, road heading in
        /// degrees, half the road width) so the pedestrian NavMesh can make crossings cheap.
        public static List<Vector4> CrossingSink;
        /// Half the length of a zebra stripe along the road (its stripes are 3 m long).
        public const float ZebraHalfLength = 1.5f;

        static void Zebra(OsmRoad r, int node, int toward, float jr, TileBuffers tiles)
        {
            Vector2 j = r.Pts[node];
            Vector2 n = r.Pts[toward];
            float segLen = Vector2.Distance(j, n);
            float dist = jr + 2.2f;
            if (segLen < dist + 3.5f) return;
            Vector2 dir = (n - j) / segLen;
            Vector2 perp = new Vector2(dir.y, -dir.x);
            Vector2 c = j + dir * dist;
            CrossingSink?.Add(new Vector4(c.x, c.y, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, r.HalfWidth));
            float usable = r.HalfWidth * 2f - 0.8f;
            int count = Mathf.FloorToInt(usable / 1.0f);
            float start = -usable * 0.5f + 0.25f;
            var mb = tiles.At(c);
            var d3 = new Vector3(dir.x, 0f, dir.y);
            for (int i = 0; i < count; i++)
            {
                Vector2 sc = c + perp * (start + i * 1.0f + 0.25f);
                mb.Face(M.Marking, new Vector3(sc.x, 0.013f, sc.y), Vector3.up, d3, 0.25f, 1.5f);
            }
            // Stop line before the crossing (traffic approaching the junction).
            // Right-hand traffic: on two-way streets only the approaching half gets the line.
            Vector2 sl = c + dir * 2.2f;
            if (r.Oneway)
                mb.Face(M.Marking, new Vector3(sl.x, 0.013f, sl.y), Vector3.up, d3, r.HalfWidth - 0.4f, 0.2f);
            else
            {
                Vector2 half = sl - perp * (r.HalfWidth * 0.5f);
                mb.Face(M.Marking, new Vector3(half.x, 0.013f, half.y), Vector3.up, d3, r.HalfWidth * 0.5f - 0.3f, 0.2f);
            }
        }
    }
}
