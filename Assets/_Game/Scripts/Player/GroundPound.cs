using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The ground pound and the dive (D-0630, his "lets set up the ground pound and dive"). Crouch in the air: he stops, flips and slams straight down, and what is under him
    /// takes a hit. Jump as he lands: a jump higher than the third of three. Jump during the flip: he dives forward and rolls out of it with his speed.
    /// Once in the air: the ground, a line, a wall or a bounce pad gives it back. It saves nobody: the landing weighs what the plain fall would have (PoundMotion, PlayerMotor.Owe),
    /// so from too high it breaks the toy. As with the lines, the motor only takes the body there (SetPull). Numbers, sounds: Resources/Pound.
    /// </summary>
    [DefaultExecutionOrder(-3)]   // after the lines and the jetpack (-5, -4): a Crouch that let go of one of them is theirs; before the motor moves the body
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class GroundPound : MonoBehaviour
    {
        public enum Stage { None, Flips, Slams, Touches, Dives }

        private const float Kept = 0.15f;   // seconds a Crouch pressed in the air is kept for when he is high enough

        private PoundSettings _s; private PlayerMotor _motor; private PlayerInput _input; private CharacterController _cc; private Shifter _shifter; private PlayerMoves _moves; private PlayerStance _stance; private PlayerAnimation _animation;
        private PlayerBody _body; private WeaponHolder _holder; private Respawn _respawn; private Grapple _hook; private AudioSource _ear;
        private bool _crouchWas, _lineWas, _spent, _jump, _kicks; private float _pressedAt = -10f, _askedAt = -10f, _landedAt = -10f, _touchedAt, _staysTill, _t, _was, _fromY, _own, _rises, _lowest, _stuck, _sits, _lies, _squats; private Vector3 _flat;

        public Stage Now { get; private set; }
        /// <summary>Pounds and dives so far (for checks).</summary>
        public int Pounds { get; private set; }
        public int Dives { get; private set; }
        /// <summary>A pound has hit the ground: who, where, and how far down it came (own units). What waits to be pounded listens (PoundTarget).</summary>
        public static event System.Action<GroundPound, Vector3, float> Struck;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => Struck = null;
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private float Tall => _stance != null ? _stance.BodyHeight : _cc.height * Scale;
        private bool Line => _motor.Pull.HasValue || _motor.HoldAt.HasValue || _motor.Glide != null;
        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : _animation != null ? _animation.Animator : null;
        private bool May => _s != null && _motor.isActiveAndEnabled && _cc.enabled && _input.isActiveAndEnabled && GameMode.OnFoot && Time.timeScale > 0f && (_moves == null || _moves.Free && !_moves.HandsFull) && !Grabbable.Holds(gameObject)
            && (_shifter == null || !_shifter.Shifting && (_shifter.Size == ShiftSize.Toy ? _s.toy : _s.lifeSize));

        private void Awake()
        {
            _s = PoundSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); _cc = GetComponent<CharacterController>();
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _stance); TryGetComponent(out _animation); TryGetComponent(out _body); TryGetComponent(out _holder); TryGetComponent(out _respawn); TryGetComponent(out _hook);
        }

        private void OnEnable() { _motor.FirstTakeOff = OnTakeOff; _motor.Landed += OnLanded; _motor.Jumped += OnJumped; _motor.Warped += OnWarped; _motor.Knocked += OnKnocked; _input.Jump += OnJump; }
        private void OnDisable()
        {
            Off(Vector3.zero, "switched off"); if (_motor.FirstTakeOff == (System.Func<bool>)OnTakeOff) _motor.FirstTakeOff = null;
            _motor.Landed -= OnLanded; _motor.Jumped -= OnJumped; _motor.Warped -= OnWarped; _motor.Knocked -= OnKnocked; _input.Jump -= OnJump;
        }

        private void OnJump() { if (Time.timeScale <= 0f) return; if (Now == Stage.Flips || Now == Stage.Slams) { _jump = true; _askedAt = Time.time; } }
        private void OnJumped() { if (Now == Stage.Dives && !_kicks) Off(null, "jumped out of it"); }   // off a wall, on the springs
        private void OnWarped(Vector3 at, Quaternion turn) { Off(null, "warped"); _landedAt = -10f; _staysTill = 0f; _spent = false; }
        private void OnKnocked(Vector3 way) => Off(Vector3.zero, "knocked");

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || _s == null) return;
            bool crouch = _input.CrouchHeld; if (crouch && !_crouchWas && !_lineWas && !_motor.Grounded) _pressedAt = Time.time; _crouchWas = crouch; if (!crouch) _pressedAt = -10f;
            if (Now == Stage.None && (_motor.Grounded || Line)) _spent = false;
            if (Time.time < _staysTill) _motor.Slow(0.05f);
            switch (Now)
            {
                case Stage.None: if (Time.time - _pressedAt <= Kept && MayStart()) Begin(); break;
                case Stage.Flips: case Stage.Slams: Goes(dt); break;
                case Stage.Touches: if (Time.time - _touchedAt > 0.1f) Off(null, "slipped off"); break;   // it slid off an edge: what it owes stays owed
                case Stage.Dives: if (Line || _motor.Lift.HasValue) Off(null, "caught by something"); break;
            }
        }

        // ---------- the pound ----------

        private bool MayStart()
        {
            if (_spent || !May || Line || !_motor.PastCoyoteTime || _motor.JumpLocked || _motor.InAssistedStairwayDrop) return false;
            float s = Scale; return !WallFeeler.Under(transform, transform.position, Mathf.Max(_s.leastHeight * s, -_motor.Velocity.y * _s.landsIn), 0.2f * s);
        }

        private void Begin()
        {
            _pressedAt = _askedAt = -10f; _jump = false; _spent = true; _t = _stuck = 0f; Pounds++; float s = Scale;
            _was = _motor.LandingSpeedAfter(0f); _fromY = _lowest = transform.position.y; _flat = _motor.PlanarVelocity; _own = _flat.magnitude / s; _rises = _motor.MoveRise(_s.rises, false);   // read before the line has the body
            Now = Stage.Flips; if (_stance != null) _stance.SpendCrouch(); Pull(Vector3.zero);
            if (_animation != null && _animation.Has(PlayerAnimation.Flip)) _animation.Play(PlayerAnimation.Flip, AnticsSettings.Load().flipClip / Mathf.Max(0.05f, _s.flip), 0f, 0.05f);
            if (!MoveJuice.Did(this, MoveJuice.Move.PoundFlip)) Say(_s.flips, _s.flipsLoud); Toasts.OnceFor(this, "pound", _s.hint, ToastKind.Tip, _s.title);
        }

        /// <summary>A line of its own making: nothing holds him, so nothing is filled up again by it.</summary>
        private void Pull(Vector3 velocity) { _motor.SetPull(velocity, itself: true); _motor.PullOwnsJump = true; _motor.PullYaw = transform.eulerAngles.y; }

        private void Goes(float dt)
        {
            if (!_motor.Pull.HasValue || !_motor.PullIsItself || _hook != null && _hook.Riding) { Off(null, "taken over"); _spent = false; return; }   // a bounce pad, the hook
            if (!May) { Off(Vector3.zero, "not free"); return; }
            float s = Scale; if (_jump) { _jump = false; if (_s.dive && (Now == Stage.Flips || _t <= _s.late)) { Dive(s); return; } }
            if (Now == Stage.Flips)
            {
                if (_t < _s.flip) { Pull(PoundMotion.Flip(_flat, _t, _s.flip, _s.carries, _rises * s)); _t += dt; return; }
                Now = Stage.Slams; MoveJuice.Did(this, MoveJuice.Move.PoundFalls, Vector3.down); _t = 0f; _lowest = transform.position.y; if (_animation != null && _animation.On == PlayerAnimation.Flip) _animation.ResumeInto(PlayerAnimation.Air);
            }
            else
            {
                if (_cc.isGrounded) { Touch(s); return; }
                float y = transform.position.y; if (y < _lowest - 0.02f * s) { _lowest = y; _stuck = 0f; } else if ((_stuck += dt) > 0.1f) { Touch(s); return; }   // wedged on something the feet do not feel
                SwimWater water = SwimWater.At(transform.position); if (water != null && water.Surface - y > 0.5f * Tall) { Off(Vector3.down * (0.5f * _s.fastest * s), "into the water"); return; }
            }
            Pull(Vector3.down * (PoundMotion.Slam(_t, _s.from, _s.gathers, _s.fastest) * s)); _t += dt;
        }

        /// <summary>There is something under the feet: the motor lands him, and it weighs the fall.</summary>
        private void Touch(float s)
        {
            Now = Stage.Touches; _touchedAt = Time.time; _motor.EndPull(Vector3.down * (2f * s)); _motor.Owe(PoundMotion.Weighs(_was, (_fromY - transform.position.y) / s, _motor.OwnGravity)); if (_moves != null) _moves.NextLanding = false;
        }

        private void OnLanded(float speed)
        {
            if (Now == Stage.Dives) { MoveJuice.Did(this, MoveJuice.Move.DiveLands, _motor.PlanarVelocity); Playtest.PlayLog.Tell($"dive: lands at {_motor.PlanarVelocity.magnitude / Scale:F0}"); Now = Stage.None; return; }
            if (Now != Stage.Touches) return; Now = Stage.None; float s = Scale, drop = (_fromY - transform.position.y) / s;
            if (_respawn != null && _respawn.Busy) { Playtest.PlayLog.Tell($"pound: from too high, {drop:F1}"); return; }
            _landedAt = Time.time; bool shown = MoveJuice.Did(this, MoveJuice.Move.PoundLands, Vector3.down); if (!shown && _s.cue != null) MiniGameBursts.Play(_s.cue, transform.position + Vector3.up * (0.15f * s), _s.cueSize * s); _staysTill = Time.time + _s.stays; if (Time.time - _askedAt <= _s.early) _motor.PressJump(); _askedAt = -10f;
            int hit = 0, tossed = 0; if (!NetSession.InParty) hit = KidStomp.Ring(transform, transform.position, _s.radius * s, s, _s.damage, _s.edgeShare, _s.knock, _s.toss, _s.heaviest, out tossed);   // online the host has the props
            if (!shown) { MiniGameBursts.Play(_s.dust, transform.position + Vector3.up * (0.1f * s), _s.slamDust * s); Say(_s.slams, _s.slamsLoud); ShoulderCamera rig = PlayerSlot.RigFor(_input); if (rig != null && _s.shake > 0f) rig.Shake(_s.shake, _s.shakeSeconds); }
            Playtest.PlayLog.Tell($"pound: {drop:F1} down, lands as {speed:F0}, hit {hit}, tossed {tossed}"); Struck?.Invoke(this, transform.position, drop);
        }

        /// <summary>The motor asks first of all as a jump leaves the ground. True: it is the high one.</summary>
        private bool OnTakeOff()
        {
            if (Time.time - _landedAt > _s.window || !May) return false; _landedAt = -10f; _staysTill = 0f;
            _motor.Leap(_s.high, false); Shows(MoveJuice.Move.PoundLeap); Playtest.PlayLog.Tell("pound: high jump out of it"); return true;
        }

        // ---------- the dive ----------

        private void Dive(float s)
        {
            Vector3 way = _motor.Stick(_input.Move); way.y = 0f; if (way.sqrMagnitude < 0.05f) way = _motor.FlatWish(transform.forward); if (way.sqrMagnitude < 0.01f) way = _motor.LaneAlong; way.y = 0f; way.Normalize(); float fast = Mathf.Min(_s.diveMost, Mathf.Max(_s.diveSpeed, _own)), drop = (_fromY - transform.position.y) / s, up = _motor.MoveRise(_s.diveUp, false);
            if (_animation != null && _animation.On == PlayerAnimation.Flip) _animation.ResumeInto(PlayerAnimation.Air);
            Now = Stage.Dives; Dives++; _askedAt = -10f; _kicks = true; _motor.Kick(way * (fast * s) + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * up * s), _s.steer * s, _s.drag); _kicks = false;
            _motor.Owe(PoundMotion.Owes(_was, drop, up, _motor.OwnGravity)); if (_moves != null) _moves.NextLanding = true;
            transform.rotation = Quaternion.LookRotation(way, Vector3.up); Shows(MoveJuice.Move.Dive, way); Playtest.PlayLog.Tell($"dive: at {fast:F0}, came with {_own:F0}");
        }

        /// <summary>The one way out: <paramref name="speed"/> to go on with; null: something else has the body, or it is flying already.</summary>
        private void Off(Vector3? speed, string why)
        {
            if (Now == Stage.None) return; bool pulls = Now == Stage.Flips || Now == Stage.Slams; float drop = (_fromY - transform.position.y) / Scale; Now = Stage.None; _jump = false; if (_moves != null) _moves.NextLanding = null;
            if (_animation != null && _animation.On == PlayerAnimation.Flip) _animation.ResumeInto(PlayerAnimation.Air);
            if (pulls && speed.HasValue && _motor.Pull.HasValue && _motor.PullIsItself) { _motor.EndPull(speed.Value); if (why != "into the water") _motor.Owe(PoundMotion.Weighs(_was, drop, _motor.OwnGravity)); }
            Playtest.PlayLog.Tell("pound: " + why);
        }

        // ---------- what is seen and heard ----------

        private void Shows(MoveJuice.Move move, Vector3 way = default)
        {
            _motor.KeepAirJump(_s.planeWaits); if (MoveJuice.Did(this, move, way)) return; MiniGameBursts.Play(_s.dust, transform.position + Vector3.up * (0.1f * Scale), _s.jumpDust * Scale); Say(_s.leaps, _s.leapsLoud);
            if (_s.view > 0f) { ShoulderCamera rig = PlayerSlot.RigFor(_input); if (rig != null) rig.PunchFov(_s.view, 0.35f); }
        }

        private void LateUpdate()
        {
            _lineWas = Line; if (_s == null) return; float dt = Time.deltaTime; bool arms = _holder == null || !_holder.Armed;
            _sits = Mathf.MoveTowards(_sits, Now == Stage.Slams || Now == Stage.Touches ? 1f : 0f, dt / 0.07f); _lies = Mathf.MoveTowards(_lies, Now == Stage.Dives ? 1f : 0f, dt / _s.liesIn);
            float left = _s.crouches && _motor.Grounded && Now == Stage.None ? 1f - (Time.time - _landedAt) / Mathf.Max(0.05f, _s.window) : 0f;   // D-0631: down for as long as the high jump is there; a run stands him up
            _squats = Mathf.MoveTowards(_squats, left <= 0f ? 0f : Mathf.Clamp01(1.2f - _motor.PlanarVelocity.magnitude / (6f * Scale)), dt / 0.08f); if (_squats > 0f) FlipPose.Squats(Body, Tall, Ease(_squats), arms);
            if (_sits > 0f) PoundPose.Sits(Body, Tall, Ease(_sits), arms); if (_lies > 0f) PoundPose.Lies(Body, transform.position, transform.forward, _s.lies, Tall, Ease(_lies), arms);
        }

        private static float Ease(float t) => t * t * (3f - 2f * t);

        private void Say(AudioClip[] any, float loud)
        {
            if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c == null) return;
            if (_ear == null) { _ear = gameObject.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; } _ear.pitch = Random.Range(0.94f, 1.06f); _ear.PlayOneShot(c, loud);
        }
    }
}
