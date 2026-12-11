using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Shows the textured street props (café chairs and tables, bins, planters, crates) around the
    /// player from the city build's StreetPropSet. Instances come from a pool per kind and are reused
    /// as the player moves; far away the procedural city (parasols, shrubs) carries the look.
    public sealed class StreetProps : MonoBehaviour
    {
        public StreetPropSet set;
        public Transform player;
        public float showRadius = 110f, hideRadius = 130f;
        [Tooltip("Hard cap on props at once.")]
        public int maxActive = 900;

        const float Cell = 32f;
        readonly Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();
        readonly Dictionary<int, GameObject> active = new Dictionary<int, GameObject>();
        readonly Dictionary<StreetPropKind, Stack<GameObject>> pool = new Dictionary<StreetPropKind, Stack<GameObject>>();
        readonly List<int> scratch = new List<int>();
        StreetPropLibrary library;
        float nextUpdate;

        public int ActiveCount => active.Count;

        void Start()
        {
            if (!player) { var p = GameObject.FindWithTag("Player"); if (p) player = p.transform; }
            library = StreetPropLibrary.Instance;
            if (set == null || library == null) return;
            for (int i = 0; i < set.spots.Count; i++)
            {
                long key = Key(set.spots[i].position.x, set.spots[i].position.z);
                if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<int>();
                list.Add(i);
            }
        }

        static long Key(float x, float z) => ((long)Mathf.FloorToInt(x / Cell) << 32) ^ (uint)Mathf.FloorToInt(z / Cell);

        void Update()
        {
            if (set == null || library == null || player == null || Time.time < nextUpdate) return;
            nextUpdate = Time.time + 0.4f;
            Vector3 c = player.position;

            scratch.Clear();
            foreach (var kv in active)
            {
                var s = set.spots[kv.Key].position;
                float dx = s.x - c.x, dz = s.z - c.z;
                if (dx * dx + dz * dz > hideRadius * hideRadius) scratch.Add(kv.Key);
            }
            foreach (int i in scratch) Release(i);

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
                        var s = set.spots[i];
                        float dx = s.position.x - c.x, dz = s.position.z - c.z;
                        if (dx * dx + dz * dz > showRadius * showRadius) continue;
                        Place(i, s);
                    }
                }
        }

        void Place(int i, StreetPropSpot s)
        {
            GameObject go = null;
            if (pool.TryGetValue(s.kind, out var stack) && stack.Count > 0) go = stack.Pop();
            if (go == null)
            {
                var prefab = library.Prefab(s.kind);
                if (prefab == null) return;
                go = Instantiate(prefab, transform);
                go.name = prefab.name;
            }
            go.transform.SetPositionAndRotation(s.position, Quaternion.Euler(0f, s.yaw, 0f));
            go.SetActive(true);
            active[i] = go;
        }

        void Release(int i)
        {
            if (!active.TryGetValue(i, out var go)) return;
            active.Remove(i);
            go.SetActive(false);
            var kind = set.spots[i].kind;
            if (!pool.TryGetValue(kind, out var stack)) pool[kind] = stack = new Stack<GameObject>();
            stack.Push(go);
        }

        /// Shows everything near a point right away (captures and teleports).
        public void ForceRefresh() { nextUpdate = 0f; Update(); }
    }
}
