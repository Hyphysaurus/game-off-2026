using UnityEngine;

namespace ShiftJam
{
    /// <summary>The body in a ground pound and in the dive (D-0630), on top of whatever clip plays: sitting on the air in the slam, stretched out in the dive. After the Animator, once a frame.</summary>
    public static class PoundPose
    {
        /// <param name="tall">The body's height in the world.</param> <param name="arms">False: they are busy (a gun).</param>
        public static void Sits(Animator body, float tall, float weight, bool arms)
        {
            if (weight <= 0f || !Fit(body)) return; Transform hips = body.GetBoneTransform(HumanBodyBones.Hips); Vector3 ahead = body.transform.forward, right = body.transform.right;
            for (int side = -1; side <= 1; side += 2)
            {
                bool r = side > 0; Leg(body, r, hips.position + ahead * (0.36f * tall) + right * (side * 0.1f * tall) + Vector3.down * (0.04f * tall), weight);
                if (arms) Arm(body, r, right * (side * 0.2f * tall) + Vector3.up * (0.24f * tall), weight);
            }
        }

        /// <summary>Lies forward about its own middle, the arms ahead.</summary>
        public static void Lies(Animator body, Vector3 feet, Vector3 way, float degrees, float tall, float weight, bool arms)
        {
            if (weight <= 0f || !Fit(body)) return; float a = degrees * weight, sin = Mathf.Sin(a * Mathf.Deg2Rad), cos = Mathf.Cos(a * Mathf.Deg2Rad); way.y = 0f; way.Normalize();
            BodyLean.Tip(body, feet, way, a, (Vector3.up * (1f - cos) - way * sin) * (0.5f * tall)); if (!arms) return;
            Vector3 along = way * sin + Vector3.up * cos, right = Vector3.Cross(Vector3.up, way); for (int side = -1; side <= 1; side += 2) Arm(body, side > 0, along * (0.42f * tall) + right * (side * 0.05f * tall), weight);
        }

        internal static bool Fit(Animator body) => body != null && body.isHuman && body.isActiveAndEnabled && body.GetBoneTransform(HumanBodyBones.Hips) != null;
        internal static void Leg(Animator body, bool r, Vector3 to, float weight) => Limb(body, r ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg, r ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg, r ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot, to, weight);
        internal static void Hand(Animator body, bool r, Vector3 to, float weight) => Limb(body, r ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm, r ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm, r ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand, to, weight);
        internal static void Arm(Animator body, bool r, Vector3 out_, float weight) { Transform a = body.GetBoneTransform(r ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm); if (a != null) Limb(body, r ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm, r ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm, r ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand, a.position + out_, weight); }
        private static void Limb(Animator body, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones end, Vector3 to, float weight)
        {
            Transform a = body.GetBoneTransform(upper), b = body.GetBoneTransform(lower), c = body.GetBoneTransform(end); if (a != null && b != null && c != null) LadderPose.Reach(a, b, c, Vector3.Lerp(c.position, to, weight));
        }
    }
}
