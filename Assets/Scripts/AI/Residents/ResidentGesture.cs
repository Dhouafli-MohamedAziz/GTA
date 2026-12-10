using UnityEngine;

namespace Tunisia.AI
{
    /// A small greeting on top of whatever the body is doing: a nod, or a raised hand that waves.
    /// There are no clips for these, so the head and right arm are turned after the animator has
    /// posed them (LateUpdate), in world space, which works whatever the bones' local axes are.
    /// Does nothing while idle or off screen.
    public sealed class ResidentGesture : MonoBehaviour
    {
        public enum Kind { Nod, Wave }

        const float BlendTime = 0.2f;
        const float NodTime = 1.1f, WaveTime = 1.6f;

        Transform head, neck, upperArm, lowerArm, hand;
        Renderer body;
        bool searched;

        Kind kind;
        float started = -1f, length;
        Vector3 toward;

        public bool Playing => started >= 0f && Time.time - started < length;
        public bool HasBones { get { Find(); return head != null; } }

        public void Play(Kind k, Vector3 lookAt)
        {
            Find();
            if (head == null) return;
            kind = k;
            toward = lookAt;
            started = Time.time;
            length = k == Kind.Nod ? NodTime : WaveTime;
        }

        void Find()
        {
            if (searched) return;
            searched = true;
            head = Deep(transform, "Head");
            neck = Deep(transform, "neck_01");
            upperArm = Deep(transform, "upperarm_r");
            lowerArm = Deep(transform, "lowerarm_r");
            hand = Deep(transform, "hand_r");
            body = GetComponentInChildren<SkinnedMeshRenderer>();
        }

        static Transform Deep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = Deep(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        void LateUpdate()
        {
            if (started < 0f) return;
            float t = Time.time - started;
            if (t >= length) { started = -1f; return; }
            if (head == null || (body != null && !body.isVisible)) return;

            // Weight: ease in, hold, ease out.
            float w = Mathf.Clamp01(Mathf.Min(t, length - t) / BlendTime);
            w = w * w * (3f - 2f * w);

            Vector3 up = Vector3.up, fwd = transform.forward;
            Vector3 right = Vector3.Cross(up, fwd);

            // Turn the head toward the person greeted (at most 60°), split over neck and head.
            Vector3 to = toward - head.position; to.y = 0f;
            float yaw = to.sqrMagnitude > 0.01f ? Mathf.Clamp(Vector3.SignedAngle(fwd, to, up), -60f, 60f) : 0f;
            if (neck != null) neck.rotation = Quaternion.AngleAxis(yaw * 0.4f * w, up) * neck.rotation;
            head.rotation = Quaternion.AngleAxis(yaw * (neck != null ? 0.6f : 1f) * w, up) * head.rotation;

            if (kind == Kind.Nod)
            {
                // Two gentle dips of the chin.
                float dip = Mathf.Max(0f, Mathf.Sin(t / length * Mathf.PI * 4f)) * 16f * w;
                Vector3 axis = Vector3.Cross(up, Quaternion.AngleAxis(yaw, up) * fwd);
                head.rotation = Quaternion.AngleAxis(dip, axis) * head.rotation;
                return;
            }

            if (upperArm == null || lowerArm == null) return;
            // Which side of the body this arm is really on (the source meshes can be mirrored).
            float side = Mathf.Sign(Vector3.Dot(upperArm.position - transform.position, right));
            if (side == 0f) side = 1f;
            Vector3 outward = right * side;

            // Upper arm out and up, the forearm upright, swinging the hand side to side.
            Vector3 upperTarget = (up * 0.55f + outward * 0.8f + fwd * 0.25f).normalized;
            Aim(upperArm, lowerArm.position - upperArm.position, upperTarget, w);
            if (hand != null)
            {
                float sway = Mathf.Sin(t * Mathf.PI * 2f * 2f) * 25f;
                Vector3 foreTarget = Quaternion.AngleAxis(sway, fwd) * (up * 0.95f + outward * 0.15f).normalized;
                Aim(lowerArm, hand.position - lowerArm.position, foreTarget, w);
            }
        }

        static void Aim(Transform bone, Vector3 current, Vector3 target, float w)
        {
            if (current.sqrMagnitude < 1e-6f) return;
            var turn = Quaternion.FromToRotation(current.normalized, target);
            bone.rotation = Quaternion.Slerp(Quaternion.identity, turn, w) * bone.rotation;
        }
    }
}
