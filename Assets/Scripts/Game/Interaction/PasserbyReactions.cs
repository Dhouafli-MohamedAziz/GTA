using System.Collections.Generic;
using Tunisia.AI;
using Tunisia.Core;
using UnityEngine;

namespace Tunisia.Game.Interaction
{
    /// People you walk past notice you: an elder nods, a student waves, a regular raises a hand
    /// from across the pavement. Only people coming your way and in view, one at a time, and
    /// nobody greets you twice in a row.
    public sealed class PasserbyReactions : MonoBehaviour
    {
        public float minDistance = 2.5f, maxDistance = 6f;
        public float personCooldown = 40f, globalGap = 2.5f;
        [Range(0f, 1f)] public float barkShare = 0.25f;

        ThirdPersonPlayer player;
        PedestrianCrowd crowd;
        Camera cam;
        float nextScan, nextReaction;
        readonly Dictionary<CityResident, float> lastGreeted = new Dictionary<CityResident, float>();
        readonly System.Random rng = new System.Random();

        public int Reactions { get; private set; }

        void Start()
        {
            player = FindAnyObjectByType<ThirdPersonPlayer>();
            crowd = FindAnyObjectByType<PedestrianCrowd>();
        }

        void Update()
        {
            if (player == null || crowd == null || GameFlow.OnTitle || Time.time < nextScan) return;
            nextScan = Time.time + 0.3f;
            if (Time.time < nextReaction || player.currentVehicle != null) return;
            var clock = WorldClock.Current;
            if (clock == null) return;
            if (cam == null) cam = Camera.main;

            Vector3 p = player.transform.position;
            foreach (var r in crowd.Residents)
            {
                if (r == null || !r.gameObject.activeInHierarchy || r.IsChatting || r.Held || r.persona == null) continue;
                Vector3 to = p - r.transform.position; to.y = 0f;
                float d = to.magnitude;
                if (d < minDistance || d > maxDistance) continue;
                if (Vector3.Dot(r.transform.forward, to / d) < 0.3f) continue;   // coming your way
                if (lastGreeted.TryGetValue(r, out float last) && Time.time - last < personCooldown) continue;
                if (!InView(r.transform.position)) continue;

                // Decide once per approach: a person who doesn't greet you won't be asked again for a while.
                lastGreeted[r] = Time.time;
                string persona = r.persona.name;
                if (rng.NextDouble() >= ReactionLogic.Chance(persona, clock.Now.Phase)) continue;

                var g = r.GetComponent<ResidentGesture>();
                if (g == null) g = r.gameObject.AddComponent<ResidentGesture>();
                if (!g.HasBones) continue;
                bool nod = rng.NextDouble() < ReactionLogic.NodShare(persona);
                g.Play(nod ? ResidentGesture.Kind.Nod : ResidentGesture.Kind.Wave, p + Vector3.up * 1.6f);
                if (!nod && rng.NextDouble() < barkShare)
                    Speech.Say(ResidentTalkLogic.SpeakerKey(persona), ReactionLogic.HelloKeys[rng.Next(ReactionLogic.HelloKeys.Length)], 2f);
                Reactions++;
                nextReaction = Time.time + globalGap;
                return;
            }
        }

        bool InView(Vector3 pos)
        {
            if (cam == null) return true;
            Vector3 v = cam.WorldToViewportPoint(pos + Vector3.up * 1.2f);
            return v.z > 0f && v.x > 0.05f && v.x < 0.95f && v.y > 0.05f && v.y < 0.95f;
        }
    }
}
