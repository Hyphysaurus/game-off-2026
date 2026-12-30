using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The spin (D-0631, his "add the mid air spin also since we wont always have the jetpack"): Roll in the air. It stops a fall for a moment and lifts him a little, so a jump
    /// goes on further and a bad one can be put right. Once in the air; the ground, a line, a wall or a pad gives it back. It saves nobody: the landing weighs what the plain
    /// fall would have (PlayerMotor.Owe), as with the ground pound. Near the ground the press is still the roll's out of the landing. Numbers: Resources/Spin.
    /// </summary>
    [DefaultExecutionOrder(-2)]   // after the pound (-3), before the motor moves the body
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class AirSpin : MonoBehaviour
    {
        private SpinSettings _s; private PlayerMotor _motor; private PlayerInput _input; private Shifter _shifter; private PlayerMoves _moves; private PlayerStance _stance; private PlayerBody _body; private PlayerAnimation _animation; private WeaponHolder _holder;
        private GroundPound _pound; private Acrobat _acrobat; private AudioSource _ear; private bool _spent; private float _t = 1f;

        /// <summary>He spins now.</summary>
        public bool On => _t < 1f;
        public int Spins { get; private set; }
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private bool Line => _motor.Pull.HasValue || _motor.HoldAt.HasValue || _motor.Glide != null;
        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : _animation != null ? _animation.Animator : null;

        private void Awake()
        {
            _s = SpinSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>();
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _stance); TryGetComponent(out _body); TryGetComponent(out _animation); TryGetComponent(out _holder);
        }

        private void OnEnable() { if (_moves != null) _moves.AirRoll = Spin; _motor.Warped += OnWarped; LaunchPad.Launched += OnPad; }
        private void OnDisable() { if (_moves != null && _moves.AirRoll == (System.Func<bool>)Spin) _moves.AirRoll = null; _motor.Warped -= OnWarped; LaunchPad.Launched -= OnPad; _t = 1f; }
        private void OnWarped(Vector3 at, Quaternion turn) { _spent = false; _t = 1f; }
        private void OnPad(LaunchPad pad, Shifter who, bool firstPerson) { if (who != null && who == _shifter) _spent = false; }

        private void Update() { if (_motor.Grounded || _motor.OnLine || _motor.HoldAt.HasValue || _motor.Glide != null) _spent = false; }

        /// <summary>PlayerMoves asks on a Roll press in the air. True: he spins.</summary>
        private bool Spin()
        {
            if (_s == null || _spent || Time.timeScale <= 0f || !_motor.isActiveAndEnabled || !_motor.PastCoyoteTime || _motor.JumpLocked || Line || _motor.Lift.HasValue || _motor.InAssistedStairwayDrop) return false;
            if (_shifter != null && (_shifter.Shifting || !(_shifter.Size == ShiftSize.Toy ? _s.toy : _s.lifeSize))) return false;
            if (_pound == null) TryGetComponent(out _pound); if (_pound != null && _pound.Now != GroundPound.Stage.None) return false;   // a dive is a dive
            float s = Scale, up = _motor.Velocity.y; if (up <= 0f && WallFeeler.Under(transform, transform.position, Mathf.Max(_s.leastHeight * s, -up * _s.landsIn), 0.2f * s)) return false;
            float was = _motor.LandingSpeedAfter(0f), rises = _motor.MoveRise(_s.rises, true); _spent = true; _t = 0f; Spins++; _motor.Whirl(rises, _s.keeps); if (was > 0f) _motor.Owe(PoundMotion.Owes(was, 0f, rises, _motor.OwnGravity));
            if (_acrobat == null) TryGetComponent(out _acrobat); if (_acrobat != null) _acrobat.Upright();
            if (!MoveJuice.Did(this, MoveJuice.Move.Spin)) { MiniGameBursts.Play(_s.dust, transform.position + Vector3.up * (0.1f * s), _s.dustSize * s); Say(); } Toasts.OnceFor(this, "spin", _s.hint, ToastKind.Tip, _s.title);
            Playtest.PlayLog.Tell($"spin: {(up > 0f ? "going up" : "falling")} at {Mathf.Abs(up) / s:F0}"); return true;
        }

        private void LateUpdate()
        {
            if (_s == null || _t >= 1f) return; _t = Mathf.Min(1f, _t + Time.deltaTime / _s.seconds * (_motor.Grounded || Line ? 2.5f : 1f)); if (_t >= 1f) return;
            float turned = 1f - (1f - _t) * (1f - _t);   // quick at first, and it runs out
            FlipPose.Spins(Body, transform.position, 360f * _s.turns * turned, _stance != null ? _stance.BodyHeight : 1.8f * Scale, Mathf.Clamp01(Mathf.Min(_t * 8f, (1f - _t) * 4f)), _holder == null || !_holder.Armed);
        }

        private void Say()
        {
            AudioClip c = _s.spins.Length > 0 ? _s.spins[Random.Range(0, _s.spins.Length)] : null; if (c == null) return;
            if (_ear == null) { _ear = gameObject.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; } _ear.pitch = Random.Range(1.06f, 1.18f); _ear.PlayOneShot(c, _s.loud);
        }
    }
}
