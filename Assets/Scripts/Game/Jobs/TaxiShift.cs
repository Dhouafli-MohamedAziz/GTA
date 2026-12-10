using Tunisia.Core;
using Tunisia.Player;
using Tunisia.Vehicles;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Game.Jobs
{
    /// The taxi-jaune odd job: get in the taxi, press Interact to start the shift, and the
    /// TaxiShiftLogic offers fares around the city (named after the street or nearby place). A
    /// yellow beam marks the waiting passenger, a green one the destination, and the GPS paints
    /// the legal route on the road and the minimap. Pay goes to the wallet; good rides earn
    /// neighbourhood reputation. Until the player first gets in, a beam marks the parked taxi.
    public sealed class TaxiShift : MonoBehaviour
    {
        public const string JobId = "taxi";

        public GTADriveableCar taxi;
        public LaneGraph graph;
        public float pickupMin = 120f, pickupMax = 450f, rideMin = 300f, rideMax = 1100f;
        public int seed = 7;
        [Tooltip("Each game gets its own fares (the seed is only used when this is off, e.g. tests).")]
        public bool randomSeed = true;
        [Tooltip("The very first fare of a new game stays close: pickup and ride distances (m).")]
        public Vector2 firstPickup = new Vector2(60f, 170f), firstRide = new Vector2(250f, 450f);
        [Tooltip("Seconds the shift waits for the player to get back in the taxi.")]
        public float comeBackSeconds = 30f;
        public const string BoardedCounter = "taxi_boarded";

        TaxiShiftLogic logic;
        GameObject pickupBeam, dropoffBeam, passenger;
        Animator passengerAnim;
        static readonly int TalkHash = Animator.StringToHash("Talk");
        float hudTimer, lineTimer, roughCooldown;
        bool moodLineSaid;
        int lastOffPanel = -1;   // 0 hidden, 1 "press E" shown: avoids republishing every frame
        static Material beamYellow, beamGreen;
        GpsRouteLine gps;
        GameObject taxiBeam;
        float awayTimer, endConfirmUntil;
        Coroutine walk;
        ThirdPersonPlayer player;

        public TaxiShiftLogic Logic => logic;

        void Awake()
        {
            logic = new TaxiShiftLogic(MakeFare, randomSeed ? System.Environment.TickCount : seed);
            gps = GetComponent<GpsRouteLine>();
            if (gps == null) gps = gameObject.AddComponent<GpsRouteLine>();
            gps.graph = graph;
            Tunisia.Vehicles.TrafficManager.QuietZones.Clear();
            Gps.Graph = graph;
        }

        void OnEnable() { if (taxi != null) taxi.Bumped += OnBumped; }
        void OnDisable() { if (taxi != null) taxi.Bumped -= OnBumped; }

        void Start() => PublishStats();

        void OnBumped(float impact)
        {
            logic.Bump();
            if (logic.State == TaxiState.Riding && roughCooldown <= 0f) { Say("pax.rough"); roughCooldown = 10f; }
        }

        void Update()
        {
            if (taxi == null) return;
            float dt = Time.deltaTime;
            roughCooldown -= dt;
            bool inTaxi = taxi.isOccupied;
            UpdateTaxiMarker(inTaxi);

            if (logic.State == TaxiState.Off)
            {
                if (inTaxi && GameInput.InteractPressed) { logic.Start(); lastOffPanel = -1; endConfirmUntil = 0f; return; }
                if (lastOffPanel != (inTaxi ? 1 : 0)) { lastOffPanel = inTaxi ? 1 : 0; Hud(inTaxi, inTaxi ? Loc.Get("taxi.hint.start") : null); }
                return;
            }

            // Stepping out keeps the fare a little while (to buy a drink, or after a wrong F).
            if (!inTaxi)
            {
                awayTimer += dt;
                if (awayTimer > comeBackSeconds) { awayTimer = 0f; EndShift("taxi.left"); return; }
                if ((hudTimer -= dt) <= 0f)
                {
                    hudTimer = 0.25f;
                    Hud(true, Loc.Format("taxi.comeback", Mathf.CeilToInt(comeBackSeconds - awayTimer)));
                }
                return;
            }
            awayTimer = 0f;
            if (GameInput.InteractPressed)
            {
                // Ending the shift asks twice, so a stray E does not drop a passenger.
                if (Time.unscaledTime < endConfirmUntil) { EndShift(null); return; }
                endConfirmUntil = Time.unscaledTime + 3f;
                Toast(Loc.Get("taxi.confirmend"));
            }

            var evt = logic.Tick(dt, taxi.transform.position, taxi.GroundSpeed);
            if (evt != TaxiEvent.None) hudTimer = 0f;   // refresh the panel right away
            switch (evt)
            {
                case TaxiEvent.FareOffered: OnFareOffered(); break;
                case TaxiEvent.PickedUp: OnPickedUp(); break;
                case TaxiEvent.Paid: OnPaid(logic.LastFare); break;
                case TaxiEvent.FareLost: ClearMarkers(); Toast(Loc.Get("taxi.lost")); break;
            }

            if (logic.State == TaxiState.Riding && !moodLineSaid && (lineTimer += dt) > 12f)
            {
                moodLineSaid = true;
                var mood = logic.Fare.mood;
                Say(mood == PassengerMood.Hurry ? "pax.hurry" : mood == PassengerMood.Chatty ? "pax.chatty" : mood == PassengerMood.Tourist ? "pax.tourist" : "pax.meter");
            }
            if (passenger != null && passenger.activeSelf)   // the waiting passenger watches for the taxi, gesturing
            {
                Vector3 to = taxi.transform.position - passenger.transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    passenger.transform.rotation = Quaternion.Slerp(passenger.transform.rotation, Quaternion.LookRotation(to), dt * 3f);
                if (passengerAnim != null) passengerAnim.SetBool(TalkHash, to.sqrMagnitude < 40f * 40f);
            }

            if ((hudTimer -= dt) <= 0f) { hudTimer = 0.2f; Hud(true, Loc.Get("taxi.hint.end")); }
        }

        // ------------------------------------------------------------------ fares

        TaxiFare MakeFare(Vector3 car, System.Random rng)
        {
            if (graph == null || graph.lanes.Count == 0) return null;
            GameState.Jobs.TryGetValue(JobId, out var progress);
            bool first = progress.completed == 0 && logic.Rides == 0;
            Vector2 pr = first ? firstPickup : new Vector2(pickupMin, pickupMax);
            Vector2 rr = first ? firstRide : new Vector2(rideMin, rideMax);
            if (!TryPickPoint(car, pr.x, pr.y, rng, out var pickup, out var pickupFwd, out var pickupName, out int pl, out float pa)) return null;
            if (!TryPickPoint(pickup, rr.x, rr.y, rng, out var dropoff, out _, out var dropoffName, out int dl, out float da)) return null;
            double r = rng.NextDouble();
            var mood = r < 0.4 ? PassengerMood.Calm : r < 0.6 ? PassengerMood.Hurry : r < 0.85 ? PassengerMood.Chatty : PassengerMood.Tourist;
            Vector3 right = Vector3.Cross(Vector3.up, pickupFwd).normalized;
            return new TaxiFare
            {
                pickup = pickup, dropoff = dropoff, pickupName = pickupName, dropoffName = dropoffName, mood = mood,
                pickupKerb = pickup + right * 4f,
                pickupLane = pl, pickupAlong = pa, dropoffLane = dl, dropoffAlong = da,
                expectedSeconds = TaxiShiftLogic.ExpectedSeconds(Vector3.Distance(pickup, dropoff), mood),
            };
        }

        bool TryPickPoint(Vector3 from, float min, float max, System.Random rng, out Vector3 point, out Vector3 forward, out string name,
            out int laneIndex, out float along)
        {
            laneIndex = -1; along = 0f;
            for (int i = 0; i < 300; i++)
            {
                int l = rng.Next(graph.lanes.Count);
                var lane = graph.lanes[l];
                if (lane.speed < 8f || lane.length < 20f) continue;   // no service alleys or junction stubs
                along = lane.length * (0.3f + 0.4f * (float)rng.NextDouble());
                point = graph.Sample(l, along, out forward);
                float d = Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(point.x, 0f, point.z));
                if (d < min || d > max) continue;
                name = PlaceName(point, lane.roadName);
                if (string.IsNullOrEmpty(name)) continue;
                laneIndex = l;
                return true;
            }
            point = forward = Vector3.zero; name = null;
            return false;
        }

        static string PlaceName(Vector3 p, string road)
        {
            var db = CityPoiRegistry.Database;
            if (db != null)
            {
                CityPoi best = null; float bestD = 40f * 40f;
                foreach (var poi in db.pois)
                {
                    float dx = poi.position.x - p.x, dz = poi.position.z - p.z, d = dx * dx + dz * dz;
                    if (d < bestD && !string.IsNullOrEmpty(poi.nameFr)) { bestD = d; best = poi; }
                }
                if (best != null) return best.nameFr;
            }
            return road;
        }

        // ------------------------------------------------------------------ events

        void OnFareOffered()
        {
            var f = logic.Fare;
            pickupBeam = Beam(pickupBeam, f.pickup, ref beamYellow, new Color(1f, 0.82f, 0.2f, 0.35f));
            if (passenger == null) { passenger = BuildPassenger(); passengerAnim = passenger.GetComponentInChildren<Animator>(); }
            if (walk != null) { StopCoroutine(walk); walk = null; }
            passenger.transform.position = f.pickupKerb;
            passenger.SetActive(true);
            gps.Show(taxi.transform, f.pickupLane, f.pickupAlong, new Color(1f, 0.82f, 0.2f), f.pickupName);
            Tunisia.Vehicles.TrafficManager.QuietZones.Clear();
            Tunisia.Vehicles.TrafficManager.QuietZones.Add(f.pickup);
            Toast(Loc.Format("taxi.pickup", f.pickupName));
        }

        void OnPickedUp()
        {
            var f = logic.Fare;
            if (pickupBeam) pickupBeam.SetActive(false);
            // The passenger walks to the taxi's door and gets in.
            if (passenger) walk = StartCoroutine(Walk(passenger, DoorSide(), 1.4f, true));
            dropoffBeam = Beam(dropoffBeam, f.dropoff, ref beamGreen, new Color(0.3f, 1f, 0.5f, 0.35f));
            gps.Show(taxi.transform, f.dropoffLane, f.dropoffAlong, new Color(0.35f, 1f, 0.55f), f.dropoffName);
            Tunisia.Vehicles.TrafficManager.QuietZones.Clear();
            Tunisia.Vehicles.TrafficManager.QuietZones.Add(f.dropoff);
            moodLineSaid = false; lineTimer = 0f;
            Say(f.mood == PassengerMood.Tourist ? "pax.tourist" : "pax.hello", f.dropoffName);
        }

        void OnPaid(TaxiFare f)
        {
            ClearMarkers();
            // They get out on the pavement side and walk off.
            if (passenger)
            {
                if (walk != null) StopCoroutine(walk);
                Vector3 door = DoorSide();
                passenger.transform.position = door;
                passenger.SetActive(true);
                walk = StartCoroutine(Walk(passenger, door + taxi.transform.right * 3f + taxi.transform.forward * 6f, 4f, true));
            }
            GameState.Wallet.Earn(f.Total, "taxi");
            if (f.tip > 0) GameState.Reputation++;
            GameState.Jobs.TryGetValue(JobId, out var progress);
            progress.jobId = JobId;
            progress.completed++;
            progress.bestScore = Mathf.Max(progress.bestScore, f.Total);
            GameState.Jobs[JobId] = progress;
            if (progress.completed >= 10) Achievements.Unlock("taxi_10");
            Say(f.tip > 0 ? "pax.thanks" : "pax.late");
            Toast(Loc.Format("taxi.paid", Wallet.Format(f.Total), Wallet.Format(f.tip)));
            PublishStats();
        }

        void EndShift(string reasonKey)
        {
            int rides = logic.Rides, earned = logic.Earned;
            logic.Stop();
            ClearMarkers();
            if (passenger) passenger.SetActive(false);
            Toast((reasonKey != null ? Loc.Get(reasonKey) + "\n" : "") + Loc.Format("taxi.ended", rides, Wallet.Format(earned)));
            lastOffPanel = -1;
        }

        void Hud(bool active, string hint)
        {
            var e = new JobHudChanged { Active = active, Title = Loc.Get("taxi.title"), Hint = hint };
            var f = logic.Fare;
            switch (logic.State)
            {
                case TaxiState.Cruising: e.Objective = Loc.Get("taxi.cruising"); break;
                case TaxiState.ToPickup: e.Objective = Loc.Format("taxi.pickup", f.pickupName) + Distance(f.pickup); break;
                case TaxiState.Riding:
                    e.Objective = Loc.Format("taxi.ride", f.dropoffName) + Distance(f.dropoff);
                    e.Meter = Wallet.Format(Prices.TaxiFare(f.MeterKm)) + "  ·  " + f.MeterKm.ToString("0.0") + " km";
                    break;
            }
            EventBus.Publish(e);
        }

        string Distance(Vector3 target)
        {
            Vector3 d = target - taxi.transform.position; d.y = 0f;
            float m = d.magnitude;
            if (m < TaxiShiftLogic.StopRadius + 3f) return "\n" + Loc.Get("taxi.stop");
            if (gps != null && gps.Active && gps.RemainingMetres > 0f) m = gps.RemainingMetres;   // by road, not as the crow flies
            return "\n» " + (m >= 1000f ? (m / 1000f).ToString("0.0") + " km" : (Mathf.Round(m / 10f) * 10f).ToString("0") + " m");
        }

        void PublishStats()
        {
            GameState.Jobs.TryGetValue(JobId, out var p);
            EventBus.Publish(new JobStatsChanged { JobId = JobId, Completed = p.completed, Earned = logic != null ? logic.Earned : 0 });
        }

        void Say(string key, params object[] args)
        {
            var (spoken, sub) = Loc.Line(key, args);
            EventBus.Publish(new SubtitleShown { Speaker = Loc.Get("pax.name"), Spoken = spoken, Subtitle = sub, Seconds = 4.5f });
        }

        static void Toast(string text) => EventBus.Publish(new ToastShown { Text = text, Seconds = 4f });

        // ------------------------------------------------------------------ markers

        void ClearMarkers()
        {
            if (pickupBeam) pickupBeam.SetActive(false);
            if (dropoffBeam) dropoffBeam.SetActive(false);
            if (passenger && walk == null) passenger.SetActive(false);
            if (gps != null) gps.Hide();
            Tunisia.Vehicles.TrafficManager.QuietZones.Clear();
        }

        /// The pavement-side rear door.
        Vector3 DoorSide() => taxi.transform.position + taxi.transform.right * 1.6f - taxi.transform.forward * 0.4f;

        static readonly int SpeedHash = Animator.StringToHash("Speed");

        System.Collections.IEnumerator Walk(GameObject who, Vector3 to, float seconds, bool hideAtEnd)
        {
            var anim = who.GetComponentInChildren<Animator>();
            if (anim != null) anim.SetBool(TalkHash, false);
            Vector3 from = who.transform.position;
            to.y = from.y;
            Vector3 dir = to - from; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) who.transform.rotation = Quaternion.LookRotation(dir);
            float speed = dir.magnitude / Mathf.Max(0.1f, seconds);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                who.transform.position = Vector3.Lerp(from, to, t / seconds);
                if (anim != null) anim.SetFloat(SpeedHash, speed);
                yield return null;
            }
            if (anim != null) anim.SetFloat(SpeedHash, 0f);
            if (hideAtEnd) who.SetActive(false);
            walk = null;
        }

        /// Until the player has driven it once, a beam and a map marker show where the uncle's taxi waits.
        void UpdateTaxiMarker(bool inTaxi)
        {
            if (inTaxi && GameState.Count(BoardedCounter, 0) == 0) GameState.Count(BoardedCounter, 1);
            bool show = !inTaxi && logic.State == TaxiState.Off && GameState.Count(BoardedCounter, 0) == 0 && !GameFlow.OnTitle;
            Gps.HasMarker = show;
            if (!show) { if (taxiBeam) taxiBeam.SetActive(false); return; }
            Vector3 p = taxi.transform.position;
            Gps.Marker = p;
            taxiBeam = Beam(taxiBeam, p, ref beamYellow, new Color(1f, 0.82f, 0.2f, 0.35f));
            if (player == null) player = FindAnyObjectByType<ThirdPersonPlayer>();
            if (player != null && (player.transform.position - p).sqrMagnitude < 7f * 7f)
                EventBus.Publish(new PromptShown { Text = Loc.Get("taxi.getin") });
        }

        GameObject Beam(GameObject beam, Vector3 at, ref Material mat, Color color)
        {
            if (beam == null)
            {
                beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                beam.name = "TaxiBeam";
                Destroy(beam.GetComponent<Collider>());
                beam.transform.SetParent(transform, false);
                beam.transform.localScale = new Vector3(2.4f, 18f, 2.4f);
                if (mat == null) mat = BeamMaterial(color);
                var r = beam.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            beam.transform.position = new Vector3(at.x, 18f, at.z);
            beam.SetActive(true);
            return beam;
        }

        static Material BeamMaterial(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "TaxiBeam" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);   // additive glow
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetColor("_BaseColor", c);
            return m;
        }

        GameObject BuildPassenger()
        {
            var lib = Tunisia.AI.TownsfolkLibrary.Instance;
            if (lib != null)
            {
                var person = lib.Spawn(transform, transform.position, Quaternion.identity, System.Environment.TickCount);
                person.name = "TaxiPassenger";
                return person;
            }

            var root = new GameObject("TaxiPassenger");
            root.transform.SetParent(transform, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            body.transform.localScale = new Vector3(0.5f, 0.85f, 0.5f);
            body.GetComponent<Renderer>().sharedMaterial = CarBodies.NewMaterial(new Color(0.25f, 0.45f, 0.7f));
            var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);   // raised arm hailing the taxi
            Destroy(arm.GetComponent<Collider>());
            arm.transform.SetParent(root.transform, false);
            arm.transform.localPosition = new Vector3(0.32f, 1.75f, 0f);
            arm.transform.localScale = new Vector3(0.12f, 0.6f, 0.12f);
            arm.GetComponent<Renderer>().sharedMaterial = body.GetComponent<Renderer>().sharedMaterial;
            return root;
        }

        void OnDestroy()
        {
            if (beamYellow) Destroy(beamYellow);
            if (beamGreen) Destroy(beamGreen);
            beamYellow = beamGreen = null;
        }
    }
}
