using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The jetpack (D-0627), on trial in the Device Lab: worn, Jump in the air is one burst straight up instead of the paper plane; let go early and it is
    /// a short one. The ground fills it again, and so does whatever else holds the toy: a line, a rail, the bars, a bounce pad. The sideways speed stays
    /// as it is. The motor does the rising (SetLift), Glider hands it the press, JetpackLook shows it. Toy size only. Numbers: Resources/Jetpack.
    /// </summary>
    [DefaultExecutionOrder(-4)]   // before the motor moves the body
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class Jetpack : MonoBehaviour
    {
        private JetpackSettings _s; private PlayerMotor _motor; private PlayerInput _input; private Shifter _shifter; private PlayerMoves _moves; private Glider _glider; private JetpackLook _look;
        private bool _burns, _open; private float _burn, _held, _from, _top, _dryAt = -10f; private int _left, _began, _used;

        /// <summary>It is on the back.</summary>
        public bool Worn { get; private set; }
        /// <summary>It pushes now.</summary>
        public bool Burning => _burns;
        /// <summary>Bursts left before the ground.</summary>
        public int Left => _left;
        public JetpackSettings Settings => _s;
        /// <summary>A press would fire it. In the air only; the motor asks past the coyote time.</summary>
        public bool CanBurst => Worn && !_burns && _left > 0 && Free && !_motor.Grounded && !_motor.JumpLocked && !_motor.Pull.HasValue && !_motor.HoldAt.HasValue && !_motor.InAssistedStairwayDrop;
        private bool Free => _motor.isActiveAndEnabled && GameMode.OnFoot && Time.timeScale > 0f && (_moves == null || _moves.Free) && (_shifter == null || _shifter.Size == ShiftSize.Toy && !_shifter.Shifting);
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);

        private void Awake() { _s = JetpackSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); TryGetComponent(out _shifter); TryGetComponent(out _moves); }
        private void OnEnable() { _motor.Landed += OnLanded; _motor.Knocked += OnKnocked; _motor.Warped += OnWarped; LaunchPad.Launched += OnPad; }
        private void OnDisable() { Stop("switched off", 1f); Wear(false); _motor.Landed -= OnLanded; _motor.Knocked -= OnKnocked; _motor.Warped -= OnWarped; LaunchPad.Launched -= OnPad; }

        private void OnLanded(float speed) { Stop("landed", 1f); Tells(); Fill(); }
        private void OnKnocked(Vector3 way) => Stop("knocked", 1f);
        private void OnWarped(Vector3 at, Quaternion turn) { Stop("warped", 1f); _open = false; Fill(); }
        private void OnPad(LaunchPad pad, Shifter who, bool firstPerson) { if (who != null && who == _shifter) { Stop("a bounce pad", 1f); Fill(); } }

        /// <summary>On the back, in the plane's place, or off it.</summary>
        public void Wear(bool on)
        {
            if (_s == null || Worn == on) return; if (!on) Stop("taken off", 1f);
            Worn = on; _left = _s.bursts; _open = false; if (_glider == null) TryGetComponent(out _glider); if (_glider != null) _glider.Pack = on ? this : null;
            if (_look == null && on && !TryGetComponent(out _look)) _look = gameObject.AddComponent<JetpackLook>(); if (_look != null) _look.Wears(on);
            if (!on) return; if (TryGetComponent(out ShiftCharge charge)) charge.ShowHint(string.Format(_s.gotWords, DrivingHud.UsingPad() ? "A" : "Jump"), ToastKind.Got, _s.gotTitle); PlayLog.Tell("jetpack: put on");
        }

        /// <summary>The press is its: up it goes. False: it could not.</summary>
        internal bool Burst()
        {
            if (!CanBurst) return false;
            _left--; _used++; _burns = _open = true; _burn = _s.seconds; _held = 0f; _began = Time.frameCount; if (_used == 1) _from = _top = transform.position.y;
            _motor.SetLift(new PlayerMotor.Thrust { push = _s.push, catches = _s.catches, most = _s.fastest }); if (_look != null) _look.Fires(_left <= 0); return true;
        }

        /// <summary>A press with nothing left in it.</summary>
        internal void Dry() { if (!Worn || _left > 0 || _burns || Time.time - _dryAt < 0.35f) return; _dryAt = Time.time; if (_look != null) _look.Dry(); }

        /// <summary>It is stopping this fall by itself: no parachute.</summary>
        internal bool Stops(float fall, float drop) => _burns && fall * fall < 2f * _s.catches * drop * 0.9f;

        private void Update()
        {
            if (!Worn) return; float dt = Time.deltaTime; if (dt <= 0f) return; if (_open) _top = Mathf.Max(_top, transform.position.y);
            if (_burns && _began != Time.frameCount)
            {
                if (_motor.Velocity.y >= 0f) { _burn -= dt; _held += dt; }   // the time it takes to catch a fall is not the burst's
                if (!_motor.Lift.HasValue || _motor.Glide != null || !Free) Stop("something else has him", 1f); else if (!_input.JumpHeld && _held >= _s.least) Stop("let go", _s.cut); else if (_burn <= dt * 0.5f) Stop("full", 1f);
            }
            if (_left < _s.bursts && !_burns && (_motor.Grounded || _motor.Pull.HasValue || _motor.HoldAt.HasValue)) { Tells(); Fill(); }
        }

        private string _why = "";
        private void Stop(string why, float keeps) { if (!_burns) return; _burns = false; _why = why; _motor.EndLift(keeps); if (_look != null) _look.Ends(); }
        private void Tells() { if (!_open) return; _open = false; PlayLog.Tell($"jetpack: {_used} burst{(_used == 1 ? "" : "s")}, {_why}, rose {(_top - _from) / Scale:F1}"); }
        private void Fill() { _used = 0; if (_s == null || _left >= _s.bursts) return; _left = _s.bursts; if (_look != null) _look.Filled(); }
    }
}
