using Tunisia.Core;

namespace Tunisia.Game.Interaction
{
    /// How likely someone walking toward you is to nod or wave, by who they are and the hour.
    public static class ReactionLogic
    {
        public static readonly string[] HelloKeys = { "react.hi.0", "react.hi.1", "react.hi.2" };

        /// Chance in [0, 1] that this person greets you as you pass.
        public static float Chance(string persona, DayPhase phase)
        {
            float c;
            switch (persona)
            {
                case "Grandmother":
                case "CafeRegular": c = 0.6f; break;
                case "Tourist": c = 0.5f; break;
                case "Student": c = 0.4f; break;
                case "Shopper":
                case "Commuter": c = 0.3f; break;
                default: c = 0.25f; break;
            }
            if (phase == DayPhase.Night) c *= 0.5f;
            return c;
        }

        /// Chance that the greeting is a nod rather than a wave.
        public static float NodShare(string persona) => persona == "Grandmother" || persona == "Commuter" ? 0.8f : 0.5f;
    }
}
