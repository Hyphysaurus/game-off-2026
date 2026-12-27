using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0349, his "polish the feel and visuals of hanging on the ropes, the body of the character remains pretty limp when
    /// on each rope". The hang clip is one still pose and the body stayed upright as the rope swung, so it read as a stiff
    /// doll. This puts the swing into the body, on top of whatever clip plays (so a pose made later in Animation Workbench
    /// still gets it):
    /// - The lean (before the animator, in Update): the body tips to lie along the rope's angle, on a spring, so it lags
    ///   behind as the rope turns and swings a little past at each end. It turns about the hands, so they stay on the rope
    ///   and the arms' reach (the carry pose's IK, which runs in the animator) pins them there.
    /// - The legs (after the animator, in LateUpdate; the legs never move the hands): they trail behind the swing, swing
    ///   forward with the knees up when the stick pushes where the body faces (the pump, as on a playground swing), kick
    ///   up from the speed a grab comes in with, dangle slowly while hanging still, step knee over knee while climbing
    ///   and hang straight, feet together, while sliding.
    /// The hands go hand over hand while climbing and come together while sliding (RopeRider.CarryGoals).
    /// After a ride the lean eases back upright and the body's own place is given back exactly. Added by RopeRider (no
    /// prefab change); this PC's player only (another player's copy has its RopeRider off). Numbers on Resources/Rope >
    /// The body on the rope.
    /// </summary>
    [DefaultExecutionOrder(5)]   // after the motor (0) has moved the player this frame, before the animator poses it
    public sealed class RopeBody : MonoBehaviour
    {
        private IHangs _rider;             // what holds the body now, or held it last
        private RopeRider _ropes;
        private Grapple _hook;             // D-0572: the grappling hook's line
        private LineRider _line;           // D-0581: a zipline (a ladder with rungs poses itself, D-0620)
        private PlayerBody _body;
        private Glider _glider;
        private RopeSettings _s;
        private Transform _model;
        private Quaternion _restRot;
        private Vector3 _restPos;
        private bool _active, _wasRiding;
        private Vector3 _lean, _leanVel;   // rotation vector (axis * degrees) of the lean, and its speed
        private float _legs, _legsVel;     // the legs' swing about the body's right axis, degrees (+ = back)
        private float _knees;
        private float _rest = 1f;          // 1 = upright and given back
        private Transform _hipL, _hipR, _kneeL, _kneeR;
        private Animator _boned;
        private PlayerAnimation _animation; private float _swing, _hard, _own = 1f;   // D-0590: where the body is in the hook's swing, how hard it swings, how much of the legs is made here
        private static readonly int SwingAt = Animator.StringToHash("SwingAt"), SwingHard = Animator.StringToHash("SwingHard");

        private bool _swung;

        // Flight can still be easing out when a new ride takes over the model.
        internal bool PosingRide => isActiveAndEnabled && _active && _wasRiding;

        private void Awake()
        {
            _ropes = GetComponent<RopeRider>(); _rider = _ropes;
            TryGetComponent(out _body); TryGetComponent(out _animation);
            _s = RopeSettings.Load();
        }

        private void Start() => TryGetComponent(out _glider);   // the Shifter adds it in its Awake

        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : GetComponentInChildren<Animator>();

        private void Update()
        {
            if (_hook == null) TryGetComponent(out _hook);   // the Shifter adds it in its Awake
            if (_line == null) TryGetComponent(out _line);   // put on by the first line that is taken
            if (_rider == null || !_rider.Riding) _rider = _hook != null && _hook.Riding ? _hook : _line != null && _line.Riding && !_line.OnRungs ? _line : (IHangs)_ropes;
            if (_rider == null || !_rider.isActiveAndEnabled) { Release(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool riding = _rider.Riding;
            Animator body = Body;
            if (body == null) return;

            if (riding && !_active)
            {
                _model = body.transform;
                PlayerBody.Upright(_body, _model, out _restRot, out _restPos);   // never as found: the plane may still be banked (D-0586)
                _active = true;
                _lean = _leanVel = Vector3.zero;
                _legs = _legsVel = 0f; _knees = 0f;
            }
            if (!_active) return;
            if (_model != body.transform) { Release(); return; }   // the body was swapped mid-ride
            if (!riding && _glider != null && _glider.Gliding) { Release(); return; }

            // the grab: the speed coming in throws the legs forward (they swing up and back down)
            if (riding && !_wasRiding)
            {
                float into = Vector3.Dot(_rider.Velocity, transform.forward);
                _legsVel -= into * _s.grabKick;
            }
            _wasRiding = riding;

            // the lean chases the rope's angle (upright once off it)
            Vector3 target = Vector3.zero;
            if (riding)
            {
                Quaternion along = Quaternion.FromToRotation(Vector3.up, -_rider.Line);
                along.ToAngleAxis(out float deg, out Vector3 axis);
                if (deg > 180f) deg -= 360f;
                if (axis.sqrMagnitude > 1e-6f && Mathf.Abs(deg) > 1e-3f)
                    target = axis.normalized * Mathf.Clamp(deg * _s.bodyFollow, -_s.bodyMostLean, _s.bodyMostLean);
            }
            _leanVel += (target - _lean) * (_s.bodyStiffness * dt) - _leanVel * Mathf.Min(1f, _s.bodyDamping * dt);
            _lean += _leanVel * dt;
            if (_lean.magnitude > _s.bodyMostLean) _lean = _lean.normalized * _s.bodyMostLean;

            // the legs: they trail the lean's turn, pump with the stick, dangle at rest
            float turnRate = Vector3.Dot(_leanVel, transform.right);                 // degrees a second the body pitches
            float pump = riding ? Mathf.Max(0f, Vector3.Dot(_rider.Push, transform.forward)) : 0f;
            float wantLegs = Mathf.Clamp(-turnRate * _s.legTrail, -_s.legMost, _s.legMost) - pump * _s.legPump;
            if (riding && !_rider.Climbing && !_rider.Sliding) wantLegs += Mathf.Sin(Time.time * 1.7f) * _s.legDangle;
            if (riding && _rider.Sliding) wantLegs = 0f;
            _legsVel += (wantLegs - _legs) * (90f * dt) - _legsVel * Mathf.Min(1f, 9f * dt);
            _legs = Mathf.Clamp(_legs + _legsVel * dt, -_s.legMost, _s.legMost);
            float wantKnees = riding && !_rider.Sliding ? pump * _s.kneePump + Mathf.Max(0f, -_legs) * 0.6f : 0f;
            _knees = Mathf.Lerp(_knees, wantKnees, 1f - Mathf.Exp(-12f * dt));

            // D-0590: on the hook's line the clip has the swing in it (HookSwing): behind the hook the legs trail out, under it they
            // tuck, ahead of it they are kicked up. Where the toy is says which, and the legs are always a little late.
            bool swings = _hook != null && ReferenceEquals(_rider, _hook) && _animation != null && _animation.On == PlayerAnimation.HookSwing;
            _own = swings ? 0.3f : Mathf.MoveTowards(_own, 1f, dt * 4f);
            if (swings && riding)
            {
                float s = _hook.Scale, ahead = Vector3.Dot(_rider.Line, transform.forward), pace = Vector3.Dot(_rider.Velocity, transform.forward) / s;
                float at = Mathf.Clamp(ahead * 1.3f - pace / 48f, -1f, 1f), hard = Mathf.Clamp01(Mathf.Max(_rider.Velocity.magnitude / (s * 9f), Mathf.Abs(ahead) * 2f));
                bool first = !_swung; _swung = true;
                _swing = first ? at : Mathf.Lerp(_swing, at, 1f - Mathf.Exp(-10f * dt)); _hard = first ? hard : Mathf.Lerp(_hard, hard, 1f - Mathf.Exp(-7f * dt));
                body.SetFloat(SwingAt, 0.5f + 0.5f * _swing); body.SetFloat(SwingHard, _hard);
            }
            else _swung = false;

            _rest = riding ? 0f : Mathf.MoveTowards(_rest, 1f, dt * 3f);
            if (!riding && _rest >= 1f && _lean.magnitude < 0.5f) { Release(); return; }

            // turn the body about the hands: they stay on the rope
            Transform parent = _model.parent;
            Quaternion restWorld = parent != null ? parent.rotation * _restRot : _restRot;
            Vector3 restAt = parent != null ? parent.TransformPoint(_restPos) : _restPos;
            float mag = _lean.magnitude;
            Quaternion tilt = mag > 1e-4f ? Quaternion.AngleAxis(mag, _lean / mag) : Quaternion.identity;
            Vector3 pivot = _rider.HandPoint;
            _model.SetPositionAndRotation(pivot + tilt * (restAt - pivot), tilt * restWorld);
        }

        private void LateUpdate()
        {
            if (!_active || _model == null) return;
            Animator body = Body;
            if (body == null || !body.isHuman) return;
            if (_boned != body)
            {
                _boned = body;
                _hipL = body.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                _hipR = body.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                _kneeL = body.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                _kneeR = body.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            }
            float w = 1f - _rest;
            if (w <= 0f || _hipL == null || _hipR == null) return;
            Vector3 right = _model.right;
            // climbing: knee over knee, in step with the hands
            float climb = _rider.Riding && _rider.Climbing ? Mathf.Sin(Time.time * _s.climbHandsRate * Mathf.PI) * _s.climbKnee : 0f;
            float l = (_legs * _own - Mathf.Max(0f, climb)) * w, r = (_legs * _own - Mathf.Max(0f, -climb)) * w;
            // a touch apart in time, so the two legs never move as one block
            r += Mathf.Sin(Time.time * 2.3f) * 2f * w;
            _hipL.rotation = Quaternion.AngleAxis(l, right) * _hipL.rotation;
            _hipR.rotation = Quaternion.AngleAxis(r, right) * _hipR.rotation;
            float kl = (_knees * _own + Mathf.Max(0f, climb) * 1.4f) * w, kr = (_knees * _own + Mathf.Max(0f, -climb) * 1.4f) * w;
            if (_kneeL != null) _kneeL.rotation = Quaternion.AngleAxis(kl, right) * _kneeL.rotation;
            if (_kneeR != null) _kneeR.rotation = Quaternion.AngleAxis(kr, right) * _kneeR.rotation;
        }

        /// <summary>The body's own place given back, exactly as it was before the ride.</summary>
        private void Release()
        {
            if (_active && _model != null) { _model.localRotation = _restRot; _model.localPosition = _restPos; }
            _active = false; _wasRiding = false; _rest = 1f;
            _lean = _leanVel = Vector3.zero; _legs = _legsVel = _knees = 0f;
        }

        private void OnDisable() => Release();
    }
}
