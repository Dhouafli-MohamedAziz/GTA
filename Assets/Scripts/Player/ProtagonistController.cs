using UnityEngine;

/// Drives the protagonist's Animator from real CharacterController motion and player input.
/// The game is a cozy, non-violent life-sim (docs/GAME_DESIGN.md): there are no weapons or fighting.
///
/// Input comes from GameInput (keyboard/mouse and gamepad; bindings in InputSystem_Actions).
///
/// Gameplay code can call SetSitting, SetTalking, SetPushing and SetSwimming.
[DefaultExecutionOrder(100)]
public class ProtagonistController : MonoBehaviour
{
    public const string AvatarChildName = "HumanoidAvatar";

    public Animator animator;
    [Header("Movement feel")]
    public float rollSpeed = 5.5f;
    public float rollDuration = 0.75f;
    public float crouchSpeedMultiplier = 0.45f;

    ThirdPersonPlayer player;
    CharacterController cc;
    bool crouch, dancing;
    float actionTimer, rollTimer;

    static readonly int Speed = Animator.StringToHash("Speed");
    static readonly int Grounded = Animator.StringToHash("Grounded");
    static readonly int VerticalSpeed = Animator.StringToHash("VerticalSpeed");
    static readonly int Jump = Animator.StringToHash("Jump");
    static readonly int Crouch = Animator.StringToHash("Crouch");
    static readonly int Roll = Animator.StringToHash("Roll");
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
        // Hide a pistol left in the hand by avatars built before weapons were removed.
        if (animator != null)
            foreach (var t in animator.GetComponentsInChildren<Transform>(true))
                if (t.name == "Pistol") t.gameObject.SetActive(false);
        // The upper-body "Arms" layer only held the pistol poses.
        if (animator != null)
        {
            int arms = animator.GetLayerIndex("Arms");
            if (arms >= 0) animator.SetLayerWeight(arms, 0f);
        }
    }

    /// Called by ThirdPersonPlayer when the jump impulse is applied.
    public void NotifyJump()
    {
        if (animator != null) animator.SetTrigger(Jump);
        dancing = false;
    }

    void Update()
    {
        if (animator == null || cc == null) return;

        bool inVehicle = player != null && player.currentVehicle != null;
        animator.SetBool(Driving, inVehicle);
        if (inVehicle) return;

        float dt = Time.deltaTime;
        actionTimer -= dt;

        Vector3 v = cc.velocity;
        float planar = new Vector3(v.x, 0f, v.z).magnitude;
        animator.SetFloat(Speed, planar, 0.08f, dt);
        animator.SetBool(Grounded, cc.isGrounded);
        animator.SetFloat(VerticalSpeed, v.y);

        ReadInput(out bool crouchDown, out bool rollDown, out bool interactDown, out bool pickDown, out bool danceDown);

        // ---------------- stances
        if (crouchDown) crouch = !crouch;
        if (!cc.isGrounded) crouch = false;
        if (danceDown && planar < 0.3f) dancing = !dancing;
        if (planar > 0.6f || crouch) dancing = false;

        // ---------------- actions
        if (rollDown && cc.isGrounded && actionTimer <= 0f)
        {
            animator.SetTrigger(Roll);
            rollTimer = rollDuration;
            actionTimer = rollDuration;
            crouch = false;
        }
        if (interactDown && cc.isGrounded && actionTimer <= 0f) { animator.SetTrigger(Interact); actionTimer = 1.2f; }
        if (pickDown && cc.isGrounded && actionTimer <= 0f) { animator.SetTrigger(PickUp); actionTimer = 0.8f; }

        // ---------------- animator state
        animator.SetBool(Crouch, crouch);
        animator.SetBool(Dance, dancing);

        // ---------------- movement hooks
        if (player != null)
        {
            rollTimer -= dt;
            player.forcedForwardSpeed = rollTimer > 0f ? rollSpeed * Mathf.Clamp01(rollTimer / rollDuration + 0.35f) : 0f;
            float mult = crouch ? crouchSpeedMultiplier : 1f;
            if (actionTimer > 0f && rollTimer <= 0f) mult = 0.15f;   // planted during interactions
            if (dancing) mult = 1f;
            player.speedMultiplier = mult;
            player.faceCameraYaw = false;
        }
    }

    // ------------------------------------------------------------ public API for gameplay

    public void SetSwimming(bool on) { if (animator != null) animator.SetBool(Swimming, on); }
    public void SetSitting(bool on) { if (animator != null) animator.SetBool(Sit, on); }
    public void SetTalking(bool on) { if (animator != null) animator.SetBool(Talk, on); }
    public void SetPushing(bool on) { if (animator != null) animator.SetBool(Push, on); }

    // ------------------------------------------------------------ input

    void ReadInput(out bool crouchDown, out bool rollDown, out bool interactDown, out bool pickDown, out bool danceDown)
    {
        crouchDown = rollDown = interactDown = pickDown = danceDown = false;
        if (player != null && player.isInputLocked) return;
        crouchDown = Tunisia.Player.GameInput.CrouchPressed;
        rollDown = Tunisia.Player.GameInput.RollPressed;
        interactDown = Tunisia.Player.GameInput.InteractPressed;
        pickDown = Tunisia.Player.GameInput.PickUpPressed;
        danceDown = Tunisia.Player.GameInput.DancePressed;
    }
}
