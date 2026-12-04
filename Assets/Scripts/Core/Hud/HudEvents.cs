namespace Tunisia.Core
{
    /// The current job's panel on the HUD. Active = false hides it.
    public struct JobHudChanged : IGameEvent
    {
        public bool Active;
        public string Title, Objective, Meter, Hint;
    }

    /// A spoken line at the bottom of the screen: Derja original plus a subtitle.
    public struct SubtitleShown : IGameEvent
    {
        public string Speaker, Spoken, Subtitle;
        public float Seconds;
    }

    /// An interaction prompt above the subtitles ("E: hail the taxi"). Keep publishing it every
    /// frame while it applies; the HUD hides it shortly after it stops arriving.
    public struct PromptShown : IGameEvent { public string Text; }

    /// A short notice at the top of the screen ("Paid 3,400 DT").
    public struct ToastShown : IGameEvent { public string Text; public float Seconds; }

    /// A message arriving on the phone.
    public struct PhoneMessage : IGameEvent { public string FromKey, TextKey; }

    /// Progress of a job for the phone's Jobs app.
    public struct JobStatsChanged : IGameEvent { public string JobId; public int Completed; public int Earned; }

    /// A sound to play: Id names a cue known to the audio module ("horn", "horn_double",
    /// "darbouka", "meow"...). Positional cues play in 3D at Position.
    public struct SoundCue : IGameEvent
    {
        public string Id;
        public UnityEngine.Vector3 Position;
        public bool Positional;
        public float Volume;   // 0 means the default

        public static void Play(string id) => EventBus.Publish(new SoundCue { Id = id });
        public static void At(string id, UnityEngine.Vector3 p, float volume = 0f) => EventBus.Publish(new SoundCue { Id = id, Position = p, Positional = true, Volume = volume });
    }

    /// The phone was opened or closed (systems pause input while it is open).
    public struct PhoneToggled : IGameEvent { public bool Open; }

    /// The story's current objective, shown under the clock. Null or empty hides it.
    public struct StoryObjective : IGameEvent { public string Text; }

    /// Photo mode opened or closed. Clean = hide everything for the frame being captured.
    public struct PhotoModeChanged : IGameEvent { public bool Active; public bool Clean; public string Hint; }

    /// The phone asks to save now, or to wipe the save and start a new game.
    public struct SaveRequested : IGameEvent
    {
        public bool NewGame;
        /// Save, then go back to the title screen.
        public bool ToTitle;
        /// Save, then close the game.
        public bool Quit;
    }

    /// The game was saved (Clock is the game time, for the phone's "saved at").
    public struct GameSaved : IGameEvent { public string Clock; public bool Manual; }

    /// Something (the phone's camera app) asks for photo mode.
    public struct PhotoModeRequested : IGameEvent { }
}
