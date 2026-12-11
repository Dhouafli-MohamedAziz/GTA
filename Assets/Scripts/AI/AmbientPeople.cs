using System.Collections.Generic;
using Tunisia.Core;
using Tunisia.World.City;
using UnityEngine;
using UnityEngine.AI;

namespace Tunisia.AI
{
    /// Cheap scenery people near the player: friends sitting at a café table, and little groups
    /// chatting in front of shops. They never walk, so they cost an animator each and nothing else.
    /// Groups appear out of view and are cleared once the player has moved well away.
    public sealed class AmbientPeople : MonoBehaviour
    {
        public Transform player;
        public int maxGroups = 8;
        public float spawnRadius = 70f;
        public float despawnRadius = 95f;
        [Tooltip("Groups are not placed closer than this to the player, so nobody pops in under their nose.")]
        public float minSpawnDistance = 18f;

        static readonly int SitHash = Animator.StringToHash("Sit");
        static readonly int TalkHash = Animator.StringToHash("Talk");

        sealed class Group
        {
            public CityPoi poi;
            public GameObject root;
            public readonly List<Animator> talkers = new List<Animator>();
            public float nextTalk;
        }

        readonly List<Group> groups = new List<Group>();
        readonly HashSet<CityPoi> used = new HashSet<CityPoi>();
        readonly List<CityPoi> candidates = new List<CityPoi>();
        Material wood, cloth;
        Camera cam;
        float nextTick;
        int spawned;

        void Start()
        {
            if (!player)
            {
                var tagged = GameObject.FindWithTag("Player");
                if (tagged) player = tagged.transform;
            }
        }

        void Update()
        {
            if (player == null) return;
            foreach (var g in groups) TickTalk(g);
            if (Time.time < nextTick) return;
            nextTick = Time.time + 1f;

            var db = CityPoiRegistry.Database;
            var lib = TownsfolkLibrary.Instance;
            var clock = WorldClock.Current;
            if (db == null || lib == null || clock == null) return;
            if (cam == null) cam = Camera.main;

            Vector3 p = player.position;
            for (int i = groups.Count - 1; i >= 0; i--)
            {
                var g = groups[i];
                float d = Flat(g.root.transform.position - p);
                if (d > despawnRadius && !Visible(g.root.transform.position)) Remove(i);
            }

            var now = clock.Now;
            float hour = now.Hour;
            // Fewer people out late at night; nobody at 4 a.m.
            float density = ResidentPlanner.CrowdDensity(now);
            int target = Mathf.RoundToInt(maxGroups * Mathf.Clamp01(density * 1.2f));
            if (groups.Count >= target) return;

            candidates.Clear();
            foreach (var poi in db.pois)
            {
                if (used.Contains(poi)) continue;
                if (poi.type != PoiType.Cafe && poi.type != PoiType.Shop && poi.type != PoiType.Restaurant &&
                    poi.type != PoiType.FlowerKiosk && poi.type != PoiType.Market) continue;
                float d = Flat(poi.position - p);
                if (d < minSpawnDistance || d > spawnRadius) continue;
                if (!poi.IsOpen(now.Weekday, hour) || Visible(poi.position)) continue;
                candidates.Add(poi);
            }
            // Most streets have few mapped shops: half the time (and always when none is free)
            // the group is just neighbours chatting somewhere on the pavement.
            if (candidates.Count > 0 && (candidates.Count > 2 || Random.value < 0.5f))
                Spawn(candidates[Random.Range(0, candidates.Count)], lib);
            else
                SpawnStreetChat(p, lib);
        }

        void SpawnStreetChat(Vector3 p, TownsfolkLibrary lib)
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector3 guess = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(minSpawnDistance + 5f, spawnRadius - 5f);
                guess.y = 0f;
                if (!NavMesh.SamplePosition(guess, out var hit, 4f, 1 << 0) || Visible(hit.position)) continue;
                bool crowded = false;
                foreach (var other in groups)
                    if (Flat(other.root.transform.position - hit.position) < 15f) { crowded = true; break; }
                if (crowded) continue;

