using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Drivable lanes of the centre-ville built from the OSM carriageways: one lane per direction
    /// (right-hand traffic), one-way streets and roundabouts in their legal direction, split at
    /// junctions and linked to the lanes that leave each junction. Saved by the city build to
    /// Assets/Generated/City/TunisCity_Lanes.asset.
    [CreateAssetMenu(menuName = "Tunisia/Lane Graph")]
    public sealed class LaneGraph : ScriptableObject
    {
        [Serializable]
        public sealed class Lane
        {
            public Vector3[] points;
            [Tooltip("Speed limit in m/s.")] public float speed;
            public float length;
            public int[] next;
            public long fromNode, toNode;
            public string roadName;
        }

        [Serializable]
        public sealed class NamedStreet
        {
            public string name;
            public Vector3[] points;
        }

        public List<Lane> lanes = new List<Lane>();
        public List<NamedStreet> namedStreets = new List<NamedStreet>();

        /// Nearest named OSM street within range, including pedestrian streets omitted from traffic lanes.
        public string NearestStreet(Vector3 p, float maxDistance)
        {
            string bestName = null;
            float bestD = maxDistance * maxDistance;
            var position = new Vector2(p.x, p.z);
            foreach (var street in namedStreets)
            {
                if (street.points == null || street.points.Length < 2) continue;
                for (int i = 0; i + 1 < street.points.Length; i++)
                {
                    var a = new Vector2(street.points[i].x, street.points[i].z);
                    var b = new Vector2(street.points[i + 1].x, street.points[i + 1].z);
                    var ab = b - a;
                    float len2 = ab.sqrMagnitude;
                    float t = len2 > 1e-6f ? Mathf.Clamp01(Vector2.Dot(position - a, ab) / len2) : 0f;
                    float d = (a + ab * t - position).sqrMagnitude;
                    if (d < bestD) { bestD = d; bestName = street.name; }
                }
            }
            return bestName;
        }

        public static List<NamedStreet> BuildNamedStreets(OsmCity city)
        {
            var streets = new List<NamedStreet>();
            foreach (var road in city.Roads)
            {
                if (string.IsNullOrWhiteSpace(road.Name) || road.Pts == null || road.Pts.Count < 2) continue;
                var street = new NamedStreet { name = road.Name, points = new Vector3[road.Pts.Count] };
                for (int i = 0; i < road.Pts.Count; i++)
                    street.points[i] = new Vector3(road.Pts[i].x, 0f, road.Pts[i].y);
                streets.Add(street);
            }
            return streets;
        }

        /// Position and heading at a distance along a lane.
        public Vector3 Sample(int lane, float distance, out Vector3 forward)
        {
            var pts = lanes[lane].points;
            distance = Mathf.Clamp(distance, 0f, lanes[lane].length);
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                float seg = Vector3.Distance(pts[i], pts[i + 1]);
                if (distance <= seg || i + 2 == pts.Length)
                {
                    forward = seg > 1e-4f ? (pts[i + 1] - pts[i]) / seg : Vector3.forward;
                    return Vector3.Lerp(pts[i], pts[i + 1], seg > 1e-4f ? Mathf.Clamp01(distance / seg) : 0f);
                }
                distance -= seg;
            }
            forward = Vector3.forward;
            return pts[0];
        }

        /// Nearest lane point to a position (used to spawn cars near the player).
        public int NearestLane(Vector3 p, out float distanceAlong, float maxDistance = 50f)
        {
            int best = -1; distanceAlong = 0f;
            float bestD = maxDistance * maxDistance;
            for (int l = 0; l < lanes.Count; l++)
            {
                float acc = 0f;
                var pts = lanes[l].points;
                for (int i = 0; i + 1 < pts.Length; i++)
                {
                    Vector3 a = pts[i], ab = pts[i + 1] - a;
                    float len2 = ab.sqrMagnitude;
                    float t = len2 > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2) : 0f;
                    float d = (a + ab * t - p).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = l; distanceAlong = acc + Mathf.Sqrt(len2) * t; }
                    acc += Mathf.Sqrt(len2);
                }
            }
            return best;
        }

        // ------------------------------------------------------------------ building

        public static float SpeedFor(OsmRoad r)
        {
            switch (r.Type)
            {
                case "trunk": case "primary": case "primary_link": return 13.9f;      // 50 km/h
                case "secondary": case "secondary_link": return 12.5f;
                case "tertiary": case "tertiary_link": return 11f;
                case "service": return 5f;
                case "living_street": return 4f;
                default: return 8.5f;                                                // residential ≈ 30 km/h
            }
        }

        public static List<Lane> Build(OsmCity city)
        {
            var roads = new List<OsmRoad>();
            foreach (var r in city.Roads) if (r.IsCar && r.Nodes != null && r.Nodes.Count == r.Pts.Count && r.Pts.Count >= 2) roads.Add(r);

            // Junctions: nodes used by more than one road (or twice by the same, e.g. loops), plus every end.
            var uses = new Dictionary<long, int>();
            foreach (var r in roads)
                for (int i = 0; i < r.Nodes.Count; i++)
                {
                    uses.TryGetValue(r.Nodes[i], out int n);
                    uses[r.Nodes[i]] = n + ((i == 0 || i == r.Nodes.Count - 1) ? 2 : 1);
                }

            var lanes = new List<Lane>();
            var pairs = new List<(int fwd, int back)>();
            foreach (var r in roads)
            {
                int start = 0;
                for (int i = 1; i < r.Nodes.Count; i++)
                {
                    bool split = i == r.Nodes.Count - 1 || uses[r.Nodes[i]] > 1;
                    if (!split) continue;
                    var seg = r.Pts.GetRange(start, i - start + 1);
                    long a = r.Nodes[start], b = r.Nodes[i];
                    float speed = SpeedFor(r);
                    // Two-way: drive on the right half; one-way: down the middle.
                    float offset = r.Oneway ? 0f : Mathf.Min(r.HalfWidth * 0.5f, 2.6f);
                    int fwd = Add(lanes, Offset(seg, offset), speed, a, b, r.Name);
                    int back = -1;
                    if (!r.Oneway)
                    {
                        var rev = new List<Vector2>(seg); rev.Reverse();
                        back = Add(lanes, Offset(rev, offset), speed, b, a, r.Name);
                    }
                    pairs.Add((fwd, back));
                    start = i;
                }
            }

            // Successors: lanes leaving the junction where a lane ends, avoiding U-turns when possible.
            var byStart = new Dictionary<long, List<int>>();
            for (int i = 0; i < lanes.Count; i++)
            {
                if (!byStart.TryGetValue(lanes[i].fromNode, out var list)) byStart[lanes[i].fromNode] = list = new List<int>();
                list.Add(i);
            }
            var reverseOf = new Dictionary<int, int>();
            foreach (var (f, b) in pairs) if (b >= 0) { reverseOf[f] = b; reverseOf[b] = f; }
            for (int i = 0; i < lanes.Count; i++)
            {
                var next = new List<int>();
                if (byStart.TryGetValue(lanes[i].toNode, out var outs))
                    foreach (int o in outs)
                    {
                        // Skip the way straight back: the paired reverse lane, or another way between the same two nodes.
                        bool back = (reverseOf.TryGetValue(i, out int rev) && rev == o) || lanes[o].toNode == lanes[i].fromNode;
                        if (!back) next.Add(o);
                    }
                if (next.Count == 0 && outs != null)   // dead end: turn round
                    foreach (int o in outs) if (lanes[o].toNode == lanes[i].fromNode) { next.Add(o); break; }
                lanes[i].next = next.ToArray();
            }
            return lanes;
        }

        static int Add(List<Lane> lanes, List<Vector2> pts, float speed, long from, long to, string name)
        {
            var lane = new Lane { points = new Vector3[pts.Count], speed = speed, fromNode = from, toNode = to, roadName = name };
            for (int i = 0; i < pts.Count; i++) lane.points[i] = new Vector3(pts[i].x, 0f, pts[i].y);
            for (int i = 0; i + 1 < pts.Count; i++) lane.length += Vector2.Distance(pts[i], pts[i + 1]);
            lanes.Add(lane);
            return lanes.Count - 1;
        }

        /// Shifts a polyline to its right by distance (x = east, y = north).
        public static List<Vector2> Offset(List<Vector2> pts, float distance)
        {
            if (distance == 0f) return new List<Vector2>(pts);
            var result = new List<Vector2>(pts.Count);
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 dirIn = i > 0 ? (pts[i] - pts[i - 1]).normalized : Vector2.zero;
                Vector2 dirOut = i + 1 < pts.Count ? (pts[i + 1] - pts[i]).normalized : Vector2.zero;
                Vector2 dir = (dirIn + dirOut).sqrMagnitude > 1e-6f ? (dirIn + dirOut).normalized : (dirOut != Vector2.zero ? dirOut : dirIn);
                Vector2 right = new Vector2(dir.y, -dir.x);
                result.Add(pts[i] + right * distance);
            }
            return result;
        }
    }
}
