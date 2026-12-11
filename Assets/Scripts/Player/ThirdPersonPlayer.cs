using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// Simple GTA-style third-person walker with orbit camera and camera collision.
/// Supports both New Input System and Legacy Input Manager.
[RequireComponent(typeof(CharacterController))]
public class ThirdPersonPlayer : MonoBehaviour
{
    public Transform cam;
    public float walkSpeed = 1.6f;
    public float runSpeed = 4.2f;
    public float turboSpeed = 6.5f;
    public float acceleration = 10f;
    public float deceleration = 14f;
    public float turnSmoothTime = 0.1f;
    public float gravity = -25f;
    public float jumpHeight = 1.35f;

    [Header("Camera")]
    public float camDistance = 5f;
    public float camHeight = 2.0f;
    public float mouseSensitivity = 2.5f;

    [Header("State")]
    public bool isInputLocked = false;
    public Component currentVehicle;

    [Header("Character hooks (driven by ProtagonistController)")]
    [Tooltip("Scales movement speed (crouch, interactions).")]
    public float speedMultiplier = 1f;
    [Tooltip("Scales movement speed on top of speedMultiplier (gameplay boosts such as harissa).")]
    public float boostMultiplier = 1f;
    [Tooltip("When > 0 the character is pushed forward at this speed (roll / dodge).")]
    public float forcedForwardSpeed = 0f;
    [Tooltip("Aim mode: the character faces the camera direction and strafes.")]
    public bool faceCameraYaw = false;
    [Tooltip("Over-the-shoulder lateral camera offset.")]
    public float camShoulderOffset = 0f;

    public float Yaw => yaw;
    public float Pitch => pitch;

    CharacterController cc;
    float yaw, pitch = 15f, verticalSpeed, turnVelocity, planarSpeed;
    Vector3 carCamVel;
    Vector3 lastMoveDir = Vector3.forward;
    Vector3 spawnPoint;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        if (!cam)
        {
            var mainCam = Camera.main;
            if (mainCam != null) cam = mainCam.transform;
        }
        yaw = transform.eulerAngles.y;
        Cursor.lockState = CursorLockMode.Locked;

