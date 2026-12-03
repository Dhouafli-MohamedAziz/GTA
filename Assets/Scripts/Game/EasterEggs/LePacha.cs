using System.Collections.Generic;
using Tunisia.Core;
using Tunisia.Player;
using Tunisia.World.City;
using UnityEngine;
using UnityEngine.AI;

namespace Tunisia.Game.EasterEggs
{
    /// Le Pacha, the legendary orange cat of the centre-ville. Each day he naps in one of his seven
    /// spots (the market, the theatre steps, the cathedral, Bab Bhar, the clock tower, a café
    /// terrace, a hotel doorway). Pet him to collect the spot.
    public sealed class LePacha : MonoBehaviour
    {
        public const int SpotCount = 7;
        public float petRange = 2.6f;

        readonly List<Vector3> spots = new List<Vector3>();
        GameObject cat;
        Transform tail;
        int placedDay = -1, spotIndex = -1;
        ThirdPersonPlayer player;
        Material fur, dark;

        /// True while the player is close enough to pet him (other E prompts stand aside).
        public static bool PlayerNear { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => PlayerNear = false;

        public IReadOnlyList<Vector3> Spots => spots;
        public int SpotIndex => spotIndex;
        public Vector3 CatPosition => cat != null ? cat.transform.position : Vector3.zero;

        /// Which of the seven spots he picks on a given day (never the same two days running).
        public static int SpotFor(int day) => (int)(((uint)day * 3u + 2u) % SpotCount);

        void Start()
        {
            player = FindAnyObjectByType<ThirdPersonPlayer>();
            FindSpots();
        }

        void FindSpots()
        {
            spots.Clear();
            var db = CityPoiRegistry.Database;
            if (db == null) return;
            // One spot per kind of place, nearest the centre first.
            var wanted = new[] { PoiType.Market, PoiType.Theatre, PoiType.Church, PoiType.Gate, PoiType.Landmark, PoiType.Cafe, PoiType.Hotel };
            foreach (var type in wanted)
            {
                var poi = db.Nearest(type, Vector3.zero);
                if (poi == null) continue;
                Vector3 p = poi.position;
                if (NavMesh.SamplePosition(p, out var hit, 12f, 1)) p = hit.position;   // pavement
                spots.Add(p);
            }
        }

        void Update()
        {
            var clock = WorldClock.Current;
            if (clock == null || spots.Count == 0) return;
            int day = clock.Now.Day;
            if (day != placedDay) Place(day);
            if (cat == null) return;

            if (tail != null) tail.localRotation = Quaternion.Euler(-30f, Mathf.Sin(Time.time * 2.2f) * 35f, 0f);
            PlayerNear = player != null && player.currentVehicle == null &&
                         Vector3.Distance(player.transform.position, cat.transform.position) <= petRange;
            if (!PlayerNear) return;
            Speech.Prompt("egg.pacha.hint");
            if (GameInput.InteractPressed) Pet();
        }

        void Place(int day)
        {
            placedDay = day;
            spotIndex = SpotFor(day) % spots.Count;
            if (cat == null) cat = BuildCat();
            cat.transform.position = spots[spotIndex];
            cat.transform.rotation = Quaternion.Euler(0f, (day * 97) % 360, 0f);
        }

        void Pet()
        {
            int found = 0;
            GameState.Collectibles.Add("pacha." + spotIndex);
            for (int i = 0; i < SpotCount; i++) if (GameState.Collectibles.Contains("pacha." + i)) found++;
            Speech.Say("egg.pacha.name", "egg.pacha.meow", 2.5f);
            SoundCue.At("meow", cat.transform.position + Vector3.up * 0.3f);
            Speech.Toast(Loc.Format("egg.pacha.found", found));
            Achievements.Unlock("le_pacha");
            if (found >= SpotCount) Achievements.Unlock("le_pacha_7");
        }

        GameObject BuildCat()
        {
            fur = Tunisia.Vehicles.CarBodies.NewMaterial(new Color(0.93f, 0.52f, 0.16f));
            fur.SetFloat("_Smoothness", 0.15f);
            dark = Tunisia.Vehicles.CarBodies.NewMaterial(new Color(0.2f, 0.12f, 0.08f));
            var root = new GameObject("LePacha");
            root.transform.SetParent(transform, false);
            Part(root.transform, PrimitiveType.Capsule, new Vector3(0f, 0.17f, 0f), new Vector3(0.24f, 0.17f, 0.42f), Quaternion.Euler(90f, 0f, 0f), fur);   // body, lying down
            Part(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.3f, 0.26f), new Vector3(0.2f, 0.18f, 0.19f), Quaternion.identity, fur);             // head
            foreach (float x in new[] { -0.06f, 0.06f })
            {
                Part(root.transform, PrimitiveType.Cube, new Vector3(x, 0.41f, 0.25f), new Vector3(0.05f, 0.07f, 0.03f), Quaternion.Euler(0f, 0f, 45f), fur);   // ears
                Part(root.transform, PrimitiveType.Sphere, new Vector3(x * 0.8f, 0.32f, 0.35f), new Vector3(0.03f, 0.02f, 0.01f), Quaternion.identity, dark);   // eyes, half closed
            }
            var tailPivot = new GameObject("TailPivot").transform;
            tailPivot.SetParent(root.transform, false);
            tailPivot.localPosition = new Vector3(0f, 0.16f, -0.2f);
            Part(tailPivot, PrimitiveType.Capsule, new Vector3(0f, 0f, -0.15f), new Vector3(0.05f, 0.15f, 0.05f), Quaternion.Euler(90f, 0f, 0f), fur);
            tail = tailPivot;
            return root;
        }

        static void Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
        {
            var p = GameObject.CreatePrimitive(type);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localRotation = rot;
            p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = m;
        }

        void OnDestroy() { PlayerNear = false; if (fur) Destroy(fur); if (dark) Destroy(dark); }
    }
}