                var g = new Group { root = new GameObject("Ambient Chat") };
                g.root.transform.SetParent(transform, false);
                g.root.transform.position = hit.position;
                BuildChat(g, lib, hit.position, Vector3.forward, new System.Random(7919 * (++spawned)));
                groups.Add(g);
                return;
            }
        }

        void Spawn(CityPoi poi, TownsfolkLibrary lib)
        {
            Vector3 fwd = poi.position - poi.center; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f || fwd.sqrMagnitude > 150f * 150f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fwd);

            // Keep to the pavement: start from the doorstep, step out a little, snap to the NavMesh.
            Vector3 anchor = poi.position + fwd * 1.2f + side * Random.Range(-2.5f, 2.5f);
            if (!NavMesh.SamplePosition(anchor, out var hit, 2.5f, 1 << 0)) return;
            anchor = hit.position;

            var g = new Group { poi = poi, root = new GameObject("Ambient " + poi.type) };
            g.root.transform.SetParent(transform, false);
            g.root.transform.position = anchor;
            int seed = 7919 * (++spawned) + poi.id.GetHashCode();
            var rng = new System.Random(seed);

            bool terrace = poi.type == PoiType.Cafe || (poi.type == PoiType.Restaurant && rng.NextDouble() < 0.6);
            if (terrace) BuildTable(g, lib, anchor, fwd, rng);
            else BuildChat(g, lib, anchor, fwd, rng);

            groups.Add(g);
            used.Add(poi);
        }

        // Two or three friends round a small table, chairs facing the street as they do in Tunis.
        void BuildTable(Group g, TownsfolkLibrary lib, Vector3 centre, Vector3 fwd, System.Random rng)
        {
            if (wood == null) wood = NewMaterial(new Color(0.16f, 0.3f, 0.2f));
            if (cloth == null) cloth = NewMaterial(new Color(0.85f, 0.83f, 0.78f));
            var t = g.root.transform;
            t.rotation = Quaternion.LookRotation(fwd);
            // The CC0 café table and monobloc chairs when they are built, simple boxes otherwise.
            var props = StreetPropLibrary.Instance;
            var tablePrefab = props != null ? props.Prefab(StreetPropKind.Table) : null;
            var chairPrefab = props != null ? props.Prefab(StreetPropKind.Chair) : null;
            if (tablePrefab != null) Prop(tablePrefab, t, Vector3.zero, Quaternion.identity);
            else
            {
                Box(t, new Vector3(0f, 0.72f, 0f), new Vector3(0.7f, 0.04f, 0.7f), cloth);   // table top
                Box(t, new Vector3(0f, 0.36f, 0f), new Vector3(0.06f, 0.72f, 0.06f), wood);  // leg
            }

            int n = rng.NextDouble() < 0.6 ? 2 : 3;
            for (int i = 0; i < n; i++)
            {
                // Seats round the table, but nobody sits with their back to the street.
                float a = n == 2 ? (i == 0 ? -70f : 70f) : (-80f + i * 80f);
                Vector3 dir = Quaternion.AngleAxis(a + 180f, Vector3.up) * Vector3.forward;   // local, from table to chair
                Vector3 local = dir * 0.75f;
                var chair = new GameObject("Chair").transform;
                chair.SetParent(t, false);
                chair.localPosition = local;
                chair.localRotation = Quaternion.LookRotation(-dir);
                if (chairPrefab != null) Prop(chairPrefab, chair, new Vector3(0f, 0f, -0.08f), Quaternion.identity);
                else
                {
                    Box(chair, new Vector3(0f, 0.43f, -0.05f), new Vector3(0.45f, 0.05f, 0.45f), wood);
                    Box(chair, new Vector3(0f, 0.75f, -0.27f), new Vector3(0.45f, 0.6f, 0.04f), wood);
                }

                var person = lib.Spawn(chair, chair.position, chair.rotation, rng.Next());
                var anim = Prepare(person);
                if (anim != null) { anim.SetBool(SitHash, true); g.talkers.Add(anim); }
            }
        }

        static void Prop(GameObject prefab, Transform parent, Vector3 local, Quaternion rot)
        {
            var go = Instantiate(prefab, parent);
            go.transform.localPosition = local;
            go.transform.localRotation = rot;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
        }

        // Two or three people standing in a loose circle, taking turns to talk.
        void BuildChat(Group g, TownsfolkLibrary lib, Vector3 centre, Vector3 fwd, System.Random rng)
        {
            int n = rng.NextDouble() < 0.65 ? 2 : 3;
            float start = (float)rng.NextDouble() * 360f;
            for (int i = 0; i < n; i++)
            {
                float a = start + i * 360f / n;
                Vector3 off = Quaternion.AngleAxis(a, Vector3.up) * Vector3.forward * 0.55f;
                Vector3 pos = centre + off;
                if (NavMesh.SamplePosition(pos, out var hit, 1f, 1 << 0)) pos = hit.position;
                var person = lib.Spawn(g.root.transform, pos, Quaternion.LookRotation(-off), rng.Next());
                var anim = Prepare(person);
                if (anim != null) g.talkers.Add(anim);
            }
            g.nextTalk = Time.time + Random.Range(0f, 2f);
        }

        // Ambient people are scenery: no physics, no navigation, and the animator only while on screen.
        static Animator Prepare(GameObject person)
        {
            foreach (var c in person.GetComponentsInChildren<Collider>()) Destroy(c);
            var agent = person.GetComponent<NavMeshAgent>();
            if (agent != null) Destroy(agent);
            var anim = person.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;   // keeps the state machine going off screen, so the Sit pose is ready when seen
                anim.SetFloat("Speed", 0f);
            }
            return anim;
        }

        void TickTalk(Group g)
        {
            if (g.talkers.Count == 0 || Time.time < g.nextTalk) return;
            g.nextTalk = Time.time + Random.Range(2.5f, 6f);
            int speaker = Random.Range(0, g.talkers.Count);
            for (int i = 0; i < g.talkers.Count; i++)
                if (g.talkers[i] != null) g.talkers[i].SetBool(TalkHash, i == speaker);
        }

        void Remove(int i)
        {
            var g = groups[i];
            if (g.poi != null) used.Remove(g.poi);
            if (g.root != null) Destroy(g.root);
            groups.RemoveAt(i);
        }

        public int GroupCount => groups.Count;

        bool Visible(Vector3 pos)
        {
            if (cam == null) return false;
            Vector3 v = cam.WorldToViewportPoint(pos + Vector3.up);
            return v.z > 0f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f;
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        static Material NewMaterial(Color c)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            return m;
        }

        static void Box(Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = m;
        }

        void OnDestroy()
        {
            if (wood != null) Destroy(wood);
            if (cloth != null) Destroy(cloth);
        }
    }
}
