using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.Vehicles
{
    /// <summary>
    /// GTA-style arcade vehicle controller.
    /// Enables realistic acceleration, steering, handbrake drifting, reversing,
    /// rotating wheels, working brake lights, and vehicle entry/exit.
    /// </summary>
    public class GTADriveableCar : MonoBehaviour
    {
        [Header("Vehicle Performance")]
        public string vehicleName = "Yellow Tunis Taxi";
        public float maxSpeed = 38f;        // ~135 km/h top speed
        public float acceleration = 24f;
        public float reverseSpeed = 14f;
        public float steerAngle = 36f;
        public float steerSpeed = 6f;
        public float brakePower = 35f;
        public float driveTorque = 2600f;
        public float brakeTorque = 4200f;
        public float downforce = 5f;
        [Header("Handling")]
        [Range(0.5f, 2f)] public float steeringSpeedScale = 1.1f;
        [Range(0f, 30f)] public float rollingResistance = 3f;
        [Range(0f, 90f)] public float steerAngleAtMaxSpeed = 8f;
        [Range(4f, 16f)] public float maxLateralAcceleration = 9.5f;
        [Header("State")]
        public bool isOccupied = false;
        public float currentSpeed = 0f;

        [Header("Visual Components")]
        public List<Transform> frontWheels = new List<Transform>();
        public List<Transform> rearWheels = new List<Transform>();
        public Transform driverSeat;
        public Renderer taillightRenderer;

        private float steerInput = 0f;
        private float currentSteer = 0f;
        private Rigidbody rb;

        AudioSource engine;
        float hornCooldown;
        float bumpCooldown;
        Vector3 lastSafePosition;
        Quaternion lastSafeRotation;
        float wheelbase = 2.75f;
        readonly List<WheelCollider> wheelColliders = new List<WheelCollider>();
        readonly List<WheelCollider> steeringWheels = new List<WheelCollider>();

        void Awake()
        {
            engine = gameObject.AddComponent<AudioSource>();
            engine.clip = Tunisia.Audio.ProceduralAudio.ToClip("Engine", Tunisia.Audio.ProceduralAudio.Engine());
            engine.loop = true; engine.spatialBlend = 1f; engine.minDistance = 3f; engine.maxDistance = 60f;
            engine.volume = 0f; engine.playOnAwake = false;
            rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 1350f;
            rb.linearDamping = rollingResistance * 0.025f;
            rb.angularDamping = 1.5f;
            rb.centerOfMass = new Vector3(0f, 0.45f, 0f);
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            ConfigureWheels();
            lastSafePosition = rb.position;
            lastSafeRotation = rb.rotation;
        }

        void ConfigureWheels()
        {
            if (frontWheels.Count + rearWheels.Count == 0)
            {
                foreach (Transform child in GetComponentsInChildren<Transform>(true))
                {
                    if (child == transform || !child.name.StartsWith("Wheel")) continue;
                    if (child.localPosition.z > 0f) frontWheels.Add(child);
                    else rearWheels.Add(child);
                }
            }

            float frontAxle = AverageWheelZ(frontWheels);
            float rearAxle = AverageWheelZ(rearWheels);
            if (frontWheels.Count > 0 && rearWheels.Count > 0)
                wheelbase = Mathf.Max(1f, Mathf.Abs(frontAxle - rearAxle));

            AddWheelColliders(frontWheels, true);
            AddWheelColliders(rearWheels, false);
        }

        static float AverageWheelZ(List<Transform> wheels)
        {
            float total = 0f;
            int count = 0;
            foreach (Transform wheel in wheels)
            {
                if (wheel == null) continue;
                total += wheel.localPosition.z;
                count++;
            }
            return count > 0 ? total / count : 0f;
        }

        void AddWheelColliders(List<Transform> visuals, bool steering)
        {
            foreach (Transform visual in visuals)
            {
                if (visual == null) continue;
                var wheelObject = new GameObject("WheelCollider_" + visual.name);
                wheelObject.transform.SetParent(transform, false);
                wheelObject.transform.localPosition = visual.localPosition;
                wheelObject.layer = gameObject.layer;
                var wheel = wheelObject.AddComponent<WheelCollider>();
                wheel.ConfigureVehicleSubsteps(10f, 10, 15);
                wheel.radius = CarBodies.WheelRadius;
                wheel.suspensionDistance = 0.2f;
                wheel.mass = 22f;
                wheel.forceAppPointDistance = 0.1f;
                JointSpring spring = wheel.suspensionSpring;
                spring.spring = 35000f;
                spring.damper = 4500f;
                spring.targetPosition = 0.5f;
                wheel.suspensionSpring = spring;
                wheel.forwardFriction = TireFriction(0.4f, 0.8f, 1.15f);
                wheel.sidewaysFriction = TireFriction(0.22f, 0.5f, 1.35f);
                wheelColliders.Add(wheel);
                if (steering) steeringWheels.Add(wheel);
            }
        }

        static WheelFrictionCurve TireFriction(float peakSlip, float slideSlip, float stiffness)
        {
            var curve = new WheelFrictionCurve
            {
                extremumSlip = peakSlip,
                extremumValue = 1f,
                asymptoteSlip = slideSlip,
                asymptoteValue = 0.75f,
                stiffness = stiffness
            };
            return curve;
        }

        /// Raised when the occupied car hits something hard (impact speed in m/s). Jobs use it for tips.
        public event System.Action<float> Bumped;

        void OnEnable() { if (!TrafficManager.Obstacles.Contains(transform)) TrafficManager.Obstacles.Add(transform); }
        void OnDisable() => TrafficManager.Obstacles.Remove(transform);

        void OnDestroy() { if (engine != null && engine.clip != null) Destroy(engine.clip); }

        void OnCollisionEnter(Collision c)
        {
            float impact = c.relativeVelocity.magnitude;
            if (isOccupied && bumpCooldown <= 0f && impact > 3f &&
                c.contactCount > 0 && Vector3.Dot(c.GetContact(0).normal, Vector3.up) < 0.6f)
            {
                bumpCooldown = 0.35f;
                Bumped?.Invoke(impact);
            }
        }

        /// Speed along the ground in m/s, whatever the direction.
        public float GroundSpeed => rb != null ? new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude : Mathf.Abs(currentSpeed);

        public float CalculateSteering(float steerInput, float forwardSpeed)
        {
            float speed = Mathf.Abs(forwardSpeed);
            float speedFactor = Mathf.Clamp01(speed / Mathf.Max(1f, maxSpeed));
            float angle = Mathf.Lerp(steerAngle, Mathf.Min(steerAngle, steerAngleAtMaxSpeed), speedFactor);
            if (speed > 0.1f)
            {
                float gripLimitedAngle = Mathf.Atan(maxLateralAcceleration * wheelbase / (speed * speed)) * Mathf.Rad2Deg;
                angle = Mathf.Min(angle, gripLimitedAngle);
            }
            return steerInput * angle;
        }

        void Update()
        {
            bumpCooldown = Mathf.Max(0f, bumpCooldown - Time.deltaTime);
            // Engine note follows speed; idles quietly when someone is inside.
            if (engine != null)
            {
                float target = isOccupied ? 0.35f + 0.35f * Mathf.Clamp01(Mathf.Abs(currentSpeed) / maxSpeed) : 0f;
                engine.volume = Mathf.MoveTowards(engine.volume, target, Time.deltaTime);
                engine.pitch = 0.8f + 1.6f * Mathf.Clamp01(Mathf.Abs(currentSpeed) / maxSpeed);
                if (engine.volume > 0f && !engine.isPlaying) engine.Play();
                else if (engine.volume <= 0f && engine.isPlaying) engine.Stop();
            }
            hornCooldown -= Time.deltaTime;
            if (isOccupied && hornCooldown <= 0f && Tunisia.Player.GameInput.HornPressed)
            {
                hornCooldown = 0.3f;
                Tunisia.Core.SoundCue.At("horn", transform.position + transform.forward * 2f);
            }
            if (!isOccupied) return;

            for (int i = 0; i < wheelColliders.Count; i++)
            {
                WheelCollider wheel = wheelColliders[i];
                Transform visual = i < frontWheels.Count ? frontWheels[i] : rearWheels[i - frontWheels.Count];
                if (wheel != null && visual != null)
                {
                    wheel.GetWorldPose(out Vector3 position, out Quaternion rotation);
                    visual.SetPositionAndRotation(position, rotation);
                }
            }
        }

        void FixedUpdate()
        {
            if (!isOccupied) return;

            if (transform.position.y < -5f)
            {
                rb.position = lastSafePosition + Vector3.up * 0.15f;
                rb.rotation = lastSafeRotation;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                return;
            }

            Vector2 drive = Tunisia.Player.GameInput.Move;
            steerInput = drive.x;
            float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
            bool braking = Tunisia.Player.GameInput.BrakeHeld;
            bool changingDirection = drive.y * forwardSpeed < -0.5f;
            float targetSteer = CalculateSteering(steerInput, forwardSpeed);
            currentSteer = Mathf.Lerp(currentSteer, targetSteer, Time.fixedDeltaTime * steerSpeed * steeringSpeedScale);
            float torquePerWheel = driveTorque * Mathf.Clamp(acceleration / 24f, 0.2f, 2f) / Mathf.Max(1, wheelColliders.Count);
            bool atLimit = drive.y > 0f ? forwardSpeed >= maxSpeed : forwardSpeed <= -reverseSpeed;
            bool grounded = false;

            foreach (WheelCollider wheel in wheelColliders)
            {
                if (wheel == null) continue;
                wheel.steerAngle = steeringWheels.Contains(wheel) ? currentSteer : 0f;
                wheel.motorTorque = braking || changingDirection || atLimit ? 0f : drive.y * torquePerWheel;
                wheel.brakeTorque = braking || changingDirection
                    ? brakeTorque * Mathf.Max(0.1f, brakePower / 35f)
                    : drive.y == 0f ? rollingResistance * 25f : 0f;
                grounded |= wheel.isGrounded;
            }

            rb.AddForce(-transform.up * downforce * rb.linearVelocity.sqrMagnitude, ForceMode.Force);
            currentSpeed = forwardSpeed;
            if (grounded && rb.linearVelocity.sqrMagnitude < 400f)
            {
                lastSafePosition = rb.position;
                lastSafeRotation = Quaternion.Euler(0f, rb.rotation.eulerAngles.y, 0f);
            }
        }

        public void EnterVehicle(ThirdPersonPlayer player)
        {
            if (isOccupied) return;
            isOccupied = true;
            currentSpeed = 0f;
            currentSteer = 0f;
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.WakeUp();
                rb.angularVelocity = Vector3.zero;
            }
        }

        public void ExitVehicle(ThirdPersonPlayer player)
        {
            isOccupied = false;
            currentSpeed = 0f;
            currentSteer = 0f;
            if (rb != null)
            {
                rb.linearVelocity = Vector3.Project(rb.linearVelocity, transform.forward);
                rb.angularVelocity *= 0.15f;
                rb.WakeUp();
            }
        }
    }
}
