using UnityEngine;
using UnityEngine.InputSystem;

namespace Tunisia.Player
{
    /// Single entry point for gameplay input. It reads the project-wide actions asset
    /// (Assets/InputSystem_Actions.inputactions, "Player" map), so keyboard/mouse and gamepad work
    /// everywhere without each script polling devices. Keyboard bindings are physical key
    /// positions: WASD also covers ZQSD on AZERTY keyboards.
    public static class GameInput
    {
        /// Gamepad right-stick look speed, in the same units as mouse look (degrees per second before
        /// the player's mouseSensitivity multiplier).
        public static float StickLookSpeed = 72f;

        /// While a menu is open, gameplay sees no input at all (the menu reads its own keys).
        public static bool Blocked;

        static InputActionMap map;
        static InputAction move, look, jump, sprint, turbo, crouch, roll, interact, pickUp, dance, vehicle, mapToggle, previous, next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { map = null; Blocked = false; }   // also correct with domain reload disabled

        static bool Ready()
        {
            if (map != null) return true;
            var asset = InputSystem.actions;
            if (asset == null) return false;
            map = asset.FindActionMap("Player", false);
            if (map == null) return false;
            move = map.FindAction("Move"); look = map.FindAction("Look"); jump = map.FindAction("Jump");
            sprint = map.FindAction("Sprint"); turbo = map.FindAction("Turbo"); crouch = map.FindAction("Crouch");
            roll = map.FindAction("Roll"); interact = map.FindAction("Interact"); pickUp = map.FindAction("PickUp");
            dance = map.FindAction("Dance"); vehicle = map.FindAction("Vehicle"); mapToggle = map.FindAction("Map");
            previous = map.FindAction("Previous"); next = map.FindAction("Next");
            map.Enable();
            return true;
        }

        static bool Pressed(InputAction a) => !Blocked && Ready() && a != null && a.WasPressedThisFrame();
        static bool Held(InputAction a) => !Blocked && Ready() && a != null && a.IsPressed();

        /// Movement / steering, x = right, y = forward, magnitude ≤ 1.
        public static Vector2 Move => !Blocked && Ready() && move != null ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;

        /// Camera look for this frame. The mouse delta is scaled like the old controller (×0.1).
        /// The stick is turned into a per-frame delta.
        public static Vector2 Look
        {
            get
            {
                if (Blocked || !Ready() || look == null) return Vector2.zero;
                Vector2 v = look.ReadValue<Vector2>();
                var device = look.activeControl?.device;
                if (device is Pointer) return v * 0.1f;
                return v * (StickLookSpeed * Time.deltaTime);
            }
        }

        public static bool JumpPressed => Pressed(jump);
        public static bool SprintHeld => Held(sprint);
        public static bool TurboHeld => Held(turbo);
        public static bool CrouchPressed => Pressed(crouch);
        public static bool RollPressed => Pressed(roll);
        public static bool InteractPressed => Pressed(interact);
        public static bool PickUpPressed => Pressed(pickUp);
        public static bool DancePressed => Pressed(dance);
        public static bool VehiclePressed => Pressed(vehicle);
        public static bool MapPressed => Pressed(mapToggle);
        public static bool PreviousPressed => Pressed(previous);
        public static bool NextPressed => Pressed(next);
        /// Opens or closes the phone: P, or the gamepad's Menu/Start button (Tab and Select open the map).
        public static bool PhonePressed => !Blocked && (
            (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame));

        /// Pause menu: Escape. (On a gamepad the phone's Menu app opens it.)
        public static bool PausePressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        /// Horn while driving: H, or the gamepad's left shoulder.
        public static bool HornPressed => !Blocked && (
            (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.leftShoulder.wasPressedThisFrame));

        /// Handbrake / brake while driving (the Jump binding: Space, gamepad A).
        public static bool BrakeHeld => Held(jump);
    }
}
