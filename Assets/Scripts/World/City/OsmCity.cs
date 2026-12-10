using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Tunisia.World.City
{
    public sealed class OsmBuilding
    {
        public long Id;
        public List<Vector2> Poly;
        public JObject Tags;
        public string Name;
        public float? HeightTag;
        public float? LevelsTag;
        public string Kind;   // value of building=*
        public float Area;
    }

    public sealed class OsmRoad
    {
        public long Id;
        public string Type;      // highway=*
        public string Name;
        public List<Vector2> Pts;
        public List<long> Nodes;
        public bool Oneway;
        public int Lanes;
        public float HalfWidth;
        public bool IsCar;       // drawn as asphalt carriageway
        public bool IsArea;
    }

    public sealed class OsmCity
    {
        public readonly List<OsmBuilding> Buildings = new List<OsmBuilding>();
        public readonly List<OsmRoad> Roads = new List<OsmRoad>();
        public readonly List<Vector2> Trees = new List<Vector2>();
        public readonly List<List<Vector2>> Parks = new List<List<Vector2>>();
        public readonly List<List<Vector2>> Plazas = new List<List<Vector2>>();
        public Rect Bounds;

        /// x below this value (west of Bab Bhar) is treated as the Medina.
        public float MedinaEdgeX = -1060f;

        public bool InMedina(Vector2 p) => p.x < MedinaEdgeX;

        static readonly HashSet<string> CarTypes = new HashSet<string>
        {
            "motorway", "motorway_link", "trunk", "trunk_link", "primary", "primary_link",
            "secondary", "secondary_link", "tertiary", "tertiary_link", "residential",
            "unclassified", "living_street", "service"
        };

        public static OsmCity Parse(string json, double originLat, double originLon, Rect? clip = null)
        {
            var city = new OsmCity();
            var root = JObject.Parse(json);
            Vector2 W(double lat, double lon) => Project(lat, lon, originLat, originLon);

            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            var bounds = root["bounds"];

            foreach (var el in root["elements"])
            {
                string type = (string)el["type"];
                var tags = el["tags"] as JObject;
                if (type == "node")
                {
                    if (tags != null && (string)tags["natural"] == "tree" && el["lat"] != null)
                        city.Trees.Add(W((double)el["lat"], (double)el["lon"]));
                    continue;
                }
                if (type != "way" || tags == null || el["geometry"] == null) continue;

                var pts = new List<Vector2>();
                foreach (var g in el["geometry"])
                {
                    if (g == null || g.Type != JTokenType.Object || g["lat"] == null) continue;
                    var p = W((double)g["lat"], (double)g["lon"]);
                    pts.Add(p);
                }
                if (pts.Count < 2) continue;
                var nodes = new List<long>();
                if (el["nodes"] != null) foreach (var n in el["nodes"]) nodes.Add((long)n);

                long id = (long)el["id"];
                if (tags["building"] != null)
                {
                    if ((string)tags["building"] == "no") continue;
                    var poly = CityMath.Clean(pts);
                    if (poly.Count < 3) continue;
                    float area = Mathf.Abs(CityMath.SignedArea(poly));
                    if (area < 6f) continue;
                    var b = new OsmBuilding
                    {
                        Id = id, Poly = poly, Tags = tags, Kind = (string)tags["building"], Area = area,
                        Name = (string)tags["name:fr"] ?? (string)tags["name"],
                        HeightTag = ParseMeters((string)tags["height"]),
                        LevelsTag = ParseMeters((string)tags["building:levels"])
                    };
                    city.Buildings.Add(b);
                    foreach (var p in poly) Grow(p);
                }
                else if (tags["highway"] != null)
                {
                    string hw = (string)tags["highway"];
                    if (hw == "platform" || hw == "bus_stop" || hw == "construction" || hw == "proposed") continue;
                    bool area = (string)tags["area"] == "yes";
                    if (area)
                    {
                        var poly = CityMath.Clean(pts);
                        if (poly.Count >= 3) city.Plazas.Add(poly);
                        continue;
                    }
                    int lanes = 0;
                    if (tags["lanes"] != null) int.TryParse((string)tags["lanes"], NumberStyles.Integer, CultureInfo.InvariantCulture, out lanes);
                    var road = new OsmRoad
                    {
                        Id = id, Type = hw, Pts = pts, Nodes = nodes.Count == pts.Count ? nodes : null,
                        Name = (string)tags["name:fr"] ?? (string)tags["name"],
                        Oneway = (string)tags["oneway"] == "yes" || (string)tags["junction"] == "roundabout",
                        Lanes = lanes,
                        IsCar = CarTypes.Contains(hw) && (string)tags["layer"] != "-1" && (string)tags["tunnel"] != "yes"
                    };
                    road.HalfWidth = HalfWidth(road);
                    city.Roads.Add(road);
                    foreach (var p in pts) Grow(p);
                }
                else if (tags["leisure"] != null || (string)tags["landuse"] == "grass")
                {
                    string l = (string)tags["leisure"];
                    if (l == "park" || l == "garden" || (string)tags["landuse"] == "grass")
                    {
                        var poly = CityMath.Clean(pts);
                        if (poly.Count >= 3) city.Parks.Add(poly);
                    }
                }
            }

            void Grow(Vector2 p)
            {
                if (p.x < minX) minX = p.x; if (p.x > maxX) maxX = p.x;
                if (p.y < minZ) minZ = p.y; if (p.y > maxZ) maxZ = p.y;
            }

            var r = new Rect(minX, minZ, maxX - minX, maxZ - minZ);
            if (bounds != null)
            {
                Vector2 sw = W((double)bounds["minlat"], (double)bounds["minlon"]);
                Vector2 ne = W((double)bounds["maxlat"], (double)bounds["maxlon"]);
                r = Rect.MinMaxRect(sw.x, sw.y, ne.x, ne.y);
            }
            if (clip.HasValue)
            {
                var c = clip.Value;
                r = Rect.MinMaxRect(Mathf.Max(r.xMin, c.xMin), Mathf.Max(r.yMin, c.yMin),
                                    Mathf.Min(r.xMax, c.xMax), Mathf.Min(r.yMax, c.yMax));
            }
            city.Bounds = r;

            // Medina roads are stone-paved alleys, not asphalt carriageways.
            foreach (var road in city.Roads)
            {
                if (!road.IsCar) continue;
                bool medina = true;
                foreach (var p in road.Pts) if (!city.InMedina(p)) { medina = false; break; }
                if (medina && road.Type != "primary" && road.Type != "secondary" && road.Type != "trunk")
                {
                    road.IsCar = false;
                    road.HalfWidth = Mathf.Min(road.HalfWidth, 2.2f);
                }
            }
            return city;
        }

        /// Local metres (x = east, y = north) of a latitude/longitude, relative to the origin.
        public static Vector2 Project(double lat, double lon, double originLat, double originLon)
        {
            const double R = 6378137.0;
            double cosLat = System.Math.Cos(originLat * System.Math.PI / 180.0);
            return new Vector2(
                (float)((lon - originLon) * System.Math.PI / 180.0 * R * cosLat),
                (float)((lat - originLat) * System.Math.PI / 180.0 * R));
        }

        static float? ParseMeters(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            s = s.Replace("m", "").Replace("'", "").Replace(",", ".").Trim();
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && v > 0f) return v;
            return null;
        }

        static float HalfWidth(OsmRoad r)
        {
            const float lane = 3.3f;
            if (r.Lanes > 0 && r.IsCar)
                return (r.Lanes * lane + (r.Oneway ? 1.2f : 1.6f)) * 0.5f;
            switch (r.Type)
            {
                case "motorway": case "trunk": return r.Oneway ? 6.0f : 10f;
                case "primary": return r.Oneway ? 4.9f : 7.5f;
                case "secondary": return r.Oneway ? 4.3f : 6.5f;
                case "tertiary": return r.Oneway ? 3.9f : 5.5f;
                case "motorway_link": case "trunk_link": case "primary_link":
                case "secondary_link": case "tertiary_link": return 3.6f;
                case "residential": case "unclassified": return r.Oneway ? 3.4f : 4.2f;
                case "living_street": return 3.0f;
                case "service": return 2.6f;
                case "pedestrian": return 3.0f;
                case "footway": case "path": case "cycleway": return 1.2f;
                case "steps": return 1.5f;
                default: return 2.5f;
            }
        }

        public static bool IsMajor(OsmRoad r) =>
            r.Type == "primary" || r.Type == "secondary" || r.Type == "trunk" || r.Type == "motorway" ||
            r.Type == "primary_link" || r.Type == "secondary_link";

        /// Streets lined with arcades over the pavement.
        public static bool IsArcadeStreet(OsmRoad r) =>
            r.Name != null && (r.Name.Contains("Avenue de France") || r.Name.Contains("Charles de Gaulle") || r.Name.Contains("Rue de Rome"));

        public static bool IsAvenueBourguiba(OsmRoad r) =>
            r.Name != null && (r.Name.Contains("Bourguiba") || r.Name.Contains("بورقيبة"));
    }
}
