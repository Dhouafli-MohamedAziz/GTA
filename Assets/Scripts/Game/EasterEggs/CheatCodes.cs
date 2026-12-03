using Tunisia.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tunisia.Game.EasterEggs
{
    /// Typed cheat codes. AHLA brings a Peugeot 404 bâchée (pale blue, of course) in front of the
    /// player. Uses typed characters, so it works on AZERTY and QWERTY alike.
    public sealed class CheatCodes : MonoBehaviour
    {
        public const string Ahla = "AHLA";
        string typed = "";
        GameObject bachee;
        Material paint, glass, tyre, white;

        void OnEnable() { if (Keyboard.current != null) Keyboard.current.onTextInput += OnChar; }
        void OnDisable() { if (Keyboard.current != null) Keyboard.current.onTextInput -= OnChar; }

        void OnChar(char c)
        {
            typed = Push(typed, c, Ahla.Length);
            if (typed == Ahla) { typed = ""; SpawnBachee(); }
        }

        /// Keeps the last n typed letters, upper case.
        public static string Push(string buffer, char c, int n)
        {
            if (!char.IsLetter(c)) return "";
            buffer += char.ToUpperInvariant(c);
            return buffer.Length > n ? buffer.Substring(buffer.Length - n) : buffer;
        }

        void SpawnBachee()
        {
            var player = GameObject.FindWithTag("Player");
            if (player == null) return;
            if (bachee != null) Destroy(bachee);

            Vector3 fwd = player.transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 pos = player.transform.position + fwd * 6f;
            if (Physics.Raycast(pos + Vector3.up * 20f, Vector3.down, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;

            bachee = new GameObject("Peugeot404_Bachee");
            bachee.transform.SetPositionAndRotation(pos + Vector3.up * 0.05f, Quaternion.LookRotation(Vector3.Cross(fwd, Vector3.up)));
            var body = new GameObject("Body");
            body.transform.SetParent(bachee.transform, false);
            CarBodies.Build(body.transform, TrafficKind.Pickup, new Color(0.55f, 0.72f, 0.82f), Mat);
            var box = bachee.AddComponent<BoxCollider>();
            box.size = new Vector3(1.8f, 1.5f, CarBodies.LengthOf(TrafficKind.Pickup));
            box.center = new Vector3(0f, 0.75f, 0f);
            var rb = bachee.AddComponent<Rigidbody>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var car = bachee.AddComponent<GTADriveableCar>();
            car.vehicleName = "Peugeot 404 bâchée";
            car.maxSpeed = 16f;   // it is a 404
            car.acceleration = 9f;

            Speech.Toast(Tunisia.Core.Loc.Get("egg.ahla"));
            Achievements.Unlock("ahla_404");
        }

        Material Mat(Color c)
        {
            if (c == CarBodies.Glass) return glass != null ? glass : glass = CarBodies.NewMaterial(c);
            if (c == CarBodies.Tyre) return tyre != null ? tyre : tyre = CarBodies.NewMaterial(c);
            if (c == Color.white) return white != null ? white : white = CarBodies.NewMaterial(c);
            return paint != null ? paint : paint = CarBodies.NewMaterial(c);
        }

        void OnDestroy()
        {
            foreach (var m in new[] { paint, glass, tyre, white }) if (m != null) Destroy(m);
        }
    }
}
