using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The player's stamina (D-0257, his "a stamina type meter", used by gliding and sprinting): sprinting on the ground,
    /// the open paper plane and hanging from a ledge (D-0416) use it up; a moment after the last use it comes back. Run down to nothing, the toy is worn out
    /// (the Zelda rule): the sprint is a walk (PlayerMotor.SprintTired) and the plane folds and will not open again until
    /// the meter is full. Shares of one meter, so the toy and the kid are alike. Only the player played on this PC (its
    /// shift charge has a HUD) uses it; on another PC's copy it does nothing. A fall reset or a knock-out's comeback fills it.
    /// Its wheel (StaminaWheel) shows beside the player while it is not full. Added to every player with a motor by the
    /// Shifter, beside the Glider; numbers on Resources/Stamina (StaminaSettings; Stamina On unticked = never runs out).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerStamina : MonoBehaviour
    {
        private StaminaSettings _s;
        private PlayerMotor _motor;
        private Glider _glider;
        private LedgeGrip _ledge;
        private ShiftCharge _charge;
        private StaminaWheel _wheel;
        private float _lastUse = -100f;

        /// <summary>Stamina now (0 to <see cref="Max"/>).</summary>
        public float Current { get; private set; }
        public float Max => _s != null ? Mathf.Max(1f, _s.max) : 100f;
        /// <summary>Stamina as a share of the meter, 0 to 1.</summary>
        public float Share => Mathf.Clamp01(Current / Max);
        /// <summary>Run down to nothing and not yet full again: no sprint, no paper plane.</summary>
        public bool Exhausted { get; private set; }
        /// <summary>Low: at or under the settings' Low Share (the wheel turns red).</summary>
        public bool Low => Share <= (_s != null ? _s.lowShare : 0.25f);
        /// <summary>The paper plane may open: not worn out (or stamina is off, or the rule is unticked).</summary>
        public bool CanGlide => !Exhausted || _s == null || !_s.noGlideWhileTired;
        public StaminaSettings Settings => _s;

        /// <summary>This player is the one played on this PC.</summary>
        private bool Mine => _charge != null && _charge.HasHud;

        private void Awake()
        {
            _s = StaminaSettings.Load();
            _motor = GetComponent<PlayerMotor>();
            Current = Max;
        }

        private void Start()
        {
            // The Shifter adds the glider and the shift charge with this; looked up once all are on.
            _glider = GetComponent<Glider>();
            _ledge = GetComponent<LedgeGrip>();
            _charge = GetComponent<ShiftCharge>();
        }

        private void OnEnable() => GameEvents.PlayerReset += OnPlayerReset;

        private void OnDisable()
        {
            GameEvents.PlayerReset -= OnPlayerReset;
            if (_motor != null) _motor.SprintTired = false;
        }

        private void OnDestroy() { if (_wheel != null) Destroy(_wheel.gameObject); }

        private void OnPlayerReset(Respawn who) { if (who != null && who.gameObject == gameObject) Fill(); }

        /// <summary>Something uses so much of it now (climbing, D-0619). 0: nothing, but it does not come back either.</summary>
        public void Use(float amount)
        {
            if (!Mine || !_s.staminaOn) return;
            Current = Mathf.Max(0f, Current - amount); _lastUse = Time.time;
            if (Current <= 0f) Exhausted = true;
        }

        /// <summary>So much of it back at once (a bright hold on a climb, D-0641). Worn out stays worn out until it is full.</summary>
        public void Give(float amount) { if (Mine && _s.staminaOn) Current = Mathf.Min(Max, Current + Mathf.Max(0f, amount)); }

        /// <summary>Full again at once, not worn out (a fall reset, a comeback).</summary>
        public void Fill()
        {
            Current = Max;
            Exhausted = false;
            _lastUse = -100f;
            if (_motor != null) _motor.SprintTired = false;
        }

        private void Update()
        {
            if (_motor == null) return;
            if (!Mine || !_s.staminaOn)
            {
                // Not ours to run (another PC's player), or stamina is off: always full, never in the way.
                if (Current != Max || Exhausted) Fill();
                if (_motor.SprintTired) _motor.SprintTired = false;
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool gliding = _glider != null && _glider.Gliding && !_glider.Chuting;   // hanging under a parachute costs nothing (D-0571)
            bool hanging = _ledge != null && _ledge.Hanging;   // D-0416: hanging from a ledge (the grip lets go when worn out)
            float use = (gliding ? _s.glideDrain : 0f) + (_motor.Sprinting ? _s.sprintDrain : 0f) + (hanging ? _s.hangDrain : 0f);
            if (use > 0f)
            {
                Current = Mathf.Max(0f, Current - use * dt);
                _lastUse = Time.time;
                if (Current <= 0f) Exhausted = true;
            }
            else if (Time.time - _lastUse >= _s.regenDelay)
                Current = Mathf.Min(Max, Current + (Exhausted ? _s.tiredRegenRate : _s.regenRate) * dt);
            if (Exhausted && Current >= Max * _s.RecoverShare) Exhausted = false;

            _motor.SprintTired = Exhausted;
            // Out of stamina on the plane: it folds (Glider's own fold path, as a Jump in the air does).
            if (Exhausted && gliding && _s.foldGlideWhenEmpty) _glider.FoldNow("tired");

            if (_wheel == null && _s.wheelOn && !Application.isBatchMode) _wheel = StaminaWheel.Create(this);
        }
    }
}
