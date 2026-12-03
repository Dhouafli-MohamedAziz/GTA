using Tunisia.Core;
using Tunisia.Player;
using Tunisia.Vehicles;
using UnityEngine;

namespace Tunisia.Game.EasterEggs
{
    /// Hailing a passing taxi jaune on foot: it pulls up, and the driver almost always refuses your
    /// destination. A yes on the very first try is the rarest achievement in the game.
    public sealed class TaxiLottery : MonoBehaviour
    {
        public const float AcceptChance = 0.12f, HailRange = 9f;
        static readonly string[] Refusals = { "egg.hail.no1", "egg.hail.no2", "egg.hail.no3", "egg.hail.no4" };

        public TrafficManager traffic;
        public int seed = 1234;
        System.Random rng;
        ThirdPersonPlayer player;
        float cooldown;

        void Start()
        {
            rng = new System.Random(seed ^ System.Environment.TickCount);
            if (traffic == null) traffic = FindAnyObjectByType<TrafficManager>();
            player = FindAnyObjectByType<ThirdPersonPlayer>();
        }

        void Update()
        {
            cooldown -= Time.deltaTime;
            if (traffic == null || player == null || player.currentVehicle != null || player.isInputLocked) return;
            var taxi = traffic.Nearest(player.transform.position, HailRange, TrafficKind.TaxiJaune);
            if (taxi == null || cooldown > 0f) return;
            Speech.Prompt("egg.hail.hint");
            if (!GameInput.InteractPressed) return;
            cooldown = 3f;
            taxi.Hold(3f);
            SoundCue.At("horn_short", taxi.transform.position + Vector3.up);
            var outcome = Hail(rng, GameState.Count("taxi_hails"));
            if (outcome.accepted)
            {
                Speech.Say("egg.driver", "egg.hail.yes");
                if (outcome.firstTry) Achievements.Unlock("first_try_taxi");
            }
            else
            {
                Speech.Say("egg.driver", Refusals[rng.Next(Refusals.Length)]);
                if (GameState.Count("taxi_refusals") >= 10) Achievements.Unlock("taxi_lottery");
            }
        }

        /// One hail: does the driver accept, and was it the player's first ever hail?
        public static (bool accepted, bool firstTry) Hail(System.Random rng, int hailNumber)
        {
            bool yes = rng.NextDouble() < AcceptChance;
            return (yes, yes && hailNumber == 1);
        }
    }
}
