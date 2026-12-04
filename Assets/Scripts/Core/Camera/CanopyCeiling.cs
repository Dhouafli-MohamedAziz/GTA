using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.Core
{
    /// Where the tree canopies hang, so the third-person camera can stay underneath them instead
    /// of ending up inside the leaves (canopies have no colliders). Filled at scene start from the
    /// city build's canopy list; a coarse grid keeps lookups cheap.
    public static class CanopyCeiling
    {
        const float Cell = 8f;
        static readonly Dictionary<Vector2Int, List<Vector4>> grid = new Dictionary<Vector2Int, List<Vector4>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => grid.Clear();

        public static int Count { get; private set; }

        public static void Clear() { grid.Clear(); Count = 0; }

        /// Adds a canopy: xz centre, its underside height (y of `bottom`) and its horizontal radius.
        public static void Add(Vector3 centre, float bottom, float radius)
        {
            var v = new Vector4(centre.x, bottom, centre.z, radius);
            int r = Mathf.CeilToInt(radius / Cell);
            var c = CellOf(centre);
            for (int x = -r; x <= r; x++)
                for (int z = -r; z <= r; z++)
                {
                    var key = new Vector2Int(c.x + x, c.y + z);
                    if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<Vector4>(4);
                    list.Add(v);
                }
            Count++;
        }

        /// The lowest canopy underside above the point's footprint, or +∞ when it is in the open.
        public static float Below(Vector3 p)
        {
            if (!grid.TryGetValue(CellOf(p), out var list)) return float.PositiveInfinity;
            float best = float.PositiveInfinity;
            foreach (var v in list)
            {
                float dx = p.x - v.x, dz = p.z - v.z;
                if (dx * dx + dz * dz <= v.w * v.w && v.y < best) best = v.y;
            }
            return best;
        }

        static Vector2Int CellOf(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
    }
}
