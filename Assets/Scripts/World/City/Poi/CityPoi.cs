using System;
using UnityEngine;

namespace Tunisia.World.City
{
    public enum PoiType
    {
        Cafe, FlowerKiosk, Market, Restaurant, Shop, Supermarket, Mall,
        Bank, PostOffice, Hotel, Theatre, Cinema, Mosque, Church, Landmark, Gate,
        School, BusStation, Parking
    }

    [Flags]
    public enum Weekdays
    {
        None = 0, Sunday = 1, Monday = 2, Tuesday = 4, Wednesday = 8, Thursday = 16, Friday = 32, Saturday = 64,
        Weekend = Saturday | Sunday
    }

    /// Opening hours. close may go past 24 for places open after midnight (25 = 01:00 next day).
    [Serializable]
    public struct PoiSchedule
    {
        public float open;
        public float close;
        public Weekdays closedOn;

        public PoiSchedule(float open, float close, Weekdays closedOn = Weekdays.None)
        {
            this.open = open; this.close = close; this.closedOn = closedOn;
        }

        public static readonly PoiSchedule Always = new PoiSchedule(0f, 24f);

        public bool IsClosedAllDay(DayOfWeek day) => (closedOn & Of(day)) != 0;

        public bool IsOpen(DayOfWeek day, float hour)
        {
            if (!IsClosedAllDay(day) && hour >= open && hour < Mathf.Min(close, 24f)) return true;
            if (close > 24f)
            {
                var yesterday = (DayOfWeek)(((int)day + 6) % 7);
                if (!IsClosedAllDay(yesterday) && hour < close - 24f) return true;
            }
            return false;
        }

        public static Weekdays Of(DayOfWeek day) => (Weekdays)(1 << (int)day);

        /// Typical centre-ville hours. Sunday is the quiet day for offices and most shops;
        /// cafés run from dawn until after midnight.
        public static PoiSchedule DefaultFor(PoiType type)
        {
            switch (type)
            {
                case PoiType.Cafe: return new PoiSchedule(6f, 25f);
                case PoiType.FlowerKiosk: return new PoiSchedule(8f, 22f);
                case PoiType.Market: return new PoiSchedule(7f, 14f, Weekdays.Monday);
                case PoiType.Restaurant: return new PoiSchedule(12f, 23f);
                case PoiType.Shop: return new PoiSchedule(9.5f, 20f, Weekdays.Sunday);
                case PoiType.Supermarket: return new PoiSchedule(8.5f, 21f);
                case PoiType.Mall: return new PoiSchedule(10f, 21f);
                case PoiType.Bank: return new PoiSchedule(8f, 16f, Weekdays.Weekend);
                case PoiType.PostOffice: return new PoiSchedule(8f, 17f, Weekdays.Sunday);
                case PoiType.Theatre: return new PoiSchedule(17f, 23.5f, Weekdays.Monday);
                case PoiType.Cinema: return new PoiSchedule(14f, 24f);
                case PoiType.Church: return new PoiSchedule(8f, 18f);
                case PoiType.School: return new PoiSchedule(8f, 17f, Weekdays.Weekend);
                case PoiType.BusStation: return new PoiSchedule(5f, 23f);
                default: return Always;   // hotels, mosques, landmarks, gates, parking
            }
        }
    }

    /// A place people go to: a café terrace, a florist kiosk, the Marché Central...
    [Serializable]
    public sealed class CityPoi
    {
        public string id;
        public long osmId;
        public PoiType type;
        public string nameFr;
        public string nameAr;
        [Tooltip("Where people stand to use the place: on the street in front of it (y = 0).")]
        public Vector3 position;
        [Tooltip("Centre of the building footprint (y = 0).")]
        public Vector3 center;
        public bool medina;
        public PoiSchedule schedule;

        public bool IsOpen(DayOfWeek day, float hour) => schedule.IsOpen(day, hour);
        public override string ToString() => $"{type} '{nameFr}' at {position}";
    }
}
