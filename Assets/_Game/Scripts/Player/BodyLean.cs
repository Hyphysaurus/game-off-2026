using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Tips the whole drawn body over about its feet, on top of the clip that plays (the wall run, the rail grind). The capsule stays upright.
    /// Call it once a frame in LateUpdate: the Animator writes the bones afresh every frame, so nothing adds up.
    /// </summary>
    public static class BodyLean
    {
        /// <summary>Tips the body <paramref name="degrees"/> toward <paramref name="to"/> about its feet, then moves it by <paramref name="shift"/> (world).</summary>
        public static void Tip(Animator body, Vector3 feet, Vector3 to, float degrees, Vector3 shift)
        {
            if (body == null || !body.isHuman || !body.isActiveAndEnabled) return;
            Transform hips = body.GetBoneTransform(HumanBodyBones.Hips); if (hips == null) return;
            to.y = 0f;
            if (to.sqrMagnitude > 1e-6f && Mathf.Abs(degrees) > 0.01f)
            {
                Quaternion turn = Quaternion.AngleAxis(degrees, Vector3.Cross(Vector3.up, to.normalized));
                hips.SetPositionAndRotation(feet + turn * (hips.position - feet), turn * hips.rotation);
            }
            hips.position += shift;
        }

        /// <summary>Turns the body so that its two feet stand one behind the other along <paramref name="way"/> (a rail, also a sloping one) over
        /// <paramref name="on"/>; the head goes on looking ahead. <paramref name="share"/> 0 leaves it as the clip has it.</summary>
        public static void AlongFeet(Animator body, Vector3 on, Vector3 way, float share)
        {
            if (share <= 0f || body == null || !body.isHuman || !body.isActiveAndEnabled) return; Transform hips = body.GetBoneTransform(HumanBodyBones.Hips), left = body.GetBoneTransform(HumanBodyBones.LeftFoot), right = body.GetBoneTransform(HumanBodyBones.RightFoot); if (hips == null || left == null || right == null) return;
            Vector3 feet = left.position - right.position, flat = new Vector3(way.x, 0f, way.z); feet.y = 0f; if (feet.sqrMagnitude < 1e-6f || flat.sqrMagnitude < 1e-6f) return; if (Vector3.Dot(feet, flat) < 0f) feet = -feet;
            float yaw = Vector3.SignedAngle(feet, flat, Vector3.up) * share; Vector3 mid = (left.position + right.position) * 0.5f;
            Quaternion turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(flat.normalized, way.normalized), share) * Quaternion.AngleAxis(yaw, Vector3.up); Vector3 aside = (on - mid) * share; aside.y = 0f;
            hips.SetPositionAndRotation(mid + aside + turn * (hips.position - mid), turn * hips.rotation);
            Transform head = body.GetBoneTransform(HumanBodyBones.Head); if (head != null) head.rotation = Quaternion.AngleAxis(-yaw * 0.75f, Vector3.up) * head.rotation;
        }
    }
}
