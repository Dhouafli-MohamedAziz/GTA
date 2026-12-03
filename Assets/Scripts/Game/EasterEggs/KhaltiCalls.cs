using Tunisia.Core;
using Tunisia.Game.Jobs;
using Tunisia.World.Lighting;
using UnityEngine;

namespace Tunisia.Game.EasterEggs
{
    /// Khalti calls to ask if you've eaten, with a gift for the worst moment: mid-fare, in the
    /// rain. At most every few game hours, between breakfast and bedtime.
    public sealed class KhaltiCalls : MonoBehaviour
    {
        public TaxiShift taxiShift;
        public WeatherController weather;
        [Tooltip("Game hours between calls.")]
        public float minGapHours = 2.5f;
        [Tooltip("Chance per check of calling at an ordinary moment (bad moments always qualify).")]
        public float ordinaryChance = 0.15f;
        public float checkEverySeconds = 20f;

        double lastCallHours = double.NegativeInfinity;
        float timer;
        System.Random rng;

        void Start()
        {
            rng = new System.Random(System.Environment.TickCount);
            if (taxiShift == null) taxiShift = FindAnyObjectByType<TaxiShift>();
            if (weather == null) weather = FindAnyObjectByType<WeatherController>();
            timer = checkEverySeconds;
        }

        void Update()
        {
            var clock = WorldClock.Current;
            if (clock == null || (timer -= Time.deltaTime) > 0f) return;
            timer = checkEverySeconds;

            bool busy = taxiShift != null && taxiShift.Logic != null && taxiShift.Logic.State == TaxiState.Riding;
            bool raining = weather != null && weather.Today.IsRaining(clock.Now.Hour);
            if (!ShouldCall(clock.Now.Hour, clock.TotalHours - lastCallHours, minGapHours, busy || raining, rng.NextDouble() < ordinaryChance)) return;

            lastCallHours = clock.TotalHours;
            Speech.Say("egg.khalti.phone", "egg.khalti.call", 5f);
            EventBus.Publish(new PhoneMessage { FromKey = "msg.khalti.name", TextKey = "egg.khalti.msg" });
            if (busy && GameState.Count("khalti_busy_calls") >= 3) Achievements.Unlock("klit");
        }

        /// Khalti calls between 08:00 and 22:00, not too often, preferably at the worst moment.
        public static bool ShouldCall(float hour, double hoursSinceLast, float minGap, bool badMoment, bool ordinaryRoll)
            => hour >= 8f && hour < 22f && hoursSinceLast >= minGap && (badMoment || ordinaryRoll);
    }
}
