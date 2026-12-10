using Tunisia.Core;

namespace Tunisia.Game.Interaction
{
    /// What a resident says when greeted: one of the persona's own lines most of the time, and now
    /// and then a word about the moment (good morning, the evening kharja, Friday, the late hour).
    public static class ResidentTalkLogic
    {
        public const int LinesPerPersona = 6;
        public static readonly string[] Personas = { "CafeRegular", "Commuter", "Shopper", "Tourist", "Student", "Grandmother" };

        public static bool Knows(string persona) => System.Array.IndexOf(Personas, persona) >= 0;

        public static string SpeakerKey(string persona) => Knows(persona) ? "who." + persona : "who.default";

        /// The Loc key of the line to say. roll and pick are uniform numbers in [0, 1).
        public static string LineKey(string persona, WorldTime time, double roll, double pick)
        {
            // Tourists always speak their phrasebook; everyone else mentions the moment 30% of the time.
            if (persona != "Tourist" && (roll < 0.3 || !Knows(persona)))
            {
                if (time.IsFriday && time.Hour >= 11f && time.Hour < 16f) return "talk.friday";
                switch (time.Phase)
                {
                    case DayPhase.Night: return "talk.night";
                    case DayPhase.Dawn:
                    case DayPhase.Morning: return "talk.morning";
                    case DayPhase.Maghrib:
                    case DayPhase.EveningKharja: return "talk.evening";
                }
                if (!Knows(persona)) return time.Hour < 12f ? "talk.morning" : "talk.evening";
            }
            int i = (int)(pick * LinesPerPersona);
            if (i >= LinesPerPersona) i = LinesPerPersona - 1;
            return "talk." + persona + "." + i;
        }
    }
}
