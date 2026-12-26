using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0588: sits a body astride whatever it rides: the hips on the seat, a leg down each side, both hands on the neck. Call it every frame after the
    /// Animator (LateUpdate): it goes on top of the clip that plays, so the breathing and the look of the body stay. Any humanoid body.
    /// </summary>
    public sealed class RiderPose
    {
        private Animator _of; private bool _fits;
        private Transform _hips, _spine, _head, _legL, _legR, _shinL, _shinR, _footL, _footR, _armL, _armR, _foreL, _foreR, _handL, _handR;

        private bool Knows(Animator body)
        {
            if (_of == body) return _fits;
            _of = body; _fits = body != null && body.isHuman; if (!_fits) return false;
            _hips = body.GetBoneTransform(HumanBodyBones.Hips); _spine = body.GetBoneTransform(HumanBodyBones.Spine); _head = body.GetBoneTransform(HumanBodyBones.Head);
            _legL = body.GetBoneTransform(HumanBodyBones.LeftUpperLeg); _shinL = body.GetBoneTransform(HumanBodyBones.LeftLowerLeg); _footL = body.GetBoneTransform(HumanBodyBones.LeftFoot);
            _legR = body.GetBoneTransform(HumanBodyBones.RightUpperLeg); _shinR = body.GetBoneTransform(HumanBodyBones.RightLowerLeg); _footR = body.GetBoneTransform(HumanBodyBones.RightFoot);
            _armL = body.GetBoneTransform(HumanBodyBones.LeftUpperArm); _foreL = body.GetBoneTransform(HumanBodyBones.LeftLowerArm); _handL = body.GetBoneTransform(HumanBodyBones.LeftHand);
            _armR = body.GetBoneTransform(HumanBodyBones.RightUpperArm); _foreR = body.GetBoneTransform(HumanBodyBones.RightLowerArm); _handR = body.GetBoneTransform(HumanBodyBones.RightHand);
            return _fits = _hips != null && _legL != null && _legR != null && _shinL != null && _shinR != null && _footL != null && _footR != null;
        }

        /// <summary>Puts <paramref name="root"/> so that the body's hips lie at <paramref name="seat"/>, facing as <paramref name="face"/>, leaning
        /// <paramref name="lean"/> degrees forward (the head takes <paramref name="headUp"/> of it back), its hands at the two places given.</summary>
        public void Astride(Transform root, Animator body, Vector3 seat, Quaternion face, float lean, float headUp, Vector3 left, Vector3 right)
        {
            root.rotation = face;
            if (!Knows(body)) { root.position = seat; return; }
            root.position += seat - _hips.position;
            Vector3 up = face * Vector3.up, ahead = face * Vector3.forward, across = face * Vector3.right;
            if (_spine != null) _spine.rotation = Quaternion.AngleAxis(lean, across) * _spine.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-lean * headUp, across) * _head.rotation;
            Leg(_legL, _shinL, _footL, ahead, -across, up); Leg(_legR, _shinR, _footR, ahead, across, up);
            if (_armL != null && _foreL != null && _handL != null) Reach(_armL, _foreL, _handL, left, -across - up * 0.6f - ahead * 0.4f);
            if (_armR != null && _foreR != null && _handR != null) Reach(_armR, _foreR, _handR, right, across - up * 0.6f - ahead * 0.4f);
        }

        /// <summary>The thigh ahead and out over the back, the shin down along the flank.</summary>
        private static void Leg(Transform thigh, Transform shin, Transform foot, Vector3 ahead, Vector3 outward, Vector3 up)
        {
            Point(thigh, shin, ahead * 0.62f + outward * 0.74f - up * 0.42f);
            Point(shin, foot, -up * 0.95f - ahead * 0.28f + outward * 0.06f);
        }

        private static void Point(Transform bone, Transform end, Vector3 way) => bone.rotation = Quaternion.FromToRotation(end.position - bone.position, way) * bone.rotation;

        /// <summary>Two bones to a place, the joint between them out towards <paramref name="pole"/>.</summary>
        public static void Reach(Transform a, Transform b, Transform c, Vector3 to, Vector3 pole)
        {
            float one = Vector3.Distance(a.position, b.position), two = Vector3.Distance(b.position, c.position); if (one < 1e-5f || two < 1e-5f) return;
            Vector3 way = to - a.position; float far = Mathf.Clamp(way.magnitude, Mathf.Abs(one - two) + 1e-4f, (one + two) * 0.999f); way = way.sqrMagnitude > 1e-9f ? way.normalized : pole.normalized;
            Vector3 side = Vector3.ProjectOnPlane(pole, way).normalized; float along = (one * one - two * two + far * far) / (2f * far), off = Mathf.Sqrt(Mathf.Max(0f, one * one - along * along));
            Vector3 joint = a.position + way * along + side * off, end = a.position + way * far;
            Point(a, b, joint - a.position); Point(b, c, end - b.position);
        }
    }
}
