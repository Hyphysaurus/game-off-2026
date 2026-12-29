using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Climbing walls (D-0619, his "making most if not all surfaces climbable like in BOTW"). Jump straight at a wall, or push against it, and the body
    /// climbs: up, down and to the sides, over the top by itself. Jump leaps up; with the stick away it jumps off; Crouch lets go. It uses stamina while
    /// it moves; worn out, it falls. Only what is marked for it (ClimbFace, D-0633; ClimbSettings can say everything): on what is marked slick the hands scrabble and slip off.
    /// A wall met at a slant and at speed is the wall run's, which looks first. Works as LedgeGrip does: the way is worked out here, the motor only takes
    /// the body there (SetPull). The way over the top is the ledge grip's own climb. Numbers: Resources/Climb.
    /// </summary>
    [DefaultExecutionOrder(-4)]   // after the wall run and the lines (-5), before the motor moves the body
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class ClimbWall : MonoBehaviour, ITravels
    {
        public enum State { None, Climbing, Over, Slipping }
        private const float Upright = 0.35f, Chest = 0.45f;   // how far a face may lean; the chest over the middle, as a share of half the body
        private const float Far = 9f;                         // the fastest it is put back at its distance from the wall, own units a second

        private ClimbSettings _s; private LedgeSettings _ledge; private PlayerMotor _motor; private PlayerInput _input; private CharacterController _cc; private Shifter _shifter; private PlayerMoves _moves;
        private PlayerAnimation _animation; private PlayerBody _body; private PlayerStamina _stamina; private PlayerSteps _steps; private PlayerVoice _voice; private PlayerStance _stance; private Carrier _carrier; private Grapple _hook;
        private readonly OverlayClip _pose = new OverlayClip(); private readonly Dictionary<Collider, ClimbFace.Kind> _known = new Dictionary<Collider, ClimbFace.Kind>();
        private Vector3 _n, _from, _over, _to; private Vector2 _v, _leap; private RaycastHit _wall;
        private float _t, _push, _againAt, _leapTill, _pace, _went, _in; private bool _jump, _crouchWas, _slipped;

        public State Now { get; private set; }
        public bool Holding => Now != State.None;
        /// <summary>The wall's face (flat, out from it).</summary>
        public Vector3 Normal => _n;
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private Vector3 Middle => transform.TransformPoint(_cc.center);
        private Vector3 Right => Vector3.Cross(Vector3.up, -_n);   // the body faces the wall
        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : _animation != null ? _animation.Animator : null;

        private void Awake()
        {
            _s = ClimbSettings.Load(); _ledge = LedgeSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); _cc = GetComponent<CharacterController>();
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _animation); TryGetComponent(out _body); TryGetComponent(out _stamina); TryGetComponent(out _steps); TryGetComponent(out _voice); TryGetComponent(out _stance); TryGetComponent(out _carrier); TryGetComponent(out _hook);
        }

        private void OnEnable() { _input.Jump += OnJump; _motor.Warped += OnWarped; _motor.Knocked += OnKnocked; _motor.Landed += OnLanded; if (_shifter != null) _shifter.ShiftStarted += OnShift; }
        private void OnDisable() { Off(null, "switched off"); _pose.Drop(); _in = 0f; _input.Jump -= OnJump; _motor.Warped -= OnWarped; _motor.Knocked -= OnKnocked; _motor.Landed -= OnLanded; if (_shifter != null) _shifter.ShiftStarted -= OnShift; }
        private void OnJump() { if ((Now == State.Climbing || Now == State.Slipping) && Time.timeScale > 0f) _jump = true; }
        private void OnWarped(Vector3 at, Quaternion turn) => Off(null, "warped");
        private void OnKnocked(Vector3 way) => Off(null, "knocked off");
        private void OnShift(ShiftSize to) => Off(Vector3.zero, "shifts");
        private void OnLanded(float speed) => _slipped = false;

        bool ITravels.Travelling => Holding;
        Vector3 ITravels.Going => (Right * _v.x + Vector3.up * _v.y) * Scale;
        bool ITravels.Slow => true;
        /// <summary>A bright hold (D-0641): breath back, and a quick pull up.</summary>
        void ITravels.Push(TravelSettings with)
        {
            if (Now != State.Climbing) return; if (_stamina != null) _stamina.Give(with.climbStamina);
            _leap = Vector2.up * (with.climbLeap / with.climbLeapSeconds); _leapTill = Time.time + with.climbLeapSeconds; Tap();
        }

        private bool May => _s != null && _motor.isActiveAndEnabled && _cc.enabled && _input.isActiveAndEnabled && GameMode.OnFoot && Time.timeScale > 0f && (_moves == null || _moves.Free && !_moves.HandsFull) && !Grabbable.Holds(gameObject)
            && (_shifter == null || !_shifter.Shifting && (_shifter.Size == ShiftSize.Toy ? _s.toy : _s.lifeSize));

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || _s == null) return;
            if (_motor.Grounded) _slipped = false;
            _pace = 0f;
            if (Now == State.None) { _jump = false; if (May) Watch(dt); else _push = 0f; }
            else if (!May) Off(Vector3.zero, "not free");
            else if (!_motor.Pull.HasValue || _hook != null && _hook.Riding) Off(null, "taken over");   // the hook's line has it now
            else if (Now == State.Climbing) Climb(dt);
            else if (Now == State.Slipping) Slip(dt);
            else Over();
            _pose.Tick(Body, _s.clip, Now == State.Climbing || Now == State.Slipping ? 1f : 0f, _s.fade, dt, _pace);
        }

        // ---------- what it is made of ----------

        private ClimbFace.Kind Kind(RaycastHit h)
        {
            if (_known.TryGetValue(h.collider, out ClimbFace.Kind k)) return k;
            ClimbFace said = h.collider.GetComponentInParent<ClimbFace>(); bool parts = false;
            if (said != null) k = said.Is;
            else if (_s.onlyMarked) k = ClimbFace.Kind.Not;
            else { string name = SurfaceName.Of(h, out parts); k = ClimbFace.Kind.Holds; foreach (string w in _s.slick) if (w.Length > 0 && name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) { k = ClimbFace.Kind.Slick; break; } }
            if (!parts) { if (_known.Count > 400) _known.Clear(); _known[h.collider] = k; }
            return k;
        }

        private bool Feel(Vector3 from, Vector3 to, float beyond, out RaycastHit hit, out Vector3 n) => WallFeeler.Feel(transform, from, to, _cc.radius * Scale, beyond * Scale, Upright, out hit, out n);
        private Vector3 ChestAt => Middle + Vector3.up * (_cc.height * 0.5f * Chest * Scale);

        // ---------- getting on ----------

        private void Watch(float dt)
        {
            if (_motor.Pull.HasValue || _motor.HoldAt.HasValue || _motor.Glide != null || Time.time < _againAt || _input.CrouchHeld || _stamina != null && _stamina.Exhausted) { _push = 0f; return; }
            if (!Meets(out RaycastHit hit, out Vector3 n)) { _push = 0f; return; }
            ClimbFace.Kind kind = Kind(hit); if (kind == ClimbFace.Kind.Not) { _push = 0f; return; }
            if (_motor.Grounded)
            {
                _push += dt; if (kind == ClimbFace.Kind.Slick || _s.pushSeconds <= 0f || _push < _s.pushSeconds) return;   // nobody scrabbles at a wall he is standing in front of
            }
            else if (_motor.AirTime < _s.leastAir || kind == ClimbFace.Kind.Slick && _slipped) return;
            _push = 0f; _n = n; _wall = hit; _t = 0f; _went = 0f; _v = Vector2.zero; _leapTill = 0f; _jump = false; _crouchWas = _input.CrouchHeld;
            Now = kind == ClimbFace.Kind.Slick ? State.Slipping : State.Climbing; _motor.SetPull(Vector3.zero); Hold(); Hands(true); Tap();
            if (Now == State.Slipping) { _slipped = true; if (_voice != null) _voice.Slips(); Toasts.OnceFor(this, "climb-slick", _s.slickHint, ToastKind.Tip, _s.slickTitle); }
            else Toasts.OnceFor(this, "climb-keys", _s.keysHint, ToastKind.Tip, _s.keysTitle);
            Playtest.PlayLog.Tell($"climb: {(Now == State.Slipping ? "slips on" : "on")} {hit.collider.name} at {transform.position:F0}");
        }

        /// <summary>The wall he pushes at. Side-on (D-0648) up on the stick is at the wall too: the one before him, else one just behind the lane.</summary>
        private bool Meets(out RaycastHit hit, out Vector3 n)
        {
            Vector3 wish = _motor.Stick(_input.Move); float hard = wish.magnitude;
            if (hard >= 0.3f && Feel(ChestAt, wish / hard, _s.reach, out hit, out n) && -Vector3.Dot(wish / hard, n) >= _s.straight) return true;
            hit = default; n = Vector3.zero; if (_motor.StickUp(_input.Move) < 0.35f) return false;
            Vector3 ahead = _motor.FlatWish(transform.forward), behind = -_motor.Flat.Value.normal; ahead.y = 0f;
            if (ahead.sqrMagnitude > 0.01f && Feel(ChestAt, ahead.normalized, _s.reach, out hit, out n) && Kind(hit) != ClimbFace.Kind.Not) return true;
            return Feel(ChestAt, behind, _s.reach, out hit, out n) && -Vector3.Dot(behind, n) >= _s.straight;
        }

        /// <summary>Both hands are on the wall, or free again: a tool goes to its slot, the gun out of sight (as on a rope); no crouching up there.</summary>
        private void Hands(bool on)
        {
            RopeRider.Lend(gameObject, on); if (on && _carrier != null) _carrier.Stow(); if (_stance == null) return;
            if (on && _stance.Crouched) _stance.Set(false); _stance.Frozen = on;
        }

        private void Hold() { _motor.PullOwnsJump = true; _motor.PullYaw = Mathf.Atan2(-_n.x, -_n.z) * Mathf.Rad2Deg; }

        // ---------- on the wall ----------

        private void Climb(float dt)
        {
            float s = Scale; _t += dt; Vector3 wish = _motor.StickAt(_input.Move, _n); float up = Vector3.Dot(wish, -_n), across = Vector3.Dot(wish, Right); bool flat = _motor.InFlat;
            bool crouch = _input.CrouchHeld; if (crouch && !_crouchWas) { Off(Vector3.zero, "let go"); return; } _crouchWas = crouch;
            if (_stamina != null && _stamina.Exhausted) { Off(Vector3.zero, "tired"); return; }
            if (_jump) { _jump = false; if (up < -0.3f && -up > Mathf.Abs(across) || flat && (_motor.FacesDepth(_n) || Vector3.Dot(_motor.Stick(_input.Move), _n) > 0.3f)) { JumpOff(s); return; } if (Time.time >= _leapTill) Leap(up, across); }
            bool leaps = Time.time < _leapTill;
            if (leaps) _v = _leap; else _v = Vector2.MoveTowards(_v, new Vector2(across * _s.side, up * (up > 0f ? _s.up : _s.down)), _s.gathers * dt);

            // up: over the top, or no further where the wall ends or turns slick
            if (_v.y > 0f)
            {
                Vector3 hands = transform.position + Vector3.up * ((_ledge != null ? _ledge.handsHigh : 1.54f) + 0.1f) * s;
                if (!Feel(hands, -_n, _s.reach * 2f, out RaycastHit above, out _)) { if (Top(s)) return; _v.y = 0f; }
                else if (Kind(above) != ClimbFace.Kind.Holds) _v.y = 0f;
            }
            else if (_v.y < 0f && WallFeeler.Under(transform, transform.position, 0.1f * s, 0.2f * s)) { Off(Vector3.zero, "down on the ground"); return; }

            // to the side: round an inward corner, and no further than the wall goes
            if (Mathf.Abs(_v.x) > 0.01f)
            {
                Vector3 to = Right * Mathf.Sign(_v.x);
                if (Feel(Middle, to, 0.1f, out RaycastHit beside, out Vector3 bn) && Vector3.Angle(bn, _n) > 20f) { if (Kind(beside) == ClimbFace.Kind.Holds) { _n = bn; _v.x = 0f; } else _v.x = 0f; }
                else if (!Feel(Middle + to * (_cc.radius * s), -_n, _s.reach * 2f, out RaycastHit next, out _) || Kind(next) != ClimbFace.Kind.Holds) _v.x = 0f;
            }

            if (!Feel(Middle, -_n, _s.reach * 2f, out RaycastHit hit, out Vector3 n) && !Feel(ChestAt, -_n, _s.reach * 2f, out hit, out n)) { Off(Vector3.zero, "no wall"); return; }
            if (Kind(hit) != ClimbFace.Kind.Holds) { Off(Vector3.zero, "it turns slick"); return; }
            _wall = hit; _n = Vector3.RotateTowards(_n, n, 10f * dt, 0f).normalized;
            Vector3 go = Right * (_v.x * s) + Vector3.up * (_v.y * s); float fast = _v.magnitude; bool moves = fast > 0.1f;
            _motor.SetPull(go + Close(s, dt)); Hold();
            if (_stamina != null) _stamina.Use((moves ? _s.drain : _s.restDrain) * dt);
            _pace = !moves ? 0f : Mathf.Min(_s.mostPace, fast * (_s.clip != null ? _s.clip.length : 1f) / _s.clipRise) * (_v.y < -0.1f ? -1f : 1f);
            _went += fast * dt; if (_went >= _s.tapsEvery) { _went = 0f; Tap(); }
        }

        /// <summary>The speed that keeps the body just off the wall.</summary>
        private Vector3 Close(float s, float dt)
        {
            float gap = Vector3.Dot(Middle - _wall.point, _n) - _cc.radius * s - _cc.skinWidth * s - 0.02f * s; return -_n * Mathf.Clamp(gap / dt, -Far * s, Far * s);
        }

        private void Leap(float up, float across)
        {
            if (_s.leap <= 0f) return; Vector2 way = new Vector2(across, up); way = way.sqrMagnitude > 0.1f ? way.normalized : Vector2.up;
            _leap = way * (_s.leap / _s.leapSeconds); _leapTill = Time.time + _s.leapSeconds; if (_stamina != null) _stamina.Use(_s.leapCost); if (_voice != null) _voice.Strains(); Tap();
        }

        private void JumpOff(float s)
        {
            Vector3 n = _n; if (_motor.FacesDepth(n)) { n = _motor.Stick(_input.Move); n = n.sqrMagnitude > 0.05f ? n.normalized : Vector3.zero; }   // off a wall behind the lane: along the lane, or straight up
            Off(null, "jumps off", keeps: true);
            _motor.Kick(n * (_s.offOut * s) + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * _s.offHeight * s), _s.offSteer * s, _s.offDrag); if (n.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(n, Vector3.up);
        }

        // ---------- over the top ----------

        /// <summary>The hands are over the lip: if there is a top with room on it, up it goes.</summary>
        private bool Top(float s)
        {
            if (_ledge == null || _motor.FacesDepth(_n)) return false; float r = _cc.radius * s, high = _cc.height * s; Vector3 inward = Middle - _n * (r + r * 2f * _ledge.climbInShare); inward.y = transform.position.y + (_ledge.handsHigh + 0.25f) * s;
            if (!Physics.Raycast(inward, Vector3.down, out RaycastHit lip, 1f * s, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || lip.normal.y < 0.7f) return false;
            Vector3 to = lip.point + Vector3.up * (0.02f * s), bottom = to + Vector3.up * (r + 0.02f * s), top = to + Vector3.up * Mathf.Max(r + 0.03f * s, high - r);
            foreach (Collider c in Physics.OverlapCapsule(bottom, top, r * 0.9f, ~0, QueryTriggerInteraction.Ignore)) if (!c.transform.IsChildOf(transform)) return false;   // no room to stand
            _from = transform.position; _over = new Vector3(_from.x, to.y, _from.z); _to = to; _t = 0f; Now = State.Over; _motor.SetPull(Vector3.zero); Hold();
            if (_animation != null && _animation.Has(PlayerAnimation.LedgeClimb)) _animation.Play(PlayerAnimation.LedgeClimb, _ledge.climbClipSeconds > 0f ? _ledge.climbClipSeconds / Seconds : 1f);
            if (_voice != null) _voice.Strains(); return true;
        }

        private float Seconds => Mathf.Max(0.05f, _ledge.For(_shifter != null ? _shifter.Size : ShiftSize.Toy).climbSeconds);

        private void Over()
        {
            float dt = Time.deltaTime; _t += dt; float k = Mathf.Clamp01(_t / Seconds), up = Mathf.Clamp(_ledge.climbUpShare, 0.1f, 0.9f);
            Vector3 feet = k < up ? Vector3.Lerp(_from, _over, Mathf.SmoothStep(0f, 1f, k / up)) : Vector3.Lerp(_over, _to, Mathf.SmoothStep(0f, 1f, (k - up) / (1f - up)));
            _motor.SetPull(Vector3.ClampMagnitude((feet - transform.position) / dt, _ledge.maxPullSpeed * Scale)); Hold();
            if (k >= 1f) Off(Vector3.zero, "over the top");
        }

        // ---------- a slick wall ----------

        private void Slip(float dt)
        {
            float s = Scale; _t += dt; if (_jump) { JumpOff(s); return; }
            float fast = _s.slipSpeed * Mathf.Clamp01(_t / Mathf.Max(0.05f, _s.slips));
            if (_t >= _s.slips || WallFeeler.Under(transform, transform.position, 0.1f * s, 0.2f * s) || !Feel(Middle, -_n, _s.reach * 2f, out RaycastHit hit, out _)) { Off(_n * (2f * s) + Vector3.down * (fast * s), "slips off"); return; }
            _wall = hit; _motor.SetPull(Vector3.down * (fast * s) + Close(s, dt)); Hold(); _pace = _s.slipPace;
            _went += dt; if (_went >= 0.1f) { _went = 0f; Tap(); }
        }

        // ---------- off ----------

        /// <summary>The one way off: <paramref name="speed"/> to go on with; null: something else has the body, or <paramref name="keeps"/>: the caller throws it.</summary>
        private void Off(Vector3? speed, string why, bool keeps = false)
        {
            if (Now == State.None) return; bool over = Now == State.Over;
            Now = State.None; Hands(false); _jump = false; _push = 0f; _againAt = Time.time + _s.againAfter;
            if (why == "taken over") _motor.PullYaw = null; else if (_motor.Pull.HasValue && !keeps) _motor.EndPull(speed ?? Vector3.zero);
            if (over && _animation != null && _animation.Playing && _animation.On == PlayerAnimation.LedgeClimb) { if (why == "over the top") _animation.Resume(); else _animation.ResumeInto(PlayerAnimation.Air); }
            Playtest.PlayLog.Tell($"climb: {why} after {_t:F1} s at {transform.position.y:F0} up");
        }

        // ---------- what is seen and heard ----------

        private void Tap() { if (_steps != null) _steps.Tap(_wall, _s.tapLoud); }

        private void LateUpdate()
        {
            if (_s == null || _s.bodyIn == 0f) return; _in = Mathf.MoveTowards(_in, Now == State.Climbing || Now == State.Slipping ? 1f : 0f, Time.deltaTime / _s.fade); if (_in <= 0f) return;
            BodyLean.Tip(Body, transform.position, _n, 0f, -_n * (_s.bodyIn * Scale * _in * _in * (3f - 2f * _in)));
        }
    }
}
