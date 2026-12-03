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

        void Awake()
        {
            engine = gameObject.AddComponent<AudioSource>();
            engine.clip = Tunisia.Audio.ProceduralAudio.ToClip("Engine", Tunisia.Audio.ProceduralAudio.Engine());
            engine.loop = true; engine.spatialBlend = 1f; engine.minDistance = 3f; engine.maxDistance = 60f;
            engine.volume = 0f; engine.playOnAwake = false;
            rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 1350f;
            rb.linearDamping = 0.5f;
            rb.angularDamping = 2.5f;
            rb.centerOfMass = new Vector3(0f, -0.25f, 0f); // Low center of mass prevents flipping
        }

        /// Raised when the occupied car hits something hard (impact speed in m/s). Jobs use it for tips.
        public event System.Action<float> Bumped;

        void OnEnable() { if (!TrafficManager.Obstacles.Contains(transform)) TrafficManager.Obstacles.Add(transform); }
        void OnDisable() => TrafficManager.Obstacles.Remove(transform);

        void OnDestroy() { if (engine != null && engine.clip != null) Destroy(engine.clip); }

        void OnCollisionEnter(Collision c)
        {
            float impact = c.relativeVelocity.magnitude;
            if (isOccupied && impact > 3f && Vector3.Dot(c.GetContact(0).normal, Vector3.up) < 0.6f) Bumped?.Invoke(impact);
        }

        /// Speed along the ground in m/s, whatever the direction.
        public float GroundSpeed => rb != null ? new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude : Mathf.Abs(currentSpeed);

        void Update()
        {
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

            // Visual wheel rotation
            float wheelSpin = (currentSpeed / 0.35f) * Time.deltaTime * Mathf.Rad2Deg;
            foreach (var w in frontWheels)
            {
                if (w != null)
                {
                    w.localRotation = Quaternion.Euler(currentSteer, 0f, 0f);
                }
            }
            foreach (var w in rearWheels)
            {
                if (w != null)
                {
                    w.Rotate(Vector3.right, wheelSpin, Space.Self);
                }
            }
        }

        void FixedUpdate()
        {
            if (!isOccupied) return;

            float accelInput = 0f;
            steerInput = 0f;
            bool isBraking = false;

            // Keyboard (WASD/ZQSD/arrows, Space brake) or gamepad (left stick, A brake), via GameInput.
            Vector2 drive = Tunisia.Player.GameInput.Move;
            accelInput = drive.y;
            steerInput = drive.x;
            isBraking = Tunisia.Player.GameInput.BrakeHeld;

            // Smooth steering
            float targetSteer = steerInput * steerAngle;
            currentSteer = Mathf.Lerp(currentSteer, targetSteer, Time.fixedDeltaTime * steerSpeed);

            // Acceleration and braking
            if (isBraking)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, brakePower * Time.fixedDeltaTime);
            }
            else if (accelInput > 0.01f)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, maxSpeed, acceleration * Time.fixedDeltaTime);
            }
            else if (accelInput < -0.01f)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, -reverseSpeed, acceleration * 0.8f * Time.fixedDeltaTime);
            }
            else
            {
                // Engine drag / coasting
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, 6.0f * Time.fixedDeltaTime);
            }

            // Apply movement velocity
            Vector3 forwardMove = transform.forward * currentSpeed;
            forwardMove.y = rb.linearVelocity.y; // preserve gravity
            rb.linearVelocity = forwardMove;

            // Steering rotation (car turns proportionally to forward speed)
            if (Mathf.Abs(currentSpeed) > 0.1f)
            {
                float turnAmount = (currentSteer / steerAngle) * 75f * Time.fixedDeltaTime * Mathf.Sign(currentSpeed);
                rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, turnAmount, 0f));
            }
        }

        public void EnterVehicle(ThirdPersonPlayer player)
        {
            isOccupied = true;
            if (rb != null) rb.isKinematic = false;
        }

        public void ExitVehicle(ThirdPersonPlayer player)
        {
            isOccupied = false;
            currentSpeed = 0f;
            if (rb != null) rb.linearVelocity = Vector3.zero;
        }
    }
}
