using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Climbing on a trellis (his "other type of monkey bars", D-0629): jump at it, or push against its foot, and the hands close on it. It goes any way the
    /// stick points, up the wall, round the bend and on under the roof without letting go; holes are climbed round. Sprint is faster. Jump leaps: along the
    /// lattice on a wall, off it with the stick away, and off under a roof. At the upper end of a wall, pushing on takes him over the top if there is one to
    /// stand on (D-0646). Crouch lets go. The way is worked out by TrellisMotion, and as with the bars the
    /// motor only takes the body there (SetPull). Numbers, clips, sounds: Resources/Trellis.
    /// </summary>
    [DefaultExecutionOrder(-6)]   // before the wall run and the lines (-5): a lattice is climbed, not run along
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class TrellisClimber : MonoBehaviour
    {
        private TrellisSettings _s; private PlayerMotor _motor; private PlayerInput _input; private CharacterController _cc; private Shifter _shifter; private PlayerMoves _moves; private PlayerAnimation _animation; private PlayerBody _body;
        private PlayerStamina _stamina; private PlayerStance _stance; private Carrier _carrier; private RopeRider _ropes; private Grapple _hook; private TrellisMotion _way; private Trellis _on;
        private readonly OverlayClip _climbs = new OverlayClip(), _hangs = new OverlayClip(); private readonly TrellisPose _pose = new TrellisPose(); private AudioSource _ear;
        private Vector3 _late, _was, _expected; private float _againAt, _push, _stuck, _since, _went, _yaw; private bool _jump, _crouchWas, _downWas, _dropped, _dips; private int _grips;
        private LedgeSettings _ledge; private bool _over; private float _overT; private Vector3 _overFrom, _overUp, _overTo;

        /// <summary>It holds a trellis now.</summary>
        public bool Holding => _on != null;
        public TrellisMotion Way => _way;
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : _animation != null ? _animation.Animator : null;

        private void Awake()
        {
            _s = TrellisSettings.Load(); _ledge = LedgeSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); _cc = GetComponent<CharacterController>(); if (_s != null) _way = new TrellisMotion(_s.moves);
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _animation); TryGetComponent(out _body); TryGetComponent(out _stamina); TryGetComponent(out _stance); TryGetComponent(out _carrier); TryGetComponent(out _ropes); TryGetComponent(out _hook);
        }

        private void OnEnable() { _was = transform.position; _input.Jump += OnJump; _motor.Warped += OnWarped; _motor.Knocked += OnKnocked; if (_shifter != null) _shifter.ShiftStarted += OnShift; }
        private void OnDisable() { Off(null, "switched off"); _climbs.Drop(); _hangs.Drop(); _input.Jump -= OnJump; _motor.Warped -= OnWarped; _motor.Knocked -= OnKnocked; if (_shifter != null) _shifter.ShiftStarted -= OnShift; }
        private void OnJump() { if (Holding && Time.timeScale > 0f) _jump = true; }
        private void OnWarped(Vector3 at, Quaternion turn) { Off(null, "warped"); _was = at; }
        private void OnKnocked(Vector3 way) => Off(Vector3.zero, "knocked off");
        private void OnShift(ShiftSize to) => Off(Vector3.zero, "shifts");

        private bool May => _s != null && _motor.isActiveAndEnabled && _cc.enabled && _input.isActiveAndEnabled && GameMode.OnFoot && Time.timeScale > 0f && (_moves == null || _moves.Free && !_moves.HandsFull) && !Grabbable.Holds(gameObject)
            && (_shifter == null || !_shifter.Shifting && (_shifter.Size == ShiftSize.Toy ? _s.toy : _s.lifeSize));

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || _s == null) return; if (!_input.CrouchHeld) _dropped = false;
            if (!Holding) { _jump = false; if (May) Look(dt); else _push = 0f; _was = transform.position; }
            else if (!_on.isActiveAndEnabled || _on.Shape != _way.On) Off(Vector3.zero, "the trellis is gone");
            else if (!May) Off(Vector3.zero, "not free");
            else if (!_motor.Pull.HasValue || _hook != null && _hook.Riding) Off(null, "taken over");   // the hook's line has it now
            else if (_over) Over(dt);
            else Climb(dt);
            float pace = _way.On == null || !Holding ? 0f : _s.pace * Mathf.Clamp01(_way.Speed.magnitude / (_s.moves.speed * Scale)) * (_way.Speed.x < -0.1f ? -1f : 1f);
            _climbs.Tick(Body, _s.climbs, Holding && !_over && !_way.Hangs ? 1f : 0f, _s.fade, dt, pace); _hangs.Tick(Body, _s.hangs, Holding && _way.Hangs ? 1f : 0f, _s.fade, dt);
        }

        // ---------- taking hold ----------

        private void Look(float dt)
        {
            Vector3 now = transform.position, from = (now - _was).sqrMagnitude > 9f * Scale * Scale ? now : _was;
            if (_motor.Pull.HasValue || _motor.HoldAt.HasValue || _motor.Glide != null || _dropped || _input.CrouchHeld || Time.time < _againAt || _stamina != null && _stamina.Exhausted) { _push = 0f; return; }
            bool ground = _motor.Grounded; if (!ground && _motor.AirTime < 0.08f) return; float s = Scale, reach = _s.reach * s, best = float.MaxValue, along = 0f, aside = 0f; Trellis to = null; _way.Scale = s;
            foreach (Trellis t in Trellis.All)
            {
                if (t.Shape == null) continue; Bounds box = t.Box; box.Expand(2f * (_s.moves.hang * s + reach)); if (!box.Contains(now)) continue;
                int steps = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, now) / (0.4f * s)), 1, 4);   // as fast as it flies, no lattice is jumped over
                for (int k = 1; k <= steps; k++) if (_way.Nearest(t.Shape, Vector3.Lerp(from, now, k / (float)steps), out float a, out float u, out float far) && far < reach && far < best) { best = far; to = t; along = a; aside = u; }
            }
            if (to == null) { _push = 0f; return; }
            Vector3 n = to.Shape.Out(along); bool roof = -n.y > 0.7f; n.y = 0f;
            if (!roof)
            {
                if (Vector3.Dot(_motor.StickAt(_input.Move, n), -n.normalized) < 0.3f) { _push = 0f; return; }   // passing by, or on the way off it
                if (ground) { _push += dt; if (_push < _s.pushSeconds) return; }
            }
            else if (ground) return;
            On(to, along, aside);
        }

        private void On(Trellis to, float along, float aside)
        {
            Vector3 came = _motor.Velocity; if (_motor.Grounded && came.y < 0f) came.y = 0f;   // what holds him to the floor is no climbing down: he was off again at once (D-0655)
            _on = to; _way.Take(to.Shape, along, aside, came); _late = transform.position - _motor.OnLane(_way.Feet(to.Shape, along, aside)); _downWas = _motor.StickUp(_input.Move) < 0f; _pose.Begin(); _grips = 0; _push = _stuck = _went = 0f; _since = Time.time; _yaw = transform.eulerAngles.y;
            _jump = false; _crouchWas = _input.CrouchHeld; _expected = transform.position; _motor.SetPull(Vector3.zero); _motor.PullOwnsJump = true; Hands(true); Say(_s.grabs, _s.grabsLoud); Toasts.OnceFor(this, "trellis", _s.keysHint, ToastKind.Tip, _s.keysTitle);
            Playtest.PlayLog.Tell($"trellis: on {to.name}, {along:F0} of {to.Shape.Length:F0} along, {(_way.Hangs ? "under the roof" : "on the wall")}, speed {came.magnitude:F0}");
        }

        /// <summary>Both hands are on the laths: the gun and what is carried are put away.</summary>
        private void Hands(bool on)
        {
            RopeRider.Lend(gameObject, on); if (on && _carrier != null) _carrier.Stow(); if (_stance == null) return; if (on && _stance.Crouched) _stance.Set(false); _stance.Frozen = on;
        }

        private void View(bool under)
        {
            if (_dips == under) return; _dips = under; ShoulderCamera view = PlayerSlot.RigFor(_input); if (view != null) view.Dip(under && _s.viewPitch < 70f ? _s.viewPitch : (float?)null);
        }

        // ---------- on it ----------

        private void Climb(float dt)
        {
            float s = Scale; _way.Scale = s; bool crouch = _input.CrouchHeld; if (crouch && !_crouchWas) { _dropped = true; Off(Vector3.zero, "let go"); return; } _crouchWas = crouch;
            if (_stamina != null && _stamina.Exhausted) { Off(Vector3.zero, "tired"); return; }
            bool down = _motor.StickUp(_input.Move) < 0f; if (down && !_downWas && _way.Hangs) { _dropped = true; Off(Vector3.zero, "let go"); return; } _downWas = down;   // side-on, down lets go of a roof
            Vector3 wish = _way.Hangs ? _motor.Stick(_input.Move) : _motor.StickAt(_input.Move, _way.Out); if (_jump) { _jump = false; if (Leaps(wish, s)) return; }
            _way.Step(_input.Move, wish, _input.Run, dt); if (!_way.Hangs && (_way.Wants.x > 0.5f || _way.Surges) && _way.Along > _way.On.Length - (_s.moves.edge + 0.15f) * s && Top(s)) return; View(_way.Hangs); float fast = _way.Speed.magnitude; _went += fast * dt; if (_stamina != null && fast > 0.3f * s) _stamina.Use(_s.drain * dt);
            Vector3 n = _way.Out; if (!_way.Hangs && _way.Speed.x < 0f && WallFeeler.Under(transform, transform.position, 0.1f * s, 0.2f * s)) { Off(Vector3.zero, "down on the ground"); return; }

            // something in the way: for a moment it is pushed past, then he lets go
            if ((transform.position - _expected).sqrMagnitude > 0.36f * s * s) { _stuck += dt; if (_stuck > 0.3f) { Off(Vector3.zero, "ran into something"); return; } } else _stuck = 0f;
            _late *= Mathf.Exp(-_s.settles * dt); Vector3 feet = _motor.OnLane(_way.Feet(_way.On, _way.Along, _way.Aside) + _late), pull = Vector3.ClampMagnitude((feet - transform.position) / dt, 30f * s); _expected = transform.position + pull * dt; _motor.SetPull(pull); _motor.PullOwnsJump = true;

            // at a wall it faces it; under a roof it turns to where it goes
            Vector3 face = _way.Hangs ? _way.Going : -n; face.y = 0f; if (!_way.Hangs || fast > 0.8f * s) if (face.sqrMagnitude > 1e-4f) _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, _s.turns * (_way.Hangs ? 1f : 2f) * dt); _motor.PullYaw = _yaw;
        }

        // ---------- over the top ----------

        /// <summary>He is at the upper end of a wall: if there is a top just behind it with room on it, up he goes.</summary>
        private bool Top(float s)
        {
            Vector3 n = _way.Out; if (_ledge == null || Mathf.Abs(n.y) > 0.3f || _motor.FacesDepth(n)) return false; n.y = 0f; n.Normalize(); float r = _cc.radius * s, high = _cc.height * s;
            for (float into = _s.moves.off * s + r; into < _s.moves.off * s + r + 1.2f * s; into += 0.2f * s)
            {
                Vector3 from = transform.position - n * into + Vector3.up * ((_s.moves.handsHigh + 0.9f) * s);
                if (!Physics.Raycast(from, Vector3.down, out RaycastHit lip, 1.7f * s, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || lip.normal.y < 0.7f || lip.collider.transform == _on.transform) continue;
                Vector3 to = lip.point + Vector3.up * (0.02f * s), bottom = to + Vector3.up * (r + 0.02f * s), top = to + Vector3.up * Mathf.Max(r + 0.03f * s, high - r); bool room = true;
                foreach (Collider c in Physics.OverlapCapsule(bottom, top, r * 0.9f, ~0, QueryTriggerInteraction.Ignore)) if (!c.transform.IsChildOf(transform) && c.transform != _on.transform) { room = false; break; }
                if (!room) continue;
                _over = true; _overT = 0f; _overFrom = transform.position; _overUp = new Vector3(_overFrom.x, to.y + 0.03f * s, _overFrom.z); _overTo = to; _motor.SetPull(Vector3.zero); _motor.PullOwnsJump = true;
                if (_animation != null && _animation.Has(PlayerAnimation.LedgeClimb)) _animation.Play(PlayerAnimation.LedgeClimb, _ledge.climbClipSeconds > 0f ? _ledge.climbClipSeconds / Seconds : 1f); return true;
            }
            return false;
        }

        private float Seconds => Mathf.Max(0.05f, _ledge.For(_shifter != null ? _shifter.Size : ShiftSize.Toy).climbSeconds);

        private void Over(float dt)
        {
            _overT += dt; float k = Mathf.Clamp01(_overT / Seconds), up = Mathf.Clamp(_ledge.climbUpShare, 0.1f, 0.9f);
            Vector3 feet = k < up ? Vector3.Lerp(_overFrom, _overUp, Mathf.SmoothStep(0f, 1f, k / up)) : Vector3.Lerp(_overUp, _overTo, Mathf.SmoothStep(0f, 1f, (k - up) / (1f - up)));
            _motor.SetPull(Vector3.ClampMagnitude((feet - transform.position) / dt, _ledge.maxPullSpeed * Scale)); _motor.PullOwnsJump = true; _motor.PullYaw = _yaw; if (k >= 1f) Off(Vector3.zero, "over the top");
        }

        /// <summary>True: it is off.</summary>
        private bool Leaps(Vector3 wish, float s)
        {
            Vector3 n = _way.Out; n.y = 0f; if (_stamina != null) _stamina.Use(_s.leapCost); Say(_s.leaps, _s.leapsLoud);
            if (!_way.Hangs)
            {
                n.Normalize(); Vector3 lane = _motor.Stick(_input.Move);
                if (_motor.FacesDepth(n))   // a trellis behind the lane: Jump leaves it, along the lane or straight up
                {
                    Vector3 to = lane.sqrMagnitude > 0.05f ? lane.normalized : Vector3.zero; Fly(to * (_s.offOut * s) + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * _s.offHeight * s), to, "jumps off", s); return true;
                }
                if (Vector3.Dot(_motor.InFlat ? lane : wish, n) < 0.3f) { if (!_way.Surges) _way.Surge(_s.leap, _s.leapSeconds); return false; }
                Fly(n * (_s.offOut * s) + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * _s.offHeight * s), n, "jumps off", s); return true;
            }
            Vector3 way = wish.sqrMagnitude > 0.09f ? wish.normalized : transform.forward; Fly(way * Mathf.Max(_s.roofOut * s, _way.Speed.magnitude) + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * _s.roofHeight * s), way, "leaps off", s); return true;
        }

        private void Fly(Vector3 speed, Vector3 face, string why, float s) { Off(null, why, keeps: true); _motor.Kick(speed, _s.steer * s, 0f); _motor.KeepAirJump(_s.planeWaits); if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face, Vector3.up); }

        /// <summary>The one way off: <paramref name="speed"/> to go on with; null: something else has the body, or <paramref name="keeps"/>: the caller throws it.</summary>
        private void Off(Vector3? speed, string why, bool keeps = false)
        {
            if (!Holding) return; bool over = _over; _over = false; _on = null; _jump = false; _push = 0f; _againAt = Time.time + _s.againAfter; _was = transform.position; Hands(false); View(false); _motor.KeepAirJump(_s.planeWaits);
            if (_motor.Pull.HasValue && !keeps && why != "taken over") _motor.EndPull(speed ?? Vector3.zero); if (why == "taken over") _motor.PullYaw = null;
            if (over && _animation != null && _animation.Playing && _animation.On == PlayerAnimation.LedgeClimb) { if (why == "over the top") _animation.Resume(); else _animation.ResumeInto(PlayerAnimation.Air); }
            Playtest.PlayLog.Tell($"trellis: {why} after {Time.time - _since:F1} s, went {_went / Scale:F0}, {(_way.Hangs ? "under the roof" : "on the wall")}");
        }

        // ---------- what is seen and heard ----------

        private void LateUpdate()
        {
            if (_s == null || _way.On == null) return; float w = Mathf.Max(_climbs.Weight, _hangs.Weight); if (Holding && !_over) w = Mathf.Max(w, Mathf.Clamp01((Time.time - _since) / _s.fade)); if (w <= 0f) return; w = w * w * (3f - 2f * w);
            _pose.Put(Body, _way, _s, Scale, Holding && !_over, w, Time.deltaTime); if (Holding && !_over && _ropes != null) _ropes.CloseFists(w); if (_pose.Grips != _grips) { _grips = _pose.Grips; if (Holding) Say(_s.hands, _s.handsLoud); }
        }

        private void Say(AudioClip[] any, float loud)
        {
            if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c == null) return;
            if (_ear == null) { _ear = gameObject.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; } _ear.pitch = Random.Range(0.95f, 1.08f); _ear.PlayOneShot(c, loud);
        }
    }
}
