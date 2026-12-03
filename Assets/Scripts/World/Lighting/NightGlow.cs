using System.Collections.Generic;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.World.Lighting
{
    /// Brightens the city's emissive materials after sunset: street-lamp glass, lit shopfronts and
    /// the clock dials. The shared materials are changed only in Play mode and restored on disable,
    /// so the material assets keep their daytime values.
    public sealed class NightGlow : MonoBehaviour
    {
        [System.Serializable]
        public struct Slot
        {
            public M material;
            [Tooltip("Emission multiplier in full daylight.")] public float day;
            [Tooltip("Emission multiplier at night.")] public float night;
        }

        public CityMaterialSet materialSet;
        public SunController sun;
        public Slot[] slots =
        {
            new Slot { material = M.LampGlass, day = 0.05f, night = 2.6f },
            new Slot { material = M.GlassShop, day = 1f, night = 3.2f },
            new Slot { material = M.Dial, day = 1f, night = 5f },
            new Slot { material = M.TrafficRed, day = 1f, night = 1.6f },
            new Slot { material = M.TrafficGreen, day = 1f, night = 1.8f },
        };

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        readonly Dictionary<Material, Color> original = new Dictionary<Material, Color>();
        float lastDaylight = -1f;

        void OnEnable()
        {
            if (sun == null) sun = FindAnyObjectByType<SunController>();
            original.Clear();
            if (materialSet == null) return;
            foreach (var s in slots)
            {
                var m = materialSet.Get(s.material);
                if (m != null && m.HasProperty(EmissionColor) && !original.ContainsKey(m)) original[m] = m.GetColor(EmissionColor);
            }
            lastDaylight = -1f;
        }

        void OnDisable()
        {
            foreach (var kv in original) if (kv.Key != null) kv.Key.SetColor(EmissionColor, kv.Value);
            original.Clear();
        }

        void Update()
        {
            if (sun == null || materialSet == null) return;
            float daylight = sun.Daylight;
            if (Mathf.Abs(daylight - lastDaylight) < 0.01f) return;
            lastDaylight = daylight;
            foreach (var s in slots)
            {
                var m = materialSet.Get(s.material);
                if (m == null || !original.TryGetValue(m, out Color baseColor)) continue;
                m.SetColor(EmissionColor, baseColor * Mathf.Lerp(s.night, s.day, daylight));
            }
        }
    }
}
