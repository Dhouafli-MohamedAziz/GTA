using Tunisia.Core;

namespace Tunisia.Game
{
    /// Unlocks the phone's achievements (AchievementDefs) and keeps them in the save as
    /// collectibles named "ach.<id>".
    public static class Achievements
    {
        public static string Key(string id) => "ach." + id;

        public static bool IsUnlocked(string id) => GameState.Collectibles.Contains(Key(id));

        /// Unlocks once; returns true the first time and shows a notice.
        public static bool Unlock(string id)
        {
            if (!GameState.Collectibles.Add(Key(id))) return false;
            EventBus.Publish(new AchievementUnlocked { Id = id });
            return true;
        }

        /// Tells the HUD which achievements a loaded save already has.
        public static void PublishUnlocked()
        {
            foreach (var id in AchievementDefs.All)
                if (IsUnlocked(id)) EventBus.Publish(new AchievementUnlocked { Id = id, Silent = true });
        }
    }
}
