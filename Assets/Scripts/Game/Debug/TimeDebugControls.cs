using Tunisia.Core;
using Tunisia.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tunisia.Game.DebugTools
{
    /// Development-only time scrubber (editor and development builds):
    /// Shift+F3 shows the clock, Shift+F6 adds one hour, Shift+F7 jumps to the next phase, Shift+F8 cycles 1× / 10× / 60× speed.
    public sealed class TimeDebugControls : MonoBehaviour
    {
        static readonly float[] Speeds = { 1f, 10f, 60f };
        public bool showOverlay = false;   // the HUD shows the clock; F3 adds the debug line
        int speedIndex;
        GUIStyle style;

        void Awake()
        {
            if (!Debug.isDebugBuild) enabled = false;
        }

        void Update()
        {
            var clock = WorldClock.Current;
            var kb = Keyboard.current;
            if (clock == null || kb == null) return;
            // Shift + F-key only, and never behind a menu: a stray F6-F8 used to jump the clock.
            if (!kb.shiftKey.isPressed || GameInput.Blocked) return;
            if (kb.f3Key.wasPressedThisFrame) showOverlay = !showOverlay;
            if (kb.f6Key.wasPressedThisFrame) clock.Advance(1.0);
            if (kb.f7Key.wasPressedThisFrame) clock.SkipTo(NextPhaseStart(clock.Now));
            if (kb.f8Key.wasPressedThisFrame)
            {
                speedIndex = (speedIndex + 1) % Speeds.Length;
                clock.speed = Speeds[speedIndex];
            }
        }

        /// The clock hour at which the phase after the current one starts.
        public static float NextPhaseStart(WorldTime t)
        {
            float[] starts =
            {
                t.Sunrise - 1f, t.Sunrise + 1f, WorldTime.MiddayLullStart, WorldTime.MiddayLullEnd,
                t.Sunset - 0.5f, t.Sunset + 0.75f, WorldTime.KharjaEnd
            };
            foreach (float s in starts) if (s > t.Hour + 0.01f) return s + 0.01f;
            return starts[0] + 0.01f;   // tomorrow's dawn
        }

        void OnGUI()
        {
            var clock = WorldClock.Current;
            if (!showOverlay || clock == null) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
            var t = clock.Now;
            string text = $"{t}  {t.Season}  sunrise {Hm(t.Sunrise)} sunset {Hm(t.Sunset)}  ×{clock.speed:0}\n" +
                          "Shift+F6 +1h · Shift+F7 next phase · Shift+F8 speed · Shift+F3 hide";
            GUI.Label(new Rect(28, 130, 900, 44), text, style);
        }

        static string Hm(float h) => $"{(int)h:00}:{(int)((h % 1f) * 60f):00}";
    }
}
