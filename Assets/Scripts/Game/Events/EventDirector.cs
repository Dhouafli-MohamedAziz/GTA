using System.Collections.Generic;
using Tunisia.Core;
using Tunisia.Vehicles;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Game.Events
{
    /// What a running street event can use.
    public sealed class EventContext
    {
        public Transform player;
        public TrafficManager traffic;
        public LaneGraph graph;
        public System.Random rng;
        public Camera camera;

        /// A point on a drivable lane between min and max metres from the player (out of view if asked).
        public bool TryLaneSpot(float min, float max, float minLaneLength, bool outOfView, out int lane, out float along, out Vector3 pos, out Vector3 forward)
        {
            lane = -1; along = 0f; pos = forward = Vector3.zero;
            if (graph == null || player == null) return false;
            for (int i = 0; i < 40; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2f);
                float d = Mathf.Lerp(min, max, (float)rng.NextDouble());
                Vector3 guess = player.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
                lane = graph.NearestLane(guess, out along, 20f);
                if (lane < 0 || graph.lanes[lane].length < minLaneLength || graph.lanes[lane].speed < 8f) continue;
                along = Mathf.Clamp(along, 4f, graph.lanes[lane].length - 4f);
                pos = graph.Sample(lane, along, out forward);
                float dist = Vector3.Distance(Flat(pos), Flat(player.position));
                if (dist < min * 0.8f || dist > max * 1.2f) continue;
                if (outOfView && Visible(pos)) continue;
                return true;
            }
            return false;
        }

        public bool Visible(Vector3 p)
        {
            if (camera == null) return false;
            Vector3 vp = camera.WorldToViewportPoint(p + Vector3.up);
            return vp.z > 0 && vp.z < 150f && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f;
        }

        public float DistanceToPlayer(Vector3 p) => Vector3.Distance(Flat(p), Flat(player.position));
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }

    public interface IStreetEvent
    {
        /// Sets the event up; false when it cannot happen here and now.
        bool Begin(EventContext ctx);
        /// Advances it; false once it is over.
        bool Tick(float dt);
        void End();
        /// The Loc key of the prompt while the player can interact with the event, else null.
        string PromptKey { get; }
        void Interact();
    }

    /// Rolls the random street events (StreetEvents) every half game hour and runs one at a time
    /// around the player: a louage caller, a wedding zaffa, lost tourists.
    public sealed class EventDirector : MonoBehaviour
    {
        public TrafficManager traffic;
        public LaneGraph graph;
        [Tooltip("Game hours between rolls.")]
        public float rollEveryHours = 0.5f;
        [Range(0f, 1f)] public float startChance = 0.6f;
        public int seed = 99;

        readonly Dictionary<string, double> lastFired = new Dictionary<string, double>();
        EventContext ctx;
        IStreetEvent active;
        string activeId;
        double nextRoll = double.NegativeInfinity;

        public string ActiveId => active != null ? activeId : null;

        void Start()
        {
            if (traffic == null) traffic = FindAnyObjectByType<TrafficManager>();
            if (graph == null && traffic != null) graph = traffic.graph;
            var p = GameObject.FindWithTag("Player");
            ctx = new EventContext
            {
                player = p != null ? p.transform : transform, traffic = traffic, graph = graph,
                rng = new System.Random(seed ^ System.Environment.TickCount), camera = Camera.main,
            };
        }

        void Update()
        {
            if (ctx == null) return;
            if (active != null)
            {
                if (!active.Tick(Time.deltaTime)) { Stop(); return; }
                if (active.PromptKey != null)
                {
                    Speech.Prompt(active.PromptKey);
                    if (Tunisia.Player.GameInput.InteractPressed) active.Interact();
                }
                return;
            }
            var clock = WorldClock.Current;
            if (clock == null || clock.TotalHours < nextRoll) return;
            nextRoll = clock.TotalHours + rollEveryHours;
            if (ctx.rng.NextDouble() > startChance) return;
            double now = clock.TotalHours;
            var def = StreetEvents.Pick(StreetEvents.All, clock.Now, id => lastFired.TryGetValue(id, out var h) ? now - h : double.PositiveInfinity, ctx.rng);
            if (def != null) Trigger(def.id);
        }

        /// Starts an event now (debug and tests); false if it cannot happen here.
        public bool Trigger(string id)
        {
            if (ctx == null) Start();
            if (active != null) Stop();
            IStreetEvent e = id == StreetEvents.Louage ? new LouageCallerEvent()
                           : id == StreetEvents.Zaffa ? new ZaffaEvent()
                           : id == StreetEvents.Tourists ? (IStreetEvent)new LostTouristsEvent() : null;
            if (e == null || !e.Begin(ctx)) return false;
            active = e; activeId = id;
            var clock = WorldClock.Current;
            if (clock != null) lastFired[id] = clock.TotalHours;
            return true;
        }

        /// The player interacts with the running event (as if pressing Interact at its prompt).
        public bool Interact()
        {
            if (active == null || active.PromptKey == null) return false;
            active.Interact();
            return true;
        }

        public void Stop()
        {
            active?.End();
            active = null; activeId = null;
        }

        void OnDisable() => Stop();

        /// A person for a street event: one of the townsfolk wearing the given colour on top (a sun
        /// hat for tourists), or a placeholder capsule if the townsfolk have not been built.
        public static GameObject Person(string name, Vector3 at, Color shirt, bool hat, TrafficManager mats)
        {
            var lib = Tunisia.AI.TownsfolkLibrary.Instance;
            if (lib != null)
            {
                var person = lib.Spawn(null, at, Quaternion.identity, name.GetHashCode() ^ Time.frameCount, shirt);
                person.name = name;
                var look = person.GetComponent<Tunisia.AI.TownsfolkLook>();
                if (look != null) look.ForceTop(shirt);
                if (hat)
                {
                    var anim = person.GetComponentInChildren<Animator>();
                    var head = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
                    var brim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Destroy(brim.GetComponent<Collider>());
                    brim.transform.SetParent(head != null ? head : person.transform, false);
                    brim.transform.position = head != null ? head.position + Vector3.up * 0.16f : at + Vector3.up * 1.9f;
                    brim.transform.rotation = Quaternion.identity;
                    brim.transform.localScale = Vector3.one;
                    brim.transform.localScale = new Vector3(0.42f / brim.transform.lossyScale.x, 0.012f / brim.transform.lossyScale.y, 0.42f / brim.transform.lossyScale.z);
                    brim.GetComponent<Renderer>().sharedMaterial = mats.MaterialFor(new Color(0.93f, 0.88f, 0.7f));
                }
                return person;
            }

            var root = new GameObject(name);
            root.transform.position = at;
            Part(root.transform, PrimitiveType.Capsule, new Vector3(0f, 0.8f, 0f), new Vector3(0.48f, 0.8f, 0.48f), mats.MaterialFor(shirt));
            Part(root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.72f, 0f), new Vector3(0.26f, 0.28f, 0.26f), mats.MaterialFor(new Color(0.76f, 0.58f, 0.45f)));
            if (hat) Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.87f, 0f), new Vector3(0.5f, 0.02f, 0.5f), mats.MaterialFor(new Color(0.93f, 0.88f, 0.7f)));
            return root;
        }

        public static void Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material m)
        {
            var p = GameObject.CreatePrimitive(type);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = m;
        }
    }
}
