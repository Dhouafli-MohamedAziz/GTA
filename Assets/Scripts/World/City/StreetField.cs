using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Raster fields over the city:
    ///  - CarSd : signed distance to the nearest carriageway edge (negative = on asphalt)
    ///  - AnySd : signed distance to the edge of any way (roads, pedestrian streets, alleys)
    ///  - Occ   : 1 m occupancy grid (buildings, lots, parks, plazas, landmarks)
    public sealed class StreetField
    {
        public const float MaxDist = 8f;
        public const int OccFree = -1;
        public const int OccReserved = -2;

        public readonly float Cell;
        public readonly Vector2 Origin;
        public readonly int W, H;
        public readonly float[] CarSd;
        public readonly float[] AnySd;

        public readonly Vector2 OccOrigin;
        public readonly int OW, OH;
        public readonly int[] Occ;

        public StreetField(Rect bounds, float cell)
        {
            Cell = cell;
            Origin = bounds.min;
            W = Mathf.CeilToInt(bounds.width / cell) + 1;
            H = Mathf.CeilToInt(bounds.height / cell) + 1;
            CarSd = new float[W * H];
            AnySd = new float[W * H];
            for (int i = 0; i < CarSd.Length; i++) { CarSd[i] = MaxDist; AnySd[i] = MaxDist; }

            OccOrigin = bounds.min;
            OW = Mathf.CeilToInt(bounds.width) + 1;
            OH = Mathf.CeilToInt(bounds.height) + 1;
            Occ = new int[OW * OH];
            for (int i = 0; i < Occ.Length; i++) Occ[i] = OccFree;
        }

        public Vector2 CellPos(int x, int z) => Origin + new Vector2(x * Cell, z * Cell);

        public void StampRoad(OsmRoad r)
        {
            for (int i = 0; i < r.Pts.Count - 1; i++)
            {
                StampSegment(r.Pts[i], r.Pts[i + 1], r.HalfWidth, r.IsCar);
            }
        }

        void StampSegment(Vector2 a, Vector2 b, float hw, bool car)
        {
            float reach = hw + MaxDist;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach - Origin.x) / Cell));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + reach - Origin.x) / Cell));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - reach - Origin.y) / Cell));
            int z1 = Mathf.Min(H - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + reach - Origin.y) / Cell));
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float d = CityMath.DistToSegment(CellPos(x, z), a, b) - hw;
                    int i = z * W + x;
                    if (d < AnySd[i]) AnySd[i] = d;
                    if (car && d < CarSd[i]) CarSd[i] = d;
                }
            }
        }

        /// Light blur on the carriageway field so kerb corners get a believable radius.
        public void SmoothCar(int passes)
        {
            var tmp = new float[CarSd.Length];
            for (int p = 0; p < passes; p++)
            {
                for (int z = 0; z < H; z++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        float s = 0f; int n = 0;
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            int zz = z + dz; if (zz < 0 || zz >= H) continue;
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int xx = x + dx; if (xx < 0 || xx >= W) continue;
                                s += CarSd[zz * W + xx]; n++;
                            }
                        }
                        tmp[z * W + x] = s / n;
                    }
                }
                System.Array.Copy(tmp, CarSd, tmp.Length);
            }
        }

        public float SampleCar(Vector2 p) => Sample(CarSd, p);
        public float SampleAny(Vector2 p) => Sample(AnySd, p);

        float Sample(float[] f, Vector2 p)
        {
            float fx = (p.x - Origin.x) / Cell, fz = (p.y - Origin.y) / Cell;
            int x = Mathf.FloorToInt(fx), z = Mathf.FloorToInt(fz);
            if (x < 0 || z < 0 || x >= W - 1 || z >= H - 1) return MaxDist;
            float tx = fx - x, tz = fz - z;
            float a = f[z * W + x], b = f[z * W + x + 1], c = f[(z + 1) * W + x], d = f[(z + 1) * W + x + 1];
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
        }

        // ------------------------------------------------------------ occupancy

        public int OccAt(Vector2 p)
        {
            int x = Mathf.FloorToInt(p.x - OccOrigin.x), z = Mathf.FloorToInt(p.y - OccOrigin.y);
            if (x < 0 || z < 0 || x >= OW || z >= OH) return OccReserved;
            return Occ[z * OW + x];
        }

        public void StampPolygon(IList<Vector2> poly, int value, float grow = 0f)
        {
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            foreach (var p in poly)
            {
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minZ = Mathf.Min(minZ, p.y); maxZ = Mathf.Max(maxZ, p.y);
            }
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX - grow - OccOrigin.x));
            int x1 = Mathf.Min(OW - 1, Mathf.CeilToInt(maxX + grow - OccOrigin.x));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(minZ - grow - OccOrigin.y));
            int z1 = Mathf.Min(OH - 1, Mathf.CeilToInt(maxZ + grow - OccOrigin.y));
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    var c = new Vector2(OccOrigin.x + x + 0.5f, OccOrigin.y + z + 0.5f);
                    bool inside = CityMath.PointInPolygon(poly, c) ||
                                  grow > 0f && CityMath.DistToPolygonEdges(poly, c) <= grow;
                    if (inside && (Occ[z * OW + x] == OccFree || value == OccReserved)) Occ[z * OW + x] = value;
                }
            }
        }

        public void StampDisk(Vector2 c, float r, int value)
        {
            StampPolygon(Circle(c, r, 24), value);
        }

        public static List<Vector2> Circle(Vector2 c, float r, int seg)
        {
            var l = new List<Vector2>(seg);
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                l.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            return l;
        }

        /// True if every 1 m sample of the oriented rectangle is free and off the streets.
        public bool RectIsBuildable(Vector2 origin, Vector2 along, Vector2 inward, float width, float depth,
                                    float minStreetDist)
        {
            for (float u = 0.4f; u < width - 0.3f; u += 0.9f)
            {
                for (float v = 0.4f; v < depth - 0.3f; v += 0.9f)
                {
                    Vector2 p = origin + along * u + inward * v;
                    if (OccAt(p) != OccFree) return false;
                    if (SampleAny(p) < minStreetDist) return false;
                }
            }
            return true;
        }
    }
}
