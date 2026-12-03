using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// Drives the protagonist's Animator from real CharacterController motion and player input.
///
/// Controls (QWERTY / AZERTY):
///   Move WASD/ZQSD · Shift jog · Ctrl/E sprint · Space jump · C crouch · V roll
///   LMB punch (unarmed) / shoot (aiming) · RMB aim · 2 equip pistol · 1 holster · R reload
///   G interact · T pick up · B dance (toggle)
///
/// Gameplay code can call TakeHit, Die, Revive, SetSwimming, SetSitting, SetTalking, SetPushing.
[DefaultExecutionOrder(100)]
public class ProtagonistController : MonoBehaviour
{
    public const string AvatarChildName = "HumanoidAvatar";

    public Animator animator;
    [Header("Aim camera")]
    public float aimCamDistance = 2.4f;
    public float aimCamHeight = 1.65f;
    public float aimShoulder = 0.55f;
    [Header("Movement feel")]
    public float rollSpeed = 5.5f;
    public float rollDuration = 0.75f;
    public float crouchSpeedMultiplier = 0.45f;
    public float aimSpeedMultiplier = 0.6f;
    [Tooltip("Pistol shown in the right hand while armed.")]
    public GameObject pistol;

    ThirdPersonPlayer player;
    CharacterController cc;
    float defaultCamDistance, defaultCamHeight;
    bool crouch, armed, aiming, dead, dancing;
    float actionTimer, rollTimer, shootCooldown;
    int punchIndex;
    int armsLayer = -1;

    static readonly int Speed = Animator.StringToHash("Speed");
    static readonly int Grounded = Animator.StringToHash("Grounded");
    static readonly int VerticalSpeed = Animator.StringToHash("VerticalSpeed");
    static readonly int Jump = Animator.StringToHash("Jump");
    static readonly int Crouch = Animator.StringToHash("Crouch");
    static readonly int Roll = Animator.StringToHash("Roll");
    static readonly int Punch = Animator.StringToHash("Punch");
    static readonly int PunchIndex = Animator.StringToHash("PunchIndex");
    static readonly int Armed = Animator.StringToHash("Armed");
    static readonly int Aiming = Animator.StringToHash("Aiming");
    static readonly int AimPitch = Animator.StringToHash("AimPitch");
    static readonly int Shoot = Animator.StringToHash("Shoot");
    static readonly int Reload = Animator.StringToHash("Reload");
    static readonly int Hit = Animator.StringToHash("Hit");
    static readonly int HitIndex = Animator.StringToHash("HitIndex");
    static readonly int Dead = Animator.StringToHash("Dead");
    static readonly int Driving = Animator.StringToHash("Driving");
    static readonly int Swimming = Animator.StringToHash("Swimming");
    static readonly int Interact = Animator.StringToHash("Interact");
    static readonly int PickUp = Animator.StringToHash("PickUp");
    static readonly int Sit = Animator.StringToHash("Sit");
    static readonly int Dance = Animator.StringToHash("Dance");
    static readonly int Talk = Animator.StringToHash("Talk");
    static readonly int Push = Animator.StringToHash("Push");

    void Awake()
    {
        player = GetComponent<ThirdPersonPlayer>();
        cc = GetComponent<CharacterController>();
        if (animator == null)
        {
            var avatar = transform.Find(AvatarChildName);
            if (avatar != null) animator = avatar.GetComponent<Animator>();
        }
        // The older driver would fight over the same Animator parameters.
        var legacy = GetComponent<HumanoidLocomotion>();
        if (legacy != null) legacy.enabled = false;
        if (player != null)
        {
            defaultCamDistance = player.camDistance;
            defaultCamHeight = player.camHeight;
        }
        if (animator != null) armsLayer = animator.GetLayerIndex("Arms");
        if (pistol != null) pistol.SetActive(false);
    }

    /// Called by ThirdPersonPlayer when the jump impulse is applied.
    public void NotifyJump()
    {
        if (animator != null && !dead) animator.SetTrigger(Jump);
        dancing = false;
    }

