using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Feeds the body's Animator what the motor does not: which way the body moves against its facing (so it steps
    /// sideways and backwards while aiming), whether it is crouched, and how fast the legs play so the feet keep up with
    /// the ground as far as the cap in PlayerBodySettings allows. It also plays the one-shot clips the moves ask for,
    /// goes back to walking afterwards, and plays the look-around after standing still a while. In first person the
    /// motor is parked and the first-person body moves instead: the legs follow that body, so they walk and crouch
    /// under the eye when the body is in view. On a rope (D-0170) the RopeRider starts the hang (RopeHang) through Play
    /// and ends it through ResumeInto, straight into the air pose. The controller it talks
    /// to is made by Shift Jam / Player / Build Player Port; the names below are that controller's.
    /// </summary>
    [DefaultExecutionOrder(10)]   // after the motor has moved this frame
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class PlayerAnimation : MonoBehaviour
    {
        public static readonly int Locomotion = Animator.StringToHash("Locomotion");
        public static readonly int Roll = Animator.StringToHash("Roll");
        public static readonly int Punch = Animator.StringToHash("Punch");
        public static readonly int Kick = Animator.StringToHash("Kick");
        public static readonly int Block = Animator.StringToHash("Block");
        public static readonly int HitLight = Animator.StringToHash("HitLight");
        public static readonly int HitHeavy = Animator.StringToHash("HitHeavy");
        public static readonly int Death = Animator.StringToHash("Death");
        public static readonly int Fidget = Animator.StringToHash("Fidget");
        public static readonly int RopeHang = Animator.StringToHash("RopeHang");
        public static readonly int Air = Animator.StringToHash("Air");
        // The ledge grip (D-0418): LedgeGrip starts and ends them.
        public static readonly int LedgeHang = Animator.StringToHash("LedgeHang");
        public static readonly int ShimmyLeft = Animator.StringToHash("ShimmyLeft");
        public static readonly int ShimmyRight = Animator.StringToHash("ShimmyRight");
        public static readonly int LedgeClimb = Animator.StringToHash("LedgeClimb");
        // The hook's swing and the body's own antics (D-0590): the Grapple and PlayerAntics start and end them.
        public static readonly int HookSwing = Animator.StringToHash("HookSwing");
        public static readonly int Flip = Animator.StringToHash("Flip");
        public static readonly int WallJump = Animator.StringToHash("WallJump");
        public static readonly int Teeter = Animator.StringToHash("Teeter");
        public static readonly int Sleep = Animator.StringToHash("Sleep");
        private static readonly int MoveX = Animator.StringToHash("MoveX");
        private static readonly int MoveZ = Animator.StringToHash("MoveZ");
        private static readonly int Pace = Animator.StringToHash("Pace");
        private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        private static readonly int CrouchedParam = Animator.StringToHash("Crouched");
        private static readonly int CrouchState = Animator.StringToHash("Crouch");
        private const float Damp = 0.08f;        // seconds the move direction takes to settle, as the motor's Speed does
        private const float Still = 0.05f;       // own units a second: slower than this is standing still

        [SerializeField, Tooltip("Resources/PlayerMoves is loaded if empty.")] private PlayerMoveSettings settings;

        private PlayerMotor _motor;
        private PlayerStance _stance;
        private PlayerBody _body;
        private Animator _animator;
        private bool _ours;          // the Animator runs the port's controller (it has our parameters)
        private bool _playing;       // a one-shot clip is on; Resume ends it
        private float _idle;
        private bool _fidgeting;

        /// <summary>True while a one-shot clip asked for by Play is on.</summary>
        public bool Playing => _playing;
        /// <summary>The one-shot state that is on, 0 with none: whoever started it can tell whether it still has the body (D-0590).</summary>
        public int On { get; private set; }
        /// <summary>The legs' playback this frame (1 = the clip's own speed).</summary>
        public float LegPlayback { get; private set; } = 1f;
        public Animator Animator => _animator;
        /// <summary>True while the toy rides the paper plane (D-0095): the crouch, standing still on it, as a surfer does.
        /// The motor tells the Animator it is on the ground meanwhile, so the crouch is not left for the fall.</summary>
        public bool Riding { get; private set; }

        /// <summary>The Glider opens (true) or folds (false) the plane under the toy.</summary>
        public void Ride(bool on)
        {
            if (Riding == on) return;
            Riding = on;
            if (!on || !_ours || _animator == null) return;
            _playing = false; On = 0; _fidgeting = false; _idle = 0f;
            _animator.SetBool(CrouchedParam, true);
            _animator.CrossFadeInFixedTime(CrouchState, settings != null ? settings.blend : 0.1f, 0);
        }

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            _stance = GetComponent<PlayerStance>();
            _body = GetComponent<PlayerBody>();
            if (settings == null) settings = PlayerMoveSettings.Load();
        }

        private void Start()
        {
            _animator = _body != null && _body.Animator != null ? _body.Animator : GetComponentInChildren<Animator>();
            if (_animator == null) return;
            foreach (AnimatorControllerParameter p in _animator.parameters) if (p.nameHash == Pace) _ours = true;
        }

        /// <summary>Plays a one-shot state (Roll, Punch...) at <paramref name="playback"/> times its own speed, from its start
        /// or from <paramref name="fromSeconds"/> into it (a roll out of a landing joins the clip at its dive, D-0171). WHY
        /// seconds as played and not clip seconds: measured in the editor, the Animator counts this offset in the state's
        /// own played time (the clip's length over the playback).</summary>
        public void Play(int state, float playback, float fromSeconds = 0f, float blend = -1f)
        {
            if (!_ours) return;
            _animator.SetFloat(MoveSpeed, Mathf.Max(0.01f, playback));
            _animator.CrossFadeInFixedTime(state, blend >= 0f ? blend : settings != null ? settings.blend : 0.1f, 0, Mathf.Max(0f, fromSeconds));
            _playing = true; On = state;
            _fidgeting = false;
            _idle = 0f;
        }

        /// <summary>True when the body's controller has this base state. One built before the state was added does not,
        /// and asking the Animator to play a missing state logs a warning every time. Also false while the body is
        /// switched off: an Animator that is not running cannot be asked.</summary>
        public bool Has(int state) => _ours && _animator != null && _animator.isActiveAndEnabled && _animator.HasState(0, state);

        /// <summary>Ends a held state in the air (a rope let go): straight to <paramref name="state"/> (the air pose),
        /// which finds the fall or the landing by its own transitions, instead of standing for a moment in mid-air as
        /// Resume would. With the body switched off (the player parked away, the scene closing) only the marks are
        /// cleared: an Animator that is not running complains when asked to cross-fade, and starts again from its
        /// default state anyway.</summary>
        public void ResumeInto(int state)
        {
            if (!_ours || !_playing) return;
            _playing = false; On = 0;
            _fidgeting = false;
            _idle = 0f;
            if (_animator != null && _animator.isActiveAndEnabled)
                _animator.CrossFadeInFixedTime(state, settings != null ? settings.blend : 0.1f, 0);
        }

        /// <summary>Changes the playback of the one-shot state that is on (a shimmy following the hang's speed), without
        /// starting it again.</summary>
        public void SetPlayback(float playback)
        {
            if (!_ours || !_playing || _animator == null || !_animator.isActiveAndEnabled) return;
            _animator.SetFloat(MoveSpeed, Mathf.Max(0.01f, playback));
        }

        /// <summary>Back to walking (or crouching: the controller follows the crouch by itself).</summary>
        public void Resume()
        {
            if (!_ours || !_playing) return;
            _animator.CrossFadeInFixedTime(Locomotion, settings != null ? settings.blend : 0.1f, 0);
            _playing = false; On = 0;
            _fidgeting = false;
            _idle = 0f;
        }

        private void Update()
        {
            // First person: the body that moves is the first-person one.
            FirstPersonMode mode = FirstPersonMode.Active;
            FirstPersonBody stand = !_motor.enabled && mode != null && mode.gameObject == gameObject ? mode.Body : null;
            if (!_ours || (!_motor.enabled && stand == null)) { _idle = 0f; return; }   // parked (driving, waking up)
            float dt = Time.deltaTime;
            float scale = Mathf.Max(1e-4f, stand != null ? stand.Scale : _motor.Scale);
            Vector3 velocity = stand != null ? Vector3.ProjectOnPlane(stand.Velocity, Vector3.up) : _motor.PlanarVelocity;
            Vector3 local = Riding ? Vector3.zero : transform.InverseTransformDirection(velocity) / scale;   // riding: still on the plane
            float speed = new Vector2(local.x, local.z).magnitude;
            bool crouched = (stand != null ? stand.Crouched : _stance != null && _stance.Crouched) || Riding;
            _animator.SetFloat(MoveX, local.x, Damp, dt);
            _animator.SetFloat(MoveZ, local.z, Damp, dt);
            _animator.SetBool(CrouchedParam, crouched);

            var profile = _body != null ? _body.Profile : null;
            if (profile != null && _body.Settings != null)
            {
                LegPlayback = crouched
                    ? _body.Settings.Playback(speed, profile.crouch, settings != null ? settings.crouchSpeed : speed)
                    : _body.Settings.Playback(speed, profile.run, _motor.SprintSpeed);
            }
            _animator.SetFloat(Pace, LegPlayback);

            if (mode != null && mode.gameObject == gameObject) Busy();   // first person, on either body: no look-around under the eye
            else Idle(speed, crouched, profile, dt);
        }

        /// <summary>The look-around: after standing still, upright and free for a while it plays once, then the wait starts again.</summary>
        private void Idle(float speed, bool crouched, PlayerBodySettings.Body profile, float dt)
        {
            if (settings == null || profile == null || settings.fidgetDelay <= 0f) return;
            bool resting = speed < Still && _motor.Grounded && !crouched && (!_playing || _fidgeting);
            if (!resting)
            {
                if (_fidgeting) Resume();
                _idle = 0f;
                return;
            }
            _idle += dt;
            if (!_fidgeting && _idle >= settings.fidgetDelay)
            {
                Play(Fidget, 1f);
                _fidgeting = true;
                _idle = settings.fidgetDelay;
            }
            else if (_fidgeting && _idle >= settings.fidgetDelay + profile.fidget) Resume();
        }

        /// <summary>Something else took the body (a move, the hands, a weapon): the wait for the look-around starts again.</summary>
        public void Busy()
        {
            if (_fidgeting) Resume();
            _idle = 0f;
        }
    }
}
