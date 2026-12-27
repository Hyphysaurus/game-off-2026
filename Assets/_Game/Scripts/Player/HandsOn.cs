using UnityEngine;

namespace ShiftJam
{
    /// <summary>Two hands on two upright grips that move with the body (the jetpack's sticks, D-0627): placed after the Animator and the leans have posed the
    /// arms, so they are where the grips really are. The elbows go out and down, the palms face each other, thumbs up, the fingers close.</summary>
    public sealed class HandsOn
    {
        private sealed class Arm { public Transform a, b, c; public Vector3 palm; public Quaternion frame; public FingerCurl fist; }
        private Animator _of; private Arm _right, _left;

        /// <summary>For a check: the farther hand's distance from its grip in the last picture, world units.</summary>
        public float Miss { get; private set; }

        private static Arm Read(Animator body, bool right)
        {
            Transform B(HumanBodyBones r, HumanBodyBones l) => body.GetBoneTransform(right ? r : l);
            var arm = new Arm { a = B(HumanBodyBones.RightUpperArm, HumanBodyBones.LeftUpperArm), b = B(HumanBodyBones.RightLowerArm, HumanBodyBones.LeftLowerArm), c = B(HumanBodyBones.RightHand, HumanBodyBones.LeftHand) };
            Transform middle = B(HumanBodyBones.RightMiddleProximal, HumanBodyBones.LeftMiddleProximal), thumb = B(HumanBodyBones.RightThumbProximal, HumanBodyBones.LeftThumbProximal); if (arm.a == null || arm.b == null || arm.c == null || middle == null || thumb == null) return null;
            Vector3 knuckle = arm.c.InverseTransformPoint(middle.position), fingers = knuckle.normalized, up = Vector3.ProjectOnPlane(arm.c.InverseTransformPoint(thumb.position), fingers).normalized, palm = right ? Vector3.Cross(fingers, up) : Vector3.Cross(up, fingers);
            arm.frame = Quaternion.LookRotation(fingers, palm); arm.palm = knuckle * 0.62f + palm * (0.25f * knuckle.magnitude); arm.fist = new FingerCurl(body, right); return arm;
        }

        /// <param name="ahead">The way the arms reach.</param> <param name="up">Along the grips.</param> <param name="thick">Half a grip's thickness, world units.</param>
        public void Put(Animator body, Vector3 rightGrip, Vector3 leftGrip, Vector3 ahead, Vector3 up, float thick, float curl, float weight)
        {
            Miss = 0f; if (body == null || !body.isHuman || weight <= 0f) return; if (_of != body) { _of = body; _right = Read(body, true); _left = Read(body, false); }
            Vector3 side = Vector3.Cross(up, ahead).normalized; One(_right, rightGrip, side, ahead, up, thick, curl, weight); One(_left, leftGrip, -side, ahead, up, thick, curl, weight);
        }

        private void One(Arm arm, Vector3 grip, Vector3 outward, Vector3 ahead, Vector3 up, float thick, float curl, float weight)
        {
            if (arm == null) return; Quaternion turn = Quaternion.LookRotation(ahead, -outward) * Quaternion.Inverse(arm.frame), was = arm.c.rotation;
            Vector3 wrist = grip + outward * thick - turn * Vector3.Scale(arm.palm, arm.c.lossyScale); LadderPose.Reach(arm.a, arm.b, arm.c, Vector3.Lerp(arm.c.position, wrist, weight));
            // the elbow: out and down
            Vector3 along = arm.c.position - arm.a.position, now = Vector3.ProjectOnPlane(arm.b.position - arm.a.position, along), want = Vector3.ProjectOnPlane(outward - up * 1.1f, along);
            if (now.sqrMagnitude > 1e-10f && want.sqrMagnitude > 1e-10f) arm.a.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(now, want, along) * weight, along) * arm.a.rotation;
            arm.c.rotation = Quaternion.Slerp(was, turn, weight); arm.fist.Close(weight, curl, curl, curl * 0.5f); Miss = Mathf.Max(Miss, Vector3.Distance(arm.c.position, wrist));
        }
    }
}
