using UnityEngine;

namespace ShiftJam
{
    /// <summary>The body in a backflip, a side flip, a spin, the rolling ball and the crouch before a high jump (D-0631), on top of whatever clip plays. After the Animator, once a frame.</summary>
    public static class FlipPose
    {
        /// <summary>Knees and hands drawn in by <paramref name="tuck"/>, and the whole of it turned <paramref name="degrees"/> toward <paramref name="way"/> about its own middle.</summary>
        /// <param name="tall">The body's height in the world.</param> <param name="arms">False: they are busy (a gun).</param>
        /// <param name="yaw">Turned so far about its own height first (D-0632, the side flip): it goes over along its way whichever side is ahead.</param>
        public static void Turns(Animator body, Vector3 feet, Vector3 way, float degrees, float tall, float tuck, bool arms, float yaw = 0f)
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
            if (yaw != 0f) { Transform h = body.GetBoneTransform(HumanBodyBones.Hips); Quaternion turn = Quaternion.AngleAxis(yaw, Vector3.up); h.SetPositionAndRotation(feet + turn * (h.position - feet), turn * h.rotation); }
            float sin = Mathf.Sin(degrees * Mathf.Deg2Rad), cos = Mathf.Cos(degrees * Mathf.Deg2Rad); BodyLean.Tip(body, feet, way, degrees, (Vector3.up * (1f - cos) - way * sin) * (0.5f * tall));
        }

        private static readonly HumanBodyBones[] Back = { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head };

        /// <summary>Rolled up, hands round the shins, and turned head over heels <paramref name="degrees"/> along <paramref name="way"/> (D-0632). Whatever clip plays, the hips are set square to the way first, so
        /// it never goes over one shoulder. The middle of it runs a ball's half height over the feet.</summary>
        public static void Balls(Animator body, Vector3 feet, Vector3 way, float degrees, float tall, float weight, bool arms)
        {
            way.y = 0f; if (weight <= 0f || way.sqrMagnitude < 1e-6f || !PoundPose.Fit(body)) return; Transform hips = body.GetBoneTransform(HumanBodyBones.Hips), head = body.GetBoneTransform(HumanBodyBones.Head), chest = body.GetBoneTransform(HumanBodyBones.Chest), l = body.GetBoneTransform(HumanBodyBones.LeftUpperLeg), r = body.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if (chest == null) chest = body.GetBoneTransform(HumanBodyBones.Spine); if (head == null || chest == null || l == null || r == null) return;
            Vector3 up0 = chest.position - hips.position, ahead0 = Vector3.Cross(r.position - l.position, up0); if (ahead0.sqrMagnitude < 1e-10f) return;
            Quaternion straight = Quaternion.LookRotation(way, Vector3.up), want = Quaternion.AngleAxis(degrees, straight * Vector3.right) * straight; Vector3 was = hips.position;
            hips.rotation = Quaternion.Slerp(hips.rotation, want * Quaternion.Inverse(Quaternion.LookRotation(ahead0, up0)) * hips.rotation, weight);
            Vector3 right = want * Vector3.right, up = want * Vector3.up, ahead = want * Vector3.forward; foreach (HumanBodyBones b in Back) { Transform t = body.GetBoneTransform(b); if (t != null) t.rotation = Quaternion.AngleAxis(Curl * weight, right) * t.rotation; }
            for (int side = -1; side <= 1; side += 2)
            {
                PoundPose.Leg(body, side > 0, hips.position + (ahead * 0.17f + right * (side * 0.07f) - up * 0.1f) * tall, weight); if (!arms) continue;
                Transform knee = body.GetBoneTransform(side > 0 ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg), foot = body.GetBoneTransform(side > 0 ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
                if (knee != null && foot != null) PoundPose.Hand(body, side > 0, Vector3.Lerp(knee.position, foot.position, 0.4f) + (ahead * 0.05f + right * (side * 0.03f)) * tall, weight);
            }
            Vector3 middle = Vector3.Lerp(hips.position, head.position, 0.5f) + ahead * (0.06f * tall); hips.position = Vector3.Lerp(was, hips.position + feet + Vector3.up * ((Half - Lumpy * Mathf.Sin((degrees + 36f) * Mathf.Deg2Rad)) * tall) - middle, weight);
        }
        private const float Curl = 20f, Half = 0.27f, Lumpy = 0.06f;   // degrees each of the back's four; the ball's half height as a share of the body's; it is no real ball: lower on the shoulders, higher on the pack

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
