using System.Collections.Generic;
using Tunisia.Core;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Vehicles
{
    /// Keeps traffic flowing around the player on the lane graph: taxis jaunes, white louages with
    /// their coloured stripe, ordinary cars and the odd bâchée pickup. The number of cars follows
    /// the time of day; cars far from the player are moved to lanes out of sight.
    public sealed class TrafficManager : MonoBehaviour
    {
        public LaneGraph graph;
        public Transform player;
        [Tooltip("Cars at rush hour. GameConfig.maxTrafficCars overrides it when a clock is present.")]
        public int maxCars = 80;
        public float spawnMin = 30f, spawnMax = 100f, recycleDistance = 125f;
        public int seed = 404;

        readonly List<TrafficCar> cars = new List<TrafficCar>();
        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        readonly Dictionary<int, List<TrafficCar>> byLane = new Dictionary<int, List<TrafficCar>>();
        System.Random rng;
        Camera cam;
        float nextCensus;

        public IReadOnlyList<TrafficCar> Cars => cars;
        readonly HashSet<TrafficCar> pinned = new HashSet<TrafficCar>();

        /// Adds a car that the manager drives and keeps (never recycled) until Release: used by
        /// street events such as a wedding convoy.
        public TrafficCar SpawnPinned(int laneIndex, float along, TrafficKind kind, Color body)
        {
            if (rng == null) rng = new System.Random(seed);
            var car = BuildCar(kind, body);
            car.name = "Event_" + kind;
            cars.Add(car);
            pinned.Add(car);
            car.Init(graph, laneIndex, along, kind, rng.Next());
            return car;
        }

        public void Release(TrafficCar car)
        {
            if (car == null) return;
            pinned.Remove(car);
            cars.Remove(car);
            Destroy(car.gameObject);
        }

        /// The nearest active traffic car of a kind within maxDistance (null if none).
        public TrafficCar Nearest(Vector3 p, float maxDistance, TrafficKind kind)
        {
            TrafficCar best = null;
            float bestD = maxDistance * maxDistance;
            foreach (var c in cars)
            {
                if (!c.gameObject.activeSelf || c.kind != kind) continue;
                float d = (c.transform.position - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        void Start()
        {
            rng = new System.Random(seed);
            cam = Camera.main;
            if (!player) { var p = GameObject.FindWithTag("Player"); if (p) player = p.transform; }
            if (!player) player = transform;
        }

        /// Share of maxCars on the road at a given moment (rush hours, quiet nights).
        public static float Density(WorldTime t)
        {
            float h = t.Hour;
            if (h < 5.5f) return 0.5f;
            if (h < 7f) return 0.65f;
            if (h < 9.5f) return 1f;          // morning rush
            if (h < 16.5f) return 0.8f;
            if (h < 19.5f) return 1f;         // evening rush
            if (h < 23f) return 0.7f;
            return 0.55f;
        }

        void Update()
        {
            if (graph == null || graph.lanes.Count == 0) return;
            float dt = Time.deltaTime;

            if (Time.time >= nextCensus)
            {
                nextCensus = Time.time + 1f;
                var clock = WorldClock.Current;
                int max = clock != null && clock.Config != null ? clock.Config.maxTrafficCars : maxCars;
                int target = Mathf.RoundToInt(max * (clock != null ? Density(clock.Now) : 0.7f));
                for (int i = 0; i < 3 && ActiveCount() < target; i++) Spawn();
                foreach (var c in cars)
                {
                    if (!c.gameObject.activeSelf || pinned.Contains(c)) continue;
                    float d = Vector3.Distance(c.transform.position, player.position);
                    if (d > recycleDistance) { if (ActiveCount() > target) c.gameObject.SetActive(false); else Respawn(c); }
                }
            }

            // Index cars per lane, then let each one follow its leader.
            byLane.Clear();
            foreach (var c in cars)
            {
                if (!c.gameObject.activeSelf) continue;
                if (!byLane.TryGetValue(c.lane, out var list)) byLane[c.lane] = list = new List<TrafficCar>();
                list.Add(c);
            }
            foreach (var c in cars)
            {
                if (!c.gameObject.activeSelf) continue;
                float gap = Leader(c, out float leaderSpeed);
                float blocked = PlayerGap(c);
                gap = Mathf.Min(gap, blocked);
                c.Drive(dt, gap, leaderSpeed);
                Honk(c, dt, blocked < 12f);
            }
        }

        /// Bumper-to-bumper gap to the next car on the same lane, or on the lane after it.
        float Leader(TrafficCar c, out float leaderSpeed)
        {
            leaderSpeed = 0f;
            float best = 60f;
            if (byLane.TryGetValue(c.lane, out var same))
                foreach (var o in same)
                {
                    if (o == c || o.distance <= c.distance) continue;
                    float gap = o.distance - c.distance - o.Length;
                    if (gap < best) { best = gap; leaderSpeed = o.speed; }
                }
            if (best >= 60f)
            {
                int next = c.PeekNext();
                float toEnd = graph.lanes[c.lane].length - c.distance;
                if (next >= 0 && byLane.TryGetValue(next, out var ahead))
                    foreach (var o in ahead)
                    {
                        float gap = toEnd + o.distance - o.Length;
                        if (gap < best) { best = gap; leaderSpeed = o.speed; }
                    }
            }
            return best;
        }

        /// Warm chaos: a driver approaching the player honks now and then, even while rolling.
        void Honk(TrafficCar c, float dt, bool blockedByPlayer)
        {
            if (c.speed > 0.6f && !blockedByPlayer) { c.honkCooldown = Mathf.Max(c.honkCooldown, 1f); return; }
            if ((c.honkCooldown -= dt) > 0f) return;
            if (InQuietZone(c.transform.position)) { c.honkCooldown = 3f; return; }   // a taxi picking up: patience
            float d = Vector3.Distance(c.transform.position, player.position);
            if (!blockedByPlayer && d > 45f) return;
            c.honkCooldown = blockedByPlayer ? Random.Range(2f, 5f) : Random.Range(4f, 10f);
            if (!blockedByPlayer && Random.value > 0.5f) return;
            Tunisia.Core.SoundCue.At(Random.value < 0.6f ? "horn_short" : "horn", c.transform.position + Vector3.up);
        }

        /// Places drivers keep calm and clear: the taxi's pickup and drop-off. No car parks or spawns
        /// within QuietRadius, and drivers held up there wait without honking.
        public static readonly List<Vector3> QuietZones = new List<Vector3>();
        public const float QuietRadius = 25f;

        static bool InQuietZone(Vector3 p)
        {
            foreach (var q in QuietZones)
            {
                float dx = q.x - p.x, dz = q.z - p.z;
                if (dx * dx + dz * dz < QuietRadius * QuietRadius) return true;
            }
            return false;
        }

        /// Things traffic brakes for besides other traffic: the player's taxi and other driveable cars.
        public static readonly List<Transform> Obstacles = new List<Transform>();

        /// Gap to the player, or a driveable car, standing in the car's path (drivers brake, and honk).
        float PlayerGap(TrafficCar c)
        {
            float best = Gap(c, player.position, 1.6f);
            foreach (var o in Obstacles) if (o != null) best = Mathf.Min(best, Gap(c, o.position, 2f) - 2.2f);
            return best;
        }

        static float Gap(TrafficCar c, Vector3 p, float halfWidth)
        {
            Vector3 to = p - c.transform.position; to.y = 0f;
            float ahead = Vector3.Dot(to, c.transform.forward);
            float side = Mathf.Abs(Vector3.Dot(to, c.transform.right));
            return ahead > 0f && ahead < 25f && side < halfWidth ? ahead - c.Length * 0.5f : 60f;
        }

        int ActiveCount()
        {
            int n = 0;
            foreach (var c in cars) if (c.gameObject.activeSelf && !pinned.Contains(c)) n++;
            return n;
        }

        bool TryPickSpot(out int lane, out float along)
        {
            for (int i = 0; i < 20; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2f);
                float d = Mathf.Lerp(spawnMin, spawnMax, (float)rng.NextDouble());
                Vector3 guess = player.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
                lane = graph.NearestLane(guess, out along, 25f);
                if (lane < 0) continue;
                Vector3 pos = graph.Sample(lane, along, out _);
                if (IsVisible(pos) || Crowded(lane, along) || InQuietZone(pos)) continue;
                return true;
            }
            lane = -1; along = 0f;
            return false;
        }

        bool Crowded(int lane, float along)
        {
            foreach (var c in cars)
                if (c.gameObject.activeSelf && c.lane == lane && Mathf.Abs(c.distance - along) < 12f) return true;
            return false;
        }

        bool IsVisible(Vector3 p)
        {
            if (!cam) return false;
            Vector3 vp = cam.WorldToViewportPoint(p + Vector3.up);
            return vp.z > 0 && vp.z < 120f && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f;
        }

        void Spawn()
        {
            if (!TryPickSpot(out int lane, out float along)) return;
            TrafficCar car = null;
            foreach (var c in cars) if (!c.gameObject.activeSelf && !pinned.Contains(c)) { car = c; break; }
            if (car == null)
            {
                car = BuildCar(PickKind());
                cars.Add(car);
            }
            car.gameObject.SetActive(true);
            car.Init(graph, lane, along, car.kind, rng.Next());
        }

        void Respawn(TrafficCar c)
        {
            if (TryPickSpot(out int lane, out float along)) c.Init(graph, lane, along, c.kind, rng.Next());
        }

        TrafficKind PickKind()
        {
            double r = rng.NextDouble();
            return r < 0.30 ? TrafficKind.TaxiJaune : r < 0.40 ? TrafficKind.Louage : r < 0.46 ? TrafficKind.Pickup
                 : r < 0.53 ? TrafficKind.Delivery : r < 0.56 ? TrafficKind.Bus : TrafficKind.Car;
        }

        /// Body colours seen on Tunis streets: lots of white and silver, some sun-faded paint.
        public static readonly Color[] CarColors =
        {
            new Color(0.92f, 0.92f, 0.9f), new Color(0.92f, 0.92f, 0.9f), new Color(0.92f, 0.92f, 0.9f),
            new Color(0.92f, 0.92f, 0.9f), new Color(0.92f, 0.92f, 0.9f), new Color(0.15f, 0.15f, 0.17f),
            new Color(0.15f, 0.15f, 0.17f), new Color(0.55f, 0.57f, 0.6f), new Color(0.55f, 0.57f, 0.6f),
            new Color(0.72f, 0.73f, 0.74f), new Color(0.72f, 0.73f, 0.74f), new Color(0.72f, 0.73f, 0.74f),
            new Color(0.55f, 0.1f, 0.12f), new Color(0.13f, 0.25f, 0.45f), new Color(0.7f, 0.68f, 0.6f),
            new Color(0.62f, 0.32f, 0.28f), new Color(0.38f, 0.5f, 0.6f), new Color(0.2f, 0.36f, 0.27f),
            new Color(0.82f, 0.74f, 0.52f), new Color(0.5f, 0.42f, 0.36f), new Color(0.86f, 0.55f, 0.2f),
        };
        static readonly Color[] DeliveryColors =
        {
            new Color(0.92f, 0.92f, 0.9f), new Color(0.72f, 0.73f, 0.74f), new Color(0.7f, 0.68f, 0.6f),
        };

        /// Builds the body of a traffic car of a kind under parent: the shape, paint and extras.
        public static CarBodies.Shape BuildBody(Transform parent, TrafficKind kind, System.Random rng, System.Func<Color, Material> material, Color? color = null)
        {
            var shape = CarBodies.ShapeFor(kind, rng.Next());
            Color body = color ?? (kind == TrafficKind.TaxiJaune ? CarBodies.TaxiYellow
                       : kind == TrafficKind.Louage || kind == TrafficKind.Bus ? (kind == TrafficKind.Bus ? CarBodies.BusWhite : CarBodies.LouageWhite)
                       : kind == TrafficKind.Delivery ? DeliveryColors[rng.Next(DeliveryColors.Length)]
                       : CarColors[rng.Next(CarColors.Length)]);
            Color? extra = kind == TrafficKind.Louage ? CarBodies.LouageBands[rng.Next(CarBodies.LouageBands.Length)] : (Color?)null;
            bool rack = (kind == TrafficKind.Louage && rng.NextDouble() < 0.45) || (shape == CarBodies.Shape.Estate && rng.NextDouble() < 0.25);
            CarBodies.Build(parent, shape, body, material, extra, rack);
            return shape;
        }

        /// Placeholder low-poly bodies until real vehicle models arrive.
        TrafficCar BuildCar(TrafficKind kind, Color? color = null)
        {
            var go = new GameObject($"Traffic_{kind}_{cars.Count:00}");
            go.transform.SetParent(transform, false);
            var shape = BuildBody(go.transform, kind, rng, MaterialFor, color);
            float len = CarBodies.LengthOf(shape);
            bool bus = shape == CarBodies.Shape.Bus;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(bus ? 2.5f : 1.8f, bus ? 3f : 1.6f, len);
            box.center = new Vector3(0, bus ? 1.5f : 0.9f, 0);
            var car = go.AddComponent<TrafficCar>();
            car.kind = kind;
            car.Length = len;
            return car;
        }

        /// Shared body materials (also used by street events).
        public Material MaterialFor(Color color)
        {
            if (!materials.TryGetValue(color, out var m)) materials[color] = m = CarBodies.NewMaterial(color);
            return m;
        }

        void OnDestroy() { foreach (var m in materials.Values) if (m != null) Destroy(m); }
    }
}
