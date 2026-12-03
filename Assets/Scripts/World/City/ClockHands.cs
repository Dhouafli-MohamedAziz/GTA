using UnityEngine;

namespace Tunisia.World.City
{
    /// Drives the four dials of the Tunis clock tower from the game's WorldClock
    /// (the computer's clock in edit mode).
    [ExecuteAlways]
    public sealed class ClockHands : MonoBehaviour
    {
        public Transform[] hourHands = new Transform[0];
        public Transform[] minuteHands = new Transform[0];
        [Tooltip("Optional fixed time in hours (0-24). Negative = use the real clock.")]
        public float fixedTime = -1f;

        Quaternion[] hourBase, minuteBase;

        void OnEnable() { CacheBase(); }

        void CacheBase()
        {
            hourBase = new Quaternion[hourHands.Length];
            minuteBase = new Quaternion[minuteHands.Length];
            for (int i = 0; i < hourHands.Length; i++) if (hourHands[i]) hourBase[i] = hourHands[i].localRotation;
            for (int i = 0; i < minuteHands.Length; i++) if (minuteHands[i]) minuteBase[i] = minuteHands[i].localRotation;
        }

        void Update()
        {
            if (hourBase == null || hourBase.Length != hourHands.Length || minuteBase.Length != minuteHands.Length) CacheBase();
            float hours;
            if (fixedTime >= 0f) hours = fixedTime;
            else if (Tunisia.Core.WorldClock.Current != null) hours = Tunisia.Core.WorldClock.Current.Now.Hour;
            else
            {
                var now = System.DateTime.Now;
                hours = now.Hour + now.Minute / 60f + now.Second / 3600f;
            }
            float minuteDeg = (hours % 1f) * 360f;
            float hourDeg = (hours % 12f) / 12f * 360f;
            // Viewed from the front (looking down -Z of the hand) a negative Z rotation is clockwise.
            for (int i = 0; i < hourHands.Length; i++)
                if (hourHands[i]) hourHands[i].localRotation = hourBase[i] * Quaternion.AngleAxis(-hourDeg, Vector3.forward);
            for (int i = 0; i < minuteHands.Length; i++)
                if (minuteHands[i]) minuteHands[i].localRotation = minuteBase[i] * Quaternion.AngleAxis(-minuteDeg, Vector3.forward);
        }
    }
}
