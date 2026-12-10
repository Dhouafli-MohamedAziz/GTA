using System.Collections.Generic;
using Tunisia.AI;
using Tunisia.Core;
using Tunisia.Player;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Game.Interaction
{
    /// Say hello to people in the street. Walk up to a resident, press E ("Aslema"): they stop,
    /// turn to you and answer with a line that fits who they are and the time of day. Press E again
    /// while they are still talking to ask for a café nearby, which they mark on the map.
    /// Food stalls, the cat, the taxi and street events keep priority: when any of them shows its
    /// prompt this frame, residents stay quiet.
    [DefaultExecutionOrder(900)]   // after every other system has had its chance to show a prompt
    public sealed class ResidentChat : MonoBehaviour
    {
        public float reach = 2.6f;
        public float talkSeconds = 4.5f;
        public int sociableTarget = 10;
        public const string TalkedCounter = "talked_people";

        ThirdPersonPlayer player;
        PedestrianCrowd crowd;
        int otherPromptFrame = -1;
        bool publishing;
        CityResident lastTalked;
        float lastTalkTime = -99f;
        bool askedDirections;
        string hintName;
        readonly HashSet<CityResident> greeted = new HashSet<CityResident>();
        System.Random rng = new System.Random();

        void OnEnable() => EventBus.Subscribe<PromptShown>(OnPrompt);
        void OnDisable() => EventBus.Unsubscribe<PromptShown>(OnPrompt);

        void OnPrompt(PromptShown e) { if (!publishing) otherPromptFrame = Time.frameCount; }

        void Start()
        {
            player = FindAnyObjectByType<ThirdPersonPlayer>();
            crowd = FindAnyObjectByType<PedestrianCrowd>();
        }

        void Update()
        {
            TickHint();
        }

        void LateUpdate()
        {
            if (player == null || crowd == null || GameInput.Blocked || GameFlow.OnTitle) return;
            if (player.currentVehicle != null || otherPromptFrame == Time.frameCount) return;

            var who = Nearest();
            if (who == null) return;

            bool again = who == lastTalked && Time.time - lastTalkTime < talkSeconds + 2f && !askedDirections;
            publishing = true;
            Speech.Prompt(again ? "talk.again" : "talk.prompt");
            publishing = false;

            if (!GameInput.InteractPressed) return;
            if (again) Directions(who);
            else Greet(who);
        }

        CityResident Nearest()
        {
            Vector3 p = player.transform.position, fwd = player.transform.forward;
            CityResident best = null;
            float bestD = reach * reach;
            foreach (var r in crowd.Residents)
            {
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                Vector3 to = r.transform.position - p; to.y = 0f;
                float d = to.sqrMagnitude;
                if (d >= bestD) continue;
                // Somebody roughly in front: not the person walking away behind you.
                if (d > 0.5f && Vector3.Dot(to.normalized, fwd) < 0.2f) continue;
                bestD = d; best = r;
            }
            return best;
        }

        /// Greets a resident (what pressing E next to them does).
        public void Greet(CityResident who)
        {
            string persona = who.persona != null ? who.persona.name : "";
            var clock = WorldClock.Current;
            string line = clock != null
                ? ResidentTalkLogic.LineKey(persona, clock.Now, rng.NextDouble(), rng.NextDouble())
                : "talk.morning";
            who.Chat(player.transform.position, talkSeconds);
            Speech.Say(ResidentTalkLogic.SpeakerKey(persona), line, talkSeconds);

            lastTalked = who; lastTalkTime = Time.time; askedDirections = false;
            if (greeted.Add(who) && GameState.Count(TalkedCounter) >= sociableTarget)
                Achievements.Unlock("sociable");
        }

        /// Asks the resident for a café nearby; they mark it on the map.
        public void Directions(CityResident who)
        {
            askedDirections = true;
            lastTalkTime = Time.time;
            string persona = who.persona != null ? who.persona.name : "";
            who.Chat(player.transform.position, talkSeconds);

            var clock = WorldClock.Current;
            var db = CityPoiRegistry.Database;
            CityPoi cafe = null;
            if (db != null && clock != null)
            {
                // The nearest open café that is a short walk away (not the one we are standing at).
                float best = float.MaxValue;
                Vector3 p = player.transform.position;
                foreach (var c in db.OfType(PoiType.Cafe))
                {
                    if (!c.IsOpen(clock.Now.Weekday, clock.Now.Hour)) continue;
                    float d = Vector3.Distance(Flat(c.position), Flat(p));
                    if (d < 25f || d > 400f || d >= best) continue;
                    best = d; cafe = c;
                }
            }
            if (cafe == null)
            {
                Speech.Say(ResidentTalkLogic.SpeakerKey(persona), "talk.dir.none", talkSeconds);
                return;
            }
            hintName = !string.IsNullOrEmpty(cafe.nameFr) ? cafe.nameFr : PoiCatalog.GenericFr(PoiType.Cafe);
            int metres = Mathf.RoundToInt(Vector3.Distance(Flat(cafe.position), Flat(player.transform.position)) / 10f) * 10;
            Speech.Say(ResidentTalkLogic.SpeakerKey(persona), "talk.dir", talkSeconds, hintName, metres);
            Gps.HasHint = true;
            Gps.Hint = cafe.position;
        }

        // The café pin goes away once you get there.
        void TickHint()
        {
            if (!Gps.HasHint || player == null) return;
            if (Vector3.Distance(Flat(Gps.Hint), Flat(player.transform.position)) < 12f)
            {
                Gps.HasHint = false;
                Speech.Toast(Loc.Format("talk.dir.here", hintName ?? ""), 3f);
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
