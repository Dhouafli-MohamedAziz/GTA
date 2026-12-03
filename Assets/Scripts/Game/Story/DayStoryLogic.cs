namespace Tunisia.Game.Story
{
    /// "One day in Tunis", the vertical slice: Khalti's call, a taxi shift for the uncle, a postcard
    /// at golden hour, then the evening kharja on Avenue Bourguiba. Pure: fed with what the world
    /// reports, it says which step the day is on.
    public sealed class DayStoryLogic
    {
        public enum Step { Call, Fares, Postcard, Kharja, Done }

        public const int FaresNeeded = 2;
        public const float KharjaRadius = 160f;   // metres from the Clock Tower, along Bourguiba

        public Step Current { get; private set; }
        int faresAtStart = -1;

        public DayStoryLogic(Step start = Step.Call, int faresAtStart = -1)
        {
            Current = start;
            this.faresAtStart = faresAtStart;
        }

        public int FaresAtStart => faresAtStart;
        public int FaresDone(int faresNow) => faresAtStart < 0 ? 0 : System.Math.Max(0, faresNow - faresAtStart);

        /// The call has been read: start counting fares from here.
        public bool Answer(int faresNow)
        {
            if (Current != Step.Call) return false;
            faresAtStart = faresNow;
            Current = Step.Fares;
            return true;
        }

        public bool OnFares(int faresNow)
        {
            if (Current != Step.Fares || FaresDone(faresNow) < FaresNeeded) return false;
            Current = Step.Postcard;
            return true;
        }

        public bool OnPostcard(bool golden)
        {
            if (Current != Step.Postcard || !golden) return false;
            Current = Step.Kharja;
            return true;
        }

        /// Walking (not driving) near the Clock Tower during the evening promenade.
        public bool OnKharja(bool isKharja, bool onFoot, float distanceToClockTower)
        {
            if (Current != Step.Kharja || !isKharja || !onFoot || distanceToClockTower > KharjaRadius) return false;
            Current = Step.Done;
            return true;
        }

        public string ObjectiveKey => Current == Step.Done ? null : "story." + Current.ToString().ToLowerInvariant();
    }
}
