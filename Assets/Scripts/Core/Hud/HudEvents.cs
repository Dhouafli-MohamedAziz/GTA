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

    /// The phone was opened or closed (systems pause input while it is open).
    public struct PhoneToggled : IGameEvent { public bool Open; }
}
