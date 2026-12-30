using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The body on a trellis, on top of its clips: each hand holds a real crossing of the laths until the body has gone on far enough, then it swings to the
    /// next, one at a time. On a wall the feet do the same; under a roof the legs dangle (DangleLegs). After the Animator, once a frame.
    /// </summary>
    public sealed class TrellisPose
    {
        private struct Limb { public Vector2Int on; public float aside; public Vector3 from; public float t; public bool known, swings; public float there; }
        private float _balance;
        private bool _rightNext;

        private readonly DangleLegs _legs = new DangleLegs(); private Limb _rightHand, _leftHand, _rightFoot, _leftFoot; private Vector3 _give; private float _clock, _draw, _on;

        /// <summary>Hands put on a crossing so far (a sound each).</summary>
        public int Grips { get; private set; }
        /// <summary>For a check: how far the worse of the holding hands was from its crossing in the last picture, world units.</summary>
        public float Miss { get; private set; }

        public void Begin() { _rightHand = _leftHand = _rightFoot = _leftFoot = default; _give = Vector3.zero; _clock = _balance = _draw = _on = 0f; _rightNext = true; Grips = 0; _legs.Begin(); }

        /// <param name="holds">It holds the lattice. False: it has let go, and this only fades.</param>
        public void Put(Animator body, TrellisMotion m, TrellisSettings s, float scale, bool holds, float weight, float dt)
        {
            Miss = 0f; if (body == null || !body.isHuman || !body.isActiveAndEnabled || weight <= 0f || m.On == null) return; Transform hips = body.GetBoneTransform(HumanBodyBones.Hips); if (hips == null) return;
            float roof = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.7f, m.Roof)), pace = Mathf.Clamp01(m.Speed.magnitude / (s.moves.fast * scale)); Vector3 n = m.Out, ahead = body.transform.forward, wall = Vector3.ProjectOnPlane(-n, Vector3.up);
            hips.position += wall * (s.bodyIn * scale * weight); _draw = Mathf.MoveTowards(_draw, m.Speed.magnitude > 0.3f * scale ? 1f : 0f, dt * 5f); _on = Mathf.MoveTowards(_on, holds ? 1f : 0f, dt / 0.1f);

            // where the hands belong: beside the middle, a little ahead of the way it goes
            Vector3 right = Vector3.ProjectOnPlane(body.transform.right, n).normalized;
            // On the way in the body can still face sideways. Keep the hands on their own sides.
            right = Vector3.Slerp(m.On.Across, right, roof).normalized;
            Vector3 lead = m.Going.normalized * (s.stride * 0.22f * scale * Mathf.Clamp01(pace * 2f));
            Vector2 side = Flat(m, right) * (s.handsApart * scale), on = Flat(m, lead), at = new Vector2(m.Along + s.handsUp * scale * (1f - roof), m.Aside);
            
            if (holds) { Pair(m, s, scale, at + on + side, at + on - side, pace, dt, ref _rightHand, ref _leftHand, true); }
            bool r = Where(m, s, scale, _rightHand, s.wrist, out Vector3 rightAt), l = Where(m, s, scale, _leftHand, s.wrist, out Vector3 leftAt); float hands = weight * _on;

            // the body gives way a little, so that the arm that holds reaches
            Vector3 give = Vector3.zero; if (r && !_rightHand.swings) give += Over(body, true, rightAt); if (l && !_leftHand.swings) give += Over(body, false, leftAt);
            // Shift over the supporting arm without dragging the pelvis after every missed rung.
            float support = _rightHand.swings ? -1f : _leftHand.swings ? 1f : 0f;
            _balance = Mathf.Lerp(_balance, support, 1f - Mathf.Exp(-12f * dt));
            _give = Vector3.Lerp(_give, holds ? Vector3.ClampMagnitude(give, 0.18f * scale) : Vector3.zero, 1f - Mathf.Exp(-16f * dt));
            hips.position += (_give + right * (_balance * 0.065f * scale * (1f - roof))) * weight;

            // the legs: dangling, and on a wall each foot on a crossing where there is one
            float dangles = roof;
            if (holds)
            {
                Vector2 low = new Vector2(m.Along - s.feetBelow * scale, m.Aside), apart = new Vector2(0f, s.feetApart * scale);
                Pair(m, s, scale, low + on + apart, low + on - apart, pace, dt, ref _rightFoot, ref _leftFoot, false); if (!_rightFoot.known && !_leftFoot.known) dangles = 1f;
            }
            _clock += dt; float sways = Mathf.Sin(_clock * 1.7f) * 2.5f, apart_ = -0.26f * _balance; Vector2 bent = Vector2.Lerp(s.legsStill, s.legs, _draw);
            var look = new DangleLegs.Look { trail = s.legsTrail, swing = s.legsSwing, settle = s.legsSettle, toes = s.toes }; _legs.Put(body, Vector3.down, ahead, m.Going, bent * (1f + apart_) + Vector2.one * sways, bent * (1f - apart_) - Vector2.one * sways, look, weight * dangles, dt);
            Foot(body, m, s, scale, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, ref _rightFoot, holds, weight * (1f - roof), dt); Foot(body, m, s, scale, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, ref _leftFoot, holds, weight * (1f - roof), dt);

            if (r) Arm(body, true, rightAt, hands); if (l) Arm(body, false, leftAt, hands);
            float walls = weight * _on * (1f - roof); if (walls > 0f)   // elbows down, knees to the wall: a climber, not a spider
            {
                Vector3 up = m.On.On(m.Along).normalized, across = Vector3.ProjectOnPlane(body.transform.right, n).normalized;
                if (r) Points(body, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, -up + across * s.elbowsOut + n * 0.3f, walls); if (l) Points(body, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, -up - across * s.elbowsOut + n * 0.3f, walls);
                if (_rightFoot.known) Points(body, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, -n + up * 0.4f + across * s.kneesOut, walls * _rightFoot.there); if (_leftFoot.known) Points(body, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, -n + up * 0.4f - across * s.kneesOut, walls * _leftFoot.there);
            }
            if (holds) { if (r && !_rightHand.swings) Miss = Mathf.Max(Miss, Off(body, HumanBodyBones.RightHand, rightAt)); if (l && !_leftHand.swings) Miss = Mathf.Max(Miss, Off(body, HumanBodyBones.LeftHand, leftAt)); }
        }

        /// <summary>Turns a limb about the line from its root to its end, so that its joint points this way. The end stays where it is.</summary>
        private static void Points(Animator body, HumanBodyBones root, HumanBodyBones joint, HumanBodyBones end, Vector3 way, float weight)
        {
            Transform a = body.GetBoneTransform(root), b = body.GetBoneTransform(joint), c = body.GetBoneTransform(end); if (a == null || b == null || c == null) return; Vector3 line = (c.position - a.position).normalized;
            Vector3 now = Vector3.ProjectOnPlane(b.position - a.position, line), want = Vector3.ProjectOnPlane(way, line); if (now.sqrMagnitude < 1e-8f || want.sqrMagnitude < 1e-6f) return;
            Quaternion was = c.rotation; a.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(now, want, line) * weight, line) * a.rotation; c.rotation = was;
        }

        private static float Off(Animator body, HumanBodyBones bone, Vector3 at) { Transform t = body.GetBoneTransform(bone); return t != null ? Vector3.Distance(t.position, at) : 0f; }

        /// <summary>A way in the world, as along and aside.</summary>
        private static Vector2 Flat(TrellisMotion m, Vector3 way) => new Vector2(Vector3.Dot(way, m.On.On(m.Along)), Vector3.Dot(way, m.On.Across));

        /// <summary>Two limbs that take turns: the one farther from where it belongs goes, when the other holds.</summary>
        private void Pair(TrellisMotion m, TrellisSettings s, float scale, Vector2 rightHome, Vector2 leftHome, float pace, float dt, ref Limb right, ref Limb left, bool hands)
        {
            float step = s.stride * scale * (m.Speed.magnitude < 0.3f * scale ? 0.5f : 1f);   // at rest he gathers himself
            float seconds = Mathf.Min(Mathf.Lerp(s.swing.x, s.swing.y, pace),
                1.45f * step / Mathf.Max(0.01f, m.Speed.magnitude));
            Runs(ref right, seconds, dt, hands);
            Runs(ref left, seconds, dt, hands);
            if (!right.known) Goes(m, s, scale, rightHome, 0f, ref right, left, hands);
            if (!left.known) Goes(m, s, scale, leftHome, 0f, ref left, right, hands);
            float a = Late(m, right, rightHome), b = Late(m, left, leftHome);
            if (!hands && !right.swings && !left.swings && (_rightHand.swings || _leftHand.swings))
            {
                // Start the diagonal together, even when the feet are between rows.
                if (_leftHand.swings && _leftHand.t == 0f && a > step * 0.55f)
                    Goes(m, s, scale, rightHome, seconds, ref right, left, false);
                if (_rightHand.swings && _rightHand.t == 0f && b > step * 0.55f)
                    Goes(m, s, scale, leftHome, seconds, ref left, right, false);
            }
            else if (!right.swings && !left.swings)
            {
                // Lead with the opposite foot. Let the farther limb take priority at a turn or a hole.
                bool first = hands ? _rightNext : !_rightNext;
                if (Mathf.Abs(a - b) > step * 1.4f) first = a > b;
                for (int i = 0; i < 2; i++, first = !first)
                {
                    if (first && a > step) Goes(m, s, scale, rightHome, seconds, ref right, left, hands);
                    if (!first && b > step) Goes(m, s, scale, leftHome, seconds, ref left, right, hands);
                    if (!right.swings && !left.swings) continue;
                    if (hands) _rightNext = !first;
                    break;
                }
            }
            if (!right.swings && a > step * 2.7f) right.known = false;
            if (!left.swings && b > step * 2.7f) left.known = false;
        }

        private void Runs(ref Limb limb, float seconds, float dt, bool hand) { if (!limb.swings) return; limb.t += dt / Mathf.Max(0.02f, seconds); if (limb.t < 1f) return; limb.swings = false; limb.t = 1f; if (hand) Grips++; }

        private static float Late(TrellisMotion m, in Limb limb, Vector2 home) => !limb.known ? 0f : (new Vector2(limb.on.x * m.On.CellAlong, limb.aside) - home).magnitude;

        /// <summary>Along the lath, not only where two cross: as near to its own side as the lattice lets it.</summary>
        private static float Beside(TrellisMotion m, Vector2Int on, float home) { float at = on.y * m.On.CellAside - m.On.Wide * 0.5f; return at + Mathf.Clamp(home - at, -0.5f * m.On.CellAside, 0.5f * m.On.CellAside); }

        private static void Goes(TrellisMotion m, TrellisSettings s, float scale, Vector2 home, float seconds, ref Limb limb, in Limb other, bool hand)
        {
            home += Vector2.ClampMagnitude(m.Speed * seconds, s.stride * 1.4f * scale);
            if (!m.On.Nearest(home.x, home.y, other.known ? other.on : new Vector2Int(-99, -99), out Vector2Int to)) return;
            var was = limb; limb.on = to; limb.aside = Beside(m, to, home.y); if (Late(m, limb.known ? limb : new Limb { on = to, aside = limb.aside, known = true }, home) > s.stride * scale * 1.8f) { limb = was; return; }
            if (was.known && was.on.x == to.x && Mathf.Abs(was.aside - limb.aside) < 0.08f * scale) { limb = was; return; } bool had = was.known; limb.from = had ? Hold(m, was, hand ? s.wrist * scale : s.ankle * scale) : Vector3.zero; limb.known = true; limb.swings = had; limb.t = had ? 0f : 1f;
        }

        private static Vector3 Hold(TrellisMotion m, in Limb limb, float off) => m.On.CrossingAt(limb.on.x, limb.on.y) + m.On.Across * (limb.aside - (limb.on.y * m.On.CellAside - m.On.Wide * 0.5f)) + m.On.Out(limb.on.x * m.On.CellAlong) * off;

        /// <summary>Where a wrist or an ankle is to be now.</summary>
        private static bool Where(TrellisMotion m, TrellisSettings s, float scale, in Limb limb, float off, out Vector3 at)
        {
            at = default; if (!limb.known) return false; at = Hold(m, limb, off * scale); if (!limb.swings) return true;
            float k = Mathf.SmoothStep(0f, 1f, limb.t);
            float lift = Mathf.Min(s.lifts * scale, Vector3.Distance(limb.from, at) * 0.16f);
            at = Vector3.Lerp(limb.from, at, k) + m.Out * (Mathf.Sin(k * Mathf.PI) * lift);
            return true;
        }

        private static Vector3 Over(Animator body, bool right, Vector3 at)
        {
            Transform a = body.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm), b = body.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm), c = body.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand); if (a == null || b == null || c == null) return Vector3.zero;
            Vector3 to = at - a.position; float over = to.magnitude - (Vector3.Distance(a.position, b.position) + Vector3.Distance(b.position, c.position)) * 0.985f; return over > 0f ? to.normalized * over : Vector3.zero;
        }

        private static void Arm(Animator body, bool right, Vector3 at, float weight)
        {
            Transform a = body.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm), b = body.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm), c = body.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand); if (a == null || b == null || c == null) return;
            Quaternion was = c.rotation; LadderPose.Reach(a, b, c, Vector3.Lerp(c.position, at, weight)); c.rotation = was;
        }

        private static void Foot(Animator body, TrellisMotion m, TrellisSettings s, float scale, HumanBodyBones thigh, HumanBodyBones shin, HumanBodyBones foot, ref Limb limb, bool holds, float weight, float dt)
        {
            limb.there = Mathf.MoveTowards(limb.there, holds && limb.known ? 1f : 0f, dt / 0.12f); weight *= limb.there; if (weight <= 0f || !Where(m, s, scale, limb, s.ankle, out Vector3 at)) return;
            Transform a = body.GetBoneTransform(thigh), b = body.GetBoneTransform(shin), c = body.GetBoneTransform(foot); if (a == null || b == null || c == null) return; Quaternion was = c.rotation; LadderPose.Reach(a, b, c, Vector3.Lerp(c.position, at, weight)); c.rotation = was;
        }
    }
}
