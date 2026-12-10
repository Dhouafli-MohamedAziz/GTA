using System;
using UnityEngine;

namespace Tunisia.Core
{
    /// Game time for the whole city. Systems read WorldClock.Current.Now, or listen for HourChanged,
    /// PhaseChanged and DayChanged on the EventBus.
    [DefaultExecutionOrder(-500)]
    public sealed class WorldClock : MonoBehaviour
    {
        public static WorldClock Current { get; private set; }

        [SerializeField] GameConfig config;
        [Tooltip("Multiplies the configured day length (debug fast-forward). 0 freezes time.")]
        public float speed = 1f;
        /// Stops time without touching Time.timeScale (the title screen).
        [System.NonSerialized] public bool Paused;
        /// A temporary fast-forward on top of speed (sitting at a café); 1 = none.
        [System.NonSerialized] public float Boost = 1f;

        double totalHours;
        DateTime startDate;
        WorldTime now;

        public WorldTime Now => now;
        public GameConfig Config => config;
        /// In-game hours that pass per real second at speed 1.
        public float HoursPerSecond => config != null && config.dayLengthMinutes > 0f ? 24f / (config.dayLengthMinutes * 60f) : 0.02f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            if (Current != null && Current != this)
            {
                Debug.LogWarning("WorldClock: a second clock was disabled.", this);
                enabled = false;
                return;
            }
            Current = this;
            Configure(config);
        }

        /// Sets the config and resets time to its start date and hour (Awake does this; tools and
        /// tests can call it directly).
        public void Configure(GameConfig gameConfig)
        {
            config = gameConfig;
            startDate = config != null ? config.StartDate : new DateTime(2026, 5, 14);
            totalHours = config != null ? config.startHour : 9.0;
            now = Evaluate(totalHours);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void Start()
        {
            // Lets listeners that subscribed in OnEnable sync to the starting phase.
            EventBus.Publish(new PhaseChanged { Previous = now.Phase, Time = now });
        }

        void Update()
        {
            if (!Paused && speed > 0f) Advance(Time.deltaTime * HoursPerSecond * speed * Mathf.Max(0f, Boost));
        }

        public void Advance(double hours) => SetTotalHours(totalHours + Math.Max(0.0, hours));

        /// Hours since midnight of the first day (what a save file stores).
        public double TotalHours => totalHours;

        /// Restores a saved time without replaying the hours in between (events still fire once).
        public void Restore(double savedTotalHours) => SetTotalHours(Math.Max(0.0, savedTotalHours));

        /// Jumps to an hour of the current day, or of the next day when that hour has passed.
        public void SkipTo(float hour)
        {
            double dayStart = Math.Floor(totalHours / 24.0) * 24.0;
            double target = dayStart + Mathf.Repeat(hour, 24f);
            if (target <= totalHours) target += 24.0;
            SetTotalHours(target);
        }

        void SetTotalHours(double value)
        {
            WorldTime before = now;
            totalHours = value;
            now = Evaluate(totalHours);
            if (now.Day != before.Day) EventBus.Publish(new DayChanged { Time = now });
            if (now.Day != before.Day || now.WholeHour != before.WholeHour) EventBus.Publish(new HourChanged { Time = now });
            if (now.Phase != before.Phase) EventBus.Publish(new PhaseChanged { Previous = before.Phase, Time = now });
        }

        WorldTime Evaluate(double hours)
        {
            double lat = config != null ? config.originLat : 36.800244;
            double lon = config != null ? config.originLon : 10.1862;
            double utc = config != null ? config.utcOffsetHours : 1.0;
            return WorldTime.At(startDate, hours, lat, lon, utc);
        }
    }
}
