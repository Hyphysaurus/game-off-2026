using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Puts a human body's feet on the ground (D-0614) with Unity's own IK, in the IK pass of the controller's base layer. Works on any
    /// humanoid Animator; an <see cref="IFooted"/> tells it when the body stands. Numbers: Resources/Feet.
    /// - The ground: two rays a foot, under the ankle and under the toes. The foot lies along a slope, stays flat on an edge, and
    ///   is drawn in when it would hang over one.
    /// - The hips sink so that the lower foot reaches; the other knee bends.
    /// - Standing: a foot keeps its place in the world (or on what moves under it) while the body breathes and turns above it. Once it is
    ///   too far from where the animation wants it, it takes a small step there, one foot at a time.
    /// - Walking: the stride is the animation's, laid over the ground; faded out toward a run.
    /// It runs before what poses bones in LateUpdate (arms, ropes, riding), so those keep the last word.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class FootPlant : MonoBehaviour
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private const float FlatEnough = 0.8f;    // heel to toe steeper than this (rise over length) is a step, not a slope
        private const int InTries = 3;

        private sealed class Foot
        {
            public AvatarIKGoal Goal; public Transform Ankle, Toes; public float Long, Sole;
            // the ground, own units above the body's floor
            public bool Found; public float Floor, In, Want; public Vector3 Normal = Vector3.up, Lies = Vector3.up; public Transform On;
            // its place while it stands, kept in the space of what it stands on
            public bool Held; public Transform HeldOn; public Vector3 At; public Quaternion Turn; public float Grip;
            // a step after the body, 0..1; -1: none
            public float Step = -1f; public Vector3 From; public Quaternion FromTurn;
            // this frame
            public Vector3 Home, Place; public Quaternion HomeTurn, PlaceTurn; public float Lift, Away;
        }

        private Animator _animator; private IFooted _who; private FeetSettings _s; private Foot _left, _right;
        private float _weight, _hips, _smooth, _climb, _floorWas; private bool _set, _floorKnown;

        /// <summary>For the editor's check: the seconds one Animator update stands for; 0 = the game's own time.</summary>
        internal static float CheckStep;
        /// <summary>How much of the feet is on the ground now, 0..1.</summary>
        public float Weight => _weight;

        /// <summary>The FootPlant on <paramref name="animator"/>, added if missing; null for a rig that is not human, or with the feet switched off.</summary>
        public static FootPlant On(Animator animator, IFooted who)
        {
            FeetSettings s = FeetSettings.Load(); if (s == null || animator == null || !animator.isHuman || who == null) return null;
            if (!animator.TryGetComponent(out FootPlant plant)) plant = animator.gameObject.AddComponent<FootPlant>();
            plant._who = who; plant._s = s; plant._animator = animator; plant._left = plant.Make(true); plant._right = plant.Make(false);
            return plant;
        }

        /// <summary>The height of the ground under a foot, while the feet are on it.</summary>
        public bool Ground(bool left, out float y)
        {
            Foot f = left ? _left : _right; y = 0f; if (_weight < 0.5f || f == null || !f.Found) return false;
            y = transform.position.y + f.Floor * _who.Size; return true;
        }

        private Foot Make(bool left)
        {
            var f = new Foot
            {
                Goal = left ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot,
                Ankle = _animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot),
                Toes = _animator.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes),
            };
            if (f.Ankle == null) return null;
            // heel to the ball of the foot; a rig without toes gets a share of its shin
            float size = Mathf.Max(1e-4f, _who.Size);
            f.Long = (f.Toes != null ? Vector3.Distance(f.Ankle.position, f.Toes.position) : 0.4f * Vector3.Distance(f.Ankle.position, f.Ankle.parent.position)) / size;
            f.Sole = left ? _animator.leftFeetBottomHeight : _animator.rightFeetBottomHeight;
            return f;
        }

        private void OnDisable() { _weight = 0f; Loose(); }

        private void Loose()
        {
            _hips = 0f; _smooth = 0f; _climb = 0f; _floorKnown = false;
            Loose(_left); Loose(_right);
        }

        private static void Loose(Foot f) { if (f == null) return; f.Held = false; f.Grip = 0f; f.Step = -1f; f.Floor = 0f; f.In = 0f; f.Lies = Vector3.up; }

        private void OnAnimatorIK(int layer)
        {
            if (layer != 0 || _who == null || _left == null || _right == null) return;
            float dt = CheckStep > 0f ? CheckStep : Time.deltaTime, size = Mathf.Max(1e-4f, _who.Size), pace = _who.Pace;
            float want = _who.OnItsFeet && !FarAway(size) ? 1f - Mathf.InverseLerp(_s.fullUpTo, _s.noneFrom, pace) : 0f;
            _weight = Mathf.MoveTowards(_weight, want, dt / Mathf.Max(0.01f, want > _weight ? _s.comesIn : _s.goesOut));
            if (_weight <= 0f)
            {
                if (_set) { Give(_left, 0f); Give(_right, 0f); _set = false; Loose(); }
                return;
            }
            _set = true;
            float floor = transform.position.y; bool stands = pace < _s.still;
            StepUp(floor, size, pace, stands, dt);

            Read(_left, floor, size); Read(_right, floor, size);
            Stand(stands, dt, size);
            Find(_left, stands, floor, size, dt); Find(_right, stands, floor, size, dt);

            // the hips go down with the lower foot; a foot with nothing under it has no say
            float low = _left.Found && _right.Found ? Mathf.Min(_left.Want, _right.Want) : _left.Found ? _left.Want : _right.Found ? _right.Want : 0f;
            _hips = Ease(_hips, Mathf.Clamp(low - _smooth, stands ? -_s.hipsSink : -_s.hipsSinkWalking, _s.hipsRise), _s.hipsFollow, dt);
            _animator.bodyPosition += Vector3.up * ((_smooth + _hips) * size * _weight);

            Put(_left, size); Put(_right, size);
        }

        private bool FarAway(float size)
        {
            Camera view = GameView.Current; float far = _s.farAway * size;
            return view != null && (view.transform.position - transform.position).sqrMagnitude > far * far;
        }

        private static float Ease(float now, float to, float seconds, float dt) => Mathf.Lerp(now, to, 1f - Mathf.Exp(-dt / Mathf.Max(1e-3f, seconds)));

        /// <summary>The capsule goes up and down a stair in one frame. The feet were on the ground before it, and ease from there. The hips go by
        /// the way the stairs climb: a floor evened out in height and in speed, so on a long flight they neither jerk nor lag behind.</summary>
        private void StepUp(float floor, float size, float pace, bool stands, float dt)
        {
            float rose = _floorKnown ? (floor - _floorWas) / size : 0f; _floorWas = floor; _floorKnown = true;
            if (Mathf.Abs(rose) > _s.reachUp + _s.reachDown) { _smooth = 0f; _climb = 0f; return; }   // put somewhere else
            if (stands || _s.stairsEven <= 0f) { _smooth = Ease(_smooth, 0f, _s.hipsFollow, dt); _climb = 0f; }
            else if (dt > 0f)
            {
                float keep = Mathf.Exp(-dt / _s.stairsEven), at = _smooth - rose + _climb * dt;   // where the evened floor would be, above the real one
                _smooth = Mathf.Clamp(at * keep * keep, -_s.hipsSink, _s.hipsRise); _climb -= at * (1f - keep) * (1f - keep) / dt;
            }
            if (stands || Mathf.Abs(rose) <= pace * dt * 1.3f + 0.02f) return;
            _left.Floor -= rose; _right.Floor -= rose;
        }

        /// <summary>Where the animation wants the foot.</summary>
        private void Read(Foot f, float floor, float size)
        {
            f.Home = _animator.GetIKPosition(f.Goal); f.HomeTurn = _animator.GetIKRotation(f.Goal);
            f.Lift = (f.Home.y - floor) / size - f.Sole;
            f.Place = f.Home; f.PlaceTurn = f.HomeTurn;
        }

        // ---------- standing ----------

        private void Stand(bool stands, float dt, float size)
        {
            Keep(_left, stands, dt, size); Keep(_right, stands, dt, size);
            if (!stands || _left.Step >= 0f || _right.Step >= 0f) return;
            Foot f = _left.Away >= _right.Away ? _left : _right;   // the one worse off goes first, the other waits for it to land
            if (f.Held && f.Away >= 1f) { f.Step = 0f; f.From = f.Place; f.FromTurn = f.PlaceTurn; }
        }

        private void Keep(Foot f, bool stands, float dt, float size)
        {
            f.Away = 0f;
            if (!stands) { f.Held = false; f.Step = -1f; }
            else if (!f.Held) { if (f.Grip <= 0f || Off(f, size) > _s.lost) { f.Grip = 0f; Hold(f, f.Home, f.HomeTurn); } f.Held = true; }
            f.Grip = Mathf.MoveTowards(f.Grip, stands ? 1f : 0f, dt / (stands ? _s.comesIn : _s.goesOut));
            if (f.Grip <= 0f) return;

            if (f.Step >= 0f)
            {
                f.Step += dt / Mathf.Max(0.02f, _s.stepSeconds);
                float k = Mathf.SmoothStep(0f, 1f, f.Step);
                f.Place = Vector3.Lerp(f.From, f.Home, k); f.PlaceTurn = Quaternion.Slerp(f.FromTurn, f.HomeTurn, k);
                f.Lift += Mathf.Sin(Mathf.Clamp01(f.Step) * Mathf.PI) * _s.stepLift;
                Hold(f, f.Place, f.PlaceTurn);
                if (f.Step >= 1f) f.Step = -1f;
                return;
            }
            float off = Off(f, size);
            if (off > _s.lost) { Hold(f, f.Home, f.HomeTurn); off = 0f; }
            Held(f, out Vector3 at, out Quaternion turn);
            f.Away = Mathf.Max(off / Mathf.Max(0.01f, _s.stepsAt), Vector3.Angle(Flat(turn), Flat(f.HomeTurn)) / _s.turnsAt);
            at.y = f.Home.y;
            f.Place = Vector3.Lerp(f.Home, at, f.Grip); f.PlaceTurn = Quaternion.Slerp(f.HomeTurn, turn, f.Grip);
        }

        private static float Off(Foot f, float size) { Held(f, out Vector3 at, out _); Vector3 d = f.Home - at; d.y = 0f; return d.magnitude / size; }

        private static Vector3 Flat(Quaternion turn) { Vector3 v = turn * Vector3.forward; v.y = 0f; return v; }

        /// <summary>Remembers the foot's place on what it stands on, so a lift or a turning top takes it along.</summary>
        private static void Hold(Foot f, Vector3 at, Quaternion turn)
        {
            f.HeldOn = f.On; Transform on = f.HeldOn;
            f.At = on != null ? Quaternion.Inverse(on.rotation) * (at - on.position) : at; f.Turn = on != null ? Quaternion.Inverse(on.rotation) * turn : turn;
        }

        private static void Held(Foot f, out Vector3 at, out Quaternion turn)
        {
            Transform on = f.HeldOn; at = on != null ? on.position + on.rotation * f.At : f.At; turn = on != null ? on.rotation * f.Turn : f.Turn;
        }

        // ---------- the ground ----------

        private void Find(Foot f, bool stands, float floor, float size, float dt)
        {
            Vector3 ahead = Flat(f.PlaceTurn); ahead = ahead.sqrMagnitude > 1e-6f ? ahead.normalized : transform.forward;
            float top = floor + _s.reachUp * size; float drawn = 0f;
            Vector3 middle = transform.position - f.Place; middle.y = 0f;
            bool heel = Ray(f.Place, top, size, out RaycastHit h), toe = Ray(f.Place + ahead * (f.Long * size), top, size, out RaycastHit t);
            if (stands && !heel && !toe)   // over an edge: the foot is drawn in under the body, to where the ground still is
                for (int i = 1; i <= InTries && !heel; i++) { drawn = _s.drawsIn * i / InTries; heel = Ray(f.Place + middle * drawn, top, size, out h); if (!heel) drawn = 0f; }
            f.Found = heel || toe; float want = 0f; Vector3 lies = Vector3.up; Transform on = null;
            if (heel && toe)
            {
                float rise = (t.point.y - h.point.y) / (f.Long * size);
                bool onToes = rise > FlatEnough;   // the toes are over the next stair: the foot comes down on that one
                on = onToes ? t.transform : h.transform; want = onToes ? t.point.y : h.point.y;
                if (Mathf.Abs(rise) <= FlatEnough) lies = Level(h.normal, t.normal, ahead, rise);
            }
            else if (heel) { on = h.transform; want = h.point.y; }
            else if (toe) { on = t.transform; want = t.point.y; }
            f.On = on; f.Want = f.Found ? (want - floor) / size : 0f; f.Normal = lies;
            f.Floor = Ease(f.Floor, f.Want, f.Want > f.Floor ? _s.settlesUp : _s.settlesDown, dt);
            f.Floor = Mathf.Max(f.Floor, f.Want - Mathf.Max(0f, f.Lift));   // eased, but never into the ground: a foot already lifted has that much time
            f.Lies = Vector3.Slerp(f.Lies, f.Normal, 1f - Mathf.Exp(-dt / Mathf.Max(1e-3f, _s.settlesDown))).normalized;
            f.In = Ease(f.In, drawn, _s.settlesDown, dt);
            f.Place += middle * f.In;
        }

        /// <summary>The way the ground lies under a whole foot: along it from heel and toe, across it from the ground's own slant. Too steep: flat.</summary>
        private Vector3 Level(Vector3 heel, Vector3 toe, Vector3 ahead, float rise)
        {
            Vector3 slant = heel.y > 0.5f && toe.y > 0.5f ? heel + toe : heel.y > 0.5f ? heel : toe.y > 0.5f ? toe : Vector3.up;
            Vector3 along = (ahead + Vector3.up * rise).normalized, side = Vector3.Cross(Vector3.up, ahead);
            side = Vector3.ProjectOnPlane(side, slant.normalized).normalized;
            Vector3 up = Vector3.Cross(along, side).normalized; if (up.y < 0f) up = -up;
            float tilt = Vector3.Angle(Vector3.up, up);
            return tilt <= _s.mostTilt ? up : Vector3.Slerp(Vector3.up, up, _s.mostTilt / tilt);
        }

        private bool Ray(Vector3 at, float top, float size, out RaycastHit hit)
        {
            at.y = top; int n = Physics.RaycastNonAlloc(at, Vector3.down, Hits, (_s.reachUp + _s.reachDown) * size, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), best = Nearest(n);
            hit = best >= 0 ? Hits[best] : default; return best >= 0;
        }

        private int Nearest(int n)
        {
            int best = -1; Transform root = _who.Root;
            for (int i = 0; i < n; i++) if ((best < 0 || Hits[i].distance < Hits[best].distance) && (root == null || !Hits[i].transform.IsChildOf(root))) best = i;
            return best;
        }

        // ---------- the pose ----------

        private void Put(Foot f, float size)
        {
            // over tilted ground the ankle is a little higher, for the sole to lie on it
            float y = transform.position.y + (f.Floor + f.Sole / Mathf.Max(0.5f, f.Lies.y) + f.Lift) * size;
            _animator.SetIKPosition(f.Goal, new Vector3(f.Place.x, y, f.Place.z));
            _animator.SetIKRotation(f.Goal, Quaternion.FromToRotation(Vector3.up, f.Lies) * f.PlaceTurn);
            Give(f, _weight);
        }

        private void Give(Foot f, float weight) { _animator.SetIKPositionWeight(f.Goal, weight); _animator.SetIKRotationWeight(f.Goal, weight); }
    }
}
