using System.Collections.Generic;
using Tunisia.Core;
using Tunisia.Player;
using Tunisia.Vehicles;
using UnityEngine;
using UnityEngine.AI;

namespace Tunisia.Game.Events
{
    /// A white louage parked at the kerb and its caller shouting destinations at passers-by.
    sealed class LouageCallerEvent : IStreetEvent
    {
        static readonly string[] Calls = { "evt.louage.call1", "evt.louage.call2", "evt.louage.call3" };
        EventContext ctx;
        GameObject louage, caller;
        float life = 240f, shout;

        public bool Begin(EventContext c)
        {
            ctx = c;
            if (c.traffic == null || !c.TryLaneSpot(25f, 70f, 20f, true, out _, out _, out var pos, out var fwd)) return false;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            louage = new GameObject("Event_Louage");
            louage.transform.SetPositionAndRotation(pos + right * 3.2f, Quaternion.LookRotation(fwd));
            CarBodies.Build(louage.transform, TrafficKind.Louage, CarBodies.LouageWhite, c.traffic.MaterialFor);
            caller = EventDirector.Person("Event_LouageCaller", pos + right * 5f + fwd * 2f, new Color(0.35f, 0.3f, 0.25f), false, c.traffic);
            return true;
        }

        public bool Tick(float dt)
        {
            life -= dt;
            if (caller != null) caller.transform.rotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.7f) * 60f, 0f);   // turning to everyone
            float d = ctx.DistanceToPlayer(caller.transform.position);
            if (d < 30f && (shout -= dt) <= 0f)
            {
                shout = 6f;
                Speech.Say("evt.louage.caller", Calls[ctx.rng.Next(Calls.Length)], 3.5f);
            }
            return life > 0f && d < 250f;
        }

        public string PromptKey => null;
        public void Interact() { }

        public void End()
        {
            if (louage) Object.Destroy(louage);
            if (caller) Object.Destroy(caller);
        }
    }

    /// A wedding convoy: a ribboned white car leading four more, honking and ululating through the
    /// evening streets. The followers take the same turns as the leader.
    sealed class ZaffaEvent : IStreetEvent
    {
        EventContext ctx;
        readonly List<TrafficCar> convoy = new List<TrafficCar>();
        float life = 150f, honk = 2f, drum = 0f, beep = 0.5f;

        public bool Begin(EventContext c)
        {
            ctx = c;
            if (c.traffic == null || !c.TryLaneSpot(60f, 140f, 60f, true, out int lane, out float along, out _, out _)) return false;
            float lead = Mathf.Min(along + 20f, c.graph.lanes[lane].length - 2f);
            var colours = new[] { Color.white, new Color(0.15f, 0.15f, 0.17f), new Color(0.55f, 0.57f, 0.6f), CarBodies.LouageWhite, new Color(0.55f, 0.1f, 0.12f) };
            for (int i = 0; i < 5; i++)
            {
                float a = lead - i * 9f;
                if (a < 2f) break;
                var kind = i == 3 ? TrafficKind.Louage : TrafficKind.Car;
                var car = c.traffic.SpawnPinned(lane, a, kind, colours[i]);
                car.temperament = 0.6f;   // weddings take their time
                convoy.Add(car);
            }
            if (convoy.Count < 3) { End(); return false; }
            // Ribbons on the bride's car.
            var pink = c.traffic.MaterialFor(new Color(1f, 0.6f, 0.75f));
            EventDirector.Part(convoy[0].transform, PrimitiveType.Cube, new Vector3(0f, 1.42f, -0.2f), new Vector3(0.12f, 0.05f, 2.3f), pink);
            EventDirector.Part(convoy[0].transform, PrimitiveType.Cube, new Vector3(0f, 1.15f, 1.6f), new Vector3(1.2f, 0.06f, 0.1f), pink);
            for (int i = 1; i < convoy.Count; i++)
            {
                var follower = convoy[i];
                convoy[0].EnteredLane += l => { if (follower != null) follower.route.Enqueue(l); };
            }
            Speech.Toast(Loc.Get("evt.zaffa.toast"));
            return true;
        }

        public bool Tick(float dt)
        {
            life -= dt;
            if (convoy.Count == 0 || convoy[0] == null) return false;
            float d = ctx.DistanceToPlayer(convoy[0].transform.position);
            if (d < 90f && (beep -= dt) <= 0f)
            {
                beep = 2.2f + (float)ctx.rng.NextDouble() * 2f;
                var car = convoy[ctx.rng.Next(convoy.Count)];
                if (car != null) SoundCue.At("horn_double", car.transform.position + Vector3.up);
            }
            if (d < 70f && (drum -= dt) <= 0f)
            {
                drum = 4.3f;   // two bars of maqsum, from the open window of the second car
                if (convoy.Count > 1 && convoy[1] != null) SoundCue.At("darbouka", convoy[1].transform.position + Vector3.up, 0.9f);
            }
            if (d < 45f && (honk -= dt) <= 0f)
            {
                honk = 7f;
                Speech.Say("evt.zaffa.speaker", "evt.zaffa.honk", 3f);
            }
            return life > 0f && d < 300f;
        }

        public string PromptKey => null;
        public void Interact() { }

        public void End()
        {
            foreach (var c in convoy) if (c != null) ctx.traffic.Release(c);
            convoy.Clear();
        }
    }

    /// Two lost tourists with sun hats looking for the Medina. Help them for a little reputation.
    sealed class LostTouristsEvent : IStreetEvent
    {
        EventContext ctx;
        GameObject a, b;
        ThirdPersonPlayer player;
        float life = 240f, talk = -1f;
        int step;
        bool inReach;

        public string PromptKey => step == 0 && inReach ? "evt.tourist.hint" : null;
        public void Interact() { if (step == 0) { step = 1; talk = 0f; } }

        public bool Begin(EventContext c)
        {
            ctx = c;
            if (c.traffic == null) return false;
            player = Object.FindAnyObjectByType<ThirdPersonPlayer>();
            for (int i = 0; i < 20; i++)
            {
                float ang = (float)(c.rng.NextDouble() * Mathf.PI * 2f);
                Vector3 guess = c.player.position + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 14f;
                if (!NavMesh.SamplePosition(guess, out var hit, 6f, 1)) continue;   // pavement only
                a = EventDirector.Person("Event_Tourist_A", hit.position, new Color(0.95f, 0.55f, 0.45f), true, c.traffic);
                b = EventDirector.Person("Event_Tourist_B", hit.position + new Vector3(0.7f, 0f, 0.3f), new Color(0.4f, 0.65f, 0.85f), true, c.traffic);
                return true;
            }
            return false;
        }

        public bool Tick(float dt)
        {
            life -= dt;
            if (a == null) return false;
            Vector3 look = ctx.player.position - a.transform.position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) { a.transform.rotation = Quaternion.LookRotation(look); b.transform.rotation = a.transform.rotation; }
            float d = ctx.DistanceToPlayer(a.transform.position);

            if (step == 0)
            {
                if (d < 9f && talk < 0f) { Speech.Say("evt.tourist.speaker", "evt.tourist.ask", 4f); talk = 10f; }
                if (talk > 0f) talk -= dt;
                inReach = d < 3f && (player == null || player.currentVehicle == null);
            }
            else
            {
                talk -= dt;
                if (talk <= 0f)
                {
                    if (step == 1) { Speech.Say("evt.tourist.you", "evt.tourist.answer", 4f); talk = 4f; step = 2; }
                    else if (step == 2)
                    {
                        Speech.Say("evt.tourist.speaker", "evt.tourist.thanks", 3f);
                        GameState.Reputation++;
                        GameState.Count("tourists_helped");
                        Speech.Toast(Loc.Get("evt.tourist.rep"));
                        talk = 6f; step = 3;
                    }
                    else return false;   // they wander off
                }
            }
            return life > 0f && d < 120f;
        }

        public void End()
        {
            if (a) Object.Destroy(a);
            if (b) Object.Destroy(b);
        }
    }
}
