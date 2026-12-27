using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The player's side of a HandLine (D-0581): down a zipline by its handle, up and down a rope ladder, at either size. It works as RopeRider
    /// does: the way is worked out here, the motor only takes the body there (SetPull), so the capsule still stops on walls and no landing on a
    /// line counts as a fall. A hit lets go (so a crow on the wire means the parachute). The pose is the rope's: the hang, RopeBody's lean and
    /// legs, the carry pose for the hands. On a ladder with rungs (D-0620) it is LadderPose's instead, and the ledge's climb over the top. Put on the player the first time a line is taken (no prefab change).
    /// </summary>
    [DefaultExecutionOrder(-5)]   // with the rope: after the moves have said whether the body is free, before the motor moves it
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class LineRider : MonoBehaviour, ICarryHands, IHangs
    {
        private const float MaxStep = 1f / 60f, Settle = 0.24f, Never = float.NegativeInfinity;
        private static readonly Vector3 OnBar = new Vector3(0f, 1.66f, 0.12f), OnRung = new Vector3(0f, 1.42f, 0.36f);

        private PlayerMotor _motor; private PlayerInput _input; private CharacterController _cc; private Shifter _shifter; private PlayerMoves _moves; private PlayerStance _stance;
        private PlayerAnimation _animation; private PlayerBody _body; private Carrier _carrier; private Glider _glider; private RopeRider _ropes; private RopeSettings _s; private CarryPose _pose;
        private bool _jump, _posed, _fromTop; private float _pace, _lean, _leanSpeed, _yaw, _since = Never, _offAt = Never, _stuck, _widen; private Vector3 _from, _expected, _was;

        private readonly OverlayClip _climb = new OverlayClip(); private LedgeSettings _ledge; private Vector3[] _rungs; private LadderPose.Steps _steps;
        private bool _onRungs, _over; private float _overT, _overFrom, _overSeconds, _still, _climbed, _foot;

        /// <summary>True on a ladder whose rungs the body climbs (the rope's own lean and legs stay off).</summary>
        public bool OnRungs => Riding && _onRungs;
        /// <summary>True while on a line.</summary>
        public bool Riding { get; private set; }
        public HandLine Current { get; private set; }
        /// <summary>How far along it, world units.</summary>
        public float At { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Vector3 Line { get; private set; } = Vector3.down;
        public Vector3 Push { get; private set; }
        public bool Climbing => Riding && !Current.IsZip && Mathf.Abs(_pace) > 0.15f * Scale;
        public bool Sliding => false;
        public Vector3 HandPoint => transform.TransformPoint(Hand);
        /// <summary>Degrees the view widens by now (ShoulderCamera).</summary>
        public float ViewWiden => _widen;
        /// <summary>Degrees it leans out now, to its right.</summary>
        public float Lean => _lean;
        private Vector3 Hand => Current != null && Current.IsZip ? OnBar : OnRung;
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private bool Parked => !_motor.isActiveAndEnabled || !_cc.enabled;

        /// <summary>On foot, both hands free, no other line pulling, room to stand up.</summary>
        public bool Ready => !Riding && !Parked && _input.isActiveAndEnabled && GameMode.OnFoot && Time.timeScale > 0f && (_shifter == null || !_shifter.Shifting) && (_moves == null || _moves.Free && !_moves.HandsFull)
            && !Grabbable.Holds(gameObject) && !_motor.Pull.HasValue && (_stance == null || !_stance.Crouched || _stance.StandFits());

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); _cc = GetComponent<CharacterController>(); _s = RopeSettings.Load(); _ledge = LedgeSettings.Load();
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _stance); TryGetComponent(out _animation); TryGetComponent(out _body); TryGetComponent(out _carrier); TryGetComponent(out _glider); TryGetComponent(out _ropes);
        }

        private void OnEnable() { _input.Jump += OnJump; _motor.Warped += OnWarped; _motor.Knocked += OnKnocked; if (_shifter != null) _shifter.ShiftStarted += OnShift; }
        private void OnDisable() { Off(null, false); _climb.Drop(); _input.Jump -= OnJump; _motor.Warped -= OnWarped; _motor.Knocked -= OnKnocked; if (_shifter != null) _shifter.ShiftStarted -= OnShift; }
        private void OnDestroy() { if (_pose != null) _pose.Remove(this); }
        private void OnJump() { if (Riding && Time.timeScale > 0f) _jump = true; }
        private void OnWarped(Vector3 at, Quaternion turn) => Off(null, false);
        private void OnShift(ShiftSize size) => Off(Velocity, false);
        private void OnKnocked(Vector3 way) { if (Riding) { Playtest.PlayLog.Tell("line: knocked off " + Current.name); Off(Vector3.zero, false); } }
        internal void LineGone() => Off(null, false);

        /// <summary>E at a line. False if it may not be taken now.</summary>
        internal bool Take(HandLine line)
        {
            if (line == null || !Ready) return false;
            if (_stance != null) { if (_stance.Crouched) _stance.Set(false); _stance.Frozen = true; }
            if (_glider != null && _glider.Gliding) _glider.FoldNow("line");
            if (_carrier != null) _carrier.Stow();
            Current = line; Riding = true; RopeRider.Lend(gameObject, true);
            _fromTop = !line.IsZip && (transform.position - line.Point(line.Length)).sqrMagnitude < (transform.position - line.Point(0f)).sqrMagnitude;
            At = _fromTop ? line.Length : 0f; _pace = _lean = _leanSpeed = _stuck = 0f; _jump = false; _since = Time.time; _from = _expected = transform.position; _was = HandPoint; Velocity = Vector3.zero;
            Vector3 ahead = Flat(line.IsZip ? line.Ahead(0f) : line.Point(line.Length) - line.Point(0f)); _yaw = ahead.sqrMagnitude > 1e-4f ? Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg : transform.eulerAngles.y;
            _motor.SetPull(Vector3.zero); _motor.PullYaw = _yaw; _motor.PullOwnsJump = true;
            Animator body = _body != null && _body.Animator != null ? _body.Animator : GetComponentInChildren<Animator>();
            CarryPose pose = CarryPose.On(body); if (pose != _pose && _pose != null) _pose.Remove(this); _pose = pose; if (_pose != null) _pose.Add(this);
            _onRungs = !line.IsZip && _s.ladderClip != null && body != null && body.isHuman && line.Rungs.Length > 1; _over = false; _still = 1f;
            if (_onRungs) { _rungs = line.Rungs; _foot = line.Point(0f).y; _steps = LadderPose.StepsOf(_rungs, _foot, Scale, _s.ladderRound, _s.ladderReach); }
            _posed = _animation != null && _animation.Has(PlayerAnimation.RopeHang); if (_posed) _animation.Play(PlayerAnimation.RopeHang, 1f);
            Playtest.PlayLog.Tell("line: takes hold of " + line.name);
            return true;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            _widen = Mathf.Lerp(_widen, Riding && Current.IsZip ? Current.Widens * Mathf.Clamp01(_pace / Mathf.Max(0.1f, Current.Speed * Scale)) : 0f, 1f - Mathf.Exp(-3f * dt));
            Ride(dt);
            Pose(dt);
        }

        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : _animation != null ? _animation.Animator : null;

        /// <summary>The climb clip over whatever plays, at the place the height says.</summary>
        private void Pose(float dt)
        {
            if (_s.ladderClip == null) return; bool on = OnRungs && !_over;
            if (on) { _climbed = At; _still = Mathf.MoveTowards(_still, Mathf.Abs(_pace) > 0.05f * Scale ? 0f : 1f, dt / 0.18f); }
            _climb.Tick(Body, _s.ladderClip, on ? 1f : 0f, _s.ladderFade, dt, 0f, _steps.At(_climbed) * _s.ladderClip.length);
        }

        private void Ride(float dt)
        {
            if (!Riding) return;
            if (Parked || Current == null || !Current.isActiveAndEnabled) { Off(null, false); return; }
            if (!_motor.Pull.HasValue) { Off(Velocity, false, true); return; }
            if (!GameMode.OnFoot || _moves != null && !_moves.Free) { Off(Velocity, false); return; }
            if (_carrier != null && _carrier.Held != null) _carrier.Stow();
            if (_jump) { _jump = false; Playtest.PlayLog.Tell("line: jumps off " + Current.name + $" at {At:F0} of {Current.Length:F0}"); Off(Velocity + Vector3.up * (_s.releaseLift * Scale), false); return; }
            if (Current.IsZip) Zip(dt); else Climb(dt);
            if (_stance != null) { _stance.Frozen = true; if (_stance.Crouched && _stance.StandFits()) _stance.Set(false); }
        }

        private void Zip(float dt)
        {
            HandLine l = Current; float s = Scale, top = l.Speed * s, since = Time.time - _since, left = l.End - At;
            bool brake = _input.CrouchHeld; float most = top * (brake ? l.Braked : 1f); if (left < l.Brakes) most = Mathf.Min(most, Mathf.Lerp(top * 0.1f, top, left / Mathf.Max(0.1f, l.Brakes)));
            if (since > Settle) _pace = Mathf.MoveTowards(_pace, most, top / l.Gathers * (_pace > most ? 3f : 1f) * dt);
            At = Mathf.Min(l.End, At + _pace * dt);
            Vector3 wire = l.Point(At), ahead = l.Ahead(At), flat = Flat(ahead).normalized, side = Vector3.Cross(Vector3.up, flat);
            // the lean: a pendulum the stick pushes to a side
            Vector3 stick = _motor.Stick(_input.Move); Push = Vector3.ClampMagnitude(Flat(stick), 1f); float push = Mathf.Clamp(Vector3.Dot(stick, side), -1f, 1f), g = _motor.OwnGravity * _s.gravityShare, long_ = l.Strap + 0.9f;
            for (float t = dt; t > 0f; t -= MaxStep)
            {
                float h = Mathf.Min(t, MaxStep), a = _lean * Mathf.Deg2Rad, pull = g * Mathf.Tan(l.MostLean * Mathf.Deg2Rad) * 0.92f;
                _leanSpeed += ((push * pull * Mathf.Cos(a) - g * Mathf.Sin(a)) / long_ - _leanSpeed * 2.6f) * h; _lean += _leanSpeed * Mathf.Rad2Deg * h;
                if (Mathf.Abs(_lean) > l.MostLean) { _lean = Mathf.Sign(_lean) * l.MostLean; _leanSpeed = 0f; }
            }
            float trail = 0.22f * _pace / Mathf.Max(0.1f, top);   // the wind: the body trails a little behind the handle
            Line = (Vector3.down * Mathf.Cos(_lean * Mathf.Deg2Rad) + side * Mathf.Sin(_lean * Mathf.Deg2Rad) - flat * trail).normalized;
            _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg + _lean * 0.35f, 240f * dt);
            Go(wire + Line * (l.Strap * s), since, dt);
            if (Riding && left < 0.05f && since > 1f) { Playtest.PlayLog.Tell("line: the end of " + l.name); Off(flat * (1.6f * s), true); }
        }

        private void Climb(float dt)
        {
            if (_over) { Over(dt); return; }
            HandLine l = Current; float s = Scale, since = Time.time - _since, y = _input.Move.y; if (Mathf.Abs(y) < 0.2f) y = 0f;
            if (_fromTop && At > l.Length * 0.85f) y = -Mathf.Abs(y);   // taken from above: whatever is pushed goes down
            _pace = Mathf.MoveTowards(_pace, y * l.Speed * s * (y < 0f ? 1.35f : 1f), l.Speed * s * 6f * dt); if (since < Settle) _pace = 0f;
            float was = At; At = Mathf.Clamp(At + _pace * dt, 0f, l.Length); if (At < l.Length * 0.8f) _fromTop = false;
            if (_onRungs && !_fromTop && y > 0f && since > Settle && At >= l.Rise - _ledge.handsHigh * s && _animation != null && _animation.Has(PlayerAnimation.LedgeClimb))
            {
                _over = true; _overT = 0f; _overFrom = At; _overSeconds = Mathf.Max(0.05f, _ledge.For(_shifter != null ? _shifter.Size : ShiftSize.Toy).climbSeconds);
                _animation.Play(PlayerAnimation.LedgeClimb, _ledge.climbClipSeconds > 0f ? _ledge.climbClipSeconds / _overSeconds : 1f);
            }
            Line = Vector3.down; Push = Vector3.zero; Go(l.Point(At) + Quaternion.Euler(0f, _yaw, 0f) * (Hand * s), since, dt);
            if (Riding && !_fromTop && At >= l.Length - 0.01f && y > 0f && since > Settle) Off(Vector3.zero, true);
            else if (Riding && At <= 0.01f && y < 0f && since > Settle) Off(Vector3.zero, true);
        }

        /// <summary>The hands are at the edge: up over it and in, as from a ledge.</summary>
        private void Over(float dt)
        {
            HandLine l = Current; _overT += dt; float k = Mathf.Clamp01(_overT / _overSeconds), up = Mathf.Clamp(_ledge.climbUpShare, 0.1f, 0.9f);
            At = k < up ? Mathf.Lerp(_overFrom, l.Rise, Mathf.SmoothStep(0f, 1f, k / up)) : Mathf.Lerp(l.Rise, l.Length, Mathf.SmoothStep(0f, 1f, (k - up) / (1f - up)));
            _pace = 0f; Go(l.Point(At) + Quaternion.Euler(0f, _yaw, 0f) * (Hand * Scale), Time.time - _since, dt);
            if (Riding && k >= 1f) Off(Vector3.zero, true);
        }

        /// <summary>The hands go there, the body under them; the motor takes it along this frame.</summary>
        private void Go(Vector3 hands, float since, float dt)
        {
            float s = Scale; Vector3 feet = hands - Quaternion.Euler(0f, _yaw, 0f) * (Hand * s);
            if (since < Settle) feet = Vector3.Lerp(_from, feet, Mathf.SmoothStep(0f, 1f, since / Settle));
            Velocity = (hands - _was) / dt; _was = hands; if (since < Settle) Velocity = Vector3.zero;
            // something in the way: for a moment it is pushed past, then it lets go
            if (since > Settle && (transform.position - _expected).sqrMagnitude > 2.2f * s * (2.2f * s)) { _stuck += dt; if (_stuck > 0.45f) { Playtest.PlayLog.Tell("line: caught on something at " + transform.position.ToString("F0")); Off(Velocity * 0.2f, false); return; } } else _stuck = 0f;
            Vector3 pull = Vector3.ClampMagnitude((feet - transform.position) / dt, 110f * s);
            _expected = transform.position + pull * dt; _motor.SetPull(pull); _motor.PullYaw = _yaw; _motor.PullOwnsJump = true;
        }

        /// <summary>The one way off: <paramref name="speed"/> to leave with (null: none, it was taken off), and what the ride took is given back.</summary>
        private void Off(Vector3? speed, bool atEnd, bool taken = false)
        {
            if (!Riding) return;
            HandLine line = Current; Riding = false; Current = null; _jump = false; _offAt = Time.time; RopeRider.Lend(gameObject, false);
            if (!taken && _motor.Pull.HasValue) { if (speed.HasValue && !atEnd) _motor.Fling(speed.Value, _s.flingSteer, _s.flingDrag); else _motor.EndPull(speed ?? Vector3.zero); }
            if (line != null) line.Left(atEnd);
            if (_posed && _animation != null && _animation.Playing && (_moves == null || _moves.Free)) { if (_over && atEnd) _animation.Resume(); else _animation.ResumeInto(PlayerAnimation.Air); }
            _posed = _over = false; _pace = 0f; Push = Vector3.zero;
        }

        // ---------- the hands (CarryPose asks) ----------

        public float CarryWeight { get { if (!isActiveAndEnabled || _s == null || _onRungs) return 0f; float f = Mathf.Max(0.01f, _s.handsFade), k = Mathf.Clamp01(Riding ? (Time.time - _since) / f : 1f - (Time.time - _offAt) / f); return k * k * (3f - 2f * k); } }

        private bool _bar;
        public bool CarryGoals(out HandGoal right, out HandGoal left)
        {
            right = left = default; if (!Riding && Time.time - _offAt >= _s.handsFade) return false; if (Riding) _bar = Current.IsZip;
            float s = Scale; Vector3 at = transform.TransformPoint(_bar ? OnBar : OnRung), across = transform.right, ahead = transform.forward, up = -Line;
            float climbs = Climbing ? 0.16f * Mathf.Cos(Time.time * _s.climbHandsRate * Mathf.PI) : 0f, wide = _bar ? 0.2f : 0.17f;
            right = new HandGoal { palm = at + across * (wide * s) + up * (climbs * s), fingers = up, normal = ahead };
            left = new HandGoal { palm = at - across * (wide * s) - up * (climbs * s), fingers = up, normal = ahead };
            return true;
        }

        private void LateUpdate()
        {
            float w = CarryWeight;
            if (_onRungs && _climb.Weight > 0f)
            {
                float k = _climb.Weight; k = k * k * (3f - 2f * k);
                if (OnRungs && !_over) { LadderPose.Put(Body, _rungs, _steps, _foot, transform.position, Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward, Mathf.Min(_climbed, Current.Rise), Scale, _s.ladderHipsOut, _still, k); w = k; }
            }
            if (_ropes != null && w > 0f) _ropes.CloseFists(w);
        }
    }
}
