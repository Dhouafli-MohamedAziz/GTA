using UnityEngine;

/// <summary>
/// Procedural bipedal animation engine for the player character.
/// Generates realistic walking, sprinting, jumping, and idle breathing
/// motions entirely through mathematical joint oscillation.
/// </summary>
public class ProceduralCharacterAnimator : MonoBehaviour
{
    [Header("Joint Transforms")]
    public Transform hips;
    public Transform torso;
    public Transform head;
    public Transform leftThigh;
    public Transform leftKnee;
    public Transform rightThigh;
    public Transform rightKnee;
    public Transform leftArm;
    public Transform rightArm;
    public Transform racket;

    [Header("Gait Tuning")]
    public float walkStrideRate = 7.0f;
    public float runStrideRate = 12.0f;
    public float walkLegAngle = 32.0f;
    public float runLegAngle = 55.0f;
    public float walkArmAngle = 28.0f;
    public float runArmAngle = 50.0f;
    public float bodyBounceHeight = 0.08f;

    private CharacterController cc;
    private ThirdPersonPlayer player;
    private float walkCycle = 0f;
    private Vector3 initialHipsPos;

    void Start()
    {
        cc = GetComponentInParent<CharacterController>();
        player = GetComponentInParent<ThirdPersonPlayer>();
        if (hips != null)
        {
            initialHipsPos = hips.localPosition;
        }
    }

    void Update()
    {
        float speed = 0f;
        bool isGrounded = true;

        if (cc != null)
        {
            Vector3 horizVel = new Vector3(cc.velocity.x, 0f, cc.velocity.z);
            speed = horizVel.magnitude;
            isGrounded = cc.isGrounded;
        }

        bool isMoving = speed > 0.4f;
        float strideSpeed = (player != null && speed > player.walkSpeed * 1.5f) ? runStrideRate : walkStrideRate;
        float legSwingMax = (player != null && speed > player.walkSpeed * 1.5f) ? runLegAngle : walkLegAngle;
        float armSwingMax = (player != null && speed > player.walkSpeed * 1.5f) ? runArmAngle : walkArmAngle;

        if (isMoving && isGrounded)
        {
            // Advance gait cycle based on actual forward speed
            walkCycle += Time.deltaTime * strideSpeed;

            float sinVal = Mathf.Sin(walkCycle);
            float cosVal = Mathf.Cos(walkCycle);

            // 1. Alternating Leg Swings
            if (leftThigh != null)
            {
                float leftAngle = sinVal * legSwingMax;
                leftThigh.localRotation = Quaternion.Euler(leftAngle, 0f, 0f);
            }
            if (rightThigh != null)
            {
                float rightAngle = -sinVal * legSwingMax;
                rightThigh.localRotation = Quaternion.Euler(rightAngle, 0f, 0f);
            }

            // 2. Knee Bending on backswing
            if (leftKnee != null)
            {
                float leftBend = Mathf.Clamp(sinVal * legSwingMax * 0.85f, 0f, 60f);
                leftKnee.localRotation = Quaternion.Euler(leftBend, 0f, 0f);
            }
            if (rightKnee != null)
            {
                float rightBend = Mathf.Clamp(-sinVal * legSwingMax * 0.85f, 0f, 60f);
                rightKnee.localRotation = Quaternion.Euler(rightBend, 0f, 0f);
            }

            // 3. Counter-balancing Arm Swings (Left arm forward with right leg)
            if (leftArm != null)
            {
                float leftArmAngle = -sinVal * armSwingMax;
                leftArm.localRotation = Quaternion.Euler(leftArmAngle, 0f, -12f);
            }
            if (rightArm != null)
            {
                float rightArmAngle = sinVal * armSwingMax;
                rightArm.localRotation = Quaternion.Euler(rightArmAngle, 0f, 12f);
            }

            // 4. Hip Bounce and Torso Sway
            if (hips != null)
            {
                float bounce = Mathf.Abs(sinVal) * bodyBounceHeight;
                hips.localPosition = initialHipsPos + new Vector3(0f, bounce, 0f);
            }
            if (torso != null)
            {
                float torsoTwist = cosVal * 4.5f;
                torso.localRotation = Quaternion.Euler(6.0f, torsoTwist, 0f); // slight forward lean when running
            }
            if (racket != null)
            {
                racket.localRotation = Quaternion.Euler(sinVal * 8f, 15f, -25f);
            }
        }
        else if (!isGrounded)
        {
            // Jumping / Airborne pose
            if (leftThigh != null) leftThigh.localRotation = Quaternion.Euler(-25f, 0f, -8f);
            if (rightThigh != null) rightThigh.localRotation = Quaternion.Euler(15f, 0f, 8f);
            if (leftKnee != null) leftKnee.localRotation = Quaternion.Euler(45f, 0f, 0f);
            if (rightKnee != null) rightKnee.localRotation = Quaternion.Euler(30f, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-40f, 0f, -35f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-40f, 0f, 35f);
            if (torso != null) torso.localRotation = Quaternion.Euler(2f, 0f, 0f);
        }
        else
        {
            // Idle breathing cycle
            float idleTime = Time.time * 2.2f;
            float breath = Mathf.Sin(idleTime) * 1.5f;

            if (leftThigh != null) leftThigh.localRotation = Quaternion.Slerp(leftThigh.localRotation, Quaternion.Euler(0f, 0f, -4f), Time.deltaTime * 6f);
            if (rightThigh != null) rightThigh.localRotation = Quaternion.Slerp(rightThigh.localRotation, Quaternion.Euler(0f, 0f, 4f), Time.deltaTime * 6f);
            if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, Quaternion.identity, Time.deltaTime * 6f);
            if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, Quaternion.identity, Time.deltaTime * 6f);

            if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(breath * 1.2f, 0f, -8f), Time.deltaTime * 6f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-breath * 1.2f, 0f, 8f), Time.deltaTime * 6f);

            if (torso != null) torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(breath * 0.8f, 0f, 0f), Time.deltaTime * 6f);
            if (hips != null) hips.localPosition = Vector3.Lerp(hips.localPosition, initialHipsPos, Time.deltaTime * 6f);
        }
    }
}
