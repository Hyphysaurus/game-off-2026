using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0587: a body in water that reaches its chest swims. It floats, Sprint swims faster, Crouch dives while it is held (as long as the breath
    /// lasts), Jump leaps out onto a pad, a boat or the shore. Until now a toy walked along the lake's floor. It moves the body as a rope does
    /// (<see cref="PlayerMotor.SetPull"/>), so the motor itself is as it was. Whoever is too tall for the water wades. Put on by <see cref="SwimWater"/>.
    /// </summary>
    [DefaultExecutionOrder(-6)]   // with the rope and the line: before the motor moves the body
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class Swimmer : MonoBehaviour
    {
        private static readonly int Swim = Animator.StringToHash("Swim"), Tread = Animator.StringToHash("Tread");

        private PlayerMotor _motor; private PlayerInput _input; private CharacterController _cc; private Shifter _shifter; private PlayerMoves _moves; private PlayerStance _stance;
        private PlayerAnimation _animation; private Carrier _carrier; private Glider _glider; private SwimSettings _s; private AudioSource _sound;
        private SwimWater _water; private Vector3 _flat; private float _up, _air, _again, _strokeAt, _yaw, _dry; private bool _jump, _spent; private int _shown;

        public bool Swimming { get; private set; }
        /// <summary>Head and all under water.</summary>
        public bool Under { get; private set; }
        /// <summary>Seconds in the water without a floor under the feet; what hunts there waits for it.</summary>
        public float Since { get; private set; }
        public float Breath => _s == null ? 1f : Mathf.Clamp01(_air / _s.breath);

        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private float Tall => _cc.height * Scale;
        private bool Dead => _moves != null && _moves.Current == PlayerMoves.Move.Dead;
        private bool Parked => !_motor.isActiveAndEnabled || !_cc.enabled;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); _cc = GetComponent<CharacterController>(); _s = SwimSettings.Load(); _air = _s.breath;
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _stance); TryGetComponent(out _animation); TryGetComponent(out _carrier); TryGetComponent(out _glider);
        }

        private void OnEnable() { _input.Jump += OnJump; _motor.Warped += OnWarped; _motor.Knocked += OnKnocked; if (_shifter != null) _shifter.ShiftStarted += OnShift; }
        private void OnDisable() { End(null, "off"); _input.Jump -= OnJump; _motor.Warped -= OnWarped; _motor.Knocked -= OnKnocked; if (_shifter != null) _shifter.ShiftStarted -= OnShift; }
        private void OnJump() { if (Swimming && Time.timeScale > 0f) _jump = true; }
        private void OnWarped(Vector3 at, Quaternion turn) => End(Vector3.zero, "warp");
        private void OnShift(ShiftSize size) => End(_flat, "shift");
        private void OnKnocked(Vector3 way) { if (Swimming) { End(Vector3.zero, "knock"); _again = Time.time + 0.3f; } }

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            Vector3 feet = transform.position; _water = Parked ? null : SwimWater.At(feet);
            float deep = _water != null ? _water.Surface - feet.y : 0f, tall = Tall, floats = _s.floatsAt * tall;
            if (!Swimming) { Since = 0f; _air = Mathf.Min(_s.breath, _air + 4f * dt); Dry(deep, floats, tall); return; }

            if (!_motor.Pull.HasValue) { End(null, "taken"); return; }                       // a rope or the hook has it now
            if (Parked || !GameMode.OnFoot || Dead) { End(Vector3.zero, "parked"); return; }
            if (_water == null) { End(_flat, "over the edge"); return; }
            Since += dt; float s = Scale;

            bool dazed = _moves != null && !_moves.Free;   // hit: it floats, but cannot steer for a moment
            Vector3 wish = dazed ? Vector3.zero : _motor.Stick(_input.Move); bool pushed = wish.sqrMagnitude > 0.01f, quick = _input.Sprint;
            _flat = Vector3.MoveTowards(_flat, wish * ((quick ? _s.fast : _s.speed) * s), (pushed ? _s.gathers : _s.slowsDown) * s * dt);

            // up and down: it floats at its line; Crouch pushes it under until the breath is out, and it has to come up to breathe
            Under = deep > tall * 1.04f; _air = Under ? _air - dt : Mathf.Min(_s.breath, _air + 5f * dt);
            if (_air <= 0f) _spent = true; else if (!Under && _air > 1.5f) _spent = false;
            if (_input.CrouchHeld && !_spent && !dazed) _up = Mathf.MoveTowards(_up, -_s.sinks * s, 24f * s * dt);
            else
            {
                float gap = _water.Surface - floats + Mathf.Sin(Time.time * 2.1f) * _s.bob * s - feet.y;
                _up = Mathf.MoveTowards(_up, Mathf.Clamp(gap * 5f, -_s.rises * s, _s.rises * s), 34f * s * dt);
            }

            if (_jump)
            {
                _jump = false;
                if (deep < tall * 1.02f) { Vector3 out_ = _flat + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * _s.leap * s); Splash(0.6f); End(out_, "leap"); _again = Time.time + 0.3f; return; }
            }
            // its feet find the floor: it walks on
            if (deep < floats - 0.05f * s && Floor(0.3f * s)) { _dry += dt; if (_dry > 0.06f) { End(_flat, "ashore"); return; } } else _dry = 0f;

            if (pushed) _yaw = Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg;
            _motor.SetPull(_flat + Vector3.up * _up); _motor.PullYaw = _yaw; _motor.PullOwnsJump = true;
            if (_stance != null) _stance.Frozen = true;
            Pose(_flat.magnitude > 1.2f * s || Under);
            if (Time.time >= _strokeAt && _flat.magnitude > 1.6f * s)
            {
                _strokeAt = Time.time + _s.strokeEvery * (quick ? 0.7f : 1f);
                if (Under) Say(_s.bubbles, 0.4f); else { MiniGameBursts.Play(_s.splash, Face(transform.forward * (0.7f * s)), _s.strokeSize * s); Say(_s.strokes, quick ? 0.75f : 0.5f); }
            }
        }

        /// <summary>On its feet, or in the air over the water.</summary>
        private void Dry(float deep, float floats, float tall)
        {
            Under = false; if (_water == null || deep <= 0f) return;
            float share = deep / tall;
            if (share > _s.wadesFrom && _motor.Grounded) _motor.Slow(Mathf.Lerp(1f, _s.wadesAt, Mathf.InverseLerp(_s.wadesFrom, _s.floatsAt, share)));
            if (deep < floats + 0.08f * Scale || Time.time < _again || _motor.HoldAt.HasValue || _motor.Pull.HasValue || !GameMode.OnFoot || _shifter != null && _shifter.Shifting || Dead) return;
            Begin();
        }

        private void Begin()
        {
            float s = Scale, fall = Mathf.Max(0f, -_motor.Velocity.y);
            if (_glider != null && _glider.Gliding) _glider.FoldNow("water");
            if (_stance != null) { if (_stance.Crouched) _stance.Set(false); _stance.Frozen = true; }
            if (_carrier != null) _carrier.Stow();
            _flat = Vector3.ProjectOnPlane(_motor.Velocity, Vector3.up) * 0.6f; _up = -Mathf.Min(fall * 0.55f, 13f * s); _yaw = transform.eulerAngles.y; _jump = false; _dry = 0f; _shown = 0; Since = 0f; _spent = false;
            Swimming = true; RopeRider.Lend(gameObject, true); _motor.SetPull(_flat + Vector3.up * _up); _motor.PullOwnsJump = true; _motor.PullYaw = _yaw;
            if (fall > 3f * s) { Splash(Mathf.Clamp(fall / (12f * s), 0.45f, 1.4f)); Playtest.PlayLog.Tell($"swim: in, falling at {fall / s:F0}"); } else Playtest.PlayLog.Tell("swim: in");
            Pose(false);
        }

        /// <summary>Out of it, going on at that speed; null = somebody else moves the body already.</summary>
        private void End(Vector3? speed, string why)
        {
            if (!Swimming) return;
            Swimming = Under = false; Since = 0f; _jump = false; RopeRider.Lend(gameObject, false);
            if (speed.HasValue && _motor.Pull.HasValue) _motor.EndPull(speed.Value);
            if (_stance != null) _stance.Frozen = false;
            if (_shown != 0 && _animation != null) { if (why == "leap" || why == "knock") _animation.ResumeInto(PlayerAnimation.Air); else _animation.Resume(); }
            _shown = 0; Playtest.PlayLog.Tell("swim: out, " + why);
        }

        private void Pose(bool swims)
        {
            int want = swims ? Swim : Tread; if (want == _shown || _animation == null || !_animation.Has(want)) return;
            _shown = want; _animation.Play(want, 1f);
        }

        private bool Floor(float within) => Physics.Raycast(transform.position + Vector3.up * (0.5f * Scale), Vector3.down, 0.5f * Scale + within, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        private Vector3 Face(Vector3 off) { Vector3 p = transform.position + off; if (_water != null) p.y = _water.Surface + 0.05f; return p; }
        private void Splash(float share) { MiniGameBursts.Play(_s.splash, Face(Vector3.zero), _s.splashSize * Scale * share); Say(_s.into, share); }

        private void Say(AudioClip[] any, float share)
        {
            if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c == null) return;
            if (_sound == null) { _sound = gameObject.AddComponent<AudioSource>(); _sound.playOnAwake = false; _sound.spatialBlend = 0f; }
            _sound.pitch = Random.Range(0.92f, 1.08f); _sound.PlayOneShot(c, _s.loud * Mathf.Clamp01(share));
        }
    }
}
