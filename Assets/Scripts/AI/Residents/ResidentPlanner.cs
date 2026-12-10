using System;
using System.Collections.Generic;
using Tunisia.Core;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.AI
{
    /// What a resident does next. Pure functions (seeded randomness) so they can be unit-tested.
    public static class ResidentPlanner
    {
        public struct Plan
        {
            public bool stroll;
            public CityPoi poi;
            public float stayMinutes;
        }

        /// Picks a visit (or a stroll) from the persona's weights for this moment, then an open
        /// place of that type within reach. Falls back to a stroll when nothing fits.
        public static Plan Next(Persona persona, WorldTime time, PoiDatabase db, Vector3 from, float maxDistance, System.Random rng)
        {
            Phases now = Persona.Of(time.Phase);
            float total = (persona.strollIn & now) != 0 ? persona.strollWeight : 0f;
            foreach (var v in persona.visits)
                if ((v.when & now) != 0) total += Weight(v, time);

            if (total > 0f && db != null)
            {
                double pick = rng.NextDouble() * total;
                foreach (var v in persona.visits)
                {
                    if ((v.when & now) == 0) continue;
                    pick -= Weight(v, time);
                    if (pick > 0) continue;
                    var poi = PickPlace(db, v.place, from, time, maxDistance, rng);
                    if (poi == null) break;
                    float stay = Mathf.Lerp(v.stayMinutes.x, v.stayMinutes.y, (float)rng.NextDouble());
                    return new Plan { poi = poi, stayMinutes = Mathf.Max(1f, stay) };
                }
            }
            return new Plan { stroll = true, stayMinutes = Mathf.Lerp(2f, 8f, (float)rng.NextDouble()) };
        }

        static float Weight(Persona.Visit v, WorldTime time) => v.weight + (time.IsFriday ? v.fridayBonus : 0f);

        /// One of the three nearest open places of a type within maxDistance (variety without long trips).
        public static CityPoi PickPlace(PoiDatabase db, PoiType type, Vector3 from, WorldTime time, float maxDistance, System.Random rng)
        {
            var candidates = new List<(float d, CityPoi p)>();
            foreach (var p in db.pois)
            {
                if (p.type != type || !p.IsOpen(time.Weekday, time.Hour)) continue;
                float d = Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(p.position.x, 0f, p.position.z));
                if (d <= maxDistance) candidates.Add((d, p));
            }
            if (candidates.Count == 0) return null;
            candidates.Sort((a, b) => a.d.CompareTo(b.d));
            return candidates[rng.Next(Math.Min(3, candidates.Count))].p;
        }

        /// How busy the streets are (0..1) at an hour: quiet at night, a morning rush, the summer
        /// midday lull, and the evening kharja as the peak.
        public static float CrowdDensity(WorldTime time)
        {
            float lull = time.Season == Season.Summer ? 0.3f : 0.5f;
            switch (time.Phase)
            {
                case DayPhase.Night: return time.Hour >= 23f || time.Hour < 1f ? 0.25f : 0.15f;
                case DayPhase.Dawn: return 0.25f;
                case DayPhase.Morning: return time.Hour < 9.5f ? 0.8f : 0.65f;
                case DayPhase.MiddayLull: return lull;
                case DayPhase.Afternoon: return 0.65f;
                case DayPhase.Maghrib: return 0.85f;
                default: return 1f;   // evening kharja
            }
        }

        /// Chooses a persona for a newcomer, weighted by crowd share among those active now.
        public static Persona PickPersona(IList<Persona> personas, DayPhase phase, System.Random rng)
        {
            float total = 0f;
            foreach (var p in personas) if (p != null && p.IsActive(phase)) total += p.crowdShare;
            if (total <= 0f) return null;
            double pick = rng.NextDouble() * total;
            foreach (var p in personas)
            {
                if (p == null || !p.IsActive(phase)) continue;
                pick -= p.crowdShare;
                if (pick <= 0) return p;
            }
            return null;
        }
    }
}