        // Ground snap safety: ensure character spawns cleanly on top of the ground/promenade
        // (The player's own collider is disabled during the probe so it can't land on itself.)
        if (cc != null) cc.enabled = false;
        if (Physics.Raycast(transform.position + Vector3.up * 10f, Vector3.down, out var hit, 50f, ~0, QueryTriggerInteraction.Ignore))
        {
            float halfHeight = cc != null ? (cc.height * 0.5f - cc.center.y) : 0.9f;
            transform.position = hit.point + Vector3.up * (halfHeight + 0.05f);
            verticalSpeed = 0f;
        }
        if (cc != null) cc.enabled = true;
        spawnPoint = transform.position;
    }

    void Update()
    {
        // If map is open or input is locked, freeze character movement and camera look
        if (isInputLocked) return;

        bool toggleVehicle = Tunisia.Player.GameInput.VehiclePressed;

        // 1. Vehicle Driving State
        if (currentVehicle != null)
        {
            if (toggleVehicle)
            {
                ExitCurrentVehicle();
            }
            return;
        }

        // Check for entering vehicle
        if (toggleVehicle)
        {
            TryEnterNearestVehicle();
            if (currentVehicle != null) return;
        }

        // Cursor: Escape frees it, a click captures it again.
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
#endif
        Vector2 look = Tunisia.Player.GameInput.Look;
        Vector2 stick = Tunisia.Player.GameInput.Move;
        float mouseX = look.x, mouseY = look.y;
        float h = stick.x, v = stick.y;
        bool jump = Tunisia.Player.GameInput.JumpPressed;
        bool sprint = Tunisia.Player.GameInput.SprintHeld;
        bool turbo = Tunisia.Player.GameInput.TurboHeld;

        yaw += mouseX * mouseSensitivity;
        pitch = Mathf.Clamp(pitch - mouseY * mouseSensitivity, -10f, 60f);

        Vector3 input = Vector3.ClampMagnitude(new Vector3(h, 0f, v), 1f);   // analogue stick: partial tilt = slower
        float targetSpeed = 0f;

        Vector3 moveDir = transform.forward;
        if (faceCameraYaw)
        {
            // Aiming: body follows the camera, movement strafes relative to it.
            float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, yaw, ref turnVelocity, 0.05f);
            transform.rotation = Quaternion.Euler(0f, angle, 0f);
            if (input.sqrMagnitude > 0.01f)
            {
                moveDir = Quaternion.Euler(0f, yaw, 0f) * input;
                targetSpeed = walkSpeed;
            }
        }
        else if (input.sqrMagnitude > 0.01f)
        {
            float target = Mathf.Atan2(input.x, input.z) * Mathf.Rad2Deg + yaw;
            float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, target, ref turnVelocity, turnSmoothTime);
            transform.rotation = Quaternion.Euler(0f, angle, 0f);
            targetSpeed = (turbo ? turboSpeed : (sprint ? runSpeed : walkSpeed)) * input.magnitude;
        }
        targetSpeed *= speedMultiplier * boostMultiplier;
        if (forcedForwardSpeed > 0f) { targetSpeed = forcedForwardSpeed; moveDir = transform.forward; }

        bool changeSpeed = cc.isGrounded || input.sqrMagnitude > 0.01f;
        if (changeSpeed)
        {
            float rate = targetSpeed > planarSpeed ? acceleration : deceleration;
            planarSpeed = Mathf.MoveTowards(planarSpeed, targetSpeed, rate * Time.deltaTime);
        }

        if (cc.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        if (cc.isGrounded && jump)
        {
            verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
            var protagonist = GetComponent<ProtagonistController>();
            if (protagonist != null && protagonist.enabled) protagonist.NotifyJump();
            else
            {
                var locomotion = GetComponent<HumanoidLocomotion>();
                if (locomotion != null) locomotion.NotifyJump();
            }
        }
        verticalSpeed += gravity * Time.deltaTime;

        if (forcedForwardSpeed > 0f) planarSpeed = forcedForwardSpeed;
        lastMoveDir = Vector3.Lerp(lastMoveDir, moveDir, 1f - Mathf.Exp(-15f * Time.deltaTime));
        Vector3 move = lastMoveDir.normalized * planarSpeed;
        move.y = verticalSpeed;
        cc.Move(move * Time.deltaTime);

        // Void recovery: if the character ever falls below the map, return to the scene spawn point
        if (transform.position.y < -10f)
        {
            cc.enabled = false;
            transform.position = spawnPoint;
            verticalSpeed = 0f;
            cc.enabled = true;
        }
    }

    void LateUpdate()
    {
        if (!cam) return;

        // Vehicle Chase Camera (GTA behind-car perspective)
        if (currentVehicle != null)
        {
            Vector3 carPos = currentVehicle.transform.position;
            Vector3 forward = currentVehicle.transform.forward; forward.y = 0f; forward.Normalize();
            float speed = 0f;
            var speedField = currentVehicle.GetType().GetField("currentSpeed");
            if (speedField != null) speed = Mathf.Abs((float)speedField.GetValue(currentVehicle));
            float distance = Mathf.Lerp(6.2f, 8.2f, Mathf.Clamp01(speed / 22f));
            Vector3 carPivot = carPos + Vector3.up * 1.4f;
            Vector3 wanted = carPivot - forward * distance + Vector3.up * 1.8f;
            Vector3 carDir = wanted - carPivot;
            float len = carDir.magnitude;
            int mask = ~LayerMask.GetMask("Ignore Raycast");
            if (len > 0.01f && Physics.Raycast(carPivot, carDir.normalized, out var carHit, len, mask, QueryTriggerInteraction.Ignore))
            {
                if (carHit.collider != null && carHit.collider.transform != currentVehicle.transform)
                    wanted = carPivot + carDir.normalized * Mathf.Max(2f, carHit.distance - 0.25f);
            }
            cam.position = Vector3.SmoothDamp(cam.position, wanted, ref carCamVel, 0.09f);
            cam.LookAt(carPivot + forward * Mathf.Lerp(1f, 5f, Mathf.Clamp01(speed / 22f)));
            return;
        }

        Vector3 pivot = transform.position + Vector3.up * camHeight
                        + Quaternion.Euler(0f, yaw, 0f) * Vector3.right * camShoulderOffset;
        Vector3 dir = Quaternion.Euler(pitch, yaw, 0f) * Vector3.back;

        float dist = camDistance;
        int layerMask = ~LayerMask.GetMask("Ignore Raycast");
        if (Physics.SphereCast(pivot, 0.2f, dir, out var hit, camDistance, layerMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null && hit.collider.gameObject != gameObject)
            {
                dist = Mathf.Max(0.5f, hit.distance);
            }
        }

        // Under the ficus rows, stay below the leaves rather than inside them (canopies have no
        // colliders). The drop eases in and out so walking under a tree doesn't pop the camera.
        Vector3 camPos = pivot + dir * dist;
        float ceiling = Tunisia.Core.CanopyCeiling.Below(camPos);
        float wantDrop = 0f;
        if (camPos.y > ceiling - 0.4f)
            wantDrop = camPos.y - Mathf.Max(ceiling - 0.4f, transform.position.y + 1.1f);
        canopyDrop = Mathf.SmoothDamp(canopyDrop, wantDrop, ref canopyDropVel, 0.18f);
        camPos.y -= canopyDrop;
        cam.position = camPos;
        cam.LookAt(pivot - Vector3.up * canopyDrop * 0.35f);
    }

    float canopyDrop, canopyDropVel;

    private void TryEnterNearestVehicle()
    {
        var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        Component nearest = null;
        float minDist = 4.2f;

        foreach (var behaviour in behaviours)
        {
            if (behaviour == null || behaviour.GetType().Name != "GTADriveableCar") continue;

            var occupiedField = behaviour.GetType().GetField("isOccupied");
            if (occupiedField != null && (bool)occupiedField.GetValue(behaviour)) continue;

            float d = Vector3.Distance(transform.position, behaviour.transform.position);
            if (d < minDist)
            {
                minDist = d;
                nearest = behaviour;
            }
        }

        if (nearest != null)
        {
            currentVehicle = nearest;
            currentVehicle.SendMessage("EnterVehicle", this, SendMessageOptions.RequireReceiver);
            cc.enabled = false;

            SetOnFootBodyVisible(false);

            transform.SetParent(currentVehicle.transform, false);
            transform.localPosition = new Vector3(-0.4f, 0.4f, 0f);
            transform.localRotation = Quaternion.identity;
        }
    }

    private void ExitCurrentVehicle()
    {
        if (currentVehicle == null) return;

        var car = currentVehicle;
        car.SendMessage("ExitVehicle", this, SendMessageOptions.RequireReceiver);
        currentVehicle = null;
        transform.SetParent(null);

        // Step out through the clearest side and place the player on the actual ground.
        Vector3 exitPos = FindSafeExitPosition(car.transform);
        transform.position = exitPos;
        transform.rotation = car.transform.rotation;

        SetOnFootBodyVisible(true);

        verticalSpeed = 0f;
        planarSpeed = 0f;
        cc.enabled = true;
    }

    Vector3 FindSafeExitPosition(Transform car)
    {
        Vector3[] candidates =
        {
            car.position - car.right * 2.2f,
            car.position + car.right * 2.2f,
            car.position - car.right * 2.2f - car.forward,
            car.position + car.right * 2.2f - car.forward,
        };

        Vector3 fallback = candidates[0];
        foreach (var candidate in candidates)
        {
            Vector3 probe = candidate + Vector3.up * 2f;
            Vector3 ground = candidate;
            if (Physics.Raycast(probe, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
                ground = hit.point + Vector3.up * 0.08f;

            Vector3 check = ground + Vector3.up * 0.9f;
            if (!Physics.CheckCapsule(check + Vector3.down * 0.75f, check + Vector3.up * 0.75f, 0.28f,
                ~LayerMask.GetMask("Ignore Raycast"), QueryTriggerInteraction.Ignore))
                return ground;
        }
        return fallback + Vector3.up * 0.08f;
    }

    void SetOnFootBodyVisible(bool visible)
    {
        var avatar = transform.Find(HumanoidLocomotion.AvatarChildName);
        bool useHumanoid = avatar != null;
        if (avatar != null) avatar.gameObject.SetActive(visible);

        var celebrity = transform.Find("Celebrity_OnsJabeur");
        if (celebrity != null) celebrity.gameObject.SetActive(visible && !useHumanoid);

        var procedural = GetComponent<ProceduralCharacterAnimator>();
        if (procedural != null) procedural.enabled = visible && !useHumanoid;
    }
}
