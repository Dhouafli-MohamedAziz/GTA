using System;

namespace Tunisia.Core
{
    /// The rhythm of a Tunis day (docs/GAME_DESIGN.md, pillar 7). Phases that depend on the sun
    /// (dawn, maghrib) move with the season.
    public enum DayPhase { Night, Dawn, Morning, MiddayLull, Afternoon, Maghrib, EveningKharja }

    public enum Season { Winter, Spring, Summer, Autumn }

    /// A moment of game time. Pure value: safe to build in tests and in edit mode.
    public readonly struct WorldTime
    {
        public const float MiddayLullStart = 13f, MiddayLullEnd = 16f, KharjaEnd = 23f;

        /// Midnight of the current day.
        public readonly DateTime Date;
        /// Whole days since the game started (0 on the first day).
        public readonly int Day;
        /// Clock hour in [0, 24).
        public readonly float Hour;
        public readonly float Sunrise, Sunset;

        public WorldTime(DateTime date, int day, float hour, float sunrise, float sunset)
        {
            Date = date; Day = day; Hour = hour; Sunrise = sunrise; Sunset = sunset;
        }

        /// Builds the time that is totalHours after midnight of startDate.
        public static WorldTime At(DateTime startDate, double totalHours, double latitude, double longitude, double utcOffsetHours)
        {
            if (totalHours < 0) totalHours = 0;
            int day = (int)Math.Floor(totalHours / 24.0);
            float hour = (float)(totalHours - day * 24.0);
            if (hour >= 24f) hour = 0f;
            DateTime date = startDate.Date.AddDays(day);
            SolarMath.SunriseSunset(date.DayOfYear, latitude, longitude, utcOffsetHours, out float rise, out float set);
            return new WorldTime(date, day, hour, rise, set);
        }

        public DayOfWeek Weekday => Date.DayOfWeek;
        public int DayOfYear => Date.DayOfYear;
        public bool IsFriday => Date.DayOfWeek == DayOfWeek.Friday;
        public int WholeHour => (int)Hour;
        public int Minute => (int)((Hour - (int)Hour) * 60f);
        public Season Season => SeasonOf(Date.Month);
        public DayPhase Phase => PhaseAt(Hour, Sunrise, Sunset);

        public static Season SeasonOf(int month)
        {
            if (month == 12 || month <= 2) return Season.Winter;
            if (month <= 5) return Season.Spring;
            if (month <= 8) return Season.Summer;
            return Season.Autumn;
        }

        /// Dawn is the hour either side of sunrise; maghrib runs from half an hour before sunset to
        /// 45 minutes after; the evening kharja (the promenade) lasts until 23:00.
        public static DayPhase PhaseAt(float hour, float sunrise, float sunset)
        {
            if (hour < sunrise - 1f || hour >= KharjaEnd) return DayPhase.Night;
            if (hour < sunrise + 1f) return DayPhase.Dawn;
            if (hour < MiddayLullStart) return DayPhase.Morning;
            if (hour < MiddayLullEnd) return DayPhase.MiddayLull;
            if (hour < sunset - 0.5f) return DayPhase.Afternoon;
            if (hour < sunset + 0.75f) return DayPhase.Maghrib;
            return DayPhase.EveningKharja;
        }

        public override string ToString() => $"Day {Day + 1} {Weekday} {WholeHour:00}:{Minute:00} ({Phase})";
    }

    public struct HourChanged : IGameEvent { public WorldTime Time; }
    public struct PhaseChanged : IGameEvent { public DayPhase Previous; public WorldTime Time; }
    public struct DayChanged : IGameEvent { public WorldTime Time; }
}