    void Update()
    {
        if (animator == null || cc == null) return;

        bool inVehicle = player != null && player.currentVehicle != null;
        animator.SetBool(Driving, inVehicle);
        if (inVehicle) { SetArmsWeight(0f); return; }

        float dt = Time.deltaTime;
        actionTimer -= dt; shootCooldown -= dt;

        Vector3 v = cc.velocity;
        float planar = new Vector3(v.x, 0f, v.z).magnitude;
        animator.SetFloat(Speed, planar, 0.08f, dt);
        animator.SetBool(Grounded, cc.isGrounded);
        animator.SetFloat(VerticalSpeed, v.y);

        if (dead) { ResetHooks(); SetArmsWeight(0f); return; }

        ReadInput(out bool crouchDown, out bool rollDown, out bool lmbDown, out bool rmbHeld,
                  out bool equip, out bool holster, out bool reloadDown, out bool interactDown,
                  out bool pickDown, out bool danceDown);

        // ---------------- stances
        if (crouchDown) crouch = !crouch;
        if (!cc.isGrounded) crouch = false;
        if (equip) armed = true;
        if (holster) armed = false;
        aiming = armed && rmbHeld && cc.isGrounded;
        if (danceDown && planar < 0.3f) dancing = !dancing;
        if (planar > 0.6f || aiming || crouch) dancing = false;

        // ---------------- actions
        if (rollDown && cc.isGrounded && actionTimer <= 0f)
        {
            animator.SetTrigger(Roll);
            rollTimer = rollDuration;
            actionTimer = rollDuration;
            crouch = false;
        }
        else if (lmbDown && actionTimer <= 0f)
        {
            if (aiming && shootCooldown <= 0f)
            {
                animator.SetTrigger(Shoot);
                shootCooldown = 0.28f;
            }
            else if (!armed && cc.isGrounded)
            {
                animator.SetInteger(PunchIndex, punchIndex);
                animator.SetTrigger(Punch);
                punchIndex = 1 - punchIndex;          // jab → cross combo
                actionTimer = 0.45f;
            }
        }
        if (reloadDown && armed) animator.SetTrigger(Reload);
        if (interactDown && cc.isGrounded && actionTimer <= 0f) { animator.SetTrigger(Interact); actionTimer = 1.2f; }
        if (pickDown && cc.isGrounded && actionTimer <= 0f) { animator.SetTrigger(PickUp); actionTimer = 0.8f; }

        // ---------------- animator state
        animator.SetBool(Crouch, crouch);
        animator.SetBool(Armed, armed);
        animator.SetBool(Aiming, aiming);
        animator.SetBool(Dance, dancing);
        if (player != null) animator.SetFloat(AimPitch, Mathf.Clamp(-player.Pitch / 45f + 0.33f, -1f, 1f), 0.05f, dt);
        SetArmsWeight(armed ? 1f : 0f);
        if (pistol != null && pistol.activeSelf != armed) pistol.SetActive(armed);

        // ---------------- movement hooks
        if (player != null)
        {
            rollTimer -= dt;
            player.forcedForwardSpeed = rollTimer > 0f ? rollSpeed * Mathf.Clamp01(rollTimer / rollDuration + 0.35f) : 0f;
            float mult = 1f;
            if (crouch) mult = crouchSpeedMultiplier;
            if (aiming) mult = Mathf.Min(mult, aimSpeedMultiplier);
            if (actionTimer > 0f && rollTimer <= 0f) mult = 0.15f;   // planted during punches / interactions
            if (dancing) mult = 1f;
            player.speedMultiplier = mult;
            player.faceCameraYaw = aiming;
            float k = 1f - Mathf.Exp(-10f * dt);
            player.camDistance = Mathf.Lerp(player.camDistance, aiming ? aimCamDistance : defaultCamDistance, k);
            player.camHeight = Mathf.Lerp(player.camHeight, aiming ? aimCamHeight : defaultCamHeight, k);
            player.camShoulderOffset = Mathf.Lerp(player.camShoulderOffset, aiming ? aimShoulder : 0f, k);
        }
    }

    /// Seats the pistol in the right palm every frame from the animated hand bones:
    /// barrel along the knuckles, top of the slide toward the index finger, and pulled
    /// toward the camera's aim direction while aiming.
    void LateUpdate() => SolveWeaponPose(aiming);

