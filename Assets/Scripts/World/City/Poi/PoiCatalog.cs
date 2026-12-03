using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Builds the list of points of interest from the OpenStreetMap export (amenity, shop, tourism
    /// and historic tags), plus the café terraces the generator places and a few hand-placed
    /// landmarks. Business names are replaced by generic ones (design guardrail: no real brands);
    /// public monuments keep their real names.
    public static class PoiCatalog
    {
        const long IdHotelDuLac = 225656384;   // modelled as a landmark, so it keeps its name

        /// Landmarks the OSM export does not tag.
        public static readonly CityPoi[] HandPlaced =
        {
            new CityPoi
            {
                id = "landmark_clock_tower", type = PoiType.Landmark,
                nameFr = "L'Horloge du 14 Janvier", nameAr = "ساعة 14 جانفي",
                position = new Vector3(-34f, 0f, -9.5f), center = Vector3.zero, schedule = PoiSchedule.Always
            },
        };

        public static List<CityPoi> FromOsm(string json, OsmCity city, double originLat, double originLon)
        {
            var pois = new List<CityPoi>();
            var root = JObject.Parse(json);
            foreach (var el in root["elements"])
            {
                var tags = el["tags"] as JObject;
                if (tags == null || !TryClassify(tags, out PoiType type)) continue;

                Vector2 center;
                List<Vector2> poly = null;
                if ((string)el["type"] == "node" && el["lat"] != null)
                    center = OsmCity.Project((double)el["lat"], (double)el["lon"], originLat, originLon);
                else if ((string)el["type"] == "way" && el["geometry"] != null)
                {
                    poly = new List<Vector2>();
                    foreach (var g in el["geometry"])
                        if (g != null && g.Type == JTokenType.Object && g["lat"] != null)
                            poly.Add(OsmCity.Project((double)g["lat"], (double)g["lon"], originLat, originLon));
                    if (poly.Count == 0) continue;
                    center = CityMath.Centroid(poly);
                }
                else continue;
                if (!city.Bounds.Contains(center)) continue;

                long osmId = (long)el["id"];
                bool keepName = KeepsRealName(type) || osmId == IdHotelDuLac;
                string realFr = (string)tags["name:fr"] ?? (string)tags["name"];
                string realAr = (string)tags["name:ar"];
                Vector2 front = Frontage(center, poly, city.Roads);
                pois.Add(new CityPoi
                {
                    id = $"osm_{osmId}", osmId = osmId, type = type,
                    nameFr = keepName && realFr != null ? realFr : GenericFr(type),
                    nameAr = keepName && realAr != null ? realAr : GenericAr(type),
                    position = new Vector3(front.x, 0f, front.y),
                    center = new Vector3(center.x, 0f, center.y),
                    medina = city.InMedina(center),
                    schedule = PoiSchedule.DefaultFor(type)
                });
            }
            foreach (var p in HandPlaced)
                pois.Add(Clone(p));
            return pois;
        }

        /// Groups the generator's café chairs into one café per terrace (spots closer than mergeDistance).
        public static List<CityPoi> CafesFromSpots(IList<Vector2> spots, OsmCity city, float mergeDistance = 14f)
        {
            var cafes = new List<CityPoi>();
            var clusters = new List<List<Vector2>>();
            foreach (var s in spots)
            {
                List<Vector2> home = null;
                foreach (var c in clusters)
                    if (Vector2.Distance(c[c.Count - 1], s) < mergeDistance) { home = c; break; }
                if (home == null) clusters.Add(home = new List<Vector2>());
                home.Add(s);
            }
            for (int i = 0; i < clusters.Count; i++)
            {
                Vector2 c = CityMath.Centroid(clusters[i]);
                cafes.Add(new CityPoi
                {
                    id = $"cafe_{i:00}", type = PoiType.Cafe,
                    nameFr = CafeNames[i % CafeNames.Length].fr, nameAr = CafeNames[i % CafeNames.Length].ar,
                    position = new Vector3(c.x, 0f, c.y), center = new Vector3(c.x, 0f, c.y),
                    medina = city.InMedina(c), schedule = PoiSchedule.DefaultFor(PoiType.Cafe)
                });
            }
            return cafes;
        }

        // Fictional café names (none of these is a real café on the avenue).
        static readonly (string fr, string ar)[] CafeNames =
        {
            ("Café El Kharja", "قهوة الخرجة"), ("Café Yasmine", "قهوة الياسمين"), ("Café des Cousins", "قهوة ولاد العم"),
            ("Café El Houma", "قهوة الحومة"), ("Café Chkobba", "قهوة الشكبة"), ("Café du Ficus", "قهوة الفيكوس"),
            ("Café Bambalouni", "قهوة البمبالوني"), ("Café Capucin", "قهوة الكابوسان"), ("Café Les Étourneaux", "قهوة الزرزور"),
            ("Café Ahla w Sahla", "قهوة أهلا وسهلا"),
        };

        public static bool TryClassify(JObject tags, out PoiType type)
        {
            string amenity = (string)tags["amenity"], shop = (string)tags["shop"];
            string tourism = (string)tags["tourism"], historic = (string)tags["historic"];
            type = PoiType.Landmark;
            switch (amenity)
            {
                case "cafe": type = PoiType.Cafe; return true;
                case "restaurant": case "fast_food": type = PoiType.Restaurant; return true;
                case "marketplace": type = PoiType.Market; return true;
                case "bank": type = PoiType.Bank; return true;
                case "post_office": type = PoiType.PostOffice; return true;
                case "theatre": type = PoiType.Theatre; return true;
                case "cinema": type = PoiType.Cinema; return true;
                case "school": type = PoiType.School; return true;
                case "bus_station": type = PoiType.BusStation; return true;
                case "parking": type = PoiType.Parking; return true;
                case "place_of_worship":
                    type = (string)tags["religion"] == "muslim" ? PoiType.Mosque : PoiType.Church; return true;
            }
            if (shop != null)
            {
                type = shop == "florist" ? PoiType.FlowerKiosk
                     : shop == "supermarket" ? PoiType.Supermarket
                     : shop == "mall" ? PoiType.Mall : PoiType.Shop;
                return true;
            }
            if (tourism == "hotel" || tourism == "guest_house" || tourism == "hostel") { type = PoiType.Hotel; return true; }
            if (historic != null)
            {
                type = historic == "city_gate" ? PoiType.Gate : historic == "church" ? PoiType.Church : PoiType.Landmark;
                return true;
            }
            return false;
        }

        static bool KeepsRealName(PoiType t) =>
            t == PoiType.Market || t == PoiType.Theatre || t == PoiType.Mosque || t == PoiType.Church ||
            t == PoiType.Landmark || t == PoiType.Gate;

        public static string GenericFr(PoiType t)
        {
            switch (t)
            {
                case PoiType.Cafe: return "Café";
                case PoiType.FlowerKiosk: return "Kiosque à fleurs";
                case PoiType.Market: return "Marché";
                case PoiType.Restaurant: return "Restaurant";
                case PoiType.Shop: return "Boutique";
                case PoiType.Supermarket: return "Supérette";
                case PoiType.Mall: return "Galerie marchande";
                case PoiType.Bank: return "Banque";
                case PoiType.PostOffice: return "Bureau de poste";
                case PoiType.Hotel: return "Hôtel";
                case PoiType.Theatre: return "Théâtre";
                case PoiType.Cinema: return "Cinéma";
                case PoiType.Mosque: return "Mosquée";
                case PoiType.Church: return "Église";
                case PoiType.Gate: return "Porte";
                case PoiType.School: return "École";
                case PoiType.BusStation: return "Station de bus";
                case PoiType.Parking: return "Parking";
                default: return "Monument";
            }
        }

        public static string GenericAr(PoiType t)
        {
            switch (t)
            {
                case PoiType.Cafe: return "قهوة";
                case PoiType.FlowerKiosk: return "كشك ورد";
                case PoiType.Market: return "سوق";
                case PoiType.Restaurant: return "مطعم";
                case PoiType.Shop: return "حانوت";
                case PoiType.Supermarket: return "عطرية";
                case PoiType.Mall: return "مركز تجاري";
                case PoiType.Bank: return "بنك";
                case PoiType.PostOffice: return "بوسطة";
                case PoiType.Hotel: return "نزل";
                case PoiType.Theatre: return "مسرح";
                case PoiType.Cinema: return "سينما";
                case PoiType.Mosque: return "جامع";
                case PoiType.Church: return "كنيسة";
                case PoiType.Gate: return "باب";
                case PoiType.School: return "مدرسة";
                case PoiType.BusStation: return "محطة كيران";
                case PoiType.Parking: return "باركينغ";
                default: return "معلم";
            }
        }

        /// The point on the sidewalk in front of a building: the closest street to its footprint,
        /// stepped back from the street centreline to just past the kerb.
        public static Vector2 Frontage(Vector2 center, List<Vector2> poly, List<OsmRoad> roads, float maxDistance = 40f)
        {
            var samples = new List<Vector2> { center };
            if (poly != null)
                for (int i = 0; i < poly.Count; i++)
                {
                    samples.Add(poly[i]);
                    samples.Add((poly[i] + poly[(i + 1) % poly.Count]) * 0.5f);
                }

            float best = float.MaxValue;
            Vector2 bestRoad = center, bestBuilding = center;
            float bestHalfWidth = 0f;
            foreach (var r in roads)
            {
                if (r.IsArea || r.Type == "steps") continue;
                // Prefer real streets over service lanes behind buildings.
                float weight = r.Type == "service" || r.Type == "footway" || r.Type == "path" ? 1.6f : 1f;
                for (int i = 0; i + 1 < r.Pts.Count; i++)
                    foreach (var s in samples)
                    {
                        Vector2 q = ClosestOnSegment(s, r.Pts[i], r.Pts[i + 1]);
                        float d = Vector2.Distance(q, s) * weight;
                        if (d < best) { best = d; bestRoad = q; bestBuilding = s; bestHalfWidth = r.HalfWidth; }
                    }
            }
            if (best > maxDistance) return poly != null && poly.Count > 0 ? bestBuilding : center;
            Vector2 toBuilding = bestBuilding - bestRoad;
            float gap = toBuilding.magnitude;
            if (gap < 0.01f) return bestRoad;
            float step = Mathf.Min(bestHalfWidth + 1.2f, Mathf.Max(gap - 0.5f, 0f));
            return bestRoad + toBuilding / gap * step;
        }

        static Vector2 ClosestOnSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-6f) return a;
            return a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
        }

        static CityPoi Clone(CityPoi p) => new CityPoi
        {
            id = p.id, osmId = p.osmId, type = p.type, nameFr = p.nameFr, nameAr = p.nameAr,
            position = p.position, center = p.center, medina = p.medina, schedule = p.schedule
        };
    }
}
