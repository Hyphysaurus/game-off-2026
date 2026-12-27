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
    }
}
