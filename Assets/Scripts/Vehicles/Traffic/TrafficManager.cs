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
        public int maxCars = 20;
        public float spawnMin = 45f, spawnMax = 160f, recycleDistance = 200f;
        public int seed = 404;

        readonly List<TrafficCar> cars = new List<TrafficCar>();
        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        readonly Dictionary<int, List<TrafficCar>> byLane = new Dictionary<int, List<TrafficCar>>();
        System.Random rng;
        Camera cam;
        float nextCensus;

        public IReadOnlyList<TrafficCar> Cars => cars;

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
            if (h < 5.5f) return 0.1f;
            if (h < 7f) return 0.4f;
            if (h < 9.5f) return 1f;          // morning rush
            if (h < 16.5f) return 0.7f;
            if (h < 19.5f) return 1f;         // evening rush
            if (h < 23f) return 0.6f;
            return 0.25f;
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
                    if (!c.gameObject.activeSelf) continue;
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
                gap = Mathf.Min(gap, PlayerGap(c));
                c.Drive(dt, gap, leaderSpeed);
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

        /// Gap to the player when they stand in front of the car (drivers brake, and honk).
        float PlayerGap(TrafficCar c)
        {
            Vector3 to = player.position - c.transform.position; to.y = 0f;
            float ahead = Vector3.Dot(to, c.transform.forward);
            float side = Mathf.Abs(Vector3.Dot(to, c.transform.right));
            return ahead > 0f && ahead < 25f && side < 1.6f ? ahead - c.Length * 0.5f : 60f;
        }

        int ActiveCount()
        {
            int n = 0;
            foreach (var c in cars) if (c.gameObject.activeSelf) n++;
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
                if (IsVisible(pos) || Crowded(lane, along)) continue;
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
            foreach (var c in cars) if (!c.gameObject.activeSelf) { car = c; break; }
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
            return r < 0.35 ? TrafficKind.TaxiJaune : r < 0.47 ? TrafficKind.Louage : r < 0.55 ? TrafficKind.Pickup : TrafficKind.Car;
        }

        static readonly Color[] CarColors =
        {
            new Color(0.92f, 0.92f, 0.9f), new Color(0.15f, 0.15f, 0.17f), new Color(0.55f, 0.57f, 0.6f),
            new Color(0.55f, 0.1f, 0.12f), new Color(0.13f, 0.25f, 0.45f), new Color(0.7f, 0.68f, 0.6f)
        };

        /// Placeholder low-poly bodies until real vehicle models arrive.
        TrafficCar BuildCar(TrafficKind kind)
        {
            var go = new GameObject($"Traffic_{kind}_{cars.Count:00}");
            go.transform.SetParent(transform, false);
            Color body = kind == TrafficKind.TaxiJaune ? new Color(0.98f, 0.78f, 0.05f)
                       : kind == TrafficKind.Louage ? new Color(0.95f, 0.95f, 0.93f)
                       : CarColors[rng.Next(CarColors.Length)];
            bool van = kind == TrafficKind.Louage;
            float len = van ? 5.2f : 4.3f, h = van ? 1.25f : 0.75f;
            Part(go, new Vector3(0, 0.35f + h * 0.5f, 0), new Vector3(1.75f, h, len), body);
            if (kind == TrafficKind.Pickup)
                Part(go, new Vector3(0, 1.35f, 0.6f), new Vector3(1.6f, 0.6f, 1.6f), body);
            else
                Part(go, new Vector3(0, 0.35f + h + 0.3f, van ? 0.2f : -0.2f), new Vector3(1.55f, 0.6f, van ? len * 0.85f : 2.2f), new Color(0.18f, 0.22f, 0.26f));
            if (kind == TrafficKind.Louage)   // the coloured band that tells louages apart
                Part(go, new Vector3(0, 0.95f, 0), new Vector3(1.77f, 0.18f, len * 0.98f), new Color(0.75f, 0.1f, 0.1f));
            if (kind == TrafficKind.TaxiJaune)  // roof sign
                Part(go, new Vector3(0, 1.85f, -0.2f), new Vector3(0.6f, 0.18f, 0.25f), Color.white);
            foreach (var x in new[] { -0.8f, 0.8f })
                foreach (var z in new[] { -len * 0.32f, len * 0.32f })
                    Part(go, new Vector3(x, 0.33f, z), new Vector3(0.22f, 0.66f, 0.66f), new Color(0.08f, 0.08f, 0.08f));
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(1.8f, 1.6f, len);
            box.center = new Vector3(0, 0.9f, 0);
            var car = go.AddComponent<TrafficCar>();
            car.kind = kind;
            car.Length = len;
            return car;
        }

        void Part(GameObject parent, Vector3 pos, Vector3 size, Color color)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent.transform, false);
            p.transform.localPosition = pos;
            p.transform.localScale = size;
            if (!materials.TryGetValue(color, out var m))
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Traffic_" + ColorUtility.ToHtmlStringRGB(color) };
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", 0.7f);
                materials[color] = m;
            }
            p.GetComponent<Renderer>().sharedMaterial = m;
        }

        void OnDestroy() { foreach (var m in materials.Values) if (m != null) Destroy(m); }
    }
}
