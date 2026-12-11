using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Vehicles
{
    public enum TrafficKind { TaxiJaune, Louage, Car, Pickup, Delivery, Bus }

    /// One car following the lane graph. Kinematic and cheap: it keeps a gap to the car ahead
    /// (TrafficManager tells it who that is), slows for the player in front, and picks a random
    /// exit at every junction.
    public sealed class TrafficCar : MonoBehaviour
    {
        public TrafficKind kind;
        public int lane;
        public float distance;
        public float speed;
        [Tooltip("Multiplies the speed limit (some drivers are keener than others).")]
        public float temperament = 1f;
        public float Length = 4.4f;

        public const float MinGap = 2.5f, TimeHeadway = 1.2f, Accel = 2.5f, Brake = 6f, RollingSpeed = 1.5f;

        LaneGraph graph;
        System.Random rng;

        /// Lanes to take at the next junctions before choosing freely (a convoy following its leader).
        public readonly System.Collections.Generic.Queue<int> route = new System.Collections.Generic.Queue<int>();
        /// Raised when the car turns into a new lane.
        public event System.Action<int> EnteredLane;

        /// Seconds until this driver may honk again.
        public float honkCooldown = 2f;

        public void Init(LaneGraph g, int laneIndex, float along, TrafficKind k, int seed)
        {
            graph = g; lane = laneIndex; distance = along; kind = k;
            rng = new System.Random(seed);
            temperament = Mathf.Lerp(0.85f, 1.15f, (float)rng.NextDouble()) * (k == TrafficKind.TaxiJaune ? 1.08f : 1f);
            speed = graph.lanes[lane].speed * 0.6f;
            Place();
        }

        /// Desired speed given the limit and the gap (metres, bumper to bumper) to whatever is ahead.
        public static float TargetSpeed(float limit, float gap, float leaderSpeed)
        {
            float safe = (gap - MinGap) / TimeHeadway + leaderSpeed * 0.5f;
            return Mathf.Min(limit, Mathf.Max(RollingSpeed, safe));
        }

        /// Advances along the lane graph; gapAhead/leaderSpeed come from the manager.
        public void Drive(float dt, float gapAhead, float leaderSpeed)
        {
            if (graph == null) return;
            float limit = graph.lanes[lane].speed * temperament;
            float target = TargetSpeed(limit, gapAhead, leaderSpeed);
            speed = Mathf.MoveTowards(speed, target, (target > speed ? Accel : Brake) * dt);
            distance += speed * dt;
            while (distance > graph.lanes[lane].length)
            {
                distance -= graph.lanes[lane].length;
                var next = graph.lanes[lane].next;
                if (route.Count > 0)
                    lane = route.Dequeue();
                else if (next != null && next.Length > 0)
                    lane = next[rng.Next(next.Length)];
                else
                    lane = NearestLaneStart(lane);
                EnteredLane?.Invoke(lane);
            }
            Place();
        }

        int NearestLaneStart(int endedLane)
        {
            Vector3 end = graph.lanes[endedLane].points[graph.lanes[endedLane].points.Length - 1];
            int nearest = endedLane;
            float nearestSqrDistance = 25f * 25f;
            for (int i = 0; i < graph.lanes.Count; i++)
            {
                if (i == endedLane || graph.lanes[i].points == null || graph.lanes[i].points.Length < 2) continue;
                float sqrDistance = (graph.lanes[i].points[0] - end).sqrMagnitude;
                if (sqrDistance < nearestSqrDistance)
                {
                    nearest = i;
                    nearestSqrDistance = sqrDistance;
                }
            }
            return nearest;
        }

        /// Which lane the car will take next (for looking ahead across a junction).
        public int PeekNext()
        {
            if (route.Count > 0) return route.Peek();
            var n = graph.lanes[lane].next;
            if (n != null && n.Length > 0) return n[0];
            int recoveryLane = NearestLaneStart(lane);
            return recoveryLane == lane ? -1 : recoveryLane;
        }

        void Place()
        {
            Vector3 p = graph.Sample(lane, distance, out Vector3 fwd);
            transform.position = p;
            if (fwd.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fwd, Vector3.up), 0.35f);
        }
    }
}
