using Tunisia.Core;
using Tunisia.World.City;
using UnityEngine;
using UnityEngine.AI;

namespace Tunisia.AI
{
    /// One person in the city. Loops: plan (ResidentPlanner) → walk there → stay a while
    /// (a coffee, the market, a look at the cathedral) → plan again. Time spent is in game minutes,
    /// so it follows the WorldClock speed.
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CityResident : MonoBehaviour
    {
        public enum State { Idle, Walking, Visiting }

        public Persona persona;
        [Tooltip("Furthest a resident will go for one errand (keeps trips local and paths short).")]
        public float maxTripDistance = 160f;
        /// NavMesh area 0 "Walkable": pavements, plazas and alleys (3 is the road, 4 a crossing).
        public const int PavementMask = 1 << 0;

        public State Current { get; private set; }
        public CityPoi Destination { get; private set; }
        public bool Strolling { get; private set; }
        public int VisitsCompleted { get; private set; }

        NavMeshAgent agent;
        Animator anim;
        System.Random rng;
        double stayUntilHours;
        float stuckTimer;
        static readonly int SpeedHash = Animator.StringToHash("Speed");

        public void Init(Persona p, int seed)
        {
            persona = p;
            rng = new System.Random(seed);
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            agent.speed = Mathf.Lerp(p.walkSpeed.x, p.walkSpeed.y, (float)rng.NextDouble());
            agent.radius = 0.3f;
            agent.height = 1.75f;
            agent.angularSpeed = 360f;
            agent.acceleration = 4f;
            agent.stoppingDistance = 0.6f;
            agent.avoidancePriority = rng.Next(30, 70);
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.autoRepath = true;
            Current = State.Idle;
        }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            anim = GetComponentInChildren<Animator>();
            if (rng == null) rng = new System.Random(name.GetHashCode() ^ System.Environment.TickCount);
        }

        static readonly int TalkHash = Animator.StringToHash("Talk");
        float chatUntil = -1f;
        Vector3 chatWith;

        /// Somebody spoke to this resident: stop, turn to them and talk for a few seconds, then
        /// carry on with whatever they were doing.
        public void Chat(Vector3 listener, float seconds)
        {
            chatWith = listener;
            chatUntil = Time.time + seconds;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
            if (anim) anim.SetBool(TalkHash, true);
        }

        public bool IsChatting => chatUntil > 0f;

        /// Held residents wait where they are (somebody is running an errand for them); the crowd
        /// never moves them away or hides them while held.
        public bool Held { get; private set; }

        public void Hold(bool on)
        {
            Held = on;
            if (agent != null && agent.isOnNavMesh) { agent.isStopped = on; if (on) agent.ResetPath(); }
            if (!on) Current = State.Idle;
        }

        bool TickChat()
        {
            if (chatUntil < 0f) return false;
            if (Time.time >= chatUntil)
            {
                chatUntil = -1f;
                if (agent != null && agent.isOnNavMesh) agent.isStopped = false;
                if (anim) anim.SetBool(TalkHash, false);
                return false;
            }
            Vector3 to = chatWith - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 360f * Time.deltaTime);
            if (anim) anim.SetFloat(SpeedHash, 0f, 0.1f, Time.deltaTime);
            return true;
        }

        void Update()
        {
            if (agent == null || !agent.isOnNavMesh || persona == null) return;
            if (TickChat()) return;
            if (Held)
            {
                if (!agent.isStopped) agent.isStopped = true;
                if (anim) anim.SetFloat(SpeedHash, 0f, 0.1f, Time.deltaTime);
                return;
            }
            var clock = WorldClock.Current;
            if (clock == null) return;

            switch (Current)
            {
                case State.Idle:
                    PlanNext(clock);
                    break;
                case State.Walking:
                    if (agent.pathPending) break;
                    if (agent.remainingDistance <= agent.stoppingDistance + 0.4f || agent.pathStatus == NavMeshPathStatus.PathInvalid)
                        Arrive(clock);
                    else if (agent.velocity.sqrMagnitude < 0.01f && (stuckTimer += Time.deltaTime) > 6f)
                        Current = State.Idle;   // blocked: choose something else
                    else if (agent.velocity.sqrMagnitude >= 0.01f) stuckTimer = 0f;
                    break;
                case State.Visiting:
                    if (TotalHours(clock) >= stayUntilHours) Current = State.Idle;
                    break;
            }
            if (anim) anim.SetFloat(SpeedHash, agent.velocity.magnitude, 0.1f, Time.deltaTime);
        }

        void PlanNext(WorldClock clock)
        {
            var plan = ResidentPlanner.Next(persona, clock.Now, CityPoiRegistry.Database, transform.position, maxTripDistance, rng);
            Vector3 target;
            if (plan.stroll || plan.poi == null)
            {
                Strolling = true; Destination = null;
                Vector2 r = new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 70f;
                target = transform.position + new Vector3(r.x, 0f, r.y);
            }
            else
            {
                Strolling = false; Destination = plan.poi;
                // Spread visitors around the frontage so a café terrace does not become one queue.
                Vector2 r = new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 4f;
                target = plan.poi.position + new Vector3(r.x, 0f, r.y);
            }
            pendingStayMinutes = plan.stayMinutes;
            // Pavement first (a stroll must never end in the middle of the carriageway), then
            // anywhere for the odd POI frontage that only touches the road.
            if ((NavMesh.SamplePosition(target, out var hit, 8f, PavementMask) ||
                 NavMesh.SamplePosition(target, out hit, 8f, NavMesh.AllAreas)) && agent.SetDestination(hit.position))
            {
                Current = State.Walking;
                stuckTimer = 0f;
            }
        }

        float pendingStayMinutes;

        void Arrive(WorldClock clock)
        {
            agent.ResetPath();
            stayUntilHours = TotalHours(clock) + pendingStayMinutes / 60.0;
            Current = State.Visiting;
            if (!Strolling) VisitsCompleted++;
        }

        static double TotalHours(WorldClock clock) => clock.Now.Day * 24.0 + clock.Now.Hour;

        public void Teleport(Vector3 position)
        {
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            agent.Warp(position);
            Held = false;
            Current = State.Idle;
        }
    }
}
