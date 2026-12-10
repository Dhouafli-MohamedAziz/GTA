using System;
using Tunisia.Core;
using UnityEngine;

namespace Tunisia.Game.Jobs
{
    public enum TaxiState { Off, Cruising, ToPickup, Riding }

    public enum PassengerMood { Calm, Hurry, Chatty, Tourist }

    public enum TaxiEvent { None, FareOffered, PickedUp, Paid, FareLost }

    /// One ride: where the fare waits, where they go, and how the ride went.
    public sealed class TaxiFare
    {
        public Vector3 pickup, dropoff;
        /// Where the passenger stands on the pavement next to the pickup.
        public Vector3 pickupKerb;
        /// The pickup and drop-off on the lane graph (index, metres along), for the GPS route.
        public int pickupLane = -1, dropoffLane = -1;
        public float pickupAlong, dropoffAlong;
        public string pickupName, dropoffName;
        public PassengerMood mood;
        /// Seconds of driving the passenger thinks is fair (beyond that, no tip).
        public float expectedSeconds;
        public float waitedSeconds, rideSeconds, meterMetres;
        public int bumps;
        public int fare, tip;

        public float MeterKm => meterMetres / 1000f;
        public int Total => fare + tip;
    }

    /// The taxi-shift rules, free of Unity objects so they can be tested: cruise until a fare is
    /// offered, drive to them and stop, drive them to their destination and stop, get paid by the
    /// meter, plus a tip for a quick and smooth ride.
    public sealed class TaxiShiftLogic
    {
        public const float StopRadius = 9f, StopSpeed = 1.5f;
        public const float MaxPickupWait = 240f;      // seconds before a waiting fare gives up

        public TaxiState State { get; private set; } = TaxiState.Off;
        public TaxiFare Fare { get; private set; }
        public TaxiFare LastFare { get; private set; }
        public int Rides { get; private set; }
        public int Earned { get; private set; }

        readonly Func<Vector3, System.Random, TaxiFare> makeFare;
        readonly System.Random rng;
        float cruiseTimer;
        Vector3 lastPos;
        bool hasLastPos;

        public TaxiShiftLogic(Func<Vector3, System.Random, TaxiFare> makeFare, int seed = 0)
        {
            this.makeFare = makeFare;
            rng = new System.Random(seed);
        }

        public void Start()
        {
            State = TaxiState.Cruising;
            Fare = null; Rides = 0; Earned = 0;
            cruiseTimer = NextCruise();
            hasLastPos = false;
        }

        public void Stop() { State = TaxiState.Off; Fare = null; }

        float NextCruise() => 3f + (float)rng.NextDouble() * 6f;

        public void Bump() { if (State == TaxiState.Riding && Fare != null) Fare.bumps++; }

        /// Advances the shift. carSpeed is the ground speed in m/s.
        public TaxiEvent Tick(float dt, Vector3 carPos, float carSpeed)
        {
            float moved = hasLastPos ? Vector2.Distance(new Vector2(carPos.x, carPos.z), new Vector2(lastPos.x, lastPos.z)) : 0f;
            lastPos = carPos; hasLastPos = true;

            switch (State)
            {
                case TaxiState.Cruising:
                    cruiseTimer -= dt;
                    if (cruiseTimer > 0f) return TaxiEvent.None;
                    Fare = makeFare(carPos, rng);
                    if (Fare == null) { cruiseTimer = NextCruise(); return TaxiEvent.None; }
                    State = TaxiState.ToPickup;
                    return TaxiEvent.FareOffered;

                case TaxiState.ToPickup:
                    Fare.waitedSeconds += dt;
                    if (Fare.waitedSeconds > MaxPickupWait) { LastFare = Fare; Fare = null; State = TaxiState.Cruising; cruiseTimer = NextCruise(); return TaxiEvent.FareLost; }
                    // Pulling up at the kerb where they stand counts as much as the lane point.
                    if (Stopped(carPos, Fare.pickup, carSpeed) || (Fare.pickupKerb != Vector3.zero && Stopped(carPos, Fare.pickupKerb, carSpeed))) { State = TaxiState.Riding; return TaxiEvent.PickedUp; }
                    return TaxiEvent.None;

                case TaxiState.Riding:
                    Fare.rideSeconds += dt;
                    if (moved < 50f) Fare.meterMetres += moved;   // ignore teleports
                    if (!Stopped(carPos, Fare.dropoff, carSpeed)) return TaxiEvent.None;
                    Settle(Fare);
                    Rides++; Earned += Fare.Total;
                    LastFare = Fare; Fare = null;
                    State = TaxiState.Cruising; cruiseTimer = NextCruise();
                    return TaxiEvent.Paid;
            }
            return TaxiEvent.None;
        }

        static bool Stopped(Vector3 car, Vector3 target, float speed)
        {
            float dx = car.x - target.x, dz = car.z - target.z;
            return dx * dx + dz * dz < StopRadius * StopRadius && speed < StopSpeed;
        }

        /// Meter fare plus tip: 15 % (20 % for someone in a hurry) when on time, none when late or
        /// after more than two bumps; tourists round up to the next dinar.
        public static void Settle(TaxiFare f)
        {
            f.fare = Prices.TaxiFare(f.MeterKm);
            bool onTime = f.rideSeconds <= f.expectedSeconds;
            bool smooth = f.bumps <= 2;
            int tip = 0;
            if (onTime && smooth) tip = (int)(f.fare * (f.mood == PassengerMood.Hurry ? 0.2f : 0.15f));
            if (f.mood == PassengerMood.Tourist && smooth) tip += (1000 - (f.fare + tip) % 1000) % 1000;
            f.tip = tip / 100 * 100;
        }

        /// Seconds a passenger expects for a trip of this straight-line length (streets wind: ×1.5 at ~7 m/s, plus 20 s).
        public static float ExpectedSeconds(float straightMetres, PassengerMood mood)
            => (straightMetres * 1.5f / 7f + 20f) * (mood == PassengerMood.Hurry ? 0.8f : 1.2f);
    }
}
