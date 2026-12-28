using UnityEngine;

namespace ShiftJam
{
    /// <summary>The body in a backflip, a side flip, a spin and the crouch before a high jump (D-0631), on top of whatever clip plays. After the Animator, once a frame.</summary>
    public static class FlipPose
    {
        /// <summary>Knees and hands drawn in by <paramref name="tuck"/>, and the whole of it turned <paramref name="degrees"/> toward <paramref name="way"/> about its own middle.</summary>
        /// <param name="tall">The body's height in the world.</param> <param name="arms">False: they are busy (a gun).</param>
        public static void Turns(Animator body, Vector3 feet, Vector3 way, float degrees, float tall, float tuck, bool arms)
        {
            if (!PoundPose.Fit(body)) return; way.y = 0f; if (way.sqrMagnitude < 1e-6f) return; way.Normalize();
            if (tuck > 0f)
            {
                Vector3 hips = body.GetBoneTransform(HumanBodyBones.Hips).position, ahead = body.transform.forward, right = body.transform.right;
                for (int side = -1; side <= 1; side += 2)
                {
                    PoundPose.Leg(body, side > 0, hips + (ahead * 0.2f + right * (side * 0.08f) + Vector3.down * 0.17f) * tall, tuck);
                    if (arms) PoundPose.Hand(body, side > 0, hips + (ahead * 0.27f + right * (side * 0.12f) + Vector3.down * 0.02f) * tall, tuck);
                }
            }
            float sin = Mathf.Sin(degrees * Mathf.Deg2Rad), cos = Mathf.Cos(degrees * Mathf.Deg2Rad); BodyLean.Tip(body, feet, way, degrees, (Vector3.up * (1f - cos) - way * sin) * (0.5f * tall));
        }

        /// <summary>Arms straight out by <paramref name="weight"/>, and the body turned <paramref name="degrees"/> about the upright line through its feet.</summary>
        public static void Spins(Animator body, Vector3 feet, float degrees, float tall, float weight, bool arms)
        {
            if (!PoundPose.Fit(body)) return; Vector3 right = body.transform.right;
            if (arms && weight > 0f) for (int side = -1; side <= 1; side += 2) PoundPose.Arm(body, side > 0, (right * (side * 0.36f) + Vector3.up * 0.03f) * tall, weight);
            Transform hips = body.GetBoneTransform(HumanBodyBones.Hips); Quaternion turn = Quaternion.AngleAxis(degrees, Vector3.up); hips.SetPositionAndRotation(feet + turn * (hips.position - feet), turn * hips.rotation);
        }

        /// <summary>Down on bent knees, the feet where they are and the arms back: about to jump.</summary>
        public static void Squats(Animator body, float tall, float weight, bool arms)
        {
            if (weight <= 0f || !PoundPose.Fit(body)) return; Transform hips = body.GetBoneTransform(HumanBodyBones.Hips), l = body.GetBoneTransform(HumanBodyBones.LeftFoot), r = body.GetBoneTransform(HumanBodyBones.RightFoot); if (l == null || r == null) return;
            Vector3 left = l.position, right = r.position, ahead = body.transform.forward; Quaternion lt = l.rotation, rt = r.rotation; hips.SetPositionAndRotation(hips.position + (Vector3.down * 0.17f - ahead * 0.06f) * (tall * weight), Quaternion.AngleAxis(28f * weight, body.transform.right) * hips.rotation);
            PoundPose.Leg(body, false, left, 1f); PoundPose.Leg(body, true, right, 1f); l.rotation = lt; r.rotation = rt;
            if (arms) for (int side = -1; side <= 1; side += 2) PoundPose.Arm(body, side > 0, (body.transform.right * (side * 0.12f) - ahead * 0.28f + Vector3.down * 0.1f) * tall, weight);
        }
    }
}
