using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The rolling ball (D-0631, his "maybe a roll?"): Roll at a run no longer brakes him. He rolls on at his speed; Roll again near the end of each one goes straight into the next,
    /// a little faster; down a slope it rolls by itself and gathers speed; Jump leaps out of it with all of it. What is left at the end the run keeps for a moment (Acrobat). From
    /// a stand Roll is the plain dodge. PlayerMoves plays it and gives the motor its orders; the way and the speed are worked out here. Numbers: Resources/Ball.
    /// </summary>
    [DefaultExecutionOrder(-12)]   // before Acrobat (-11) and the moves (-10): a roll left here is over before they give the motor its orders
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput), typeof(PlayerMoves))]
    public sealed class BallRoll : MonoBehaviour
    {
        private const float Late = 0.3f;   // seconds a Roll pressed in a landing roll is kept for the end of it
        private BallSettings _s; private PlayerMotor _motor; private PlayerInput _input; private PlayerMoves _moves; private Shifter _shifter; private PlayerStance _stance; private PlayerBody _body; private PlayerAnimation _animation; private WeaponHolder _holder; private GroundPound _pound; private AirSpin _spin; private AudioSource _ear;
        private bool _on, _again, _jump; private float _speed, _askedAt = -10f, _stuck; private int _began, _rolls; private Vector3 _way, _last;
        private static readonly RaycastHit[] Hits = new RaycastHit[8];
        private int _turns = 1; private float _deg, _goal, _weight;   // what is seen: how far round the ball is, where it opens, how much of it is a ball

        /// <summary>He rolls now, and how fast (own units).</summary>
        public bool On => _on;
        public float Speed => _on ? _speed : 0f;
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private float Own => _motor.PlanarVelocity.magnitude / Scale;
        private bool May => _s != null && _motor.isActiveAndEnabled && GameMode.OnFoot && Time.timeScale > 0f && (_shifter == null || !_shifter.Shifting && (_shifter.Size == ShiftSize.Toy ? _s.toy : _s.lifeSize));

        private void Awake() { _s = BallSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); _moves = GetComponent<PlayerMoves>(); TryGetComponent(out _shifter); TryGetComponent(out _stance); TryGetComponent(out _body); TryGetComponent(out _animation); TryGetComponent(out _holder); }
        private void OnEnable() { _moves.GroundRoll = Starts; _input.Dodge += OnRoll; _input.Jump += OnJump; }
        private void OnDisable() { if (_on) Ends("switched off"); if (_moves.GroundRoll == (System.Func<bool>)Starts) _moves.GroundRoll = null; _input.Dodge -= OnRoll; _input.Jump -= OnJump; }

        private void OnJump() { if (_on && Time.timeScale > 0f) _jump = true; }

        private void OnRoll()
        {
            if (Time.timeScale <= 0f || Time.frameCount == _began) return;   // the press that began it
            if (_on) { if (_moves.BallShare >= 1f - _s.rhythm) _again = true; } else if (_moves.Rolling) _askedAt = Time.time;   // the roll out of a landing or a dive goes on as a ball
        }

        /// <summary>PlayerMoves asks on a Roll press on the ground. True: he rolls as a ball.</summary>
        private bool Starts()
        {
            float own = Own; if (_on || !May || own < _s.leastSpeed || !_moves.TurnBall(_s.seconds)) return false;
            _on = true; _turns = Turns; _deg = 0f; _again = _jump = false; _began = Time.frameCount; _rolls = 1; _stuck = 0f; _askedAt = -10f; _last = transform.position; _way = _motor.PlanarVelocity; _way.y = 0f; _way.Normalize();
            Vector3 wish = _motor.Stick(_input.Move); wish.y = 0f; if (wish.sqrMagnitude > 0.05f) _way = wish.normalized;
            _speed = Mathf.Max(own, _s.starts); Face(); _moves.RollBall(_way * (_speed * Scale), 0f); Shows(0f, MoveJuice.Move.Roll); Toasts.OnceFor(this, "ball", _s.hint, ToastKind.Tip, _s.title); return true;
        }

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || _s == null) return;
            if (!_on) { if (Time.time - _askedAt <= Late && _moves.Free && _motor.Grounded) { _askedAt = -10f; Starts(); } return; }
            if (!_moves.Balling) { Over("something else has him"); return; }   // a hit, a warp
            if (!May || _motor.Pull.HasValue) { Ends("not free"); return; }
            float s = Scale; bool floor = Ground(s, dt, out float down, out bool near);
            if (_jump) { _jump = false; if (floor || near || _motor.AirTime < 0.12f) { Leaps(s); return; } }
            if (!floor && !near && _motor.AirTime > 0.08f) { float v = _motor.Velocity.y; Ends("over an edge"); _motor.Fling(_way * (_speed * s) + Vector3.up * v, _s.steer * s, _s.drag); return; }

            Vector3 went = transform.position - _last; _last = transform.position; went.y = 0f; _stuck = went.magnitude < 0.35f * _speed * s * dt ? _stuck + dt : 0f;
            if (_stuck > 0.1f) { Ends("ran into something"); _motor.Momentum = 0f; return; }
            Vector3 wish = _motor.Stick(_input.Move); wish.y = 0f;
            if (wish.sqrMagnitude > 0.05f)
            {
                if (Vector3.Angle(wish, _way) > _s.stopsAt) { Ends("stick pulled back"); return; }
                _way = Vector3.RotateTowards(_way, wish.normalized, _s.turns * Mathf.Deg2Rad * dt, 0f); _way.y = 0f; _way.Normalize(); Face();
            }
            _speed = BallMotion.Speed(_speed, down, _motor.OwnGravity, _s.pull, _s.most, _s.mostDown, _s.wears, dt); if (_speed < _s.leastSpeed) { Ends("too slow"); return; }
            if (_moves.BallShare >= 1f)
            {
                bool slope = down >= Mathf.Sin(_s.rollsOn * Mathf.Deg2Rad); if (!_again && !slope) { Ends("stood up"); return; }
                if (_again) { float was = _speed; _speed = BallMotion.Next(_speed, _s.gains, _s.most); Shows(_speed > was ? _s.view : 0f, MoveJuice.Move.RollOn); } else Shows(0f, MoveJuice.Move.Roll);
                _again = false; _rolls++; if (!_moves.TurnBall(_s.seconds)) { Ends("not free"); return; } _turns = Turns;
            }
            _moves.RollBall(_way * (_speed * s), down > 0f ? _speed * down / Mathf.Sqrt(Mathf.Max(0.05f, 1f - down * down)) : 0f);
        }

        /// <summary>The ground just ahead of the feet. <paramref name="down"/>: the sine of its slope the way he goes; <paramref name="near"/>: there is some, a little under him.</summary>
        private bool Ground(float s, float dt, out float down, out bool near)
        {
            down = 0f; near = false; float lift = 0.6f * s, best = float.MaxValue; Vector3 n = Vector3.up;
            int count = Physics.RaycastNonAlloc(transform.position + _way * (_speed * s * dt) + Vector3.up * lift, Vector3.down, Hits, lift + 0.7f * s, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Hits[i].distance < best && Hits[i].normal.y > 0.6f && !Hits[i].collider.transform.IsChildOf(transform)) { best = Hits[i].distance; n = Hits[i].normal; near = true; }
            if (near) down = Vector3.Dot(n, _way); return _motor.Grounded;
        }

        private void Face() { if (!_motor.ViewYaw.HasValue && !_motor.FaceYaw.HasValue) transform.rotation = Quaternion.LookRotation(_way, Vector3.up); }

        private void Leaps(float s)
        {
            float fast = _speed; Ends("jumped out"); _motor.Kick(_way * (fast * s) + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * _s.jumpHigh * s), _s.steer * s, _s.drag); _motor.KeepAirJump(_s.planeWaits);
            _goal = Mathf.Ceil((_deg + 200f) / 360f) * 360f; Shows(_s.view, MoveJuice.Move.RollLeap);   // once more round in the air, then he opens
        }

        /// <summary>He stands up out of it; the run keeps the speed for a moment.</summary>
        private void Ends(string why) { _moves.EndBall(); if (_speed > _motor.SprintSpeed && TryGetComponent(out Acrobat _)) _motor.Momentum = Mathf.Min(_s.most, _speed); Over(why); }
        private void Over(string why) { _on = _again = _jump = false; _goal = Mathf.Ceil((_deg - 20f) / 360f) * 360f; Playtest.PlayLog.Tell($"ball: {_rolls} roll{(_rolls == 1 ? "" : "s")}, {why} at {_speed:F0}"); }

        // ---------- what is seen (D-0632) ----------

        private int Turns => _speed >= _s.twiceFrom ? 2 : 1;   // whole turns, so that he stands up out of any of them
        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : _animation != null ? _animation.Animator : null;

        private void LateUpdate()
        {
            if (_s == null || !_on && _weight <= 0f) return; float dt = Time.deltaTime;
            if (_on) { _deg = 360f * _turns * _moves.BallShare; _weight = Mathf.MoveTowards(_weight, 1f, dt / 0.08f); }
            else
            {
                if (_pound == null) TryGetComponent(out _pound); if (_spin == null) TryGetComponent(out _spin);
                bool other = !_moves.Free || _motor.Pull.HasValue || _motor.HoldAt.HasValue || _motor.Glide != null || _pound != null && _pound.Now != GroundPound.Stage.None || _spin != null && _spin.On;
                _deg = Mathf.MoveTowards(_deg, _goal, 360f * _turns / _s.seconds * (_motor.Grounded ? 2f : 1f) * dt); if (other || _goal - _deg < 50f) _weight = Mathf.MoveTowards(_weight, 0f, dt / (other ? 0.06f : 0.16f));
            }
            FlipPose.Balls(Body, transform.position, _way, _deg, _stance != null ? _stance.BodyHeight : 1.8f * Scale, _weight * _weight * (3f - 2f * _weight), _holder == null || !_holder.Armed);
        }

        private void Shows(float view, MoveJuice.Move move)
        {
            if (MoveJuice.Did(this, move, _way)) return;
            MiniGameBursts.Play(_s.dust, transform.position + Vector3.up * (0.1f * Scale), _s.dustSize * Scale); if (view > 0f) { ShoulderCamera rig = PlayerSlot.RigFor(_input); if (rig != null) rig.PunchFov(view, 0.3f); }
            AudioClip c = _s.rolls.Length > 0 ? _s.rolls[Random.Range(0, _s.rolls.Length)] : null; if (c == null) return;
            if (_ear == null) { _ear = gameObject.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; } _ear.pitch = Mathf.Lerp(0.85f, 1.15f, Mathf.InverseLerp(_s.starts, _s.mostDown, _speed)); _ear.PlayOneShot(c, _s.loud);
        }
    }
}
