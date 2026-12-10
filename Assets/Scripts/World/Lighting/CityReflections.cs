using Tunisia.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisia.World.Lighting
{
    /// A few realtime reflection probes where the shop glass and polished stone matter most (the
    /// Clock Tower roundabout and Avenue Bourguiba). Rendered once at start and again at every
    /// change of day phase, a face per frame, so the windows reflect the city in the right light
    /// (a baked daytime cubemap would keep shining at night) without a per-frame cost.
    public sealed class CityReflections : MonoBehaviour
    {
        [System.Serializable]
        public struct Spot { public Vector3 centre; public Vector3 size; }

        public Spot[] spots =
        {
            new Spot { centre = new Vector3(0f, 8f, 0f), size = new Vector3(110f, 40f, 110f) },
            new Spot { centre = new Vector3(170f, 8f, 15f), size = new Vector3(200f, 40f, 70f) },
            new Spot { centre = new Vector3(420f, 8f, 55f), size = new Vector3(220f, 40f, 90f) },
        };
        public int resolution = 128;

        ReflectionProbe[] probes;

        void OnEnable() => EventBus.Subscribe<PhaseChanged>(OnPhase);
        void OnDisable() => EventBus.Unsubscribe<PhaseChanged>(OnPhase);

        void Start()
        {
            probes = new ReflectionProbe[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                var go = new GameObject("Reflections " + i);
                go.transform.SetParent(transform, false);
                go.transform.position = spots[i].centre;
                var p = go.AddComponent<ReflectionProbe>();
                p.mode = ReflectionProbeMode.Realtime;
                p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                p.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                p.resolution = resolution;
                p.size = spots[i].size;
                p.boxProjection = true;
                p.hdr = true;
                p.shadowDistance = 60f;
                p.farClipPlane = 250f;
                p.importance = 1;
                probes[i] = p;
            }
            Refresh();
        }

        void OnPhase(PhaseChanged e) => Refresh();

        public void Refresh()
        {
            if (probes == null) return;
            foreach (var p in probes) if (p != null) p.RenderProbe();
        }
    }
}
