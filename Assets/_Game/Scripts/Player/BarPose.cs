using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The body on the monkey bars, put on top of a clip that only hangs there: it leans with the swing, the shoulders turn with each reach, the legs
    /// dangle and swing after it (DangleLegs), and the hands are on the real bars: one holds, the other comes from the last bar and goes to the next. After the Animator, once a frame.
    /// </summary>
    public sealed class BarPose
    {
        private struct Hand { public Vector3 was, off; public int job; public bool known; }

        private readonly DangleLegs _legs = new DangleLegs(); private Hand _right, _left; private float _lean, _twist, _thighs, _knees, _clock; private Vector3 _shift;

        /// <summary>For a check: how far the hand that holds was from its bar in the last picture, world units.</summary>
        public float Miss { get; private set; }

        public void Begin() { _right = _left = default; _lean = _twist = _thighs = _knees = 0f; _shift = Vector3.zero; _legs.Begin(); }

        public void Put(Animator body, BarMotion m, BarSettings s, Vector3 feet, float scale, float weight, float dt)
        {
            Miss = 0f; if (body == null || !body.isHuman || !body.isActiveAndEnabled || weight <= 0f) return; Transform hips = body.GetBoneTransform(HumanBodyBones.Hips), head = body.GetBoneTransform(HumanBodyBones.Head); if (hips == null || head == null) return;
            bool on = m.Now != BarMotion.Stage.Off, flies = m.Now == BarMotion.Stage.Flies, goes = m.Goes; Vector3 way = m.Way, side = Vector3.Cross(Vector3.up, way); float share = m.Share, deg = m.Angle * Mathf.Rad2Deg;

            // the lean, and how far the legs are drawn up
            float lean = !on ? 0f : flies ? Mathf.Lerp(deg, -m.Front * Mathf.Rad2Deg, share) * s.leanGoes : deg * (goes ? s.leanGoes : s.leanHang), turn = !on || !goes ? 0f : (m.RightHolds ? 1f : -1f) * s.twist * (flies ? 1f : 2f * share - 1f);
            float up = !on ? 0f : (goes ? s.thighs : 0f) + (flies ? 10f : Mathf.Max(0f, deg) * 0.45f), bend = !on ? 0f : (goes ? s.knees : 0f) + (flies ? 0f : Mathf.Max(0f, -deg) * 0.7f);
            _lean = Mathf.Lerp(_lean, lean, Ease(14f, dt)); _twist = Mathf.Lerp(_twist, turn, Ease(20f, dt)); _thighs = Mathf.Lerp(_thighs, up, Ease(9f, dt)); _knees = Mathf.Lerp(_knees, bend, Ease(9f, dt));
            BodyLean.Tip(body, feet + Vector3.up * (BarMotion.Waist * scale), -way, _lean * weight, Vector3.zero);

            // the shoulders; the head keeps looking ahead
            Transform low = body.GetBoneTransform(HumanBodyBones.Spine), mid = body.GetBoneTransform(HumanBodyBones.Chest), top = body.GetBoneTransform(HumanBodyBones.UpperChest); int n = (low != null ? 1 : 0) + (mid != null ? 1 : 0) + (top != null ? 1 : 0);
            if (n > 0) { Vector3 axis = (head.position - hips.position).normalized; Quaternion part = Quaternion.AngleAxis(_twist * weight / n, axis), looks = head.rotation; if (low != null) low.rotation = part * low.rotation; if (mid != null) mid.rotation = part * mid.rotation; if (top != null) top.rotation = part * top.rotation; head.rotation = Quaternion.Slerp(head.rotation, looks, 0.8f); }
            if (!on) { _right.known = _left.known = false; hips.position += _shift * weight; Legs(body, s, way, Vector3.zero, weight, dt); return; }

            // the hands: the body gives way a little, so that the one that holds is on its bar
            Vector3 right = Goal(true, m, s, scale, share), left = Goal(false, m, s, scale, share), holds = m.RightHolds ? right : left; Transform shoulder = body.GetBoneTransform(m.RightHolds ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm); Vector3 give = Vector3.zero;
            if (!flies && shoulder != null) { Vector3 to = holds - shoulder.position; float over = to.magnitude - Long(body, m.RightHolds) * 0.985f; if (over > 0f) give = to.normalized * Mathf.Min(over, 0.4f * scale); }
            _shift = Vector3.Lerp(_shift, give, Ease(28f, dt)); hips.position += _shift * weight; Legs(body, s, way, m.Velocity, weight, dt);
            Arm(body, true, right, Job(true, m), ref _right, weight, dt); Arm(body, false, left, Job(false, m), ref _left, weight, dt);
            Transform hand = body.GetBoneTransform(m.RightHolds ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand); if (!flies && hand != null) Miss = Vector3.Distance(hand.position, holds);
        }

        private static float Ease(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);

        /// <summary>They hang in line with the body. With each reach one is drawn up more than the other; hanging still, they are a little apart and never quite at rest.</summary>
        private void Legs(Animator body, BarSettings s, Vector3 way, Vector3 velocity, float weight, float dt)
        {
            _clock += dt; Quaternion lean = Quaternion.AngleAxis(_lean, Vector3.Cross(Vector3.up, -way)); float apart = s.twist > 0f ? _twist / s.twist * s.legsApart : 0f, sways = Mathf.Sin(_clock * 1.7f) * 2.5f;
            Vector2 Bent(float share, float loose) => new Vector2(_thighs * share + loose + sways * (loose / s.loose), _knees * share + loose * 1.8f);
            var look = new DangleLegs.Look { trail = s.legsTrail, swing = s.legsSwing, settle = s.legsSettle, toes = s.toes };
            _legs.Put(body, lean * Vector3.down, lean * way, velocity, Bent(1f + apart, s.loose), Bent(1f - apart, s.loose * 0.5f), look, weight, dt);
        }

        private static float Long(Animator body, bool right)
        {
            Transform a = body.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm), b = body.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm), c = body.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            return a == null || b == null || c == null ? 0f : Vector3.Distance(a.position, b.position) + Vector3.Distance(b.position, c.position);
        }

        /// <summary>Where a wrist belongs now.</summary>
        private static Vector3 Goal(bool right, BarMotion m, BarSettings s, float scale, float share)
        {
            float aside = (right ? 1f : -1f) * s.handsApart * scale; Vector3 under = Vector3.down * (s.wristUnder * scale); bool holds = right == m.RightHolds;
            if (m.Now == BarMotion.Stage.Flies) { Vector3 to = m.Hold(m.ToRow, m.ToBar, aside); return (holds ? Vector3.Lerp(m.Hold(m.FromRow, m.FromBar, aside), to, Mathf.SmoothStep(0f, 1f, share * 1.6f)) : to) + under; }
            Vector3 here = m.Hold(m.Row, m.Bar, aside); if (holds || !m.Goes || m.ToRow == null) return here + under;
            Vector3 from = m.FromRow != null ? m.Hold(m.FromRow, m.FromBar, aside) : here, next = m.Hold(m.ToRow, m.ToBar, aside); float k = Mathf.SmoothStep(0f, 1f, share), dip = Mathf.Sin(k * Mathf.PI);   // down past the side, and up to the next one
            return Vector3.Lerp(from, next, k) + under + (Vector3.down * 0.6f + Vector3.Cross(Vector3.up, m.Way) * (right ? 0.16f : -0.16f)) * (dip * scale);
        }

        private static int Job(bool right, BarMotion m)
        {
            bool holds = right == m.RightHolds; if (m.Now == BarMotion.Stage.Flies) return 1 + m.ToBar * 8; return holds || !m.Goes ? 2 + m.Bar * 8 : 3 + m.ToBar * 8;
        }

        /// <summary>A hand given something else to do glides there in a moment, instead of being there at once.</summary>
        private static void Arm(Animator body, bool right, Vector3 goal, int job, ref Hand hand, float weight, float dt)
        {
            Transform a = body.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm), b = body.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm), c = body.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand); if (a == null || b == null || c == null) return;
            if (!hand.known) { hand.off = Vector3.zero; hand.known = true; } else if (hand.job != job) hand.off = hand.was - goal;
            hand.job = job; hand.off *= Mathf.Exp(-22f * dt); hand.was = goal + hand.off; Quaternion was = c.rotation; LadderPose.Reach(a, b, c, Vector3.Lerp(c.position, hand.was, weight)); c.rotation = was;
        }
    }
}
