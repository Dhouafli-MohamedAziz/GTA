using UnityEngine;

namespace Tunisia.AI
{
    /// The townsfolk bodies built by Tunisia ▸ Character ▸ Build Townsfolk, kept in Resources so
    /// the crowd, the taxi passengers and the street events can all spawn real people.
    [CreateAssetMenu(menuName = "Tunisia/Townsfolk Library")]
    public sealed class TownsfolkLibrary : ScriptableObject
    {
        public const string ResourcePath = "TownsfolkLibrary";

        [Tooltip("Everyday people: tee and jeans, shirt and trousers, jacket…")]
        public GameObject[] people = new GameObject[0];
        [Tooltip("Older men in a chechia.")]
        public GameObject[] elders = new GameObject[0];
        [Range(0f, 1f)] public float elderShare = 0.15f;

        static TownsfolkLibrary cached;
        static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cached = null; looked = false; }

        /// The library, or null if the townsfolk have not been built (callers fall back to placeholders).
        public static TownsfolkLibrary Instance
        {
            get
            {
                if (!looked) { cached = Resources.Load<TownsfolkLibrary>(ResourcePath); looked = true; }
                return cached != null && cached.people.Length > 0 ? cached : null;
            }
        }

        public GameObject Pick(System.Random rng)
        {
            bool elder = elders.Length > 0 && rng.NextDouble() < elderShare;
            var pool = elder ? elders : people;
            return pool[rng.Next(pool.Length)];
        }

        /// A person standing at a spot, with their own look. They face rotation's forward.
        public GameObject Spawn(Transform parent, Vector3 position, Quaternion rotation, int seed, Color? top = null)
        {
            var rng = new System.Random(seed);
            var go = Instantiate(Pick(rng), position, rotation, parent);
            go.transform.localScale = Vector3.one * Mathf.Lerp(0.93f, 1.05f, (float)rng.NextDouble());   // not everyone is the same height
            var look = go.GetComponent<TownsfolkLook>();
            if (look != null) look.Apply(rng.Next(), top);
            return go;
        }
    }
}
