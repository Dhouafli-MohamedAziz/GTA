using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.Lighting
{
    /// Real light pools under the street lamps after dark. The city has ~900 lamps, so a small pool
    /// of point lights (no shadows) follows the camera and lights the nearest ones; their glass
    /// glow comes from NightGlow. Lights fade in with dusk and switch off in daylight.
    public sealed class StreetLightPool : MonoBehaviour
    {
        public StreetLightSet lightSet;
        public SunController sun;
        [Range(4, 64)] public int poolSize = 32;
        public Color color = new Color(1f, 0.78f, 0.5f);   // warm sodium-white, like the avenue lanterns
        [Tooltip("URP point-light intensity (falls off with distance squared: 40 gives ~2 at the pavement under a 4.5 m lantern).")]
        public float intensity = 40f;
        [Tooltip("Seconds between nearest-lamp searches.")]
        public float refreshInterval = 0.25f;

        readonly List<Light> pool = new List<Light>();
        readonly List<int> nearest = new List<int>();
        float[] bestDistances;
        float nextRefresh;
        Transform viewer;

        void OnEnable()
        {
            if (sun == null) sun = FindAnyObjectByType<SunController>();
            for (int i = pool.Count; i < poolSize; i++)
            {
                var go = new GameObject($"StreetLight_{i:00}") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                l.color = color;
                l.enabled = false;
                pool.Add(l);
            }
            nextRefresh = 0f;
        }

        void OnDisable()
        {
            foreach (var l in pool) if (l != null) Destroy(l.gameObject);
            pool.Clear();
        }

        void Update()
        {
            if (lightSet == null || sun == null) return;
            float night = 1f - sun.Daylight;
            if (night < 0.05f)
            {
                foreach (var l in pool) l.enabled = false;
                return;
            }
            if (viewer == null && Camera.main != null) viewer = Camera.main.transform;
            if (viewer == null) return;

            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + refreshInterval;
                FindNearest(viewer.position, lightSet.lights, pool.Count, nearest, ref bestDistances);
            }
            for (int i = 0; i < pool.Count; i++)
            {
                var l = pool[i];
                if (i >= nearest.Count) { l.enabled = false; continue; }
                Vector4 s = lightSet.lights[nearest[i]];
                l.transform.position = new Vector3(s.x, s.y, s.z);
                l.range = s.w;
                l.color = color;
                l.intensity = intensity * Mathf.SmoothStep(0f, 1f, night);
                l.enabled = true;
            }
        }

        /// Indices of the count lights closest to the point, nearest first.
        public static void FindNearest(Vector3 from, IList<Vector4> lights, int count, List<int> result, ref float[] scratch)
        {
            result.Clear();
            if (scratch == null || scratch.Length < count) scratch = new float[count];
            for (int i = 0; i < lights.Count; i++)
            {
                Vector4 s = lights[i];
                float dx = s.x - from.x, dy = s.y - from.y, dz = s.z - from.z;
                float d = dx * dx + dy * dy + dz * dz;
                if (result.Count == count && d >= scratch[count - 1]) continue;
                // insertion into the sorted top-N list
                int k = result.Count < count ? result.Count : count - 1;
                if (result.Count < count) result.Add(i);
                while (k > 0 && scratch[k - 1] > d)
                {
                    scratch[k] = scratch[k - 1];
                    result[k] = result[k - 1];
                    k--;
                }
                scratch[k] = d;
                result[k] = i;
            }
        }
    }
}
