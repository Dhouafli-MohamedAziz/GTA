using System;
using System.Collections.Generic;
using Tunisia.Core;

namespace Tunisia.Game.Events
{
    /// When a random street event may happen: in which phases of the day, on which weekdays,
    /// how likely compared to the others, and how long before it can happen again.
    public sealed class StreetEventDef
    {
        public string id;
        public int phaseMask;                 // bits: 1 << (int)DayPhase
        public int dayMask = 0x7F;            // bits: 1 << (int)DayOfWeek
        public float weight = 1f;
        public float summerBoost = 1f;        // multiplier in summer (zmagria season, weddings)
        public float cooldownHours = 3f;

        public static int Phases(params DayPhase[] phases) { int m = 0; foreach (var p in phases) m |= 1 << (int)p; return m; }
        public static int Days(params DayOfWeek[] days) { int m = 0; foreach (var d in days) m |= 1 << (int)d; return m; }

        public bool Allowed(WorldTime t) => (phaseMask & (1 << (int)t.Phase)) != 0 && (dayMask & (1 << (int)t.Weekday)) != 0;
        public float WeightAt(WorldTime t) => weight * (t.Season == Season.Summer ? summerBoost : 1f);
    }

    /// The random street events of the centre-ville and the weighted pick between them.
    public static class StreetEvents
    {
        public const string Louage = "louage_caller", Zaffa = "wedding_zaffa", Tourists = "lost_tourists";

        public static readonly IReadOnlyList<StreetEventDef> All = new[]
        {
            new StreetEventDef { id = Louage, phaseMask = StreetEventDef.Phases(DayPhase.Morning, DayPhase.MiddayLull, DayPhase.Afternoon), weight = 1f, cooldownHours = 3f },
            new StreetEventDef
            {
                id = Zaffa, phaseMask = StreetEventDef.Phases(DayPhase.Maghrib, DayPhase.EveningKharja),
                dayMask = StreetEventDef.Days(DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday),
                weight = 1.2f, summerBoost = 2f, cooldownHours = 4f,
            },
            new StreetEventDef { id = Tourists, phaseMask = StreetEventDef.Phases(DayPhase.Morning, DayPhase.Afternoon, DayPhase.Maghrib), weight = 0.8f, summerBoost = 1.5f, cooldownHours = 3f },
        };

        /// Picks an allowed event whose cooldown has passed, by weight; null if none qualifies.
        public static StreetEventDef Pick(IReadOnlyList<StreetEventDef> defs, WorldTime t, Func<string, double> hoursSince, Random rng)
        {
            float total = 0f;
            var candidates = new List<StreetEventDef>();
            foreach (var d in defs)
            {
                if (!d.Allowed(t) || hoursSince(d.id) < d.cooldownHours) continue;
                candidates.Add(d);
                total += d.WeightAt(t);
            }
            if (candidates.Count == 0 || total <= 0f) return null;
            double r = rng.NextDouble() * total;
            foreach (var d in candidates)
            {
                r -= d.WeightAt(t);
                if (r <= 0) return d;
            }
            return candidates[candidates.Count - 1];
        }
    }
}
