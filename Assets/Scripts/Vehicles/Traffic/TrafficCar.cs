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

        public const float MinGap = 2.5f, TimeHeadway = 1.2f, Accel = 2.5f, Brake = 6f;

        LaneGraph graph;
        System.Random rng;
        float holdTimer;

        /// Lanes to take at the next junctions before choosing freely (a convoy following its leader).
        public readonly System.Collections.Generic.Queue<int> route = new System.Collections.Generic.Queue<int>();
        /// Raised when the car turns into a new lane.
        public event System.Action<int> EnteredLane;

        /// Stops the car where it is for a while (a driver talking to someone at the kerb).
        public void Hold(float seconds) => holdTimer = Mathf.Max(holdTimer, seconds);
        public bool Holding => holdTimer > 0f;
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
            if (gap <= MinGap) return 0f;
            float safe = (gap - MinGap) / TimeHeadway + leaderSpeed * 0.5f;
            return Mathf.Clamp(Mathf.Min(limit, safe), 0f, limit);
        }

        /// Advances along the lane graph; gapAhead/leaderSpeed come from the manager.
        public void Drive(float dt, float gapAhead, float leaderSpeed)
        {
            if (graph == null) return;
            float limit = graph.lanes[lane].speed * temperament;
            float target = TargetSpeed(limit, gapAhead, leaderSpeed);
            if (holdTimer > 0f) { holdTimer -= dt; target = 0f; }
            speed = Mathf.MoveTowards(speed, target, (target > speed ? Accel : Brake) * dt);
            distance += speed * dt;
            while (distance > graph.lanes[lane].length)
            {
                distance -= graph.lanes[lane].length;
                var next = graph.lanes[lane].next;
                if (next == null || next.Length == 0) { distance = graph.lanes[lane].length; speed = 0f; break; }
                lane = route.Count > 0 ? route.Dequeue() : next[rng.Next(next.Length)];
                EnteredLane?.Invoke(lane);
            }
            Place();
        }

        /// Which lane the car will take next (for looking ahead across a junction).
        public int PeekNext()
        {
            if (route.Count > 0) return route.Peek();
            var n = graph.lanes[lane].next;
            return n != null && n.Length > 0 ? n[0] : -1;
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
