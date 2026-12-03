using UnityEngine;

/// Plants the feet on kerbs, steps and slopes while standing or walking slowly, and lowers
/// the pelvis so the lower foot reaches the ground. Lives on the Animator GameObject.
[RequireComponent(typeof(Animator))]
public class FootIK : MonoBehaviour
{
    public LayerMask groundMask = ~0;
    [Tooltip("Above this planar speed (m/s) IK fades out and the animation is left untouched.")]
    public float maxSpeed = 2.2f;
    public float footOffset = 0.085f;
    public float rayHeight = 0.5f;
    public float maxPelvisDrop = 0.25f;

    Animator anim;
    CharacterController cc;
    float weight, pelvisOffset;

    void Awake()
    {
        anim = GetComponent<Animator>();
        cc = GetComponentInParent<CharacterController>();
    }

    void OnAnimatorIK(int layerIndex)
    {
        if (layerIndex != 0 || anim == null || !anim.isHuman) return;
        float speed = cc != null ? new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude : 0f;
        bool grounded = cc == null || cc.isGrounded;
        float target = grounded ? Mathf.Clamp01(1f - speed / maxSpeed) : 0f;
        weight = Mathf.MoveTowards(weight, target, Time.deltaTime * 6f);
        if (weight <= 0.001f) { pelvisOffset = 0f; return; }

        float l = Solve(AvatarIKGoal.LeftFoot, out Vector3 lp, out Quaternion lr);
        float r = Solve(AvatarIKGoal.RightFoot, out Vector3 rp, out Quaternion rr);

        // Lower the body by the deeper foot so both can reach the ground.
        float drop = Mathf.Clamp(Mathf.Min(l, r), -maxPelvisDrop, 0f);
        pelvisOffset = Mathf.Lerp(pelvisOffset, drop, Time.deltaTime * 10f);
        anim.bodyPosition += Vector3.up * pelvisOffset * weight;

        Apply(AvatarIKGoal.LeftFoot, lp, lr);
        Apply(AvatarIKGoal.RightFoot, rp, rr);
    }

    float Solve(AvatarIKGoal goal, out Vector3 pos, out Quaternion rot)
    {
        pos = anim.GetIKPosition(goal);
        rot = anim.GetIKRotation(goal);
        Vector3 origin = pos + Vector3.up * rayHeight;
        if (Physics.Raycast(origin, Vector3.down, out var hit, rayHeight * 2f, groundMask, QueryTriggerInteraction.Ignore))
        {
            // Keep the animation's own foot lift; only adapt to the ground height difference
            // between where this foot lands and the character's root plane.
            float rootY = transform.position.y;
            float delta = hit.point.y - rootY;
            pos.y += delta;
            rot = Quaternion.FromToRotation(Vector3.up, hit.normal) * rot;
            return delta;
        }
        return 0f;
    }

    void Apply(AvatarIKGoal goal, Vector3 pos, Quaternion rot)
    {
        anim.SetIKPositionWeight(goal, weight);
        anim.SetIKRotationWeight(goal, weight * 0.8f);
        anim.SetIKPosition(goal, pos);
        anim.SetIKRotation(goal, rot);
    }
}