    public void SolveWeaponPose(bool aimBlend)
    {
        if (pistol == null || !pistol.activeSelf || animator == null) return;
        var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var mid = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
        var idx = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        var pinky = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        if (hand == null || mid == null || idx == null || pinky == null) return;
        Vector3 fingers = (mid.position - hand.position).normalized;
        Vector3 up = (idx.position - pinky.position).normalized;
        Vector3 barrel = Vector3.ProjectOnPlane(fingers, up).normalized;
        if (aimBlend && player != null)
        {
            Vector3 aimDir = Quaternion.Euler(player.Pitch * 0.6f, player.Yaw, 0f) * Vector3.forward;
            barrel = Vector3.Slerp(barrel, aimDir, 0.65f).normalized;
            up = Vector3.ProjectOnPlane(Vector3.Slerp(up, Vector3.up, 0.5f), barrel).normalized;
        }
        if (barrel.sqrMagnitude < 1e-4f || up.sqrMagnitude < 1e-4f) return;
        Vector3 palm = Vector3.Lerp(hand.position, mid.position, 0.55f);
        pistol.transform.SetPositionAndRotation(palm + up * 0.012f, Quaternion.LookRotation(barrel, up));
    }

    void ResetHooks()
    {
        if (player == null) return;
        player.speedMultiplier = 0f;
        player.forcedForwardSpeed = 0f;
        player.faceCameraYaw = false;
    }

    void SetArmsWeight(float w)
    {
        if (armsLayer < 0) return;
        float cur = animator.GetLayerWeight(armsLayer);
        animator.SetLayerWeight(armsLayer, Mathf.MoveTowards(cur, w, Time.deltaTime * 6f));
    }

    // ------------------------------------------------------------ public API for gameplay

    public void TakeHit(bool head = false)
    {
        if (dead || animator == null) return;
        animator.SetInteger(HitIndex, head ? 1 : 0);
        animator.SetTrigger(Hit);
        actionTimer = 0.35f;
    }

    public void Die()
    {
        if (dead) return;
        dead = true;
        armed = aiming = crouch = dancing = false;
        if (animator != null) animator.SetBool(Dead, true);
    }

    public void Revive()
    {
        dead = false;
        if (animator != null) animator.SetBool(Dead, false);
        if (player != null) player.speedMultiplier = 1f;
    }

    public bool IsDead => dead;
    public void SetSwimming(bool on) { if (animator != null) animator.SetBool(Swimming, on); }
    public void SetSitting(bool on) { if (animator != null) animator.SetBool(Sit, on); }
    public void SetTalking(bool on) { if (animator != null) animator.SetBool(Talk, on); }
    public void SetPushing(bool on) { if (animator != null) animator.SetBool(Push, on); }

    // ------------------------------------------------------------ input

    void ReadInput(out bool crouchDown, out bool rollDown, out bool lmbDown, out bool rmbHeld,
                   out bool equip, out bool holster, out bool reloadDown, out bool interactDown,
                   out bool pickDown, out bool danceDown)
    {
        crouchDown = rollDown = lmbDown = rmbHeld = equip = holster = reloadDown = interactDown = pickDown = danceDown = false;
        if (player != null && player.isInputLocked) return;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb != null)
        {
            crouchDown = kb.cKey.wasPressedThisFrame;
            rollDown = kb.vKey.wasPressedThisFrame;
            equip = kb.digit2Key.wasPressedThisFrame;
            holster = kb.digit1Key.wasPressedThisFrame;
            reloadDown = kb.rKey.wasPressedThisFrame;
            interactDown = kb.gKey.wasPressedThisFrame;
            pickDown = kb.tKey.wasPressedThisFrame;
            danceDown = kb.bKey.wasPressedThisFrame;
        }
        if (mouse != null)
        {
            lmbDown = mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked;
            rmbHeld = mouse.rightButton.isPressed;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        try
        {
            crouchDown |= Input.GetKeyDown(KeyCode.C);
            rollDown |= Input.GetKeyDown(KeyCode.V);
            equip |= Input.GetKeyDown(KeyCode.Alpha2);
            holster |= Input.GetKeyDown(KeyCode.Alpha1);
            reloadDown |= Input.GetKeyDown(KeyCode.R);
            interactDown |= Input.GetKeyDown(KeyCode.G);
            pickDown |= Input.GetKeyDown(KeyCode.T);
            danceDown |= Input.GetKeyDown(KeyCode.B);
            lmbDown |= Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.Locked;
            rmbHeld |= Input.GetMouseButton(1);
        }
        catch { }
#endif
    }
}
