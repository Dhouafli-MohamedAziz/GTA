using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// 2D polygon helpers. Polygons live on the XZ plane as Vector2(x, z).
    public static class CityMath
    {
        public static float SignedArea(IList<Vector2> p)
        {
            float a = 0f;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 c = p[i], n = p[(i + 1) % p.Count];
                a += c.x * n.y - n.x * c.y;
            }
            return a * 0.5f;
        }

        public static Vector2 Centroid(IList<Vector2> p)
        {
            Vector2 c = Vector2.zero;
            for (int i = 0; i < p.Count; i++) c += p[i];
            return p.Count > 0 ? c / p.Count : c;
        }

        public static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        public static bool PointInPolygon(IList<Vector2> poly, Vector2 pt)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                Vector2 a = poly[i], b = poly[j];
                if ((a.y > pt.y) != (b.y > pt.y) &&
                    pt.x < (b.x - a.x) * (pt.y - a.y) / (b.y - a.y + 1e-9f) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        public static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 > 1e-9f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        public static float DistToPolygonEdges(IList<Vector2> poly, Vector2 p)
        {
            float d = float.MaxValue;
            for (int i = 0; i < poly.Count; i++)
                d = Mathf.Min(d, DistToSegment(p, poly[i], poly[(i + 1) % poly.Count]));
            return d;
        }

        /// Removes duplicate closing point, near-duplicate vertices and collinear points; makes CCW.
        public static List<Vector2> Clean(List<Vector2> src)
        {
            var p = new List<Vector2>(src);
            if (p.Count > 1 && Vector2.Distance(p[0], p[p.Count - 1]) < 0.05f) p.RemoveAt(p.Count - 1);
            for (int i = p.Count - 1; i > 0 && p.Count > 3; i--)
                if (Vector2.Distance(p[i], p[i - 1]) < 0.25f) p.RemoveAt(i);
            bool changed = true;
            while (changed && p.Count > 3)
            {
                changed = false;
                for (int i = 0; i < p.Count && p.Count > 3; i++)
                {
                    Vector2 a = p[(i + p.Count - 1) % p.Count], b = p[i], c = p[(i + 1) % p.Count];
                    Vector2 ab = (b - a), bc = (c - b);
                    if (ab.magnitude < 1e-4f || bc.magnitude < 1e-4f ||
                        Mathf.Abs(Cross(ab.normalized, bc.normalized)) < 0.02f && Vector2.Dot(ab, bc) > 0f)
                    {
                        p.RemoveAt(i);
                        changed = true;
                        break;
                    }
                }
            }
            if (SignedArea(p) < 0f) p.Reverse();
            return p;
        }

        /// Ear clipping for a CCW polygon. Returns triangles wound clockwise when seen from +Y
        /// (Unity front faces for an upward-facing cap).
        public static List<int> Triangulate(IList<Vector2> p)
        {
            var idx = new List<int>();
            for (int i = 0; i < p.Count; i++) idx.Add(i);
            var tris = new List<int>();
            int guard = 0;
            while (idx.Count > 3 && guard++ < 20000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i + idx.Count - 1) % idx.Count];
                    int ib = idx[i];
                    int ic = idx[(i + 1) % idx.Count];
                    Vector2 a = p[ia], b = p[ib], c = p[ic];
                    if (Cross(b - a, c - b) <= 0f) continue;
                    bool inside = false;
                    for (int j = 0; j < idx.Count; j++)
                    {
                        int k = idx[j];
                        if (k == ia || k == ib || k == ic) continue;
                        if (PointInTriangle(p[k], a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    tris.Add(ia); tris.Add(ic); tris.Add(ib);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped)
                {
                    // Degenerate remainder: fan it so the cap is never left open.
                    for (int i = 1; i < idx.Count - 1; i++) { tris.Add(idx[0]); tris.Add(idx[i + 1]); tris.Add(idx[i]); }
                    return tris;
                }
            }
            if (idx.Count == 3) { tris.Add(idx[0]); tris.Add(idx[2]); tris.Add(idx[1]); }
            return tris;
        }

        static bool PointInTriangle(Vector2 pt, Vector2 a, Vector2 b, Vector2 c)
        {
            return Cross(b - a, pt - a) >= 0f && Cross(c - b, pt - b) >= 0f && Cross(a - c, pt - c) >= 0f;
        }

        /// Principal axis of a footprint (direction of the longest edge weighted by length).
        public static Vector2 PrincipalAxis(IList<Vector2> p)
        {
            Vector2 best = Vector2.right;
            float bestLen = 0f;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 e = p[(i + 1) % p.Count] - p[i];
                if (e.magnitude > bestLen) { bestLen = e.magnitude; best = e.normalized; }
            }
            return best;
        }

        public static Vector3 X0Z(Vector2 v, float y = 0f) => new Vector3(v.x, y, v.y);

        /// Deterministic hash → [0,1).
        public static float Hash01(long seed, int salt)
        {
            unchecked
            {
                ulong h = (ulong)seed * 0x9E3779B97F4A7C15UL ^ (ulong)(salt + 0x632BE5AB) * 0xC2B2AE3D27D4EB4FUL;
                h ^= h >> 31; h *= 0xBF58476D1CE4E5B9UL; h ^= h >> 27;
                return (h >> 40) / (float)(1UL << 24);
            }
        }
    }

    /// Small deterministic RNG (xorshift) so that every rebuild produces the same city.
    public sealed class CityRng
    {
        ulong s;
        public CityRng(long seed) { s = (ulong)seed * 0x9E3779B97F4A7C15UL + 0x1234567UL; if (s == 0) s = 1; Next(); Next(); }
        public ulong Next() { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return s; }
        public float Value => (Next() >> 40) / (float)(1UL << 24);
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Range(int a, int bExclusive) => a + (int)(Value * (bExclusive - a) * 0.99999f);
        public bool Chance(float p) => Value < p;
        public T Pick<T>(IList<T> list) => list[Range(0, list.Count)];
    }
}
