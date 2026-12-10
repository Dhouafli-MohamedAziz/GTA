using System.Collections.Generic;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Vehicles
{
    /// Fills the kerbs around the player with parked cars and mobylettes from the city build's
    /// ParkingSet. Bodies come from a small pool and are reused as the player moves; each spot gets
    /// the same look every time (seeded by its index). Spots next to an active taxi pickup or
    /// drop-off stay empty, so the passenger can be reached.
    public sealed class ParkedCars : MonoBehaviour
    {
        public ParkingSet parking;
        public Transform player;
        public float showRadius = 130f, hideRadius = 160f;
        [Tooltip("Hard cap on parked bodies at once.")]
        public int maxActive = 140;

        const float Cell = 40f;
        readonly Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();
        readonly Dictionary<int, GameObject> active = new Dictionary<int, GameObject>();
        readonly Dictionary<long, Stack<GameObject>> pool = new Dictionary<long, Stack<GameObject>>();
        readonly Dictionary<GameObject, long> looks = new Dictionary<GameObject, long>();
        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        readonly List<int> scratch = new List<int>();
        float nextUpdate;

        void Start()
        {
            if (!player) { var p = GameObject.FindWithTag("Player"); if (p) player = p.transform; }
            if (parking == null) return;
            for (int i = 0; i < parking.spots.Count; i++)
            {
                long key = Key(parking.spots[i].x, parking.spots[i].y);
                if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<int>();
                list.Add(i);
            }
        }

        static long Key(float x, float z) => ((long)Mathf.FloorToInt(x / Cell) << 32) ^ (uint)Mathf.FloorToInt(z / Cell);

        void Update()
        {
            if (parking == null || player == null || Time.time < nextUpdate) return;
            nextUpdate = Time.time + 0.5f;
            Vector3 c = player.position;

            // Hide what is out of range (or now in a quiet zone).
            scratch.Clear();
            foreach (var kv in active)
            {
                var s = parking.spots[kv.Key];
                float dx = s.x - c.x, dz = s.y - c.z;
                if (dx * dx + dz * dz > hideRadius * hideRadius || Quiet(s)) scratch.Add(kv.Key);
            }
            foreach (int i in scratch) Release(i);

            // Show what came into range.
            int cx = Mathf.FloorToInt(c.x / Cell), cz = Mathf.FloorToInt(c.z / Cell);
            int reach = Mathf.CeilToInt(showRadius / Cell);
            for (int gx = cx - reach; gx <= cx + reach; gx++)
                for (int gz = cz - reach; gz <= cz + reach; gz++)
                {
                    if (!grid.TryGetValue(((long)gx << 32) ^ (uint)gz, out var list)) continue;
                    foreach (int i in list)
                    {
                        if (active.Count >= maxActive) return;
                        if (active.ContainsKey(i)) continue;
                        var s = parking.spots[i];
                        float dx = s.x - c.x, dz = s.y - c.z;
                        if (dx * dx + dz * dz > showRadius * showRadius || Quiet(s)) continue;
                        Place(i, s);
                    }
                }
        }

        static bool Quiet(Vector4 s)
        {
            foreach (var q in TrafficManager.QuietZones)
            {
                float dx = q.x - s.x, dz = q.z - s.y;
                if (dx * dx + dz * dz < 12f * 12f) return true;
            }
            return false;
        }

        /// The look of a spot: shape and colour, fixed by its index.
        long LookOf(int i, Vector4 s, out CarBodies.Shape shape, out Color body, out Color? extra)
        {
            var rng = new System.Random(i * 7919 + 17);
            extra = null;
            if (s.w > 0.5f && s.w < 1.5f)
            {
                shape = CarBodies.Shape.Scooter;
                Color[] scooter = { new Color(0.15f, 0.35f, 0.7f), new Color(0.75f, 0.12f, 0.1f), new Color(0.9f, 0.9f, 0.88f), new Color(0.2f, 0.2f, 0.22f) };
                body = scooter[rng.Next(scooter.Length)];
            }
            else
            {
                double r = rng.NextDouble();
                var kind = r < 0.12 ? TrafficKind.TaxiJaune : r < 0.17 ? TrafficKind.Pickup : r < 0.24 ? TrafficKind.Delivery : TrafficKind.Car;
                shape = CarBodies.ShapeFor(kind, rng.Next());
                body = kind == TrafficKind.TaxiJaune ? CarBodies.TaxiYellow : TrafficManager.CarColors[rng.Next(TrafficManager.CarColors.Length)];
            }
            return ((long)shape << 40) ^ ((long)Mathf.RoundToInt(body.r * 255f) << 16) ^ ((long)Mathf.RoundToInt(body.g * 255f) << 8) ^ Mathf.RoundToInt(body.b * 255f);
        }

        void Place(int i, Vector4 s)
        {
            long look = LookOf(i, s, out var shape, out var body, out var extra);
            GameObject go = null;
            if (pool.TryGetValue(look, out var stack) && stack.Count > 0) go = stack.Pop();
            if (go == null)
            {
                go = new GameObject("Parked_" + shape);
                go.transform.SetParent(transform, false);
                CarBodies.Build(go.transform, shape, body, MaterialFor, extra);
                if (shape != CarBodies.Shape.Scooter)
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.size = new Vector3(1.8f, 1.5f, CarBodies.LengthOf(shape));
                    box.center = new Vector3(0f, 0.85f, 0f);
                }
                looks[go] = look;
            }
            float y = s.w > 0.5f && s.w < 1.5f ? 0.15f : 0f;   // mobylettes stand on the pavement
            go.transform.SetPositionAndRotation(new Vector3(s.x, y, s.y), Quaternion.Euler(0f, s.z, 0f));
            go.SetActive(true);
            active[i] = go;
        }

        void Release(int i)
        {
            if (!active.TryGetValue(i, out var go)) return;
            active.Remove(i);
            go.SetActive(false);
            long look = looks[go];
            if (!pool.TryGetValue(look, out var stack)) pool[look] = stack = new Stack<GameObject>();
            stack.Push(go);
        }

        Material MaterialFor(Color color)
        {
            if (!materials.TryGetValue(color, out var m)) materials[color] = m = CarBodies.NewMaterial(color);
            return m;
        }

        public int ActiveCount => active.Count;

        void OnDestroy() { foreach (var m in materials.Values) if (m != null) Destroy(m); }
    }
}
