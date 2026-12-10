using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Shortest legal drive between two points of the lane graph (A* over lanes, one-way streets
    /// respected), returned as a polyline for the GPS line and the minimap.
    public static class LaneRoute
    {
        /// Nearest lane to p whose direction agrees with heading (any lane if none does).
        public static int NearestLane(LaneGraph g, Vector3 p, Vector3 heading, out float along, float maxDistance = 40f)
        {
            int best = -1, any = -1; along = 0f;
            float bestD = maxDistance * maxDistance, anyD = bestD, anyAlong = 0f;
            heading.y = 0f;
            bool useHeading = heading.sqrMagnitude > 0.01f;
            for (int l = 0; l < g.lanes.Count; l++)
            {
                float acc = 0f;
                var pts = g.lanes[l].points;
                for (int i = 0; i + 1 < pts.Length; i++)
                {
                    Vector3 a = pts[i], ab = pts[i + 1] - a;
                    ab.y = 0f;
                    float len2 = ab.sqrMagnitude, len = Mathf.Sqrt(len2);
                    float t = len2 > 1e-6f ? Mathf.Clamp01(((p.x - a.x) * ab.x + (p.z - a.z) * ab.z) / len2) : 0f;
                    float dx = a.x + ab.x * t - p.x, dz = a.z + ab.z * t - p.z, d = dx * dx + dz * dz;
                    if (d < anyD) { anyD = d; any = l; anyAlong = acc + len * t; }
                    bool agrees = !useHeading || len < 1e-3f || Vector3.Dot(ab / len, heading.normalized) > 0f;
                    if (agrees && d < bestD) { bestD = d; best = l; along = acc + len * t; }
                    acc += len;
                }
            }
            if (best < 0) { best = any; along = anyAlong; }
            return best;
        }

        /// Fills path with the route from (fromLane, fromAlong) to (toLane, toAlong) and returns its
        /// length in metres, or -1 when there is no legal route.
        public static float Find(LaneGraph g, int fromLane, float fromAlong, int toLane, float toAlong, List<Vector3> path, int maxExpanded = 20000)
        {
            path.Clear();
            if (g == null || fromLane < 0 || toLane < 0) return -1f;
            var lanes = g.lanes;
            Vector3 goal = g.Sample(toLane, toAlong, out _);

            if (fromLane == toLane && toAlong >= fromAlong)
            {
                AppendLane(g, fromLane, fromAlong, toAlong, path);
                return toAlong - fromAlong;
            }

            // Nodes are lanes; reaching a lane costs the distance to its start.
            var cost = new Dictionary<int, float>();
            var came = new Dictionary<int, int>();
            var open = new SortedSet<(float f, int lane)>();
            float startRest = lanes[fromLane].length - fromAlong;
            foreach (int n in lanes[fromLane].next)
            {
                if (cost.TryGetValue(n, out float c0) && c0 <= startRest) continue;
                cost[n] = startRest; came[n] = fromLane;
                open.Add((startRest + H(lanes[n], goal), n));
            }

            int found = -1, expanded = 0;
            while (open.Count > 0 && expanded++ < maxExpanded)
            {
                var top = open.Min; open.Remove(top);
                int l = top.lane;
                float gl = cost[l];
                if (top.f > gl + H(lanes[l], goal) + 1e-3f) continue;   // stale entry
                if (l == toLane) { found = l; break; }
                float through = gl + lanes[l].length;
                foreach (int n in lanes[l].next)
                {
                    bool seen = cost.TryGetValue(n, out float old);
                    if (seen && old <= through) continue;
                    if (seen) open.Remove((old + H(lanes[n], goal), n));
                    cost[n] = through; came[n] = l;
                    open.Add((through + H(lanes[n], goal), n));
                }
            }
            if (found < 0) return -1f;

            var chain = new List<int>();
            for (int l = found; l != fromLane; l = came[l]) chain.Add(l);
            chain.Reverse();
            AppendLane(g, fromLane, fromAlong, lanes[fromLane].length, path);
            for (int i = 0; i < chain.Count; i++)
            {
                int l = chain[i];
                AppendLane(g, l, 0f, l == toLane ? toAlong : lanes[l].length, path);
            }
            return cost[found] + toAlong;
        }

        static float H(LaneGraph.Lane lane, Vector3 goal)
        {
            var s = lane.points[0];
            float dx = s.x - goal.x, dz = s.z - goal.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// The part of a lane between two distances along it.
        static void AppendLane(LaneGraph g, int lane, float from, float to, List<Vector3> path)
        {
            var pts = g.lanes[lane].points;
            Vector3 start = g.Sample(lane, from, out _);
            if (path.Count == 0 || (path[path.Count - 1] - start).sqrMagnitude > 0.01f) path.Add(start);
            float acc = 0f;
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                acc += Vector3.Distance(pts[i], pts[i + 1]);
                if (acc > from + 0.05f && acc < to - 0.05f) path.Add(pts[i + 1]);
            }
            path.Add(g.Sample(lane, to, out _));
        }

        public static float Length(List<Vector3> path)
        {
            float s = 0f;
            for (int i = 0; i + 1 < path.Count; i++) s += Vector3.Distance(path[i], path[i + 1]);
            return s;
        }
    }

    /// What the GPS is showing right now (the taxi's next stop), shared with the HUD minimap and the
    /// big map. Written by the job that owns the route.
    public static class Gps
    {
        public static bool Active;
        public static Vector3 Target;
        public static Color Color = new Color(1f, 0.8f, 0.2f);
        public static string Label;
        public static float RemainingMetres;
        public static readonly List<Vector3> Route = new List<Vector3>();
        /// The road network drawn under the minimap.
        public static LaneGraph Graph;
        /// Optional marker with no route (e.g. the uncle's parked taxi).
        public static bool HasMarker;
        public static Vector3 Marker;
        /// A walking hint with no route (a resident's directions to a café), drawn as a blue pin.
        public static bool HasHint;
        public static Vector3 Hint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; HasMarker = false; HasHint = false; Route.Clear(); Graph = null; Label = null; }

        public static void Clear() { Active = false; Route.Clear(); RemainingMetres = 0f; Label = null; }
    }
}
