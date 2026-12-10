using System.Collections.Generic;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.World.Lighting
{
    /// Brightens the city's emissive materials after sunset: street-lamp glass, lit shopfronts and
    /// the clock dials. The shared materials are changed only in Play mode and restored on disable.
    /// The daytime emission is kept in a serialized baseline: reading it back from the material in
    /// OnEnable compounded the boost whenever a restore was missed (the dials ended up 25× too bright).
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

        [SerializeField, HideInInspector] Color[] baseline;
        [SerializeField, HideInInspector] M[] baselineOf;

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        readonly Dictionary<Material, Color> original = new Dictionary<Material, Color>();
        float lastDaylight = -1f;

        void OnEnable()
        {
            if (sun == null) sun = FindAnyObjectByType<SunController>();
            original.Clear();
            if (materialSet == null) return;
            if (!BaselineValid()) CaptureBaseline();
            for (int i = 0; i < slots.Length; i++)
            {
                var m = materialSet.Get(slots[i].material);
                if (m == null || !m.HasProperty(EmissionColor) || original.ContainsKey(m)) continue;
                original[m] = baseline[i];
                m.EnableKeyword("_EMISSION");   // URP Lit only glows with the keyword on
            }
            lastDaylight = -1f;
        }

        void OnDisable()
        {
            foreach (var kv in original) if (kv.Key != null) kv.Key.SetColor(EmissionColor, kv.Value);
            original.Clear();
        }

        /// The daytime emission of slot i, from the serialized baseline when it exists.
        public bool TryDayEmission(int i, out Color c)
        {
            c = default;
            if (!BaselineValid() || i < 0 || i >= baseline.Length) return false;
            c = baseline[i]; return true;
        }

        bool BaselineValid()
        {
            if (baseline == null || baselineOf == null || baseline.Length != slots.Length || baselineOf.Length != slots.Length) return false;
            for (int i = 0; i < slots.Length; i++) if (baselineOf[i] != slots[i].material) return false;
            return true;
        }

        /// Records the materials' current emission as the daytime value. The scene keeps it, so call
        /// this in edit mode on clean materials (the city build does, and so does the context menu).
        [ContextMenu("Capture Baseline")]
        public void CaptureBaseline()
        {
            baseline = new Color[slots.Length];
            baselineOf = new M[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                baselineOf[i] = slots[i].material;
                var m = materialSet != null ? materialSet.Get(slots[i].material) : null;
                baseline[i] = m != null && m.HasProperty(EmissionColor) ? m.GetColor(EmissionColor) : Color.black;
            }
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
