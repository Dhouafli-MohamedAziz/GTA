namespace Tunisia.Core
{
    /// The phone's achievements: light-hearted easter eggs. Names and descriptions are Loc keys
    /// ("ach.<id>.name" / "ach.<id>.desc"). Unlock state lives in the save (Game.Achievements).
    public static class AchievementDefs
    {
        public static readonly string[] All =
        {
            "first_try_taxi",   // a passing taxi accepts your destination on the very first try
            "taxi_lottery",     // ten taxis refused you
            "taxi_10",          // ten fares in the uncle's taxi
            "klit",             // Khalti called three times while you were busy
            "le_pacha",         // found Le Pacha, the legendary orange cat
            "le_pacha_7",       // found him in all seven of his spots
            "ahla_404",         // typed AHLA
            "postcards_5",      // all five postcards, each in its light
            "one_day",          // finished "One day in Tunis"
            "harissa",          // ate something with harissa and felt it
            "observer",         // ten in-game hours at café tables, watching the street
            "sociable",         // chatted with ten people in the street
            "good_neighbour",   // ran three errands for the elders
        };

        public static string NameKey(string id) => "ach." + id + ".name";
        public static string DescKey(string id) => "ach." + id + ".desc";
    }

    /// Silent = restored from a save (no notice on screen).
    public struct AchievementUnlocked : IGameEvent { public string Id; public bool Silent; }
}
