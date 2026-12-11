using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisia.World.City
{
    public sealed class CityContext
    {
        public Func<M, Material> Mat;
        public Action<Mesh> Persist = m => { };
        public Action<string, float> Progress = (s, p) => { };
        public Transform Root;
        public CityMaterialSet MaterialSet;
        public bool Colliders = true;
        public bool Infill = true;
    }

    public sealed class CityStats
    {
        public int OsmBuildings, InfillBuildings, Landmarks, GroundTiles, Lamps, Trees, TrafficLights;
        public long Lod0Vertices, Lod1Vertices;
        /// Café terrace chairs placed along the avenue (x/z); grouped into café POIs.
        public readonly List<Vector2> CafeSpots = new List<Vector2>();
        /// Points of interest for the PoiDatabase (OSM tags + cafés + hand-placed landmarks).
        public readonly List<CityPoi> Pois = new List<CityPoi>();
        /// Lamp heads (xyz) and light ranges (w) for the night-time StreetLightPool.
        public readonly List<Vector4> StreetLights = new List<Vector4>();
        /// Tree canopies (x/z centre, y underside, w radius) for the camera's CanopyCeiling.
        public readonly List<Vector4> Canopies = new List<Vector4>();
        /// Google Maps position of the Bourguiba equestrian statue, projected to local x/z metres.
        public Vector2 MemorialSpot;
        /// Kerbside parking (x/z, yaw in degrees, w: 0 car, 1 mobylette on the pavement, 2 double-parked).
        public readonly List<Vector4> Parking = new List<Vector4>();
        /// Textured CC0 street props (café chairs and tables, bins, planters, crates) for StreetProps.
        public readonly List<StreetPropSpot> StreetProps = new List<StreetPropSpot>();
        /// Zebra crossings (x/z centre, road heading in degrees, half road width) for the NavMesh.
        public readonly List<Vector4> Crossings = new List<Vector4>();
        public override string ToString() =>
            $"OSM buildings {OsmBuildings}, infill {InfillBuildings}, landmarks {Landmarks}, ground tiles {GroundTiles}, " +
            $"lamps {Lamps}, trees {Trees}, traffic lights {TrafficLights}, LOD0 verts {Lod0Vertices:N0}, LOD1 verts {Lod1Vertices:N0}";
    }

    /// Builds downtown Tunis (Ville Européenne, Avenue Habib Bourguiba, Place du 14 Janvier,
    /// Bab Bhar and the Medina edge) from an Overpass export.
    public static class TunisCityGenerator
    {
        public const double OriginLat = 36.800244, OriginLon = 10.1862;   // Clock tower
        public const double MemorialLatitude = 36.8001688, MemorialLongitude = 10.1856375; // Google Maps pin
        public const double South = 36.7950, West = 10.1715, North = 36.8050, East = 10.1925;
        public const float CellSize = 0.75f;
        public const float BlockSize = 192f;
        public const float MemorialClearRadius = 10f;
        public const float MemorialApproachLength = 22f;
        public const float MemorialApproachHalfWidth = 8f;
        public static Vector2 BourguibaMemorialPosition =>
            OsmCity.Project(MemorialLatitude, MemorialLongitude, OriginLat, OriginLon);

        // OSM ids of landmarks with bespoke treatment
        const long IdCathedral = 100080986, IdBabBhar = 109465243, IdHotelDuLac = 225656384,
                   IdHotelAfrica = 100081141, IdTheatre = 95130030, IdMarche = 95130058;

        public static Rect QueryRect()
        {
            double cosLat = Math.Cos(OriginLat * Math.PI / 180.0);
            const double R = 6378137.0;
            float x0 = (float)((West - OriginLon) * Math.PI / 180.0 * R * cosLat);
            float x1 = (float)((East - OriginLon) * Math.PI / 180.0 * R * cosLat);
            float z0 = (float)((South - OriginLat) * Math.PI / 180.0 * R);
            float z1 = (float)((North - OriginLat) * Math.PI / 180.0 * R);
            return Rect.MinMaxRect(x0, z0, x1, z1);
        }

        sealed class Built
        {
            public BuildingSpec Spec;
            public int OccId;
            public long OsmId;
            public bool Osm;
        }

        public static CityStats Build(string json, CityContext ctx)
        {
            var stats = new CityStats();
            ctx.Progress("Parsing OpenStreetMap", 0.02f);
            var city = OsmCity.Parse(json, OriginLat, OriginLon, QueryRect());
            var field = new StreetField(city.Bounds, CellSize);

            ctx.Progress("Rasterising streets", 0.06f);
            foreach (var r in city.Roads) field.StampRoad(r);
            field.SmoothCar(2);

            // Clock tower: centroid of the Place du 14 Janvier roundabout.
            Vector2 towerC = new Vector2(0.3f, 1.0f);
            foreach (var r in city.Roads)
            {
                if (r.Pts.Count > 8 && Vector2.Distance(r.Pts[0], r.Pts[r.Pts.Count - 1]) < 1f &&
                    Vector2.Distance(CityMath.Centroid(r.Pts), Vector2.zero) < 20f)
                { towerC = CityMath.Centroid(r.Pts); break; }
            }
            field.StampDisk(towerC, 26f, StreetField.OccReserved);
            stats.MemorialSpot = BourguibaMemorialPosition;
            field.StampDisk(stats.MemorialSpot, MemorialClearRadius, StreetField.OccReserved);
            for (float along = 5f; along < MemorialApproachLength; along += 5f)
                field.StampDisk(stats.MemorialSpot + Vector2.left * along, MemorialApproachHalfWidth, StreetField.OccReserved);
            field.StampDisk(stats.MemorialSpot + Vector2.left * MemorialApproachLength, MemorialApproachHalfWidth, StreetField.OccReserved);
            foreach (var p in city.Parks) field.StampPolygon(p, StreetField.OccReserved);
            foreach (var p in city.Plazas) field.StampPolygon(p, StreetField.OccReserved);

            // Junctions are needed for markings and to keep lots and props out of crossings.
            var junctions = StreetMesher.FindJunctions(city);

            // ------------------------------------------------ OSM buildings
            ctx.Progress("Classifying buildings", 0.12f);
            var bourguiba = new List<OsmRoad>();
            foreach (var r in city.Roads) if (r.IsCar && OsmCity.IsAvenueBourguiba(r)) bourguiba.Add(r);

            var built = new List<Built>();
            var landmarkPolys = new Dictionary<long, OsmBuilding>();
            foreach (var b in city.Buildings)
            {
                Vector2 c = CityMath.Centroid(b.Poly);
                if (!city.Bounds.Contains(c)) continue;
                if (Vector2.Distance(c, towerC) < 26f) continue;
                if (b.Id == IdCathedral || b.Id == IdBabBhar || b.Id == IdHotelDuLac)
                {
                    landmarkPolys[b.Id] = b;
                    field.StampPolygon(b.Poly, StreetField.OccReserved, 1f);
                    continue;
                }
                var spec = SpecForOsm(b, city, bourguiba);
                var bb = new Built { Spec = spec, OccId = built.Count, OsmId = b.Id, Osm = true };
                built.Add(bb);
                field.StampPolygon(b.Poly, bb.OccId);
            }
            stats.OsmBuildings = built.Count;

            // ------------------------------------------------ infill lots
            if (ctx.Infill)
            {
                ctx.Progress("Laying out infill lots", 0.18f);
                Infill(city, field, bourguiba, built);
                ctx.Progress("Filling block interiors", 0.2f);
                BlockFill(city, field, built);
            }
            stats.InfillBuildings = built.Count - stats.OsmBuildings;

            foreach (var b in built) ComputeEdgeFlags(b.Spec, b.OccId, field);

            // ------------------------------------------------ scene roots
            var root = ctx.Root;
            Transform buildingsRoot = Child(root, "Buildings");
            Transform streetsRoot = Child(root, "Streets");
            Transform propsRoot = Child(root, "StreetProps");
            Transform landmarksRoot = Child(root, "Landmarks");
            var blocks = new Dictionary<Vector2Int, Transform>();

            // ------------------------------------------------ buildings (silhouette + collider; detail is streamed)
            var streamer = buildingsRoot.gameObject.AddComponent<CityStreamer>();
            streamer.enabled = false;
            streamer.materialSet = ctx.MaterialSet;
            for (int i = 0; i < built.Count; i++)
            {
                if (i % 40 == 0) ctx.Progress($"Building architecture {i}/{built.Count}", 0.22f + 0.5f * i / built.Count);
                var s = built[i].Spec;
                var l1 = new MeshBuffer(); var sh = new MeshBuffer();
                BuildingGenerator.Build(s, null, l1, sh);
                Vector2 c = CityMath.Centroid(s.Poly);
                var key = new Vector2Int(Mathf.FloorToInt(c.x / BlockSize), Mathf.FloorToInt(c.y / BlockSize));
                if (!blocks.TryGetValue(key, out var block)) { block = Child(buildingsRoot, $"Block_{key.x}_{key.y}"); blocks[key] = block; }
                string name = (s.Name ?? $"{s.Style}") + (built[i].Osm ? $"_{built[i].OsmId}" : $"_lot{i}");
                var go = MakeLodObject(name, block, null, l1, sh, ctx, 0.11f, 0.004f);
                streamer.Register(s.ToRecord(), go.GetComponent<LODGroup>(), go.transform.Find(name + "_LOD1").GetComponent<Renderer>());
                stats.Lod1Vertices += l1.VertexCount;
            }
            streamer.enabled = true;

            // ------------------------------------------------ landmarks
            ctx.Progress("Landmarks", 0.74f);
            foreach (var kv in landmarkPolys)
            {
                var l0 = new MeshBuffer(); var l1 = new MeshBuffer(); var sh = new MeshBuffer();
                string name;
                if (kv.Key == IdCathedral)
                {
                    Landmarks.Cathedral(kv.Value.Poly, NearestBourguibaPoint(CityMath.Centroid(kv.Value.Poly), bourguiba), l0, l1, sh);
                    name = "Cathedrale_Saint_Vincent_de_Paul";
                }
                else if (kv.Key == IdBabBhar) { Landmarks.BabBhar(kv.Value.Poly, l0, l1, sh); name = "Bab_Bhar_Porte_de_France"; }
                else { Landmarks.HotelDuLac(kv.Value.Poly, l0, l1, sh); name = "Hotel_du_Lac"; }
                MakeLodObject(name, landmarksRoot, l0, l1, sh, ctx, 0.06f, 0.002f);
                stats.Landmarks++;
            }
            BuildClockTower(landmarksRoot, ctx, towerC);
            stats.Landmarks++;

            // ------------------------------------------------ ground
            ctx.Progress("Streets, kerbs and sidewalks", 0.78f);
            var ground = new Dictionary<Vector2Int, MeshBuffer>();
            StreetMesher.BuildGround(field, city, 128, ground);
            foreach (var kv in ground)
            {
                var go = MakeRendererObject($"Ground_{kv.Key.x}_{kv.Key.y}", streetsRoot, kv.Value, ctx, ShadowCastingMode.Off);
                if (ctx.Colliders) go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            }
            stats.GroundTiles = ground.Count;

            // Far ground beyond the data so the horizon never shows a void.
            var far = new MeshBuffer();
            Rect fb = city.Bounds;
            float pad = 6000f;
            far.Quad(M.Plaza, new Vector3(fb.xMin - pad, -0.03f, fb.yMin - pad), new Vector3(fb.xMin - pad, -0.03f, fb.yMax + pad),
                new Vector3(fb.xMax + pad, -0.03f, fb.yMax + pad), new Vector3(fb.xMax + pad, -0.03f, fb.yMin - pad),
                new Vector2(fb.xMin - pad, fb.yMin - pad), new Vector2(fb.xMax + pad, fb.yMax + pad));
            var farGo = MakeRendererObject("FarGround", streetsRoot, far, ctx, ShadowCastingMode.Off);
            if (ctx.Colliders) farGo.AddComponent<BoxCollider>().size = new Vector3(fb.width + pad * 2f, 0.02f, fb.height + pad * 2f);

            // ------------------------------------------------ paint
            ctx.Progress("Road markings", 0.84f);
            var paint = new TileBuffers(96f);
            StreetMesher.CrossingSink = stats.Crossings;
            try { StreetMesher.BuildMarkings(city, junctions, paint); }
            finally { StreetMesher.CrossingSink = null; }
            var paintRoot = Child(streetsRoot, "Markings");
            foreach (var kv in paint.Tiles)
            {
                var go = MakeRendererObject($"Paint_{kv.Key.x}_{kv.Key.y}", paintRoot, kv.Value, ctx, ShadowCastingMode.Off);
                AddCullLod(go, 0.06f);
            }

            // ------------------------------------------------ props
            ctx.Progress("Street furniture and trees", 0.88f);
            var props = new TileBuffers(64f);
            PropGenerator.LightSink = stats.StreetLights;
            PropGenerator.CanopySink = stats.Canopies;
            PropGenerator.PropSink = stats.StreetProps;
            try { PlaceProps(city, field, junctions, bourguiba, towerC, stats.MemorialSpot, props, stats); }
            finally { PropGenerator.LightSink = null; PropGenerator.CanopySink = null; PropGenerator.PropSink = null; }
            foreach (var kv in props.Tiles)
            {
                var go = MakeRendererObject($"Props_{kv.Key.x}_{kv.Key.y}", propsRoot, kv.Value, ctx, ShadowCastingMode.On);
                AddCullLod(go, 0.12f);
            }

            ctx.Progress("Points of interest", 0.99f);
            stats.Pois.AddRange(PoiCatalog.FromOsm(json, city, OriginLat, OriginLon));
            stats.Pois.AddRange(PoiCatalog.CafesFromSpots(stats.CafeSpots, city));
            PropGenerator.PropSink = stats.StreetProps;
            try { ShopCrates(field, stats); }
            finally { PropGenerator.PropSink = null; }

            ctx.Progress("Done", 1f);
            return stats;
        }

        // ================================================================ specs

        static BuildingSpec SpecForOsm(OsmBuilding b, OsmCity city, List<OsmRoad> bourguiba)
        {
            var rng = new CityRng(b.Id);
            Vector2 c = CityMath.Centroid(b.Poly);
            bool med = city.InMedina(c);
            float hTag = b.HeightTag ?? (b.LevelsTag.HasValue ? b.LevelsTag.Value * 3.4f : 0f);
            Arch style;
            if (b.Id == IdHotelAfrica) style = Arch.HotelAfrica;
            else if (b.Id == IdTheatre || b.Id == IdMarche) style = Arch.Colonial;
            else if (b.Kind == "roof") style = Arch.Canopy;
            else if (med) style = Arch.Medina;
            else if (hTag >= 45f || (b.LevelsTag ?? 0f) >= 14f) style = rng.Chance(0.6f) ? Arch.GlassTower : Arch.Modernist;
            else if (b.Area > 1800f) style = rng.Chance(0.4f) ? Arch.Brutalist : Arch.Modernist;
            else if (b.Kind == "church" || b.Kind == "train_station") style = Arch.Colonial;
            else style = PickStyle(c, rng, DistToRoads(c, bourguiba) < 60f);

            var P = StyleParams.For(style);
            int floors;
            if (b.Id == IdHotelAfrica) floors = 22;
            else if (b.Id == IdTheatre) floors = 5;
            else if (b.Id == IdMarche) floors = 2;
            else if (b.LevelsTag.HasValue) floors = Mathf.Max(1, Mathf.RoundToInt(b.LevelsTag.Value));
            else if (b.HeightTag.HasValue) floors = Mathf.Max(1, Mathf.RoundToInt((b.HeightTag.Value - P.GroundH) / P.FloorH) + 1);
            else floors = DefaultFloors(style, rng, DistToRoads(c, bourguiba) < 60f);
            if (style == Arch.Medina) floors = Mathf.Min(floors, 4);
            floors = Mathf.Clamp(floors, 1, 30);

            var spec = new BuildingSpec
            {
                Seed = b.Id, Name = b.Name, Poly = b.Poly, Style = style, Floors = floors, P = P,
                Pal = Palette.For(style, rng)
            };
            if (b.Id == IdTheatre) { spec.Pal.Wall = M.WallWhite; spec.Pal.Trim = M.StoneTrim; spec.Landmark = true; }
            return spec;
        }

        static Arch PickStyle(Vector2 c, CityRng rng, bool onAvenue)
        {
            float r = rng.Value;
            // The Ville Européenne is 1900-1950: Haussmann/Beaux-Arts and Art Deco, a few post-war infills.
            if (onAvenue) return r < 0.66f ? Arch.Colonial : r < 0.92f ? Arch.ArtDeco : Arch.Modernist;
            return r < 0.52f ? Arch.Colonial : r < 0.86f ? Arch.ArtDeco : r < 0.98f ? Arch.Modernist : Arch.Brutalist;
        }

        static int DefaultFloors(Arch a, CityRng rng, bool onAvenue)
        {
            switch (a)
            {
                case Arch.Colonial: return onAvenue ? rng.Range(5, 8) : rng.Range(4, 7);
                case Arch.ArtDeco: return rng.Range(4, 8);
                case Arch.Modernist: return rng.Range(5, 8);   // no taller than the blocks around it
                case Arch.Brutalist: return rng.Range(6, 10);
                case Arch.GlassTower: return rng.Range(10, 19);
                case Arch.Medina: { float r = rng.Value; return r < 0.25f ? 1 : r < 0.8f ? 2 : 3; }
                default: return 1;
            }
        }

        static float DistToRoads(Vector2 p, List<OsmRoad> roads)
        {
            float d = float.MaxValue;
            foreach (var r in roads)
                for (int i = 0; i < r.Pts.Count - 1; i++)
                    d = Mathf.Min(d, CityMath.DistToSegment(p, r.Pts[i], r.Pts[i + 1]));
            return d;
        }

        static Vector2 NearestBourguibaPoint(Vector2 p, List<OsmRoad> roads)
        {
            Vector2 best = p + Vector2.down * 30f; float bd = float.MaxValue;
            foreach (var r in roads)
                for (int i = 0; i < r.Pts.Count - 1; i++)
                {
                    Vector2 a = r.Pts[i], b = r.Pts[i + 1], ab = b - a;
                    float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                    Vector2 q = a + ab * t;
                    float d = Vector2.Distance(p, q);
                    if (d < bd) { bd = d; best = q; }
                }
            return best;
        }

        // ================================================================ infill

        static void Infill(OsmCity city, StreetField f, List<OsmRoad> bourguiba, List<Built> built)
        {
            var roads = new List<OsmRoad>();
            foreach (var r in city.Roads)
            {
                switch (r.Type)
                {
                    case "footway": case "path": case "steps": case "cycleway": case "service":
                    case "motorway": case "motorway_link": case "trunk_link": case "primary_link":
                    case "secondary_link": case "tertiary_link": continue;
                }
                roads.Add(r);
            }
            roads.Sort((a, b) => Rank(a).CompareTo(Rank(b)));

            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var r in roads)
                {
                    bool onAvenue = OsmCity.IsAvenueBourguiba(r);
                    bool arcade = OsmCity.IsArcadeStreet(r);
                    foreach (int side in new[] { 1, -1 })
                    {
                        var rng = new CityRng(r.Id * 3 + side + pass * 101);
                        for (int i = 0; i < r.Pts.Count - 1; i++)
                        {
                            Vector2 a = r.Pts[i], b = r.Pts[i + 1];
                            float len = Vector2.Distance(a, b);
                            if (len < 4f) continue;
                            Vector2 d = (b - a) / len;
                            Vector2 n = new Vector2(d.y, -d.x) * side;
                            // Median of a dual carriageway (e.g. the Bourguiba promenade): never build there.
                            if (r.Oneway && r.IsCar && side == -1)
                            {
                                Vector2 probe = (a + b) * 0.5f + n * (r.HalfWidth + 12f);
                                if (f.SampleCar(probe) < 4f) continue;
                            }
                            float s = pass == 0 ? 0.6f : 0.2f;
                            while (s < len - 3f)
                            {
                                Vector2 at = a + d * s;
                                bool med = city.InMedina(at);
                                float setback = med ? 0.15f : onAvenue ? 5.5f : r.IsCar ? 3.2f : 1.0f;
                                float w = pass == 0 ? (med ? rng.Range(5f, 9f) : rng.Range(9f, 16f)) : (med ? rng.Range(4f, 6f) : rng.Range(5.5f, 8.5f));
                                if (s + w > len) w = len - s;
                                if (w < (med ? 3.8f : 5f)) break;
                                float depth = med ? rng.Range(8f, 13f) : rng.Range(13f, 20f);
                                Vector2 origin = at + n * (r.HalfWidth + setback);
                                bool placed = false;
                                foreach (float dd in new[] { depth, depth * 0.7f, med ? 6f : 9f })
                                {
                                    if (!f.RectIsBuildable(origin, d, n, w, dd, med ? 0.05f : setback - 0.5f)) continue;
                                    var poly = CityMath.Clean(new List<Vector2> { origin, origin + d * w, origin + d * w + n * dd, origin + n * dd });
                                    long seed = r.Id * 7919 + i * 131 + (long)(s * 10f) * 7 + side * 3 + pass;
                                    var srng = new CityRng(seed);
                                    Arch style = med ? Arch.Medina : PickStyle(origin, srng, onAvenue);
                                    if (!med && dd < 11f && style == Arch.Brutalist) style = Arch.ArtDeco;
                                    var spec = new BuildingSpec
                                    {
                                        Seed = seed, Poly = poly, Style = style, P = StyleParams.For(style),
                                        Floors = DefaultFloors(style, srng, onAvenue), Pal = Palette.For(style, srng)
                                    };
                                    if (!med && OsmCity.IsMajor(r)) spec.Floors = Mathf.Max(spec.Floors, 5);
                                    if (!med && arcade && pass == 0 && style != Arch.Brutalist)
                                    {
                                        spec.Arcade = true;
                                        spec.Floors = Mathf.Max(spec.Floors, 4);
                                    }
                                    var bb = new Built { Spec = spec, OccId = built.Count };
                                    built.Add(bb);
                                    f.StampPolygon(poly, bb.OccId);
                                    placed = true;
                                    break;
                                }
                                s += placed ? w : 1.2f;
                            }
                        }
                    }
                }
            }
        }

        /// Fills block interiors: dense courtyard houses in the Medina, lower back-buildings
        /// around light-courts in the Ville Européenne. Leaves some courts open.
        static void BlockFill(OsmCity city, StreetField f, List<Built> built)
        {
            Rect b = city.Bounds;
            var rng = new CityRng(4242);
            for (float z = b.yMin + 4f; z < b.yMax - 4f; z += 5f)
            {
                for (float x = b.xMin + 4f; x < b.xMax - 4f; x += 5f)
                {
                    var o = new Vector2(x + rng.Range(-1f, 1f), z + rng.Range(-1f, 1f));
                    bool med = city.InMedina(o);
                    if (f.OccAt(o) != StreetField.OccFree) continue;
                    float minStreet = med ? 0.6f : 3.6f;
                    if (f.SampleAny(o) < minStreet) continue;
                    if (!med && rng.Chance(0.3f)) continue;   // keep light-courts
                    float w = med ? rng.Range(6f, 10f) : rng.Range(9f, 15f);
                    float d = med ? rng.Range(6f, 10f) : rng.Range(9f, 14f);
                    bool placed = false;
                    foreach (float k in new[] { 1f, 0.75f, 0.55f })
                    {
                        if (!f.RectIsBuildable(o, Vector2.right, Vector2.up, w * k, d * k, minStreet)) continue;
                        var poly = CityMath.Clean(new List<Vector2> { o, o + Vector2.right * w * k, o + new Vector2(w * k, d * k), o + Vector2.up * d * k });
                        long seed = (long)(x * 1000f) * 31 + (long)(z * 1000f);
                        var srng = new CityRng(seed);
                        float sr = srng.Value;
                        Arch style = med ? Arch.Medina : sr < 0.4f ? Arch.Colonial : sr < 0.85f ? Arch.ArtDeco : Arch.Modernist;
                        int floors = med ? DefaultFloors(Arch.Medina, srng, false) : srng.Range(3, 6);
                        var spec = new BuildingSpec
                        {
                            Seed = seed, Poly = poly, Style = style, P = StyleParams.For(style), Floors = floors,
                            Pal = Palette.For(style, srng)
                        };
                        var bb = new Built { Spec = spec, OccId = built.Count };
                        built.Add(bb);
                        f.StampPolygon(poly, bb.OccId);
                        placed = true;
                        break;
                    }
                    if (placed) x += w * 0.5f;
                }
            }
        }

        static int Rank(OsmRoad r)
        {
            if (OsmCity.IsAvenueBourguiba(r)) return 0;
            switch (r.Type)
            {
                case "primary": return 1; case "secondary": return 2; case "tertiary": return 3;
                case "residential": case "unclassified": case "living_street": return 4;
                case "pedestrian": return 5;
                default: return 6;
            }
        }

        static void ComputeEdgeFlags(BuildingSpec s, int selfId, StreetField f)
        {
            int n = s.Poly.Count;
            s.Street = new bool[n]; s.Party = new bool[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = s.Poly[i], b = s.Poly[(i + 1) % n];
                float L = Vector2.Distance(a, b);
                if (L < 0.05f) continue;
                Vector2 d = (b - a) / L, nrm = new Vector2(d.y, -d.x);
                int hits = 0;
                foreach (float t in new[] { 0.2f, 0.5f, 0.8f })
                {
                    int occ = f.OccAt(a + (b - a) * t + nrm * 0.6f);
                    if (occ >= 0 && occ != selfId) hits++;
                }
                s.Party[i] = hits >= 2;
                s.Street[i] = !s.Party[i] && f.SampleAny((a + b) * 0.5f + nrm * 1.0f) < 10f;
            }
        }

        // ================================================================ props

        static bool IsMemorialClearance(Vector2 p, Vector2 memorial)
        {
            var offset = p - memorial;
            if (offset.sqrMagnitude < MemorialClearRadius * MemorialClearRadius) return true;
            float along = Mathf.Clamp(-offset.x, 0f, MemorialApproachLength);
            if (along <= 0f) return false;
            var nearest = memorial + Vector2.left * along;
            return (p - nearest).sqrMagnitude < MemorialApproachHalfWidth * MemorialApproachHalfWidth;
        }

        static void PlaceProps(OsmCity city, StreetField f, StreetMesher.Junctions j, List<OsmRoad> bourguiba,
                               Vector2 towerC, Vector2 memorial, TileBuffers props, CityStats stats)
        {
            var taken = new List<Vector2>();
            bool NearMemorial(Vector2 p) => IsMemorialClearance(p, memorial);
            bool Free(Vector2 p, float minDist)
            {
                if (NearMemorial(p)) return false;
                foreach (var t in taken) if ((t - p).sqrMagnitude < minDist * minDist) return false;
                return true;
            }
            bool NearJunction(Vector2 p, float extra)
            {
                foreach (var kv in j.Pos)
                    if ((kv.Value - p).sqrMagnitude < (j.Radius[kv.Key] + extra) * (j.Radius[kv.Key] + extra)) return true;
                return false;
            }
            Vector3 At(Vector2 p) => new Vector3(p.x, StreetMesher.CurbH, p.y);
            bool NearTower(Vector2 p) => Vector2.Distance(p, towerC) < 34f;

            // ---- traffic lights at major junctions
            foreach (var r in city.Roads)
            {
                if (!r.IsCar || r.Nodes == null) continue;
                for (int i = 0; i < r.Nodes.Count; i++)
                {
                    long id = r.Nodes[i];
                    if (!j.Pos.ContainsKey(id) || !j.Major[id]) continue;
                    if (NearTower(j.Pos[id]) || NearMemorial(j.Pos[id])) continue;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int k = i + side;
                        if (k < 0 || k >= r.Pts.Count) continue;
                        if (r.Oneway && side == 1) continue;   // traffic leaves the junction on this branch
                        Vector2 away = (r.Pts[k] - r.Pts[i]);
                        float segLen = away.magnitude;
                        if (segLen < j.Radius[id] + 4f) continue;
                        away /= segLen;
                        Vector2 approach = -away;
                        Vector2 right = new Vector2(approach.y, -approach.x);
                        Vector2 p = r.Pts[i] + away * (j.Radius[id] + 1.2f) + right * (r.HalfWidth + 0.6f);
                        float sd = f.SampleCar(p);
                        if (sd < 0.15f || sd > 3f || f.OccAt(p) >= 0 || !Free(p, 3f)) continue;
                        PropGenerator.TrafficLight(props.At(p), At(p), new Vector3(away.x, 0f, away.y));
                        taken.Add(p);
                        stats.TrafficLights++;
                    }
                }
            }

            // ---- street lamps, avenue lamps, trees, cafés, bunting
            foreach (var r in city.Roads)
            {
                if (!r.IsCar || r.Type == "service" || r.HalfWidth < 2.8f) continue;
                if (city.InMedina(r.Pts[0])) continue;
                bool avenue = OsmCity.IsAvenueBourguiba(r) && r.Oneway;
                bool major = OsmCity.IsMajor(r);
                var rng = new CityRng(r.Id * 13);
                float lampSpacing = avenue ? 20f : major ? 27f : 33f;
                float acc = 0f, nextLamp = lampSpacing * 0.5f, nextTree = 4f, nextCafe = 3f, nextBunting = 16f;
                float nextPark = 3f, nextFurniture = rng.Range(8f, 20f);
                // Room to park along the kerb without blocking the lane: the lane runs down the middle of
                // a one-way street, or at most 2.6 m right of centre on a two-way one.
                bool canPark = !avenue && (r.Oneway ? r.HalfWidth >= 3.4f : r.HalfWidth >= 5.6f);
                for (int i = 0; i < r.Pts.Count - 1; i++)
                {
                    Vector2 a = r.Pts[i], b = r.Pts[i + 1];
                    float len = Vector2.Distance(a, b);
                    if (len < 0.5f) { acc += len; continue; }
                    Vector2 d = (b - a) / len;
                    Vector2 right = new Vector2(d.y, -d.x), left = -right;
                    for (float s = 0f; s < len; s += 1f)
                    {
                        float g = acc + s;
                        Vector2 c = a + d * s;
                        if (NearJunction(c, 5f) || NearTower(c) || NearMemorial(c)) continue;

                        if (g >= nextLamp)
                        {
                            nextLamp = g + lampSpacing;
                            if (avenue)
                            {
                                Vector2 pm = c + left * (r.HalfWidth + 4.6f);
                                if (f.SampleCar(pm) > 1.5f && f.OccAt(pm) < 0 && Free(pm, 4f))
                                { PropGenerator.AvenueLamp(props.At(pm), At(pm), true); taken.Add(pm); stats.Lamps++; }
                                Vector2 ps = c + right * (r.HalfWidth + 0.7f);
                                if (InSidewalk(f, ps) && Free(ps, 4f))
                                { PropGenerator.AvenueLamp(props.At(ps), At(ps), false); taken.Add(ps); stats.Lamps++; }
                            }
                            else
                            {
                                foreach (int side in major && !r.Oneway ? new[] { 1, -1 } : new[] { 1 })
                                {
                                    Vector2 nn = right * side;
                                    Vector2 p = c + nn * (r.HalfWidth + 0.6f);
                                    if (!InSidewalk(f, p) || !Free(p, 5f)) continue;
                                    PropGenerator.StreetLamp(props.At(p), At(p), new Vector3(-nn.x, 0f, -nn.y));
                                    taken.Add(p); stats.Lamps++;
                                }
                            }
                        }

                        if (g >= nextTree)
                        {
                            if (avenue)
                            {
                                nextTree = g + 6.5f;
                                foreach (float off in new[] { 2.3f, 7.4f })
                                {
                                    Vector2 p = c + left * (r.HalfWidth + off);
                                    if (f.SampleCar(p) < 1.2f || f.OccAt(p) >= 0 || !Free(p, 3.2f)) continue;
                                    PropGenerator.Ficus(props.At(p), At(p), (int)(p.x * 31 + p.y * 17), 1.08f);
                                    taken.Add(p); stats.Trees++;
                                }
                            }
                            else if (major || r.Type == "tertiary" || r.Type == "residential" || r.Type == "unclassified")
                            {
                                // Ficus shade on side streets too, a little sparser.
                                nextTree = g + (major || r.Type == "tertiary" ? rng.Range(9f, 13f) : rng.Range(12f, 17f));
                                foreach (int side in r.Oneway ? new[] { 1 } : new[] { 1, -1 })
                                {
                                    Vector2 nn = right * side;
                                    Vector2 p = c + nn * (r.HalfWidth + 1.5f);
                                    if (!rng.Chance(0.65f) || !InSidewalk(f, p) || !Free(p, 4f)) continue;
                                    bool tight = f.OccAt(c + nn * (r.HalfWidth + 3.6f)) >= 0;
                                    PropGenerator.Ficus(props.At(p), At(p), (int)(p.x * 31 + p.y * 17), tight ? 0.62f : 0.9f);
                                    taken.Add(p); stats.Trees++;
                                }
                            }
                            else nextTree = g + 1000f;
                        }

                        if (canPark && g >= nextPark)
                        {
                            nextPark = g + 5.6f;
                            foreach (int side in r.Oneway ? new[] { 1, -1 } : new[] { 1, -1 })
                            {
                                if (NearJunction(c, 11f)) break;
                                Vector2 nn = right * side;
                                Vector2 p = c + nn * (r.HalfWidth - 1.1f);
                                if (NearMemorial(p)) continue;
                                var prng = new CityRng((long)(p.x * 97f) * 31 + (long)(p.y * 89f));
                                if (!prng.Chance(0.7f)) continue;
                                // Two-way: cars on the left kerb face the other way.
                                Vector2 dir = !r.Oneway && side == -1 ? -d : d;
                                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                                stats.Parking.Add(new Vector4(p.x, p.y, yaw, 0f));
                                // Now and then someone double-parks with the hazards on.
                                if (r.Oneway && r.HalfWidth >= 5.2f && prng.Chance(0.06f))
                                {
                                    Vector2 q = p - nn * 2.1f;
                                    if (!NearMemorial(q)) stats.Parking.Add(new Vector4(q.x, q.y, yaw, 2f));
                                }
                            }
                        }

                        if (g >= nextFurniture)
                        {
                            // Street furniture on the pavement: bins, bollards, planters, a mobylette, a
                            // kiosk or a bus shelter on the bigger roads.
                            nextFurniture = g + rng.Range(14f, 26f);
                            foreach (int side in r.Oneway ? new[] { 1, -1 } : new[] { 1, -1 })
                            {
                                Vector2 nn = right * side;
                                Vector2 p = c + nn * (r.HalfWidth + 0.9f);
                                if (!InSidewalk(f, p) || !Free(p, 2.2f)) continue;
                                Vector3 toRoad = new Vector3(-nn.x, 0f, -nn.y);
                                float pick = rng.Value;
                                if (major && pick < 0.08f && InSidewalk(f, c + nn * (r.HalfWidth + 2.2f)) && Free(p, 4.5f))
                                    PropGenerator.BusShelter(props.At(p), At(c + nn * (r.HalfWidth + 1.6f)), toRoad);
                                else if (pick < 0.16f && InSidewalk(f, c + nn * (r.HalfWidth + 2.4f)) && Free(p, 4f))
                                    PropGenerator.Kiosk(props.At(p), At(c + nn * (r.HalfWidth + 1.8f)), toRoad, rng.Chance(0.5f) ? M.SignRed : M.SignBlue);
                                else if (pick < 0.4f) PropGenerator.Bin(props.At(p), At(p));
                                else if (pick < 0.58f) { foreach (float t in new[] { -1.6f, 0f, 1.6f }) PropGenerator.Bollard(props.At(p), At(p + d * t)); }
                                else if (pick < 0.7f) PropGenerator.Planter(props.At(p), At(p), (int)(p.x * 13 + p.y * 7));
                                else if (pick < 0.86f)
                                {
                                    float yaw = Mathf.Atan2(-nn.x, -nn.y) * Mathf.Rad2Deg + rng.Range(-25f, 25f);
                                    stats.Parking.Add(new Vector4(p.x, p.y, yaw, 1f));
                                }
                                else continue;
                                taken.Add(p);
                            }
                        }

                        if (g >= nextCafe)
                        {
                            // Terraces line Bourguiba; elsewhere a café spills onto the pavement now and then.
                            nextCafe = g + (avenue ? rng.Range(4.5f, 7f) : rng.Range(16f, 30f));
                            Vector2 p = c + right * (r.HalfWidth + 2.9f);
                            if (rng.Chance(avenue ? 0.5f : 0.3f) && f.SampleCar(p) > 2.2f && f.OccAt(p) < 0 && f.OccAt(p + right * 1.6f) != StreetField.OccFree && Free(p, 2.6f))
                            {
                                PropGenerator.CafeSet(props.At(p), At(p), (int)(g * 7), rng.Chance(0.7f) ? M.AwningGreen : M.AwningRed);
                                taken.Add(p); stats.CafeSpots.Add(p);
                            }
                        }

                        if (avenue && g >= nextBunting)
                        {
                            nextBunting = g + 30f;
                            Vector2 pa = c + left * (r.HalfWidth + 0.8f), pb = c + right * (r.HalfWidth + 0.8f);
                            if (!NearMemorial(pa) && !NearMemorial(pb) && f.SampleCar(pa) > 0.3f && f.SampleCar(pb) > 0.3f)
                            {
                                var mb = props.At(c);
                                PropGenerator.Pole(mb, At(pa), 7.6f);
                                PropGenerator.Pole(mb, At(pb), 7.6f);
                                PropGenerator.Bunting(mb, At(pa) + Vector3.up * 7.4f, At(pb) + Vector3.up * 7.4f, 0.9f);
                            }
                        }
                    }
                    acc += len;
                }
            }

            // ---- OSM trees
            foreach (var t in city.Trees)
            {
                if (!city.Bounds.Contains(t) || f.SampleCar(t) < 0.8f || f.OccAt(t) >= 0 || !Free(t, 3f) || NearTower(t)) continue;
                PropGenerator.Ficus(props.At(t), At(t), (int)(t.x * 31 + t.y * 17), 0.85f);
                taken.Add(t); stats.Trees++;
            }

            // ---- parks and gardens
            foreach (var park in city.Parks)
            {
                float area = Mathf.Abs(CityMath.SignedArea(park));
                Vector2 c = CityMath.Centroid(park);
                var mb = props.At(c);
                mb.Cap(M.Grass, park, StreetMesher.CurbH + 0.06f, true);
                for (int i = 0; i < park.Count; i++)
                {
                    Vector2 a = park[i], b = park[(i + 1) % park.Count];
                    mb.BeamBetween(M.Curb, new Vector3(a.x, StreetMesher.CurbH + 0.1f, a.y), new Vector3(b.x, StreetMesher.CurbH + 0.1f, b.y), 0.16f, 0.2f, false);
                }
                var rng = new CityRng((long)(c.x * 1000 + c.y));
                int count = Mathf.Clamp(Mathf.RoundToInt(area / 140f), 0, 40);
                float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
                foreach (var p in park) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minZ = Mathf.Min(minZ, p.y); maxZ = Mathf.Max(maxZ, p.y); }
                for (int k = 0; k < count * 3 && count > 0; k++)
                {
                    var p = new Vector2(rng.Range(minX, maxX), rng.Range(minZ, maxZ));
                    if (!CityMath.PointInPolygon(park, p) || CityMath.DistToPolygonEdges(park, p) < 1.5f || !Free(p, 4.5f)) continue;
                    var pos = new Vector3(p.x, StreetMesher.CurbH + 0.06f, p.y);
                    if (rng.Chance(0.35f)) PropGenerator.Palm(props.At(p), pos, (int)(p.x * 13 + p.y * 7));
                    else PropGenerator.Ficus(props.At(p), pos, (int)(p.x * 13 + p.y * 7), rng.Range(0.8f, 1.2f), false);
                    taken.Add(p); stats.Trees++;
                    if (--count <= 0) break;
                }
            }

            // ---- paved squares: shade trees in pits and benches beneath them
            foreach (var plaza in city.Plazas)
            {
                Vector2 c = CityMath.Centroid(plaza);
                if (NearTower(c)) continue;
                float area = Mathf.Abs(CityMath.SignedArea(plaza));
                var rng = new CityRng((long)(c.x * 733 + c.y * 37));
                float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
                foreach (var p in plaza) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minZ = Mathf.Min(minZ, p.y); maxZ = Mathf.Max(maxZ, p.y); }
                // regular grid of trees reads as a designed square, like Place de l'Indépendance
                float step = 9f;
                for (float x = minX + step * 0.5f; x < maxX; x += step)
                    for (float z = minZ + step * 0.5f; z < maxZ; z += step)
                    {
                        var p = new Vector2(x + rng.Range(-0.8f, 0.8f), z + rng.Range(-0.8f, 0.8f));
                        if (!CityMath.PointInPolygon(plaza, p) || CityMath.DistToPolygonEdges(plaza, p) < 2.5f) continue;
                        if (f.SampleCar(p) < 1.5f || !Free(p, 6f)) continue;
                        PropGenerator.Ficus(props.At(p), At(p), (int)(p.x * 11 + p.y * 3), rng.Range(0.85f, 1.1f));
                        taken.Add(p); stats.Trees++;
                        if (rng.Chance(0.45f))
                        {
                            var bp = p + new Vector2(2.2f, 0f);
                            if (f.SampleCar(bp) > 1f && Free(bp, 1.5f))
                                PropGenerator.Bench(props.At(bp), At(bp), rng.Chance(0.5f) ? Vector3.forward : Vector3.back);
                        }
                    }
                if (area > 1500f && f.SampleCar(c) > 3f && Free(c, 6f))
                {
                    PropGenerator.AvenueLamp(props.At(c), At(c), true);
                    taken.Add(c);
                }
            }

            // ---- Place du 14 Janvier: palms on the island, flag strings radiating from the tower
            {
                var mb = props.At(towerC);
                // Rings are phased so nothing stands on the south axis (spawn / camera sightline).
                for (int k = 0; k < 10; k++)
                {
                    if (k == 5) continue;   // keep the westward promenade to the statue clear
                    float a = k / 10f * Mathf.PI * 2f;
                    Vector2 p = towerC + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 21.5f;
                    PropGenerator.Palm(mb, At(p), 500 + k);
                    stats.Trees++;
                }
                for (int k = 0; k < 12; k++)
                {
                    float a = (k + 0.5f) / 12f * Mathf.PI * 2f;
                    Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Vector2 p = towerC + dir * 24f;
                    PropGenerator.AvenueLamp(mb, At(p), k % 2 == 0);
                    PropGenerator.Pole(mb, At(p) + new Vector3(dir.x, 0f, dir.y) * 0.4f, 8.2f);
                    Vector3 from = new Vector3(towerC.x, 19.5f, towerC.y) + new Vector3(dir.x, 0f, dir.y) * 1.55f;
                    PropGenerator.Bunting(mb, from, At(p) + new Vector3(dir.x, 0f, dir.y) * 0.4f + Vector3.up * 8f, 1.4f, 0.9f);
                    stats.Lamps++;
                }
            }
        }

        /// Crates of produce and bottles stacked on the pavement beside shops and the market.
        static void ShopCrates(StreetField f, CityStats stats)
        {
            foreach (var poi in stats.Pois)
            {
                if (poi.type != PoiType.Shop && poi.type != PoiType.Market && poi.type != PoiType.Supermarket) continue;
                Vector3 outward = poi.position - poi.center; outward.y = 0f;
                if (outward.sqrMagnitude < 0.01f) continue;
                outward.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, outward);
                int stacks = poi.type == PoiType.Market ? 4 : 1;
                int seed = poi.id != null ? poi.id.GetHashCode() : (int)(poi.position.x * 13f);
                int placed = 0;
                foreach (float s in new[] { 1.6f, -1.6f, 2.8f, -2.8f, 4.0f, -4.0f, 5.2f, -5.2f })
                {
                    Vector3 c = poi.position + side * s;
                    var ground = new Vector2(c.x, c.z);
                    if (!InSidewalk(f, ground) || IsMemorialClearance(ground, stats.MemorialSpot)) continue;
                    PropGenerator.CrateStack(new Vector3(c.x, StreetMesher.CurbH, c.z), side, seed + placed * 7919);
                    if (++placed >= stacks) break;
                }
            }
        }

        static bool InSidewalk(StreetField f, Vector2 p)
        {
            float sd = f.SampleCar(p);
            return sd > 0.2f && sd < 3.2f && f.OccAt(p) == StreetField.OccFree;
        }

        // ================================================================ objects

        static void BuildClockTower(Transform parent, CityContext ctx, Vector2 c2)
        {
            var c = new Vector3(c2.x, 0f, c2.y);
            var o = Landmarks.ClockTower(c, StreetMesher.CurbH);
            var root = new GameObject("Horloge_Place_du_14_Janvier_2011");
            root.transform.SetParent(parent, false);
            var body = MakeRendererObject("Tower_and_Fountain", root.transform, o.Static, ctx, ShadowCastingMode.On);
            if (ctx.Colliders)
            {
                var col = new MeshBuffer();
                col.Cylinder(M.FountainStone, c, Vector3.up, 17.3f, 17.3f, StreetMesher.CurbH + 0.61f, 32, true);
                Landmarks.TaperedPrism(col, M.TowerGranite, c, 0f, 31f, 4.3f, 2.6f);
                var cm = col.ToCollisionMesh("ClockTower_Collision");
                ctx.Persist(cm);
                body.AddComponent<MeshCollider>().sharedMesh = cm;
            }
            MakeRendererObject("Fountain_Water", root.transform, o.Water, ctx, ShadowCastingMode.Off);

            var hourMesh = o.HourHand.ToMesh("ClockTower_HourHand", out var hm);
            var minMesh = o.MinuteHand.ToMesh("ClockTower_MinuteHand", out var mm);
            ctx.Persist(hourMesh); ctx.Persist(minMesh);
            var hands = root.AddComponent<ClockHands>();
            var hours = new List<Transform>(); var minutes = new List<Transform>();
            for (int i = 0; i < o.DialCenters.Count; i++)
            {
                var pivot = new GameObject($"Dial_{i}");
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.position = o.DialCenters[i];
                pivot.transform.rotation = Quaternion.LookRotation(o.DialNormals[i], Vector3.up);
                hours.Add(HandObject("Hour", pivot.transform, hourMesh, hm, ctx));
                minutes.Add(HandObject("Minute", pivot.transform, minMesh, mm, ctx));
            }
            hands.hourHands = hours.ToArray();
            hands.minuteHands = minutes.ToArray();
        }

        static Transform HandObject(string name, Transform parent, Mesh mesh, M[] mats, CityContext ctx)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = Array.ConvertAll(mats, m => ctx.Mat(m));
            return go.transform;
        }

        static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.isStatic = true;
            return go.transform;
        }

        static GameObject MakeRendererObject(string name, Transform parent, MeshBuffer mb, CityContext ctx, ShadowCastingMode shadows)
        {
            var mesh = mb.ToMesh(name, out var mats);
            ctx.Persist(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = Array.ConvertAll(mats, m => ctx.Mat(m));
            mr.shadowCastingMode = shadows;
            return go;
        }

        static void AddCullLod(GameObject go, float screenHeight)
        {
            var lg = go.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(screenHeight, new Renderer[] { go.GetComponent<Renderer>() }) });
            lg.RecalculateBounds();
        }

        static GameObject MakeLodObject(string name, Transform parent, MeshBuffer l0, MeshBuffer l1, MeshBuffer shell,
                                        CityContext ctx, float lod0Screen, float cullScreen)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.isStatic = true;
            var r1 = MakeRendererObject(name + "_LOD1", root.transform, l1, ctx, ShadowCastingMode.On).GetComponent<Renderer>();
            var lg = root.AddComponent<LODGroup>();
            if (l0 != null)
            {
                var r0 = MakeRendererObject(name + "_LOD0", root.transform, l0, ctx, ShadowCastingMode.On).GetComponent<Renderer>();
                lg.SetLODs(new[] { new LOD(lod0Screen, new[] { r0 }), new LOD(cullScreen, new[] { r1 }) });
            }
            else lg.SetLODs(new[] { new LOD(cullScreen, new[] { r1 }) });
            lg.RecalculateBounds();
            if (ctx.Colliders && !shell.IsEmpty)
            {
                var col = shell.ToCollisionMesh(name + "_Col");
                ctx.Persist(col);
                root.AddComponent<MeshCollider>().sharedMesh = col;
            }
            return root;
        }
    }
}
