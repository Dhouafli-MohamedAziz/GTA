using UnityEngine;

namespace Tunisia.World.City
{
    /// Scene entry point for the POI database: CityPoiRegistry.Database from any system.
    [DefaultExecutionOrder(-400)]
    public sealed class CityPoiRegistry : MonoBehaviour
    {
        public PoiDatabase database;

        public static PoiDatabase Database { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Database = null;

        void Awake()
        {
            if (database == null) { Debug.LogError("CityPoiRegistry: no POI database assigned. Rebuild the city.", this); return; }
            Database = database;
        }

        void OnDestroy() { if (Database == database) Database = null; }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (database == null) return;
            foreach (var p in database.pois)
            {
                Gizmos.color = p.type == PoiType.Cafe ? new Color(1f, 0.6f, 0.2f) : p.type == PoiType.FlowerKiosk ? Color.magenta : Color.cyan;
                Gizmos.DrawSphere(p.position + Vector3.up, 1.2f);
                Gizmos.DrawLine(p.position + Vector3.up, p.center + Vector3.up);
                UnityEditor.Handles.Label(p.position + Vector3.up * 3f, p.nameFr);
            }
        }
#endif
    }
}
