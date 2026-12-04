using UnityEngine;

namespace Tunisia.Core
{
    /// Where the game is between the title screen, play and the pause menu, shared by modules
    /// that cannot see each other (the menu is in UI, the save in Game).
    public static class GameFlow
    {
        /// A save was found and loaded when the scene started (the title offers "Continue").
        public static bool SaveExists;
        /// Set before reloading the scene for a new game, so play starts straight away.
        public static bool SkipTitle;
        /// The title screen or the pause menu is open.
        public static bool MenuOpen;
        /// The title screen is open (the city is a backdrop, nothing should talk to the player).
        public static bool OnTitle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { SaveExists = false; SkipTitle = false; MenuOpen = false; OnTitle = false; }
    }

    /// The title screen or the pause menu opened or closed.
    public struct GameMenuChanged : IGameEvent { public bool Open; public bool Title; }
}
