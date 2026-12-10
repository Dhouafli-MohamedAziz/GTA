using System.Collections.Generic;
using Tunisia.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Tunisia.AI
{
    /// Keeps the streets around the player populated. The crowd size follows the time of day
    /// (ResidentPlanner.CrowdDensity: rush hour, midday lull, the evening kharja), newcomers get a
    /// persona that fits the moment, and people who drift too far are recycled out of sight.
    public class PedestrianCrowd : MonoBehaviour
    {
        public List<Persona> personas = new List<Persona>();
        public GameObject[] pedestrianPrefabs;
        public Transform player;
        [Tooltip("Crowd size at the busiest moment. GameConfig.maxPedestrians overrides it when a clock is present.")]
        public int count = 45;
        public float minSpawnDistance = 12f;
        public float maxSpawnDistance = 70f;
        public float recycleDistance = 90f;
        public int seed = 1234;

        readonly List<CityResident> residents = new List<CityResident>();
        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        System.Random rng;
        Camera cam;
        float nextTick;

        public IReadOnlyList<CityResident> Residents => residents;

        void Start()
        {
            rng = new System.Random(seed);
            cam = Camera.main;
            if (!player)
            {
                var tagged = GameObject.FindWithTag("Player");
                if (tagged) player = tagged.transform;
            }
            if (!player) player = transform;
        }

        void Update()
        {
            if (Time.time < nextTick) return;
            nextTick = Time.time + 0.5f;
            var clock = WorldClock.Current;
            if (clock == null || personas.Count == 0) return;

            int max = clock.Config != null ? clock.Config.maxPedestrians : count;
            int target = Mathf.RoundToInt(max * ResidentPlanner.CrowdDensity(clock.Now));

            Recycle();
            // Grow a few per tick so the street fills naturally; shrink by sending people off-screen.
            for (int i = 0; i < 8 && ActiveCount() < target; i++) SpawnOne(clock.Now.Phase, residents.Count == 0 || ActiveCount() < target / 2);
            for (int i = residents.Count - 1; i >= 0 && ActiveCount() > target; i--)
            {
                var r = residents[i];
                if (r != null && r.gameObject.activeSelf && !r.Held && !IsVisible(r.transform.position)) r.gameObject.SetActive(false);
            }
        }

        int ActiveCount()
        {
            int n = 0;
            foreach (var r in residents) if (r != null && r.gameObject.activeSelf) n++;
            return n;
        }

        void SpawnOne(DayPhase phase, bool allowVisible)
        {
            var persona = ResidentPlanner.PickPersona(personas, phase, rng);
            if (persona == null || !TryGetSpawnPoint(out var pos, !allowVisible)) return;

            CityResident resident = null;
            foreach (var r in residents)
                if (r != null && !r.gameObject.activeSelf && r.persona == persona) { resident = r; break; }
            if (resident == null)
            {
                var go = CreateBody(persona, pos);
                resident = go.GetComponent<CityResident>();
                if (resident == null) resident = go.AddComponent<CityResident>();
                residents.Add(resident);
            }
            resident.gameObject.SetActive(true);
            resident.Init(persona, rng.Next());
            resident.Teleport(pos);
        }

        GameObject CreateBody(Persona persona, Vector3 pos)
        {
            if (pedestrianPrefabs != null && pedestrianPrefabs.Length > 0 && pedestrianPrefabs[0] != null)
                return Instantiate(pedestrianPrefabs[rng.Next(pedestrianPrefabs.Length)], pos, Quaternion.identity, transform);

            // The townsfolk (Tunisia > Character > Build Townsfolk): real people with their own look.
            var lib = TownsfolkLibrary.Instance;
            if (lib != null)
            {
                Color? top = persona.outfitColors.Length > 0 ? persona.outfitColors[rng.Next(persona.outfitColors.Length)] : (Color?)null;
                var person = lib.Spawn(transform, pos, Quaternion.identity, rng.Next(), top);
                person.name = $"Resident_{persona.name}_{residents.Count:00}";
                var nav = person.AddComponent<NavMeshAgent>();   // before CityResident, whose Awake looks for it
                nav.baseOffset = 0f;
                return person;
            }

            // Placeholder body until the M3 characters: a tinted capsule with a head.
            var go = new GameObject($"Resident_{persona.name}_{residents.Count:00}");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var agent = go.AddComponent<NavMeshAgent>();
            agent.baseOffset = 0f;
            Color outfit = persona.outfitColors.Length > 0 ? persona.outfitColors[rng.Next(persona.outfitColors.Length)] : Color.gray;
            AddPart(go.transform, PrimitiveType.Capsule, new Vector3(0f, 0.78f, 0f), new Vector3(0.45f, 0.78f, 0.45f), outfit);
            AddPart(go.transform, PrimitiveType.Sphere, new Vector3(0f, 1.62f, 0f), Vector3.one * 0.24f, new Color(0.62f, 0.45f, 0.34f));
            return go;
        }

        void AddPart(Transform parent, PrimitiveType type, Vector3 local, Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(type);
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = local;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = MaterialFor(color);
        }

        Material MaterialFor(Color c)
        {
            if (materials.TryGetValue(c, out var m)) return m;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(shader) { name = "Resident_" + ColorUtility.ToHtmlStringRGB(c) };
            m.SetColor("_BaseColor", c);
            materials[c] = m;
            return m;
        }

        void OnDestroy()
        {
            foreach (var m in materials.Values) if (m != null) Destroy(m);
        }

        void Recycle()
        {
            foreach (var r in residents)
            {
                if (r == null || !r.gameObject.activeSelf || r.Held) continue;
                if (Vector3.Distance(r.transform.position, player.position) > recycleDistance && TryGetSpawnPoint(out var pos, true))
                    r.Teleport(pos);
            }
        }

        bool IsVisible(Vector3 p)
        {
            if (!cam) return false;
            Vector3 vp = cam.WorldToViewportPoint(p + Vector3.up);
            return vp.z > 0 && vp.z < 80f && vp.x > -0.05f && vp.x < 1.05f && vp.y > -0.05f && vp.y < 1.05f;
        }

        bool TryGetSpawnPoint(out Vector3 result, bool mustBeOffscreen)
        {
            for (int i = 0; i < 25; i++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2f);
                float dist = Mathf.Lerp(minSpawnDistance, maxSpawnDistance, (float)rng.NextDouble());
                Vector3 guess = player.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * dist;
                // Pavements only (area 0): nobody appears in the middle of the carriageway.
                if (!NavMesh.SamplePosition(guess, out var hit, 10f, 1 << 0)) continue;
                if (mustBeOffscreen && IsVisible(hit.position)) continue;
                result = hit.position;
                return true;
            }
            result = Vector3.zero;
            return false;
        }
    }
}
