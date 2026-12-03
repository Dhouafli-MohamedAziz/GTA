using UnityEngine;

/// Drives a humanoid Animator from the player's real CharacterController motion.
[DefaultExecutionOrder(100)]
public class HumanoidLocomotion : MonoBehaviour
{
    public const string AvatarChildName = "HumanoidAvatar";

    public Animator animator;

    CharacterController cc;
    ThirdPersonPlayer player;
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int GroundedHash = Animator.StringToHash("Grounded");
    static readonly int JumpHash = Animator.StringToHash("Jump");

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        player = GetComponent<ThirdPersonPlayer>();
        if (animator == null)
        {
            var avatar = transform.Find(AvatarChildName);
            if (avatar != null) animator = avatar.GetComponent<Animator>();
        }
    }

    public void NotifyJump()
    {
        if (animator != null) animator.SetTrigger(JumpHash);
    }

    void Update()
    {
        if (animator == null || cc == null) return;
        if (player != null && player.currentVehicle != null) return;

        Vector3 velocity = cc.velocity;
        float speed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
        animator.SetFloat(SpeedHash, speed, 0.1f, Time.deltaTime);
        animator.SetBool(GroundedHash, cc.isGrounded);

    }
}
