using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The monkey bars (his "monkey bar style brachiation", D-0625): jump at a bar of a MonkeyBars row and the hands close on it, with the speed there was.
    /// Holding forward goes hand over hand; Jump at the front of a swing throws you to the bar that is lit up, farther on, and with no bar there you leap off;
    /// Crouch lets go. The way is worked out by BarMotion, and as with LineRider the motor only takes the body there (SetPull). The body hangs by one clip laid
    /// over the Animator (OverlayClip), with BarPose on top. Numbers, sounds: Resources/Bars.
    /// </summary>
    [DefaultExecutionOrder(-5)]   // with the lines: before the motor moves the body
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class BarSwinger : MonoBehaviour
    {
        private BarSettings _s; private PlayerMotor _motor; private PlayerInput _input; private CharacterController _cc; private Shifter _shifter; private PlayerMoves _moves; private PlayerAnimation _animation; private PlayerBody _body;
        private PlayerStamina _stamina; private PlayerStance _stance; private Carrier _carrier; private RopeRider _ropes; private Grapple _hook; private BarMotion _way;
        private readonly OverlayClip _hang = new OverlayClip(); private readonly BarPose _pose = new BarPose(); private AudioSource _ear; private Mesh _stick;
        private MonkeyBars _left, _lit; private float _leftAt = -100f, _stuck, _swell; private bool _jump, _crouchWas, _thrown, _flew, _dropped; private int _litBar, _bars, _throws, _timed; private float _since; private Vector3 _expected, _hands;

        /// <summary>On the bars now, or on the way from one to another.</summary>
        public bool Riding => _way != null && _way.Now != BarMotion.Stage.Off;
        public BarMotion Way => _way;
        public int Rides { get; private set; }
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : _animation != null ? _animation.Animator : null;

        private void Awake()
        {
            _s = BarSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); _cc = GetComponent<CharacterController>(); if (_s != null) _way = new BarMotion(_s, _motor.Gravity / Scale);
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _animation); TryGetComponent(out _body); TryGetComponent(out _stamina); TryGetComponent(out _stance); TryGetComponent(out _carrier); TryGetComponent(out _ropes); TryGetComponent(out _hook);
        }

        private void OnEnable() { _input.Jump += OnJump; _motor.Warped += OnWarped; _motor.Knocked += OnKnocked; _motor.Landed += OnLanded; if (_shifter != null) _shifter.ShiftStarted += OnShift; }
        private void OnDisable() { Off(null, "switched off"); _hang.Drop(); _input.Jump -= OnJump; _motor.Warped -= OnWarped; _motor.Knocked -= OnKnocked; _motor.Landed -= OnLanded; if (_shifter != null) _shifter.ShiftStarted -= OnShift; }
        private void OnJump() { if (Riding && Time.timeScale > 0f) _jump = true; }
        private void OnWarped(Vector3 at, Quaternion turn) { Off(null, "warped"); _thrown = false; _hands = at; }
        private void OnKnocked(Vector3 way) => Off(Vector3.zero, "knocked off");
        private void OnShift(ShiftSize to) { if (Riding) Off(_way.Velocity, "shifts"); }
        private void OnLanded(float speed) => _thrown = false;

        private bool May => _s != null && _motor.isActiveAndEnabled && _cc.enabled && _input.isActiveAndEnabled && GameMode.OnFoot && Time.timeScale > 0f && (_moves == null || _moves.Free) && !Grabbable.Holds(gameObject)
            && (_shifter == null || !_shifter.Shifting && (_shifter.Size == ShiftSize.Toy ? _s.toy : _s.lifeSize));

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || _s == null) return; if (!_input.CrouchHeld) _dropped = false;
            if (!Riding) { _jump = false; if (May) Look(); }
            else if (!_way.Row.isActiveAndEnabled || _way.ToRow != null && !_way.ToRow.isActiveAndEnabled) Off(Vector3.zero, "the bars are gone");
            else if (!May) Off(_way.Velocity, "not free");
            else if (!_motor.Pull.HasValue || _hook != null && _hook.Riding) Off(null, "taken over");
            else Swing(dt);
            _hands = transform.position + Vector3.up * (_s.hang * Scale); _hang.Tick(Body, _s.clip, Riding ? 1f : 0f, _s.fade, dt); Light(dt);
        }

        // ---------- taking hold ----------

        private void Look()
        {
            float s = Scale; Vector3 now = transform.position + Vector3.up * (_s.hang * s), from = (now - _hands).sqrMagnitude > 9f * s * s ? now : _hands; _hands = now;
            if (_motor.Grounded || _motor.AirTime < 0.08f || _motor.Pull.HasValue || _motor.HoldAt.HasValue || _motor.Glide != null || _dropped || _stamina != null && _stamina.Exhausted) return;
            float wide = (_thrown ? _s.catchOutThrown : _s.catchOut) * s, over = _s.catchOver * s, under = _s.catchUnder * s, near = float.MaxValue; MonkeyBars best = null; int bar = -1; int steps = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, now) / (0.4f * s)), 1, 6);
            foreach (MonkeyBars row in MonkeyBars.All)
            {
                if (row.Count == 0 || row == _left && Time.time - _leftAt < _s.againAfter) continue; Bounds box = row.Box; box.Expand(2f * (wide + over + under)); if (!box.Contains(now) && !box.Contains(from)) continue;
                for (int i = 0; i < row.Count; i++) for (int k = 1; k <= steps; k++)
                {
                    Vector3 off = Vector3.Lerp(from, now, k / (float)steps) - row.At(i); float aside = Vector3.Dot(off, row.Across(i)), along = Vector3.Dot(off, row.Ahead(i)); if (Mathf.Abs(aside) > row.Wide * 0.5f || Mathf.Abs(along) > wide || -off.y > over || off.y > under) continue;
                    float far = Mathf.Abs(along) + Mathf.Abs(off.y) * 0.5f; if (far >= near) continue; near = far; best = row; bar = i;
                }
            }
            if (best == null || WallFeeler.Under(transform, best.At(bar) + Vector3.down * (1.2f * s), (_s.hang - 1.15f) * s, 0.2f * s)) return;   // too low to hang from
            On(best, bar);
        }

        private void On(MonkeyBars row, int bar)
        {
            float s = Scale; _way.Scale = s; Vector3 came = _motor.Velocity; _way.Take(row, bar, transform.position + Vector3.up * (BarMotion.Waist * s), came, transform.forward); _pose.Begin();
            _jump = _thrown = _flew = false; _crouchWas = _input.CrouchHeld; _stuck = 0f; _bars = 1; _throws = _timed = 0; _since = Time.time; _expected = transform.position; Rides++;
            _motor.SetPull(came); _motor.PullOwnsJump = true; Hands(true); View(true); Say(_s.grabs, _s.grabsLoud); Toasts.OnceFor(this, "bars", _s.keysHint, ToastKind.Tip, _s.keysTitle);
            Playtest.PlayLog.Tell($"bars: on {row.name}, bar {bar + 1} of {row.Count}, speed {came.magnitude:F0}");
        }

        /// <summary>Both hands are on the bars: the gun and what is carried are put away.</summary>
        private void Hands(bool on)
        {
            RopeRider.Lend(gameObject, on); if (on && _carrier != null) _carrier.Stow(); if (_stance == null) return; if (on && _stance.Crouched) _stance.Set(false); _stance.Frozen = on;
        }

        private void View(bool on) { ShoulderCamera view = PlayerSlot.RigFor(_input); if (view != null) view.Dip(on && _s.viewPitch < 70f ? _s.viewPitch : (float?)null); }

        // ---------- on the bars ----------

        private void Swing(float dt)
        {
            float s = Scale; bool crouch = _input.CrouchHeld; if (crouch && !_crouchWas) { _dropped = true; Off(_way.Velocity, "let go"); return; } _crouchWas = crouch;   // one still held from a long jump is not a let-go
            if (_stamina != null && _stamina.Exhausted) { Off(_way.Velocity, "tired"); return; }
            if (_jump) { _jump = false; _way.Press(); }
            MonkeyBars row = _way.Row; BarMotion.Did did = _way.Step(_motor.Stick(_input.Move), _input.Run, dt); if (_stamina != null && _way.Goes) _stamina.Use(_s.drain * dt);
            if (did == BarMotion.Did.Threw || did == BarMotion.Did.LeaptOff)
            {
                _throws++; if (_way.Timed) _timed++; if (_stamina != null) _stamina.Use(_s.throwCost); Say(_s.throws, _s.throwsLoud * (_way.Timed ? 1f : 0.6f)); if (_way.Timed) { ShoulderCamera view = PlayerSlot.RigFor(_input); if (view != null) view.PunchFov(4f, 0.3f); }
                string when = _way.Timed ? "on time" : "not on time";
                if (did == BarMotion.Did.LeaptOff) { Vector3 fly = _way.Launch; Off(null, "leaps off, " + when, keeps: true); _left = row; _thrown = true; _motor.Kick(fly, _s.steer * s, 0f); _motor.KeepAirJump(_s.planeWaits); return; }
                Playtest.PlayLog.Tell($"bars: throws {Vector3.Distance(_way.FromRow.At(_way.FromBar), _way.ToRow.At(_way.ToBar)):F1} far, {when}, speed {_way.Speed:F0}"); _flew = true;
            }
            else if (did == BarMotion.Did.Grabbed) { _bars++; if (_flew) Say(_s.grabs, _s.grabsLoud); else Say(_s.hands, _s.handsLoud); _flew = false; }
            // something in the way: for a moment it is pushed past, then he lets go
            if ((transform.position - _expected).sqrMagnitude > 0.36f * s * s) { _stuck += dt; if (_stuck > 0.25f) { Off(-_way.Way * (2f * s), "ran into something"); return; } } else _stuck = 0f;
            Vector3 feet = _way.Middle + Vector3.down * (BarMotion.Waist * s), pull = Vector3.ClampMagnitude((feet - transform.position) / dt, _s.fastest * 2.5f * s); _expected = transform.position + pull * dt;
            _motor.SetPull(pull); _motor.PullYaw = Mathf.Atan2(_way.Way.x, _way.Way.z) * Mathf.Rad2Deg; _motor.PullOwnsJump = true;
        }

        /// <summary>The one way off: <paramref name="speed"/> to fly on with; null: something else has the body, or <paramref name="keeps"/>: the caller throws it.</summary>
        private void Off(Vector3? speed, string why, bool keeps = false)
        {
            if (_way == null || !Riding && !keeps) return;
            Playtest.PlayLog.Tell($"bars: {why}; {_bars} bars in {Time.time - _since:F1} s, {_throws} throws, {_timed} on time");
            _left = _way.Row != null ? _way.Row : _left; _leftAt = Time.time; _way.LetGo(); _jump = false; _motor.KeepAirJump(_s.planeWaits); Hands(false); View(false);
            if (_motor.Pull.HasValue && !keeps && why != "taken over") { if (speed.HasValue) _motor.Fling(speed.Value, _s.steer * Scale, 0f); else _motor.EndPull(Vector3.zero); }
        }

        // ---------- what is seen and heard ----------

        private void LateUpdate()
        {
            if (_s == null || _hang.Weight <= 0f) return; float w = _hang.Weight * _hang.Weight * (3f - 2f * _hang.Weight); _pose.Put(Body, _way, _s, transform.position, Scale, w, Time.deltaTime);
            if (Riding && _ropes != null) _ropes.CloseFists(w);
        }

        /// <summary>The bar that a Jump on time would reach. It swells while a Jump is on time.</summary>
        private void Light(float dt)
        {
            if (_s.aim == null || !Riding || _way.Now != BarMotion.Stage.Hangs) { _lit = null; _swell = 0f; return; }
            Vector3 stick = _motor.Stick(_input.Move); if (!_way.Aim(stick.magnitude > 0.3f ? stick.normalized : _way.Way, true, out _lit, out _litBar)) { _lit = null; return; }
            _swell = Mathf.MoveTowards(_swell, _way.OnTime ? 1f : 0f, dt * 12f); if (_stick == null) _stick = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"); float r = _lit.Thick * (1.5f + 0.9f * _swell);
            Graphics.DrawMesh(_stick, Matrix4x4.TRS(_lit.At(_litBar), Quaternion.FromToRotation(Vector3.up, _lit.Across(_litBar)), new Vector3(2f * r, _lit.Wide * 0.5f, 2f * r)), _s.aim, gameObject.layer, null, 0, null, false, false);
        }

        private void Say(AudioClip[] any, float loud)
        {
            if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c == null) return;
            if (_ear == null) { _ear = gameObject.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; }
            _ear.pitch = Random.Range(0.95f, 1.08f); _ear.PlayOneShot(c, loud);
        }
    }
}
