using UnityEngine;

namespace Tunisia.World.City
{
    /// The prefab for each StreetPropKind, built by Tunisia > City > Build Poly Haven Props and kept in
    /// Resources so runtime code (the street props, the café tables of AmbientPeople) can find it.
    [CreateAssetMenu(menuName = "Tunisia/Street Prop Library")]
    public sealed class StreetPropLibrary : ScriptableObject
    {
        public const string ResourcePath = "StreetPropLibrary";

        [System.Serializable]
        public struct Entry
        {
            public StreetPropKind kind;
            public GameObject prefab;
            [Tooltip("Height of the prop, for stacking crates.")]
            public float height;
        }

        public Entry[] entries = new Entry[0];

        static StreetPropLibrary cached;
        static bool looked;

        public static StreetPropLibrary Instance
        {
            get
            {
                if (!looked) { cached = Resources.Load<StreetPropLibrary>(ResourcePath); looked = true; }
                return cached;
            }
        }

        public bool TryGet(StreetPropKind kind, out Entry entry)
        {
            foreach (var e in entries)
                if (e.kind == kind && e.prefab != null) { entry = e; return true; }
            entry = default;
            return false;
        }

        public GameObject Prefab(StreetPropKind kind) => TryGet(kind, out var e) ? e.prefab : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cached = null; looked = false; }
    }
}
