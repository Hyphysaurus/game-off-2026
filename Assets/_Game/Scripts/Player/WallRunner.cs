using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The wall run: jump at a wall at a slant, at speed, and the feet run along it for a while in a shallow arc. Jump kicks off it, on and away, so
    /// two walls facing each other can be run in turns. Crouch, or the stick pulled back or away, lets go. The same wall again only after a landing or
    /// another wall. A bend in the wall is run round; where the wall ends you fly straight on, and for a moment Jump still kicks (D-0618). No speed is
    /// lost on the way on, each further wall without a landing is a little faster, and a Jump pressed too early waits until the feet are on the wall.
    /// It works as LineRider does: the way is worked out here and the motor only takes the body there (SetPull). The legs are the game's own run, tipped
    /// onto the wall (BodyLean), so it looks right with the wall on either side and needs no new animation state. Numbers: Resources/WallRun.
    /// </summary>
    [DefaultExecutionOrder(-5)]   // with the lines: before the motor moves the body
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class WallRunner : MonoBehaviour, ITravels
    {
        private const float Upright = 0.3f;   // a face that leans less than this up or down is a wall
        private static readonly int Speed = Animator.StringToHash("Speed"), Grounded = Animator.StringToHash("Grounded");

        private WallRunSettings _s; private PlayerMotor _motor; private PlayerInput _input; private CharacterController _cc; private Shifter _shifter; private PlayerMoves _moves;
        private PlayerAnimation _animation; private PlayerBody _body; private AfterMotor _after; private AudioSource _ear; private Grapple _hook; private GroundPound _pound;
        private Vector3 _normal, _along, _last; private float _speed, _rise, _t, _tilt, _strode, _pressedAt = -10f, _graceTill = -10f; private int _walls; private bool _jump, _posed, _spent, _crouchWas;

        /// <summary>On a wall now.</summary>
        public bool Running { get; private set; }
        /// <summary>The wall's face (flat), and the way along it.</summary>
        public Vector3 Normal => _normal;
        public Vector3 Along => _along;
        public int Runs { get; private set; }
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private Vector3 Middle => transform.TransformPoint(_cc.center);
        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : _animation != null ? _animation.Animator : null;

        private void Awake()
        {
            _s = WallRunSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); _cc = GetComponent<CharacterController>();
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _animation); TryGetComponent(out _body); TryGetComponent(out _hook); _after = AfterMotor.On(gameObject);
        }

        private void OnEnable() { _motor.AirPress = OnAirPress; _input.Jump += OnJump; _motor.Warped += OnWarped; _motor.Knocked += OnKnocked; _motor.Landed += OnLanded; _after.Ticked += Legs; if (_shifter != null) _shifter.ShiftStarted += OnShift; }
        private void OnDisable() { Off(null, "switched off"); _tilt = 0f; if (_motor.AirPress == (System.Func<bool>)OnAirPress) _motor.AirPress = null; _input.Jump -= OnJump; _motor.Warped -= OnWarped; _motor.Knocked -= OnKnocked; _motor.Landed -= OnLanded; if (_after != null) _after.Ticked -= Legs; if (_shifter != null) _shifter.ShiftStarted -= OnShift; }
        private void OnJump() { if (Running && Time.timeScale > 0f) _jump = true; }
        private void OnWarped(Vector3 at, Quaternion turn) { Off(null, "warped"); Fresh(); }
        private void OnKnocked(Vector3 way) => Off(Vector3.zero, "knocked off");
        private void OnShift(ShiftSize to) => Off(Now, "shifts");
        private void OnLanded(float speed) => Fresh();
        private void Fresh() { _spent = false; _walls = 0; _graceTill = _pressedAt = -10f; }

        /// <summary>Jump in the air, before anything else has it: just past a wall's end it still kicks; just before a wall it is kept for it.</summary>
        private bool OnAirPress()
        {
            if (Running || !May) return false;
            if (Time.time <= _graceTill) { Kick(Scale); return true; }
            if (!Fits(true, out RaycastHit hit, out Vector3 n, out Vector3 along, out _) || Under(_s.leastHeight * Scale)) return false;
            Vector3 there = Middle - n * Mathf.Max(0f, Vector3.Dot(Middle - hit.point, n) - _cc.radius * Scale); if (!Proper(there, n, along, Scale)) return false;   // no run there: the press is still a wall kick or a jump
            _pressedAt = Time.time; return true;
        }

        private Vector3 Now => _along * _speed + Vector3.up * _rise;

        bool ITravels.Travelling => Running;
        Vector3 ITravels.Going => Now;
        bool ITravels.Slow => false;
        /// <summary>A boost on the wall (D-0641): faster, and the run starts anew.</summary>
        void ITravels.Push(TravelSettings with) { _speed = Mathf.Max(_speed, with.wallSpeed * Scale); _t = Mathf.Min(_t, _s.settles); _rise = Mathf.Max(_rise, _s.startsUp * Scale); }

        private bool May => _s != null && _motor.isActiveAndEnabled && _cc.enabled && _input.isActiveAndEnabled && GameMode.OnFoot && Time.timeScale > 0f && (_moves == null || _moves.Free) && !Grabbable.Holds(gameObject)
            && (_shifter == null || !_shifter.Shifting && (_shifter.Size == ShiftSize.Toy ? _s.toy : _s.lifeSize));

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || _s == null) return;
            if (_motor.Grounded) Fresh();
            if (!Running) { _jump = false; if (May) Look(); return; }
            if (!May) { Off(Now, "not free"); return; }
            if (!_motor.Pull.HasValue || _hook != null && _hook.Riding) { Off(null, "taken over"); return; }   // the hook's line has it now
            Run(dt);
        }

        // ---------- getting on ----------

        private void Look()
        {
            if (_motor.AirTime < _s.leastAir || !Fits(false, out RaycastHit hit, out Vector3 n, out Vector3 along, out float fast)) return;
            if (_pound == null) TryGetComponent(out _pound); if (_pound != null && _pound.Now == GroundPound.Stage.Dives && !Marked(hit)) return;   // a dive is cut short only by a wall that is there for it
            float s = Scale; if (Under(_s.leastHeight * s) || !Proper(Middle, n, along, s)) return;
            Running = true; _jump = Time.time - _pressedAt <= _s.keepsPress; _pressedAt = -10f; _crouchWas = _input.CrouchHeld; _walls++;
            _spent = true; _last = n; _normal = n; _along = along; _speed = Mathf.Min(Mathf.Max(fast, _s.speed * 0.8f * s), Mathf.Max(fast, _s.fastest * s)); _t = 0f; _strode = 0f; Runs++;
            _rise = Mathf.Max(_motor.Velocity.y * _s.keepsRise, _s.startsUp * s);
            _motor.SetPull(Now); _motor.PullOwnsJump = true; Face();
            _posed = _animation != null && _animation.Has(PlayerAnimation.Locomotion); if (_posed) _animation.Play(PlayerAnimation.Locomotion, 1f);
            Step(); Playtest.PlayLog.Tell("wall run: starts at " + transform.position.ToString("F0") + " on " + hit.collider.name);
        }

        /// <summary>In the air, fast enough, and a wall at the right slant within reach; <paramref name="soon"/>: or one that will be in a moment.</summary>
        private bool Fits(bool soon, out RaycastHit hit, out Vector3 n, out Vector3 along, out float fast)
        {
            hit = default; n = along = Vector3.zero; float s = Scale; Vector3 v = _motor.PlanarVelocity; fast = v.magnitude;
            if (_motor.Grounded || _motor.Pull.HasValue || _motor.HoldAt.HasValue || _motor.Glide != null) return false;
            if (fast < _s.leastSpeed * s || _motor.Velocity.y < -_s.tooFast * s) return false;
            Vector3 way = v / fast, side = Vector3.Cross(Vector3.up, way); float reach = _s.reach * s;
            if (!Nearest(way, side, soon ? reach + fast * _s.early : reach, out hit, out n)) return false;
            float into = -Vector3.Dot(way, n); if (into < -0.05f || Mathf.Asin(Mathf.Clamp01(into)) * Mathf.Rad2Deg > _s.mostAngle) return false;   // on its way off it, or straight into it
            if (soon) { float gap = Vector3.Dot(Middle - hit.point, n) - _cc.radius * s - reach; if (gap > fast * into * _s.early) return false; }   // not there in time
            if (_spent && Vector3.Angle(n, _last) < _s.otherWall) return false;
            along = Vector3.ProjectOnPlane(way, n).normalized; return Vector3.Dot(_motor.Stick(_input.Move), along) >= 0.15f;   // only when you mean to
        }

        private bool Nearest(Vector3 way, Vector3 side, float reach, out RaycastHit best, out Vector3 normal)
        {
            best = default; normal = Vector3.zero; float near = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                Vector3 to = i == 0 ? side : i == 1 ? -side : i == 2 ? (side + way).normalized : (way - side).normalized;
                if (Wall(Middle, to, reach, out RaycastHit h, out Vector3 n) && h.distance < near && (!_s.onlyMarked || Marked(h))) { near = h.distance; best = h; normal = n; }
            }
            return near < float.MaxValue;
        }

        private static bool Marked(RaycastHit h) => h.collider != null && h.collider.GetComponentInParent<RunWall>() != null;

        /// <summary>The nearest upright face that way, at most <paramref name="beyond"/> outside the capsule.</summary>
        private bool Wall(Vector3 from, Vector3 to, float beyond, out RaycastHit best, out Vector3 normal) => WallFeeler.Feel(transform, from, to, _cc.radius * Scale, beyond, Upright, out best, out normal);

        /// <summary>A wall to run on, not the side of a step, a low platform or a card: tall enough in all, and it goes on for a way (or bends).</summary>
        private bool Proper(Vector3 at, Vector3 n, Vector3 along, float s)
        {
            const float Each = 0.5f; float reach = _s.reach * s * 1.6f, tall = Each;
            if (!Wall(at, -n, reach, out _, out _)) return false;
            for (int way = -1; way <= 1; way += 2)
                for (float up = Each; tall < _s.leastTall && up <= _s.leastTall && Wall(at + Vector3.up * (way * up * s), -n, reach, out _, out _); up += Each) tall += Each;
            if (tall < _s.leastTall) return false;
            if (Wall(at, along, _s.leastLong * s, out _, out Vector3 ahead)) return Vector3.Angle(ahead, n) <= _s.bends;   // it bends in front of you
            return Wall(at + along * (_s.leastLong * s), -n, reach, out _, out _);
        }

        private bool Under(float far) => WallFeeler.Under(transform, transform.position, far, 0.2f * Scale);

        // ---------- on the wall ----------

        private void Run(float dt)
        {
            float s = Scale; _t += dt;
            if (_jump && _t >= _s.settles) { Kick(s); return; }
            Vector3 wish = _motor.Stick(_input.Move);
            bool crouch = _input.CrouchHeld; if (crouch && !_crouchWas) { Off(Now * 0.5f, "let go"); return; } _crouchWas = crouch;   // one still held from a long jump is not a let-go
            if (Vector3.Dot(wish, _along) < -0.4f || Vector3.Dot(wish, _normal) > 0.75f) { Off(Now + _normal * (2f * s), "stick away"); return; }
            if (_t >= _s.seconds) { Off(Now + _normal * s, "over"); return; }
            // a face ahead: round an inward bend, or the end
            if (Wall(Middle, _along, _speed * dt + 0.35f * s, out _, out Vector3 ahead) && Vector3.Angle(ahead, _normal) > 4f)
            {
                if (Vector3.Angle(ahead, _normal) > _s.bends) { Off(ahead * (2f * s) + Vector3.up * Mathf.Min(0f, _rise), "ran into something"); return; }
                _normal = ahead;
            }
            else if (!Wall(Middle, -_normal, _s.reach * s * 1.5f, out RaycastHit hit, out Vector3 n) || _s.onlyMarked && !Marked(hit)) { Ends(s); return; }
            else if (Vector3.Angle(n, _normal) <= _s.bends) _normal = Vector3.RotateTowards(_normal, n, 12f * dt, 0f).normalized;
            _last = _normal; _along = Vector3.ProjectOnPlane(_along, _normal).normalized;
            float top = Mathf.Min(_s.fastest, _s.speed + _s.eachWall * (_walls - 1)) * s; if (_speed < top) _speed = Mathf.MoveTowards(_speed, top, _s.gathers * s * dt); _rise -= _s.sinks * s * dt;
            if (_rise < 0f && Under(0.12f * s)) { Off(Now, "down on the ground"); return; }
            float r = _cc.radius * s, gap = Wall(Middle, -_normal, _s.reach * s * 1.5f, out RaycastHit w, out _) ? w.distance + r * 0.5f - r - _cc.skinWidth * s - 0.02f * s : 0f;   // stay just off it
            _motor.SetPull(Now - _normal * Mathf.Clamp(gap / dt, -9f * s, 9f * s)); _motor.PullOwnsJump = true; Face();
            _strode += _speed * dt; if (_strode >= _s.stepsEvery * s) { _strode = 0f; Step(); }
        }

        private void Face() => _motor.PullYaw = Mathf.Atan2(_along.x, _along.z) * Mathf.Rad2Deg;

        /// <summary>Straight on, with a small hop, and the stick cannot steer it round behind the wall. Jump still kicks for a moment.</summary>
        private void Ends(float s)
        {
            Off(_along * _speed + _normal * (_s.endOut * s) + Vector3.up * Mathf.Max(_rise, _s.endUp * s), $"the wall ends after {_t:F1} s");
            _motor.KeepOff(_normal, _s.endStraight); _graceTill = Time.time + _s.grace;
        }

        private void Kick(float s)
        {
            _graceTill = -10f;
            Vector3 speed = _along * (_speed * _s.jumpAhead) + _normal * (_s.jumpOut * s) + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * _s.jumpHeight * s);
            Off(null, $"kicks off after {_t:F1} s", keeps: true); _motor.Kick(speed, _s.steer * s, _s.drag); _motor.KeepOff(_normal, _s.endStraight); _motor.KeepAirJump(_s.planeWaits);
            Say(_s.kicks, _s.kicksLoud); Puff(1.4f); ShoulderCamera view = PlayerSlot.RigFor(_input); if (view != null) view.PunchFov(_s.kickView, 0.35f);
        }

        /// <summary>The one way off: <paramref name="speed"/> to fly on with; null: something else has the body, or <paramref name="keeps"/>: the caller throws it.</summary>
        private void Off(Vector3? speed, string why, bool keeps = false)
        {
            if (!Running) return;
            Running = false; _jump = false; _motor.KeepAirJump(_s.planeWaits);
            if (_motor.Pull.HasValue && !keeps && why != "taken over") { if (speed.HasValue) _motor.Fling(speed.Value, _s.steer * Scale, _s.drag); else _motor.EndPull(Vector3.zero); }
            if (_posed && _animation != null && _animation.Playing && _animation.On == PlayerAnimation.Locomotion) _animation.ResumeInto(PlayerAnimation.Air);
            _posed = false; Playtest.PlayLog.Tell("wall run: " + why);
        }

        // ---------- the body ----------

        /// <summary>The motor has just told the Animator that the body hangs on a line; on the wall it runs.</summary>
        private void Legs()
        {
            Animator body = Body; if (!Running || !_posed || body == null || !body.isActiveAndEnabled) return;
            body.SetBool(Grounded, true); body.SetFloat(Speed, 1f);   // Speed: 1 = a full sprint
        }

        private void LateUpdate()
        {
            if (_s == null) return; _tilt = Mathf.MoveTowards(_tilt, Running ? 1f : 0f, Time.deltaTime / _s.leanSeconds); if (_tilt <= 0f) return;
            float w = _tilt * _tilt * (3f - 2f * _tilt); BodyLean.Tip(Body, transform.position, _normal, _s.lean * w, -_normal * (_s.feetIn * Scale * w));
        }

        private void Step() { Say(_s.steps, _s.stepsLoud); Puff(1f); }
        private void Puff(float share) => MiniGameBursts.Play(_s.dust, transform.position - _normal * (_cc.radius * Scale) + Vector3.up * (0.1f * Scale), _s.dustSize * Scale * share);

        private void Say(AudioClip[] any, float loud)
        {
            if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c == null) return;
            if (_ear == null) { _ear = gameObject.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; }
            _ear.pitch = Random.Range(0.94f, 1.08f); _ear.PlayOneShot(c, loud);
        }
    }
}
