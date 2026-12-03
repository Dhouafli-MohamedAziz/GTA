using Tunisia.Core;

namespace Tunisia.Game
{
    /// Shortcuts for putting localised lines, notices and prompts on the HUD.
    public static class Speech
    {
        /// A spoken line: Derja with a subtitle in the player's language.
        public static void Say(string speakerKey, string lineKey, float seconds = 4.5f, params object[] args)
        {
            var (spoken, sub) = Loc.Line(lineKey, args);
            EventBus.Publish(new SubtitleShown { Speaker = Loc.Get(speakerKey), Spoken = spoken, Subtitle = sub, Seconds = seconds });
        }

        public static void Toast(string text, float seconds = 4f) => EventBus.Publish(new ToastShown { Text = text, Seconds = seconds });

        public static void Prompt(string key) => EventBus.Publish(new PromptShown { Text = Loc.Get(key) });
    }
}
