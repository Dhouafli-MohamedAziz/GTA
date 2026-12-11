using UnityEngine;

namespace Tunisia.Core
{
    [CreateAssetMenu(menuName = "Tunisia/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("World")]
        public double originLat = 36.7983;
        public double originLon = 10.1714;
        public float textureTileSize = 3.2f;

        [Header("Budgets")]
        public int maxPedestrians = 60;
        public int maxTrafficCars = 80;

        [Header("Time")]
        [Tooltip("Real minutes for one in-game day.")]
        public float dayLengthMinutes = 20f;
        public float startHour = 9f;
        [Tooltip("Calendar date of the first day (drives the weekday, season and sun path).")]
        public int startYear = 2026, startMonth = 5, startDay = 14;
        [Tooltip("Tunisia is UTC+1 all year (no daylight saving).")]
        public float utcOffsetHours = 1f;

        public System.DateTime StartDate
        {
            get
            {
                int y = Mathf.Clamp(startYear, 1, 9999), m = Mathf.Clamp(startMonth, 1, 12);
                return new System.DateTime(y, m, Mathf.Clamp(startDay, 1, System.DateTime.DaysInMonth(y, m)));
            }
        }
    }
}
