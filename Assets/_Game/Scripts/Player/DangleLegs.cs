using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The legs of a body that hangs by its hands (D-0626, his "monkey bar feet are wonky, we need ik here"). Each ankle hangs from its hip like a weight on
    /// a spring: it trails behind the body's speed and swings on when that changes. Two-bone IK puts it there with the knee to the front, and the foot hangs
    /// loose, toes ahead and down. Which way a thigh, a shin and a foot face is taken from the body's own rest pose (the avatar's), never from the clip: on
    /// these bodies the hanging clip twists the shins 50 to 85 degrees outwards and the feet further, until they point backwards. Call it once a frame after
    /// the Animator, when the hips are where they belong.
    /// </summary>
    public sealed class DangleLegs
    {
        /// <summary>How they hang. Angles in degrees.</summary>
        public struct Look
        {
            /// <summary>Seconds of the body's speed that the feet are left behind by.</summary>
            public float trail;
            /// <summary>How fast they swing (radians a second), and how soon that dies down: 1 = without swinging past.</summary>
            public float swing, settle;
            /// <summary>From straight down along the shin (0) to square to it (90): the way from the ankle to the toes.</summary>
            public float toes;
        }

        private struct Leg { public Vector3 at, speed; public bool known; public Quaternion thigh, shin, foot; }   // the last three: from "along and front" to the bone's own turn

        private const float Longest = 0.985f, Shortest = 0.4f, UpDown = 0.3f;   // shares of the leg; and of an up or down speed

        private Leg _right, _left; private Animator _of; private bool _faces;

        public void Begin() { _right.known = _left.known = false; }

        /// <summary>How each bone sits in a body that stands straight, facing ahead.</summary>
        private void Learn(Animator body)
        {
            _of = body; _faces = false; Avatar avatar = body.avatar; if (avatar == null) return; SkeletonBone[] rest = avatar.humanDescription.skeleton; if (rest == null || rest.Length == 0) return;
            _faces = Rests(body, rest, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes, ref _right) && Rests(body, rest, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, ref _left);
        }

        private static bool Rests(Animator body, SkeletonBone[] rest, HumanBodyBones thigh, HumanBodyBones shin, HumanBodyBones foot, HumanBodyBones toe, ref Leg leg)
        {
            Transform a = body.GetBoneTransform(thigh), b = body.GetBoneTransform(shin), c = body.GetBoneTransform(foot), t = body.GetBoneTransform(toe); if (a == null || b == null || c == null || t == null) return false;
            if (!Stands(body.transform, a, rest, out Quaternion qa) || !Stands(body.transform, b, rest, out Quaternion qb) || !Stands(body.transform, c, rest, out Quaternion qc)) return false;
            leg.thigh = Quaternion.Inverse(Quaternion.LookRotation(To(a, b, qa), Vector3.forward)) * qa; leg.shin = Quaternion.Inverse(Quaternion.LookRotation(To(b, c, qb), Vector3.forward)) * qb; leg.foot = Quaternion.Inverse(Quaternion.LookRotation(To(c, t, qc), Vector3.up)) * qc; return true;
        }

        private static Vector3 To(Transform from, Transform to, Quaternion turn) => turn * from.InverseTransformPoint(to.position);

        /// <summary>A bone's turn in the body's own space when it stands.</summary>
        private static bool Stands(Transform body, Transform bone, SkeletonBone[] rest, out Quaternion turn)
        {
            turn = Quaternion.identity;
            for (Transform t = bone; t != null && t != body; t = t.parent) { int i = System.Array.FindIndex(rest, r => r.name == t.name); if (i < 0 && t == bone) return false; turn = (i < 0 ? t.localRotation : rest[i].rotation) * turn; }
            return true;
        }

        /// <param name="down">The way the body hangs; <paramref name="ahead"/>: square to it, where the knees and toes point.</param>
        /// <param name="right">Right thigh forward and knee bent, degrees; <paramref name="left"/> the same.</param>
        public void Put(Animator body, Vector3 down, Vector3 ahead, Vector3 velocity, Vector2 right, Vector2 left, in Look look, float weight, float dt)
        {
            if (body == null || !body.isHuman || weight <= 0f) return; velocity.y *= UpDown; if (_of != body) Learn(body);
            One(body, _faces, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes, ref _right, down, ahead, velocity, right, look, weight, dt);
            One(body, _faces, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, ref _left, down, ahead, velocity, left, look, weight, dt);
        }

        private static Vector3 Turned(Vector3 down, Vector3 ahead, float degrees) => down * Mathf.Cos(degrees * Mathf.Deg2Rad) + ahead * Mathf.Sin(degrees * Mathf.Deg2Rad);

        private static void One(Animator body, bool faces, HumanBodyBones thigh, HumanBodyBones shin, HumanBodyBones foot, HumanBodyBones toe, ref Leg leg, Vector3 down, Vector3 ahead, Vector3 velocity, Vector2 bent, in Look look, float weight, float dt)
        {
            Transform a = body.GetBoneTransform(thigh), b = body.GetBoneTransform(shin), c = body.GetBoneTransform(foot), t = body.GetBoneTransform(toe); if (a == null || b == null || c == null) return;
            float upper = Vector3.Distance(a.position, b.position), lower = Vector3.Distance(b.position, c.position), whole = upper + lower; if (upper < 1e-5f || lower < 1e-5f) return;

            // where it hangs, from the hip: the pose, left behind by the speed
            Vector3 home = Turned(down, ahead, bent.x) * upper + Turned(down, ahead, bent.x - bent.y) * lower - velocity * look.trail; home = home.normalized * Mathf.Clamp(home.magnitude, Shortest * whole, Longest * whole);
            if (!leg.known || (leg.at - home).sqrMagnitude > whole * whole) { leg.at = home; leg.speed = Vector3.zero; leg.known = true; }
            for (float left = Mathf.Min(dt, 0.1f); left > 1e-5f;) { float h = Mathf.Min(left, 1f / 120f); left -= h; leg.speed += ((home - leg.at) * (look.swing * look.swing) - leg.speed * (2f * look.settle * look.swing)) * h; leg.at += leg.speed * h; }

            // the knee, to the front
            float far = Mathf.Clamp(leg.at.magnitude, Shortest * whole, Longest * whole); Vector3 way = leg.at.normalized, front = Vector3.ProjectOnPlane(ahead, way); if (front.sqrMagnitude < 1e-6f) front = Vector3.ProjectOnPlane(-down, way); front.Normalize();
            float along = (upper * upper - lower * lower + far * far) / (2f * far), out_ = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along)); Vector3 hip = a.position, knee = hip + way * along + front * out_, ankle = hip + way * far;
            Quaternion wasA = a.rotation, wasB = b.rotation, wasC = c.rotation, newA, newB, newC; Vector3 shinWay = (ankle - knee).normalized, ahead_ = Vector3.ProjectOnPlane(front, shinWay).normalized;
            if (faces)
            {
                Vector3 toes = Turned(shinWay, ahead_, look.toes);
                newA = Quaternion.LookRotation(knee - hip, front) * leg.thigh; newB = Quaternion.LookRotation(shinWay, ahead_) * leg.shin; newC = Quaternion.LookRotation(toes, Turned(shinWay, ahead_, look.toes + 90f)) * leg.foot;
            }
            else   // a body without a rest pose to go by: only the bend
            {
                newA = Quaternion.FromToRotation(b.position - hip, knee - hip) * wasA; a.rotation = newA; newB = Quaternion.FromToRotation(c.position - b.position, ankle - b.position) * b.rotation; b.rotation = newB; newC = c.rotation;
            }
            a.rotation = Quaternion.Slerp(wasA, newA, weight); b.rotation = Quaternion.Slerp(wasB, newB, weight); c.rotation = Quaternion.Slerp(wasC, newC, weight);
        }
    }
}
