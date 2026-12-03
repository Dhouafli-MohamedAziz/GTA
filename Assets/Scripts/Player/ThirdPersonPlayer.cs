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
    [Tooltip("Scales movement speed (crouch, aiming, attacks).")]
    public float speedMultiplier = 1f;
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
    }

    void Update()
    {
        // If map is open or input is locked, freeze character movement and camera look
        if (isInputLocked) return;

        bool toggleVehicle = false;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null && kb.fKey.wasPressedThisFrame) toggleVehicle = true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        try { if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return)) toggleVehicle = true; } catch {}
#endif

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

        float mouseX = 0f;
        float mouseY = 0f;
        float h = 0f;
        float v = 0f;
        bool jump = false;
        bool sprint = false;
        bool turbo = false;

#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard != null)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            // Support both QWERTY (WASD) and AZERTY (ZQSD) + Arrow keys
            if (keyboard.wKey.isPressed || keyboard.zKey.isPressed || keyboard.upArrowKey.isPressed) v += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) v -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) h += 1f;
            if (keyboard.aKey.isPressed || keyboard.qKey.isPressed || keyboard.leftArrowKey.isPressed) h -= 1f;
            if (keyboard.spaceKey.wasPressedThisFrame) jump = true;
            if (keyboard.leftShiftKey.isPressed) sprint = true;
            if (keyboard.leftCtrlKey.isPressed || keyboard.eKey.isPressed) turbo = true;
        }
        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame && !isInputLocked) Cursor.lockState = CursorLockMode.Locked;
            Vector2 delta = mouse.delta.ReadValue() * 0.1f;
            mouseX = delta.x;
            mouseY = delta.y;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        try
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;
            if (Input.GetMouseButtonDown(0) && !isInputLocked) Cursor.lockState = CursorLockMode.Locked;

            // Direct key checks for AZERTY (Z, Q) and QWERTY (W, A)
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;

            if (Mathf.Abs(mouseX) < 0.001f) mouseX = Input.GetAxis("Mouse X");
            if (Mathf.Abs(mouseY) < 0.001f) mouseY = Input.GetAxis("Mouse Y");
            if (!jump) jump = Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.Space);
            if (!sprint) sprint = Input.GetKey(KeyCode.LeftShift);
            if (!turbo) turbo = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.E);
        }
        catch { }
#endif

        yaw += mouseX * mouseSensitivity;
        pitch = Mathf.Clamp(pitch - mouseY * mouseSensitivity, -10f, 60f);

        Vector3 input = new Vector3(h, 0f, v).normalized;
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
            targetSpeed = turbo ? turboSpeed : (sprint ? runSpeed : walkSpeed);
        }
        targetSpeed *= speedMultiplier;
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

        // Void recovery: if character ever falls below map, respawn safely on the promenade
        if (transform.position.y < -10f)
        {
            cc.enabled = false;
            transform.position = new Vector3(-45f, 1.25f, 0f);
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
            Vector3 carTargetPos = currentVehicle.transform.position + Vector3.up * 2.2f - currentVehicle.transform.forward * 6.2f;
            cam.position = Vector3.SmoothDamp(cam.position, carTargetPos, ref carCamVel, 0.08f);
            cam.LookAt(currentVehicle.transform.position + Vector3.up * 1.4f);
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

        cam.position = pivot + dir * dist;
        cam.LookAt(pivot);
    }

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
        }
    }

    private void ExitCurrentVehicle()
    {
        if (currentVehicle == null) return;

        var car = currentVehicle;
        car.SendMessage("ExitVehicle", this, SendMessageOptions.RequireReceiver);
        currentVehicle = null;

        transform.SetParent(null);
        // Step out to the left driver door
        transform.position = car.transform.position - car.transform.right * 2.2f + Vector3.up * 0.1f;
        transform.rotation = car.transform.rotation;

        SetOnFootBodyVisible(true);

        cc.enabled = true;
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
